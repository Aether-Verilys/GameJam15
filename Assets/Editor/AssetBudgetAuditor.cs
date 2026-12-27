using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GameJam.Editor
{
    /// <summary>
    /// Audits textures, audio clips, and Resources folders to prevent WebGL package bloat.
    /// </summary>
    public static class AssetBudgetAuditor
    {
        [MenuItem("GameJam/Assets/Audit Heavy Assets (检查超标贴图与音频)", false, 40)]
        public static void AuditHeavyAssets()
        {
            int largeTextureCount = 0;
            int uncrunchedTextureCount = 0;
            int pcmAudioCount = 0;
            int resourcesCount = 0;

            var topFiles = new List<(string path, long bytes)>();

            string[] allGuids = AssetDatabase.FindAssets(string.Empty, new[] { "Assets" });
            foreach (string guid in allGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) continue;
                if (path.StartsWith("Assets/TutorialInfo/")) continue;

                if (File.Exists(path))
                {
                    topFiles.Add((path, new FileInfo(path).Length));
                }

                if (path.Contains("/Resources/"))
                {
                    resourcesCount++;
                }

                AssetImporter importer = AssetImporter.GetAtPath(path);
                if (importer is TextureImporter tex)
                {
                    if (tex.maxTextureSize > 1024)
                    {
                        largeTextureCount++;
                        Debug.LogWarning($"[AssetAudit] 贴图 MaxSize > 1024 ({tex.maxTextureSize}): {path}");
                    }
                    if (!tex.crunchedCompression && tex.textureCompression != TextureImporterCompression.Uncompressed)
                    {
                        uncrunchedTextureCount++;
                    }
                }
                else if (importer is AudioImporter audio)
                {
                    AudioImporterSampleSettings settings = audio.defaultSampleSettings;
                    if (settings.compressionFormat == AudioCompressionFormat.PCM)
                    {
                        pcmAudioCount++;
                        Debug.LogWarning($"[AssetAudit] 音频使用未压缩 PCM 格式，建议改为 Vorbis: {path}");
                    }
                }
            }

            Debug.Log(
                $"[AssetAudit] 体检完成：\n" +
                $"  - 超过 1024px 的贴图: {largeTextureCount} 张\n" +
                $"  - 未开启 Crunch 压缩的贴图: {uncrunchedTextureCount} 张\n" +
                $"  - 未压缩 PCM 音频: {pcmAudioCount} 个\n" +
                $"  - 位于 Resources/ 的文件（会强制打入首屏主包）: {resourcesCount} 个");

            foreach (var item in topFiles.OrderByDescending(f => f.bytes).Take(10))
            {
                Debug.Log($"[AssetAudit] Top文件: {item.bytes / (1024.0 * 1024.0):F2} MB — {item.path}");
            }
        }
    }
}
