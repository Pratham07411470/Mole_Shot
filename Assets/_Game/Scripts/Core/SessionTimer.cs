using System;
using UnityEngine;
using MoleShot.Config;

namespace MoleShot.Core
{
    /// <summary>
    /// Counts down from <see cref="GameConfig.SessionDuration"/> and broadcasts
    /// tick and expiry events. Deliberately decoupled — does not know about
    /// GameManager; GameManager subscribes to <see cref="OnTimerExpired"/>.
    /// </summary>
    public class SessionTimer : MonoBehaviour
    {
        // ── Events ────────────────────────────────────────────────────────────
        /// <summary>Fired every frame while the timer is running. Arg = remaining seconds.</summary>
        public static event Action<float> OnTimerTick;

        /// <summary>Fired exactly once when the countdown reaches zero.</summary>
        public static event Action OnTimerExpired;

        // ── State ─────────────────────────────────────────────────────────────
        public float RemainingTime { get; private set; }
        public bool  IsRunning     { get; private set; }

        // ── Inspector References ──────────────────────────────────────────────
        [SerializeField] private GameConfig config;

        // ── Public API ────────────────────────────────────────────────────────

        public void StartTimer()
        {
            RemainingTime = config.SessionDuration;
            IsRunning     = true;
        }

        public void StopTimer()
        {
            IsRunning = false;
        }

        public void ResetTimer()
        {
            StopTimer();
            RemainingTime = config.SessionDuration;
        }

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Update()
        {
            if (!IsRunning) return;

            RemainingTime -= Time.deltaTime;

            if (RemainingTime <= 0f)
            {
                RemainingTime = 0f;
                IsRunning     = false;
                OnTimerTick?.Invoke(0f);
                OnTimerExpired?.Invoke();
                return;
            }

            OnTimerTick?.Invoke(RemainingTime);
        }
    }
}
