using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Progression;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    /// <summary>
    /// Per-wedge progress: the saved shape and its migration from the per-hex save, what a won fight
    /// changes (<see cref="CampaignRules"/>), and the rewards that follow (kingdom by name, amber).
    /// </summary>
    public class CampaignProgressTests
    {
        private static readonly HexCoord Home = new HexCoord(0, 0);
        private static readonly HexCoord Plain = new HexCoord(1, 0);
        private static readonly HexCoord Sugar = new HexCoord(2, 0);
        private static readonly HexCoord Moon = new HexCoord(3, 0);

        private string _dir;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "hth-progress-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static CampaignState Started()
        {
            var s = new CampaignState { Version = CampaignState.CurrentVersion };
            s.ChooseStart(Home);
            s.RecordSiege(Home);
            s.Claim(Home);
            return s;
        }

        private static FightContext Fight(HexCoord target, int fight, string kingdom = "", bool moon = false, bool boss = false) => new FightContext
        {
            Target = target, Fight = fight, KingdomId = kingdom, HasSiege = kingdom != "" || moon, IsMoon = moon, BossHex = boss, RegionId = "garden",
        };

        // ---- Migration ----

        // The per-hex save, exactly as the game wrote it before the six-fights campaign.
        private const string OldJson =
            "{\"LayoutId\":\"handmade-v1\",\"HasStart\":true,\"Start\":{\"Q\":0,\"R\":0},"
            + "\"Owned\":[{\"Q\":0,\"R\":0},{\"Q\":1,\"R\":0},{\"Q\":2,\"R\":0}],\"BeatenBosses\":[\"garden\"]}";

        [Test]
        public void OldSave_AClaimedHexCountsAsSixWedgesWon()
        {
            string path = Path.Combine(_dir, "campaign.json");
            File.WriteAllText(path, OldJson);

            CampaignState loaded = CampaignSave.Load(path);

            Assert.AreEqual(CampaignState.CurrentVersion, loaded.Version);
            foreach (HexCoord c in new[] { Home, Plain, Sugar })
            {
                Assert.IsTrue(loaded.Owns(c), c.ToString());
                Assert.AreEqual(FightTuning.WedgesPerHex, loaded.WinsOn(c), c.ToString());
                Assert.IsTrue(loaded.SiegeWonOn(c), c.ToString());
            }

            Assert.AreEqual(0, loaded.WinsOn(Moon));
            Assert.IsTrue(loaded.BossBeaten("garden"));
            Assert.IsTrue(loaded.TutorialWon);
            Assert.IsEmpty(loaded.SeveredLinks);
            Assert.IsFalse(loaded.MoonQueenBeaten);
        }

        [Test]
        public void OldSave_InTheGamesSaveFile_IsUpgradedOnLoad_AndStaysUpgraded()
        {
            var file = new SaveFile(Path.Combine(_dir, "save.json"));
            file.Load();
            file.Data.campaignImported = true;
            file.Data.campaignJson = OldJson;
            file.Save();

            CampaignState loaded = CampaignSave.LoadFrom(file, null);
            Assert.AreEqual(6, loaded.WinsOn(Plain));

            // Mid-hex progress made after the upgrade is not flattened by the next load.
            loaded.RecordWedge(Moon, 2);
            CampaignSave.SaveTo(file, loaded);
            var again = new SaveFile(file.Path);
            again.Load();
            CampaignState reloaded = CampaignSave.LoadFrom(again, null);

            Assert.AreEqual(2, reloaded.WinsOn(Moon));
            Assert.IsFalse(reloaded.Owns(Moon));
            Assert.AreEqual(6, reloaded.WinsOn(Plain));
            Assert.AreEqual(CampaignState.CurrentVersion, reloaded.Version);
        }

        [Test]
        public void Upgrade_RunsOnce()
        {
            CampaignState s = JsonUtility.FromJson<CampaignState>(OldJson);
            Assert.AreEqual(0, s.Version, "a file with no version reads as version 0");

            Assert.IsTrue(s.Upgrade());
            s.Claim(Moon); // claimed without wedges: only an old save could look like this
            Assert.IsFalse(s.Upgrade());
            Assert.AreEqual(0, s.WinsOn(Moon));
        }

        [Test]
        public void OldSave_OwnedKingdomTiles_FreeTheirKingdomsOnce()
        {
            CampaignState s = JsonUtility.FromJson<CampaignState>(OldJson);
            s.Upgrade();
            var layout = ScriptableObject.CreateInstance<MapLayout>();
            try
            {
                layout.Hexes = new List<HexEntry>
                {
                    new HexEntry { Coord = Home, Kind = HexKind.Start },
                    new HexEntry { Coord = Plain, Kind = HexKind.Normal },
                    new HexEntry { Coord = Sugar, Kind = HexKind.Normal, KingdomId = "sugar" },
                    new HexEntry { Coord = Moon, Kind = HexKind.Normal, KingdomId = "army" },
                };

                CollectionAssert.AreEqual(new[] { "sugar" }, CampaignRules.FreeOwnedKingdoms(layout, s));
                Assert.AreEqual(1, s.ThreadsCut);
                Assert.IsEmpty(CampaignRules.FreeOwnedKingdoms(layout, s), "the second pass frees nothing new");
            }
            finally
            {
                Object.DestroyImmediate(layout);
            }
        }

        [Test]
        public void SaveThenLoad_RoundTripsWedgesSiegeThreadsAndTheQueen()
        {
            CampaignState s = Started();
            s.RecordWedge(Plain, 3);
            s.MarkTried(Plain);
            s.RecordSiege(Sugar);
            s.Sever("sugar");
            s.MoonQueenBeaten = true;
            string path = Path.Combine(_dir, "campaign.json");

            CampaignSave.Save(s, path);
            CampaignState loaded = CampaignSave.Load(path);

            Assert.AreEqual(3, loaded.WinsOn(Plain));
            Assert.IsTrue(loaded.TriedOn(Plain));
            Assert.IsFalse(loaded.SiegeWonOn(Plain));
            Assert.IsTrue(loaded.SiegeWonOn(Sugar));
            CollectionAssert.AreEqual(new[] { "sugar" }, loaded.SeveredLinks);
            Assert.IsTrue(loaded.MoonQueenBeaten);
        }

        // ---- What a win changes ----

        [Test]
        public void SixWins_OnAPlainHex_ClaimItOnTheSixth()
        {
            CampaignState s = Started();
            for (int fight = 1; fight <= 6; fight++)
            {
                Assert.IsFalse(s.Owns(Plain), $"before fight {fight}");
                FightResult result = CampaignRules.ApplyWin(s, Fight(Plain, fight));
                Assert.IsTrue(result.Recorded, $"fight {fight}");
                Assert.AreEqual(fight == 6, result.Claimed, $"fight {fight}");
                Assert.AreEqual(fight, s.WinsOn(Plain));
            }

            Assert.IsTrue(s.Owns(Plain));
        }

        [Test]
        public void AWinOutOfOrder_IsIgnored_AndAReplayedWedgeChangesNothing()
        {
            CampaignState s = Started();
            Assert.IsFalse(CampaignRules.ApplyWin(s, Fight(Plain, 3)).Recorded);
            Assert.AreEqual(0, s.WinsOn(Plain));

            CampaignRules.ApplyWin(s, Fight(Plain, 1));
            CampaignRules.ApplyWin(s, Fight(Plain, 2));
            FightResult replay = CampaignRules.ApplyWin(s, Fight(Plain, 1));
            Assert.IsFalse(replay.Recorded);
            Assert.AreEqual(2, s.WinsOn(Plain));
        }

        [Test]
        public void AKingdomTile_IsNotClaimedBySixWins_OnlyByItsSiege()
        {
            CampaignState s = Started();
            for (int fight = 1; fight <= 5; fight++) CampaignRules.ApplyWin(s, Fight(Sugar, fight, "sugar"));

            Assert.IsFalse(CampaignRules.ApplyWin(s, Fight(Sugar, 7, "sugar")).Recorded, "no siege before the sixth wedge");

            FightResult sixth = CampaignRules.ApplyWin(s, Fight(Sugar, 6, "sugar"));
            Assert.IsTrue(sixth.SiegeReady);
            Assert.IsFalse(sixth.Claimed);
            Assert.IsFalse(s.Owns(Sugar));
            Assert.IsNull(sixth.FreedKingdom);
            Assert.AreEqual(0, s.ThreadsCut);

            FightResult siege = CampaignRules.ApplyWin(s, Fight(Sugar, 7, "sugar"));
            Assert.IsTrue(siege.Claimed);
            Assert.AreEqual("sugar", siege.FreedKingdom);
            Assert.IsTrue(s.Owns(Sugar));
            Assert.IsTrue(s.SiegeWonOn(Sugar));
            Assert.AreEqual(1, s.ThreadsCut);
            Assert.IsFalse(siege.Ending);
        }

        [Test]
        public void ABossHex_BeatsItsBossOnTheSixthWedge()
        {
            CampaignState s = Started();
            for (int fight = 1; fight <= 5; fight++)
            {
                Assert.IsFalse(CampaignRules.ApplyWin(s, Fight(Plain, fight, boss: true)).BossBeaten);
            }

            FightResult sixth = CampaignRules.ApplyWin(s, Fight(Plain, 6, boss: true));
            Assert.IsTrue(sixth.BossBeaten);
            Assert.IsTrue(sixth.Claimed);
            Assert.IsTrue(s.BossBeaten("garden"));
        }

        [Test]
        public void TheMoon_BeatsTheQueenOnTheSixthWedge_AndEndsOnItsSiege()
        {
            CampaignState s = Started();
            for (int fight = 1; fight <= 5; fight++) CampaignRules.ApplyWin(s, Fight(Moon, fight, moon: true));
            Assert.IsFalse(s.MoonQueenBeaten);

            FightResult sixth = CampaignRules.ApplyWin(s, Fight(Moon, 6, moon: true));
            Assert.IsTrue(sixth.MoonQueenBeaten);
            Assert.IsTrue(s.MoonQueenBeaten);
            Assert.IsFalse(sixth.Ending);
            Assert.IsFalse(s.Owns(Moon));

            FightResult siege = CampaignRules.ApplyWin(s, Fight(Moon, 7, moon: true));
            Assert.IsTrue(siege.Ending);
            Assert.IsTrue(s.Owns(Moon));
            Assert.IsNull(siege.FreedKingdom, "the Moon frees no kingdom by name");
        }

        // ---- Boot Camp on the start hex ----

        [Test]
        public void BootCampLevels_AreTheStartHexsFirstFourFights()
        {
            Assert.AreEqual("L00_TutorialHill", CampaignRules.BootCampLevelFor(1));
            Assert.AreEqual("B4_RoyalDecree", CampaignRules.BootCampLevelFor(4));
            Assert.IsNull(CampaignRules.BootCampLevelFor(5));
            Assert.IsNull(CampaignRules.BootCampLevelFor(0));
        }

        [Test]
        public void SyncBootCamp_CountsLevelsAlreadyWon_InOrder_AndNeverClaims()
        {
            var s = new CampaignState();
            s.ChooseStart(Home);
            var won = new HashSet<string> { "L00_TutorialHill", "B2_KnowYourAnts", "B4_RoyalDecree" };

            Assert.IsTrue(CampaignRules.SyncBootCamp(s, won.Contains));
            Assert.AreEqual(2, s.WinsOn(Home), "B3 is not won, so B4 does not count yet");
            Assert.IsFalse(s.Owns(Home));
            Assert.IsFalse(CampaignRules.SyncBootCamp(s, won.Contains), "nothing new the second time");

            won.Add("B3_WeatherTheHill");
            Assert.IsTrue(CampaignRules.SyncBootCamp(s, won.Contains));
            Assert.AreEqual(4, s.WinsOn(Home));
            Assert.IsFalse(s.Owns(Home), "fights 5 and 6 are still to win");
        }

        // ---- Rewards ----

        [Test]
        public void OpenOne_OpensTheNamedKingdom_Once_AndKeepsWhatWasOpen()
        {
            SaveData data = SaveData.CreateNew();
            data.unlockedKingdoms = new List<string> { "fire", "army" };

            Assert.IsTrue(KingdomUnlockRule.OpenOne(data, "sugar"));
            Assert.IsFalse(KingdomUnlockRule.OpenOne(data, "sugar"));
            Assert.IsFalse(KingdomUnlockRule.OpenOne(data, "army"), "already open in the old save");

            CollectionAssert.AreEquivalent(new[] { "fire", "army", "sugar" }, data.unlockedKingdoms);
            CollectionAssert.Contains(data.newKingdoms, "sugar");
            Assert.IsFalse(KingdomUnlockRule.OpenOne(data, ""));
            Assert.IsFalse(KingdomUnlockRule.OpenOne(null, "sugar"));
        }

        [Test]
        // Rule changed 2026-12-08 (owner, five kingdoms): every kingdom has a tile, the starters too. It was
        // "sixteen tiles, none a starter; the tiles and the starters are every kingdom".
        public void EveryKingdomTileOfTheDesign_IsInTheCatalogue_AndTheFiveTilesAreEveryKingdom()
        {
            string[] tiles = { "winter", "sugar", "army", "carpenter", "fire" };

            Assert.AreEqual(5, tiles.Length);
            foreach (string id in tiles)
            {
                Assert.IsTrue(KingdomCatalogue.TryFind(id, out _), id);
            }

            CollectionAssert.AreEquivalent(KingdomCatalogue.AllIds(), tiles, "five tiles are every kingdom");
            CollectionAssert.IsSubsetOf(KingdomCatalogue.StarterIds(), tiles, "a starter has a tile too: its siege cuts a thread");
        }

        [Test]
        public void AStarterTilesSiege_CutsItsThread_AndOpensNothingNew()
        {
            var state = new CampaignState();
            state.ChooseStart(Home);
            state.RecordWedge(Sugar, 6);
            SaveData data = SaveData.CreateNew();
            data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter" };

            FightResult siege = CampaignRules.ApplyWin(state, new FightContext
            {
                Target = Sugar, Fight = FightTuning.SiegeFight, HasSiege = true, KingdomId = "fire", RegionId = "garden",
            });

            Assert.AreEqual("fire", siege.FreedKingdom, "the thread is cut");
            Assert.AreEqual(1, state.ThreadsCut);
            Assert.IsTrue(siege.Claimed);
            Assert.IsFalse(KingdomUnlockRule.OpenOne(data, siege.FreedKingdom), "Fire was open already: nothing new opens");
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter" }, data.unlockedKingdoms);
            CollectionAssert.IsEmpty(data.newKingdoms, "and no New tag is raised");

            StringAssert.Contains("thread is cut", MapBattleResult.NoticeFor(siege, 0, newlyFreed: false));
            StringAssert.DoesNotContain("are free", MapBattleResult.NoticeFor(siege, 0, newlyFreed: false));
            StringAssert.Contains("are free", MapBattleResult.NoticeFor(siege, 0));
            Assert.AreEqual("Cuts the Fire Ants' thread", WorldMapScreen.KingdomRewardLine("Fire Ants", owned: false, starter: true));
            Assert.AreEqual("The Fire Ants' thread is cut", WorldMapScreen.KingdomRewardLine("Fire Ants", owned: true, starter: true));
            Assert.AreEqual("Frees the Army Ants", WorldMapScreen.KingdomRewardLine("Army Ants", owned: false, starter: false));
        }

        [Test]
        public void SettleMapFight_PaysAmberByTheSameRuleAsALevel_AndRecordsNoLevel()
        {
            SaveData data = SaveData.CreateNew();

            AmberBreakdown first = LevelProgressRecorder.SettleMapFight(data, true, 4, bossFight: false, firstWin: true, out bool changed);
            Assert.IsTrue(changed);
            Assert.AreEqual(AmberPayout.For(4, true, true, false).Total, first.Total);
            Assert.AreEqual(first.Total, data.amber);
            Assert.That(data.levels == null || data.levels.Count == 0, "a campaign fight is not a level");

            AmberBreakdown replay = LevelProgressRecorder.SettleMapFight(data, true, 4, false, firstWin: false, out _);
            Assert.AreEqual(0, replay.FirstWin);
            Assert.AreEqual(0, replay.Win, "a fight already won pays no win bonus again (owner, 2026-12-08)");
            Assert.AreEqual(2, replay.Total, "the waves only");
            Assert.That(replay.Total, Is.LessThan(first.Total));

            AmberBreakdown boss = LevelProgressRecorder.SettleMapFight(data, true, 5, bossFight: true, firstWin: true, out _);
            Assert.AreEqual(AmberPayout.BossBonus, boss.Boss);

            int before = data.amber;
            AmberBreakdown loss = LevelProgressRecorder.SettleMapFight(data, false, 2, bossFight: true, firstWin: true, out _);
            Assert.AreEqual(0, loss.Win + loss.FirstWin + loss.Boss);
            Assert.AreEqual(before + loss.Total, data.amber);
        }
    }
}
