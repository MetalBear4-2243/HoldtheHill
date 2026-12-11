using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests.WorldMap
{
    public class MapBattleResultTests
    {
        static readonly HexCoord Target = new HexCoord(2, -1);

        string _dir;
        string _path;
        RegionData _region;
        MapWaveDataSO _waves;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "hth-result-" + System.Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_dir, "campaign.json");
            MapBattle.Clear();
            _waves = ScriptableObject.CreateInstance<MapWaveDataSO>();
            _waves.waves = new List<Wave> { new Wave { enemies = { new EnemySpawnEntry() } } };
            _region = ScriptableObject.CreateInstance<RegionData>();
            _region.Id = "meadow";
            _region.NormalWaves = _waves;
            _region.BossWaves = _waves;
            _region.BossHealthFactor = 3f;
        }

        [TearDown]
        public void TearDown()
        {
            MapBattle.Clear();
            Object.DestroyImmediate(_region);
            Object.DestroyImmediate(_waves);
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        static CampaignState Started()
        {
            var s = new CampaignState();
            s.ChooseStart(new HexCoord(0, 0));
            s.Claim(new HexCoord(0, 0));
            return s;
        }

        [Test]
        public void Apply_WonWithNoStart_ClaimsNothingAndDoesNotSave()
        {
            // A corrupt or missing save loads as a fresh state: a win must not save a lone, unreachable hex.
            MapBattle.Begin(Target, _region, true, 0, BuffTotals.None);
            var fresh = new CampaignState();

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("has no start"));
            MapBattleResult.Apply(RunOutcome.Won, fresh, _path);

            Assert.IsFalse(fresh.Owns(Target));
            Assert.IsFalse(fresh.BossBeaten("meadow"));
            Assert.IsFalse(File.Exists(_path));
        }

        [Test]
        public void Apply_Won_ClaimsAndSavesBeforeAnySceneChange()
        {
            MapBattle.Begin(Target, _region, false, 0, BuffTotals.None);

            MapBattleResult.Apply(RunOutcome.Won, Started(), _path);

            Assert.IsTrue(CampaignSave.Load(_path).Owns(Target));
        }

        [Test]
        public void Apply_WonBoss_MarksBossBeaten()
        {
            MapBattle.Begin(Target, _region, true, 0, BuffTotals.None);

            MapBattleResult.Apply(RunOutcome.Won, Started(), _path);

            CampaignState saved = CampaignSave.Load(_path);
            Assert.IsTrue(saved.Owns(Target));
            Assert.IsTrue(saved.BossBeaten("meadow"));
        }

        [Test]
        public void Apply_WonNormal_LeavesBossUnbeaten()
        {
            MapBattle.Begin(Target, _region, false, 0, BuffTotals.None);

            MapBattleResult.Apply(RunOutcome.Won, Started(), _path);

            Assert.IsFalse(CampaignSave.Load(_path).BossBeaten("meadow"));
        }

        [Test]
        public void Apply_Lost_ClaimsNothing_AndRemembersTheLoss()
        {
            MapBattle.Begin(Target, _region, true, 0, BuffTotals.None);
            CampaignState state = Started();

            MapBattleResult.Apply(RunOutcome.Lost, state, _path);

            Assert.IsFalse(state.Owns(Target));
            Assert.IsFalse(state.BossBeaten("meadow"));

            // Six-fights campaign: the map shows a crack on a hex whose next fight was lost, so the loss is saved.
            CampaignState saved = CampaignSave.Load(_path);
            Assert.IsTrue(saved.TriedOn(Target));
            Assert.AreEqual(0, saved.WinsOn(Target));
            Assert.IsFalse(saved.Owns(Target));
        }

        [Test]
        public void Apply_SaveFails_LogsOneErrorAndDoesNotThrow()
        {
            MapBattle.Begin(Target, _region, false, 0, BuffTotals.None);
            Directory.CreateDirectory(_path); // a directory where the file should go: the write throws

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not save the campaign"));
            Assert.DoesNotThrow(() => MapBattleResult.Apply(RunOutcome.Won, Started(), _path));
        }

        [Test]
        public void Apply_BootCampWin_FillsOneWedgeOfTheStartHex()
        {
            // Six-fights campaign: the tutorial is fight 1 of the start hex; the hex is claimed after six.
            MapBattle.BeginTutorial(new HexCoord(0, 0));
            CampaignState state = Started();
            state.Owned.Clear();
            Assert.IsFalse(state.Owns(state.Start));

            MapBattleResult.Apply(RunOutcome.Won, state, _path);

            CampaignState saved = CampaignSave.Load(_path);
            Assert.AreEqual(1, saved.WinsOn(new HexCoord(0, 0)));
            Assert.IsFalse(saved.Owns(new HexCoord(0, 0)));
        }

        [Test]
        public void Apply_SixWinsOnTheStartHex_ClaimIt()
        {
            CampaignState state = Started();
            state.Owned.Clear();

            for (int fight = 1; fight <= FightTuning.WedgesPerHex; fight++)
            {
                Assert.IsFalse(state.Owns(state.Start), $"before fight {fight}");
                MapBattle.BeginTutorial(new HexCoord(0, 0), fight);
                MapBattleResult.Apply(RunOutcome.Won, state, _path);
            }

            Assert.IsTrue(CampaignSave.Load(_path).Owns(new HexCoord(0, 0)));
        }

        [Test]
        public void Apply_TutorialLoss_ClaimsNothing()
        {
            MapBattle.BeginTutorial(new HexCoord(0, 0));
            CampaignState state = Started();
            state.Owned.Clear();

            MapBattleResult.Apply(RunOutcome.Lost, state, _path);

            Assert.IsFalse(state.Owns(state.Start));
            Assert.AreEqual(0, state.WinsOn(state.Start));
            Assert.IsTrue(CampaignSave.Load(_path).TriedOn(new HexCoord(0, 0)));
        }
    }
}
