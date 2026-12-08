using UnityEngine;

namespace HoldTheHill.Features.Hazards
{
    /// <summary>
    /// A flat, see-through shade over a hazard's whole area (visual critique 6, 12-08): drawn on the ground
    /// under the bugs, towers and hills and only inside the area, so the area reads at a glance on any ground.
    /// It fades with the hazard's own picture (<see cref="_follow"/>), and can keep a fixed size in world units
    /// while its parent swells (the wasp stinger grows over its fuse; its area does not).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class HazardAreaShade : MonoBehaviour
    {
        [Tooltip("The hazard's picture; the shade fades in and out with its alpha. Empty: the shade keeps its own alpha.")]
        [SerializeField] private SpriteRenderer _follow;

        [Tooltip("The shade's alpha while the hazard's picture is fully shown.")]
        [SerializeField, Range(0f, 1f)] private float _alpha = 0.3f;

        [Tooltip("The shade's size in world units (its sprite is one unit across). Zero keeps the scale it was given.")]
        [SerializeField] private Vector2 _worldSize;

        private SpriteRenderer _shade;

        /// <summary>The shade's alpha for a picture shown at <paramref name="followAlpha"/>.</summary>
        public static float ShadeAlpha(float alpha, float followAlpha)
        {
            return Mathf.Clamp01(alpha * Mathf.Clamp01(followAlpha));
        }

        private void Awake()
        {
            _shade = GetComponent<SpriteRenderer>();
            Apply();
        }

        // After the hazard's own Update has set its picture's alpha and its scale for this frame.
        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            if (_shade == null)
            {
                return;
            }

            float alpha = _follow != null ? ShadeAlpha(_alpha, _follow.color.a) : _alpha;
            Color colour = _shade.color;
            if (!Mathf.Approximately(colour.a, alpha))
            {
                colour.a = alpha;
                _shade.color = colour;
            }

            if (_worldSize.x > 0f && _worldSize.y > 0f && transform.parent != null)
            {
                Vector3 parent = transform.parent.lossyScale;
                transform.localScale = new Vector3(
                    _worldSize.x / Mathf.Max(0.0001f, Mathf.Abs(parent.x)),
                    _worldSize.y / Mathf.Max(0.0001f, Mathf.Abs(parent.y)),
                    1f);
            }
        }
    }
}
