using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Draws one kit piece on this Image: 9-sliced pieces stretch to the rect with their borders at the kit's
    /// 3x scale, fixed pieces keep their shape. Animated pieces play their frames on unscaled time, so they keep
    /// moving while the game is paused. With no kit the Image goes back to its own sprite, colour and settings.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class KitImage : KitElement
    {
        [SerializeField] private KitSlot _slot = KitSlot.Panel;

        [Tooltip("Play the piece's animation frames. Off holds frame 0.")]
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
        private float _timer;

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
            _timer = 0f;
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
            if (_piece == null || !_animate || !_piece.IsAnimated)
            {
                return;
            }

            _timer += Time.unscaledDeltaTime;
            float hold = _piece.Seconds(_frame);
            if (_timer < hold)
            {
                return;
            }

            int frame = _frame;
            while (_timer >= hold)
            {
                _timer -= hold;
                frame = (frame + 1) % _piece.Frames.Count;
                hold = _piece.Seconds(frame);
            }

            ShowFrame(frame);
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
