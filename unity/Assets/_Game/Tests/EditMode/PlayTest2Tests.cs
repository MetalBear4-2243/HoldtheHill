using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The two faults of play-test round 2 (2026-12-10), pinned: every hill's gate side faces its road (the
    /// siege camp at the road's start is mirrored for that), and the plain mound's door is on its road side,
    /// on the road line, not at its front foot.
    /// </summary>
    public class PlayTest2Tests
    {
        private const string PlainHillPath = "Assets/_Game/Features/Levels/Art/Hills/plain_hill.png";

        private SceneSetup[] _setup;
        private readonly List<Scene> _opened = new List<Scene>();

        [SetUp]
        public void SetUp()
        {
            _setup = EditorSceneManager.GetSceneManagerSetup();
        }

        [TearDown]
        public void TearDown()
        {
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

        // ---- 1. Gates face the road ----

        [Test]
        public void TheFacingRule_MirrorsAGateForARoadOnItsRight_AndAMouthForARoadOnItsLeft()
        {
            Assert.IsFalse(HillArt.GateNeedsMirror(Vector2.left), "gates are drawn on the left");
            Assert.IsTrue(HillArt.GateNeedsMirror(Vector2.right));
            Assert.IsFalse(HillArt.GateNeedsMirror(Vector2.up), "a road straight up keeps the drawn side");
            Assert.IsFalse(HillArt.GateNeedsMirror(Vector2.zero));
            Assert.IsFalse(HillArt.MouthNeedsMirror(Vector2.right), "the enemy hill's mouth is drawn on the right");
            Assert.IsTrue(HillArt.MouthNeedsMirror(Vector2.left));
            Assert.IsFalse(HillArt.MouthNeedsMirror(Vector2.down));
        }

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

        // The player's hill at the road's end shows its gate to the road, and the enemy hill at the road's start
        // its mouth: each picture is mirrored exactly when the rule says so.
        [Test]
        public void EveryGameplayScene_TurnsItsHillsToTheRoad([ValueSource(nameof(GameplayScenes))] string path)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            _opened.Add(scene);
            EnemyPath road = null;
            FriendlyHillView friendly = null;
            EnemyHillView enemy = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                road = road != null ? road : root.GetComponentInChildren<EnemyPath>(true);
                friendly = friendly != null ? friendly : root.GetComponentInChildren<FriendlyHillView>(true);
                enemy = enemy != null ? enemy : root.GetComponentInChildren<EnemyHillView>(true);
            }

            Assert.IsNotNull(road, path);
            SpriteRenderer hill = RendererOf(friendly);
            SpriteRenderer burrow = RendererOf(enemy);
            Assert.IsNotNull(hill, path);
            Assert.IsNotNull(burrow, path);
            Assert.IsFalse(hill.flipY || burrow.flipY, path + ": no hill is upside down");

            int points = road.transform.childCount;
            if (points < 2)
            {
                // The shared battle scene: its roads come from the battlefields (the next test). The scene itself
                // keeps both pictures as drawn; a siege mirrors the camp when the fight starts.
                Assert.IsFalse(hill.flipX, path + ": the hill is saved as drawn");
                Assert.IsFalse(burrow.flipX, path + ": the enemy hill is saved as drawn");
                return;
            }

            Vector2 first = road.transform.GetChild(0).position;
            Vector2 second = road.transform.GetChild(1).position;
            Vector2 last = road.transform.GetChild(points - 1).position;
            Vector2 beforeLast = road.transform.GetChild(points - 2).position;
            Assert.Greater(Mathf.Abs((beforeLast - last).x), 0.5f, path + ": the road reaches the hill from a side, where a gate can face it");
            Assert.Greater(Mathf.Abs((second - first).x), 0.5f, path + ": the road leaves the enemy hill to a side, where its mouth can face it");
            Assert.AreEqual(HillArt.GateNeedsMirror(beforeLast - last), hill.flipX, path + ": the hill's gate side faces the road");
            Assert.AreEqual(HillArt.MouthNeedsMirror(second - first), burrow.flipX, path + ": the enemy hill's mouth faces the road");
        }

        // Every battlefield of the shared battle scene, for a defence (enemy hill at the start, the player's hill at
        // the end, both as drawn) and for a siege (the player's camp at the start, mirrored; the rival hill at the end).
        [Test]
        public void EveryBattlefield_HasItsHillsFacingTheRoad_InADefenceAndInASiege()
        {
            string[] guids = AssetDatabase.FindAssets("t:BattlefieldData");
            Assert.Greater(guids.Length, 0);
            foreach (string guid in guids)
            {
                var field = AssetDatabase.LoadAssetAtPath<BattlefieldData>(AssetDatabase.GUIDToAssetPath(guid));
                int n = field.Waypoints.Count;
                Assert.GreaterOrEqual(n, 2, field.name);
                Vector2 fromStart = field.Waypoints[1] - field.Waypoints[0];
                Vector2 fromEnd = field.Waypoints[n - 2] - field.Waypoints[n - 1];
                Assert.Greater(Mathf.Abs(fromStart.x), 0.5f, field.name + ": the road leaves its start to a side");
                Assert.Greater(Mathf.Abs(fromEnd.x), 0.5f, field.name + ": the road reaches its end from a side");

                // The scene's two pictures are saved unmirrored (the test above), so the drawn sides must suit.
                Assert.IsFalse(HillArt.MouthNeedsMirror(fromStart), field.name + ": the enemy hill's drawn mouth faces the road");
                Assert.IsFalse(HillArt.GateNeedsMirror(fromEnd), field.name + ": the hill at the road's end (yours, or a rival's in a siege) shows its drawn gate to the road");
                // The siege camp: SiegeDirector mirrors it by this same rule (SiegePlayTests checks the live camp).
                Assert.IsTrue(HillArt.GateNeedsMirror(fromStart), field.name + ": the siege camp at the start must be mirrored for its gate to face the road");
            }
        }

        [Test]
        public void TheSiege_MirrorsTheCampByTheRule()
        {
            string text = File.ReadAllText("Assets/_Game/Features/Siege/Scripts/SiegeDirector.cs");
            StringAssert.Contains("_camp.flipX = HillArt.GateNeedsMirror(", text, "the camp takes its side from the road");
        }

        private static SpriteRenderer RendererOf(Object view)
        {
            Assert.IsNotNull(view);
            return new SerializedObject(view).FindProperty("_renderer").objectReferenceValue as SpriteRenderer;
        }

        // ---- 2. The plain mound's door ----

        // The door is a block of black about 14 x 17 px. Counted in a window of the frame, in pixels from the
        // frame's left and bottom.
        private static int Dark(Color32[] sheet, int sheetWidth, Rect frame, int x0, int x1, int y0, int y1)
        {
            int count = 0;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Color32 c = sheet[((int)frame.y + y) * sheetWidth + (int)frame.x + x];
                    if (c.a > 200 && c.r + c.g + c.b < 60)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        [Test]
        public void PlainMound_HasItsDoorOnTheRoadSide_OnTheRoadLine_InEveryFrame()
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(PlainHillPath)));
                Color32[] sheet = texture.GetPixels32();
                int width = texture.width;
                float road = HillArt.RoadPivotPixels["plain_hill"];
                int standing = 0;
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(PlainHillPath))
                {
                    if (!(asset is Sprite sprite))
                    {
                        continue;
                    }

                    Rect frame = sprite.rect;
                    Assert.AreEqual(road, sprite.pivot.y, 0.01f, sprite.name + ": pivots on the road line");

                    // Where the door used to be: the mound's front foot, 11 to 30 px up, well below the road line.
                    int front = Dark(sheet, width, frame, 27, 42, 12, 29);
                    Assert.Less(front, 40, sprite.name + ": no door at the mound's front foot (" + front + " black pixels there)");

                    // The whole mound (not the first build frames, the fall or the ruin, where it is lower than
                    // the road line): the door is on the left flank, its middle on the road line.
                    bool whole = sprite.name.Contains(" idle ") || sprite.name.Contains(" hurt") || sprite.name.Contains(" damaged ") || sprite.name.Contains(" critical ");
                    if (!whole)
                    {
                        continue;
                    }

                    standing++;
                    int r = Mathf.RoundToInt(road);
                    int side = Dark(sheet, width, frame, 4, 26, r - 10, r + 10);
                    Assert.Greater(side, 120, sprite.name + ": the door is on the left flank at the road line (" + side + " black pixels there)");
                    int above = Dark(sheet, width, frame, 4, 26, r + 1, r + 10);
                    int below = Dark(sheet, width, frame, 4, 26, r - 10, r - 1);
                    Assert.Greater(above, 30, sprite.name + ": the door reaches above the road line");
                    Assert.Greater(below, 30, sprite.name + ": the door reaches below the road line");
                }

                Assert.GreaterOrEqual(standing, 4 + 3 + 4 + 4 + 3 + 3, "the idle, hurt, damaged and critical rows were all checked");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
