using UnityEngine;
using MoleShot.Core;

namespace MoleShot.Mole
{
    /// <summary>
    /// Represents a single hole in the play field.
    ///
    /// Each hole pre-instantiates one NormalMole and one FastMole in <see cref="Awake"/>
    /// and manages them as a tiny object pool: <c>SetActive(true/false)</c> is used
    /// instead of <c>Instantiate/Destroy</c>, eliminating per-spawn GC on mobile.
    ///
    /// Calling <see cref="MoleController.Init"/> with the anchor's world Y before every
    /// activation ensures moles always pop up from the correct hole position —
    /// move a hole in the scene and its moles follow automatically.
    /// </summary>
    public class MoleHole : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [Tooltip("Prefab for the standard mole.")]
        [SerializeField] private MoleController normalMolePrefab;

        [Tooltip("Prefab for the fast mole.")]
        [SerializeField] private FastMoleController fastMolePrefab;

        [Tooltip("Spawn anchor — world position at hole-top centre.")]
        [SerializeField] private Transform spawnAnchor;

        // ── Pool ──────────────────────────────────────────────────────────────
        private MoleController     _pooledNormal;
        private FastMoleController _pooledFast;

        // ── Active-mole tracking ──────────────────────────────────────────────
        private MoleController _activeMole;

        /// <summary>True while a mole instance is assigned to this hole.</summary>
        public bool IsOccupied => _activeMole != null;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake()
        {
            Vector3 anchorPos = spawnAnchor != null ? spawnAnchor.position : transform.position;

            // Pre-warm both mole types and initialise their Y positions.
            if (normalMolePrefab != null)
            {
                _pooledNormal = Instantiate(normalMolePrefab, anchorPos, Quaternion.identity);
                _pooledNormal.Init(anchorPos.y);           // sets hidden/visible Y from anchor
                _pooledNormal.gameObject.SetActive(false);
            }

            if (fastMolePrefab != null)
            {
                _pooledFast = Instantiate(fastMolePrefab, anchorPos, Quaternion.identity);
                _pooledFast.Init(anchorPos.y);
                _pooledFast.gameObject.SetActive(false);
            }
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Activates the appropriate pooled mole and starts its lifecycle.
        /// Does nothing if the hole is already occupied.
        /// </summary>
        public void SpawnMole(bool isFast)
        {
            if (IsOccupied) return;

            MoleController mole = isFast ? (MoleController)_pooledFast : _pooledNormal;
            if (mole == null) return;

            _activeMole = mole;

            // Re-read anchor position in case the hole was moved in the scene.
            Vector3 anchorPos = spawnAnchor != null ? spawnAnchor.position : transform.position;
            mole.transform.position = anchorPos;
            mole.transform.rotation = spawnAnchor != null ? spawnAnchor.rotation : Quaternion.identity;

            // Update Y before enabling so OnEnable snaps to the correct hidden position.
            mole.Init(anchorPos.y);

            mole.OnMoleHit     += HandleMoleHit;
            mole.OnMoleExpired += HandleMoleExpired;

            mole.gameObject.SetActive(true); // triggers MoleController.OnEnable (pool reset)
            mole.Activate();
        }

        /// <summary>
        /// Forces the active mole underground immediately (called on GameOver).
        /// </summary>
        public void ForceHideActiveMole()
        {
            if (_activeMole == null) return;
            _activeMole.ForceHide();
            CleanupMole(_activeMole);
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private void HandleMoleHit(MoleController mole, int scoreValue)
        {
            // Register the score immediately on hit.
            ScoreManager scoreManager = FindFirstObjectByType<ScoreManager>();
            scoreManager?.RegisterHit(scoreValue);

            // Do NOT reclaim the mole yet — it is still descending.
            // Cleanup happens in HandleMoleExpired once the DOTween sequence completes.
        }

        private void HandleMoleExpired(MoleController mole)
        {
            // If the mole was not hit it timed out — that is a miss.
            if (!mole.WasHit)
            {
                ScoreManager scoreManager = FindFirstObjectByType<ScoreManager>();
                scoreManager?.RegisterMiss();
            }

            CleanupMole(mole);
        }

        private void CleanupMole(MoleController mole)
        {
            if (mole != null)
            {
                mole.OnMoleHit     -= HandleMoleHit;
                mole.OnMoleExpired -= HandleMoleExpired;
                mole.gameObject.SetActive(false); // return to pool
            }

            _activeMole = null;
        }
    }
}
