using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// One unit card of the muster bar: the card picture, its price on the picture's cost strip, the
    /// unit's name under it, and a dark wash while it cannot be mustered. The <see cref="SiegeHud"/>
    /// owns it: it sets the unit, refreshes the wash and hears the click.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class MusterCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image _art;
        [SerializeField] private TMP_Text _cost;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _key;
        [Tooltip("Drawn over the card while it cannot be mustered.")]
        [SerializeField] private Image _wash;

        private Button _button;
        private SiegeHud _hud;
        private int _index;
        private int _costShown = -1;

        public int Index => _index;
        public bool Ready => _button != null && _button.interactable;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(HandleClick);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(HandleClick);
        }

        /// <summary>Makes this the card of unit <paramref name="index"/>.</summary>
        public void Show(SiegeHud hud, int index, SiegeUnitData unit)
        {
            _hud = hud;
            _index = index;
            if (unit == null)
            {
                return;
            }

            if (_art != null && unit.Card != null)
            {
                _art.sprite = unit.Card;
            }

            if (_name != null)
            {
                _name.text = unit.DisplayName;
            }

            if (_cost != null && unit.Cost != _costShown)
            {
                _costShown = unit.Cost;
                _cost.text = unit.Cost.ToString();
            }

            if (_key != null)
            {
                _key.text = (index + 1).ToString();
            }
        }

        /// <summary>Shows whether the card can be mustered now.</summary>
        public void SetReady(bool ready)
        {
            if (_button == null)
            {
                _button = GetComponent<Button>();
            }

            if (_button.interactable != ready)
            {
                _button.interactable = ready;
            }

            if (_wash != null && _wash.enabled == ready)
            {
                _wash.enabled = !ready;
            }
        }

        private void HandleClick()
        {
            if (_hud != null)
            {
                _hud.Muster(_index);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_hud != null)
            {
                _hud.Hover(_index);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_hud != null)
            {
                _hud.Hover(-1);
            }
        }
    }
}
