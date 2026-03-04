using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using DG.Tweening;
using MoleShot.Core;

namespace MoleShot.UI
{
    /// <summary>
    /// Controls the main menu panel.
    ///
    /// Architecture note — why the Canvas is NOT hidden in Awake:
    ///   The SplashPanel (full-screen opaque dark image, last sibling of the Canvas)
    ///   covers all menu items naturally. The Canvas root CanvasGroup stays at alpha=1
    ///   throughout; only individual elements (menuTitle, menuPrompt) are pre-hidden
    ///   so they can entrance-animate when ShowMenu() is called.
    ///
    /// Flow:
    ///   SplashController finishes → ShowMenu() → title slams + prompt pulses → tap → game starts.
    ///   Fallback: if no SplashController is present, Start() calls ShowMenu() directly.
    ///
    /// Section-based scenes:
    ///   If the game objects live under an inactive '--- [ GAME ] ---' section, assign it
    ///   to gameSection. MainMenuController activates it before calling StartGame() so
    ///   GameManager.Awake() runs (synchronously) before StartGame() is called.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        // ── Singleton ─────────────────────────────────────────────────────────
        public static MainMenuController Instance { get; private set; }

        // ── Inspector ─────────────────────────────────────────────────────────
        [Tooltip("CanvasGroup on the root Canvas — used for the slide-up exit animation only.")]
        [SerializeField] private CanvasGroup   menuGroup;

        [Tooltip("RectTransform of the root Canvas — drives the slide-up exit.")]
        [SerializeField] private RectTransform menuRoot;

        [Header("Section Activation (optional)")]
        [Tooltip("The '--- [ GAME ] ---' section root. If assigned and inactive, it is activated " +
                 "when the player taps so GameManager.Awake() runs before StartGame() is called.")]
        [SerializeField] private GameObject gameSection;

        [Tooltip("The '--- [ MENU ] ---' section root. The ENTIRE section (including its Camera) " +
                 "is deactivated on game start to prevent two cameras rendering simultaneously.")]
        [SerializeField] private GameObject menuSection;

        [Header("Menu Elements (optional — used for entrance animations)")]
        [Tooltip("The 'MOLE SHOT' title label.")]
        [SerializeField] private TextMeshProUGUI menuTitle;

        [Tooltip("The 'CLICK ANYWHERE TO CONTINUE' prompt label.")]
        [SerializeField] private TextMeshProUGUI menuPrompt;

        // ── State ─────────────────────────────────────────────────────────────
        private bool    _waitingForInput;
        private Vector2 _menuHomePos;
        private Vector2 _titleHomePos;
        private Vector2 _promptHomePos;
        private Tween   _promptPulse;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (menuRoot  != null) _menuHomePos  = menuRoot.anchoredPosition;
            if (menuTitle != null) _titleHomePos = menuTitle.rectTransform.anchoredPosition;
            if (menuPrompt!= null) _promptHomePos= menuPrompt.rectTransform.anchoredPosition;

            // Block input until ShowMenu() is called.
            // DO NOT set alpha=0 here — the SplashPanel covers the canvas naturally.
            if (menuGroup != null)
            {
                menuGroup.interactable   = false;
                menuGroup.blocksRaycasts = false;
            }

            // Pre-hide animated elements so they can entrance-animate in ShowMenu().
            if (menuTitle  != null) menuTitle.alpha  = 0f;
            if (menuPrompt != null) menuPrompt.alpha = 0f;
        }

        private void Start()
        {
            // Fallback: if no SplashController exists on this GameObject, show the
            // menu immediately so the game is always playable even without the splash.
            if (GetComponent<SplashController>() == null)
                ShowMenu();
        }

        private void OnEnable()  => GameManager.OnGameStarted += HandleGameStarted;
        private void OnDisable() => GameManager.OnGameStarted -= HandleGameStarted;

        private void Update()
        {
            if (!_waitingForInput) return;

            bool tapped = (Mouse.current      != null && Mouse.current.leftButton.wasPressedThisFrame)
                       || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);

            if (tapped)
                BeginStartGame();
        }

        // ── Public API ────────────────────────────────────────────────────────

        public void ShowMenu()
        {
            if (menuGroup == null) return;

            // Restore state (handles re-shows after game-over reloads).
            menuGroup.gameObject.SetActive(true);
            menuGroup.alpha          = 1f;
            menuGroup.interactable   = false;
            menuGroup.blocksRaycasts = false;
            if (menuRoot != null)
                menuRoot.anchoredPosition = _menuHomePos;

            // ── Title: slam-in from above ─────────────────────────────────────
            if (menuTitle != null)
            {
                menuTitle.alpha = 0f;
                menuTitle.rectTransform.anchoredPosition = _titleHomePos + Vector2.up * 120f;
                menuTitle.transform.localScale           = new Vector3(0.6f, 0.6f, 1f);

                DOTween.Sequence()
                    .Append(menuTitle.DOFade(1f, 0.30f).SetEase(Ease.OutCubic))
                    .Join(menuTitle.rectTransform.DOAnchorPos(_titleHomePos, 0.42f).SetEase(Ease.OutBack))
                    .Join(menuTitle.transform.DOScale(Vector3.one * 1.8f, 0.42f).SetEase(Ease.OutBack))
                    // Satisfying settle rumble after landing
                    .AppendCallback(() =>
                        menuTitle.transform.DOShakeScale(0.28f, 0.08f, 8, 45f));
            }

            // ── Prompt: fade in + breathing pulse ─────────────────────────────
            _promptPulse?.Kill(complete: false);
            if (menuPrompt != null)
            {
                menuPrompt.alpha = 0f;
                menuPrompt.rectTransform.anchoredPosition = _promptHomePos + Vector2.down * 20f;

                DOTween.Sequence()
                    .AppendInterval(0.40f)
                    .Append(menuPrompt.DOFade(1f, 0.45f).SetEase(Ease.OutCubic))
                    .Join(menuPrompt.rectTransform.DOAnchorPos(_promptHomePos, 0.45f).SetEase(Ease.OutCubic))
                    .OnComplete(() =>
                    {
                        // Attention-grabbing breathe loop — pulses between full and dim
                        _promptPulse = menuPrompt.DOFade(0.30f, 0.72f)
                            .SetEase(Ease.InOutSine)
                            .SetLoops(-1, LoopType.Yoyo);
                    });
            }

            // ── Enable input after elements have settled ──────────────────────
            DOTween.Sequence()
                .AppendInterval(0.60f)
                .OnComplete(() =>
                {
                    menuGroup.interactable   = true;
                    menuGroup.blocksRaycasts = true;
                    _waitingForInput         = true;
                });
        }

        // ── Private ───────────────────────────────────────────────────────────

        private void BeginStartGame()
        {
            if (!_waitingForInput) return;

            _waitingForInput         = false;
            _promptPulse?.Kill(complete: false);
            menuGroup.interactable   = false;
            menuGroup.blocksRaycasts = false;

            // Slide up + fade out.
            var seq = DOTween.Sequence()
                .Append(menuGroup.DOFade(0f, 0.30f).SetEase(Ease.InCubic));

            if (menuRoot != null)
                seq.Join(menuRoot.DOAnchorPos(_menuHomePos + Vector2.up * 150f, 0.30f)
                    .SetEase(Ease.InBack));

            seq.OnComplete(() =>
            {
                // Deactivate the ENTIRE menu section so its Camera is also disabled.
                // Hiding only the Canvas leaves the menu Camera active alongside the
                // game Camera, causing two-camera flickering on low-end devices.
                if (menuSection != null)
                    menuSection.SetActive(false);
                else
                    menuGroup.gameObject.SetActive(false); // fallback if no section assigned

                // If the game objects live under an inactive section, activate it now.
                // SetActive(true) runs Awake() synchronously, so GameManager.Instance
                // will be valid by the time StartGame() is called below.
                if (gameSection != null && !gameSection.activeSelf)
                {
                    gameSection.SetActive(true);

                    // Defensive pass: activate any direct children that were accidentally
                    // set inactive in the editor (e.g. UL_Canvas). This ensures their
                    // components' Awake()/OnEnable() run and event subscriptions register.
                    foreach (Transform child in gameSection.transform)
                        if (!child.gameObject.activeSelf)
                            child.gameObject.SetActive(true);
                }

                GameManager.Instance?.StartGame();
            });
        }

        private void HandleGameStarted()
        {
            if (menuSection != null)
                menuSection.SetActive(false);
            else if (menuGroup != null)
                menuGroup.gameObject.SetActive(false);
        }
    }
}
