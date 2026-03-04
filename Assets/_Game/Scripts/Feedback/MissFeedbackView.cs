using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MoleShot.Ball;

namespace MoleShot.Feedback
{
    /// <summary>
    /// Full-screen red flash on ball miss and a brief screen-shake effect.
    /// Subscribes to <see cref="BallProjectile.OnBallMissed"/> so it triggers
    /// automatically without wiring per-ball references.
    /// </summary>
    public class MissFeedbackView : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private Image    flashOverlay;

        [Tooltip("Peak alpha of the red flash (0 = invisible, 1 = fully opaque).")]
        [SerializeField] private float    flashPeakAlpha = 0.35f;

        [Tooltip("Duration of the flash (fade-in + fade-out).")]
        [SerializeField] private float    flashDuration  = 0.4f;

        [Tooltip("Main camera to shake. Leave empty to auto-find.")]
        [SerializeField] private Camera   targetCamera;

        [SerializeField] private float    shakeIntensity = 0.08f;
        [SerializeField] private float    shakeDuration  = 0.2f;

        // ── State ─────────────────────────────────────────────────────────────
        private Coroutine _flashCoroutine;
        private Coroutine _shakeCoroutine;
        private Vector3   _cameraOriginalPos;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;

            if (flashOverlay != null)
                flashOverlay.color = new Color(1f, 0f, 0f, 0f);
        }

        private void OnEnable()
        {
            BallProjectile.OnBallMissed += HandleMiss;
        }

        private void OnDisable()
        {
            BallProjectile.OnBallMissed -= HandleMiss;
        }

        // ── Event Handler ─────────────────────────────────────────────────────

        private void HandleMiss()
        {
            // Restart flash if already playing.
            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(FlashRoutine());

            if (_shakeCoroutine != null)
            {
                StopCoroutine(_shakeCoroutine);
                if (targetCamera != null)
                    targetCamera.transform.position = _cameraOriginalPos;
            }
            _shakeCoroutine = StartCoroutine(ShakeRoutine());
        }

        // ── Coroutines ────────────────────────────────────────────────────────

        private IEnumerator FlashRoutine()
        {
            if (flashOverlay == null) yield break;

            float halfDuration = flashDuration * 0.5f;
            float elapsed      = 0f;

            // Fade in.
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha          = Mathf.Lerp(0f, flashPeakAlpha, elapsed / halfDuration);
                flashOverlay.color   = new Color(1f, 0f, 0f, alpha);
                yield return null;
            }

            elapsed = 0f;

            // Fade out.
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha          = Mathf.Lerp(flashPeakAlpha, 0f, elapsed / halfDuration);
                flashOverlay.color   = new Color(1f, 0f, 0f, alpha);
                yield return null;
            }

            flashOverlay.color = new Color(1f, 0f, 0f, 0f);
        }

        private IEnumerator ShakeRoutine()
        {
            if (targetCamera == null) yield break;

            _cameraOriginalPos = targetCamera.transform.position;
            float elapsed      = 0f;

            while (elapsed < shakeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t            = elapsed / shakeDuration;
                float intensity    = shakeIntensity * (1f - t); // decaying shake
                Vector2 offset     = Random.insideUnitCircle * intensity;
                targetCamera.transform.position = _cameraOriginalPos
                                                + new Vector3(offset.x, offset.y, 0f);
                yield return null;
            }

            targetCamera.transform.position = _cameraOriginalPos;
        }
    }
}
