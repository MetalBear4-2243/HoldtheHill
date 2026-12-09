using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Home;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.UI;
using Nilly.GameUiKit.UGui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WaveSpec = HoldTheHill.EditorTools.AlphaCoreLoopBuilder.WaveSpec;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Alpha step 3, home and levels. The <c>Home</c> scene is the nest home screen, built by
    /// <see cref="NestHomeBuilder"/> (levels are picked in its Map Room). The levels
    /// <c>L00_TutorialHill</c> and <c>L01_Meadow</c>: each a <c>_Terrain</c> + <c>_Gameplay</c> pair
    /// copied from Hill01 the first time, given its own route, camera colour and wave list, then
    /// wired by the step 1 and step 2 builders. Adds every new scene to the Build Settings list.
    /// </summary>
    /// <remarks>
    /// Safe to run again: scenes and assets that exist are kept (so hand edits to a route or a wave
    /// list survive), and only references are refreshed. A level's route and colour are written
    /// once, when its gameplay scene is first copied.
    /// </remarks>
    internal static class AlphaHomeAndLevelsBuilder
    {
        private const string ScenesFolder = "Assets/_Game/Scenes";
        private const string LevelsFolder = ScenesFolder + "/Levels";
        private const string HomeScenePath = ScenesFolder + "/Home.unity";
        private const string BootstrapScenePath = ScenesFolder + "/Bootstrap.unity";
        private const string TemplateTerrainPath = LevelsFolder + "/Hill01/Hill01_Terrain.unity";
        private const string TemplateGameplayPath = LevelsFolder + "/Hill01/Hill01_Gameplay.unity";
        private const string WaveDataFolder = "Assets/_Game/Features/Enemies/Data";

        private const string HomeSceneName = "Home";

        /// <summary>What differs between the placeholder levels: the route, the ground colour, the waves.</summary>
        private sealed class LevelSpec
        {
            public Vector2Int[] Route;
            public Color CameraBackground;
            public WaveSpec[] Waves;
        }

        // Grid cells, cell size 1; the map is cells x -10..9 and y -5..4 (TowerPlacer.MapCells), world
        // x and y in [-10, 10] and [-5, 5]. LevelCameraFit sizes the camera to show all of it, the Queen
        // at x 9.5 included, with room above and below for the HUD and on the right for the shop list.
        private static readonly Dictionary<string, LevelSpec> Specs = new Dictionary<string, LevelSpec>
        {
            ["L00_TutorialHill"] = new LevelSpec
            {
                Route = new[] { new Vector2Int(-10, 0), new Vector2Int(0, 0), new Vector2Int(0, -3), new Vector2Int(9, -3) },
                CameraBackground = new Color(0.36f, 0.55f, 0.32f),
                Waves = new[]
                {
                    new WaveSpec(4, 1.4f), new WaveSpec(6, 1.2f), new WaveSpec(8, 1.0f),
                    new WaveSpec(10, 0.9f), new WaveSpec(12, 0.8f),
                },
            },
            ["L01_Meadow"] = new LevelSpec
            {
                Route = new[]
                {
                    new Vector2Int(-10, 3), new Vector2Int(-6, 3), new Vector2Int(-6, -3), new Vector2Int(-1, -3),
                    new Vector2Int(-1, 3), new Vector2Int(4, 3), new Vector2Int(4, -3), new Vector2Int(9, -3),
                },
                CameraBackground = new Color(0.56f, 0.66f, 0.3f),
                Waves = new[]
                {
                    new WaveSpec(5, 1.2f), new WaveSpec(7, 1.1f), new WaveSpec(9, 1.0f), new WaveSpec(11, 0.9f),
                    new WaveSpec(13, 0.8f), new WaveSpec(15, 0.7f), new WaveSpec(17, 0.65f), new WaveSpec(19, 0.6f),
                    new WaveSpec(21, 0.55f), new WaveSpec(24, 0.5f),
                },
            },
        };

        [MenuItem("Tools/Hold the Hill/Alpha/Build Home and Levels (all)")]
        private static void BuildAll()
        {
            if (!BuilderFreeze.Allow(nameof(AlphaHomeAndLevelsBuilder)))
            {
                return;
            }

            EnsureCoreLoopAssets();
            foreach (LevelInfo level in LevelCatalogue.All)
            {
                // Boot Camp B2 to B4 are on the level list too, but BootCampBuilder makes them.
                if (Specs.ContainsKey(level.Id))
                {
                    BuildLevel(level);
                }
            }
            BuildHome();
            AssetDatabase.SaveAssets();
            Debug.Log("Alpha home and levels built: open Bootstrap and press Play. Play > Home opens on the nest; the Map Room picks a hill. Esc > Home comes back to the nest.");
        }

        [MenuItem("Tools/Hold the Hill/Alpha/Build Home Screen")]
        private static void BuildHomeMenu()
        {
            if (!BuilderFreeze.Allow(nameof(AlphaHomeAndLevelsBuilder)))
            {
                return;
            }

            BuildHome();
            AssetDatabase.SaveAssets();
            Debug.Log("Home screen built: the nest home (the same scene as Tools > Hold the Hill > Build Nest Home, which only writes Home and Bootstrap; this one also updates Build Settings).");
        }

        [MenuItem("Tools/Hold the Hill/Alpha/Build Level L00_TutorialHill")]
        private static void BuildTutorialHill()
        {
            if (!BuilderFreeze.Allow(nameof(AlphaHomeAndLevelsBuilder)))
            {
                return;
            }

            BuildLevelMenu("L00_TutorialHill");
        }

        [MenuItem("Tools/Hold the Hill/Alpha/Build Level L01_Meadow")]
        private static void BuildMeadow()
        {
            if (!BuilderFreeze.Allow(nameof(AlphaHomeAndLevelsBuilder)))
            {
                return;
            }

            BuildLevelMenu("L01_Meadow");
        }

        /// <summary>Entry point for a batch run: <c>-executeMethod HoldTheHill.EditorTools.AlphaHomeAndLevelsBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(AlphaHomeAndLevelsBuilder)))
            {
                return;
            }

            BuildAll();
        }

        private static void BuildLevelMenu(string levelId)
        {
            if (!LevelCatalogue.TryFind(levelId, out LevelInfo level))
            {
                Debug.LogError($"'{levelId}' is not in the LevelCatalogue.");
                return;
            }

            EnsureCoreLoopAssets();
            BuildLevel(level);
            AssetDatabase.SaveAssets();
        }

        // The levels are copies of Hill01 and their waves use the basic enemy, so step 1 must have run.
        private static void EnsureCoreLoopAssets()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(AlphaCoreLoopBuilder.EnemyPrefabPath) == null)
            {
                Debug.Log("The core loop assets are missing; building Hill01 first.");
                AlphaCoreLoopBuilder.BuildFromCommandLine();
                AlphaRunFrameBuilder.BuildFromCommandLine();
            }
        }

        // ---- Levels ---------------------------------------------------------------------------

        private static void BuildLevel(LevelInfo level)
        {
            if (!Specs.TryGetValue(level.Id, out LevelSpec spec))
            {
                Debug.LogError($"No placeholder route and waves are written down for '{level.Id}'.");
                return;
            }

            string folder = $"{LevelsFolder}/{level.Id}";
            AlphaCoreLoopBuilder.EnsureFolder(folder);
            string terrainPath = $"{folder}/{LevelScenes.Terrain(level.Id)}.unity";
            string gameplayPath = $"{folder}/{LevelScenes.Gameplay(level.Id)}.unity";
            string wavesPath = $"{WaveDataFolder}/{level.Id}_Waves.asset";

            CopySceneIfMissing(TemplateTerrainPath, terrainPath);
            bool freshGameplay = CopySceneIfMissing(TemplateGameplayPath, gameplayPath);

            var enemy = AssetDatabase.LoadAssetAtPath<GameObject>(AlphaCoreLoopBuilder.EnemyPrefabPath);
            AlphaCoreLoopBuilder.EnsureWaves(wavesPath, level.Id, enemy, spec.Waves);

            if (freshGameplay)
            {
                ShapeNewLevel(gameplayPath, spec);
            }

            AlphaCoreLoopBuilder.WireGameplayScene(gameplayPath, wavesPath);
            AlphaRunFrameBuilder.WireLevelGameplay(gameplayPath);
            EnsureInBuildSettings(terrainPath, gameplayPath);
            Debug.Log($"Level {level.Id} ({level.Title}) built: {LevelScenes.Terrain(level.Id)} + {LevelScenes.Gameplay(level.Id)}, {spec.Waves.Length} waves.");
        }

        // True when the copy was made now, so the caller knows the scene still looks like Hill01.
        private static bool CopySceneIfMissing(string templatePath, string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null)
            {
                return false;
            }

            if (!AssetDatabase.CopyAsset(templatePath, scenePath))
            {
                Debug.LogError($"Could not copy {templatePath} to {scenePath}.");
                return false;
            }

            Debug.Log($"Made {scenePath} from {templatePath}.");
            return true;
        }

        // A level that was just copied from Hill01 gets its own route, Queen spot and ground colour.
        private static void ShapeNewLevel(string gameplayPath, LevelSpec spec)
        {
            Scene scene = EditorSceneManager.OpenScene(gameplayPath, OpenSceneMode.Single);

            EnemyPath path = AlphaRunFrameBuilder.FindInScene<EnemyPath>(scene);
            if (path == null)
            {
                path = HoldTheHillMenu.CreateExamplePathObject().GetComponent<EnemyPath>();
            }
            HoldTheHillMenu.SetRoute(path.transform, spec.Route);

            Queen queen = AlphaRunFrameBuilder.FindInScene<Queen>(scene);
            if (queen != null && path.transform.childCount > 0)
            {
                queen.transform.position = path.transform.GetChild(path.transform.childCount - 1).position;
            }

            Camera camera = AlphaRunFrameBuilder.FindInScene<Camera>(scene);
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = spec.CameraBackground;
                AlphaPlaytestToolsBuilder.EnsureCameraFit(camera);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ---- Home -----------------------------------------------------------------------------

        // The Home scene is the nest home screen, built by NestHomeBuilder (camera, nest, kit UI). The old
        // title page and level select are gone; NestHomeBuilder removes them from an older Home.unity.
        internal static void BuildHome()
        {
            NestHomeBuilder.Build();

            // The kingdom page over the nest (opened from the Queen's Chamber) and its HUD pieces, once the
            // kingdom data exists (Tools > Hold the Hill > Kingdoms).
            bool kingdoms = AssetDatabase.LoadAssetAtPath<Features.Kingdoms.KingdomRoster>(KingdomDataBuilder.RosterPath) != null;
            if (kingdoms)
            {
                KingdomSelectBuilder.WireHome();
            }

            WireBootstrap();
            AlphaRunFrameBuilder.WireUiSceneFile();
            if (kingdoms)
            {
                KingdomSelectBuilder.WireUiScene();
            }

            EnsureInBuildSettings(HomeScenePath);
            ReportHomeAfterReload();
        }

        // The loader in Bootstrap learns the home scene's name; its old default-level list is gone.
        private static void WireBootstrap()
        {
            Scene scene = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
            SceneLoader loader = AlphaRunFrameBuilder.FindInScene<SceneLoader>(scene);
            if (loader == null)
            {
                Debug.LogError("Bootstrap has no SceneLoader.");
                return;
            }

            var so = new SerializedObject(loader);
            so.FindProperty("_homeScene").stringValue = HomeSceneName;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // The nest home's settings objects live in Bootstrap too.
            NestHomeBuilder.WireBootstrap();
        }

        // ---- Build Settings -------------------------------------------------------------------

        // Scenes load by name only when they are on the Build Settings list, in the Editor too.
        // This writes ProjectSettings/EditorBuildSettings.asset; commit that file only with a yes.
        private static void EnsureInBuildSettings(params string[] scenePaths)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool changed = false;
            foreach (string path in scenePaths)
            {
                if (scenes.Exists(s => s.path == path))
                {
                    continue;
                }
                scenes.Add(new EditorBuildSettingsScene(path, true));
                changed = true;
                Debug.Log($"Added {path} to the Build Settings scene list.");
            }

            if (changed)
            {
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        // ---- Report ---------------------------------------------------------------------------

        private static int CountHotspots(Scene scene)
        {
            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                count += root.GetComponentsInChildren<NestRoomHotspot>(true).Length;
            }
            return count;
        }

        private static void ReportHomeAfterReload()
        {
            Scene home = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
            Camera camera = AlphaRunFrameBuilder.FindInScene<Camera>(home);
            Debug.Log($"Home: camera {(camera != null ? $"at z = {camera.transform.position.z}" : "MISSING")}, "
                      + $"kit canvas {(AlphaRunFrameBuilder.FindInScene<UiScreenHost>(home) != null ? "present" : "MISSING")}, "
                      + $"{CountHotspots(home)} nest room hotspots");

            Scene bootstrap = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
            SceneLoader loader = AlphaRunFrameBuilder.FindInScene<SceneLoader>(bootstrap);
            Debug.Log($"Bootstrap SceneLoader: home scene = {(loader != null ? new SerializedObject(loader).FindProperty("_homeScene").stringValue : "MISSING")}");

            var listed = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                listed.Add(System.IO.Path.GetFileNameWithoutExtension(scene.path) + (scene.enabled ? "" : " (disabled)"));
            }
            Debug.Log($"Build Settings scenes: {string.Join(", ", listed)}");
        }
    }
}
