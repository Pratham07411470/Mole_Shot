using System;
using System.Collections;
using UnityEngine;
using MoleShot.Mole;

namespace MoleShot.Ball
{
    /// <summary>
    /// Controls a single football projectile.
    /// The ball is always active in the scene. Between shots it sits still at the
    /// spawn point with <see cref="Rigidbody.isKinematic"/> = true.
    /// On <see cref="Launch"/> the Rigidbody is unfrozen; on <see cref="ReturnToPool"/>
    /// it is frozen again and <see cref="BallPool"/> snaps it back to the spawn point.
    ///
    /// Hit detection uses an IsTrigger sphere — the mole hit-zone is a trigger collider.
    /// Ground/boundary detection uses OnCollisionEnter — the ground is a solid collider.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class BallProjectile : MonoBehaviour
    {
        // ── Events ────────────────────────────────────────────────────────────
        /// <summary>Fired when the ball is launched (swipe released).</summary>
        public static event Action OnBallLaunched;

        /// <summary>Fired when the ball misses (hits ground or boundary).</summary>
        public static event Action OnBallMissed;

        // ── Pool Reference ────────────────────────────────────────────────────
        /// <summary>Set by <see cref="BallPool"/> at instantiation time.</summary>
        public BallPool Pool { get; set; }

        // ── Components ────────────────────────────────────────────────────────
        private Rigidbody _rb;
        private Coroutine _flightTimeoutCoroutine;

        // ── State ─────────────────────────────────────────────────────────────
        private bool _hasHit;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake()
        {
            _rb              = GetComponent<Rigidbody>();
            _rb.isKinematic  = true; // sit still at spawn point until launched
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Imparts <paramref name="velocity"/> to the Rigidbody, starting projectile flight.
        /// </summary>
        public void Launch(Vector3 velocity)
        {
            _hasHit         = false;
            _rb.isKinematic = false; // unfreeze physics

            _rb.linearVelocity  = velocity;
            OnBallLaunched?.Invoke();

            // Add a gentle backspin for visual realism.
            Vector3 lateralAxis = Vector3.Cross(velocity.normalized, Vector3.up);
            _rb.angularVelocity = lateralAxis * 8f;

            _flightTimeoutCoroutine = StartCoroutine(FlightTimeoutRoutine());
        }

        /// <summary>
        /// Stops physics, clears velocity, and hands the ball back to <see cref="BallPool"/>
        /// which will reposition it at the spawn point.
        /// </summary>
        public void ReturnToPool()
        {
            // Stop the safety-net timeout if still running.
            if (_flightTimeoutCoroutine != null)
            {
                StopCoroutine(_flightTimeoutCoroutine);
                _flightTimeoutCoroutine = null;
            }

            // Freeze physics before repositioning.
            _rb.linearVelocity  = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.isKinematic     = true;

            Pool?.Return(this); // pool snaps position back to spawn point
        }

        // ── Collision / Trigger ───────────────────────────────────────────────

        /// <summary>
        /// Trigger overlap: check whether we hit a mole's hit-zone.
        /// The mole hit-zone collider must implement <see cref="IMoleHittable"/>.
        /// </summary>
        private void OnTriggerEnter(Collider other)
        {
            if (_hasHit) return;

            IMoleHittable hittable = other.GetComponentInParent<IMoleHittable>();
            if (hittable == null) return;

            if (hittable.TryRegisterHit())
            {
                _hasHit = true;
                ReturnToPool();
            }
        }

        /// <summary>
        /// Solid collision: ground or boundary → fire miss event and prevent
        /// duplicate events, but do NOT return to pool here. The ball continues
        /// in flight until <see cref="FlightTimeoutRoutine"/> fires after
        /// <see cref="BallPool.MaxFlightTime"/> seconds (read from GameConfig).
        /// This ensures MaxFlightTime is always respected.
        /// </summary>
        private void OnCollisionEnter(Collision collision)
        {
            if (_hasHit) return;

            // Only treat Ground/Boundary layers as misses.
            int layer = collision.gameObject.layer;
            if (layer != LayerMask.NameToLayer("Ground") &&
                layer != LayerMask.NameToLayer("Boundary"))
                return;

            _hasHit = true;         // prevent duplicate miss events on multi-bounce
            OnBallMissed?.Invoke(); // trigger flash / sound — ball stays in scene
            // ReturnToPool is intentionally NOT called here; FlightTimeoutRoutine handles it.
        }

        // ── Coroutines ────────────────────────────────────────────────────────

        /// <summary>
        /// Sole path that returns the ball to the pool. Fires after
        /// <see cref="BallPool.MaxFlightTime"/> (sourced from GameConfig) regardless
        /// of whether the ball hit the ground earlier.
        /// </summary>
        private IEnumerator FlightTimeoutRoutine()
        {
            yield return new WaitForSeconds(Pool != null ? Pool.MaxFlightTime : 5f);

            // Miss event was already fired on ground collision; only fire here if
            // the ball somehow left the play area without hitting anything.
            if (!_hasHit) OnBallMissed?.Invoke();

            _flightTimeoutCoroutine = null; // clear before ReturnToPool to skip self-stop
            ReturnToPool();
        }
    }
}
