using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// One kingdom's UI kit: every <see cref="KitSlot"/> piece (its animation frames, whether it 9-slices, its text
    /// colour) and the kingdom's title and body pixel fonts. Made by Tools > Hold the Hill > Kingdoms > Build UI Kits
    /// from the art the kit prep script copies; never edited by hand.
    /// </summary>
    public class KingdomUiKit : ScriptableObject
    {
        /// <summary>Kit art is drawn on a 640x360 grid; the UI is laid out at 1920x1080, three times bigger.</summary>
        public const int PixelScale = 3;

        /// <summary>The kit fonts are drawn at 100 font units per pixel on a 1000-unit em: size 10 is one pixel.</summary>
        public const float FontPixelSize = 10f;

        [SerializeField] private string _id;
        [SerializeField] private List<KitPiece> _pieces = new List<KitPiece>();
        [SerializeField] private TMP_FontAsset _titleFont;
        [SerializeField] private TMP_FontAsset _bodyFont;

        [Tooltip("A heavier font for button labels that ask for one, when the body font is too thin for them. Empty in most kits.")]
        [SerializeField] private TMP_FontAsset _heavyLabelFont;

        public string Id => _id;
        public TMP_FontAsset TitleFont => _titleFont;
        public TMP_FontAsset BodyFont => _bodyFont;

        /// <summary>
        /// The font for a label that asks for the kit's heavy one (<see cref="KitText"/>): the kit's own heavy label
        /// font, or the body font when it has none. SM (12-09): Army's body font has one-pixel strokes, black on
        /// mid green (4.7:1, and no colour does better on that green), so its kingdom page buttons take its title font.
        /// </summary>
        public TMP_FontAsset HeavyLabelFont => _heavyLabelFont != null ? _heavyLabelFont : _bodyFont;

        /// <summary>True for a kit with a heavy label font of its own (Army): its thin body font and dark label colour need it.</summary>
        public bool HasOwnHeavyLabelFont => _heavyLabelFont != null;

        /// <summary>The piece in this slot, or null if the kit has none.</summary>
        public KitPiece Piece(KitSlot slot)
        {
            int index = (int)slot;
            return _pieces != null && index >= 0 && index < _pieces.Count ? _pieces[index] : null;
        }

        /// <summary>
        /// Nilly's rule: no pale yellow text. True for a light, washed-out yellow (hue 40-70 degrees, saturation
        /// 0.15-0.6, value 0.85 or more), such as the kit sources' shared #fff19b. White, the greys, strong golds and
        /// oranges, and every other hue are false. The kit builder turns such a text colour white.
        /// </summary>
        public static bool IsPaleYellow(Color colour)
        {
            Color.RGBToHSV(colour, out float hue, out float saturation, out float value);
            float degrees = hue * 360f;
            return degrees >= 40f && degrees <= 70f && saturation >= 0.15f && saturation <= 0.6f && value >= 0.85f;
        }

#if UNITY_EDITOR
        public void SetForBuilder(string id, List<KitPiece> pieces, TMP_FontAsset titleFont, TMP_FontAsset bodyFont, TMP_FontAsset heavyLabelFont = null)
        {
            _heavyLabelFont = heavyLabelFont;
            _id = id;
            _pieces = pieces;
            _titleFont = titleFont;
            _bodyFont = bodyFont;
        }
#endif
    }

    /// <summary>One kit piece: its frames in order with how long each shows, and how it draws.</summary>
    [Serializable]
    public class KitPiece
    {
        private const float DefaultFrameSeconds = 0.15f;

        [SerializeField] private Sprite[] _frames;
        [SerializeField] private float[] _seconds;
        [SerializeField] private bool _sliced;
        [SerializeField] private bool _hasText;
        [SerializeField] private Color _text = Color.white;

        public KitPiece(Sprite[] frames, float[] seconds, bool sliced, bool hasText, Color text)
        {
            _frames = frames;
            _seconds = seconds;
            _sliced = sliced;
            _hasText = hasText;
            _text = text;
        }

        public IReadOnlyList<Sprite> Frames => _frames;
        public bool HasFrames => _frames != null && _frames.Length > 0 && _frames[0] != null;
        public bool IsAnimated => _frames != null && _frames.Length > 1;

        /// <summary>True for pieces that 9-slice to any size; false for fixed pieces shown whole.</summary>
        public bool Sliced => _sliced;

        /// <summary>True when the kit gives this piece a text colour (labels drawn on it).</summary>
        public bool HasText => _hasText;
        public Color Text => _text;

        public float Seconds(int frame)
        {
            return _seconds != null && frame >= 0 && frame < _seconds.Length && _seconds[frame] > 0f
                ? _seconds[frame]
                : DefaultFrameSeconds;
        }
    }
}
