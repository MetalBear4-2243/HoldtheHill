using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.UI;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Starts campaign fights. The World Map screen and the result panel's "Next fight" both come
    /// through here, so a fight is built the same way from either: the hex's next fight is read from
    /// the saved campaign, generated, and handed to the battle scene.
    /// </summary>
    public static class CampaignSession
    {
        /// <summary>The map in play. The World Map screen sets it when it opens; it stays for "Next fight".</summary>
        public static MapLayout Layout { get; set; }

        /// <summary>
        /// True when the fight just won has a next fight on the same hex that can be started from the
        /// result panel (the next wedge, or the siege after wedge 6).
        /// </summary>
        public static bool NextFightAvailable => Layout != null && MapBattle.Active && MapBattle.NextFight > 0;

        /// <summary>True when the next fight on the hex in play is its siege.</summary>
        public static bool NextFightIsSiege => MapBattle.NextFight == FightTuning.SiegeFight;

        /// <summary>
        /// True when the next fight on the hex in play needs a kingdom first: it is past Boot Camp and no kingdom
        /// leads. The result panel then offers the throne in place of "Next fight".
        /// </summary>
        public static bool NextFightNeedsKingdom =>
            NeedsKingdom(ColonyGrowth.HasChosen, MapBattle.IsTutorial && CampaignRules.BootCampLevelFor(MapBattle.NextFight) != null);

        /// <summary>
        /// The rule: every map fight past Boot Camp sells the leading kingdom's towers, so with no kingdom
        /// chosen (a new player who won B4 on the map, or a save whose kingdom left the game) the throne
        /// comes first. Boot Camp's lessons need no kingdom.
        /// </summary>
        public static bool NeedsKingdom(bool kingdomChosen, bool bootCampFight) => !kingdomChosen && !bootCampFight;

        private static bool s_kingdomAsked;

        /// <summary>
        /// True once after <see cref="Launch"/> sent the player home to choose a kingdom; the nest then opens
        /// the throne at once. Reading it clears it.
        /// </summary>
        public static bool TakeKingdomAsked()
        {
            bool asked = s_kingdomAsked;
            s_kingdomAsked = false;
            return asked;
        }

        /// <summary>Starts the next fight of the hex in play. False when there is none or the loader is busy.</summary>
        public static bool LaunchNext()
        {
            return NextFightAvailable && Launch(MapBattle.Target);
        }

        /// <summary>
        /// Starts the next fight of <paramref name="coord"/> as the saved campaign has it. False when
        /// the hex has nothing to fight, the map is not known or a scene load is under way.
        /// </summary>
        public static bool Launch(HexCoord coord)
        {
            MapLayout layout = Layout;
            SceneLoader loader = SceneLoader.Current;
            if (layout == null || loader == null || loader.Busy) return false;

            CampaignState state = CampaignSave.LoadCurrent();
            HexEntry entry = layout.Find(coord);
            int fight = MapRules.FightOf(layout, state, coord);
            if (entry == null || fight == 0) return false;

            string bootCamp = IsStartHex(state, entry) ? CampaignRules.BootCampLevelFor(fight) : null;
            if (bootCamp != null)
            {
                MapBattle.Clear();
                MapBattle.Load(loader, bootCamp, FightRequest.ForTutorial(coord, fight));
                return true;
            }

            // Past Boot Camp with no kingdom leading: the throne first, never the old shop (audit 12-11).
            if (NeedsKingdom(ColonyGrowth.HasChosen, false))
            {
                MapBattle.Clear();
                s_kingdomAsked = true;
                loader.GoHome();
                return true;
            }

            RegionData region = layout.RegionOf(entry);
            if (region == null)
            {
                Debug.LogError($"Hex {coord} has no region to fight in.");
                return false;
            }

            FightPlan plan = PlanFor(layout, state, entry, fight);
            BattlefieldData field = layout.Fields != null ? layout.Fields.Pick(region.Id, plan.FieldIndex + 1) : null;
            List<Wave> waves = FightPlanBinder.ToWaves(plan, region);
            BuffTotals buffs = HexBuffs.Sum(layout, state);
            FightContext context = ContextFor(entry, region, fight);

            bool siege = fight == FightTuning.SiegeFight;
            bool claims = fight == FightTuning.WedgesPerHex && !context.HasSiege;
            int amber = !siege && claims && entry.Buff != null && entry.Buff.Kind == HexBuffKind.AmberCache ? entry.Buff.Amount : 0;
            FightRequest request = siege
                ? SiegeRequest(context, plan, buffs, ClaimText(entry))
                : FightRequest.ForPlan(context, plan, waves, buffs, amber, ClaimText(entry));

            BattlefieldChoice.Set(field, FightPlanBinder.ToHazards(plan, region, field));
            RailFeed.SetExtraBuffs(ExtraBuffRows(layout, buffs));
            if (fight <= FightTuning.WedgesPerHex) RailFeed.SetTriangles(fight - 1, fight);
            else RailFeed.SetTriangles(FightTuning.WedgesPerHex, 0);

            // The fight rides on the scene load: a restart replays it, leaving the level drops it.
            MapBattle.Load(loader, LevelCatalogue.FieldLevelId, request);
            if (siege) PowerUpTeaching.FightAllows = _ => false; // no power-up drops in a siege
            return true;
        }

        /// <summary>
        /// Fight 7 on a kingdom tile and on the Moon: the siege (DESIGN 5). The plan has no waves; the
        /// Siege feature's director reads <see cref="MapBattle.IsSiege"/>, <see cref="MapBattle.Step"/>
        /// and <see cref="MapBattle.Seed"/> in the level and runs the reversed fight. Everything after
        /// the win (<see cref="MapBattleResult"/>: thread cut, kingdom freed, hex claimed) keys on the
        /// same flag. No power-up drops in a siege (<see cref="Launch"/> closes the gate).
        /// </summary>
        public static FightRequest SiegeRequest(FightContext context, FightPlan plan, BuffTotals buffs, string claimText)
        {
            return FightRequest.ForPlan(context, plan, new List<Wave>(), buffs, 0, claimText);
        }

        /// <summary>The generated plan for fight <paramref name="fight"/> (1 to 7) of a hex. Not for the start hex's Boot Camp fights.</summary>
        public static FightPlan PlanFor(MapLayout layout, CampaignState state, HexEntry entry, int fight)
        {
            RegionData region = layout.RegionOf(entry);
            if (region == null) return null;

            int fields = layout.Fields != null ? layout.Fields.ForRegion(region.Id).Count : 1;
            FightSpec spec = FightPlanBinder.SpecOf(region, fields);
            FightTuning tuning = layout.Tuning ?? new FightTuning();
            int step = state.HasStart ? MapRules.StepOf(state, entry.Coord) : 0;
            bool moon = entry.Kind == HexKind.Moon;
            if (moon)
            {
                step = tuning.MoonStep(step); // the finale is as hard from every start
                tuning = tuning.WithoutLateGrowth(); // and already as hard as it should be (KC, 12-08)
            }
            bool bossHex = entry.Kind == HexKind.Boss || moon;
            int seed = FightGenerator.SeedFor(layout.LayoutId, entry.Coord, fight);

            if (fight >= FightTuning.SiegeFight)
            {
                return FightGenerator.BuildSiege(spec, tuning, step, seed);
            }

            // The start hex's two generated fights (5 and 6) play at the difficulty of wedges 1 and 2.
            int difficulty = IsStartHex(state, entry) ? Mathf.Max(1, fight - CampaignRules.BootCampLevels.Length) : 0;
            FightPlan plan = FightGenerator.Build(spec, tuning, step, fight, bossHex, seed, difficulty);
            return plan;
        }

        public static bool IsStartHex(CampaignState state, HexEntry entry) =>
            state != null && entry != null && state.HasStart && entry.Kind == HexKind.Start && entry.Coord == state.Start;

        public static FightContext ContextFor(HexEntry entry, RegionData region, int fight) => new FightContext
        {
            Target = entry.Coord,
            Fight = fight,
            HasSiege = MapLayout.HasSiege(entry),
            KingdomId = entry.KingdomId ?? "",
            IsMoon = entry.Kind == HexKind.Moon,
            BossHex = entry.Kind == HexKind.Boss,
            RegionId = region != null ? region.Id : null,
        };

        private static string ClaimText(HexEntry entry)
        {
            if (entry.Buff != null) return entry.Buff.DisplayText ?? "";
            return "";
        }

        /// <summary>Right-rail rows for the buff kinds the rail does not list by itself.</summary>
        public static List<RailFeed.BuffRow> ExtraBuffRows(MapLayout layout, BuffTotals buffs)
        {
            var rows = new List<RailFeed.BuffRow>();
            if (buffs.BuildCostPercent != 0)
                rows.Add(new RailFeed.BuffRow(IconFor(layout, HexBuffKind.BuildCostPercent), string.Format(CampaignStrings.RailBuildCostFormat, buffs.BuildCostPercent)));
            if (buffs.WaveReward != 0)
                rows.Add(new RailFeed.BuffRow(IconFor(layout, HexBuffKind.WaveReward), string.Format(CampaignStrings.RailWaveRewardFormat, buffs.WaveReward)));
            if (buffs.StartPowerUps != 0)
                rows.Add(new RailFeed.BuffRow(IconFor(layout, HexBuffKind.StartPowerUp), CampaignStrings.RailStartPowerUp));
            return rows;
        }

        private static Sprite IconFor(MapLayout layout, HexBuffKind kind)
        {
            foreach (HexEntry e in layout.Hexes)
            {
                if (e.Buff != null && e.Buff.Kind == kind && e.Buff.Icon != null) return e.Buff.Icon;
            }

            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Layout = null;
            s_kingdomAsked = false;
        }
    }
}
