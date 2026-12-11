using HoldTheHill.Features.Tutorial;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The name card: a small panel with a picture, a name, one line on what the thing does and one
    /// tip. <see cref="Lessons"/> opens it the first time an enemy, hazard or power-up appears; the
    /// run is held while it is up, and a click anywhere on it closes it.
    /// </summary>
    [DisallowMultipleComponent]
    public class NameCardPanel : MonoBehaviour
    {
        [Tooltip("The card itself; hidden while no card is open.")]
        [SerializeField] private GameObject _panel;

        [SerializeField] private Image _art;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _what;
        [SerializeField] private TMP_Text _tip;

        [Tooltip("The button that covers the card; a click closes it.")]
        [SerializeField] private Button _close;

        private void Awake()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            Lessons.CardChanged += Refresh;
            if (_close != null)
            {
                _close.onClick.AddListener(Lessons.CloseCard);
            }

            Refresh();
        }

        private void OnDisable()
        {
            Lessons.CardChanged -= Refresh;
            if (_close != null)
            {
                _close.onClick.RemoveListener(Lessons.CloseCard);
            }
        }

        private void Refresh()
        {
            if (_panel == null)
            {
                return;
            }

            bool open = Lessons.CardOpen;
            _panel.SetActive(open);
            if (!open)
            {
                return;
            }

            Lessons.CardRequest card = Lessons.CurrentCard;
            if (_title != null)
            {
                _title.text = card.Text.Title;
            }

            if (_what != null)
            {
                _what.text = card.Text.What;
            }

            if (_tip != null)
            {
                _tip.text = string.IsNullOrEmpty(card.Text.Tip) ? string.Empty : string.Format(LessonStrings.CardTipFormat, card.Text.Tip);
            }

            if (_art != null)
            {
                _art.sprite = card.Art;
                _art.enabled = card.Art != null;
                _art.preserveAspect = true;
            }
        }
    }
}
