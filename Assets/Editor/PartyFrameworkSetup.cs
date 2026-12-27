using System.Collections.Generic;
using System.IO;
using GameJam.Core;
using GameJam.Multiplayer;
using GameJam.Party;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameJam.Editor
{
    public static class PartyFrameworkSetup
    {
        private const string PrefabDir = "Assets/Prefabs";
        private const string MaterialDir = "Assets/Materials";
        private const string PlayerPrefabPath = "Assets/Prefabs/PartyPlayer.prefab";
        private const string NetworkPrefabsListPath = "Assets/Prefabs/DefaultNetworkPrefabs.asset";
        private const string ScenePath = "Assets/Scenes/PartyFramework.unity";

        [MenuItem("GameJam/Setup Party Framework Scene (一键搭建联机框架场景)", false, 2)]
        public static void SetupPartyFrameworkScene()
        {
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(MaterialDir);
            Directory.CreateDirectory("Assets/Scenes");

            Material floorMat = CreateOrUpdateMaterial("Assets/Materials/ArenaFloor.mat", new Color(0.16f, 0.19f, 0.26f));
            Material wallMat = CreateOrUpdateMaterial("Assets/Materials/ArenaWall.mat", new Color(0.28f, 0.34f, 0.46f));
            Material playerBaseMat = CreateOrUpdateMaterial("Assets/Materials/PartyPlayerBase.mat", Color.white);

            // 1. Create or update PartyPlayer prefab
            GameObject playerPrefabAsset = CreateOrUpdatePlayerPrefab(playerBaseMat);
            PartyPlayerController playerControllerPrefab = playerPrefabAsset.GetComponent<PartyPlayerController>();

            // 2. Create or update NetworkPrefabsList asset
            NetworkPrefabsList prefabsList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetworkPrefabsListPath);
            if (prefabsList == null)
            {
                prefabsList = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(prefabsList, NetworkPrefabsListPath);
            }

            if (!prefabsList.Contains(playerPrefabAsset))
            {
                prefabsList.Add(new NetworkPrefab { Prefab = playerPrefabAsset });
                EditorUtility.SetDirty(prefabsList);
            }

            // 3. Create clean PartyFramework scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Configure top-down angled camera for 6-8 player party arena
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(0f, 17f, -15f);
                mainCam.transform.rotation = Quaternion.Euler(48f, 0f, 0f);
                mainCam.backgroundColor = new Color(0.08f, 0.10f, 0.15f);
                mainCam.clearFlags = CameraClearFlags.SolidColor;
            }

            // Build Starter Arena (floor + 4 low boundary walls + 4 corner pillars)
            GameObject arenaRoot = new GameObject("StarterArena");

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "ArenaFloor";
            floor.transform.SetParent(arenaRoot.transform);
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(2f, 1f, 2f); // 20x20 units
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            CreateArenaBox("Wall_North", arenaRoot.transform, new Vector3(0f, 0.5f, 10.25f), new Vector3(21f, 1f, 0.5f), wallMat);
            CreateArenaBox("Wall_South", arenaRoot.transform, new Vector3(0f, 0.5f, -10.25f), new Vector3(21f, 1f, 0.5f), wallMat);
            CreateArenaBox("Wall_East", arenaRoot.transform, new Vector3(10.25f, 0.5f, 0f), new Vector3(0.5f, 1f, 20f), wallMat);
            CreateArenaBox("Wall_West", arenaRoot.transform, new Vector3(-10.25f, 0.5f, 0f), new Vector3(0.5f, 1f, 20f), wallMat);

            CreateArenaBox("CenterMarker", arenaRoot.transform, new Vector3(0f, 0.06f, 0f), new Vector3(2.4f, 0.12f, 2.4f), wallMat);

            // Create Core Systems object
            GameObject coreRoot = new GameObject("GameJamCore");
            coreRoot.AddComponent<GameManager>();
            coreRoot.AddComponent<AudioManager>();
            coreRoot.AddComponent<SceneLoader>();
            coreRoot.AddComponent<PartyAssetLoader>();

            // Create NetworkManager + UnityTransport (WebSocket enabled for WebGL)
            GameObject netRoot = new GameObject("NetworkManager");
            NetworkManager netManager = netRoot.AddComponent<NetworkManager>();
            UnityTransport transport = netRoot.AddComponent<UnityTransport>();
            transport.UseWebSockets = true;

            netManager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = null // Spawned explicitly by PartyLobbyManager for unified Human+Bot slots
            };
            netManager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabsList);

            // Create Party Session + UI
            GameObject sessionObj = new GameObject("PartyNetworkSession");
            sessionObj.AddComponent<PartyNetworkSession>();
            sessionObj.AddComponent<PartyStarterUI>();

            // Create PartyLobbyManager (NetworkObject in scene)
            GameObject lobbyObj = new GameObject("PartyLobbyManager");
            lobbyObj.AddComponent<NetworkObject>();
            PartyLobbyManager lobbyManager = lobbyObj.AddComponent<PartyLobbyManager>();
            SerializedObject lobbySo = new SerializedObject(lobbyManager);
            lobbySo.FindProperty("playerPrefab").objectReferenceValue = playerControllerPrefab;
            lobbySo.ApplyModifiedPropertiesWithoutUndo();

            // Save scene & set as build scene #0
            EditorSceneManager.SaveScene(scene, ScenePath);
            SetPrimaryBuildScene(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[PartyFrameworkSetup] Party framework scene ready: {ScenePath}");
        }

        /// <summary>
        /// CLI entry point:
        /// Unity -quit -batchmode -projectPath . -executeMethod GameJam.Editor.PartyFrameworkSetup.SetupCLI
        /// </summary>
        public static void SetupCLI()
        {
            SetupPartyFrameworkScene();
        }

        private static GameObject CreateOrUpdatePlayerPrefab(Material baseMat)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            temp.name = "PartyPlayer";
            temp.GetComponent<Renderer>().sharedMaterial = baseMat;
            temp.AddComponent<NetworkObject>();
            temp.AddComponent<NetworkTransform>();
            temp.AddComponent<PartyPlayerController>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, PlayerPrefabPath);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static Material CreateOrUpdateMaterial(string assetPath, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateArenaBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void SetPrimaryBuildScene(string primaryScenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(primaryScenePath, true)
            };

            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (!string.Equals(existing.path, primaryScenePath))
                {
                    scenes.Add(existing);
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
