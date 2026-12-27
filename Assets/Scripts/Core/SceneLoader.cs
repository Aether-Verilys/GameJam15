using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameJam.Core
{
    /// <summary>
    /// Simple scene loader helper for GameJam flow transitions.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        public bool IsLoading { get; private set; }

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

        public void LoadScene(string sceneName, Action onLoaded = null)
        {
            if (IsLoading || string.IsNullOrEmpty(sceneName)) return;
            StartCoroutine(LoadSceneAsyncRoutine(sceneName, onLoaded));
        }

        public void ReloadCurrentScene(Action onLoaded = null)
        {
            LoadScene(SceneManager.GetActiveScene().name, onLoaded);
        }

        public void LoadNextScene(Action onLoaded = null)
        {
            int nextIndex = (SceneManager.GetActiveScene().buildIndex + 1) % SceneManager.sceneCountInBuildSettings;
            if (IsLoading) return;
            StartCoroutine(LoadSceneByIndexAsyncRoutine(nextIndex, onLoaded));
        }

        private IEnumerator LoadSceneAsyncRoutine(string sceneName, Action onLoaded)
        {
            IsLoading = true;
            Time.timeScale = 1f;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone)
            {
                yield return null;
            }
            IsLoading = false;
            onLoaded?.Invoke();
        }

        private IEnumerator LoadSceneByIndexAsyncRoutine(int buildIndex, Action onLoaded)
        {
            IsLoading = true;
            Time.timeScale = 1f;
            AsyncOperation op = SceneManager.LoadSceneAsync(buildIndex);
            while (op != null && !op.isDone)
            {
                yield return null;
            }
            IsLoading = false;
            onLoaded?.Invoke();
        }
    }
}
