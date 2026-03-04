using UnityEngine;
using TMPro;
using MoleShot.Core;

namespace MoleShot.UI
{
    /// <summary>
    /// Heads-up display. Subscribes to static events and updates UI labels.
    /// No direct references to GameManager/ScoreManager at runtime — fully
    /// event-driven so the HUD can be swapped without touching gameplay code.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [Header("Score")]
        [SerializeField] private TextMeshProUGUI scoreLabel;
        [SerializeField] private TextMeshProUGUI comboLabel;

        [Header("Timer")]
        [SerializeField] private TextMeshProUGUI timerLabel;

        [Tooltip("Timer label colour when time is running out.")]
        [SerializeField] private Color urgentColor  = new Color(1f, 0.25f, 0.1f);
        [SerializeField] private Color normalColor  = Color.white;
        [SerializeField] private float urgentThreshold = 10f;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void OnEnable()
        {
            ScoreManager.OnScoreChanged += HandleScoreChanged;
            SessionTimer.OnTimerTick    += HandleTimerTick;
            GameManager.OnGameStarted   += HandleGameStarted;
        }

        private void OnDisable()
        {
            ScoreManager.OnScoreChanged -= HandleScoreChanged;
            SessionTimer.OnTimerTick    -= HandleTimerTick;
            GameManager.OnGameStarted   -= HandleGameStarted;
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private void HandleGameStarted()
        {
            if (scoreLabel != null) scoreLabel.text = "0";
            if (comboLabel != null) comboLabel.gameObject.SetActive(false);
        }

        private void HandleScoreChanged(int total, int lastGain, float multiplier)
        {
            if (scoreLabel != null)
                scoreLabel.text = total.ToString("N0");

            if (comboLabel != null)
            {
                bool showCombo = multiplier > 1f;
                comboLabel.gameObject.SetActive(showCombo);
                if (showCombo)
                    comboLabel.text = $"x{multiplier:F1} COMBO!";
            }
        }

        private void HandleTimerTick(float remaining)
        {
            if (timerLabel == null) return;

            int seconds = Mathf.CeilToInt(remaining);
            timerLabel.text  = seconds.ToString();
            timerLabel.color = remaining <= urgentThreshold ? urgentColor : normalColor;
        }
    }
}
