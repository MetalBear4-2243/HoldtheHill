using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Gives a Button the kit's hover, pressed and disabled pieces (sprite swap). The normal piece is a
    /// <see cref="KitImage"/> on the button's own graphic. With no kit the Button goes back to its own transition.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class KitButton : KitElement
    {
        [SerializeField] private KitSlot _hover = KitSlot.ButtonHover;
        [SerializeField] private KitSlot _pressed = KitSlot.ButtonPressed;
        [SerializeField] private KitSlot _disabled = KitSlot.ButtonDisabled;

        [Tooltip("Optional: the Image that shows the kit's button piece, when it is not the button's own target graphic "
            + "(Amber Sky's outlined buttons tint a fill child with no kit). Empty keeps the target graphic.")]
        [SerializeField] private Graphic _kitTarget;

        private Button _button;
        private bool _captured;
        private bool _themed;
        private Selectable.Transition _originalTransition;
        private SpriteState _originalSprites;
        private ColorBlock _originalColors;
        private Graphic _originalTarget;

        protected override void ApplyKit(KingdomUiKit kit)
        {
            Capture();
            Sprite hover = FirstFrame(kit, _hover);
            Sprite pressed = FirstFrame(kit, _pressed);
            Sprite disabled = FirstFrame(kit, _disabled);
            if (hover == null && pressed == null && disabled == null)
            {
                Restore();
                return;
            }

            _themed = true;
            // Sprite swap before the target changes: setting the target replays the current transition, and a
            // colour tint left on the kit target (Amber Sky's dark fill colours) would darken the kit's piece.
            _button.transition = Selectable.Transition.SpriteSwap;
            if (_kitTarget != null)
            {
                _button.targetGraphic = _kitTarget;
            }

            // The kit's pieces show at their art colour. Sprite swap never clears the tint the colour
            // transition left on the graphic (the World Map's buttons rest at 0.8 grey, which drew every kit
            // face 20% darker), so it is cleared here and the colours go white while the kit is on.
            _button.colors = Untinted(_originalColors);
            Graphic face = _button.targetGraphic;
            if (face != null)
            {
                face.CrossFadeColor(Color.white, 0f, true, true);   // stops a tint fade still running
                face.canvasRenderer.SetColor(Color.white);
            }
            // No selected sprite: after a click the EventSystem keeps the button selected, and a hover look
            // stuck on would read as the pointer still being over it.
            _button.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                pressedSprite = pressed,
                disabledSprite = disabled,
            };
        }

#if UNITY_EDITOR
        /// <summary>For the builders: the slots of the button's hover, pressed and disabled looks (F6 rail buttons have their own).</summary>
        public void SetForBuilder(KitSlot hover, KitSlot pressed, KitSlot disabled)
        {
            _hover = hover;
            _pressed = pressed;
            _disabled = disabled;
        }
#endif

        /// <summary>The button's colours with every state white, for while the kit's sprites give the looks.</summary>
        public static ColorBlock Untinted(ColorBlock colours)
        {
            colours.normalColor = Color.white;
            colours.highlightedColor = Color.white;
            colours.pressedColor = Color.white;
            colours.selectedColor = Color.white;
            colours.disabledColor = Color.white;
            colours.colorMultiplier = 1f;
            return colours;
        }

        private static Sprite FirstFrame(KingdomUiKit kit, KitSlot slot)
        {
            KitPiece piece = kit != null ? kit.Piece(slot) : null;
            return piece != null && piece.HasFrames ? piece.Frames[0] : null;
        }

        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            _button = GetComponent<Button>();
            _originalTransition = _button.transition;
            _originalSprites = _button.spriteState;
            _originalColors = _button.colors;
            _originalTarget = _button.targetGraphic;
            _captured = true;
        }

        private void Restore()
        {
            if (!_themed)
            {
                return;
            }

            _themed = false;
            // The target and the colours first, while the swap is still on, so the restored tint lands on the
            // original target only, in the original colours.
            _button.targetGraphic = _originalTarget;
            _button.spriteState = _originalSprites;
            _button.colors = _originalColors;
            _button.transition = _originalTransition;
        }

#if UNITY_EDITOR
        public void SetKitTargetForBuilder(Graphic target)
        {
            _kitTarget = target;
        }
#endif
    }
}
