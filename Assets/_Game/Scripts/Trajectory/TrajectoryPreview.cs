using UnityEngine;
using MoleShot.Config;

namespace MoleShot.Trajectory
{
    /// <summary>
    /// Renders the ball's predicted flight path as a series of dots that taper
    /// in size toward the landing point.
    ///
    /// Design:
    ///   • Dots are pre-allocated in Awake — zero Instantiate/Destroy at runtime.
    ///   • Each dot is a sphere primitive; size lerps from <see cref="dotMaxSize"/>
    ///     to <see cref="dotMinSize"/> so the arc feels "uncertain" at range.
    ///   • The last visible dot (landing marker) is highlighted in yellow to give
    ///     the player a clear landing-point cue.
    ///   • Dots are hidden as soon as they would go below ground (y ≤ 0).
    ///   • The arc is computed with the exact kinematic formula used by the
    ///     Rigidbody, so the dots match the ball's real path:
    ///       P(t) = P₀ + V₀·t + ½·g·t²
    /// </summary>
    public class TrajectoryPreview : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private GameConfig config;

        [Header("Dot Appearance")]
        [Tooltip("Number of dots in the arc.")]
        [SerializeField] private int   dotCount    = 18;

        [Tooltip("Diameter of the first (closest) dot.")]
        [SerializeField] private float dotMaxSize  = 0.10f;

        [Tooltip("Diameter of the last (furthest) dot.")]
        [SerializeField] private float dotMinSize  = 0.03f;

        [Tooltip("Multiplier applied to the landing-marker dot so it stands out.")]
        [SerializeField] private float landingScale = 2.8f;

        // ── Pooled dots ───────────────────────────────────────────────────────
        private Transform[] _dots;
        private Renderer[]  _rends;
        private Material    _dotMat;
        private Material    _landMat; // yellow landing marker
        private int         _lastActiveDot = -1;

        // ── Unity Lifecycle ───────────────────────────────────────────────────

        private void Awake()
        {
            // Disable the LineRenderer that the scene builder adds — we use dots instead.
            LineRenderer lr = GetComponent<LineRenderer>();
            if (lr != null) lr.enabled = false;

            // Shared materials — one allocation for all arc dots, one for the landing dot.
            _dotMat  = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                       { color = Color.white };
            _landMat = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                       { color = new Color(1f, 0.88f, 0.15f) }; // bright yellow

            _dots  = new Transform[dotCount];
            _rends = new Renderer[dotCount];

            for (int i = 0; i < dotCount; i++)
            {
                GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dot.name = "TrajDot";
                dot.transform.SetParent(transform);
                Destroy(dot.GetComponent<SphereCollider>()); // no physics needed
                dot.SetActive(false);

                _dots[i]  = dot.transform;
                _rends[i] = dot.GetComponent<Renderer>();
                _rends[i].sharedMaterial = _dotMat;
            }
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Positions and shows all dots along the predicted arc from
        /// <paramref name="startPosition"/> with <paramref name="velocity"/>.
        /// Call every frame while the player is dragging.
        /// </summary>
        public void ShowPreview(Vector3 startPosition, Vector3 velocity)
        {
            Vector3 gravity = Physics.gravity;

            // Spread dots evenly over the same total time the config defines.
            float totalTime = config.TrajectoryPointCount * config.TrajectoryTimeStep;
            float step      = totalTime / dotCount;

            int lastShown  = -1;

            for (int i = 0; i < dotCount; i++)
            {
                float   t = (i + 1) * step;
                Vector3 p = startPosition + velocity * t + 0.5f * gravity * t * t;

                // Stop drawing once the arc dips below the ground plane.
                if (p.y < 0f)
                {
                    for (int j = i; j < dotCount; j++)
                        _dots[j].gameObject.SetActive(false);
                    break;
                }

                float progress = (float)i / (dotCount - 1);
                float size     = Mathf.Lerp(dotMaxSize, dotMinSize, progress);

                _dots[i].position   = p;
                _dots[i].localScale = Vector3.one * size;
                _rends[i].sharedMaterial = _dotMat; // reset to white (landing marker applied below)
                _dots[i].gameObject.SetActive(true);

                lastShown = i;
            }

            // Highlight the last visible dot as the landing marker.
            if (lastShown >= 0 && lastShown != _lastActiveDot)
            {
                // Restore previous landing dot to white.
                if (_lastActiveDot >= 0)
                    _rends[_lastActiveDot].sharedMaterial = _dotMat;

                _lastActiveDot = lastShown;
            }

            if (lastShown >= 0)
            {
                _rends[lastShown].sharedMaterial = _landMat;
                // Make landing dot slightly larger than its normal taper size.
                float landSize = Mathf.Lerp(dotMaxSize, dotMinSize, (float)lastShown / (dotCount - 1));
                _dots[lastShown].localScale = Vector3.one * landSize * landingScale;
            }
        }

        /// <summary>Hides all dots.</summary>
        public void HidePreview()
        {
            for (int i = 0; i < dotCount; i++)
                _dots[i].gameObject.SetActive(false);
            _lastActiveDot = -1;
        }
    }
}
