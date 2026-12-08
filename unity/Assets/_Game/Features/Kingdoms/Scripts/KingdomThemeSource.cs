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

        [Tooltip("With no kingdom chosen, show the roster's plain kit instead of the team's art (the World Map).")]
        [SerializeField] private bool _plainWhenNone;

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
            KingdomUiKit kit = chosen != null ? chosen.UiKit : null;
            if (kit == null && _plainWhenNone && _roster != null) kit = _roster.PlainKit;
            KingdomTheme.Set(kit);
        }

#if UNITY_EDITOR
        public void SetRosterForBuilder(KingdomRoster roster, bool plainWhenNone = false)
        {
            _roster = roster;
            _plainWhenNone = plainWhenNone;
        }
#endif
    }
}
