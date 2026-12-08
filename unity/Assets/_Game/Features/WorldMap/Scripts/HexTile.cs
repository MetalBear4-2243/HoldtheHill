using System;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>How one hex should look right now. Filled by the World Map screen from the campaign state.</summary>
    public struct HexLook
    {
        public HexStatus Status;

        /// <summary>Wedges won, 0 to 6.</summary>
        public int Wins;

        /// <summary>The wedge to play next, 1 to 6; 0 when none (out of reach, claimed, or only the siege is left).</summary>
        public int NextWedge;

        /// <summary>The next fight was lost at least once.</summary>
        public bool Tried;

        /// <summary>A kingdom tile (or the Moon) with all six wedges won and its siege still to win.</summary>
        public bool SiegePending;

        /// <summary>A kingdom tile whose moon thread is still whole.</summary>
        public bool Tied;
        public bool Highlighted;
        public bool Dimmed;
        /// <summary>Choosing a start: nothing is out of reach yet, so no hex is shaded.</summary>
        public bool Unshaded;
        public bool Selected;

        /// <summary>The colour of a won wedge (the player's kingdom colour).</summary>
        public Color WonColour;
    }

    /// <summary>
    /// One hex on the map. Layers, bottom to top: flat region colour (fallback), ground art, six wedge
    /// fills, the out-of-reach shade, six wedge outlines, the claimed outline, the reward emblem, the
    /// corner markers and the selection ring. A polygon collider takes the clicks.
    /// </summary>
    /// <remarks>
    /// Art slots (each a named child SpriteRenderer of the Hex_Base prefab): Fill, Ground, Rim, Dividers, Wedge Fill 1-6,
    /// Shade, Wedge Outline 1-6, Outline, Reward, Buff Icon, Marker, Crack, Select. The ground, the rim and the
    /// emblem come from the hex's <see cref="HexEntry"/>; the rest are set on the prefab.
    /// </remarks>
    [RequireComponent(typeof(PolygonCollider2D))]
    public class HexTile : MonoBehaviour
    {
        public static readonly Color MoonColour = new Color32(0x4a, 0x4f, 0x7a, 0xff);
        public static readonly Color OwnedOutline = new Color32(0xff, 0xd8, 0x4a, 0xff);

        /// <summary>
        /// Won wedges are green (the side panel's Won rows are green too), never the claimed hex's gold, so a hex
        /// with a gold medallion never reads yellow on yellow. Multiplies the hatched won art (drawn yellow).
        /// </summary>
        public static readonly Color WonTint = new Color(0.45f, 1f, 0.5f, 1f);

        /// <summary>
        /// The next fight's outline and glow on the selected hex: sky blue, so it never reads as the white selection
        /// ring round the whole hex (AX 13). Blue against white also holds in protan and deutan vision.
        /// </summary>
        public static readonly Color NextColour = new Color32(0x8c, 0xd8, 0xff, 0xff);
        public const float DimmedAlpha = 0.35f;
        const float HighlightBoost = 0.25f;

        /// <summary>How dark the shade lies over a hex that cannot be fought on yet (DESIGN 3.2: dimmed 45%).</summary>
        public const float OutOfReachShade = 0.45f;
        const float ChoosingDimShade = 0.6f;
        const float WonFillAlpha = 0.55f;
        const float WaitingWedgeShade = 0.35f;
        const float PulseSeconds = 1f;

        static readonly Vector3 BuffBadgePosition = new Vector3(0.2f, -0.2f, 0f);
        const float BuffBadgeScale = 0.45f;

        [SerializeField] SpriteRenderer _fill;
        [SerializeField] SpriteRenderer _ground;
        [Tooltip("A kingdom tile's region rim (HexEntry.Rim), over the ground. Hidden when the hex has none.")]
        [SerializeField] SpriteRenderer _rim;
        [Tooltip("The six spokes that cut the hex into its wedges. Shown on every hex, never tinted.")]
        [SerializeField] SpriteRenderer _dividers;
        [SerializeField] SpriteRenderer[] _wedgeFills = new SpriteRenderer[0];
        [SerializeField] SpriteRenderer _shade;
        [SerializeField] SpriteRenderer[] _wedgeOutlines = new SpriteRenderer[0];
        [Tooltip("A tick on each won wedge, so won never reads by colour alone.")]
        [SerializeField] SpriteRenderer[] _wedgeWonMarks = new SpriteRenderer[0];
        [Tooltip("A big check badge on each won wedge (dark rim, light disc, dark tick), between the medallion and the edge.")]
        [SerializeField] SpriteRenderer[] _wedgeWonChecks = new SpriteRenderer[0];
        [SerializeField] SpriteRenderer _outline;
        [SerializeField] SpriteRenderer _reward;
        [SerializeField] SpriteRenderer _buffIcon;
        [SerializeField] SpriteRenderer _marker;
        [SerializeField] SpriteRenderer _crack;
        [SerializeField] SpriteRenderer _select;

        [Tooltip("Shown on a kingdom tile while its moon thread is whole; pulses when the siege is the next fight.")]
        [SerializeField] Sprite _tiedMarker;

        [Tooltip("The next fight's outline, animated: four frames per wedge, wedge 1 first (24 in all). Empty keeps the still outline.")]
        [SerializeField] Sprite[] _nextFrames = new Sprite[0];
        [SerializeField, Min(1f)] float _nextFramesPerSecond = 6.7f;

        [Tooltip("The badge that replaces the collar while the siege is the next fight (animated).")]
        [SerializeField] Sprite[] _siegeBadgeFrames = new Sprite[0];
        [SerializeField, Min(1f)] float _siegeFramesPerSecond = 4.5f;
        [SerializeField] Vector3 _siegeBadgePosition = new Vector3(0.22f, 0.24f, 0f);
        [SerializeField] Vector3 _tiedMarkerPosition = new Vector3(0f, 0.3f, 0f);

        const int FramesPerWedge = 4;
        Sprite[] _stillOutlines;
        int _pulsingWedge = -1;
        bool _siegeBadge;

        SpriteRenderer _pulsing;
        SpriteRenderer _pulsingFill;
        SpriteRenderer _pulsingMarker;

        public HexEntry Entry { get; private set; }

        /// <summary>The look last shown. For tests and the offscreen renders.</summary>
        public HexLook Look { get; private set; }

        public event Action<HexTile> Clicked;
        public event Action<HexTile> Hovered;
        public event Action<HexTile> Unhovered;

        /// <summary>Tells the tile which hex it is, before its first <see cref="Show(HexEntry, HexLook)"/>.</summary>
        public void Assign(HexEntry e) => Entry = e;

        /// <summary>The pre-campaign call: status only, no wedges.</summary>
        public void Show(HexEntry e, HexStatus status, bool regionHighlighted, bool dimmed)
        {
            Show(e, new HexLook
            {
                Status = status, Highlighted = regionHighlighted, Dimmed = dimmed,
                Wins = status == HexStatus.Owned ? FightTuning.WedgesPerHex : 0, WonColour = OwnedOutline,
            });
        }

        public void Show(HexEntry e, HexLook look)
        {
            Entry = e;
            Look = look;
            bool owned = look.Status == HexStatus.Owned;
            bool fightable = MapRules.CanFight(look.Status);

            if (_fill != null)
            {
                Color c = BaseColour(e);
                if (look.Highlighted) c = Color.Lerp(c, Color.white, HighlightBoost);
                _fill.color = c;
            }

            if (_ground != null)
            {
                _ground.sprite = e.Ground;
                _ground.enabled = e.Ground != null;
                _ground.color = look.Highlighted ? Color.Lerp(Color.white, new Color(1f, 1f, 0.8f), 0.5f) : Color.white;
            }

            if (_rim != null)
            {
                _rim.sprite = e.Rim;
                _rim.enabled = e.Rim != null;
                _rim.color = _ground != null ? _ground.color : Color.white;
            }

            // Out of reach, behind a closed border, or not the hovered region while choosing a start:
            // a dark shade over the ground. The reward emblem sits above it, so the prize still reads.
            if (_shade != null)
            {
                float shade = look.Dimmed ? ChoosingDimShade : owned || fightable || look.Unshaded ? 0f : OutOfReachShade;
                _shade.enabled = shade > 0f;
                _shade.color = new Color(0f, 0f, 0f, shade);
            }

            if (_dividers != null)
            {
                _dividers.enabled = true;
                _dividers.color = owned ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
            }

            ShowWedges(look, owned, fightable);

            if (_outline != null)
            {
                _outline.enabled = owned;
                _outline.color = OwnedOutline;
            }

            if (_reward != null)
            {
                _reward.sprite = e.Emblem;
                _reward.enabled = e.Emblem != null;
                _reward.color = owned || fightable || look.Unshaded ? Color.white : new Color(0.82f, 0.82f, 0.82f, 1f);
            }

            // A boss hex shows the boss as its emblem and its bonus as a small corner badge.
            if (_buffIcon != null)
            {
                Sprite badge = e.Kind == HexKind.Boss && e.Buff != null ? e.Buff.Icon : null;
                _buffIcon.sprite = badge;
                _buffIcon.enabled = badge != null;
                _buffIcon.transform.localPosition = BuffBadgePosition;
                _buffIcon.transform.localScale = Vector3.one * BuffBadgeScale;
            }

            // A tied kingdom wears the moon collar; once only its siege is left the collar gives way to
            // the siege badge (a mound with a "!"), which is animated and bigger.
            _pulsingMarker = null;
            _siegeBadge = false;
            if (_marker != null)
            {
                bool badge = look.SiegePending && _siegeBadgeFrames.Length > 0;
                bool tied = look.Tied && _tiedMarker != null;
                _marker.sprite = badge ? _siegeBadgeFrames[0] : tied ? _tiedMarker : null;
                _marker.enabled = badge || tied;
                _marker.color = Color.white;
                _marker.transform.localPosition = badge ? _siegeBadgePosition : _tiedMarkerPosition;
                _marker.transform.localScale = Vector3.one * (badge ? 1f : 0.6f);
                _siegeBadge = badge;
                if (!badge && tied && look.SiegePending) _pulsingMarker = _marker;
            }

            if (_crack != null)
            {
                _crack.enabled = look.Tried && fightable;
            }

            if (_select != null)
            {
                _select.enabled = look.Selected;
            }
        }

        void ShowWedges(HexLook look, bool owned, bool fightable)
        {
            _pulsing = null;
            _pulsingFill = null;
            _pulsingWedge = -1;
            KeepStillOutlines();
            Color won = look.WonColour;
            won.a = WonFillAlpha;

            // A claimed hex drops its wedge lines: the whole reward shows in colour (DESIGN 3.2).
            bool show = !owned && (fightable || look.Wins > 0);
            for (int i = 0; i < _wedgeFills.Length; i++)
            {
                SpriteRenderer fill = _wedgeFills[i];
                SpriteRenderer line = i < _wedgeOutlines.Length ? _wedgeOutlines[i] : null;
                bool isWon = i < look.Wins;
                bool isNext = fightable && i + 1 == look.NextWedge;

                if (fill != null)
                {
                    // On the selected hex the next wedge glows (a pale pulsing fill), so it reads apart from the
                    // white selection ring round the whole hex (AX 13).
                    bool glow = isNext && look.Selected;
                    fill.enabled = show && (!isNext || glow);
                    fill.color = glow ? WithAlpha(NextColour, 0.3f) : isWon ? won : new Color(0f, 0f, 0f, WaitingWedgeShade);
                    if (show && glow) _pulsingFill = fill;
                }

                if (i < _wedgeWonMarks.Length && _wedgeWonMarks[i] != null)
                {
                    _wedgeWonMarks[i].enabled = show && isWon;
                    _wedgeWonMarks[i].color = WonTint;
                }

                if (i < _wedgeWonChecks.Length && _wedgeWonChecks[i] != null)
                {
                    _wedgeWonChecks[i].enabled = show && isWon;
                }

                // The next fight's white outline only on the selected hex, where the side panel's "Next" row
                // explains it; elsewhere the next wedge is simply left unshaded. (Bare white outlines on every
                // contested hex read as unexplained "V" marks.)
                if (line != null)
                {
                    line.enabled = show && (isWon || (isNext && look.Selected));
                    line.color = isNext ? NextColour : OwnedOutline;
                    if (_stillOutlines != null && i < _stillOutlines.Length) line.sprite = _stillOutlines[i];
                    if (show && isNext && look.Selected)
                    {
                        _pulsing = line;
                        _pulsingWedge = i;
                        if (HasNextFrames(i)) line.sprite = _nextFrames[i * FramesPerWedge];
                    }
                }
            }
        }

        // The outline sprites the prefab was built with, so a wedge that stops being "next" gets its own back.
        void KeepStillOutlines()
        {
            if (_stillOutlines != null) return;
            _stillOutlines = new Sprite[_wedgeOutlines.Length];
            for (int i = 0; i < _wedgeOutlines.Length; i++)
                _stillOutlines[i] = _wedgeOutlines[i] != null ? _wedgeOutlines[i].sprite : null;
        }

        bool HasNextFrames(int wedge) => _nextFrames != null && _nextFrames.Length >= (wedge + 1) * FramesPerWedge
                                         && _nextFrames[wedge * FramesPerWedge] != null;

        // The next wedge's outline plays its four frames and breathes (1 s loop); the siege badge plays
        // its frames; the collar on an old-art hex breathes. Unscaled time: the map has no game clock.
        void Update()
        {
            if (_pulsing == null && _pulsingFill == null && _pulsingMarker == null && !_siegeBadge) return;
            // Reduce Motion: everything holds still at full strength (frame 0 of each animation).
            bool still = HoldTheHill.Core.Settings.GameSettingsBridge.ReducedMotion;
            float time = still ? 0f : Time.unscaledTime;
            float wave = still ? 1f : 0.5f + 0.5f * Mathf.Cos(time * (2f * Mathf.PI / PulseSeconds));
            if (_pulsingFill != null)
            {
                _pulsingFill.color = WithAlpha(NextColour, Mathf.Lerp(0.15f, 0.4f, wave));
            }

            if (_pulsing != null)
            {
                Color c = _pulsing.color;
                c.a = Mathf.Lerp(0.7f, 1f, wave);
                _pulsing.color = c;
                if (_pulsingWedge >= 0 && HasNextFrames(_pulsingWedge))
                {
                    int frame = (int)(time * _nextFramesPerSecond) % FramesPerWedge;
                    _pulsing.sprite = _nextFrames[_pulsingWedge * FramesPerWedge + frame];
                }
            }

            if (_siegeBadge && _marker != null && _siegeBadgeFrames.Length > 0)
            {
                int frame = (int)(time * _siegeFramesPerSecond) % _siegeBadgeFrames.Length;
                _marker.sprite = _siegeBadgeFrames[frame];
            }

            if (_pulsingMarker != null)
            {
                _pulsingMarker.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.15f, wave);
            }
        }

        static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        static Color BaseColour(HexEntry e)
        {
            if (e.Kind == HexKind.Moon || e.Region == null) return MoonColour;
            return e.Region.Colour;
        }

        void OnMouseDown() => Clicked?.Invoke(this);

        void OnMouseEnter() => Hovered?.Invoke(this);

        void OnMouseExit() => Unhovered?.Invoke(this);
    }
}
