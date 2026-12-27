using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace GameJam.Editor
{
    /// <summary>
    /// Initializes Unity Addressables for WebGL on-demand streaming (>80MB asset budgets).
    /// Uses relative Remote.LoadPath ("ServerData/[BuildTarget]") so it works with zero CORS on
    /// localhost, GitHub Pages, Vercel, and itch.io — and can be pointed to Cloudflare R2 in one line.
    /// </summary>
    public static class AddressablesSetup
    {
        private const string RemoteGroupName = "Remote_OnDemand";
        private const string RemoteBuildPathValue = "ServerData/[BuildTarget]";
        private const string RemoteLoadPathValue = "ServerData/[BuildTarget]";

        [MenuItem("GameJam/Assets/Setup Addressables for WebGL (初始化按需分包)", false, 39)]
        public static void SetupAddressables()
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                settings = AddressableAssetSettings.Create(
                    AddressableAssetSettingsDefaultObject.kDefaultConfigFolder,
                    AddressableAssetSettingsDefaultObject.kDefaultConfigAssetName,
                    createDefaultGroups: true,
                    isPersisted: true);
                AddressableAssetSettingsDefaultObject.Settings = settings;
            }

            // Configure default profile so remote bundles build & load via relative ServerData/WebGL
            string profileId = settings.activeProfileId;
            settings.profileSettings.SetValue(profileId, AddressableAssetSettings.kRemoteBuildPath, RemoteBuildPathValue);
            settings.profileSettings.SetValue(profileId, AddressableAssetSettings.kRemoteLoadPath, RemoteLoadPathValue);

            settings.BuildRemoteCatalog = true;
            settings.RemoteCatalogBuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
            settings.RemoteCatalogLoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);

            // Create or configure Remote_OnDemand group (LZ4 + PackTogetherByLabel)
            AddressableAssetGroup remoteGroup = settings.FindGroup(RemoteGroupName);
            if (remoteGroup == null)
            {
                var schemas = new List<AddressableAssetGroupSchema>
                {
                    ScriptableObject.CreateInstance<BundledAssetGroupSchema>(),
                    ScriptableObject.CreateInstance<ContentUpdateGroupSchema>()
                };
                remoteGroup = settings.CreateGroup(RemoteGroupName, setAsDefaultGroup: false, readOnly: false, postEvent: true, schemasToCopy: schemas);
            }

            BundledAssetGroupSchema bundledSchema = remoteGroup.GetSchema<BundledAssetGroupSchema>();
            if (bundledSchema == null)
            {
                bundledSchema = remoteGroup.AddSchema<BundledAssetGroupSchema>();
            }

            bundledSchema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
            bundledSchema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
            bundledSchema.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
            bundledSchema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogetherByLabel;
            bundledSchema.UseAssetBundleCache = true;

            // Add starter labels so developers can immediately tag heavy assets by mini-game/category
            EnsureLabel(settings, "map_01");
            EnsureLabel(settings, "map_02");
            EnsureLabel(settings, "audio_bgm");
            EnsureLabel(settings, "skins");

            EditorUtility.SetDirty(remoteGroup);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "[AddressablesSetup] Addressables 初始化完成！\n" +
                $"  - 远端按需分组: {RemoteGroupName} (LZ4 + PackTogetherByLabel)\n" +
                $"  - BuildPath / LoadPath: {RemoteLoadPathValue} (相对路径，零跨域)\n" +
                "  - 使用方式: 将重资产(地图/大模型/BGM)勾选 Addressable 拖入 Remote_OnDemand 分组并打上标签(如 map_01)。");
        }

        public static void SetupCLI()
        {
            SetupAddressables();
        }

        private static void EnsureLabel(AddressableAssetSettings settings, string label)
        {
            if (!settings.GetLabels().Contains(label))
            {
                settings.AddLabel(label);
            }
        }
    }
}
