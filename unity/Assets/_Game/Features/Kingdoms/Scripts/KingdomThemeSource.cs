using HoldTheHill.Features.GameFlow;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Puts the chosen kingdom's UI kit on <see cref="KingdomTheme"/> while this object is enabled, and follows a
    /// new choice. One sits on the battle UI's canvas and one on the World Map's. With no kingdom chosen both show
    /// the roster's plain kit (coordinator call 12-08, for Nilly to overturn: the tutorial and every other battle
    /// wear the plain kit, not the team's art).
    /// </summary>
    /// <remarks>
    /// FX3 (12-08): the battle UI stays loaded from battle to battle, so its OnEnable ran once. A kit set by an
    /// earlier scene (the World Map's plain kit, or a kingdom no longer chosen) stayed on the next battle, and the
    /// Meadow opened from the nest wore the team's art while a map fight wore the plain kit. The kit is now read
    /// again when each battle starts (<see cref="LevelRun.Started"/>).
    /// </remarks>
    public class KingdomThemeSource : MonoBehaviour
    {
        [SerializeField] private KingdomRoster _roster;

        [Tooltip("With no kingdom chosen, show the roster's plain kit instead of the team's art.")]
        [SerializeField] private bool _plainWhenNone;

        private void OnEnable()
        {
            ColonyGrowth.KingdomChosen += HandleChosen;
            LevelRun.Started += HandleRunStarted;
            Refresh();
        }

        private void OnDisable()
        {
            ColonyGrowth.KingdomChosen -= HandleChosen;
            LevelRun.Started -= HandleRunStarted;
        }

        private void HandleChosen(string id)
        {
            Refresh();
        }

        // Each battle reads the kit afresh, so nothing carries over from an earlier scene or kingdom.
        private void HandleRunStarted(LevelRun run)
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
