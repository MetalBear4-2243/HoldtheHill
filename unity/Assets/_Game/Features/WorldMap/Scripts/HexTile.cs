using System;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>One hex on the map: fill, owned outline, kind marker, buff icon and a polygon collider for clicks.</summary>
    [RequireComponent(typeof(PolygonCollider2D))]
    public class HexTile : MonoBehaviour
    {
        public static readonly Color MoonColour = new Color32(0x4a, 0x4f, 0x7a, 0xff);
        public static readonly Color OwnedOutline = new Color32(0xff, 0xd8, 0x4a, 0xff);
        public const float DimmedAlpha = 0.35f;
        const float HighlightBoost = 0.25f;

        // The buff icon sits in the middle of a plain hex. Beside a kind marker (the boss skull) it shrinks to a
        // corner badge and the marker moves up-left to make room.
        static readonly Vector3 BuffIconAlonePosition = Vector3.zero;
        const float BuffIconAloneScale = 0.75f;
        static readonly Vector3 BuffIconBadgePosition = new Vector3(0.18f, -0.2f, 0f);
        const float BuffIconBadgeScale = 0.42f;
        static readonly Vector3 MarkerBesideBadgePosition = new Vector3(-0.07f, 0.06f, 0f);

        [SerializeField] SpriteRenderer _fill;
        [SerializeField] SpriteRenderer _outline;
        [SerializeField] SpriteRenderer _icon;
        [SerializeField] Sprite _startFlag;
        [SerializeField] Sprite _bossSkull;
        [SerializeField] Sprite _moonIcon;
        [SerializeField] SpriteRenderer _buffIcon;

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
                bool besideBadge = s != null && _buffIcon != null && e.Buff != null && e.Buff.Icon != null;
                _icon.transform.localPosition = besideBadge ? MarkerBesideBadgePosition : Vector3.zero;
            }

            if (_buffIcon != null)
            {
                Sprite b = e.Buff != null ? e.Buff.Icon : null;
                _buffIcon.sprite = b;
                _buffIcon.enabled = b != null;
                bool badge = IconFor(e.Kind) != null;
                _buffIcon.transform.localPosition = badge ? BuffIconBadgePosition : BuffIconAlonePosition;
                _buffIcon.transform.localScale = Vector3.one * (badge ? BuffIconBadgeScale : BuffIconAloneScale);
                Color bc = Color.white;
                bc.a = alpha;
                _buffIcon.color = bc;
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
