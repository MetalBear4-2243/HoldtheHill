using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.GameFeel;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.PowerUps;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The battle shows drawn art, not stand-ins: no enemy, hazard, power-up, Honeydew drop, spawn point
    /// or hill is drawn with an empty renderer, a built-in sprite or a sprite from the placeholder folder.
    /// Build Beta Art wires them; this fails when a prefab or a level drifts back to a stand-in.
    /// </summary>
    public class BetaArtWiringTests
    {
        private const string PlaceholderFolder = "Assets/_Game/Shared/Art/Placeholders";
        private const string EnemyFolder = "Assets/_Game/Features/Enemies/Prefabs";
        private const string HazardFolder = "Assets/_Game/Features/Hazards/Prefabs";
        private const string HillArtPath = "Assets/_Game/Features/Levels/Data/HillArt.asset";

        /// <summary>
        /// Renderers that may keep a stand-in, as "Prefab/Child", with the reason. Keep this list short:
        /// every line is art that is still missing.
        /// </summary>
        private static readonly Dictionary<string, string> Allowed = new Dictionary<string, string>
        {
            // The Queen Mantis is drawn by QueenMantisLook from QueenMantisData at run time; her shade
            // overlay child starts empty on purpose.
            { "Enemy_QueenMantis/Shade", "filled at run time by QueenMantisLook" },
        };

        private static readonly string[] LevelScenes =
        {
            "Assets/_Game/Scenes/Levels/L00_TutorialHill/L00_TutorialHill_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/L01_Meadow/L01_Meadow_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/Hill01/Hill01_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/L10_Field/L10_Field_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/B2_KnowYourAnts/B2_KnowYourAnts_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/B3_WeatherTheHill/B3_WeatherTheHill_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/B4_RoyalDecree/B4_RoyalDecree_Gameplay.unity",
        };

        private static string Problem(Sprite sprite)
        {
            if (sprite == null)
            {
                return "no sprite";
            }

            string path = AssetDatabase.GetAssetPath(sprite);
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/"))
            {
                return "a built-in sprite";
            }

            return path.StartsWith(PlaceholderFolder) ? "the placeholder " + Path.GetFileName(path) : null;
        }

        private static void Check(string prefabPath, List<string> problems)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab, Is.Not.Null, prefabPath + " is missing.");
            foreach (SpriteRenderer renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))
            {
                string key = prefab.name + "/" + (renderer.gameObject == prefab ? "(root)" : renderer.name);
                string problem = Problem(renderer.sprite);
                if (problem != null && !Allowed.ContainsKey(key))
                {
                    problems.Add($"{key}: {problem}");
                }
            }
        }

        private static IEnumerable<string> Prefabs(string folder, string prefix)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(path).StartsWith(prefix))
                {
                    yield return path;
                }
            }
        }

        [Test]
        public void NoEnemyHazardOrPickupPrefab_ShowsAStandIn()
        {
            var problems = new List<string>();
            int count = 0;
            foreach (string path in Prefabs(EnemyFolder, "Enemy_"))
            {
                Check(path, problems);
                count++;
            }

            foreach (string path in Prefabs(HazardFolder, "Hazard_"))
            {
                Check(path, problems);
                count++;
            }

            Check("Assets/_Game/Features/PowerUps/Prefabs/PowerUp_Pickup.prefab", problems);
            Check("Assets/_Game/Features/HoneydewDrops/Prefabs/HoneydewCluster.prefab", problems);
            Assert.GreaterOrEqual(count, 30, "Expected the 21 enemy and 10 hazard prefabs.");
            Assert.That(problems, Is.Empty, "Run Tools > Hold the Hill > Beta > Build Beta Art.\n" + string.Join("\n", problems));
        }

        [Test]
        public void EveryPowerUp_HasItsIconPickupAndEffect()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PowerUpSettings>("Assets/_Game/Features/PowerUps/Data/PowerUpSettings.asset");
            Assert.That(settings, Is.Not.Null);
            for (int i = 0; i < PowerUpRule.KindCount; i++)
            {
                var kind = (PowerUpKind)i;
                PowerUpSettings.Look look = settings.LookFor(kind);
                Assert.That(look, Is.Not.Null, kind + " has no look.");
                Assert.That(Problem(look.HudIcon), Is.Null, kind + " HUD icon");
                Assert.That(Problem(look.PickupSprite), Is.Null, kind + " pickup");
                Assert.That(Problem(look.FxSprite), Is.Null, kind + " effect");
                Assert.That(look.PickupFrames, Has.Length.GreaterThan(1), kind + " pickup shimmer");
            }
        }

        [Test]
        public void HillArt_HasEveryKingdomThePlainHillAndTheEnemyHill()
        {
            var art = AssetDatabase.LoadAssetAtPath<HillArt>(HillArtPath);
            Assert.That(art, Is.Not.Null, "HillArt.asset is missing; run Build Beta Art.");
            // The Beta's three kingdoms (owner, 2026-12-09; it was five, and nineteen), and the Moon Hill the last siege breaks.
            Assert.That(art.Hills, Has.Count.EqualTo(4));
            Assert.That(art.For("winter"), Is.SameAs(art.Plain), "Winter has left: the plain hill");
            Assert.That(art.For("sugar"), Is.SameAs(art.Plain));
            Assert.That(art.For("bull"), Is.SameAs(art.Plain), "a kingdom that is not in the game gets the plain hill");
            Assert.That(art.For("moon").KingdomId, Is.EqualTo("moon"));
            var hills = new List<HillArt.Hill>(art.Hills) { art.Plain };
            foreach (HillArt.Hill hill in hills)
            {
                string name = string.IsNullOrEmpty(hill.KingdomId) ? "plain" : hill.KingdomId;
                Assert.That(hill.Idle, Is.Not.Empty, name + " idle");
                Assert.That(hill.Damaged, Is.Not.Empty, name + " damaged");
                Assert.That(hill.Critical, Is.Not.Empty, name + " critical");
                Assert.That(Problem(hill.Ruined), Is.Null, name + " ruined");
            }

            Assert.That(art.For("fire").KingdomId, Is.EqualTo("fire"));
            Assert.That(art.For("no-such-kingdom"), Is.SameAs(art.Plain));
            Assert.That(art.For(null), Is.SameAs(art.Plain));
            Assert.That(art.EnemyIdle, Is.Not.Empty);
            Assert.That(art.EnemySpawn, Is.Not.Empty);
            Assert.That(Problem(art.EnemyDestroyed), Is.Null);
            Assert.That(Problem(art.EnemyCaptured), Is.Null);
        }

        [Test]
        public void EveryLevel_HasTheTwoHillsAndNoGoldCircleQueen([ValueSource(nameof(LevelScenes))] string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                FriendlyHillView hill = null;
                EnemyHillView enemyHill = null;
                EnemyHitFx feel = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    hill = hill != null ? hill : root.GetComponentInChildren<FriendlyHillView>(true);
                    enemyHill = enemyHill != null ? enemyHill : root.GetComponentInChildren<EnemyHillView>(true);
                    feel = feel != null ? feel : root.GetComponentInChildren<EnemyHitFx>(true);
                }

                Assert.That(hill, Is.Not.Null, "no friendly hill");
                Assert.That(enemyHill, Is.Not.Null, "no enemy ant hill");
                Assert.That(feel, Is.Not.Null, "no hit and death effects");
                Assert.That(Problem(hill.GetComponent<SpriteRenderer>().sprite), Is.Null, "friendly hill");
                Assert.That(Problem(enemyHill.GetComponent<SpriteRenderer>().sprite), Is.Null, "enemy ant hill");
                Assert.That(hill.transform.lossyScale.x, Is.EqualTo(1f).Within(0.001f), "the hill is drawn at 64 px per unit");
                var queen = hill.GetComponentInParent<HoldTheHill.Features.GameFlow.Queen>();
                Assert.That(queen, Is.Not.Null, "the hill follows the Queen");
                Assert.That(queen.GetComponent<SpriteRenderer>(), Is.Null, "the Queen still has her stand-in circle");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase(1f, false, FriendlyHillView.HillState.Idle)]
        [TestCase(0.66f, false, FriendlyHillView.HillState.Idle)]
        [TestCase(0.5f, false, FriendlyHillView.HillState.Damaged)]
        [TestCase(0.2f, false, FriendlyHillView.HillState.Critical)]
        [TestCase(0f, true, FriendlyHillView.HillState.Ruined)]
        public void FriendlyHill_ShowsTheQueensHealth(float share, bool lost, FriendlyHillView.HillState expected)
        {
            Assert.That(FriendlyHillView.StateFor(share, lost, 0.66f, 0.33f), Is.EqualTo(expected));
        }

        [Test]
        public void WaveBanner_NamesTheWaveAndTheLastOne()
        {
            Assert.That(WaveBanner.Line(2, 5), Is.EqualTo("Wave 2 of 5"));
            Assert.That(WaveBanner.Line(5, 5), Is.EqualTo("Last wave!"));
        }
    }
}
