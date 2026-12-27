using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GameJam.Editor
{
    public static class WebGLBuilder
    {
        private const string BuildRoot = "Builds";
        private const string WebGLOutputDir = "Builds/WebGL";
        private const string TemplateName = "PROJECT:GameJamWeb";

        [MenuItem("GameJam/Apply Recommended WebGL Settings", false, 1)]
        public static void ApplyRecommendedSettings()
        {
            PlayerSettings.WebGL.template = TemplateName;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;

            Debug.Log("[WebGLBuilder] 已应用 GameJam WebGL 推荐设置 (Gzip + Decompression Fallback + GameJamWeb 模板)。");
        }

        [MenuItem("GameJam/Build WebGL (Dev - 快速无压缩)", false, 20)]
        public static void BuildDev()
        {
            BuildWebGL(isRelease: false, createZip: false);
        }

        [MenuItem("GameJam/Build WebGL (Release - Gzip + 兼容回退)", false, 21)]
        public static void BuildRelease()
        {
            BuildWebGL(isRelease: true, createZip: false);
        }

        [MenuItem("GameJam/Build & Zip for itch.io (打包发布包)", false, 22)]
        public static void BuildAndZipForItch()
        {
            BuildWebGL(isRelease: true, createZip: true);
        }

        /// <summary>
        /// Entry point for Unity batchmode / CI builds:
        /// Unity -quit -batchmode -projectPath . -executeMethod GameJam.Editor.WebGLBuilder.BuildReleaseCLI
        /// </summary>
        public static void BuildReleaseCLI()
        {
            bool ok = BuildWebGL(isRelease: true, createZip: true);
            if (!ok)
            {
                EditorApplication.Exit(1);
            }
        }

        private static bool BuildWebGL(bool isRelease, bool createZip)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                const string msg =
                    "[WebGLBuilder] 当前 Unity 编辑器未安装 Web Build Support (WebGL) 模块！\n" +
                    "请打开 Unity Hub -> Installs -> 6000.3.10f1 -> Add Modules -> 勾选 Web Build Support 并安装。";
                Debug.LogError(msg);
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("缺少 WebGL 构建模块", msg, "知道了");
                }
                return false;
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[WebGLBuilder] Build Settings 中没有已启用的场景，请先在 Build Profiles / Build Settings 中添加场景。");
                return false;
            }

            // Configure WebGL settings for this build mode
            PlayerSettings.WebGL.template = TemplateName;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.runInBackground = true;

            if (isRelease)
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            }
            else
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.decompressionFallback = false;
            }

            if (Directory.Exists(WebGLOutputDir))
            {
                Directory.Delete(WebGLOutputDir, recursive: true);
            }
            Directory.CreateDirectory(WebGLOutputDir);

            // Build Addressables bundles first (if initialized) so remote bundles match this WebGL player build
            if (!BuildAddressablesIfConfigured())
            {
                return false;
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = WebGLOutputDir,
                target = BuildTarget.WebGL,
                options = isRelease ? BuildOptions.None : BuildOptions.Development
            };

            Debug.Log($"[WebGLBuilder] 开始构建 WebGL ({(isRelease ? "Release" : "Dev")})，场景数: {scenes.Length}...");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[WebGLBuilder] 构建失败: {summary.result}，错误数: {summary.totalErrors}");
                return false;
            }

            double sizeMb = summary.totalSize / (1024.0 * 1024.0);
            Debug.Log($"[WebGLBuilder] 构建成功！输出目录: {Path.GetFullPath(WebGLOutputDir)} (总大小: {sizeMb:F2} MB，耗时: {summary.totalTime.TotalSeconds:F1}s)");

            // Copy Addressables ServerData/WebGL into Builds/WebGL/ServerData/WebGL for relative-path hosting
            CopyAddressablesServerData();

            if (createZip)
            {
                CreateItchZip();
            }

            return true;
        }

        private static bool BuildAddressablesIfConfigured()
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                return true;
            }

            Debug.Log("[WebGLBuilder] 正在构建 Addressables 分包...");
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
            if (!string.IsNullOrEmpty(result.Error))
            {
                Debug.LogError($"[WebGLBuilder] Addressables 构建失败: {result.Error}");
                return false;
            }

            Debug.Log($"[WebGLBuilder] Addressables 分包构建成功 (耗时: {result.Duration:F1}s)");
            return true;
        }

        private static void CopyAddressablesServerData()
        {
            string srcDir = Path.Combine("ServerData", "WebGL");
            if (!Directory.Exists(srcDir))
            {
                return;
            }

            string dstDir = Path.Combine(WebGLOutputDir, "ServerData", "WebGL");
            if (Directory.Exists(dstDir))
            {
                Directory.Delete(dstDir, recursive: true);
            }

            CopyDirectoryRecursive(srcDir, dstDir);
            Debug.Log($"[WebGLBuilder] 已同步 Addressables 远端分包到: {Path.GetFullPath(dstDir)}");
        }

        private static void CopyDirectoryRecursive(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string destFile = Path.Combine(destDir, Path.GetFileName(file));
                File.Copy(file, destFile, overwrite: true);
            }

            foreach (string subDir in Directory.GetDirectories(sourceDir))
            {
                string destSubDir = Path.Combine(destDir, Path.GetFileName(subDir));
                CopyDirectoryRecursive(subDir, destSubDir);
            }
        }

        private static void CreateItchZip()
        {
            string safeName = string.IsNullOrWhiteSpace(PlayerSettings.productName)
                ? "GameJamWebGL"
                : PlayerSettings.productName.Replace(" ", "_");
            string zipPath = Path.Combine(BuildRoot, $"{safeName}-WebGL.zip");

            if (File.Exists(zipPath))
            {
                File.Delete(zipPath);
            }

            ZipFile.CreateFromDirectory(WebGLOutputDir, zipPath, System.IO.Compression.CompressionLevel.Optimal, includeBaseDirectory: false);
            Debug.Log($"[WebGLBuilder] 已生成 itch.io 上传包: {Path.GetFullPath(zipPath)}");
        }
    }
}
