using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Puts the chosen kingdom's UI kit on <see cref="KingdomTheme"/> while this object is enabled, and follows a
    /// new choice. One sits on the battle UI's canvas. With no kingdom chosen (the tutorial) the theme is empty and
    /// the battle UI keeps the team's art.
    /// </summary>
    public class KingdomThemeSource : MonoBehaviour
    {
        [SerializeField] private KingdomRoster _roster;

        private void OnEnable()
        {
            ColonyGrowth.KingdomChosen += HandleChosen;
            Refresh();
        }

        private void OnDisable()
        {
            ColonyGrowth.KingdomChosen -= HandleChosen;
        }

        private void HandleChosen(string id)
        {
            Refresh();
        }

        public void Refresh()
        {
            KingdomData chosen = ColonyGrowth.HasChosen && _roster != null ? _roster.Find(ColonyGrowth.Chosen) : null;
            KingdomTheme.Set(chosen != null ? chosen.UiKit : null);
        }

#if UNITY_EDITOR
        public void SetRosterForBuilder(KingdomRoster roster)
        {
            _roster = roster;
        }
#endif
    }
}
