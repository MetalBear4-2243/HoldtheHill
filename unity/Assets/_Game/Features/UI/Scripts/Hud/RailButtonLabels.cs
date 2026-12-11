using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The words on a rail button (Next Wave, Burrow All, Charge) in the text colour of the kit piece the button
    /// shows: its normal piece's while it can be pressed, its disabled piece's while it can't (P1a-4, 12-08). The
    /// kits give each rail piece its own text colour (white on the faces, grey on the disabled face); the labels
    /// took the plain button's, which put dark words on a dark face in pharaoh, field and army. With no kit, or a
    /// kit piece with no text colour, this leaves the words to their <see cref="KitText"/>.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class RailButtonLabels : KitElement
    {
        [SerializeField] private KitSlot _normal = KitSlot.NextWaveNormal;
        [SerializeField] private KitSlot _disabled = KitSlot.NextWaveDisabled;
        [Tooltip("The button's label and key hint.")]
        [SerializeField] private TMP_Text[] _labels = new TMP_Text[0];

        private Button _button;
        private bool _themed;
        private Color _normalColour, _disabledColour;

        protected override void ApplyKit(KingdomUiKit kit)
        {
            _button = GetComponent<Button>();
            KitPiece normal = kit != null ? kit.Piece(_normal) : null;
            KitPiece disabled = kit != null ? kit.Piece(_disabled) : null;
            _themed = normal != null && normal.HasText;
            if (_themed)
            {
                _normalColour = normal.Text;
                _disabledColour = disabled != null && disabled.HasText ? disabled.Text : normal.Text;
            }

            Show();
        }

        // The label's KitText also writes its colour when the kit changes, and the button's state changes with no
        // event, so the colour is checked each frame (a compare per label).
        private void LateUpdate()
        {
            Show();
        }

        private void Show()
        {
            if (!_themed || _button == null)
            {
                return;
            }

            Color want = _button.IsInteractable() ? _normalColour : _disabledColour;
            for (int i = 0; i < _labels.Length; i++)
            {
                if (_labels[i] != null && _labels[i].color != want)
                {
                    _labels[i].color = want;
                }
            }
        }

#if UNITY_EDITOR
        public void SetForBuilder(KitSlot normal, KitSlot disabled, TMP_Text[] labels)
        {
            _normal = normal;
            _disabled = disabled;
            _labels = labels;
        }
#endif
    }
}
