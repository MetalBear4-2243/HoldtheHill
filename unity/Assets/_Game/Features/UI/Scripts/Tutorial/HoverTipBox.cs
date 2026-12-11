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
        /// <param name="beside">The box goes to the piece's left (else its right), never above or below it.</param>
        public void Show(string text, RectTransform anchor, Object owner, bool beside = false)
        {
            if (_box == null || _text == null || anchor == null)
            {
                return;
            }

            _owner = owner;
            _text.text = text;
            _box.gameObject.SetActive(true);
            // The box sizes itself to its text: lay it out now, so it is placed by the size it will be drawn at.
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(_box);

            OnTop();

            // Worked out in the root canvas's own space, so it is the same on an overlay canvas and on a camera canvas.
            Canvas canvas = _box.GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
            if (root == null)
            {
                return;
            }

            Vector3[] corners = s_corners;
            anchor.GetWorldCorners(corners);
            Vector2 low = root.InverseTransformPoint(corners[0]);
            Vector2 high = root.InverseTransformPoint(corners[2]);
            float scale = root.lossyScale.x != 0f ? _box.lossyScale.x / root.lossyScale.x : 1f;
            Vector2 at = beside
                ? PlaceBeside(low, high, _box.rect.size * scale, root.rect, _gap * scale)
                : Place(low, high, _box.rect.size * scale, root.rect, _gap * scale);
            _box.position = root.TransformPoint(at);
        }

        /// <summary>
        /// Where the box's middle goes, in the canvas's own units: above a piece in the lower half of the screen and
        /// below one in the upper half, centred on it, and pushed sideways to stay on the screen.
        /// </summary>
        public static Vector2 Place(Vector2 anchorLow, Vector2 anchorHigh, Vector2 boxSize, Rect screen, float gap)
        {
            float centreX = (anchorLow.x + anchorHigh.x) * 0.5f;
            float centreY = (anchorLow.y + anchorHigh.y) * 0.5f;
            float halfWide = boxSize.x * 0.5f;
            float halfHigh = boxSize.y * 0.5f;
            float y = centreY > screen.center.y ? anchorLow.y - gap - halfHigh : anchorHigh.y + gap + halfHigh;
            float min = screen.xMin + halfWide + 4f;
            float max = Mathf.Max(min, screen.xMax - halfWide - 4f);
            return new Vector2(Mathf.Clamp(centreX, min, max), y);
        }

        /// <summary>
        /// Where the box's middle goes when it opens beside a piece: to the piece's left, level with it, or to its
        /// right when the left has no room, and pushed up or down to stay on the screen. A piece in a column of
        /// buttons (the tower panel's Upgrade over Sell) uses it, so the box covers no button.
        /// </summary>
        public static Vector2 PlaceBeside(Vector2 anchorLow, Vector2 anchorHigh, Vector2 boxSize, Rect screen, float gap)
        {
            float halfWide = boxSize.x * 0.5f;
            float halfHigh = boxSize.y * 0.5f;
            float left = anchorLow.x - gap - halfWide;
            float x = left - halfWide >= screen.xMin + 4f ? left : anchorHigh.x + gap + halfWide;
            float min = screen.yMin + halfHigh + 4f;
            float max = Mathf.Max(min, screen.yMax - halfHigh - 4f);
            return new Vector2(x, Mathf.Clamp((anchorLow.y + anchorHigh.y) * 0.5f, min, max));
        }

        // The box draws over every other piece of the HUD (the Next wave button beside the last tower card too).
        // It has no raycaster, so it still takes no clicks.
        private void OnTop()
        {
            if (_onTop != null)
            {
                return;
            }

            _onTop = _box.GetComponent<Canvas>();
            if (_onTop == null)
            {
                _onTop = _box.gameObject.AddComponent<Canvas>();
            }

            _onTop.overrideSorting = true;
            _onTop.sortingOrder = TopSortingOrder;
        }

        /// <summary>Above every HUD canvas (the highest of them is the pause menu's).</summary>
        public const int TopSortingOrder = 900;

        private Canvas _onTop;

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
