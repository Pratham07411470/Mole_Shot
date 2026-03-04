using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MoleShot.Config;

namespace MoleShot.Ball
{
    /// <summary>
    /// Multi-ball pool that eliminates the "stuck waiting" feeling.
    ///
    /// How it works:
    ///   • One ball always sits at <see cref="spawnPoint"/> ready to fire.
    ///   • When the player shoots, that ball becomes a fully independent
    ///     in-flight projectile — it is no longer tracked by the pool.
    ///   • After <see cref="GameConfig.RespawnDelay"/> seconds a fresh ball appears at
    ///     the spawn point from the free queue, regardless of whether any
    ///     previous balls are still in flight.
    ///   • When in-flight balls eventually return (hit / timeout) they
    ///     go back to the free queue — they do NOT disturb the spawn-point ball.
    ///
    /// Result: the player can shoot every RespawnDelay seconds
    /// and never has to wait for a previous ball to come back first.
    /// </summary>
    public class BallPool : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private GameConfig     config;
        [SerializeField] private BallProjectile ballPrefab;

        [Tooltip("The world-space point where the ready ball sits between shots.")]
        [SerializeField] private Transform spawnPoint;

        [Tooltip("How many balls to pre-warm. Increase if many balls can be in flight simultaneously.")]
        [SerializeField] private int preWarmCount = 6;

        // Timing values are read from GameConfig so they are tunable in one place.
        public float RespawnDelay  => config != null ? config.RespawnDelay  : 2f;
        public float MaxFlightTime => config != null ? config.MaxFlightTime : 5f;

        // ── State ─────────────────────────────────────────────────────────────
        private BallProjectile _readyBall;                        // at spawn point, ready to fire
        private readonly Queue<BallProjectile> _freePool = new(); // inactive balls waiting to respawn
        private Coroutine _respawnCoroutine;
        private float     _lastShotTime = -1f;

        // ── Public read-only state ────────────────────────────────────────────
        /// <summary>True when a ball is waiting at the spawn point and can be launched.</summary>
        public bool HasReadyBall => _readyBall != null;

        /// <summary>Seconds elapsed since the last shot (0 if never shot or ball already respawned).</summary>
        public float TimeSinceLastShot =>
            !HasReadyBall && _lastShotTime >= 0f ? Time.time - _lastShotTime : 0f;

        /// <summary>
        /// 0-to-1 fraction of <see cref="RespawnDelay"/> elapsed after the last shot.
        /// At 1.0 the next ball is about to appear. Use this to drive a cooldown bar.
        /// </summary>
        public float RespawnFraction =>
            !HasReadyBall && RespawnDelay > 0f
                ? Mathf.Clamp01(TimeSinceLastShot / RespawnDelay)
                : 0f;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake()
        {
            // Pre-warm the free queue.
            for (int i = 0; i < preWarmCount; i++)
            {
                BallProjectile b = CreateBall();
                b.gameObject.SetActive(false);
                _freePool.Enqueue(b);
            }

            // Place the first ready ball immediately.
            PlaceReadyBall();
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the ready ball so it can be launched. Returns <c>null</c> if
        /// the spawn point is still on cooldown (no ball available yet).
        /// </summary>
        public BallProjectile Get()
        {
            if (_readyBall == null) return null;

            BallProjectile ball = _readyBall;
            _readyBall     = null;
            _lastShotTime  = Time.time;

            // Schedule the next ball after RespawnDelay — independently of
            // whether this ball has returned yet.
            if (_respawnCoroutine != null) StopCoroutine(_respawnCoroutine);
            _respawnCoroutine = StartCoroutine(RespawnRoutine());

            return ball;
        }

        /// <summary>
        /// Receives an in-flight ball back (hit / miss / timeout).
        /// The ball is deactivated and queued for reuse — it does NOT replace
        /// or affect the ball currently sitting at the spawn point.
        /// </summary>
        public void Return(BallProjectile ball)
        {
            if (ball == _readyBall) return; // safety: never reclaim the ready ball
            ball.gameObject.SetActive(false);
            _freePool.Enqueue(ball);
        }

        // ── Private helpers ───────────────────────────────────────────────────

        private void PlaceReadyBall()
        {
            // Take from the free queue if available; otherwise create a new ball.
            BallProjectile ball = _freePool.Count > 0 ? _freePool.Dequeue() : CreateBall();

            // Position it at the spawn point BEFORE activating so it appears correctly.
            ball.transform.position = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            ball.transform.rotation = Quaternion.identity;
            ball.gameObject.SetActive(true);
            // isKinematic = true is guaranteed:
            //   • New balls: set in BallProjectile.Awake.
            //   • Reused balls: set by BallProjectile.ReturnToPool before Return() is called.

            _readyBall = ball;
        }

        private BallProjectile CreateBall()
        {
            Vector3 pos = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            BallProjectile b = Instantiate(ballPrefab, pos, Quaternion.identity);
            b.Pool = this;
            return b;
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(RespawnDelay);
            PlaceReadyBall();
            _respawnCoroutine = null;
        }
    }
}
