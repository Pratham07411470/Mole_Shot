using UnityEngine;
using MoleShot.Config;
using MoleShot.Core;
using MoleShot.Input;
using MoleShot.Trajectory;

namespace MoleShot.Ball
{
    /// <summary>
    /// Bridges swipe input → world-space launch velocity → ball launch.
    /// Also drives the trajectory preview during the drag phase.
    ///
    /// Swipe-to-velocity mapping:
    ///   1. Normalise screen delta by screen height (so the mapping is
    ///      resolution-independent on any portrait device).
    ///   2. X component → world X (lateral).
    ///      Y component → world Z (forward) AND world Y (vertical, scaled by
    ///      VerticalLaunchRatio so the ball arcs upward rather than tunnelling).
    ///   3. Clamp the resulting magnitude between MinLaunchSpeed and MaxLaunchSpeed.
    /// </summary>
    public class BallLauncher : MonoBehaviour
    {
        // ── Inspector References ──────────────────────────────────────────────
        [SerializeField] private GameConfig       config;
        [SerializeField] private SwipeInputHandler swipeInput;
        [SerializeField] private TrajectoryPreview trajectoryPreview;
        [SerializeField] private BallPool          ballPool;

        [Tooltip("World-space position where the ball spawns (bottom-centre of play area).")]
        [SerializeField] private Transform ballSpawnPoint;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void OnEnable()
        {
            swipeInput.OnSwipeUpdated  += HandleSwipeUpdated;
            swipeInput.OnSwipeReleased += HandleSwipeReleased;
            swipeInput.OnSwipeStarted  += HandleSwipeStarted;
        }

        private void OnDisable()
        {
            swipeInput.OnSwipeUpdated  -= HandleSwipeUpdated;
            swipeInput.OnSwipeReleased -= HandleSwipeReleased;
            swipeInput.OnSwipeStarted  -= HandleSwipeStarted;
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private void HandleSwipeStarted(Vector2 _)
        {
            // Nothing to do on press — trajectory appears once we have a delta.
        }

        private void HandleSwipeUpdated(Vector2 startPos, Vector2 currentPos)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
                return;

            // No ball at spawn yet — hide arc; nothing to launch.
            if (!ballPool.HasReadyBall)
            {
                trajectoryPreview.HidePreview();
                return;
            }

            Vector2 screenDelta = currentPos - startPos;
            // Only show preview when swiping upward (positive Y = toward top of screen).
            if (screenDelta.y <= 0f)
            {
                trajectoryPreview.HidePreview();
                return;
            }

            Vector3 velocity = ScreenDeltaToWorldVelocity(screenDelta);
            trajectoryPreview.ShowPreview(ballSpawnPoint.position, velocity);
        }

        private void HandleSwipeReleased(Vector2 screenDelta, float _duration)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Playing)
                return;

            trajectoryPreview.HidePreview();

            // Only launch on upward swipe.
            if (screenDelta.y <= 0f) return;

            Vector3 launchVelocity = ScreenDeltaToWorldVelocity(screenDelta);
            BallProjectile ball    = ballPool.Get();

            if (ball != null)
                ball.Launch(launchVelocity);
        }

        // ── Velocity Mapping ──────────────────────────────────────────────────

        /// <summary>
        /// Converts a raw screen-space swipe delta (pixels) into a world-space
        /// launch velocity vector, resolution-independent and speed-clamped.
        /// </summary>
        private Vector3 ScreenDeltaToWorldVelocity(Vector2 screenDelta)
        {
            // Normalise by screen height → values in [0, ~1] regardless of resolution.
            Vector2 normalised = screenDelta / Screen.height;

            Vector3 worldVelocity = new Vector3(
                normalised.x * config.SwipeVelocityMultiplier,
                Mathf.Abs(normalised.y) * config.VerticalLaunchRatio * config.SwipeVelocityMultiplier,
                normalised.y * config.SwipeVelocityMultiplier
            );

            float speed = Mathf.Clamp(worldVelocity.magnitude,
                                      config.MinLaunchSpeed,
                                      config.MaxLaunchSpeed);

            return worldVelocity.normalized * speed;
        }
    }
}
