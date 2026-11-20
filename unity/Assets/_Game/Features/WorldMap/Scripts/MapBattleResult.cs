using System;
using System.IO;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.UI;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Claims the hex when a map battle is won and saves at once, before any button is pressed.
    /// Listens to the run's own Finished event (the static Ended fires on unload and has no outcome).
    /// The hand-off is cleared by the result panel's exit buttons, not here, so Restart keeps it.
    /// </summary>
    public class MapBattleResult : LevelRunListener
    {
        /// <summary>On a win: claims the target hex, marks the region's boss beaten if it was a boss battle, saves. A loss changes nothing.</summary>
        public static void Apply(RunOutcome outcome, CampaignState state, string savePath)
        {
            if (outcome != RunOutcome.Won) return;

            state.Claim(MapBattle.Target);
            if (MapBattle.IsBoss) state.MarkBossBeaten(MapBattle.RegionId);

            try
            {
                CampaignSave.Save(state, savePath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"Could not save the campaign to '{savePath}': {e.Message}");
            }
        }

        protected override void Bind(LevelRun run) => run.Finished += OnFinished;

        protected override void Unbind(LevelRun run) => run.Finished -= OnFinished;

        private static void OnFinished(RunOutcome outcome)
        {
            if (!MapBattle.Active) return;
            string path = CampaignSave.DefaultPath;
            Apply(outcome, CampaignSave.Load(path), path);
        }
    }
}
