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

        private TMP_Text _text;
        private bool _captured;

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
