#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The towers that help their neighbours, in a real map fight with the tile gate on (INT3, 12-10): all four
    /// Boot Camp lessons won and no land taken, so every roster tower is for sale and every level 3 is closed.
    /// The Hearth Drummer kindles the Ember Guard beside it, the Mallet Drummer scaffolds the Chisel Bite, two
    /// Bivouacs side by side bite faster and the Gas Sapper marks a bug; each helper stops at level 2 and
    /// goes on helping. The save is the PlayMode fixture's temp folder.
    /// </summary>
    public class HelpersUnderTheGatePlayTests
    {
        private const string LayoutPath = "Assets/_Game/Features/WorldMap/Data/Map_Handmade.asset";
        private const int FrameCap = 1200;
        private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private sealed class EverythingSeen : ILessonStore
        {
            public bool HasLesson(string key) => true;
            public bool HasCard(string key) => true;
            public void AddLesson(string key) { }
            public void AddCard(string key) { }
        }

        private ILessonStore _store;
        private MapLayout _layoutBefore;

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            SaveStore.File.ResetToNew();
            _store = Lessons.Store;
            Lessons.Store = new EverythingSeen();
            MapBattle.Clear();
            _layoutBefore = CampaignSession.Layout;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            CampaignSession.Layout = _layoutBefore;
            MapBattle.Clear();
            Lessons.Store = _store;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("HelpersUnderTheGate_Clean");
            SaveStore.File.ResetToNew();
        }

        [UnityTest]
        public IEnumerator AHelper_HelpsItsNeighbour_AndStopsAtLevelTwo([Values("fire", "carpenter", "army")] string kingdom)
        {
            KingdomRosterPlayTests.Lead(kingdom);
            foreach (string lesson in TowerBanking.Lessons)
            {
                SaveStore.Data.RecordWin(lesson, 1f);
            }

            SaveStore.Save();
            yield return LoadFirstFight();
            LevelRun run = LevelRun.Current;
            TowerPlacer placer = run.Placer;
            KingdomData lead = KingdomRosterPlayTests.Kingdoms().Find(kingdom);
            Assert.AreEqual(6, placer.OfferList.Count, "the whole roster is on the bar");
            for (int i = 0; i < placer.OfferList.Count; i++)
            {
                string id = placer.OfferList[i].Data.Id;
                Assert.IsFalse(TowerGate.IsTowerLocked(id, out _), $"{id}: four lessons won bank all six");
                Assert.IsTrue(TowerGate.IsLevelLocked(id, 3, out string hint), $"{id}: no land taken, level 3 is closed");
                Assert.IsFalse(string.IsNullOrEmpty(hint));
            }

            run.Wallet.Honeydew.Set(5000);
            // Roster slot 5 is each kingdom's helper (Hearth Drummer, Mallet Drummer, Gas Sapper); slot 1 its starter.
            Tower helper = Build(run, placer.OfferList[4], null);
            Tower starter = Build(run, placer.OfferList[0], helper.Cell);
            Tower second = kingdom == "army" ? Build(run, placer.OfferList[0], starter.Cell) : null;
            yield return null;

            // The gate: two presses of Upgrade take the helper to level 2 and no further.
            for (int i = 0; i < 2; i++)
            {
                placer.SelectTower(helper);
                run.UpgradeSelectedTower();
                placer.SelectTower(null);
                yield return null;
            }

            Assert.AreEqual(2, helper.Level, "the helper's level 3 is closed by the tile gate");

            Time.captureDeltaTime = 1f / 30f;
            run.StartNextWave();
            bool helped = false;
            bool pack = false;
            float until = Time.time + 45f;
            float giveUp = Time.realtimeSinceStartup + 120f;
            while (run.Outcome == RunOutcome.Playing && Time.time < until && Time.realtimeSinceStartup < giveUp && !(helped && (second == null || pack)))
            {
                if (kingdom == "fire")
                {
                    helped |= helper.GetComponent<HearthDrum>().KindledCount > 0 && TowerBadge.IsShown(starter, HearthDrum.BadgeKind);
                }
                else if (kingdom == "carpenter")
                {
                    helped |= starter.IsScaffolded && TowerBadge.IsShown(starter, ScaffoldAura.BadgeKind);
                }
                else
                {
                    helped |= helper.GetComponent<GasMark>().Marked != null;
                    pack |= starter.TraitTempo > 1f && second.TraitTempo > 1f;
                }

                yield return null;
            }

            Assert.IsTrue(helped, $"{lead.TowerRoster[4].DisplayName} never helped {lead.TowerRoster[0].DisplayName} beside it");
            if (second != null)
            {
                Assert.IsTrue(pack, "two Bivouacs side by side did not speed up");
            }

            Assert.AreEqual(2, helper.Level);
        }

        // Builds the offer on the free cell whose range covers the most road; beside <paramref name="near"/> when given.
        private static Tower Build(LevelRun run, TowerPlacer.Offer offer, Vector2Int? near)
        {
            TowerPlacer placer = run.Placer;
            float range = Mathf.Max(1.5f, offer.Prefab.BaseRange);
            Vector2Int best = default;
            int bestCount = -1;
            foreach (Vector2Int cell in placer.BuildArea.allPositionsWithin)
            {
                if (!placer.IsFree(cell))
                {
                    continue;
                }

                if (near.HasValue && Mathf.Max(Mathf.Abs(cell.x - near.Value.x), Mathf.Abs(cell.y - near.Value.y)) != 1)
                {
                    continue;
                }

                int count = 0;
                foreach (Vector2Int road in placer.BuildArea.allPositionsWithin)
                {
                    if (!placer.IsFree(road) && !placer.Towers.ContainsKey(road)
                        && (placer.CellCenter(road) - placer.CellCenter(cell)).sqrMagnitude <= range * range)
                    {
                        count++;
                    }
                }

                if (count > bestCount)
                {
                    bestCount = count;
                    best = cell;
                }
            }

            Assert.GreaterOrEqual(bestCount, 0, "no free cell for " + offer.Data.Id);
            int cost = placer.CostNow(offer.Data);
            Assert.IsTrue(run.Wallet.Honeydew.TrySpend(cost));
            typeof(TowerPlacer).GetMethod("PlaceTower", Hidden).Invoke(placer, new object[] { offer, best, cost });
            placer.SelectTower(null);
            return placer.Towers[best];
        }

        // The first fight of a plain hex one step from the first start hex, as the map would hand it over.
        private static IEnumerator LoadFirstFight()
        {
            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>(LayoutPath);
            Assert.IsNotNull(layout);
            var state = new CampaignState();
            HexEntry start = null;
            foreach (HexEntry e in MapRules.StartHexes(layout))
            {
                start = start ?? e;
            }

            state.ChooseStart(start.Coord);
            HexEntry hex = null;
            foreach (HexEntry e in layout.Hexes)
            {
                if (hex == null && e != null && e.Region != null && e.Kind == HexKind.Normal && !e.IsKingdomTile && MapRules.StepOf(state, e.Coord) == 1)
                {
                    hex = e;
                }
            }

            Assert.IsNotNull(hex);
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            CampaignSession.Layout = layout;
            RegionData region = layout.RegionOf(hex);
            FightPlan plan = CampaignSession.PlanFor(layout, state, hex, 1);
            BattlefieldData field = layout.Fields != null ? layout.Fields.Pick(region.Id, plan.FieldIndex + 1) : null;
            List<Wave> waves = FightPlanBinder.ToWaves(plan, region);
            FightRequest request = FightRequest.ForPlan(CampaignSession.ContextFor(hex, region, 1), plan, waves, BuffTotals.None);
            BattlefieldChoice.Set(field, FightPlanBinder.ToHazards(plan, region, field));
            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, request);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null && LevelRun.Current.Outcome == RunOutcome.Playing, FrameCap, "The fight never started");
            yield return null;
            yield return null;
        }
    }
}
#endif
