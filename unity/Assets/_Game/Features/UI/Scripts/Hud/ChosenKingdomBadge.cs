using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// A small HUD badge with the chosen kingdom's crest and name, so the player sees which kingdom
    /// they lead. Hidden while no kingdom is chosen. The kingdom does not change the towers yet.
    /// </summary>
    public class ChosenKingdomBadge : LevelRunListener
    {
        [SerializeField] private KingdomRoster _roster;
        [SerializeField] private GameObject _badge;
        [SerializeField] private Image _crest;
        [SerializeField] private TMP_Text _name;

        protected override void Bind(LevelRun run)
        {
            Refresh();
        }

        protected override void Unbind(LevelRun run)
        {
        }

        private void Refresh()
        {
            KingdomData kingdom = ColonyGrowth.HasChosen && _roster != null ? _roster.Find(ColonyGrowth.Chosen) : null;
            _badge.SetActive(kingdom != null);
            if (kingdom == null)
            {
                return;
            }

            _crest.sprite = kingdom.CrestSmall != null ? kingdom.CrestSmall : kingdom.Crest;
            _name.text = kingdom.DisplayName;
        }
    }
}
