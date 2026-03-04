using UnityEngine;
using DG.Tweening;
using MoleShot.Mole;
using MoleShot.UI;

namespace MoleShot.Feedback
{
    /// <summary>
    /// Plays visual feedback when a mole is successfully hit.
    /// Listens to all <see cref="MoleController.StaticOnMoleHit"/> events via a
    /// scene-level subscription — avoids wiring per-hole callbacks.
    ///
    /// Feedback: DOTween DOPunchScale on the mole body + world-space score popup.
    /// MoleController.StopIdleAnim() resets scale to Vector3.one before firing
    /// the hit event, so DOPunchScale always starts from a clean baseline.
    /// </summary>
    public class HitFeedbackView : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private ScorePopupView scorePopupPrefab;

        [Tooltip("Scale-punch magnitude (added to 1). 0.4 = punch up to 1.4× normal size.")]
        [SerializeField] private float punchScale   = 0.4f;

        [Tooltip("Total duration of the punch animation.")]
        [SerializeField] private float punchDuration = 0.25f;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void OnEnable()
        {
            MoleController.StaticOnMoleHit += HandleMoleHit;
        }

        private void OnDisable()
        {
            MoleController.StaticOnMoleHit -= HandleMoleHit;
        }

        // ── Event Handler ─────────────────────────────────────────────────────

        private void HandleMoleHit(MoleController mole, int score)
        {
            if (mole == null) return;

            // DOPunchScale: bounces scale up then snaps back — one line, no coroutine.
            // vibrato=1 (single bounce), elasticity=0.5 (snappy return).
            mole.transform.DOPunchScale(Vector3.one * punchScale, punchDuration, 1, 0.5f);

            // Floating score popup at mole world position.
            if (scorePopupPrefab != null)
            {
                Vector3 popupPos     = mole.transform.position + Vector3.up * 0.5f;
                ScorePopupView popup = Instantiate(scorePopupPrefab, popupPos, Quaternion.identity);
                bool isFast          = mole is FastMoleController;
                popup.Play(score, isFast);
            }
        }
    }
}
