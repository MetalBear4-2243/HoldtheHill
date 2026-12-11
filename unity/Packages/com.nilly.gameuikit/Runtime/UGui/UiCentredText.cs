using TMPro;
using UnityEngine;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// Keeps centred text on whole canvas units. When the box and the text differ by an odd number of
    /// units, centring puts the text on a half unit, so the text takes one unit of right margin and
    /// lands on the grid, half a unit left of centre.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [AddComponentMenu("Game UI Kit/uGUI/Centred Text")]
    public class UiCentredText : MonoBehaviour
    {
        private TMP_Text _text;

        private void OnEnable() => Snap();

        /// <summary>Changes the text and keeps it on the grid.</summary>
        public string Text
        {
            set
            {
                if (_text == null) _text = GetComponent<TMP_Text>();

                _text.text = value;
                Snap();
            }
        }

        private void Snap()
        {
            if (_text == null) _text = GetComponent<TMP_Text>();

            _text.margin = Vector4.zero;
            float box = ((RectTransform)transform).rect.width;
            bool odd = Mathf.RoundToInt(box - _text.preferredWidth) % 2 != 0;
            if (odd) _text.margin = new Vector4(0f, 0f, 1f, 0f);
        }
    }
}
