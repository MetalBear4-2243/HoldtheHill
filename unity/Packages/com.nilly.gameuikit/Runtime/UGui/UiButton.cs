using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>A kit button or tab: Unity's Button plus its label. Carried from the earlier kit's UiButton.</summary>
    [RequireComponent(typeof(Button))]
    [AddComponentMenu("Game UI Kit/uGUI/Button")]
    public class UiButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;

        private Button _button;

        public Button Button => _button != null ? _button : _button = GetComponent<Button>();

        /// <summary>Shortcut for <c>Button.onClick</c>.</summary>
        public Button.ButtonClickedEvent Clicked => Button.onClick;

        /// <summary>Changes the label, kept on whole units when it is centred.</summary>
        public string Text
        {
            set
            {
                if (_label == null) return;

                var centred = _label.GetComponent<UiCentredText>();
                if (centred != null) centred.Text = value;
                else _label.text = value;
            }
        }

        public Color LabelColour
        {
            set
            {
                if (_label != null) _label.color = value;
            }
        }
    }
}
