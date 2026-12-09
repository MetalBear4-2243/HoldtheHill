using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The save fixtures in <c>Save/Fixtures</c> (text assets, kept byte for byte) and a temp folder to load
    /// them in, so no test reads or writes the player's real save folder.
    /// </summary>
    internal sealed class SaveFixtures
    {
        public const string AssetFolder = "Assets/_Game/Tests/EditMode/Save/Fixtures";
        public const string MapAsset = "Assets/_Game/Features/WorldMap/Data/Map_Handmade.asset";

        public readonly string Folder;
        public readonly string SavePath;
        public readonly string BackupPath;
        public readonly string TempPath;
        public readonly string LegacyCampaignPath;

        public SaveFixtures(string tag)
        {
            Folder = Path.Combine(Path.GetTempPath(), "hth-" + tag + "-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
            SavePath = Path.Combine(Folder, SaveStore.FileName);
            BackupPath = SavePath + ".bak";
            TempPath = SavePath + ".tmp";
            LegacyCampaignPath = Path.Combine(Folder, "campaign.json");
        }

        public static string DiskFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", AssetFolder));

        public static byte[] Bytes(string fixture) => File.ReadAllBytes(Path.Combine(DiskFolder, fixture));

        public static IEnumerable<string> AllNames()
        {
            foreach (string path in Directory.GetFiles(DiskFolder, "*.json"))
            {
                yield return Path.GetFileName(path);
            }
        }

        /// <summary>The live map's layout id: a campaign saved for another id is dropped by WorldMapScreen.Reconcile.</summary>
        public static MapLayout Map => AssetDatabase.LoadAssetAtPath<MapLayout>(MapAsset);

        /// <summary>Copies a fixture to <paramref name="target"/> (a full path in <see cref="Folder"/>).</summary>
        public void Put(string fixture, string target) => File.WriteAllBytes(target, Bytes(fixture));

        /// <summary>Loads the save file the way the game does. Fails the test if loading throws.</summary>
        public SaveFile Load()
        {
            var file = new SaveFile(SavePath);
            Assert.DoesNotThrow(file.Load, "loading a save must never throw");
            return file;
        }

        /// <summary>The layout id of the 8 x 6 board every campaign fixture was saved on.</summary>
        public const string FixtureLayoutId = "handmade-v1";

        /// <summary>
        /// The campaign as <paramref name="file"/> holds it: the game's own load (import, upgrade), reconciled
        /// with the board the fixtures were saved on. Since the five-kingdom board (layout "handmade-v2", owner,
        /// 2026-12-08) the live map starts these campaigns again (<see cref="OnTodaysMap"/>); what the file holds
        /// must still load whole, for the import, the backup and the all-20 branch.
        /// </summary>
        public CampaignState Campaign(SaveFile file)
        {
            CampaignState state = null;
            Assert.DoesNotThrow(() =>
            {
                state = WorldMapScreen.Reconcile(CampaignSave.LoadFrom(file, LegacyCampaignPath), FixtureLayoutId);
            }, "loading the campaign must never throw");
            return state;
        }

        /// <summary>The campaign the World Map shows for <paramref name="file"/> today: the game's own load and reconcile with the live map.</summary>
        public CampaignState OnTodaysMap(SaveFile file)
        {
            CampaignState state = null;
            Assert.DoesNotThrow(() =>
            {
                MapLayout map = Map;
                state = WorldMapScreen.Reconcile(CampaignSave.LoadFrom(file, LegacyCampaignPath), map != null ? map.LayoutId : null);
            }, "loading the campaign must never throw");
            return state;
        }

        /// <summary>The corrupt copies a load has moved aside, by name.</summary>
        public string[] CorruptCopies() => Directory.GetFiles(Folder, "save.corrupt-*.json");

        public void Delete()
        {
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, recursive: true);
            }
        }

        /// <summary>The amber the version 3 step pays an old save for these won levels.</summary>
        public static int BackPay(params string[] levelIds)
        {
            int total = 0;
            foreach (string id in levelIds)
            {
                AmberBreakdown pay = AmberPayout.For(0, true, true, LevelCatalogue.IsBossLevel(id));
                total += pay.FirstWin + pay.Boss;
            }

            return total;
        }

        public static HexCoord Hex(int q, int r) => new HexCoord(q, r);
    }
}
