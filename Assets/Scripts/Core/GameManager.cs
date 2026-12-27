using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameJam.Core
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        GameOver,
        Victory
    }

    /// <summary>
    /// Lightweight GameJam GameManager singleton with state machine and WebGL-safe lifecycle helpers.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Initial State")]
        [SerializeField] private GameState initialState = GameState.Title;

        public GameState CurrentState { get; private set; }
        public event Action<GameState, GameState> OnStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            CurrentState = initialState;
        }

        public void SetState(GameState newState)
        {
            if (CurrentState == newState)
            {
                return;
            }

            GameState previous = CurrentState;
            CurrentState = newState;
            Time.timeScale = (newState == GameState.Paused) ? 0f : 1f;
            OnStateChanged?.Invoke(previous, newState);
        }

        public void StartGame()
        {
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }

        public void TriggerGameOver()
        {
            SetState(GameState.GameOver);
        }

        public void TriggerVictory()
        {
            SetState(GameState.Victory);
        }

        public void RestartCurrentScene()
        {
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            Scene active = SceneManager.GetActiveScene();
            SceneManager.LoadScene(active.buildIndex);
        }

        public void QuitOrReturnToTitle()
        {
            Time.timeScale = 1f;
#if UNITY_WEBGL && !UNITY_EDITOR
            // Browsers do not support closing the tab from WebGL; return to Title instead.
            SetState(GameState.Title);
#elif UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
