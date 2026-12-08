using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The "not enough Honeydew" rule and an optional look (dim wash, red X badge, red cost). Since the
    /// polish pass (12-08) the card prefab no longer carries it: <see cref="TowerCardUI"/> dims the art
    /// and reddens the cost itself, and the extra wash and badge were too many signals.
    /// </summary>
    public class ShopCardTooDear : MonoBehaviour
    {
        [SerializeField] private TowerCardUI _card;

        [Tooltip("A dark wash over the card, on while the tower is too dear. Takes no clicks.")]
        [SerializeField] private GameObject _dim;

        [Tooltip("The red X badge.")]
        [SerializeField] private GameObject _mark;

        [Tooltip("The cost text; red while too dear, its own colour otherwise.")]
        [SerializeField] private TMP_Text _cost;

        [SerializeField] private Color _tooDearCost = new Color(1f, 0.36f, 0.3f, 1f);

        private bool _shown;
        private Color _costColour;

        /// <summary>True while the card shows the too-dear look.</summary>
        public bool Shown => _shown;

        private void OnEnable()
        {
            _shown = false;
            Apply(false);
        }

        // A few reads per card per frame; the look changes only when the answer does.
        private void Update()
        {
            // A locked card already says LOCKED; the red X on top of it was a second, confusing signal.
            bool tooDear = _card != null && !_card.Locked && _card.towerData != null && _card.towerPlacer != null
                && _card.towerPlacer.Wallet != null && _card.towerPlacer.Wallet.Honeydew != null
                && IsTooDear(_card.towerPlacer.CostNow(_card.towerData), _card.towerPlacer.Wallet.Honeydew.Amount);
            if (tooDear != _shown)
            {
                if (tooDear && _cost != null)
                {
                    _costColour = _cost.color;
                }

                _shown = tooDear;
                Apply(tooDear);
            }
        }

        private void Apply(bool tooDear)
        {
            if (_dim != null)
            {
                _dim.SetActive(tooDear);
            }

            if (_mark != null)
            {
                _mark.SetActive(tooDear);
            }

            if (_cost != null && (tooDear || _costColour.a > 0f))
            {
                _cost.color = tooDear ? _tooDearCost : _costColour;
            }
        }

        /// <summary>The rule: a tower is too dear when it costs more than the Honeydew held.</summary>
        public static bool IsTooDear(int cost, int honeydew)
        {
            return cost > honeydew;
        }
    }
}
