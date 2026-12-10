using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The description box of a locked kingdom on the kingdom page: its crest, name, one line about it, and a
    /// price tag with "Coming soon" under it, in that kingdom's own colours (frame in its accent, text in its
    /// ink on its fill). One box serves every locked tile; <see cref="LockedKingdomShelf"/> shows and hides it.
    /// It sits in its own strip under the rows of icons, so it covers nothing, and slides along the strip to
    /// stand under the icon it describes. It never takes the pointer, so it cannot steal the hover it was
    /// opened by.
    /// </summary>
    public class KingdomHoverBox : MonoBehaviour
    {
        [SerializeField] private RectTransform _box;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _fill;
        [SerializeField] private Image _crest;
        [SerializeField] private Image _rule;
        [SerializeField] private Image _priceFrame;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _blurb;
        [SerializeField] private TMP_Text _price;
        [SerializeField] private TMP_Text _soon;

        /// <summary>The kingdom the box shows, or null while hidden.</summary>
        public LockedKingdom Showing { get; private set; }

        public bool Shown => _box != null && _box.gameObject.activeSelf;

        /// <summary>The box's own rectangle.</summary>
        public RectTransform BoxRect => _box;

        public string NameText => _name != null ? _name.text : "";

        public string BlurbText => _blurb != null ? _blurb.text : "";

        public string PriceText => _price != null ? _price.text : "";

        public string SoonText => _soon != null ? _soon.text : "";

        public Color InkColour => _name != null ? _name.color : Color.clear;

        public Color FillColour => _fill != null ? _fill.color : Color.clear;

        /// <summary>Shows the box for a kingdom, in its strip, under the tile's column.</summary>
        private bool _fontsSet;

        // The box's words take the page's own font (the kit's, as every other label on the page does through
        // KitText); they were in the default font (CUT3, 12-09). The tint stays the kingdom's: Show sets it.
        private void UsePageFont()
        {
            if (_fontsSet)
            {
                return;
            }

            _fontsSet = true;
            UsePageFont(_name, KitText.Role.Title);
            UsePageFont(_blurb, KitText.Role.Body, BlurbFontScale);
            UsePageFont(_price, KitText.Role.Body);
            UsePageFont(_soon, KitText.Role.Body);
        }

        private const float BlurbFontScale = 1.25f;

        private static void UsePageFont(TMP_Text text, KitText.Role role, float scale = 1f)
        {
            if (text != null && text.GetComponent<KitText>() == null)
            {
                // The kit's pixel body font reads smaller than the default font at the same size (the blurb only:
                // the price and its line have no room to grow).
                text.fontSize *= scale;
                text.fontSizeMax *= scale;

                text.gameObject.AddComponent<KitText>().Configure(role, useKitColour: false);
            }
        }

        public void Show(LockedKingdom kingdom, string priceLabel, string comingSoon, RectTransform tile)
        {
            if (kingdom == null || _box == null)
            {
                Hide();
                return;
            }

            UsePageFont();

            Showing = kingdom;
            _frame.color = kingdom.Accent;
            _fill.color = kingdom.Fill;
            if (_rule != null) _rule.color = kingdom.Accent;
            if (_priceFrame != null) _priceFrame.color = kingdom.Accent;
            _crest.sprite = kingdom.Icon;
            _crest.enabled = kingdom.Icon != null;
            _name.text = kingdom.Name;
            _blurb.text = kingdom.Blurb;
            _price.text = priceLabel;
            _soon.text = comingSoon;
            _box.gameObject.SetActive(true);
            _box.SetAsLastSibling();

            // After the box is on: a kit text sets its own colour as it turns on, and the kingdom's ink goes over it.
            _name.color = kingdom.Ink;
            _blurb.color = kingdom.Ink;
            _price.color = kingdom.Ink;
            _soon.color = kingdom.Ink;
            if (tile != null) Place(tile);
        }

        public void Hide()
        {
            Showing = null;
            if (_box != null) _box.gameObject.SetActive(false);
        }

        /// <summary>
        /// The x of the box's centre: under the tile's centre, pushed back inside the strip's left and right
        /// edges. A box wider than the strip sits in the strip's middle.
        /// </summary>
        public static float DockX(float tileCentreX, float boxWidth, float stripMinX, float stripMaxX)
        {
            if (stripMaxX - stripMinX <= boxWidth) return (stripMinX + stripMaxX) * 0.5f;
            return Mathf.Clamp(tileCentreX, stripMinX + boxWidth * 0.5f, stripMaxX - boxWidth * 0.5f);
        }

        // The box keeps its authored height in the strip; only its x follows the tile. Its anchors and pivot
        // are its parent's centre (authored so), so the parent's own x is its anchored x.
        private void Place(RectTransform tile)
        {
            var parent = (RectTransform)_box.parent;
            var corners = new Vector3[4];
            tile.GetWorldCorners(corners);
            float tileX = parent.InverseTransformPoint((corners[0] + corners[2]) * 0.5f).x;
            float x = DockX(tileX, _box.rect.width, parent.rect.xMin, parent.rect.xMax);
            _box.anchoredPosition = new Vector2(x - parent.rect.center.x, _box.anchoredPosition.y);
        }

#if UNITY_EDITOR
        public void SetForAuthoring(RectTransform box, Image frame, Image fill, Image crest, Image rule, Image priceFrame,
            TMP_Text name, TMP_Text blurb, TMP_Text price, TMP_Text soon)
        {
            _box = box;
            _frame = frame;
            _fill = fill;
            _crest = crest;
            _rule = rule;
            _priceFrame = priceFrame;
            _name = name;
            _blurb = blurb;
            _price = price;
            _soon = soon;
        }
#endif
    }
}
