using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MoleShot.Core;

namespace MoleShot.UI
{
    /// <summary>
    /// Game-over overlay. Appears when <see cref="GameManager.OnGameOver"/> fires,
    /// displaying the final score and a restart button.
    /// </summary>
    public class GameOverPanel : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private GameObject    panelRoot;
        [SerializeField] private TextMeshProUGUI finalScoreLabel;
        [SerializeField] private TextMeshProUGUI highScoreLabel;
        [SerializeField] private Button        restartButton;

        // ── State ─────────────────────────────────────────────────────────────
        private const string HighScoreKey = "MoleShot_HighScore";

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake()
        {
            panelRoot?.SetActive(false);
            restartButton?.onClick.AddListener(HandleRestartClicked);

            // Subscribe here (not OnEnable) so the subscription survives if the canvas
            // is ever toggled active/inactive mid-session. Static events call through
            // regardless of the MonoBehaviour's enabled state, so HandleGameOver will
            // still fire even if this object is temporarily inactive-in-hierarchy.
            GameManager.OnGameStarted += HandleGameStarted;
            GameManager.OnGameOver    += HandleGameOver;
        }

        private void OnDestroy()
        {
            GameManager.OnGameStarted -= HandleGameStarted;
            GameManager.OnGameOver    -= HandleGameOver;
            restartButton?.onClick.RemoveAllListeners();
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private void HandleGameStarted()
        {
            panelRoot?.SetActive(false);
        }

        private void HandleGameOver()
        {
            // Self-heal: if the canvas hosting this panel was accidentally set inactive
            // in the editor, activate it now so the overlay actually appears.
            if (!gameObject.activeInHierarchy)
                gameObject.SetActive(true);

            if (panelRoot == null)
            {
                Debug.LogError("[GameOverPanel] panelRoot is not assigned. " +
                               "Assign the panel child GameObject in the Inspector.", this);
                return;
            }

            int finalScore = FindFirstObjectByType<ScoreManager>()?.TotalScore ?? 0;

            // Persist high score.
            int savedHigh = PlayerPrefs.GetInt(HighScoreKey, 0);
            if (finalScore > savedHigh)
            {
                savedHigh = finalScore;
                PlayerPrefs.SetInt(HighScoreKey, savedHigh);
                PlayerPrefs.Save();
            }

            if (finalScoreLabel != null)
                finalScoreLabel.text = $"SCORE\n{finalScore:N0}";

            if (highScoreLabel != null)
                highScoreLabel.text = $"BEST  {savedHigh:N0}";

            panelRoot?.SetActive(true);
        }

        private void HandleRestartClicked()
        {
            // Skip the splash on the reload so the player goes straight to the menu.
            SplashController.SkipSplash = true;
            GameManager.Instance?.RestartGame();
        }
    }
}
