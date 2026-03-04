using UnityEngine;

namespace MoleShot.Config
{
    /// <summary>
    /// Central ScriptableObject containing all tunable gameplay parameters.
    /// Modify values in the Inspector — no code changes required for tuning.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "MoleShot/GameConfig", order = 0)]
    public class GameConfig : ScriptableObject
    {
        // ── Session ──────────────────────────────────────────────────────────
        [Header("Session")]
        [Tooltip("Total session duration in seconds (45–60 recommended).")]
        public float SessionDuration = 60f;

        // ── Ball / Shooting ───────────────────────────────────────────────────
        [Header("Ball – Shooting")]
        [Tooltip("Multiplier applied to normalized swipe delta to get world-space launch speed.")]
        public float SwipeVelocityMultiplier = 14f;

        [Tooltip("Maximum launch speed regardless of swipe magnitude.")]
        public float MaxLaunchSpeed = 22f;

        [Tooltip("Minimum launch speed; prevents accidental micro-taps from launching.")]
        public float MinLaunchSpeed = 5f;

        [Tooltip("Fraction of the forward swipe that contributes to vertical (Y) launch component.")]
        [Range(0.1f, 1f)]
        public float VerticalLaunchRatio = 0.55f;

        [Tooltip("Minimum pixel distance a touch must travel to be considered a swipe.")]
        public float MinSwipePixels = 30f;

        [Tooltip("Seconds after firing before the next ball appears at the spawn point.")]
        public float RespawnDelay = 2f;

        [Tooltip("Seconds an in-flight ball is allowed to travel. " +
                 "This is the only timer that returns the ball to the pool — " +
                 "ground contact fires the miss event but does not cut the flight short.")]
        public float MaxFlightTime = 5f;

        // ── Trajectory Preview ────────────────────────────────────────────────
        [Header("Trajectory Preview")]
        [Tooltip("Number of points drawn on the trajectory arc. Higher = smoother.")]
        [Range(10, 60)]
        public int TrajectoryPointCount = 40;

        [Tooltip("Time step (seconds) between each trajectory preview point.")]
        [Range(0.01f, 0.1f)]
        public float TrajectoryTimeStep = 0.05f;

        // ── Mole – Normal ─────────────────────────────────────────────────────
        [Header("Mole – Normal")]
        [Tooltip("Seconds the normal mole stays fully visible and hittable.")]
        public float NormalVisibilityDuration = 2.0f;

        [Tooltip("Units per second the normal mole rises/descends.")]
        public float NormalRiseSpeed = 5f;

        [Tooltip("Score awarded for hitting a normal mole.")]
        public int NormalScoreValue = 100;

        // ── Mole – Fast ───────────────────────────────────────────────────────
        [Header("Mole – Fast")]
        [Tooltip("Seconds the fast mole stays fully visible. Shorter window = harder.")]
        public float FastVisibilityDuration = 0.75f;

        [Tooltip("Units per second the fast mole rises/descends.")]
        public float FastRiseSpeed = 9f;

        [Tooltip("Score awarded for hitting a fast mole.")]
        public int FastScoreValue = 250;

        // ── Spawning ──────────────────────────────────────────────────────────
        [Header("Spawning")]
        [Tooltip("Seconds between spawn attempts at session start.")]
        public float InitialSpawnInterval = 2.5f;

        [Tooltip("Minimum achievable spawn interval (progressive difficulty floor).")]
        public float MinimumSpawnInterval = 0.7f;

        [Tooltip("How many seconds are shaved off the spawn interval per real second elapsed.")]
        public float SpawnRateAcceleration = 0.04f;

        [Tooltip("0–1 probability that a spawned mole is a Fast Mole.")]
        [Range(0f, 1f)]
        public float FastMoleChance = 0.30f;

        // ── Combo / Streak ────────────────────────────────────────────────────
        [Header("Combo / Streak")]
        [Tooltip("Number of consecutive hits required before the combo multiplier starts increasing.")]
        public int ComboStartThreshold = 3;

        [Tooltip("Amount added to the multiplier each time the combo threshold is crossed.")]
        [Range(0.1f, 2f)]
        public float ComboMultiplierStep = 0.5f;

        [Tooltip("Maximum combo multiplier cap.")]
        public float MaxComboMultiplier = 4f;
    }
}
