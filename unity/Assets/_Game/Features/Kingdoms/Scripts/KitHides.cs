using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Switches some Graphics off while a kit draws its piece on this object (they would cover it), and back on
    /// with no kit. Amber Sky's outlined buttons: their dark fill sits over the amber outline, and in a kit the
    /// outline Image shows the kit's button instead, so the fill must go.
    /// </summary>
    public class KitHides : KitElement
    {
        [Tooltip("The kit piece that, when the kit has it, takes these Graphics' place.")]
        [SerializeField] private KitSlot _slot = KitSlot.ButtonNormal;

        [SerializeField] private Graphic[] _graphics = new Graphic[0];

        protected override void ApplyKit(KingdomUiKit kit)
        {
            KitPiece piece = kit != null ? kit.Piece(_slot) : null;
            bool themed = piece != null && piece.HasFrames;
            foreach (Graphic graphic in _graphics)
            {
                if (graphic != null)
                {
                    graphic.enabled = !themed;
                }
            }
        }

#if UNITY_EDITOR
        public void SetForBuilder(KitSlot slot, params Graphic[] graphics)
        {
            _slot = slot;
            _graphics = graphics;
        }
#endif
    }
}
