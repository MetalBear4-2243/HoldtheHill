#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Siege;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// A rival hill defended by the towers that came with the six-tower rosters (INT3, 12-10), in the real
    /// battle scene with the player's ants marching: the Carpenter hill's Oak Doorkeeper holds siege ants at
    /// its barricades, the Army hill's Sabre Soldier sends its soldier out to bite them, and the towers that
    /// only help others (drummers, the Gas Sapper, the Raid Bugler) are not in the defence at today's
    /// defender counts (ThreeKingdomsMergeTests holds that rule). The save is the PlayMode fixture's temp folder.
    /// </summary>
    public class RivalDefencePlayTests
    {
        private const int FrameCap = 1200;

        private sealed class EverythingSeen : ILessonStore
        {
            public bool HasLesson(string key) => true;
            public bool HasCard(string key) => true;
            public void AddLesson(string key) { }
            public void AddCard(string key) { }
        }

        private ILessonStore _store;

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            SaveStore.File.ResetToNew();
            _store = Lessons.Store;
            Lessons.Store = new EverythingSeen();
            MapBattle.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            SiegeDirector.Forced = null;
            MapBattle.Clear();
            Lessons.Store = _store;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("RivalDefencePlayTests_Clean");
            SaveStore.File.ResetToNew();
        }

        [UnityTest]
        public IEnumerator CarpenterHill_ItsBarricadesHoldTheSiegeAnts()
        {
            KingdomRosterPlayTests.Lead("army");
            yield return LoadSiege(new SiegeDirector.Request { KingdomId = "carpenter", Step = 3, Seed = 11 });
            SiegeDirector siege = SiegeDirector.Active;
            LevelRun run = LevelRun.Current;
            BarricadeLayer keeper = null;
            foreach (Tower defender in siege.Defenders)
            {
                keeper = keeper != null ? keeper : defender.GetComponent<BarricadeLayer>();
            }

            Assert.IsNotNull(keeper, "the Carpenter defence has no Oak Doorkeeper: " + Names(siege));

            run.Wallet.Honeydew.Set(400);
            var bot = new SiegeBot(SiegeBot.Strategy.SpamCheapest);
            Time.captureDeltaTime = 1f / 30f;
            int laid = 0;
            int held = 0;
            bool antStopped = false;
            float until = Time.time + 60f;
            float giveUp = Time.realtimeSinceStartup + 120f;
            while (run.Outcome == RunOutcome.Playing && Time.time < until && Time.realtimeSinceStartup < giveUp && !(held > 0 && antStopped))
            {
                bot.Tick(run, siege);
                laid = Mathf.Max(laid, keeper.Standing.Count);
                foreach (Barricade barricade in keeper.Standing)
                {
                    held = Mathf.Max(held, barricade != null ? barricade.HeldCount : 0);
                }

                foreach (BasicEnemy ant in EnemyRegistry.All)
                {
                    antStopped |= ant != null && ant.TryGetStatusEffect(Barricade.EffectName, out _, out _);
                }

                yield return null;
            }

            Debug.Log($"[RivalDefence] carpenter: barricades laid {laid}, most ants held {held}, an ant carried the hold {antStopped}, defenders {Names(siege)}");
            Assert.Greater(laid, 0, "the Oak Doorkeeper laid no barricade on the siege road");
            Assert.Greater(held, 0, "no siege ant was held at a barricade");
            Assert.IsTrue(antStopped, "the hold never showed on a siege ant");
        }

        [UnityTest]
        public IEnumerator ArmyHill_ItsSoldierMarchesOut_AndBitesASiegeAnt()
        {
            KingdomRosterPlayTests.Lead("fire");
            yield return LoadSiege(new SiegeDirector.Request { KingdomId = "army", Step = 3, Seed = 11 });
            SiegeDirector siege = SiegeDirector.Active;
            LevelRun run = LevelRun.Current;
            SoldierPost post = null;
            foreach (Tower defender in siege.Defenders)
            {
                post = post != null ? post : defender.GetComponent<SoldierPost>();
            }

            Assert.IsNotNull(post, "the Army defence has no Sabre Soldier: " + Names(siege));

            run.Wallet.Honeydew.Set(400);
            var bot = new SiegeBot(SiegeBot.Strategy.SpamCheapest);
            Time.captureDeltaTime = 1f / 30f;
            bool marched = false;
            float until = Time.time + 60f;
            float giveUp = Time.realtimeSinceStartup + 120f;
            // The second soldier leaves only after the first one came back or bit: two sent means one finished its march.
            while (run.Outcome == RunOutcome.Playing && Time.time < until && Time.realtimeSinceStartup < giveUp && post.Sent < 2)
            {
                bot.Tick(run, siege);
                marched |= post.Soldier != null;
                yield return null;
            }

            Debug.Log($"[RivalDefence] army: soldiers sent {post.Sent}, defenders {Names(siege)}");
            Assert.IsTrue(marched, "no soldier marched while siege ants were on the road");
            Assert.GreaterOrEqual(post.Sent, 2, "the first soldier never finished its march");
        }

        // ---- Balance runs (run by name; they print "[SiegeBalance] rival=..." lines) ---------------

        /// <summary>step:seed. Near and middle on one seed, far on two.</summary>
        public static readonly string[] BalanceRuns = { "1:11", "3:11", "5:11", "5:29" };

        /// <summary>The Moon Hill's seeds for the same table (rival "moon", planned at the Moon's floor step).</summary>
        public static readonly string[] MoonRuns = { "6:11", "6:29", "6:47", "6:83" };

        /// <summary>
        /// The siege table with each rival's own six-tower roster defending: the three strategies of
        /// <see cref="SiegeBot"/> against a near (step 1), a middle (step 3) and a far (step 5) hill.
        /// </summary>
        [UnityTest, Explicit("Balance runs: slow, and they assert nothing. Run by name and read the log."), Timeout(900000)]
        public IEnumerator Balance_EveryRival(
            [Values("fire", "carpenter", "army")] string rival,
            [ValueSource(nameof(BalanceRuns))] string stepAndSeed,
            [Values(SiegeBot.Strategy.SpamCheapest, SiegeBot.Strategy.CheapMix, SiegeBot.Strategy.Balanced, SiegeBot.Strategy.TanksThenDamage)] SiegeBot.Strategy strategy)
        {
            yield return BalanceRun(rival, stepAndSeed, strategy);
        }

        /// <summary>The Moon Hill with the same four armies.</summary>
        [UnityTest, Explicit("Balance runs: slow, and they assert nothing. Run by name and read the log."), Timeout(900000)]
        public IEnumerator Balance_MoonHill(
            [ValueSource(nameof(MoonRuns))] string stepAndSeed,
            [Values(SiegeBot.Strategy.SpamCheapest, SiegeBot.Strategy.CheapMix, SiegeBot.Strategy.Balanced, SiegeBot.Strategy.TanksThenDamage)] SiegeBot.Strategy strategy)
        {
            yield return BalanceRun("moon", stepAndSeed, strategy);
        }

        private static IEnumerator BalanceRun(string rival, string stepAndSeed, SiegeBot.Strategy strategy)
        {
            int step = int.Parse(stepAndSeed.Split(':')[0]);
            int seed = int.Parse(stepAndSeed.Split(':')[1]);
            KingdomRosterPlayTests.Lead(rival == "army" ? "fire" : "army");
            yield return LoadSiege(new SiegeDirector.Request { KingdomId = rival, Moon = rival == "moon", Step = step, Seed = seed, HillStrength = 1f, Tuning = Candidate });
            LevelRun run = LevelRun.Current;
            SiegeDirector siege = SiegeDirector.Active;
            run.Wallet.Honeydew.Set(150);
            string defenders = Names(siege);
            Time.captureDeltaTime = 1f / 30f;
            var bot = new SiegeBot(strategy);
            float realDeadline = Time.realtimeSinceStartup + 400f;
            while (run.Outcome == RunOutcome.Playing && Time.realtimeSinceStartup < realDeadline)
            {
                bot.Tick(run, siege);
                yield return null;
            }

            Time.captureDeltaTime = 0f;
            Debug.Log($"[SiegeBalance] cand={CandidateName} rival={rival} step={step} seed={seed} strategy={strategy} outcome={run.Outcome} "
                      + $"secondsLeft={Mathf.Max(0f, siege.SecondsLeft):0} hill={run.Queen.CurrentHealth:0}/{run.Queen.MaxHealth:0} "
                      + $"broodLeft={siege.BroodLeft} antsSent={siege.Muster.AntsSent} charges={bot.Charges} defenders=[{defenders}]");
        }

        /// <summary>Other siege numbers than the scene's for the next balance runs, or null. Set from HTH_SIEGE_CAND ("hillBase,hillPerStep,moonFactor,defenderFactor,grace,timer").</summary>
        private static SiegeTuning Candidate
        {
            get
            {
                string text = System.Environment.GetEnvironmentVariable("HTH_SIEGE_CAND");
                if (string.IsNullOrEmpty(text))
                {
                    return null;
                }

                string[] p = text.Split(',');
                var c = System.Globalization.CultureInfo.InvariantCulture;
                return new SiegeTuning
                {
                    HillHealthBase = int.Parse(p[0], c), HillHealthPerStep = int.Parse(p[1], c), MoonHillFactor = float.Parse(p[2], c),
                    DefenderDamageFactor = float.Parse(p[3], c), FirstChargeGraceSeconds = float.Parse(p[4], c), TimerSeconds = float.Parse(p[5], c),
                };
            }
        }

        private static string CandidateName => System.Environment.GetEnvironmentVariable("HTH_SIEGE_CAND") ?? "scene";

        private static string Names(SiegeDirector siege)
        {
            var names = new List<string>();
            foreach (Tower defender in siege.Defenders)
            {
                names.Add(defender.ShopData != null ? defender.ShopData.name + " L" + defender.Level : "?");
            }

            return string.Join(", ", names);
        }

        private static IEnumerator LoadSiege(SiegeDirector.Request request)
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            SiegeDirector.Forced = request;
            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null && SiegeDirector.Active != null, FrameCap, "The siege never started");
            yield return null;
        }
    }
}
#endif
