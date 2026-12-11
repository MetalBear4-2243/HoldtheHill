using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Sets a text in the kit's title or body pixel font, at the nearest whole-pixel size to its own size, and
    /// optionally in the text colour of the kit piece it sits on. Small text keeps its own (team) font and takes
    /// only the colour: the thin pixel fonts were too hard to read small (Nilly, 12-06). With no kit it goes back
    /// to its own font, size, style and colour.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class KitText : KitElement
    {
        public enum Role
        {
            Body,
            Title,

            /// <summary>Small text (costs, hover boxes, the queen's speech, help): own font, kit colour.</summary>
            Small,
        }

        [SerializeField] private Role _role = Role.Body;

        [Tooltip("Use the text colour of the kit piece below (for labels drawn on a kit piece).")]
        [SerializeField] private bool _useKitColour = true;

        [SerializeField] private KitSlot _colourFrom = KitSlot.ButtonNormal;

        [Tooltip("A Body text that takes the kit's heavy label font when the kit has one (Army's body font is too thin for a button label).")]
        [SerializeField] private bool _heavyLabel;

        [Tooltip("A small button's label (FX4 12-10). In a kit with a heavy label font of its own (Army) the label takes that font, "
            + "at the largest whole-pixel size that fits, on a plain plate inside the button's frame: Army's frame lines "
            + "are as dark as its label colour, and its frame leaves a small button almost no face. Other kits: no change.")]
        [SerializeField] private bool _labelPlate;

        [Tooltip("The plate's colour: Army's parchment tan, 7.8:1 under its black label.")]
        [SerializeField] private Color _plateColour = new Color32(193, 148, 105, 255);

        [Tooltip("How far inside the button the plate's edge sits, in canvas units (left and right, top and bottom).")]
        [SerializeField] private Vector2 _plateInset = new Vector2(12f, 12f);

        /// <summary>True for a small button's label that sits on a plate in a kit with a heavy label font.</summary>
        public bool LabelPlate => _labelPlate;

        /// <summary>True while the label is drawn on its plate.</summary>
        public bool PlateShown => _plate != null && _plate.enabled;

        private TMP_Text _text;
        private bool _captured;
        private UnityEngine.UI.Image _plate;
        private bool _plated;
        private string _platedText;
        private float _platedTopSize;
        private bool _originalAutoSize;
        private TextWrappingModes _originalWrap;
        private Vector4 _originalMargin;

        /// <summary>
        /// Sets up a KitText added in code: its role, and whether it takes the kit's text colour (false keeps
        /// the colour its owner gives it, which the owner must set again after the kit is applied).
        /// </summary>
        public void Configure(Role role, bool useKitColour)
        {
            _role = role;
            _useKitColour = useKitColour;
            if (isActiveAndEnabled)
            {
                Apply();
            }
        }

        /// <summary>Title and Body texts take the kit's pixel fonts; Small keeps its own font.</summary>
        public Role TextRole => _role;

        /// <summary>True for a Body label that takes the kit's heavy label font (<see cref="KingdomUiKit.HeavyLabelFont"/>).</summary>
        public bool HeavyLabel => _heavyLabel;
        private bool _themed;
        private TMP_FontAsset _originalFont;
        private Material _originalMaterial;
        private Color _originalColor;
        private float _originalSize;
        private float _originalSizeMin;
        private float _originalSizeMax;
        private FontStyles _originalStyle;

        protected override void ApplyKit(KingdomUiKit kit)
        {
            Capture();
            if (kit != null && _labelPlate && kit.HasOwnHeavyLabelFont)
            {
                ApplyPlate(kit);
                return;
            }

            HidePlate();
            if (kit != null && _role == Role.Small)
            {
                _themed = true;
                _text.font = _originalFont;
                _text.fontSharedMaterial = _originalMaterial;
                _text.fontStyle = _originalStyle;
                _text.fontSize = _originalSize;
                _text.fontSizeMin = _originalSizeMin;
                _text.fontSizeMax = _originalSizeMax;
                _text.color = KitColour(kit);
                return;
            }

            TMP_FontAsset font = kit == null ? null : _role == Role.Title ? kit.TitleFont : _heavyLabel ? kit.HeavyLabelFont : kit.BodyFont;
            if (font == null)
            {
                Restore();
                return;
            }

            _themed = true;
            _text.font = font;
            _text.fontSharedMaterial = font.material;
            // Pixel fonts have no bold or italic cut; faked ones smear the pixels.
            _text.fontStyle = _originalStyle & ~(FontStyles.Bold | FontStyles.Italic);
            _text.fontSize = PixelSize(_originalSize);
            _text.fontSizeMin = PixelSize(_originalSizeMin);
            _text.fontSizeMax = PixelSize(_originalSizeMax);

            _text.color = KitColour(kit);
        }

        // The label in the kit's heavy font on a plate. The plate is a plain Image made once, drawn just under the
        // label, inside the button's frame.
        private void ApplyPlate(KingdomUiKit kit)
        {
            _themed = true;
            _plated = true;
            TMP_FontAsset font = kit.HeavyLabelFont;
            _text.font = font;
            _text.fontSharedMaterial = font.material;
            _text.fontStyle = _originalStyle & ~(FontStyles.Bold | FontStyles.Italic);
            _text.enableAutoSizing = false;
            _text.textWrappingMode = TextWrappingModes.NoWrap;
            _text.color = KitColour(kit);
            _platedTopSize = PixelSize(_originalSize);
            if (_plate == null && transform.parent is RectTransform button)
            {
                var go = new GameObject("Label Plate", typeof(RectTransform));
                var rect = (RectTransform)go.transform;
                rect.SetParent(button, false);
                rect.SetSiblingIndex(transform.GetSiblingIndex());
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = _plateInset;
                rect.offsetMax = -_plateInset;
                go.layer = gameObject.layer;
                _plate = go.AddComponent<UnityEngine.UI.Image>();
                _plate.raycastTarget = false;
            }

            if (_plate != null)
            {
                _plate.color = _plateColour;
                _plate.enabled = true;
            }

            _platedText = null;
            FitPlate();
        }

        // The largest whole-pixel size at which the label fits the plate with a little air; never under two
        // screen pixels per font pixel.
        private void FitPlate()
        {
            _platedText = _text.text;
            float room = _plate != null ? _plate.rectTransform.rect.width - 8f : _text.rectTransform.rect.width;
            float high = _plate != null ? _plate.rectTransform.rect.height - 4f : _text.rectTransform.rect.height;
            float size = _platedTopSize;
            float step = KingdomUiKit.FontPixelSize;
            _text.fontSize = size;
            while (size > step * 2f)
            {
                Vector2 needs = _text.GetPreferredValues(_platedText);
                if (needs.x <= room && needs.y <= high)
                {
                    break;
                }

                size -= step;
                _text.fontSize = size;
            }
        }

        // A label's words change while it shows (1x and 2x, "Set in amber" and "Refund"): it is fitted again.
        private void LateUpdate()
        {
            if (_plated && !ReferenceEquals(_platedText, _text.text))
            {
                FitPlate();
            }
        }

        private void HidePlate()
        {
            if (!_plated)
            {
                return;
            }

            _plated = false;
            if (_plate != null)
            {
                _plate.enabled = false;
            }

            _text.enableAutoSizing = _originalAutoSize;
            _text.textWrappingMode = _originalWrap;
            _text.margin = _originalMargin;
        }

        private Color KitColour(KingdomUiKit kit)
        {
            KitPiece piece = kit.Piece(_colourFrom);
            return _useKitColour && piece != null && piece.HasText ? piece.Text : _originalColor;
        }

        /// <summary>The whole-pixel font size nearest to a size, never under two pixels per font pixel.</summary>
        public static float PixelSize(float size)
        {
            float step = KingdomUiKit.FontPixelSize;
            return Mathf.Max(step * 2f, Mathf.Round(size / step) * step);
        }

        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            _text = GetComponent<TMP_Text>();
            _originalFont = _text.font;
            _originalMaterial = _text.fontSharedMaterial;
            _originalColor = _text.color;
            _originalSize = _text.fontSize;
            _originalSizeMin = _text.fontSizeMin;
            _originalSizeMax = _text.fontSizeMax;
            _originalStyle = _text.fontStyle;
            _originalAutoSize = _text.enableAutoSizing;
            _originalWrap = _text.textWrappingMode;
            _originalMargin = _text.margin;
            _captured = true;
        }

        private void Restore()
        {
            if (!_themed)
            {
                return;
            }

            _themed = false;
            _text.font = _originalFont;
            _text.fontSharedMaterial = _originalMaterial;
            _text.fontStyle = _originalStyle;
            _text.fontSize = _originalSize;
            _text.fontSizeMin = _originalSizeMin;
            _text.fontSizeMax = _originalSizeMax;
            _text.color = _originalColor;
        }

#if UNITY_EDITOR
        public void SetForBuilder(Role role, bool useKitColour, KitSlot colourFrom)
        {
            _role = role;
            _useKitColour = useKitColour;
            _colourFrom = colourFrom;
        }

        public void SetHeavyLabelForBuilder(bool heavy)
        {
            _heavyLabel = heavy;
        }
#endif
    }
}
