using System;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>One hex on the map: fill, owned outline, kind marker and a polygon collider for clicks.</summary>
    [RequireComponent(typeof(PolygonCollider2D))]
    public class HexTile : MonoBehaviour
    {
        public static readonly Color MoonColour = new Color32(0x4a, 0x4f, 0x7a, 0xff);
        public static readonly Color OwnedOutline = new Color32(0xff, 0xd8, 0x4a, 0xff);
        public const float DimmedAlpha = 0.35f;
        const float HighlightBoost = 0.25f;

        [SerializeField] SpriteRenderer _fill;
        [SerializeField] SpriteRenderer _outline;
        [SerializeField] SpriteRenderer _icon;
        [SerializeField] Sprite _startFlag;
        [SerializeField] Sprite _bossSkull;
        [SerializeField] Sprite _moonIcon;

        public HexEntry Entry { get; private set; }

        public event Action<HexTile> Clicked;
        public event Action<HexTile> Hovered;
        public event Action<HexTile> Unhovered;

        public void Show(HexEntry e, HexStatus status, bool regionHighlighted, bool dimmed)
        {
            Entry = e;
            float alpha = dimmed ? DimmedAlpha : 1f;

            if (_fill != null)
            {
                Color c = BaseColour(e);
                if (regionHighlighted) c = Color.Lerp(c, Color.white, HighlightBoost);
                c.a = alpha;
                _fill.color = c;
            }

            if (_outline != null)
            {
                _outline.enabled = status == HexStatus.Owned;
                Color o = OwnedOutline;
                o.a = alpha;
                _outline.color = o;
            }

            if (_icon != null)
            {
                Sprite s = IconFor(e.Kind);
                _icon.sprite = s;
                _icon.enabled = s != null;
                Color ic = Color.white;
                ic.a = alpha;
                _icon.color = ic;
            }
        }

        static Color BaseColour(HexEntry e)
        {
            if (e.Kind == HexKind.Moon || e.Region == null) return MoonColour;
            return e.Region.Colour;
        }

        Sprite IconFor(HexKind kind)
        {
            switch (kind)
            {
                case HexKind.Start: return _startFlag;
                case HexKind.Boss: return _bossSkull;
                case HexKind.Moon: return _moonIcon;
                default: return null;
            }
        }

        void OnMouseDown() => Clicked?.Invoke(this);

        void OnMouseEnter() => Hovered?.Invoke(this);

        void OnMouseExit() => Unhovered?.Invoke(this);
    }
}
