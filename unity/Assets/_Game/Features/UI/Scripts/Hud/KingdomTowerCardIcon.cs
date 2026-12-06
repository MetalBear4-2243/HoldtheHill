using HoldTheHill.Features.Kingdoms;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Shows the chosen kingdom's 64 px picture of the tower (the first idle frame) on Adam's shop card
    /// (<see cref="TowerCardUI"/>), so the card matches the tower on the map. With no kingdom
    /// chosen, or no kingdom art for the tower, the card keeps the tower's own icon.
    /// Sits on the card prefab beside TowerCardUI (set up by Build Tower Art).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TowerCardUI))]
    public class KingdomTowerCardIcon : MonoBehaviour
    {
        [Tooltip("Every kingdom's data, to find the chosen kingdom's art.")]
        [SerializeField] private KingdomRoster _roster;

        private TowerCardUI _card;

        private void Awake()
        {
            _card = GetComponent<TowerCardUI>();
        }

        private void OnEnable()
        {
            ColonyGrowth.KingdomChosen += HandleKingdomChosen;
        }

        private void OnDisable()
        {
            ColonyGrowth.KingdomChosen -= HandleKingdomChosen;
        }

        // After the shop's SetupCard, which runs as the card is made.
        private void Start()
        {
            Refresh();
        }

        private void HandleKingdomChosen(string id)
        {
            Refresh();
        }

        /// <summary>Shows the chosen kingdom's picture, or the tower's own icon.</summary>
        public void Refresh()
        {
            if (_card == null || _card.iconDisplay == null || _card.towerData == null)
            {
                return;
            }

            KingdomTowerArt.Entry entry = KingdomTowerLook.ForChosen(_roster, _card.towerData);
            Image icon = _card.iconDisplay;
            icon.sprite = entry != null && entry.Card != null ? entry.Card : _card.towerData.towerIcon;
        }
    }
}
