using System.Collections.Generic;
using System;
using System.IO;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.UI;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Records a won map fight and saves at once, before any button is pressed: the wedge is filled,
    /// and when it was the hex's last fight the hex is claimed and its reward paid (amber cache,
    /// thread cut, campaign ended). A lost fight is noted so the map can show it.
    /// Listens to the run's own Finished event (the static Ended fires on unload and has no outcome).
    /// The hand-off is cleared by the result panel's exit buttons, not here, so Restart keeps it.
    /// </summary>
    public class MapBattleResult : LevelRunListener
    {
        /// <summary>What the last finished map fight changed, for the map's notice. Cleared when the map has shown it.</summary>
        public static FightResult LastResult { get; private set; }

        /// <summary>The line the map shows after the last won fight ("The land is yours: +3% tower damage."), or empty.</summary>
        public static string LastNotice { get; private set; } = "";

        /// <summary>The roster slot (from 1) whose level 3 the last won fight opened (<see cref="TowerGateRule"/>); 0 when none.</summary>
        public static int LastUnlockSlot { get; private set; }

        /// <summary>The hex the last finished map fight was for, so the map can reselect it.</summary>
        public static HexCoord LastTarget { get; private set; }

        /// <summary>True from the end of a map fight until the map has opened again.</summary>
        public static bool HasLast { get; private set; }

        /// <summary>The map has shown the notice.</summary>
        public static void ClearNotice()
        {
            LastResult = default;
            LastNotice = "";
            LastUnlockSlot = 0;
            LastTarget = default;
            HasLast = false;
        }

        /// <summary>On a win: records the fight (see <see cref="CampaignRules.ApplyWin"/>) and saves to the old campaign file at <paramref name="savePath"/>. A state with no start (missing or corrupt save) changes nothing.</summary>
        public static FightResult Apply(RunOutcome outcome, CampaignState state, string savePath)
        {
            return Apply(outcome, state, s =>
            {
                try
                {
                    CampaignSave.Save(s, savePath);
                    return true;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogError($"Could not save the campaign to '{savePath}': {e.Message}");
                    return true; // already said
                }
            });
        }

        /// <summary>As above, saving through <paramref name="save"/> (false = not written).</summary>
        public static FightResult Apply(RunOutcome outcome, CampaignState state, Func<CampaignState, bool> save)
        {
            var result = new FightResult();
            if (outcome != RunOutcome.Won && outcome != RunOutcome.Lost) return result;

            // A missing or corrupt save loads as a fresh state with no start. Recording into it would
            // save a lone hex the map cannot reach, so leave the save alone instead.
            if (!state.HasStart)
            {
                if (outcome == RunOutcome.Won)
                {
                    Debug.LogWarning("Map battle won, but the saved campaign has no start; the fight was not recorded.");
                }

                return result;
            }

            HexCoord target = MapBattle.IsTutorial ? state.Start : MapBattle.Target;
            bool changed;
            if (outcome == RunOutcome.Lost)
            {
                changed = !state.Owns(target) && state.MarkTried(target);
            }
            else if (MapBattle.Wedge < 1)
            {
                // A hand-off with no wedge (the pre-campaign Begin): the whole hex is won at once.
                result.Recorded = true;
                result.Claimed = !state.Owns(target);
                state.RecordSiege(target);
                state.Claim(target);
                if (MapBattle.IsBoss) state.MarkBossBeaten(MapBattle.RegionId);
                changed = true;
            }
            else
            {
                FightContext context = MapBattle.Context;
                context.Target = target;
                result = CampaignRules.ApplyWin(state, context);
                changed = result.Recorded || result.Claimed;
            }

            if (changed && !save(state))
            {
                Debug.LogError("Could not save the campaign to the save file.");
            }

            return result;
        }

        protected override void Bind(LevelRun run) => run.Finished += OnFinished;

        protected override void Unbind(LevelRun run) => run.Finished -= OnFinished;

        private static void OnFinished(RunOutcome outcome)
        {
            if (!MapBattle.Active) return;

            // Read before Apply: the reward is what this fight was started for.
            int claimAmber = MapBattle.ClaimAmber;
            CampaignState saved = CampaignSave.LoadCurrent();
            if (saved.HasStart)
            {
                LastTarget = MapBattle.IsTutorial ? saved.Start : MapBattle.Target;
                HasLast = true;
            }

            int endingAmber = CampaignSession.Layout != null && CampaignSession.Layout.Tuning != null
                ? CampaignSession.Layout.Tuning.EndingAmber : new FightTuning().EndingAmber;
            List<int> openBefore = TowerGateRule.OpenSlots(CampaignSession.Layout, saved);
            FightResult result = Apply(outcome, saved, CampaignSave.SaveCurrent);
            LastUnlockSlot = 0;

            if (outcome != RunOutcome.Won) return;

            int amber = 0;
            if (result.Claimed && claimAmber > 0) amber += claimAmber;
            if (result.Ending) amber += endingAmber;
            if (amber > 0)
            {
                SaveStore.Data.amber += amber;
                SaveStore.Save();
            }

            // A kingdom tile's siege cuts its thread and frees nobody (owner, 2026-12-09): the playable
            // kingdoms are all open from the end of Boot Camp, so a map win never opens one.
            if (result.Ending)
            {
                ColonyGrowth.Unlock(MoonKingdomId); // quietly nothing until the Moon Colony is in the catalogue
            }

            LastResult = result;
            LastNotice = NoticeFor(result, amber);
            LastUnlockSlot = NewlyOpen(openBefore, TowerGateRule.OpenSlots(CampaignSession.Layout, saved));
        }

        /// <summary>The 20th kingdom's id, unlocked by the ending once it exists in the catalogue.</summary>
        public const string MoonKingdomId = "moon";

        /// <summary>The slot in <paramref name="after"/> that <paramref name="before"/> does not hold; 0 when there is none.</summary>
        public static int NewlyOpen(IReadOnlyList<int> before, IReadOnlyList<int> after)
        {
            for (int i = 0; after != null && i < after.Count; i++)
            {
                bool had = false;
                for (int k = 0; before != null && k < before.Count; k++)
                {
                    had |= before[k] == after[i];
                }

                if (!had) return after[i];
            }

            return 0;
        }

        /// <summary>The map's line for what a won fight changed; empty when it only filled a wedge.</summary>
        public static string NoticeFor(FightResult result, int amber)
        {
            string line = "";
            if (!string.IsNullOrEmpty(result.FreedKingdom))
            {
                line = string.Format(CampaignStrings.NoticeThreadCutFormat, KingdomCatalogue.NameOf(result.FreedKingdom));
            }
            else if (result.Ending)
            {
                line = CampaignStrings.EndingTitle + ".";
            }
            else if (result.Claimed)
            {
                line = string.IsNullOrEmpty(MapBattle.ClaimText)
                    ? CampaignStrings.NoticeClaimedPlain
                    : string.Format(CampaignStrings.NoticeClaimedFormat, MapBattle.ClaimText);
            }
            else if (result.SiegeReady)
            {
                line = CampaignStrings.NoticeSiegeReady;
            }

            if (amber > 0 && line.Length > 0)
            {
                line += " " + string.Format(CampaignStrings.NoticeAmberFormat, amber);
            }

            return line;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ClearNotice();
    }
}
