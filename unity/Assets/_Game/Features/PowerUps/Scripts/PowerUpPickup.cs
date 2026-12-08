using HoldTheHill.Core;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.PowerUps
{
    /// <summary>
    /// A power-up lying on the map where an enemy died. Bobs so it is seen, wears a tag with its name
    /// and "Click to collect" (and its one-line description while the pointer is on it), fades away
    /// after its lifetime, and says whether a click lands on it. <see cref="LevelPowerUps"/> makes and
    /// collects them.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PowerUpPickup : MonoBehaviour
    {
        [Tooltip("A click within this distance of the centre, in world units, collects the drop.")]
        [SerializeField, Min(0.05f)] private float _pickRadius = 0.45f;

        [Tooltip("How far the drop bobs up and down, in world units.")]
        [SerializeField, Min(0f)] private float _bobHeight = 0.12f;

        [Tooltip("Bobs per second.")]
        [SerializeField, Min(0f)] private float _bobRate = 1.5f;

        [Tooltip("Show the name and 'Click to collect' over the drop.")]
        [SerializeField] private bool _showTag = true;

        [Tooltip("How far above the drop the tag sits, in world units.")]
        [SerializeField, Min(0f)] private float _tagHeight = 0.75f;

        private static readonly Vector2 TagSize = new Vector2(2.6f, 0.7f);
        private static readonly Vector2 HoverTagSize = new Vector2(3.4f, 1.1f);
        private const float TagFontSize = 2.6f;
        private const int TagSortingOrder = 210;

        private SpriteRenderer _sprite;
        private TextMeshPro _tag;
        private Vector3 _restPosition;
        private float _lifetime;
        private float _age;
        private string _description;
        private bool _hovered;

        /// <summary>Which power-up this drop gives.</summary>
        public PowerUpKind Kind { get; private set; }

        /// <summary>The words on the tag right now, or null when the drop has no tag.</summary>
        public string TagText => _tag != null ? _tag.text : null;

        private void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            _restPosition = transform.position;
        }

        /// <summary>Sets what the drop is and how it looks. Called right after it is spawned.</summary>
        public void Init(PowerUpKind kind, Sprite icon, Color color, float lifetime)
        {
            Init(kind, icon, color, lifetime, null);
        }

        /// <summary>The same, with the one-line <paramref name="description"/> the tag adds on hover.</summary>
        public void Init(PowerUpKind kind, Sprite icon, Color color, float lifetime, string description)
        {
            Kind = kind;
            _lifetime = lifetime;
            _age = 0f;
            _restPosition = transform.position;
            _description = description;
            if (icon != null)
            {
                _sprite.sprite = icon;
            }
            _sprite.color = color;

            if (_showTag && _tag == null)
            {
                // Beside the drop, not under it: the drop is scaled, and the tag must not be.
                _tag = WorldLabel.Make("PowerUp_Tag", TagPosition(), TagSize, TagFontSize, TagSortingOrder, boxed: true);
                _tag.transform.SetParent(transform.parent, true);
            }

            _hovered = false;
            WriteTag();
        }

        /// <summary>
        /// The pointer is on the drop, or has left it: the tag grows a third line with what the
        /// power-up does.
        /// </summary>
        public void SetHovered(bool hovered)
        {
            if (_hovered == hovered)
            {
                return;
            }

            _hovered = hovered;
            WriteTag();
        }

        private void WriteTag()
        {
            if (_tag == null)
            {
                return;
            }

            bool withDescription = _hovered && !string.IsNullOrEmpty(_description);
            _tag.text = withDescription
                ? PowerUpStrings.DropTag(Kind) + "\n" + _description
                : PowerUpStrings.DropTag(Kind);
            Vector2 size = withDescription ? HoverTagSize : TagSize;
            _tag.rectTransform.sizeDelta = size;
            Transform box = _tag.transform.childCount > 0 ? _tag.transform.GetChild(0) : null;
            if (box != null)
            {
                box.localScale = new Vector3(size.x + 0.2f, size.y + 0.1f, 1f);
            }
        }

        private Vector3 TagPosition()
        {
            return _restPosition + Vector3.up * _tagHeight;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_lifetime > 0f && _age >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            float bob = Mathf.Sin(_age * _bobRate * Mathf.PI * 2f) * _bobHeight;
            transform.position = _restPosition + Vector3.up * bob;

            // The last quarter of its life it fades, as a warning that it is about to go.
            if (_lifetime > 0f)
            {
                float left = _lifetime - _age;
                float fade = Mathf.Clamp01(left / (_lifetime * 0.25f));
                Color color = _sprite.color;
                color.a = Mathf.Lerp(0.2f, 1f, fade);
                _sprite.color = color;
            }
        }

        // The tag is a separate object; it goes when the drop goes (collected, expired, level over).
        private void OnDestroy()
        {
            if (_tag == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_tag.gameObject);
            }
            else
            {
                DestroyImmediate(_tag.gameObject);
            }
        }

        /// <summary>True if a click at <paramref name="world"/> lands on this drop.</summary>
        public bool Covers(Vector3 world)
        {
            Vector3 centre = _restPosition;
            centre.z = world.z;
            return (centre - world).sqrMagnitude <= _pickRadius * _pickRadius;
        }
    }
}
