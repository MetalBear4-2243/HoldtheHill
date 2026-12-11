using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Levels;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The three faults of play-test round 1 (2026-12-10), pinned: highlights glimmer slowly and never blink, the
    /// Map Room's pin name plates fit their names at one text size, and every hill sits on its road end.
    /// </summary>
    public class PlayTest1Tests
    {
        private const string HomeScenePath = "Assets/_Game/Scenes/Home.unity";

        private SceneSetup[] _setup;

        [SetUp]
        public void SetUp()
        {
            _setup = EditorSceneManager.GetSceneManagerSetup();
        }

        // Opens a scene beside the ones already open; TearDown closes it again. Two lit scenes open together make
        // the 2D renderer log an error about global lights, which is not this test's subject.
        private Scene Open(string path)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            _opened.Add(scene);
            return scene;
        }

        private readonly List<Scene> _opened = new List<Scene>();

        [TearDown]
        public void TearDown()
        {
            Glimmer.ForcedStill = null;
            foreach (Scene scene in _opened)
            {
                bool wasOpen = false;
                foreach (SceneSetup kept in _setup)
                {
                    wasOpen |= kept.path == scene.path;
                }

                if (!wasOpen && scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            _opened.Clear();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            if (_setup != null && _setup.Length > 0)
            {
                EditorSceneManager.RestoreSceneManagerSetup(_setup);
            }
        }

        // ---- 1. The glimmer ----

        [Test]
        public void Glimmer_IsSlowSoftAndEased()
        {
            Assert.That(Glimmer.Period, Is.InRange(2.5f, 3f), "one swell takes 2.5 to 3 s");
            Assert.That(Glimmer.Dip, Is.InRange(0.02f, 0.15f), "a glimmering picture dims a little, never by much");
            Assert.AreEqual(1f, Glimmer.WaveAt(0f), 1e-4f);
            Assert.AreEqual(0f, Glimmer.WaveAt(Glimmer.Period / 2f), 1e-4f);
            Assert.AreEqual(1f, Glimmer.WaveAt(Glimmer.Period), 1e-4f);

            // No blink: from one frame to the next (60 a second) the swell never jumps.
            float biggest = 0f;
            for (float t = 0f; t < Glimmer.Period; t += 1f / 60f)
            {
                biggest = Mathf.Max(biggest, Mathf.Abs(Glimmer.WaveAt(t + 1f / 60f) - Glimmer.WaveAt(t)));
            }

            Assert.Less(biggest, 0.03f, "the swell is eased: no step bigger than 3% in a frame");
            Assert.AreEqual(1f, Glimmer.Brightness(1f), 1e-4f);
            Assert.AreEqual(1f - Glimmer.Dip, Glimmer.Brightness(0f), 1e-4f);
        }

        [Test]
        public void Glimmer_HoldsStillAtFullStrengthWithReduceMotion()
        {
            Glimmer.ForcedStill = true;
            Assert.IsTrue(Glimmer.Still);
            Assert.AreEqual(1f, Glimmer.Wave(), 1e-4f);
        }

        // Every highlight reads the one Glimmer: none keeps a clock of its own.
        [Test]
        public void Highlights_ShareTheGlimmer()
        {
            string[] files =
            {
                "Assets/_Game/Features/Kingdoms/Scripts/KitImage.cs",
                "Assets/_Game/Features/WorldMap/Scripts/HexTile.cs",
                "Assets/_Game/Features/UI/Scripts/Tutorial/TutorialHud.cs",
                "Assets/_Game/Features/UI/Scripts/Hud/RailTriangleBadge.cs",
                "Assets/_Game/Features/UI/Scripts/Hud/RailWaveTracker.cs",
                "Assets/_Game/Features/UI/Scripts/Hud/PowerUpSlotPanel.cs",
                "Assets/_Game/Features/UI/Scripts/SkillTree/SkillNodeView.cs",
            };
            foreach (string file in files)
            {
                string text = File.ReadAllText(file);
                StringAssert.Contains("Glimmer.Wave()", text, file + " takes its swell from Glimmer");
                StringAssert.DoesNotContain("Mathf.Sin(Time.unscaledTime", text, file + " has no pulse of its own");
            }
        }

        // ---- 2. The Map Room's name plates ----

        [Test]
        public void MapRoomPins_ShareOneTextSize_AndEveryPlateFitsItsName()
        {
            Scene home = Open(HomeScenePath);
            var labels = new List<TMP_Text>();
            foreach (GameObject root in home.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith("Pin_"))
                    {
                        continue;
                    }

                    Transform caption = t.Find("Caption");
                    Assert.IsNotNull(caption, t.name + " has a name plate");
                    TMP_Text label = caption.GetComponentInChildren<TMP_Text>(true);
                    Assert.IsNotNull(label, t.name + "'s plate has a label");
                    labels.Add(label);
                }
            }

            Assert.GreaterOrEqual(labels.Count, 5, "one pin per listed level");
            float size = labels[0].fontSize;
            foreach (TMP_Text label in labels)
            {
                string pin = label.transform.parent.parent.name;
                Assert.IsFalse(label.enableAutoSizing, pin + ": a fixed size, not auto-sized");
                Assert.AreEqual(size, label.fontSize, 0.001f, pin + ": the same text size as the other pins");
                Assert.AreEqual(labels[0].font, label.font, pin + ": the same font as the other pins");

                var plate = (RectTransform)label.transform.parent;
                float needed = label.GetPreferredValues(label.text).x;
                Assert.GreaterOrEqual(plate.rect.width, needed + 8f, $"{pin}: the plate ({plate.rect.width}) is wider than its name '{label.text}' ({needed}) with room each side");
                Assert.GreaterOrEqual(plate.rect.height, label.fontSize + 4f, pin + ": the plate is taller than the text");
            }
        }

        [Test]
        public void MapRoomHillPanelButtons_ShareOneTextSize()
        {
            Scene home = Open(HomeScenePath);
            var labels = new List<TMP_Text>();
            foreach (GameObject root in home.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "HillPanel")
                    {
                        foreach (UnityEngine.UI.Button button in t.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                        {
                            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                            if (label != null)
                            {
                                labels.Add(label);
                            }
                        }
                    }
                }
            }

            Assert.GreaterOrEqual(labels.Count, 2, "the hill panel has its Defend and Campaign buttons");
            foreach (TMP_Text label in labels)
            {
                Assert.IsFalse(label.enableAutoSizing, label.transform.parent.name + ": a fixed size");
                Assert.AreEqual(labels[0].fontSize, label.fontSize, 0.001f, label.transform.parent.name + ": the same text size as the other button");
            }
        }

        // ---- 3. Hills on their road ends ----

        /// <summary>How far a hill may sit from its road end: along the road (hills at the map's edge sit half a cell in) and across it.</summary>
        private const float AlongRoad = 0.5f;
        private const float AcrossRoad = 0.05f;

        private static IEnumerable<string> GameplayScenes()
        {
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && scene.path.EndsWith("_Gameplay.unity"))
                {
                    yield return scene.path;
                }
            }
        }

        [Test]
        public void EveryGameplayScene_HasItsHillsOnTheRoadEnds([ValueSource(nameof(GameplayScenes))] string path)
        {
            Scene scene = Open(path);
            EnemyPath road = null;
            FriendlyHillView friendly = null;
            EnemyHillView enemy = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                road = road != null ? road : root.GetComponentInChildren<EnemyPath>(true);
                friendly = friendly != null ? friendly : root.GetComponentInChildren<FriendlyHillView>(true);
                enemy = enemy != null ? enemy : root.GetComponentInChildren<EnemyHillView>(true);
            }

            Assert.IsNotNull(road, path + " has a road");
            Assert.IsNotNull(friendly, path + " has the player's hill");
            Assert.IsNotNull(enemy, path + " has the enemy hill");
            SpriteRenderer friendlyHill = RendererOf(friendly);
            SpriteRenderer enemyHill = RendererOf(enemy);
            Assert.IsNotNull(friendlyHill, path + ": the player's hill has a renderer");
            Assert.IsNotNull(enemyHill, path + ": the enemy hill has a renderer");

            if (road.transform.childCount < 2)
            {
                // The shared battle scene: BattlefieldLoader moves the Queen and the enemy hill onto the field's
                // road ends when the fight loads, so the hill must ride exactly on the Queen.
                var queen = friendly.GetComponentInParent<HoldTheHill.Features.GameFlow.Queen>(true);
                Assert.IsNotNull(queen, path + ": the hill belongs to the Queen the loader moves");
                Vector3 offset = friendlyHill.transform.position - queen.transform.position;
                Assert.AreEqual(0f, offset.x, 0.001f, path + ": the hill is centred on the Queen (x)");
                Assert.AreEqual(0f, offset.y, 0.001f, path + ": the hill is centred on the Queen (y)");
                return;
            }

            Vector3 first = road.transform.GetChild(0).position;
            Vector3 second = road.transform.GetChild(1).position;
            Vector3 last = road.transform.GetChild(road.transform.childCount - 1).position;
            Vector3 beforeLast = road.transform.GetChild(road.transform.childCount - 2).position;
            AssertOnRoadEnd(enemyHill.transform.position, first, second - first, path + ": the enemy hill");
            AssertOnRoadEnd(friendlyHill.transform.position, last, beforeLast - last, path + ": the player's hill");
        }

        private static void AssertOnRoadEnd(Vector3 hill, Vector3 end, Vector3 roadDirection, string what)
        {
            Vector2 along = ((Vector2)roadDirection).normalized;
            Vector2 offset = (Vector2)(hill - end);
            float alongRoad = Vector2.Dot(offset, along);
            float acrossRoad = Mathf.Abs(offset.x * along.y - offset.y * along.x);
            Assert.That(alongRoad, Is.InRange(-0.001f, AlongRoad + 0.001f), $"{what} sits on the last stretch of road (it is {alongRoad} along it from the end)");
            Assert.LessOrEqual(acrossRoad, AcrossRoad, $"{what} is centred on the road ({acrossRoad} off its middle)");
        }

        private static SpriteRenderer RendererOf(Object view)
        {
            return new SerializedObject(view).FindProperty("_renderer").objectReferenceValue as SpriteRenderer;
        }

        [Test]
        public void EveryBattlefield_PutsItsHillsOnItsRoadEnds()
        {
            string[] guids = AssetDatabase.FindAssets("t:BattlefieldData");
            Assert.Greater(guids.Length, 0);
            foreach (string guid in guids)
            {
                var field = AssetDatabase.LoadAssetAtPath<BattlefieldData>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.GreaterOrEqual(field.Waypoints.Count, 2, field.name);
                Assert.AreEqual(field.Waypoints[0], field.Spawn, field.name + ": the enemy hill goes on the road's first point");
                Assert.AreEqual(field.Waypoints[field.Waypoints.Count - 1], field.Hill, field.name + ": the player's hill goes on the road's last point");
            }
        }

        // A hill's pivot is where the road meets it (its gate), so a hill on a road end has the road at its door.
        [Test]
        public void HillSprites_PivotOnTheirGate()
        {
            foreach (KeyValuePair<string, float> row in HillArt.RoadPivotPixels)
            {
                string path = "Assets/_Game/Features/Levels/Art/Hills/" + row.Key + ".png";
                Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
                int sprites = 0;
                foreach (Object asset in all)
                {
                    if (asset is Sprite sprite)
                    {
                        sprites++;
                        Assert.AreEqual(sprite.rect.width / 2f, sprite.pivot.x, 0.01f, sprite.name + ": centred across");
                        Assert.AreEqual(row.Value, sprite.pivot.y, 0.01f, sprite.name + ": the pivot is at the gate's height");
                    }
                }

                Assert.Greater(sprites, 0, path + " has sprites");
            }
        }
    }
}
