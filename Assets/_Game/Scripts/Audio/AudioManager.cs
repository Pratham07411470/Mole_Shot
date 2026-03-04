using UnityEngine;
using MoleShot.Ball;
using MoleShot.Mole;
using MoleShot.Core;
using MoleShot.Config;

namespace MoleShot.Audio
{
    /// <summary>
    /// Central audio manager. Listens to static game events and plays the
    /// corresponding sound effects or music — no other system needs a reference
    /// to this class.
    ///
    /// Assign AudioClips in the Inspector. All slots are optional: if a slot is
    /// empty that event plays silently so the game still runs without audio assets.
    ///
    /// AudioSources (created at runtime in Awake):
    ///   _sfxSource   — fire-and-forget one-shot SFX at pitch 1
    ///   _comboSource — combo level-up sound with pitch scaling
    ///   _bgmSource   — looping background music
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private GameConfig config; // for MaxComboMultiplier

        [Header("Ball SFX")]
        [SerializeField] private AudioClip clipBallLaunch;
        [SerializeField] private AudioClip clipBallHit;
        [SerializeField] private AudioClip clipBallMiss;

        [Header("Mole SFX")]
        [SerializeField] private AudioClip clipMoleAppear;
        [Tooltip("Played instead of clipMoleAppear when a Fast Mole pops up. Falls back to clipMoleAppear if empty.")]
        [SerializeField] private AudioClip clipMoleAppearFast;

        [Header("Combo SFX")]
        [Tooltip("Played once each time the combo multiplier steps up. Pitch scales with level.")]
        [SerializeField] private AudioClip clipComboLevelUp;
        [Tooltip("Pitch of clipComboLevelUp at max combo multiplier. Scales linearly from 1× up to this.")]
        [Range(1f, 3f)]
        [SerializeField] private float comboMaxPitch = 2f;

        [Header("Difficulty SFX")]
        [Tooltip("Played each time the spawn speed crosses into a harder difficulty band.")]
        [SerializeField] private AudioClip clipDifficultyUp;

        [Header("Session SFX")]
        [SerializeField] private AudioClip clipGameStart;
        [SerializeField] private AudioClip clipGameOver;
        [Tooltip("Played every second when the timer drops below timerUrgentThreshold.")]
        [SerializeField] private AudioClip clipTimerTick;
        [Tooltip("Remaining seconds below which clipTimerTick starts playing.")]
        [SerializeField] private float timerUrgentThreshold = 10f;

        [Header("Music")]
        [SerializeField] private AudioClip clipBGM;
        [Range(0f, 1f)]
        [SerializeField] private float bgmVolume = 0.45f;

        // ── Private ───────────────────────────────────────────────────────────
        private AudioSource _sfxSource;
        private AudioSource _comboSource;
        private AudioSource _bgmSource;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake()
        {
            _sfxSource   = AddSource(loop: false, volume: 1f);
            _comboSource = AddSource(loop: false, volume: 1f);
            _bgmSource   = AddSource(loop: true,  volume: bgmVolume);
            _bgmSource.clip = clipBGM;
        }

        private void OnEnable()
        {
            BallProjectile.OnBallLaunched        += HandleBallLaunched;
            BallProjectile.OnBallMissed          += HandleBallMissed;
            MoleController.StaticOnMoleHit       += HandleMoleHit;
            MoleController.StaticOnMoleAppeared  += HandleMoleAppeared;
            ScoreManager.OnComboLevelUp          += HandleComboLevelUp;       // only on step-ups
            MoleSpawnManager.OnDifficultyLevelUp += HandleDifficultyLevelUp;
            GameManager.OnGameStarted            += HandleGameStarted;
            GameManager.OnGameOver               += HandleGameOver;
            SessionTimer.OnTimerTick             += HandleTimerTick;
        }

        private void OnDisable()
        {
            BallProjectile.OnBallLaunched        -= HandleBallLaunched;
            BallProjectile.OnBallMissed          -= HandleBallMissed;
            MoleController.StaticOnMoleHit       -= HandleMoleHit;
            MoleController.StaticOnMoleAppeared  -= HandleMoleAppeared;
            ScoreManager.OnComboLevelUp          -= HandleComboLevelUp;
            MoleSpawnManager.OnDifficultyLevelUp -= HandleDifficultyLevelUp;
            GameManager.OnGameStarted            -= HandleGameStarted;
            GameManager.OnGameOver               -= HandleGameOver;
            SessionTimer.OnTimerTick             -= HandleTimerTick;
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private void HandleBallLaunched() => PlaySFX(clipBallLaunch);

        private void HandleBallMissed() => PlaySFX(clipBallMiss);

        private void HandleMoleHit(MoleController _, int __) => PlaySFX(clipBallHit);

        private void HandleMoleAppeared(MoleController mole)
        {
            bool isFast = mole is FastMoleController;
            PlaySFX(isFast && clipMoleAppearFast != null ? clipMoleAppearFast : clipMoleAppear);
        }

        /// <summary>
        /// Fires only when the combo multiplier actually steps up to a new level.
        /// Pitch increases with the multiplier so the audio feedback escalates with the streak.
        /// </summary>
        private void HandleComboLevelUp(float multiplier)
        {
            if (clipComboLevelUp == null) return;

            float maxMult          = config != null ? config.MaxComboMultiplier : 4f;
            float t                = Mathf.InverseLerp(1f, maxMult, multiplier);
            _comboSource.pitch     = Mathf.Lerp(1f, comboMaxPitch, t);
            _comboSource.PlayOneShot(clipComboLevelUp);
        }

        private void HandleDifficultyLevelUp(int _) => PlaySFX(clipDifficultyUp);

        private void HandleGameStarted()
        {
            PlaySFX(clipGameStart);
            if (clipBGM != null) _bgmSource.Play();
        }

        private void HandleGameOver()
        {
            _bgmSource.Stop();
            PlaySFX(clipGameOver);
        }

        private void HandleTimerTick(float remaining)
        {
            if (remaining <= timerUrgentThreshold)
                PlaySFX(clipTimerTick);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void PlaySFX(AudioClip clip)
        {
            if (clip == null || _sfxSource == null) return;
            _sfxSource.PlayOneShot(clip);
        }

        private AudioSource AddSource(bool loop, float volume)
        {
            AudioSource src  = gameObject.AddComponent<AudioSource>();
            src.playOnAwake  = false;
            src.loop         = loop;
            src.volume       = volume;
            src.spatialBlend = 0f; // fully 2D — UI-style audio
            return src;
        }
    }
}
