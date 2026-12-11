using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using HoldTheHill.Core;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.Towers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Battlefields (2026-12-08, DESIGN section 4): one shared battle scene pair, <c>L10_Field</c>, that
    /// plays any <see cref="BattlefieldData"/>. This builder
    /// 1. copies the ground pictures and their <c>_MapArt.json</c> from the art folder into the project
    ///    (skipped when the folder is not there; the copies already in the project are then used),
    /// 2. writes one BattlefieldData asset per JSON and the BattlefieldSet,
    /// 3. makes the scene pair from the Meadow pair if it is missing, takes the Meadow picture and
    ///    hazard schedule out, and adds the Battlefield object (loader, ground, enemy ant hill),
    /// 4. puts the pair on the Build Settings scene list.
    /// Safe to run again: after new art lands, run it again and the pictures and roads are replaced.
    /// The JSON is the source of truth for the road; do not edit the assets by hand.
    /// </summary>
    /// <remarks>
    /// Art source: <c>B:\Projects\GameDev\Source\2D\hold-the-hill-beta-build-art\export\fields</c>
    /// (fields.py there, Cartridge 64, 64 px per unit, 1280 x 640). Another folder can be given to a
    /// batch run with <c>-battlefieldArt &lt;folder&gt;</c>.
    /// </remarks>
    internal static class BattlefieldBuilder
    {
        public const string DefaultArtSource = @"B:\Projects\GameDev\Source\2D\hold-the-hill-beta-build-art\export\fields";
        public const string ArtFolder = "Assets/_Game/Features/Levels/Art/Fields";
        public const string DataFolder = "Assets/_Game/Features/Levels/Data";
        public const string FieldsFolder = DataFolder + "/Fields";
        public const string SetPath = DataFolder + "/BattlefieldSet.asset";
        public const string DefaultFieldId = "Garden_A";

        private const string ArtSuffix = "_MapArt";
        private const string LevelsFolder = "Assets/_Game/Scenes/Levels";
        private const string TemplateId = "L01_Meadow";
        private const string MapArtObjectName = "Map Art";
        private const string BattlefieldObjectName = "Battlefield";
        private const string GroundObjectName = "Ground";
        private const string EnemyHillObjectName = "Enemy Ant Hill";
        private const int GroundSortingOrder = -100;
        private const int EnemyHillSortingOrder = 3; // just under the Queen (4)

        // Regions in the order the set lists them; a region not named here goes last.
        private static readonly string[] RegionOrder = { "garden", "swamp", "dunes", "moon" };

        [Serializable]
        private class ArtInfo
        {
            public string id;
            public string region;
            public float pixelsPerUnit;
            public float[] worldRect;
            public float[] waypointsFlat;
        }

        [MenuItem("Tools/Hold the Hill/Battlefields/Build Battlefields (L10_Field)")]
        private static void BuildMenu()
        {
            if (!BuilderFreeze.Allow(nameof(BattlefieldBuilder)))
            {
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Build(DefaultArtSource);
            }
        }

        /// <summary>Entry point for a batch run: <c>-executeMethod HoldTheHill.EditorTools.BattlefieldBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(BattlefieldBuilder)))
            {
                return;
            }

            string source = DefaultArtSource;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-battlefieldArt")
                {
                    source = args[i + 1];
                }
            }

            Build(source);
        }

        private static void Build(string artSource)
        {
            int copied = CopyArt(artSource);
            List<string> ids = WriteData();
            if (ids.Count == 0)
            {
                Debug.LogError($"Battlefields: no *{ArtSuffix}.json in {ArtFolder}, so nothing was built.");
                return;
            }

            string folder = $"{LevelsFolder}/{LevelCatalogue.FieldLevelId}";
            string terrainPath = $"{folder}/{LevelScenes.Terrain(LevelCatalogue.FieldLevelId)}.unity";
            string gameplayPath = $"{folder}/{LevelScenes.Gameplay(LevelCatalogue.FieldLevelId)}.unity";
            AlphaCoreLoopBuilder.EnsureFolder(folder);
            CopySceneIfMissing($"{LevelsFolder}/{TemplateId}/{LevelScenes.Terrain(TemplateId)}.unity", terrainPath);
            CopySceneIfMissing($"{LevelsFolder}/{TemplateId}/{LevelScenes.Gameplay(TemplateId)}.unity", gameplayPath);

            StripTerrain(terrainPath);
            string wiring = WireGameplay(gameplayPath);
            EnsureInBuildSettings(terrainPath, gameplayPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Battlefields built: {ids.Count} ({string.Join(", ", ids)}), {copied} files copied from the art folder; {wiring}");
        }

        // ---- Art ------------------------------------------------------------------------------

        // Copies every <Id>_MapArt.png and .json whose bytes differ. Returns how many files were written.
        private static int CopyArt(string source)
        {
            if (string.IsNullOrEmpty(source) || !Directory.Exists(source))
            {
                Debug.LogWarning($"Battlefields: art folder '{source}' not found; using the pictures already in {ArtFolder}.");
                return 0;
            }

            AlphaCoreLoopBuilder.EnsureFolder(ArtFolder);
            int copied = 0;
            foreach (string file in Directory.GetFiles(source))
            {
                string name = Path.GetFileName(file);
                string stem = Path.GetFileNameWithoutExtension(file);
                string extension = Path.GetExtension(file).ToLowerInvariant();
                if (!stem.EndsWith(ArtSuffix, StringComparison.Ordinal) || (extension != ".png" && extension != ".json"))
                {
                    continue;
                }

                string target = Path.Combine(ArtFolder, name);
                byte[] bytes = File.ReadAllBytes(file);
                if (File.Exists(target) && AreSame(bytes, File.ReadAllBytes(target)))
                {
                    continue;
                }

                File.WriteAllBytes(target, bytes);
                copied++;
            }

            if (copied > 0)
            {
                AssetDatabase.Refresh();
            }

            return copied;
        }

        private static bool AreSame(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static Sprite ImportSprite(string path, float pixelsPerUnit)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return null;
            }

            // Pixel art (UNITY_RULES 24): point filter, no compression, no mipmaps.
            bool changed = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit)
                || importer.filterMode != FilterMode.Point
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.mipmapEnabled
                || importer.maxTextureSize < 2048;
            if (changed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---- Data -----------------------------------------------------------------------------

        // One BattlefieldData per JSON in the project's art folder, then the set. Returns the ids in set order.
        private static List<string> WriteData()
        {
            var ids = new List<string>();
            if (!AssetDatabase.IsValidFolder(ArtFolder))
            {
                return ids;
            }

            AlphaCoreLoopBuilder.EnsureFolder(FieldsFolder);
            var fields = new List<BattlefieldData>();
            foreach (string guid in AssetDatabase.FindAssets("t:TextAsset", new[] { ArtFolder }))
            {
                string jsonPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileNameWithoutExtension(jsonPath).EndsWith(ArtSuffix, StringComparison.Ordinal))
                {
                    continue;
                }

                BattlefieldData field = WriteField(jsonPath);
                if (field != null)
                {
                    fields.Add(field);
                }
            }

            fields.Sort((a, b) =>
            {
                int byRegion = RegionRank(a.RegionId).CompareTo(RegionRank(b.RegionId));
                return byRegion != 0 ? byRegion : string.CompareOrdinal(a.Id, b.Id);
            });

            var set = AssetDatabase.LoadAssetAtPath<BattlefieldSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<BattlefieldSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }

            set.Fields = fields;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();

            foreach (BattlefieldData field in fields)
            {
                ids.Add(field.Id);
            }

            return ids;
        }

        private static int RegionRank(string regionId)
        {
            int rank = Array.IndexOf(RegionOrder, regionId);
            return rank < 0 ? RegionOrder.Length : rank;
        }

        private static BattlefieldData WriteField(string jsonPath)
        {
            string text = File.ReadAllText(jsonPath);
            ArtInfo info = JsonUtility.FromJson<ArtInfo>(text);
            if (info == null || string.IsNullOrEmpty(info.id) || info.waypointsFlat == null || info.waypointsFlat.Length < 4
                || info.worldRect == null || info.worldRect.Length != 4)
            {
                Debug.LogError($"Battlefields: {jsonPath} needs id, worldRect and at least two waypoints in waypointsFlat.");
                return null;
            }

            string pngPath = jsonPath.Substring(0, jsonPath.Length - ".json".Length) + ".png";
            Sprite sprite = ImportSprite(pngPath, info.pixelsPerUnit > 0f ? info.pixelsPerUnit : 64f);
            if (sprite == null)
            {
                Debug.LogWarning($"Battlefields: {info.id} has no picture at {pngPath}; it will show the plain ground and road.");
            }

            string assetPath = $"{FieldsFolder}/{info.id}.asset";
            var field = AssetDatabase.LoadAssetAtPath<BattlefieldData>(assetPath);
            if (field == null)
            {
                field = ScriptableObject.CreateInstance<BattlefieldData>();
                AssetDatabase.CreateAsset(field, assetPath);
            }

            field.Id = info.id;
            field.RegionId = info.region;
            field.MapArt = sprite;
            field.WorldRect = new Rect(info.worldRect[0], info.worldRect[1], info.worldRect[2], info.worldRect[3]);
            field.BuildArea = new RectInt(Mathf.RoundToInt(info.worldRect[0]), Mathf.RoundToInt(info.worldRect[1]),
                Mathf.RoundToInt(info.worldRect[2]), Mathf.RoundToInt(info.worldRect[3]));
            if (!field.BuildArea.Equals(TowerPlacer.MapCells))
            {
                Debug.LogWarning($"Battlefields: {info.id} covers {field.BuildArea}, but the Tower Placer builds on {TowerPlacer.MapCells}.");
            }

            field.Waypoints = new List<Vector2>();
            for (int i = 0; i + 1 < info.waypointsFlat.Length; i += 2)
            {
                field.Waypoints.Add(new Vector2(info.waypointsFlat[i], info.waypointsFlat[i + 1]));
            }

            field.HazardSpots = Pairs(text, "hazardSpots", 0);
            field.NoBuildCells = new List<Vector2Int>();
            foreach (Vector2 cell in Pairs(text, "noBuildCells", 0))
            {
                field.NoBuildCells.Add(new Vector2Int(Mathf.RoundToInt(cell.x), Mathf.RoundToInt(cell.y)));
            }

            // "footprintCells" comes twice: under "spawn", then under "hill".
            field.EnemyHillCentre = FootprintCentre(Pairs(text, "footprintCells", 0), field.Spawn);
            field.HillCentre = FootprintCentre(Pairs(text, "footprintCells", 1), field.Hill);
            field.GroundTint = GroundTint(info.region);
            EditorUtility.SetDirty(field);
            return field;
        }

        // The cells are lower-left corners, so the block's centre is the mean corner plus half a cell.
        private static Vector2 FootprintCentre(List<Vector2> cells, Vector2 fallback)
        {
            if (cells.Count == 0)
            {
                return fallback;
            }

            Vector2 sum = Vector2.zero;
            foreach (Vector2 cell in cells)
            {
                sum += cell;
            }

            return sum / cells.Count + new Vector2(0.5f, 0.5f);
        }

        private static Color GroundTint(string region)
        {
            switch (region)
            {
                case "swamp": return new Color(0.2f, 0.36f, 0.32f);
                case "dunes": return new Color(0.8f, 0.68f, 0.42f);
                case "moon": return new Color(0.4f, 0.42f, 0.52f);
                default: return new Color(0.25f, 0.55f, 0.25f);
            }
        }

        // Reads "key": [[x, y], [x, y], ...] (nested arrays, which JsonUtility cannot read). occurrence
        // picks the n-th time the key appears. A missing key gives an empty list.
        private static List<Vector2> Pairs(string json, string key, int occurrence)
        {
            var result = new List<Vector2>();
            int at = -1;
            for (int n = 0; n <= occurrence; n++)
            {
                at = json.IndexOf($"\"{key}\"", at + 1, StringComparison.Ordinal);
                if (at < 0)
                {
                    return result;
                }
            }

            int open = json.IndexOf('[', at);
            if (open < 0)
            {
                return result;
            }

            int depth = 0;
            int close = open;
            for (; close < json.Length; close++)
            {
                if (json[close] == '[')
                {
                    depth++;
                }
                else if (json[close] == ']' && --depth == 0)
                {
                    break;
                }
            }

            MatchCollection numbers = Regex.Matches(json.Substring(open, close - open), @"-?\d+(\.\d+)?([eE][-+]?\d+)?");
            for (int i = 0; i + 1 < numbers.Count; i += 2)
            {
                result.Add(new Vector2(
                    float.Parse(numbers[i].Value, CultureInfo.InvariantCulture),
                    float.Parse(numbers[i + 1].Value, CultureInfo.InvariantCulture)));
            }

            return result;
        }

        // ---- Scenes ---------------------------------------------------------------------------

        private static void CopySceneIfMissing(string templatePath, string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null)
            {
                return;
            }

            if (!AssetDatabase.CopyAsset(templatePath, scenePath))
            {
                Debug.LogError($"Battlefields: could not copy {templatePath} to {scenePath}.");
                return;
            }

            Debug.Log($"Battlefields: made {scenePath} from {templatePath}.");
        }

        // The Meadow picture goes; the ground picture now sits in the gameplay scene, under the loader.
        private static void StripTerrain(string terrainPath)
        {
            Scene scene = EditorSceneManager.OpenScene(terrainPath, OpenSceneMode.Single);
            bool changed = false;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == MapArtObjectName)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                    changed = true;
                }
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static string WireGameplay(string gameplayPath)
        {
            Scene scene = EditorSceneManager.OpenScene(gameplayPath, OpenSceneMode.Single);

            // Data assets are loaded only now: opening a scene unloads loose ScriptableObjects.
            var set = AssetDatabase.LoadAssetAtPath<BattlefieldSet>(SetPath);
            var defaultField = AssetDatabase.LoadAssetAtPath<BattlefieldData>($"{FieldsFolder}/{DefaultFieldId}.asset");
            if (defaultField == null && set != null && set.Fields.Count > 0)
            {
                defaultField = set.Fields[0];
            }

            EnemyPath path = AlphaRunFrameBuilder.FindInScene<EnemyPath>(scene);
            HazardScheduler hazards = AlphaRunFrameBuilder.FindInScene<HazardScheduler>(scene);
            Queen queen = AlphaRunFrameBuilder.FindInScene<Queen>(scene);
            if (path == null || hazards == null || queen == null)
            {
                Debug.LogError($"Battlefields: {gameplayPath} needs an Enemy Path, a Hazard Scheduler and a Queen.");
                return "the gameplay scene was NOT wired.";
            }

            // The loader gives the road and the hazards, so the copies from Meadow are switched off.
            var serializedPath = new SerializedObject(path);
            serializedPath.FindProperty("_drawRoad").boolValue = false;
            serializedPath.ApplyModifiedPropertiesWithoutUndo();
            var serializedHazards = new SerializedObject(hazards);
            serializedHazards.FindProperty("_schedule").objectReferenceValue = null;
            serializedHazards.ApplyModifiedPropertiesWithoutUndo();

            GameObject root = FindRoot(scene, BattlefieldObjectName);
            if (root == null)
            {
                root = new GameObject(BattlefieldObjectName);
                SceneManager.MoveGameObjectToScene(root, scene);
            }

            BattlefieldLoader loader = root.GetComponent<BattlefieldLoader>();
            if (loader == null)
            {
                loader = root.AddComponent<BattlefieldLoader>();
            }

            SpriteRenderer ground = EnsureChildRenderer(root.transform, GroundObjectName, GroundSortingOrder);
            SpriteRenderer enemyHill = EnsureChildRenderer(root.transform, EnemyHillObjectName, EnemyHillSortingOrder);

            // What the scene shows in the Editor before Play: the default battlefield.
            if (defaultField != null)
            {
                ground.sprite = defaultField.MapArt;
                ground.transform.position = new Vector3(defaultField.WorldRect.center.x, defaultField.WorldRect.center.y, 0f);
                enemyHill.transform.position = new Vector3(defaultField.Spawn.x, defaultField.Spawn.y, 0f);
                queen.transform.position = new Vector3(defaultField.Hill.x, defaultField.Hill.y, queen.transform.position.z);
                path.SetWaypoints(defaultField.Waypoints);
            }

            var serialized = new SerializedObject(loader);
            serialized.FindProperty("_path").objectReferenceValue = path;
            serialized.FindProperty("_hazards").objectReferenceValue = hazards;
            serialized.FindProperty("_queen").objectReferenceValue = queen.transform;
            serialized.FindProperty("_enemyAntHill").objectReferenceValue = enemyHill;
            serialized.FindProperty("_ground").objectReferenceValue = ground;
            serialized.FindProperty("_set").objectReferenceValue = set;
            serialized.FindProperty("_default").objectReferenceValue = defaultField;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"scene wired (default {(defaultField != null ? defaultField.Id : "none")}, set {(set != null ? set.Fields.Count : 0)}).";
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
        }

        private static SpriteRenderer EnsureChildRenderer(Transform parent, string name, int sortingOrder)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }

            var renderer = child.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = child.gameObject.AddComponent<SpriteRenderer>();
            }

            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        // Scenes load by name only when they are on the Build Settings list, in the Editor too. This
        // writes ProjectSettings/EditorBuildSettings.asset (allowed on the local beta-build branches).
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
            }

            if (changed)
            {
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
