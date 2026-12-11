using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The "not enough Honeydew" rule and the card's too-dear look: a dark wash over the tower's well, the kit's
    /// too-dear mark (a red inner line and an X badge in the corner, F6 art) and the cost struck through.
    /// <see cref="TowerCardUI"/> reddens the cost itself. The wash, mark and strike are the cues that are not
    /// colour alone (accessibility AX 1, 12-08): the dimmed icon alone did not show, because the kingdom icons
    /// are dark art on a light well and the well was not dimmed.
    /// </summary>
    public class ShopCardTooDear : MonoBehaviour
    {
        [SerializeField] private TowerCardUI _card;

        [Tooltip("A dark wash over the card, on while the tower is too dear. Takes no clicks.")]
        [SerializeField] private GameObject _dim;

        [Tooltip("The red X badge.")]
        [SerializeField] private GameObject _mark;

        [Tooltip("The cost text; struck through while too dear (and red, when the colour below is not clear).")]
        [SerializeField] private TMP_Text _cost;

        [Tooltip("The cost's colour while too dear. Clear (alpha 0): the colour is left to TowerCardUI.")]
        [SerializeField] private Color _tooDearCost = new Color(1f, 0.36f, 0.3f, 1f);

        [Tooltip("Strike the cost through while too dear.")]
        [SerializeField] private bool _strike = true;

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
            else if (_strike && _cost != null && Struck(_cost.fontStyle) != _shown)
            {
                // A kit applied after the card (a fight's kit arrives after its cards) resets the cost's style.
                _cost.fontStyle = WithStrike(_cost.fontStyle, _shown);
            }
        }

        private static bool Struck(FontStyles style)
        {
            return (style & FontStyles.Strikethrough) != 0;
        }

        /// <summary><paramref name="style"/> with the strikethrough on or off.</summary>
        public static FontStyles WithStrike(FontStyles style, bool strike)
        {
            return strike ? style | FontStyles.Strikethrough : style & ~FontStyles.Strikethrough;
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

            if (_cost == null)
            {
                return;
            }

            if (_strike)
            {
                _cost.fontStyle = WithStrike(_cost.fontStyle, tooDear);
            }

            if (_tooDearCost.a > 0f && (tooDear || _costColour.a > 0f))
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
