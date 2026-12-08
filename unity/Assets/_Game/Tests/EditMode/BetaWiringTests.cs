using System;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The joins between the Beta packages (12-08 merge): every enemy, hazard and power-up that exists
    /// has a name card; the drop roll's "taught" rule; the hazard names the rail and the warnings share;
    /// the level list's scenes exist.
    /// </summary>
    public class BetaWiringTests
    {
        private const string EnemyFolder = "Assets/_Game/Features/Enemies/Prefabs";
        private const string HazardFolder = "Assets/_Game/Features/Hazards/Prefabs";

        // Prefabs in the hazard folder that are a hazard's after-effect, not a hazard the player is warned of.
        private static readonly HashSet<string> NotAHazard = new HashSet<string> { "Hazard_SapDrip_Puddle" };

        private sealed class MemoryStore : ILessonStore
        {
            public readonly HashSet<string> Seen = new HashSet<string>();

            public bool HasLesson(string key) => Seen.Contains(key);

            public bool HasCard(string key) => Seen.Contains(key);

            public void AddLesson(string key) => Seen.Add(key);

            public void AddCard(string key) => Seen.Add(key);
        }

        [TearDown]
        public void TearDown()
        {
            Lessons.Store = null;
        }

        private static IEnumerable<string> PrefabNames(string folder, string prefix)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                string name = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                if (name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    yield return name;
                }
            }
        }

        private static void AssertHasCard(string name)
        {
            string key = LessonStrings.KeyFor(name);
            Assert.IsNotNull(key, $"'{name}' has no name card key in LessonStrings.");
            Assert.IsTrue(LessonStrings.TryGet(key, out LessonText card), $"Card key '{key}' (for {name}) has no text.");
            Assert.AreEqual(LessonKind.Card, card.Kind, $"'{key}' (for {name}) is not a name card.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(card.Title), $"The card for {name} has no title.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(card.What), $"The card for {name} does not say what it does.");
        }

        [Test]
        public void EveryEnemyPrefab_HasANameCard()
        {
            int count = 0;
            foreach (string name in PrefabNames(EnemyFolder, "Enemy_"))
            {
                AssertHasCard(name);
                count++;
            }

            Assert.GreaterOrEqual(count, 20, "Expected the 9 Alpha and 11 Beta enemy prefabs.");
        }

        [Test]
        public void EveryHazardPrefab_HasANameCard()
        {
            int count = 0;
            foreach (string name in PrefabNames(HazardFolder, "Hazard_"))
            {
                if (NotAHazard.Contains(name))
                {
                    continue;
                }

                AssertHasCard(name);
                count++;
            }

            Assert.GreaterOrEqual(count, 9, "Expected the 4 Alpha and 5 Beta hazard prefabs.");
        }

        [Test]
        public void EveryPowerUpKind_HasANameCard()
        {
            foreach (PowerUpKind kind in Enum.GetValues(typeof(PowerUpKind)))
            {
                AssertHasCard(kind.ToString());
            }
        }

        [Test]
        public void EveryAnnouncedHazardKind_LeadsToAPrefabWithACard()
        {
            foreach (HazardKind kind in Enum.GetValues(typeof(HazardKind)))
            {
                string prefab = LessonDirector.HazardCardName(kind);
                if (kind == HazardKind.RottenHoneydew)
                {
                    Assert.IsNull(prefab, "Rotten Honeydew is taught by the cluster line.");
                    Assert.IsTrue(LessonStrings.TryGet("cluster", out _));
                    continue;
                }

                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"{HazardFolder}/{prefab}.prefab"), $"{kind}: no prefab named {prefab}.");
                AssertHasCard(prefab);
            }
        }

        [Test]
        public void TheForecast_NamesAHazard_AsItsOwnWarningDoes()
        {
            Assert.AreEqual(HazardStrings.Name(HazardKind.Dust), FrameStrings.HazardName("Hazard_DiatomaceousEarth"));
            Assert.AreEqual(HazardStrings.Name(HazardKind.Pesticide), FrameStrings.HazardName("Hazard_PesticideHuman"));
            Assert.AreEqual(HazardStrings.Name(HazardKind.Bird), FrameStrings.HazardName("Hazard_BirdShadow"));
            Assert.AreEqual(HazardStrings.Name(HazardKind.Stinger), FrameStrings.HazardName("Hazard_WaspStinger"));
            Assert.AreEqual(HazardStrings.Name(HazardKind.WindGust), FrameStrings.HazardName("Hazard_WindGust"));
            Assert.AreEqual(HazardStrings.Name(HazardKind.SapDrip), FrameStrings.HazardName("Hazard_SapDrip"));
            Assert.AreEqual(HazardStrings.Name(HazardKind.Sunbeam), FrameStrings.HazardName("Hazard_Sunbeam"));
            Assert.AreEqual(HazardStrings.Name(HazardKind.Eclipse), FrameStrings.HazardName("Hazard_Eclipse"));
            Assert.AreEqual(HazardStrings.Name(HazardKind.SandPit), FrameStrings.HazardName("Hazard_SandPit"));
        }

        [Test]
        public void Taught_FrenzyAndGiftAlways_TheNewFourAfterTheSlotLesson()
        {
            var store = new MemoryStore();
            Lessons.Store = store;

            Assert.IsTrue(LessonDirector.IsTaught(PowerUpKind.SwarmFrenzy));
            Assert.IsTrue(LessonDirector.IsTaught(PowerUpKind.RoyalGift));
            Assert.IsFalse(LessonDirector.IsTaught(PowerUpKind.RoyalJelly));
            Assert.IsFalse(LessonDirector.IsTaught(PowerUpKind.StickyFlood));
            Assert.IsFalse(LessonDirector.IsTaught(PowerUpKind.AcidRain));
            Assert.IsFalse(LessonDirector.IsTaught(PowerUpKind.HardShell));

            store.Seen.Add(LessonStrings.KeyFor(PowerUpKind.AcidRain.ToString()));
            Assert.IsTrue(LessonDirector.IsTaught(PowerUpKind.AcidRain), "A kind whose card was seen may drop.");
            Assert.IsFalse(LessonDirector.IsTaught(PowerUpKind.HardShell));

            store.Seen.Add(LessonDirector.SlotLessonKey);
            foreach (PowerUpKind kind in Enum.GetValues(typeof(PowerUpKind)))
            {
                Assert.IsTrue(LessonDirector.IsTaught(kind), $"{kind} after the slot lesson.");
            }
        }

        [Test]
        public void SlotLessonKey_IsARealLesson()
        {
            Assert.IsTrue(LessonStrings.TryGet(LessonDirector.SlotLessonKey, out _));
        }

        [Test]
        public void EveryListedLevel_HasItsScenePair_InBuildSettings()
        {
            var inBuild = new HashSet<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    inBuild.Add(Path.GetFileNameWithoutExtension(scene.path));
                }
            }

            var all = new List<LevelInfo>(LevelCatalogue.All);
            all.AddRange(LevelCatalogue.Unlisted);
            foreach (LevelInfo level in all)
            {
                Assert.IsTrue(inBuild.Contains(LevelScenes.Terrain(level.Id)), $"{level.Id}: terrain scene not in Build Settings.");
                Assert.IsTrue(inBuild.Contains(LevelScenes.Gameplay(level.Id)), $"{level.Id}: gameplay scene not in Build Settings.");
            }
        }

        [Test]
        public void NoBattleScene_HasItsOwnAudioListener()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Game/Scenes/Levels" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                StringAssert.DoesNotContain("\nAudioListener:", File.ReadAllText(path).Replace("\r\n", "\n"), path + " has an AudioListener; Bootstrap keeps the one listener.");
            }
        }

        [Test]
        public void TheHelpText_NamesAllEightCardKeys()
        {
            StringAssert.Contains("1-8", UiStrings.ControlsText);
            StringAssert.DoesNotContain("1-6", File.ReadAllText("Assets/_Game/Scenes/UI.unity"), "The UI scene's copy of the help text still says 1-6.");
        }
    }
}
