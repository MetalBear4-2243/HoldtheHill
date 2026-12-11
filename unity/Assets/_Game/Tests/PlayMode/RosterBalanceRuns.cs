#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.HoneydewDrops;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Balance runs for the three unique rosters (INT3, 12-10). Run by name; they assert nothing and print
    /// "[RosterLab] ..." and "[RosterFight] ..." lines to the log.
    /// <list type="bullet">
    /// <item>The lab: the same Honeydew spent on one tower, on a bare road, against a swarm, flyers and tough
    /// bugs, with more health on the road than the towers can remove, so damage per Honeydew can be compared.
    /// A support or control tower stands with its kingdom's starter and is read against the starter alone.</item>
    /// <item>The fights: real map fights from the generator, played by a plain bot (builds a fixed order where
    /// the range covers the most road, upgrades the lowest tower, clicks the Honeydew drops and uses power-ups; no burrow or squash).</item>
    /// </list>
    /// </summary>
    public class RosterBalanceRuns
    {
        private const string Prefabs = "Assets/_Game/Features/Towers/Prefabs/";
        private const string Data = "Assets/_Game/Features/Towers/Data/";
        private const string LayoutPath = "Assets/_Game/Features/WorldMap/Data/Map_Handmade.asset";
        private const int FrameCap = 1200;
        private const int LabBudget = 600;
        private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        // ---- The lab --------------------------------------------------------------------------

        public static readonly string[] LabTowers =
        {
            "fire:EmberGuard", "fire:FlareStinger", "fire:AshRaider", "fire:FireAnt", "fire:HearthDrummer", "fire:MagmaMajor",
            "carpenter:TrapJawAnt", "carpenter:NailLancer", "carpenter:OakDoorkeeper", "carpenter:SapAnt", "carpenter:MalletDrummer", "carpenter:CarpenterAnt",
            "army:Ant", "army:BulletAnt", "army:CrazyAnt", "army:SabreSoldier", "army:GasSapper", "army:MatabeleAnt",
        };

        // Towers that do little or nothing alone: one of them stands among its kingdom's starters.
        private static readonly HashSet<string> Helpers = new HashSet<string>
        {
            "HearthDrummer", "MalletDrummer", "MatabeleAnt", "GasSapper", "SapAnt", "OakDoorkeeper", "AshRaider",
        };

        private readonly BetaEnemiesTestKit _kit = new BetaEnemiesTestKit();
        private double _damage;
        private int _kills;
        private int _leaks;

        [UnityTest, Explicit("Balance runs: slow, and they assert nothing. Run by name and read the log."), Timeout(900000)]
        public IEnumerator Lab_OneTower_AgainstAWave(
            [ValueSource(nameof(LabTowers))] string kingdomAndTower,
            [Values("swarm", "flyers", "tough")] string wave)
        {
            string kingdom = kingdomAndTower.Split(':')[0];
            string id = kingdomAndTower.Split(':')[1];
            string starter = kingdom == "fire" ? "EmberGuard" : kingdom == "carpenter" ? "TrapJawAnt" : "Ant";
            yield return _kit.SetUp("RosterLab", 1f);
            Lead(kingdom);
            Time.captureDeltaTime = 1f / 30f;
            _damage = 0;
            _kills = 0;
            _leaks = 0;
            BasicEnemy.OnAnyDamaged += NoteDamage;
            BasicEnemy.OnAnyDied += NoteKill;
            BasicEnemy.OnAnyDestinationReached += NoteLeak;
            var towers = new List<Tower>();
            int spent = 0;
            try
            {
                bool helper = Helpers.Contains(id) && id != starter;
                var ids = new List<string>();
                if (helper)
                {
                    ids.Add(id);
                    spent += Cost(id);
                }

                string fill = helper ? starter : id;
                while (spent + Cost(fill) <= LabBudget)
                {
                    ids.Add(fill);
                    spent += Cost(fill);
                }

                // The helper stands in the middle of the line; towers alternate sides of the road.
                if (helper && ids.Count > 2)
                {
                    ids.RemoveAt(0);
                    ids.Insert(ids.Count / 2, id);
                }

                for (int i = 0; i < ids.Count; i++)
                {
                    towers.Add(Build(ids[i], new Vector2(11f + i * 1.1f, i % 2 == 0 ? 1f : -1f)));
                }

                yield return null;
                // What is left goes on level 2, first tower first.
                foreach (Tower tower in towers)
                {
                    if (tower.Level < 2 && tower.Level < tower.MaxLevel && spent + tower.NextUpgradeCost <= LabBudget)
                    {
                        spent += tower.NextUpgradeCost;
                        tower.Upgrade();
                    }
                }

                // 80 Worker bugs (30 each), 60 Wasps (20 each), 4 Stag Beetles (700 each).
                int count = wave == "swarm" ? 80 : wave == "flyers" ? 60 : 4;
                string prefab = wave == "swarm" ? "Enemy_Basic" : wave == "flyers" ? "Enemy_Wasp" : "Enemy_StagBeetle";
                float gap = wave == "swarm" ? 0.35f : wave == "flyers" ? 0.5f : 6f;
                double onRoad = 0;
                for (int i = 0; i < count; i++)
                {
                    BasicEnemy bug = _kit.Spawn<BasicEnemy>(prefab, 0f);
                    onRoad += bug.MaxHealth;
                    yield return BetaEnemiesTestKit.WaitSeconds(gap);
                }

                yield return BetaEnemiesTestKit.WaitUntil(() => EnemyRegistry.All.Count == 0, 90f);
                Debug.Log($"[RosterLab] kingdom={kingdom} tower={id} wave={wave} towers={towers.Count} helper={helper} spent={spent} "
                          + $"damage={_damage:0} onRoad={onRoad:0} share={(onRoad > 0 ? _damage / onRoad : 0):0.00} per100={_damage * 100.0 / Math.Max(1, spent):0.0} "
                          + $"kills={_kills}/{count} leaks={_leaks}");
            }
            finally
            {
                BasicEnemy.OnAnyDamaged -= NoteDamage;
                BasicEnemy.OnAnyDied -= NoteKill;
                BasicEnemy.OnAnyDestinationReached -= NoteLeak;
                Time.captureDeltaTime = 0f;
            }

            foreach (Tower tower in towers)
            {
                if (tower != null)
                {
                    UnityEngine.Object.Destroy(tower.gameObject);
                }
            }

            yield return _kit.KillEverything();
            SaveStore.File.ResetToNew();
            yield return _kit.TearDown();
        }

        private void NoteDamage(BasicEnemy enemy, DamageInfo hit, float applied) => _damage += applied;

        private void NoteKill(BasicEnemy enemy) => _kills++;

        private void NoteLeak(BasicEnemy enemy) => _leaks++;

        private static int Cost(string id)
        {
            var data = AssetDatabase.LoadAssetAtPath<TowerData>(Data + id + ".asset");
            Assert.That(data, Is.Not.Null, id);
            return data.honeydewCost;
        }

        private static Tower Build(string id, Vector2 at)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<Tower>(Prefabs + "Tower_" + id + ".prefab");
            var data = AssetDatabase.LoadAssetAtPath<TowerData>(Data + id + ".asset");
            Assert.That(prefab, Is.Not.Null, $"Tower_{id}.prefab is missing.");
            Tower tower = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
            tower.ShopData = data;
            return tower;
        }

        private static void Lead(string kingdomId)
        {
            SaveStore.File.ResetToNew();
            KingdomRosterPlayTests.Lead(kingdomId);
        }

        // ---- Map fights -------------------------------------------------------------------------

        private sealed class EverythingSeen : ILessonStore
        {
            public bool HasLesson(string key) => true;
            public bool HasCard(string key) => true;
            public void AddLesson(string key) { }
            public void AddCard(string key) { }
        }

        /// <summary>
        /// first1 / first3 / first6: a hex one step from the start, wedges 1, 3 and 6. mid: three steps out,
        /// wedge 4. boss1..3: the three boss hexes, fight 6. far: the hex furthest from the start, wedge 6.
        /// </summary>
        public static readonly string[] Scenarios =
        {
            "first1:two", "first3:two", "first6:two", "first1:six", "first3:six", "first6:six",
            "mid:six", "boss1:six", "boss2:six", "boss3:six", "far:sixL3",
        };

        /// <summary>
        /// two: no Boot Camp win, roster towers 1 and 2, level 3 closed. six: all four lessons won, level 3 closed.
        /// sixL3: all six, level 3 open for slots 1 to 3.
        /// The bot: "plain" is the INT3 bot (a fixed order, one upgrade per tower built). "balanced" (BAL2, 12-11) buys
        /// two starters first, the anti-air tower only when the fight has flyers, attackers before helpers, and never
        /// sits on Honeydew an upgrade could use.
        /// </summary>
        [UnityTest, Explicit("Balance runs: slow, and they assert nothing. Run by name and read the log."), Timeout(900000)]
        public IEnumerator Fight_ByTheBot(
            [Values("fire", "carpenter", "army")] string kingdom,
            [ValueSource(nameof(Scenarios))] string scenario,
            [Values("plain", "balanced")] string bot)
        {
            string fight = scenario.Split(':')[0];
            string towers = scenario.Split(':')[1];
            NestSceneTestKit.BackUpSettings();
            ILessonStore store = Lessons.Store;
            Lessons.Store = new EverythingSeen();
            MapBattle.Clear();
            Lead(kingdom);
            int wins = towers == "two" ? 0 : 4;
            for (int i = 0; i < wins; i++)
            {
                SaveStore.Data.RecordWin(TowerBanking.Lessons[i], 1f);
            }

            SaveStore.Save();

            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>(LayoutPath);
            Assert.IsNotNull(layout);
            var state = new CampaignState();
            HexEntry start = null;
            foreach (HexEntry e in MapRules.StartHexes(layout))
            {
                start = start ?? e;
            }

            state.ChooseStart(start.Coord);
            HexEntry hex = Pick(layout, state, fight, out int wedge);
            Assert.IsNotNull(hex, fight);

            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            MapLayout layoutBefore = CampaignSession.Layout;
            CampaignSession.Layout = layout;
            RegionData region = layout.RegionOf(hex);
            FightPlan plan = CampaignSession.PlanFor(layout, state, hex, wedge);
            BattlefieldData field = layout.Fields != null ? layout.Fields.Pick(region.Id, plan.FieldIndex + 1) : null;
            List<Wave> waves = FightPlanBinder.ToWaves(plan, region);
            FightContext context = CampaignSession.ContextFor(hex, region, wedge);
            // What the land on the way is worth: every plain hex nearer the start than the fight is owned, so its
            // bonus counts (none for the first fights, one step out). No skill tree node is bought.
            int ownedHexes = 0;
            foreach (HexEntry e in layout.Hexes)
            {
                if (e != null && e.Kind == HexKind.Normal && !e.IsKingdomTile && MapRules.StepOf(state, e.Coord) < plan.Step)
                {
                    state.Claim(e.Coord);
                    ownedHexes++;
                }
            }

            BuffTotals buffs = HexBuffs.Sum(layout, state);
            FightRequest request = FightRequest.ForPlan(context, plan, waves, buffs);
            BattlefieldChoice.Set(field, FightPlanBinder.ToHazards(plan, region, field));
            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, request);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null && LevelRun.Current.Outcome == RunOutcome.Playing, FrameCap, "The fight never started");
            yield return null;
            yield return null;

            LevelRun run = LevelRun.Current;
            KingdomData lead = KingdomRosterPlayTests.Kingdoms().Find(kingdom);
            if (towers == "sixL3")
            {
                TowerGate.Clear();
                KingdomOffers.LockLevels(lead, layout, new[] { 1, 2, 3 });
            }

            var result = new BotResult();
            yield return PlayOut(run, waves, bot == "balanced", result);

            Debug.Log($"[RosterFight] bot={bot} kingdom={kingdom} fight={fight} towers={towers} step={plan.Step} wedge={wedge} type={plan.TypeName} "
                      + $"outcome={run.Outcome} queen={run.Queen.CurrentHealth:0}/{run.Queen.MaxHealth:0} wave={run.Spawner.CurrentWaveNumber}/{run.Spawner.TotalWaves} "
                      + $"built={result.Built} upgrades={result.Upgrades} level3={result.Level3} drops={result.Collected} ownedHexes={ownedHexes} honeydewLeft={run.Wallet.Honeydew.Amount} health={plan.HealthFactor:0.00} "
                      + $"enemies={result.Enemies} perWave={result.PerWave} start={result.Start} earned={result.Earned} seconds={result.Seconds:0}");

            CampaignSession.Layout = layoutBefore;
            MapBattle.Clear();
            Lessons.Store = store;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("RosterBalance_Clean");
            SaveStore.File.ResetToNew();
        }

        /// <summary>A classic level (Meadow) played by the same bots with all six towers of a kingdom.</summary>
        [UnityTest, Explicit("Balance runs: slow, and they assert nothing. Run by name and read the log."), Timeout(900000)]
        public IEnumerator Classic_ByTheBot(
            [Values("fire", "carpenter", "army")] string kingdom,
            [Values("L01_Meadow")] string level,
            [Values("plain", "balanced")] string bot)
        {
            NestSceneTestKit.BackUpSettings();
            ILessonStore store = Lessons.Store;
            Lessons.Store = new EverythingSeen();
            MapBattle.Clear();
            Lead(kingdom);
            for (int i = 0; i < 4; i++)
            {
                SaveStore.Data.RecordWin(TowerBanking.Lessons[i], 1f);
            }

            SaveStore.Save();
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            SceneLoader.Current.LoadLevel(level);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null && LevelRun.Current.Outcome == RunOutcome.Playing, FrameCap, "The level never started");
            yield return null;
            yield return null;

            LevelRun run = LevelRun.Current;
            var result = new BotResult();
            yield return PlayOut(run, null, bot == "balanced", result);
            Debug.Log($"[ClassicFight] bot={bot} kingdom={kingdom} level={level} outcome={run.Outcome} queen={run.Queen.CurrentHealth:0}/{run.Queen.MaxHealth:0} "
                      + $"wave={run.Spawner.CurrentWaveNumber}/{run.Spawner.TotalWaves} built={result.Built} upgrades={result.Upgrades} drops={result.Collected} "
                      + $"honeydewLeft={run.Wallet.Honeydew.Amount} start={result.Start} earned={result.Earned} seconds={result.Seconds:0}");
            Lessons.Store = store;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("RosterBalance_Clean");
            SaveStore.File.ResetToNew();
        }

        private sealed class BotResult
        {
            public int Built, Upgrades, Level3, Collected, Enemies, Start, Earned;
            public float Seconds;
            public string PerWave = "";
        }

        // Towers that do no damage of their own: the balanced bot buys them once four attackers stand.
        private static readonly HashSet<string> PureHelpers = new HashSet<string>
        {
            "HearthDrummer", "MalletDrummer", "MatabeleAnt", "GasSapper", "SapAnt",
        };

        // Plays the run to its end. Counts what came down the road and what the wallet took in on top of its start.
        private static IEnumerator PlayOut(LevelRun run, List<Wave> waves, bool balanced, BotResult result)
        {
            TowerPlacer placer = run.Placer;
            bool flyers = waves == null;
            if (waves != null)
            {
                var counts = new List<string>();
                foreach (Wave wave in waves)
                {
                    counts.Add(wave.enemies.Count.ToString());
                    result.Enemies += wave.enemies.Count;
                    foreach (EnemySpawnEntry entry in wave.enemies)
                    {
                        flyers |= entry.enemyPrefab != null && entry.enemyPrefab.GetComponent<IFlyingEnemy>() != null;
                    }
                }

                result.PerWave = string.Join("/", counts);
            }

            var open = new List<TowerPlacer.Offer>();
            foreach (TowerPlacer.Offer offer in placer.OfferList)
            {
                if (offer.Data != null && !TowerGate.IsTowerLocked(offer.Data.Id, out _))
                {
                    open.Add(offer);
                }
            }

            var order = new List<TowerPlacer.Offer>();
            if (!balanced)
            {
                // The order: starter, anti-air, starter, then the rest of what is open, then round again.
                order.Add(open[0]);
                order.Add(open[1]);
                order.Add(open[0]);
                for (int i = 2; i < open.Count; i++)
                {
                    order.Add(open[i]);
                }

                order.Add(open[0]);
                order.Add(open[1]);
                for (int i = 2; i < open.Count; i++)
                {
                    order.Add(open[i]);
                }
            }
            else
            {
                // Two starters, the anti-air tower when something flies, the other attackers, then the helpers; then round again.
                for (int round = 0; round < 2; round++)
                {
                    order.Add(open[0]);
                    order.Add(round == 0 || !flyers ? open[0] : open[1]);
                    if (flyers && round == 0)
                    {
                        order.Add(open[1]);
                    }

                    for (int i = 2; i < open.Count; i++)
                    {
                        if (!PureHelpers.Contains(open[i].Data.name))
                        {
                            order.Add(open[i]);
                        }
                    }

                    for (int i = 2; i < open.Count; i++)
                    {
                        if (PureHelpers.Contains(open[i].Data.name))
                        {
                            order.Add(open[i]);
                        }
                    }
                }
            }

            result.Start = run.Wallet.Honeydew.Amount;
            int last = result.Start;
            int earned = 0;
            Action<int> note = amount =>
            {
                earned += Math.Max(0, amount - last);
                last = amount;
            };
            run.Wallet.Honeydew.Changed += note;

            Time.captureDeltaTime = 1f / 30f;
            int next = 0;
            int upgrades = 0;
            int collected = 0;
            float quietSince = -1f;
            float began = Time.time;
            float deadline = Time.realtimeSinceStartup + 500f;
            while (run.Outcome == RunOutcome.Playing && Time.realtimeSinceStartup < deadline)
            {
                if (Lessons.CardOpen)
                {
                    Lessons.CloseCard();
                }

                collected += Collect(run);
                int honeydew = run.Wallet.Honeydew.Amount;
                // Two towers down first, then alternate: one upgrade for every tower built.
                bool buildNow = next < order.Count && (next < 3 || upgrades >= next - 3 || !CanUpgradeAny(run));
                if (buildNow)
                {
                    TowerPlacer.Offer offer = order[next];
                    if (placer.CostNow(offer.Data) <= honeydew && TryBuild(run, offer))
                    {
                        next++;
                    }
                    else if (balanced && next >= 3 && run.Spawner.LivingEnemyCount > 0)
                    {
                        // Bugs on the road and the next tower is out of reach: an upgrade now beats Honeydew in the bank.
                        upgrades += TryUpgrade(run) ? 1 : 0;
                    }
                }
                else
                {
                    upgrades += TryUpgrade(run) ? 1 : 0;
                }

                // A careful player: the next wave when the road is clear (or after 30 s), not on top of the last one.
                if (run.CanSendNextWave)
                {
                    if (quietSince < 0f)
                    {
                        quietSince = Time.time;
                    }
                    else if ((run.Spawner.LivingEnemyCount == 0 && Time.time - quietSince > 2f) || Time.time - quietSince > 30f)
                    {
                        quietSince = -1f;
                        run.StartNextWave();
                    }
                }
                else
                {
                    quietSince = -1f;
                }

                yield return null;
            }

            Time.captureDeltaTime = 0f;
            run.Wallet.Honeydew.Changed -= note;
            foreach (KeyValuePair<Vector2Int, Tower> pair in placer.Towers)
            {
                result.Level3 += pair.Value != null && pair.Value.Level >= 3 ? 1 : 0;
            }

            result.Built = next;
            result.Upgrades = upgrades;
            result.Collected = collected;
            result.Earned = earned;
            result.Seconds = Time.time - began;
        }

        // What a player does with the mouse between builds: clicks the Honeydew drops, picks up a power-up and uses it on a crowd.
        private static int Collect(LevelRun run)
        {
            int collected = 0;
            foreach (HoneydewCluster cluster in UnityEngine.Object.FindObjectsByType<HoneydewCluster>(FindObjectsInactive.Exclude))
            {
                if (cluster.IsRotten)
                {
                    continue;
                }

                foreach (LevelHoneydewDrops drops in UnityEngine.Object.FindObjectsByType<LevelHoneydewDrops>(FindObjectsInactive.Exclude))
                {
                    collected += drops.ClickAt(cluster.RestPosition) ? 1 : 0;
                }
            }

            if (run.PowerUps != null)
            {
                foreach (PowerUpPickup pickup in UnityEngine.Object.FindObjectsByType<PowerUpPickup>(FindObjectsInactive.Exclude))
                {
                    run.PowerUps.ClickAt(pickup.transform.position);
                }

                if (!run.PowerUps.Slot.IsEmpty && run.Spawner != null && run.Spawner.LivingEnemyCount >= 3
                    && run.PowerUps.Slot.Held != PowerUpKind.RoyalGift)
                {
                    run.UsePowerUp();
                }
            }

            return collected;
        }

        private static HexEntry Pick(MapLayout layout, CampaignState state, string fight, out int wedge)
        {
            wedge = fight == "first1" ? 1 : fight == "first3" ? 3 : fight == "mid" ? 4 : 6;
            HexEntry best = null;
            int boss = 0;
            foreach (HexEntry e in layout.Hexes)
            {
                if (e == null || e.Region == null || e.Kind == HexKind.Start || e.Kind == HexKind.Moon)
                {
                    continue;
                }

                int step = MapRules.StepOf(state, e.Coord);
                bool plain = e.Kind == HexKind.Normal && !e.IsKingdomTile;
                if (fight.StartsWith("first") && plain && step == 1)
                {
                    return e;
                }

                if (fight == "mid" && plain && step == 3)
                {
                    return e;
                }

                if (fight.StartsWith("boss") && e.Kind == HexKind.Boss && ++boss == fight[4] - '0')
                {
                    return e;
                }

                if (fight == "far" && plain && (best == null || step > MapRules.StepOf(state, best.Coord)))
                {
                    best = e;
                }
            }

            return best;
        }

        private static bool CanUpgradeAny(LevelRun run)
        {
            foreach (KeyValuePair<Vector2Int, Tower> pair in run.Placer.Towers)
            {
                Tower tower = pair.Value;
                if (tower != null && tower.Level < tower.MaxLevel && Open(tower))
                {
                    return true;
                }
            }

            return false;
        }

        // The next level of the tower is not closed by the tile gate.
        private static bool Open(Tower tower)
        {
            return tower.ShopData == null || !TowerGate.IsLevelLocked(tower.ShopData.Id, tower.Level + 1, out _);
        }

        private static bool TryBuild(LevelRun run, TowerPlacer.Offer offer)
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

            int cost = placer.CostNow(offer.Data);
            if (bestCount < 0 || !run.Wallet.Honeydew.TrySpend(cost))
            {
                return false;
            }

            typeof(TowerPlacer).GetMethod("PlaceTower", Hidden).Invoke(placer, new object[] { offer, best, cost });
            placer.SelectTower(null);
            return true;
        }

        private static bool TryUpgrade(LevelRun run)
        {
            TowerPlacer placer = run.Placer;
            Tower pick = null;
            foreach (KeyValuePair<Vector2Int, Tower> pair in placer.Towers)
            {
                Tower tower = pair.Value;
                if (tower != null && tower.Level < tower.MaxLevel && Open(tower) && tower.NextUpgradeCost <= run.Wallet.Honeydew.Amount
                    && (pick == null || tower.Level < pick.Level))
                {
                    pick = tower;
                }
            }

            if (pick == null)
            {
                return false;
            }

            int before = pick.Level;
            placer.SelectTower(pick);
            run.UpgradeSelectedTower();
            placer.SelectTower(null);
            return pick.Level > before;
        }
    }
}
#endif
