using System.IO;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;

namespace HoldTheHill.Tests.WorldMap
{
    public class CampaignSaveTests
    {
        string _dir;
        string _path;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "hth-campaign-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _path = Path.Combine(_dir, "campaign.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void SaveThenLoad_RoundTripsStartOwnedAndBosses()
        {
            var s = new CampaignState { LayoutId = "layout-a" };
            s.ChooseStart(new HexCoord(2, -1));
            s.Claim(new HexCoord(2, -1));
            s.Claim(new HexCoord(3, -1));
            s.MarkBossBeaten("region-x");

            CampaignSave.Save(s, _path);
            CampaignState loaded = CampaignSave.Load(_path);

            Assert.AreEqual("layout-a", loaded.LayoutId);
            Assert.IsTrue(loaded.HasStart);
            Assert.AreEqual(new HexCoord(2, -1), ((ICampaignView)loaded).Start);
            Assert.IsTrue(loaded.Owns(new HexCoord(2, -1)));
            Assert.IsTrue(loaded.Owns(new HexCoord(3, -1)));
            Assert.AreEqual(2, loaded.Owned.Count);
            Assert.IsTrue(loaded.BossBeaten("region-x"));
            Assert.IsFalse(loaded.BossBeaten("region-y"));
        }

        [Test]
        public void Load_MissingFile_ReturnsFreshStateWithoutStart()
        {
            CampaignState s = CampaignSave.Load(_path);

            Assert.IsNotNull(s);
            Assert.IsFalse(s.HasStart);
            Assert.AreEqual(0, s.Owned.Count);
        }

        [TestCase("{ not json")]
        [TestCase("[1,2,3]")]
        [TestCase("null")]
        [TestCase("")]
        public void Load_CorruptJson_ReturnsFreshState_NoThrow(string content)
        {
            File.WriteAllText(_path, content);

            CampaignState s = null;
            Assert.DoesNotThrow(() => s = CampaignSave.Load(_path));

            Assert.IsNotNull(s);
            Assert.IsFalse(s.HasStart);
            Assert.AreEqual(0, s.Owned.Count);
            Assert.AreEqual(0, s.BeatenBosses.Count);
        }

        [Test]
        public void Claim_Twice_StoresOnce()
        {
            var s = new CampaignState();
            s.Claim(new HexCoord(1, 1));
            s.Claim(new HexCoord(1, 1));
            s.MarkBossBeaten("r");
            s.MarkBossBeaten("r");

            Assert.AreEqual(1, s.Owned.Count);
            Assert.AreEqual(1, s.BeatenBosses.Count);
        }

        [Test]
        public void Delete_ThenLoad_IsFresh()
        {
            var s = new CampaignState();
            s.ChooseStart(new HexCoord(0, 0));
            CampaignSave.Save(s, _path);

            CampaignSave.Delete(_path);
            CampaignState loaded = CampaignSave.Load(_path);

            Assert.IsFalse(File.Exists(_path));
            Assert.IsFalse(loaded.HasStart);
            Assert.AreEqual(0, loaded.Owned.Count);
        }

        [Test]
        public void Save_OverExistingFile_ReplacesItAndLeavesNoTempFile()
        {
            var first = new CampaignState();
            first.ChooseStart(new HexCoord(0, 0));
            CampaignSave.Save(first, _path);

            var second = new CampaignState();
            second.ChooseStart(new HexCoord(2, -1));
            CampaignSave.Save(second, _path);

            Assert.AreEqual(new HexCoord(2, -1), ((ICampaignView)CampaignSave.Load(_path)).Start);
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void Save_WhenTheSwapFails_ThrowsIOAndCleansUpTheTempFile()
        {
            Directory.CreateDirectory(_path); // a directory where the file should go: the move fails
            var s = new CampaignState();
            s.ChooseStart(new HexCoord(0, 0));

            Assert.Throws(Is.InstanceOf<IOException>(), () => CampaignSave.Save(s, _path));
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }
    }
}
