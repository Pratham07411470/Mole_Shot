using System;
using UnityEngine;
using MoleShot.Config;
using DG.Tweening;

namespace MoleShot.Mole
{
    /// <summary>
    /// Base mole behaviour. Manages the Hidden → Rising → Visible → Descending
    /// state machine.
    ///
    /// Dynamic positioning: call <see cref="Init"/> with the hole's world Y before
    /// activating so the mole always rises from its own hole regardless of where
    /// the hole is placed in the scene.
    ///
    /// Derived classes (<see cref="FastMoleController"/>) override the three
    /// virtual properties to inject different timing and score values —
    /// the Template Method pattern keeps lifecycle logic in one place.
    /// </summary>
    public class MoleController : MonoBehaviour, IMoleHittable
    {
        // ── Events ────────────────────────────────────────────────────────────
        /// <summary>Fired on successful hit. Args = mole ref, score value.</summary>
        public event Action<MoleController, int> OnMoleHit;

        /// <summary>
        /// Fired when the mole finishes descending — whether hit or expired.
        /// <see cref="MoleHole"/> uses <see cref="WasHit"/> to distinguish the two cases.
        /// </summary>
        public event Action<MoleController> OnMoleExpired;

        /// <summary>Scene-wide static version of OnMoleHit for feedback systems.</summary>
        public static event Action<MoleController, int> StaticOnMoleHit;

        /// <summary>Scene-wide static version of OnMoleExpired.</summary>
        public static event Action<MoleController> StaticOnMoleExpired;

        /// <summary>Fired the moment a mole finishes rising and becomes hittable.</summary>
        public static event Action<MoleController> StaticOnMoleAppeared;

        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] protected GameConfig config;

        [Tooltip("The root transform that moves up/down (can be the same as this transform).")]
        [SerializeField] private Transform moleBody;

        [Tooltip("Y offset below the hole surface where the mole hides (negative = underground).")]
        [SerializeField] private float hiddenYOffset = -1.5f;

        [Tooltip("Y offset above the hole surface the mole rises to when visible.")]
        [SerializeField] private float visibleYOffset = 0.3f;

        // ── State ─────────────────────────────────────────────────────────────
        public MoleState CurrentState { get; private set; } = MoleState.Hidden;

        /// <summary>True if a ball successfully hit this mole in the current activation.</summary>
        public bool WasHit => _hitRegistered;

        // ── Private ───────────────────────────────────────────────────────────
        private float    _hiddenY;
        private float    _visibleY;
        private bool     _initialized;
        private bool     _hitRegistered;
        private Sequence _sequence;
        private Sequence _idleSequence; // looping scale-pulse while Visible

        // ── Template Method properties (overridden by FastMoleController) ─────
        protected virtual float VisibilityDuration => config.NormalVisibilityDuration;
        protected virtual float RiseSpeed          => config.NormalRiseSpeed;
        protected virtual int   ScoreValue         => config.NormalScoreValue;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void OnEnable()
        {
            // Reset state each time the mole is taken from the pool.
            _hitRegistered = false;
            CurrentState   = MoleState.Hidden;

            // Snap body underground (safe to call only after Init has set _hiddenY).
            if (_initialized && moleBody != null)
                SnapToHidden();
        }

        private void OnDisable()
        {
            // Kill any running tween so it doesn't fire callbacks after deactivation.
            _sequence?.Kill(complete: false);
            _sequence = null;
            StopIdleAnim();
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Computes the hidden/visible Y positions from the hole's world-space Y
        /// plus the configured offsets. Call this before every <see cref="Activate"/>
        /// so the mole always rises from the correct hole even if holes are repositioned.
        /// </summary>
        public void Init(float holeSurfaceY)
        {
            _hiddenY     = holeSurfaceY + hiddenYOffset;
            _visibleY    = holeSurfaceY + visibleYOffset;
            _initialized = true;

            // Snap immediately so the prefab isn't visible at the wrong height.
            if (moleBody != null) SnapToHidden();
        }

        /// <summary>Starts the rise → visible → descend lifecycle via DOTween.</summary>
        public void Activate()
        {
            if (CurrentState != MoleState.Hidden) return;
            _hitRegistered = false;

            float distance    = Mathf.Abs(_visibleY - _hiddenY);
            float riseDuration = distance / Mathf.Max(0.01f, RiseSpeed);

            _sequence = DOTween.Sequence()
                .AppendCallback(() => SetState(MoleState.Rising))
                .Append(moleBody.DOMoveY(_visibleY, riseDuration).SetEase(Ease.OutBack))
                .AppendCallback(() =>
                {
                    SetState(MoleState.Visible);
                    StartIdleAnim();
                    StaticOnMoleAppeared?.Invoke(this);
                })
                .AppendInterval(VisibilityDuration)
                .AppendCallback(() =>
                {
                    StopIdleAnim();
                    SetState(MoleState.Descending);
                })
                .Append(moleBody.DOMoveY(_hiddenY, riseDuration * 0.65f).SetEase(Ease.InBack))
                .AppendCallback(FireExpired);
        }

        /// <summary>Immediately snaps the mole underground (called on GameOver).</summary>
        public void ForceHide()
        {
            _sequence?.Kill(complete: false);
            _sequence = null;
            StopIdleAnim();

            SetState(MoleState.Hidden);
            if (moleBody != null) SnapToHidden();
        }

        // ── IMoleHittable ─────────────────────────────────────────────────────

        /// <inheritdoc/>
        public bool TryRegisterHit()
        {
            if (CurrentState != MoleState.Visible || _hitRegistered) return false;

            _hitRegistered = true;

            // Kill the visibility sequence so the mole doesn't wait.
            _sequence?.Kill(complete: false);
            _sequence = null;

            // Stop idle animation and snap scale back before firing hit events
            // so HitFeedbackView's DOPunchScale starts from a clean scale.
            StopIdleAnim();

            OnMoleHit?.Invoke(this, ScoreValue);
            StaticOnMoleHit?.Invoke(this, ScoreValue);

            // Fast descent after being hit.
            float descDistance = Mathf.Abs(moleBody.position.y - _hiddenY);
            float descDuration = Mathf.Max(0.1f, descDistance / (RiseSpeed * 1.5f));

            SetState(MoleState.Descending);
            _sequence = DOTween.Sequence()
                .Append(moleBody.DOMoveY(_hiddenY, descDuration).SetEase(Ease.InQuad))
                .AppendCallback(FireExpired);

            return true;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void SetState(MoleState newState) => CurrentState = newState;

        private void SnapToHidden()
        {
            Vector3 p = moleBody.position;
            p.y = _hiddenY;
            moleBody.position = p;
        }

        private void FireExpired()
        {
            SetState(MoleState.Hidden);
            OnMoleExpired?.Invoke(this);
            StaticOnMoleExpired?.Invoke(this);
        }

        // ── Idle Animation ────────────────────────────────────────────────────

        /// <summary>
        /// Starts a gentle scale-pulse loop while the mole is visible.
        /// Uses only localScale so it never conflicts with the position tweens
        /// in the main lifecycle sequence.
        /// </summary>
        private void StartIdleAnim()
        {
            _idleSequence?.Kill(complete: false);
            _idleSequence = DOTween.Sequence()
                .Append(moleBody.DOScale(Vector3.one * 1.07f, 0.3f).SetEase(Ease.InOutSine))
                .Append(moleBody.DOScale(Vector3.one,         0.3f).SetEase(Ease.InOutSine))
                .SetLoops(-1, LoopType.Restart);
        }

        /// <summary>
        /// Kills the idle loop and instantly resets scale to 1,1,1 so subsequent
        /// tweens (hit punch, descent) start from a known base.
        /// </summary>
        private void StopIdleAnim()
        {
            _idleSequence?.Kill(complete: false);
            _idleSequence = null;
            if (moleBody != null) moleBody.localScale = Vector3.one;
        }
    }
}
