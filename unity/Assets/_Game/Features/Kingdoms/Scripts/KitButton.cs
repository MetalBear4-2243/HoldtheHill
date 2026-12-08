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

        private Button _button;
        private bool _captured;
        private bool _themed;
        private Selectable.Transition _originalTransition;
        private SpriteState _originalSprites;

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
            _button.transition = Selectable.Transition.SpriteSwap;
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
            _captured = true;
        }

        private void Restore()
        {
            if (!_themed)
            {
                return;
            }

            _themed = false;
            _button.transition = _originalTransition;
            _button.spriteState = _originalSprites;
        }
    }
}
