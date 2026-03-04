using System;
using UnityEngine;
using MoleShot.Config;
using MoleShot.Core;

namespace MoleShot.Mole
{
    /// <summary>
    /// Orchestrates mole spawning across all six holes.
    /// Implements progressive difficulty: the spawn interval decreases linearly
    /// over the session until it floors at <see cref="GameConfig.MinimumSpawnInterval"/>.
    ///
    /// Difficulty is divided into 4 levels beyond the start. Each time the computed
    /// spawn interval crosses into a new level, <see cref="OnDifficultyLevelUp"/> fires.
    /// </summary>
    public class MoleSpawnManager : MonoBehaviour
    {
        // ── Event ─────────────────────────────────────────────────────────────
        /// <summary>
        /// Fired when the spawn interval crosses into a harder difficulty band.
        /// Arg = new level number (2, 3, 4, 5). Level 1 is the session start.
        /// </summary>
        public static event Action<int> OnDifficultyLevelUp;

        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private GameConfig config;

        [Tooltip("Assign all 6 MoleHole components here — order does not matter.")]
        [SerializeField] private MoleHole[] holes;

        // ── State ─────────────────────────────────────────────────────────────
        private bool  _spawning;
        private float _spawnTimer;
        private float _sessionStartTime;
        private int   _difficultyLevel = 1; // starts at 1, steps to 2-5

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void OnEnable()
        {
            GameManager.OnGameStarted += HandleGameStarted;
            GameManager.OnGameOver    += HandleGameOver;
        }

        private void OnDisable()
        {
            GameManager.OnGameStarted -= HandleGameStarted;
            GameManager.OnGameOver    -= HandleGameOver;
        }

        private void Update()
        {
            if (!_spawning) return;

            // Compute current spawn interval (progressive difficulty).
            float elapsed          = Time.time - _sessionStartTime;
            float currentInterval  = Mathf.Max(
                config.MinimumSpawnInterval,
                config.InitialSpawnInterval - elapsed * config.SpawnRateAcceleration
            );

            CheckDifficultyLevel(currentInterval);

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                TrySpawnMole();
                _spawnTimer = currentInterval;
            }
        }

        // ── Public API ────────────────────────────────────────────────────────

        public void StartSpawning()
        {
            _spawning         = true;
            _sessionStartTime = Time.time;
            _spawnTimer       = config.InitialSpawnInterval * 0.3f; // small initial delay
            _difficultyLevel  = 1;
        }

        public void StopSpawning()
        {
            _spawning = false;

            foreach (MoleHole hole in holes)
                hole.ForceHideActiveMole();
        }

        // ── Spawn Logic ───────────────────────────────────────────────────────

        private void TrySpawnMole()
        {
            MoleHole hole = GetRandomAvailableHole();
            if (hole == null) return; // All holes occupied.

            bool isFast = UnityEngine.Random.value < config.FastMoleChance;
            hole.SpawnMole(isFast);
        }

        private MoleHole GetRandomAvailableHole()
        {
            // Build a shuffled list of free holes to avoid bias.
            int freeCount = 0;
            for (int i = 0; i < holes.Length; i++)
            {
                if (!holes[i].IsOccupied)
                    freeCount++;
            }

            if (freeCount == 0) return null;

            int targetIndex = UnityEngine.Random.Range(0, freeCount);
            int seen        = 0;

            for (int i = 0; i < holes.Length; i++)
            {
                if (!holes[i].IsOccupied)
                {
                    if (seen == targetIndex) return holes[i];
                    seen++;
                }
            }

            return null;
        }

        // ── Difficulty Levels ─────────────────────────────────────────────────

        /// <summary>
        /// Splits the spawn-interval range into 4 equal bands (levels 2-5).
        /// Fires <see cref="OnDifficultyLevelUp"/> the first time the interval
        /// crosses each band boundary — never fires twice for the same level.
        /// </summary>
        private void CheckDifficultyLevel(float currentInterval)
        {
            if (_difficultyLevel >= 5) return;

            // Each of the 4 transitions covers 25% of the total interval range.
            float range     = config.InitialSpawnInterval - config.MinimumSpawnInterval;
            float threshold = config.InitialSpawnInterval - range * _difficultyLevel / 4f;

            if (currentInterval <= threshold)
            {
                _difficultyLevel++;
                OnDifficultyLevelUp?.Invoke(_difficultyLevel);
            }
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private void HandleGameStarted() => StartSpawning();
        private void HandleGameOver()    => StopSpawning();

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (holes != null && holes.Length != 6)
                Debug.LogWarning($"[MoleSpawnManager] Expected exactly 6 holes; found {holes.Length}.", this);
        }
#endif
    }
}
