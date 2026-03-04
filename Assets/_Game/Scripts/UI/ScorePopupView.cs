using UnityEngine;
using TMPro;
using DG.Tweening;

namespace MoleShot.UI
{
    /// <summary>
    /// Floating score popup that rises and fades when spawned at a world position.
    /// Spawned by <see cref="MoleShot.Feedback.HitFeedbackView"/> at the mole's position.
    ///
    /// Animation (DOTween):
    ///   1. Scale-punch on spawn for a satisfying "pop".
    ///   2. Moves upward over its lifetime.
    ///   3. Stays fully visible for the first half, fades out in the second half.
    ///   4. Destroys itself on completion.
    /// </summary>
    public class ScorePopupView : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private TextMeshPro label; // World-space TMP (not UGUI)

        [Tooltip("How far the popup rises during its lifetime.")]
        [SerializeField] private float riseDistance = 1.8f;

        [Tooltip("Total duration of the rise-and-fade animation.")]
        [SerializeField] private float lifetime = 0.9f;

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Initialises the popup with score text and starts the animation.
        /// </summary>
        public void Play(int score, bool isFastMole)
        {
            if (label != null)
            {
                label.text  = isFastMole ? $"+{score} FAST!" : $"+{score}";
                label.color = isFastMole ? new Color(1f, 0.6f, 0f) : Color.white;
            }

            // ── Scale punch ──────────────────────────────────────────────────
            transform.localScale = Vector3.zero;
            transform.DOScale(Vector3.one, 0.18f)
                     .SetEase(Ease.OutBack);

            // ── Rise ─────────────────────────────────────────────────────────
            Vector3 endPos = transform.position + Vector3.up * riseDistance;
            transform.DOMove(endPos, lifetime)
                     .SetEase(Ease.OutCubic);

            // ── Fade: full → hold → fade out ─────────────────────────────────
            if (label != null)
            {
                DOTween.Sequence()
                    .AppendInterval(lifetime * 0.5f)                     // hold visible
                    .Append(label.DOFade(0f, lifetime * 0.5f)            // fade out
                                 .SetEase(Ease.InQuad))
                    .OnComplete(() => Destroy(gameObject));
            }
            else
            {
                DOVirtual.DelayedCall(lifetime, () => Destroy(gameObject));
            }
        }

        private void OnDisable()
        {
            // Kill any tweens targeting this object if it gets deactivated early.
            DOTween.Kill(transform);
            if (label != null) DOTween.Kill(label);
        }
    }
}
