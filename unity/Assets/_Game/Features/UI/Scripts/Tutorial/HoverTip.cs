using HoldTheHill.Features.Tutorial;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Gives a HUD piece a one-line tooltip. The text comes from <see cref="LessonStrings.Tooltip"/>
    /// by key; the shared <see cref="HoverTipBox"/> draws it next to this object while the mouse is over it.
    /// </summary>
    [DisallowMultipleComponent]
    public class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("A tooltip key from LessonStrings, e.g. \"tip-honeydew\".")]
        [SerializeField] private string _key;

        /// <summary>The tooltip key.</summary>
        public string Key
        {
            get => _key;
            set => _key = value;
        }

        [Tooltip("The box opens beside this piece (to its left, else its right), not above or below it: for a piece in a column of buttons, so the box never covers the button under it.")]
        [SerializeField] private bool _beside;

        /// <summary>True when the box opens beside this piece, not above or below it.</summary>
        public bool Beside
        {
            get => _beside;
            set => _beside = value;
        }

        /// <summary>A line set in code that is shown in place of the key's; null or empty goes back to the key.</summary>
        public string Text { get; set; }

        public void OnPointerEnter(PointerEventData eventData)
        {
            HoverTipBox box = HoverTipBox.Current;
            string text = string.IsNullOrEmpty(Text) ? LessonStrings.Tooltip(_key) : Text;
            if (box != null && !string.IsNullOrEmpty(text))
            {
                box.Show(text, transform as RectTransform, this, _beside);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            HoverTipBox box = HoverTipBox.Current;
            if (box != null)
            {
                box.Hide(this);
            }
        }

        private void OnDisable()
        {
            HoverTipBox box = HoverTipBox.Current;
            if (box != null)
            {
                box.Hide(this);
            }
        }
    }
}
