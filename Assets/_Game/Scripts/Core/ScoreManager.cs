using System;
using UnityEngine;
using MoleShot.Config;

namespace MoleShot.Core
{
    /// <summary>
    /// Tracks score, consecutive-hit streak, and combo multiplier.
    /// Broadcasts changes via static events so any UI component can listen
    /// without a direct reference to ScoreManager.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        // ── Events ────────────────────────────────────────────────────────────
        /// <summary>
        /// Fired after every score change.
        /// Args: total score, points earned this hit, current multiplier.
        /// </summary>
        public static event Action<int, int, float> OnScoreChanged;

        /// <summary>Fired when a miss resets the combo streak.</summary>
        public static event Action OnComboReset;

        /// <summary>
        /// Fired the moment the combo multiplier steps up to a new value.
        /// Arg = the new multiplier (1.5, 2.0, 2.5 … MaxComboMultiplier).
        /// Use this for audio — it fires only on multiplier changes, not every hit.
        /// </summary>
        public static event Action<float> OnComboLevelUp;

        /// <summary>
        /// Fired on EVERY consecutive hit once the streak reaches
        /// <see cref="GameConfig.ComboStartThreshold"/>.
        /// Args: consecutiveHits, currentMultiplier.
        /// Use this for the announcer UI so it fires continuously at max multiplier.
        /// </summary>
        public static event Action<int, float> OnComboStreak;

        // ── State ─────────────────────────────────────────────────────────────
        public int   TotalScore       { get; private set; }
        public float ComboMultiplier  { get; private set; } = 1f;
        public int   ConsecutiveHits  { get; private set; }

        // ── Inspector References ──────────────────────────────────────────────
        [SerializeField] private GameConfig config;

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Registers a successful hit. Applies the current combo multiplier,
        /// then updates the multiplier based on the streak.
        /// </summary>
        public void RegisterHit(int baseScore)
        {
            ConsecutiveHits++;

            float prevMultiplier = ComboMultiplier;

            // Recompute multiplier: every N consecutive hits beyond the threshold,
            // bump the multiplier by one step, capped at MaxComboMultiplier.
            if (ConsecutiveHits >= config.ComboStartThreshold)
            {
                int stepsAboveThreshold = (ConsecutiveHits - config.ComboStartThreshold) + 1;
                float earned = 1f + stepsAboveThreshold * config.ComboMultiplierStep;
                ComboMultiplier = Mathf.Min(earned, config.MaxComboMultiplier);
            }

            int pointsEarned = Mathf.RoundToInt(baseScore * ComboMultiplier);
            TotalScore      += pointsEarned;

            OnScoreChanged?.Invoke(TotalScore, pointsEarned, ComboMultiplier);

            // Fire every hit while in a streak (drives the announcer continuously).
            if (ConsecutiveHits >= config.ComboStartThreshold)
                OnComboStreak?.Invoke(ConsecutiveHits, ComboMultiplier);

            // Fire level-up only when the multiplier actually stepped up (drives audio pitch).
            if (ComboMultiplier > prevMultiplier)
                OnComboLevelUp?.Invoke(ComboMultiplier);
        }

        /// <summary>
        /// Registers a miss. Resets the consecutive-hit streak and multiplier.
        /// </summary>
        public void RegisterMiss()
        {
            bool hadCombo = ConsecutiveHits >= config.ComboStartThreshold;
            ConsecutiveHits = 0;
            ComboMultiplier = 1f;

            if (hadCombo)
                OnComboReset?.Invoke();
        }

        /// <summary>Resets all state for a new session.</summary>
        public void Reset()
        {
            TotalScore      = 0;
            ConsecutiveHits = 0;
            ComboMultiplier = 1f;
        }
    }
}
