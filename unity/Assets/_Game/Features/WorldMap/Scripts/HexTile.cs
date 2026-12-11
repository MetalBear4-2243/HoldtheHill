using System;
using System.Collections.Generic;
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
        // The next wedge breathes on the shared Glimmer (Core/Animation/Glimmer.cs); it keeps no period of its own.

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

        /// <summary>The size every hex emblem is drawn at, in the sprite's own world units (a 64 px emblem at 128 pixels per unit).</summary>
        public const float EmblemSize = 0.5f;

        private Vector3 _rewardBaseScale;

        /// <summary>The scale that brings an emblem <paramref name="spriteSize"/> units across down to <see cref="EmblemSize"/>; 1 for one that fits.</summary>
        public static float EmblemScale(float spriteSize)
        {
            return spriteSize > EmblemSize + 0.001f ? EmblemSize / spriteSize : 1f;
        }
        [SerializeField] SpriteRenderer _buffIcon;
        [SerializeField] SpriteRenderer _marker;
        [SerializeField] SpriteRenderer _crack;
        [SerializeField] SpriteRenderer _select;

        [Tooltip("Shown on a kingdom tile while its moon thread is whole; pulses when the siege is the next fight.")]
        [SerializeField] Sprite _tiedMarker;

        [Tooltip("The arrow in the selected hex's next wedge, pointing in at the prize (its art is drawn in code).")]
        [SerializeField] SpriteRenderer _nextArrow;

        [Tooltip("The badge that replaces the collar while the siege is the next fight (animated).")]
        [SerializeField] Sprite[] _siegeBadgeFrames = new Sprite[0];
        [SerializeField, Min(1f)] float _siegeFramesPerSecond = 4.5f;
        [SerializeField] Vector3 _siegeBadgePosition = new Vector3(0.22f, 0.24f, 0f);
        [SerializeField] Vector3 _tiedMarkerPosition = new Vector3(0f, 0.3f, 0f);

        bool _siegeBadge;

        SpriteRenderer _pulsing;
        SpriteRenderer _pulsingFill;
        SpriteRenderer _pulsingMarker;

        // The next arrow's place (in its wedge, clear of the medallion) and the way it points (in, to the centre).
        bool _arrowShown;
        Vector3 _arrowPlace;
        Vector3 _arrowInward;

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
                // Every emblem is drawn the same size: the tower lands' mound is a 64 px tower sprite, twice the others.
                float scale = EmblemScale(e.Emblem != null ? Mathf.Max(e.Emblem.bounds.size.x, e.Emblem.bounds.size.y) : 0f);
                if (_rewardBaseScale == Vector3.zero)
                {
                    _rewardBaseScale = _reward.transform.localScale;
                }

                _reward.transform.localScale = _rewardBaseScale * scale;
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
            _arrowShown = false;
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

                // The next fight's sky-blue outline and arrow only on the selected hex, where the side panel's
                // "Next" row explains them; elsewhere the next wedge is simply left unshaded. (Bare outlines on
                // every contested hex read as unexplained marks; the old animated outline's "V" in a ring read as
                // a won check, so the next wedge now has an arrow, never a tick.)
                if (line != null)
                {
                    line.enabled = show && (isWon || (isNext && look.Selected));
                    line.color = isNext ? NextColour : OwnedOutline;
                    if (show && isNext && look.Selected)
                    {
                        _pulsing = line;
                        ShowArrow(i);
                    }
                }
            }

            if (_nextArrow != null) _nextArrow.enabled = _arrowShown;
        }

        // The arrow sits where a won wedge has its check (between the medallion and the edge) and points in, at
        // the prize. Its art is drawn for this wedge's direction, so its pixels stay square at every angle.
        void ShowArrow(int wedge)
        {
            if (_nextArrow == null) return;
            Vector3 place = wedge < _wedgeWonChecks.Length && _wedgeWonChecks[wedge] != null
                ? _wedgeWonChecks[wedge].transform.localPosition : Vector3.zero;
            if (place.sqrMagnitude < 1e-6f) return;
            _arrowInward = -place.normalized;
            _arrowPlace = place * ArrowPlaceShare;
            _nextArrow.sprite = NextArrowArt.For(_arrowInward);
            _nextArrow.color = Color.white;
            _nextArrow.transform.localPosition = _arrowPlace;
            _nextArrow.transform.localRotation = Quaternion.identity;
            _arrowShown = true;
        }

        // How far out the arrow sits, as a share of the check's distance (a little further out, clear of the
        // medallion), and how far it nudges in on each beat (2 art pixels).
        const float ArrowPlaceShare = 1.03f;
        const float ArrowNudge = 2f / 128f;

        // The next wedge's outline and glow breathe (the shared Glimmer, 2.8 s) and its arrow nudges in on the beat; the siege
        // badge plays its frames; the collar on an old-art hex breathes. Unscaled time: the map has no game clock.
        void Update()
        {
            if (_pulsing == null && _pulsingFill == null && _pulsingMarker == null && !_siegeBadge && !_arrowShown) return;
            // Reduce Motion: everything holds still at full strength (frame 0 of each animation).
            bool still = HoldTheHill.Core.Settings.GameSettingsBridge.ReducedMotion;
            float time = still ? 0f : Time.unscaledTime;
            float wave = HoldTheHill.Core.Animation.Glimmer.Wave();   // the shared slow swell (play-test 1: 1 s read as flashing)
            if (_pulsingFill != null)
            {
                _pulsingFill.color = WithAlpha(NextColour, Mathf.Lerp(0.15f, 0.4f, wave));
            }

            if (_pulsing != null)
            {
                // Sky blue to white and back, so the outline pulses in colour as well as strength.
                Color c = Color.Lerp(NextColour, Color.white, 0.6f * (1f - wave));
                c.a = Mathf.Lerp(0.8f, 1f, wave);
                _pulsing.color = c;
            }

            if (_arrowShown && _nextArrow != null)
            {
                _nextArrow.transform.localPosition = _arrowPlace + _arrowInward * (ArrowNudge * (1f - wave));
            }

            if (_siegeBadge && _marker != null && _siegeBadgeFrames.Length > 0)
            {
                int frame = (int)(time * _siegeFramesPerSecond) % _siegeBadgeFrames.Length;
                _marker.sprite = _siegeBadgeFrames[frame];
            }

            if (_pulsingMarker != null)
            {
                _pulsingMarker.transform.localScale = Vector3.one * Mathf.Lerp(0.96f, 1.04f, wave);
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

    /// <summary>
    /// The next wedge's arrow, drawn in code rather than an art file: a white arrow with the won check's dark rim, so
    /// it stands out on the sky-blue wedge, at the map art's 128 px a unit. It is drawn for the direction it points, so
    /// its pixels stay square at every wedge angle; one sprite per direction, kept for the session.
    /// </summary>
    static class NextArrowArt
    {
        const int Size = 32;
        const float PixelsPerUnit = 128f;
        const int RimSquared = 4;   // a 2 px rim, round at the corners
        static readonly Color32 RimColour = new Color32(0x1d, 0x1a, 0x14, 0xff);
        static readonly Dictionary<int, Sprite> Cache = new Dictionary<int, Sprite>();

        // The sprites and textures are HideAndDontSave, so nothing else frees them: they go when Play stops
        // (with domain reload on, the cache is already empty when the next Play starts) and at the start of
        // a Play (with domain reload off, the cache survives).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Clear();
            Application.quitting -= Clear;
            Application.quitting += Clear;
        }

        static void Clear()
        {
            foreach (Sprite sprite in Cache.Values)
            {
                if (sprite == null) continue;
                Texture2D texture = sprite.texture;
                UnityEngine.Object.DestroyImmediate(sprite);
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
            }

            Cache.Clear();
        }

        public static Sprite For(Vector3 direction)
        {
            int key = Mathf.RoundToInt(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (Cache.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;
            sprite = Draw(new Vector2(direction.x, direction.y).normalized);
            Cache[key] = sprite;
            return sprite;
        }

        // Pointing along +u, in pixels from the middle: a head 14 px wide and 9 long on a shaft 4 wide and 8 long,
        // short enough to sit between the medallion and the hex edge. The thin shaft keeps the 60-degree
        // directions reading as arrows rather than blobs.
        static bool Core(float u, float v)
        {
            u += 0.5f;
            if (u >= 0f && u <= 9f) return Mathf.Abs(v) <= 7f * (9f - u) / 9f;
            return u < 0f && u >= -8f && Mathf.Abs(v) <= 2f;
        }

        static Sprite Draw(Vector2 along)
        {
            var across = new Vector2(-along.y, along.x);
            var core = new bool[Size * Size];
            float half = Size * 0.5f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    core[y * Size + x] = Core(Vector2.Dot(p, along), Vector2.Dot(p, across));
                }
            }

            var fill = new Color32(0xff, 0xff, 0xff, 0xff);
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    pixels[y * Size + x] = core[y * Size + x] ? fill : NearCore(core, x, y) ? RimColour : new Color32(0, 0, 0, 0);
                }
            }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "Next Arrow", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), PixelsPerUnit);
            sprite.name = "Next Arrow";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        static bool NearCore(bool[] core, int x, int y)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (dx * dx + dy * dy > RimSquared || nx < 0 || ny < 0 || nx >= Size || ny >= Size) continue;
                    if (core[ny * Size + nx]) return true;
                }
            }

            return false;
        }
    }
}
