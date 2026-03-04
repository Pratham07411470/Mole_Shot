using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace MoleShot.UI
{
    /// <summary>
    /// Plays the opening splash and hands off to <see cref="MainMenuController"/>.
    ///
    /// Animation timeline:
    ///   0.00 s  — Tension: black screen, silence
    ///   0.28 s  — WHITE FLASH (screen-crack feel)
    ///   0.28 s  — Title METEOR: drops from sky, rotation-corrects, slams with impact shake
    ///   0.66 s  — Studio label drifts up + fades in
    ///   0.90 s  — Tagline fades in from below
    ///   1.10 s  — Title breathing pulse begins
    ///   hold    — configurable (default 1.2 s)
    ///   end     — Exit flash → splash fades out → menu revealed
    ///
    /// Any tap/click after the title lands skips to the exit immediately.
    /// Static <see cref="SkipSplash"/> bypasses the whole intro on scene reload.
    /// </summary>
    public class SplashController : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private CanvasGroup     splashGroup;
        [SerializeField] private TextMeshProUGUI studioLabel;
        [SerializeField] private TextMeshProUGUI gameTitle;
        [SerializeField] private TextMeshProUGUI taglineLabel;

        [Header("Timing")]
        [SerializeField] private float holdDuration = 1.2f;

        // ── Skip flag ─────────────────────────────────────────────────────────
        public static bool SkipSplash;

        // ── Runtime state ─────────────────────────────────────────────────────
        private Image _flash;       // white full-screen overlay created in Awake
        private bool  _canSkip;
        private Tween _titlePulse;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake() => BuildFlashImage();

        private void Start()
        {
            if (SkipSplash)
            {
                SkipSplash = false;
                FinishSplash();
                return;
            }
            StartCoroutine(PlaySplash());
        }

        private void Update()
        {
            if (!_canSkip) return;

            bool pressed = (Mouse.current      != null && Mouse.current.leftButton.wasPressedThisFrame)
                        || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);
            if (pressed)
                SkipToEnd();
        }

        // ── Splash sequence ───────────────────────────────────────────────────

        private IEnumerator PlaySplash()
        {
            if (splashGroup == null) { FinishSplash(); yield break; }

            splashGroup.alpha = 1f;
            splashGroup.gameObject.SetActive(true);

            // ── Save original positions / set start states ────────────────────
            Vector2 titleOrigin  = Vector2.zero;
            Vector2 studioOrigin = Vector2.zero;
            Vector2 tagOrigin    = Vector2.zero;

            if (gameTitle != null)
            {
                titleOrigin = gameTitle.rectTransform.anchoredPosition;
                // Start above screen, slightly tilted, tiny scale
                gameTitle.rectTransform.anchoredPosition = titleOrigin + Vector2.up * 580f;
                gameTitle.transform.localScale           = new Vector3(0.4f, 0.4f, 1f);
                gameTitle.transform.localRotation        = Quaternion.Euler(0f, 0f, -7f);
                gameTitle.alpha = 1f;
            }
            if (studioLabel != null)
            {
                studioOrigin = studioLabel.rectTransform.anchoredPosition;
                studioLabel.rectTransform.anchoredPosition = studioOrigin + Vector2.down * 35f;
                studioLabel.alpha = 0f;
            }
            if (taglineLabel != null)
            {
                tagOrigin = taglineLabel.rectTransform.anchoredPosition;
                taglineLabel.rectTransform.anchoredPosition = tagOrigin + Vector2.down * 25f;
                taglineLabel.alpha = 0f;
            }

            // ── Phase 1: Tension (pure black screen) ─────────────────────────
            yield return new WaitForSeconds(0.28f);

            // ── Phase 2: WHITE FLASH ──────────────────────────────────────────
            if (_flash != null)
            {
                DOTween.Sequence()
                    .Append(_flash.DOFade(0.92f, 0.07f))
                    .Append(_flash.DOFade(0f, 0.35f).SetEase(Ease.OutCubic));
            }

            // ── Phase 3: Title METEOR DROP (simultaneous with flash) ──────────
            if (gameTitle != null)
            {
                DOTween.Sequence()
                    // Fall: position + scale grow + rotation snaps — gravity feel
                    .Append(gameTitle.rectTransform.DOAnchorPos(titleOrigin, 0.22f).SetEase(Ease.InQuad))
                    .Join(gameTitle.transform.DOScale(new Vector3(1.28f, 1.28f, 1f), 0.22f).SetEase(Ease.InQuad))
                    .Join(gameTitle.transform.DOLocalRotate(Vector3.zero, 0.22f).SetEase(Ease.InQuad))
                    // Impact: compress (squash)
                    .Append(gameTitle.transform.DOScale(new Vector3(1.45f, 0.65f, 1f), 0.07f).SetEase(Ease.OutQuad))
                    // Rebound: tall + narrow
                    .Append(gameTitle.transform.DOScale(new Vector3(0.88f, 1.20f, 1f), 0.07f).SetEase(Ease.OutQuad))
                    // Settle
                    .Append(gameTitle.transform.DOScale(Vector3.one, 0.07f).SetEase(Ease.OutBack))
                    // Impact shake — makes the title itself vibrate on landing
                    .AppendCallback(() =>
                        gameTitle.rectTransform.DOShakeAnchorPos(0.40f, new Vector2(16f, 10f), 18, 90f, false));
            }

            yield return new WaitForSeconds(0.38f);

            // Skip is now available (title has landed)
            _canSkip = true;

            // ── Phase 4: Studio label drifts up ──────────────────────────────
            if (studioLabel != null)
            {
                DOTween.Sequence()
                    .Append(studioLabel.DOFade(1f, 0.38f).SetEase(Ease.OutCubic))
                    .Join(studioLabel.rectTransform.DOAnchorPos(studioOrigin, 0.38f).SetEase(Ease.OutCubic));
            }

            yield return new WaitForSeconds(0.24f);

            // ── Phase 5: Tagline rises from below ─────────────────────────────
            if (taglineLabel != null)
            {
                DOTween.Sequence()
                    .Append(taglineLabel.DOFade(1f, 0.45f).SetEase(Ease.OutCubic))
                    .Join(taglineLabel.rectTransform.DOAnchorPos(tagOrigin, 0.45f).SetEase(Ease.OutCubic));
            }

            yield return new WaitForSeconds(0.22f);

            // ── Phase 6: Title breathing pulse (alive feel) ───────────────────
            if (gameTitle != null)
            {
                _titlePulse = gameTitle.transform
                    .DOScale(new Vector3(1.038f, 1.038f, 1f), 0.88f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);
            }

            // ── Phase 7: Hold ─────────────────────────────────────────────────
            yield return new WaitForSeconds(holdDuration);

            ExitSplash();
        }

        // ── Exit & skip ───────────────────────────────────────────────────────

        private void ExitSplash()
        {
            _canSkip = false;
            _titlePulse?.Kill(complete: false);
            if (gameTitle != null) gameTitle.transform.localScale = Vector3.one;

            // Brief exit flash
            if (_flash != null)
            {
                DOTween.Sequence()
                    .Append(_flash.DOFade(0.65f, 0.09f))
                    .Append(_flash.DOFade(0f, 0.18f));
            }

            splashGroup.DOFade(0f, 0.42f)
                .SetEase(Ease.InCubic)
                .OnComplete(FinishSplash);
        }

        private void SkipToEnd()
        {
            _canSkip = false;
            StopAllCoroutines();
            _titlePulse?.Kill(complete: false);

            // Kill all in-flight tweens on splash elements
            if (gameTitle != null)
            {
                DOTween.Kill(gameTitle.transform);
                DOTween.Kill(gameTitle.rectTransform);
                DOTween.Kill(gameTitle);
            }
            if (studioLabel  != null) { DOTween.Kill(studioLabel);  DOTween.Kill(studioLabel.rectTransform);  }
            if (taglineLabel != null) { DOTween.Kill(taglineLabel); DOTween.Kill(taglineLabel.rectTransform); }
            if (_flash       != null)   DOTween.Kill(_flash);

            ExitSplash();
        }

        private void FinishSplash()
        {
            if (splashGroup != null)
                splashGroup.gameObject.SetActive(false);

            MainMenuController.Instance?.ShowMenu();
        }

        // ── Flash image (built at runtime — no prefab wiring needed) ─────────

        private void BuildFlashImage()
        {
            if (splashGroup == null) return;

            GameObject go = new("FlashOverlay");
            go.transform.SetParent(splashGroup.transform, false);
            go.transform.SetAsLastSibling();   // on top of everything inside splash

            var rt      = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            _flash               = go.AddComponent<Image>();
            _flash.color         = Color.clear;
            _flash.raycastTarget = false;
        }
    }
}
