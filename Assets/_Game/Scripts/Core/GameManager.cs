using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoleShot.Config;

namespace MoleShot.Core
{
    /// <summary>
    /// Central game-state authority. Implements a simple enum-driven state machine.
    /// Other systems subscribe to static events rather than holding direct references
    /// to GameManager — keeps coupling unidirectional.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        // ── Singleton ─────────────────────────────────────────────────────────
        public static GameManager Instance { get; private set; }

        // ── State ─────────────────────────────────────────────────────────────
        public GameState CurrentState { get; private set; } = GameState.Idle;

        // ── Events (static so subscribers don't need a GameManager reference) ─
        public static event Action<GameState> OnGameStateChanged;
        public static event Action            OnGameStarted;
        public static event Action            OnGameOver;

        // ── Inspector References ──────────────────────────────────────────────
        [SerializeField] private GameConfig config;
        [SerializeField] private SessionTimer sessionTimer;
        [SerializeField] private ScoreManager scoreManager;

        // ── Unity Lifecycle ───────────────────────────────────────────────────
        private void Awake()
        {
            EnforceSingleton();

            // Cap to 60 fps and disable vSync — prevents the GPU from running flat-out
            // at 120 Hz+ on high-refresh devices, which drains battery and causes heat
            // throttling that makes the game feel worse on low-end devices.
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount  = 0;
        }

        private void Start()
        {
            // Game start is now driven by MainMenuController (tap to play).
            // SplashController → MainMenuController.ShowMenu() → tap → StartGame().
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            SessionTimer.OnTimerExpired -= HandleTimerExpired;
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>Transitions from Idle → Playing. Resets score, starts timer.</summary>
        public void StartGame()
        {
            if (CurrentState == GameState.Playing) return;

            scoreManager.Reset();
            sessionTimer.StartTimer();

            SessionTimer.OnTimerExpired += HandleTimerExpired;

            ChangeState(GameState.Playing);
            OnGameStarted?.Invoke();
        }

        /// <summary>Called when the session timer expires or externally triggered.</summary>
        public void EndGame()
        {
            if (CurrentState != GameState.Playing) return;

            sessionTimer.StopTimer();
            SessionTimer.OnTimerExpired -= HandleTimerExpired;

            ChangeState(GameState.GameOver);
            OnGameOver?.Invoke();
        }

        /// <summary>Reloads the active scene — simplest, safest restart strategy.</summary>
        public void RestartGame()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ── Private Helpers ───────────────────────────────────────────────────

        private void EnforceSingleton()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void ChangeState(GameState newState)
        {
            if (CurrentState == newState) return;
            CurrentState = newState;
            OnGameStateChanged?.Invoke(newState);
        }

        private void HandleTimerExpired() => EndGame();
    }
}
