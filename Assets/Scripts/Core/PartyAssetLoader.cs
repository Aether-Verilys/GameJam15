using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace GameJam.Core
{
    /// <summary>
    /// Simple Addressables wrapper for on-demand WebGL asset/scene streaming (>80MB asset budgets).
    /// Tracks loaded handles so assets can be released between mini-game rounds to keep browser RAM low.
    /// </summary>
    public class PartyAssetLoader : MonoBehaviour
    {
        public static PartyAssetLoader Instance { get; private set; }

        private readonly Dictionary<string, AsyncOperationHandle> loadedHandles = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                ReleaseAll();
                Instance = null;
            }
        }

        /// <summary>
        /// Checks how many bytes need to be downloaded for a key or label (0 if already cached in browser).
        /// </summary>
        public async Task<long> GetDownloadSizeBytesAsync(string keyOrLabel)
        {
            AsyncOperationHandle<long> handle = Addressables.GetDownloadSizeAsync(keyOrLabel);
            long size = await handle.Task;
            Addressables.Release(handle);
            return size;
        }

        /// <summary>
        /// Pre-downloads a remote bundle group (e.g. label "map_01") with 0..1 progress callback.
        /// </summary>
        public async Task<bool> PreloadDependenciesAsync(string keyOrLabel, Action<float> onProgress = null)
        {
            AsyncOperationHandle handle = Addressables.DownloadDependenciesAsync(keyOrLabel, autoReleaseHandle: false);
            while (!handle.IsDone)
            {
                onProgress?.Invoke(handle.PercentComplete);
                await Task.Yield();
            }

            onProgress?.Invoke(1f);
            bool ok = handle.Status == AsyncOperationStatus.Succeeded;
            if (!ok)
            {
                Debug.LogError($"[PartyAssetLoader] Failed to download dependencies for '{keyOrLabel}': {handle.OperationException}");
            }

            Addressables.Release(handle);
            return ok;
        }

        /// <summary>
        /// Loads an asset by Addressables key/address with optional download progress callback.
        /// </summary>
        public async Task<T> LoadAssetAsync<T>(string address, Action<float> onProgress = null) where T : UnityEngine.Object
        {
            if (loadedHandles.TryGetValue(address, out AsyncOperationHandle existing) && existing.IsValid())
            {
                onProgress?.Invoke(1f);
                return existing.Result as T;
            }

            AsyncOperationHandle<T> handle = Addressables.LoadAssetAsync<T>(address);
            while (!handle.IsDone)
            {
                onProgress?.Invoke(handle.PercentComplete);
                await Task.Yield();
            }

            onProgress?.Invoke(1f);
            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"[PartyAssetLoader] Failed to load asset '{address}': {handle.OperationException}");
                Addressables.Release(handle);
                return null;
            }

            loadedHandles[address] = handle;
            return handle.Result;
        }

        /// <summary>
        /// Instantiates a prefab directly from Addressables. Release with Addressables.ReleaseInstance(go).
        /// </summary>
        public async Task<GameObject> InstantiateAsync(string address, Transform parent = null, Action<float> onProgress = null)
        {
            AsyncOperationHandle<GameObject> handle = Addressables.InstantiateAsync(address, parent);
            while (!handle.IsDone)
            {
                onProgress?.Invoke(handle.PercentComplete);
                await Task.Yield();
            }

            onProgress?.Invoke(1f);
            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"[PartyAssetLoader] Failed to instantiate '{address}': {handle.OperationException}");
                return null;
            }

            return handle.Result;
        }

        /// <summary>
        /// Streams and loads an Addressable scene (e.g., a heavy mini-game arena) with progress callback.
        /// </summary>
        public async Task<SceneInstance?> LoadSceneAsync(string address, LoadSceneMode mode = LoadSceneMode.Single, Action<float> onProgress = null)
        {
            AsyncOperationHandle<SceneInstance> handle = Addressables.LoadSceneAsync(address, mode);
            while (!handle.IsDone)
            {
                onProgress?.Invoke(handle.PercentComplete);
                await Task.Yield();
            }

            onProgress?.Invoke(1f);
            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"[PartyAssetLoader] Failed to load scene '{address}': {handle.OperationException}");
                return null;
            }

            return handle.Result;
        }

        /// <summary>
        /// Releases a previously loaded asset handle to free WebGL memory.
        /// </summary>
        public void Release(string address)
        {
            if (loadedHandles.TryGetValue(address, out AsyncOperationHandle handle))
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                loadedHandles.Remove(address);
            }
        }

        /// <summary>
        /// Releases all cached asset handles (call when transitioning back to Lobby).
        /// </summary>
        public void ReleaseAll()
        {
            foreach (AsyncOperationHandle handle in loadedHandles.Values)
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
            loadedHandles.Clear();
        }
    }
}
