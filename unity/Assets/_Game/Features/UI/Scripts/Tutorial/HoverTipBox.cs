using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The one tooltip box of the HUD. <see cref="HoverTip"/> pieces ask it to show their line; it
    /// sits beside the piece, on the side with more room, and never takes clicks.
    /// </summary>
    [DisallowMultipleComponent]
    public class HoverTipBox : MonoBehaviour
    {
        [Tooltip("The box; hidden while nothing is hovered.")]
        [SerializeField] private RectTransform _box;

        [SerializeField] private TMP_Text _text;

        [Tooltip("The gap between the hovered piece and the box, in pixels.")]
        [SerializeField] private float _gap = 10f;

        private static HoverTipBox s_current;
        private Object _owner;

        /// <summary>The HUD's tooltip box, or null outside the UI scene.</summary>
        public static HoverTipBox Current => s_current;

        /// <summary>The text on screen, or null. For tests.</summary>
        public string ShownText => _owner != null && _text != null ? _text.text : null;

        private void Awake()
        {
            if (_box != null)
            {
                _box.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            s_current = this;
        }

        private void OnDisable()
        {
            if (s_current == this)
            {
                s_current = null;
            }

            _owner = null;
            if (_box != null)
            {
                _box.gameObject.SetActive(false);
            }
        }

        /// <summary>Puts the box away whoever opened it (the result panel covers the HUD, P1a-3 12-08).</summary>
        public void HideAll()
        {
            _owner = null;
            if (_box != null)
            {
                _box.gameObject.SetActive(false);
            }
        }

        /// <summary>Shows <paramref name="text"/> beside <paramref name="anchor"/> for <paramref name="owner"/>.</summary>
        public void Show(string text, RectTransform anchor, Object owner)
        {
            if (_box == null || _text == null || anchor == null)
            {
                return;
            }

            _owner = owner;
            _text.text = text;
            _box.gameObject.SetActive(true);

            // On a screen-space overlay canvas world positions are screen pixels.
            Vector3[] corners = s_corners;
            anchor.GetWorldCorners(corners);
            float scale = _box.lossyScale.y;
            float halfHigh = _box.rect.height * 0.5f * scale;
            float halfWide = _box.rect.width * 0.5f * scale;
            float centreX = (corners[0].x + corners[2].x) * 0.5f;
            float centreY = (corners[0].y + corners[2].y) * 0.5f;
            float y = centreY > Screen.height * 0.5f
                ? corners[0].y - _gap * scale - halfHigh
                : corners[2].y + _gap * scale + halfHigh;
            float x = Mathf.Clamp(centreX, halfWide + 4f, Mathf.Max(halfWide + 4f, Screen.width - halfWide - 4f));
            _box.position = new Vector2(x, y);
        }

        /// <summary>Hides the box if <paramref name="owner"/> is the one that showed it.</summary>
        public void Hide(Object owner)
        {
            if (_owner != owner)
            {
                return;
            }

            _owner = null;
            if (_box != null)
            {
                _box.gameObject.SetActive(false);
            }
        }

        private static readonly Vector3[] s_corners = new Vector3[4];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_current = null;
        }
    }
}
