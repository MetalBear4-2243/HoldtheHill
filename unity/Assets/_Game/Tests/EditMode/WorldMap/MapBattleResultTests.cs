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

        [Test]
        public void Apply_Won_ClaimsAndSavesBeforeAnySceneChange()
        {
            MapBattle.Begin(Target, _region, false, 0);

            MapBattleResult.Apply(RunOutcome.Won, new CampaignState(), _path);

            Assert.IsTrue(CampaignSave.Load(_path).Owns(Target));
        }

        [Test]
        public void Apply_WonBoss_MarksBossBeaten()
        {
            MapBattle.Begin(Target, _region, true, 0);

            MapBattleResult.Apply(RunOutcome.Won, new CampaignState(), _path);

            CampaignState saved = CampaignSave.Load(_path);
            Assert.IsTrue(saved.Owns(Target));
            Assert.IsTrue(saved.BossBeaten("meadow"));
        }

        [Test]
        public void Apply_WonNormal_LeavesBossUnbeaten()
        {
            MapBattle.Begin(Target, _region, false, 0);

            MapBattleResult.Apply(RunOutcome.Won, new CampaignState(), _path);

            Assert.IsFalse(CampaignSave.Load(_path).BossBeaten("meadow"));
        }

        [Test]
        public void Apply_Lost_ChangesNothing()
        {
            MapBattle.Begin(Target, _region, true, 0);
            var state = new CampaignState();

            MapBattleResult.Apply(RunOutcome.Lost, state, _path);

            Assert.IsFalse(File.Exists(_path));
            Assert.IsFalse(state.Owns(Target));
            Assert.IsFalse(state.BossBeaten("meadow"));
        }

        [Test]
        public void Apply_SaveFails_LogsOneErrorAndDoesNotThrow()
        {
            MapBattle.Begin(Target, _region, false, 0);
            Directory.CreateDirectory(_path); // a directory where the file should go: the write throws

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not save the campaign"));
            Assert.DoesNotThrow(() => MapBattleResult.Apply(RunOutcome.Won, new CampaignState(), _path));
        }
    }
}
