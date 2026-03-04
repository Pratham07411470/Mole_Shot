using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MoleShot.Core;
using MoleShot.Mole;

namespace MoleShot.UI
{
    /// <summary>
    /// Full-screen announcement banner driven by DOTween.
    ///
    /// Listens to two events:
    ///   • <see cref="ScoreManager.OnComboStreak"/>        → fires on EVERY consecutive hit
    ///   • <see cref="MoleSpawnManager.OnDifficultyLevelUp"/> → "TOO FAST!!" etc.
    ///
    /// Two distinct animation personalities:
    ///
    ///  COMBO  — Squash-and-stretch slam (cartoon fighting-game style):
    ///    1. Start super tall and narrow (coiled spring)
    ///    2. Slam wide + compress (squash on impact)
    ///    3. Over-bounce (rebound narrow + tall)
    ///    4. Settle to 1×
    ///    5. Impact shake
    ///    6. Hold briefly (fast)
    ///    7. Blast out: scale up + fade (explosive exit)
    ///
    ///  DIFFICULTY — Explosive entrance + heavy rumble (screen-shake dread):
    ///    1. Explode from near-zero with OutElastic (huge overshoot)
    ///    2. Heavy shake (scale + anchor position)
    ///    3. Hold
    ///    4. Flatten horizontally → wipe out
    ///
    /// A color-matched glow panel is created at runtime behind the label for
    /// the flash-on-impact effect. No extra prefab wiring required.
    /// </summary>
    public class AnnouncerView : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private TextMeshProUGUI label;

        [Header("Combo Colors")]
        [SerializeField] private Color comboColorLow  = new Color(1.00f, 0.92f, 0.10f, 1f); // gold
        [SerializeField] private Color comboColorMid  = new Color(1.00f, 0.55f, 0.05f, 1f); // hot orange
        [SerializeField] private Color comboColorHigh = new Color(1.00f, 0.20f, 0.08f, 1f); // fire red

        [Header("Difficulty Color")]
        [SerializeField] private Color difficultyColor = new Color(0.20f, 0.85f, 1.00f, 1f); // electric cyan

        // ── Glow panel (created at runtime behind label) ──────────────────────
        private Image         _glow;
        private Sequence      _seq;
        private Tween         _glowFade;

        // ── Difficulty message table ───────────────────────────────────────────
        // Index 0 = level 2, 1 = level 3, etc.
        private static readonly string[] DifficultyMessages =
        {
            "SPEED UP!!",
            "TOO FAST!!",
            "INSANE SPEED!!",
            "MAXIMUM OVERDRIVE!!",
        };

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake()  => BuildGlowPanel();

        private void OnEnable()
        {
            ScoreManager.OnComboStreak           += HandleComboStreak;
            MoleSpawnManager.OnDifficultyLevelUp += HandleDifficultyLevelUp;
        }

        private void OnDisable()
        {
            ScoreManager.OnComboStreak           -= HandleComboStreak;
            MoleSpawnManager.OnDifficultyLevelUp -= HandleDifficultyLevelUp;
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private void HandleComboStreak(int hits, float multiplier)
        {
            string text;
            Color  color;

            if      (hits <= 5)  { text = $"×{hits}  COMBO!";    color = comboColorLow;  }
            else if (hits <= 7)  { text = $"×{hits}  HOT!!";      color = comboColorMid;  }
            else if (hits <= 9)  { text = $"×{hits}  BLAZE!!";    color = comboColorMid;  }
            else if (hits <= 14) { text = $"×{hits}  INSANE!!";   color = comboColorHigh; }
            else                 { text = $"×{hits}  GODLIKE!!";  color = comboColorHigh; }

            AnnounceCombo(text, color);
        }

        private void HandleDifficultyLevelUp(int level)
        {
            int idx = Mathf.Clamp(level - 2, 0, DifficultyMessages.Length - 1);
            AnnounceDifficulty(DifficultyMessages[idx]);
        }

        // ── Combo animation (squash-and-stretch slam) ─────────────────────────

        private void AnnounceCombo(string text, Color color)
        {
            if (label == null) return;

            KillAll();
            label.text  = text;
            label.color = new Color(color.r, color.g, color.b, 1f);

            // Start: coiled spring — super tall, nearly invisible width
            label.transform.localScale = new Vector3(0.05f, 2.8f, 1f);

            _seq = DOTween.Sequence()
                // ── SLAM ───────────────────────────────────────────────────────
                // Horizontal explosion + vertical crush (squash on landing)
                .Append(label.transform.DOScale(new Vector3(1.40f, 0.60f, 1f), 0.09f)
                    .SetEase(Ease.InExpo))
                // Rebound: over-bounce (narrow + tall, spring back)
                .Append(label.transform.DOScale(new Vector3(0.85f, 1.22f, 1f), 0.07f)
                    .SetEase(Ease.OutQuad))
                // Settle
                .Append(label.transform.DOScale(Vector3.one, 0.06f)
                    .SetEase(Ease.OutSine))

                // ── IMPACT SHAKE ───────────────────────────────────────────────
                .Append(label.transform.DOShakeScale(0.25f, 0.12f, 10, 45f))

                // ── HOLD ───────────────────────────────────────────────────────
                .AppendInterval(0.28f)

                // ── BLAST OUT ─────────────────────────────────────────────────
                // Scale up fast + fade simultaneously — text explodes away
                .Append(label.transform.DOScale(new Vector3(1.65f, 1.65f, 1f), 0.14f)
                    .SetEase(Ease.InExpo))
                .Join(label.DOFade(0f, 0.12f));

            FlashGlow(color, 0.26f);
        }

        // ── Difficulty animation (explosive entrance + heavy dread) ───────────

        private void AnnounceDifficulty(string text)
        {
            if (label == null) return;

            KillAll();
            label.text  = text;
            label.color = new Color(difficultyColor.r, difficultyColor.g, difficultyColor.b, 1f);

            // Start: near-zero so the explosion reads clearly
            label.transform.localScale = new Vector3(0.04f, 0.04f, 1f);

            _seq = DOTween.Sequence()
                // ── EXPLOSIVE ENTRANCE ─────────────────────────────────────────
                // OutElastic massively overshoots before settling — feels like an
                // impact wave hitting the screen
                .Append(label.transform.DOScale(new Vector3(1.55f, 1.55f, 1f), 0.32f)
                    .SetEase(Ease.OutElastic, 1f, 0.35f))

                // ── HEAVY RUMBLE ───────────────────────────────────────────────
                // Scale shake + anchor-pos shake simultaneously = screen-shake feel
                .Append(label.transform.DOShakeScale(0.38f, 0.20f, 14, 90f))
                .Join(label.rectTransform.DOShakeAnchorPos(0.38f, new Vector2(16f, 9f), 16, 90f, false))

                // ── HOLD ───────────────────────────────────────────────────────
                .AppendInterval(0.70f)

                // ── WIPE OUT ──────────────────────────────────────────────────
                // Flatten horizontally (X expands, Y crushes to 0) — like a shutter
                // closing. Fade overlaps for a clean finish.
                .Append(label.transform.DOScale(new Vector3(2.8f, 0.0f, 1f), 0.22f)
                    .SetEase(Ease.InBack))
                .Join(label.DOFade(0f, 0.17f));

            FlashGlow(difficultyColor, 0.50f);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void KillAll()
        {
            _seq?.Kill(complete: false);
            _glowFade?.Kill(complete: false);
            if (_glow != null) _glow.color = Color.clear;
        }

        private void FlashGlow(Color color, float duration)
        {
            if (_glow == null) return;
            _glow.color = new Color(color.r * 0.55f, color.g * 0.55f, color.b * 0.55f, 0.55f);
            _glowFade   = _glow.DOFade(0f, duration).SetEase(Ease.OutCubic);
        }

        /// <summary>
        /// Creates a semi-transparent color rect behind the label at runtime.
        /// Flashes on each announcement for an impact glow effect.
        /// </summary>
        private void BuildGlowPanel()
        {
            if (label == null) return;

            GameObject go = new("AnnouncerGlow");
            go.transform.SetParent(label.transform.parent, false);
            // Insert at same index as label → label shifts up → glow is behind it
            go.transform.SetSiblingIndex(label.transform.GetSiblingIndex());

            var rt              = go.AddComponent<RectTransform>();
            rt.anchorMin        = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = label.rectTransform.anchoredPosition;
            rt.sizeDelta        = new Vector2(1200f, 260f);

            _glow               = go.AddComponent<Image>();
            _glow.color         = Color.clear;  // invisible until a flash
            _glow.raycastTarget = false;
        }
    }
}
