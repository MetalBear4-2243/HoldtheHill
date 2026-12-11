using HoldTheHill.Core.Animation;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Draws one kit piece on this Image: 9-sliced pieces stretch to the rect with their borders at the kit's
    /// 3x scale, fixed pieces keep their shape. A piece drawn with animation frames holds its first frame and
    /// glimmers: its brightness swells slowly on the shared <see cref="Glimmer"/> (unscaled time, so it keeps going
    /// while the game is paused; still with Reduce Motion). With no kit the Image goes back to its own sprite,
    /// colour and settings.
    /// </summary>
    /// <remarks>
    /// Play-test 1 (2026-12-10): the frames used to be swapped every 0.13 to 0.2 s, which read as a flashing
    /// border (the plain kit's bright edge mark jumped round every panel and button). The frames stay in the kit.
    /// </remarks>
    [RequireComponent(typeof(Image))]
    public class KitImage : KitElement
    {
        [SerializeField] private KitSlot _slot = KitSlot.Panel;

        [Tooltip("Let an animated piece glimmer (a slow swell of brightness). Off keeps it flat.")]
        [SerializeField] private bool _animate = true;

        private Image _image;
        private bool _captured;
        private Sprite _originalSprite;
        private Image.Type _originalType;
        private Color _originalColor;
        private float _originalPixelsPerUnit;
        private bool _originalPreserveAspect;
        private Vector2 _originalAnchorMin;
        private Vector2 _originalAnchorMax;
        private bool _followsFill;

        private KitPiece _piece;
        private int _frame;
        private int _glimmerStep = -1;

        /// <summary>How many brightness steps the swell is drawn in (a step redraws the Image; a smooth value would every frame).</summary>
        public const int GlimmerSteps = 16;

        /// <summary>True while this piece glimmers: an animated piece with the glimmer left on.</summary>
        public bool Glimmers => _piece != null && _animate && _piece.IsAnimated;

        public KitSlot Slot => _slot;

        /// <summary>The piece shown now, or null when the Image shows its own art.</summary>
        public KitPiece Shown => _piece;

        protected override void ApplyKit(KingdomUiKit kit)
        {
            Capture();
            KitPiece piece = kit != null ? kit.Piece(_slot) : null;
            if (piece == null || !piece.HasFrames)
            {
                Restore();
                return;
            }

            _piece = piece;
            _frame = 0;
            _glimmerStep = -1;
            // F6 (12-08): Tiled, not Sliced. The kit borders are period-aligned, so the edge motifs (flames, snow,
            // studs) repeat whole; Sliced stretched them into smears. The sprites are imported Full Rect for this.
            _image.type = piece.Sliced ? Image.Type.Tiled : Image.Type.Simple;
            if (_followsFill)
            {
                FollowFill();
            }
            _image.preserveAspect = !piece.Sliced;
            _image.color = Color.white;
            ShowFrame(0);
        }

        // A bar's fill script writes fillAmount; a 9-sliced piece cannot be cut by it, so the kit fill is shown by
        // narrowing the rect to that share of its own width instead.
        private void LateUpdate()
        {
            if (_piece != null && _followsFill)
            {
                FollowFill();
            }
        }

        private void FollowFill()
        {
            float share = Mathf.Clamp01(_image.fillAmount);
            RectTransform rect = _image.rectTransform;
            float right = _originalAnchorMin.x + (_originalAnchorMax.x - _originalAnchorMin.x) * share;
            if (!Mathf.Approximately(rect.anchorMax.x, right))
            {
                rect.anchorMax = new Vector2(right, _originalAnchorMax.y);
            }

            // Below the piece's border width a slice draws wrong; an empty bar shows nothing.
            _image.enabled = share > 0.001f;
        }

        private void Update()
        {
            if (!Glimmers)
            {
                return;
            }

            // The same swell for every piece on screen, in a few steps so the Image is redrawn a few times a
            // second, not every frame.
            int step = Mathf.RoundToInt(Glimmer.Wave() * GlimmerSteps);
            if (step == _glimmerStep)
            {
                return;
            }

            _glimmerStep = step;
            float light = Glimmer.Brightness(step / (float)GlimmerSteps);
            _image.color = new Color(light, light, light, 1f);
        }

        private void ShowFrame(int frame)
        {
            _frame = frame;
            Sprite sprite = _piece.Frames[frame];
            _image.sprite = sprite;
            // Image size per sprite pixel = canvas reference PPU / (sprite PPU x multiplier): this makes one kit
            // pixel PixelScale canvas units, so the 9-slice borders keep the kit's proportions.
            float reference = _image.canvas != null ? _image.canvas.referencePixelsPerUnit : 100f;
            _image.pixelsPerUnitMultiplier = reference / (sprite.pixelsPerUnit * KingdomUiKit.PixelScale);
        }

        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            _image = GetComponent<Image>();
            _originalSprite = _image.sprite;
            _originalType = _image.type;
            _originalColor = _image.color;
            _originalPixelsPerUnit = _image.pixelsPerUnitMultiplier;
            _originalPreserveAspect = _image.preserveAspect;
            _originalAnchorMin = _image.rectTransform.anchorMin;
            _originalAnchorMax = _image.rectTransform.anchorMax;
            _followsFill = _originalType == Image.Type.Filled;
            _captured = true;
        }

        private void Restore()
        {
            if (_piece == null)
            {
                return;
            }

            _piece = null;
            _image.sprite = _originalSprite;
            _image.type = _originalType;
            _image.color = _originalColor;
            _image.pixelsPerUnitMultiplier = _originalPixelsPerUnit;
            _image.preserveAspect = _originalPreserveAspect;
            if (_followsFill)
            {
                _image.rectTransform.anchorMax = _originalAnchorMax;
                _image.enabled = true;
            }
        }

#if UNITY_EDITOR
        public void SetForBuilder(KitSlot slot, bool animate)
        {
            _slot = slot;
            _animate = animate;
        }
#endif
    }
}
