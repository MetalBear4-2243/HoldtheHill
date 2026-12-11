using HoldTheHill.Features.Economy;
using HoldTheHill.Features.HoneydewDrops;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Honeydew clusters: kills sometimes leave one, and a click on it adds honeydew at once with a
    /// "+25 Honeydew" popup. Sets the cluster sprite's import settings, makes the settings asset and
    /// the cluster prefab, and puts a Honeydew Drops object in each level's gameplay scene, wired to
    /// the level's wallet and the actions asset.
    /// </summary>
    /// <remarks>
    /// Safe to run again: the settings asset is kept (Inspector tuning survives), the prefab's sprite,
    /// size and order are refreshed, and scene objects are found by component and only their
    /// references are refreshed. Runs after Build Core Loop (the wallet) and Build Home and Levels.
    /// </remarks>
    internal static class AlphaHoneydewDropsBuilder
    {
        private const string FeatureFolder = "Assets/_Game/Features/HoneydewDrops";
        private const string DataFolder = FeatureFolder + "/Data";
        private const string PrefabFolder = FeatureFolder + "/Prefabs";
        private const string SpritePath = FeatureFolder + "/Art/HoneydewCluster.png";
        private const string SettingsPath = DataFolder + "/HoneydewDropSettings.asset";
        private const string ClusterPath = PrefabFolder + "/HoneydewCluster.prefab";
        private const string ActionsPath = "Assets/_Game/Input/HoldTheHill.inputactions";
        private const string LevelsFolder = "Assets/_Game/Scenes/Levels";

        // The source picture is 2048 px with the orb filling about 60% of it. Its pixels per unit is
        // set to the picture's own width (Unity sizes a sprite from the source, not the shrunk import),
        // so the picture is 1 unit and the orb about 0.6; at the prefab's scale the orb is about 0.45
        // units, the size of a power-up drop. The texture itself is shrunk to 128 px on import.
        private const int ImportSize = 128;
        private const float ClusterScale = 0.75f;
        // The power-up drops use 30; just under, so a power-up dropped on the same spot shows on top.
        private const int SortingOrder = 29;

        private static readonly string[] LevelScenes =
        {
            $"{LevelsFolder}/L00_TutorialHill/L00_TutorialHill_Gameplay.unity",
            $"{LevelsFolder}/L01_Meadow/L01_Meadow_Gameplay.unity",
        };

        [MenuItem("Tools/Hold the Hill/Alpha/Build Honeydew Drops")]
        private static void Build()
        {
            if (!BuilderFreeze.Allow(nameof(AlphaHoneydewDropsBuilder)))
            {
                return;
            }

            AlphaCoreLoopBuilder.EnsureFolder(DataFolder);
            AlphaCoreLoopBuilder.EnsureFolder(PrefabFolder);

            Sprite sprite = ImportClusterSprite();
            EnsureSettings();
            EnsureClusterPrefab(sprite);
            AssetDatabase.SaveAssets();

            foreach (string scenePath in LevelScenes)
            {
                WireLevel(scenePath);
            }

            AssetDatabase.SaveAssets();
            ReportAfterReload();
            Debug.Log("Honeydew drops built: kills sometimes leave a cluster; a click on it adds honeydew.");
        }

        /// <summary>Entry point for a batch run: <c>-executeMethod HoldTheHill.EditorTools.AlphaHoneydewDropsBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(AlphaHoneydewDropsBuilder)))
            {
                return;
            }

            Build();
        }

        // One sprite, scaled down on import with a smooth filter: the picture is drawn far larger than it shows.
        private static Sprite ImportClusterSprite()
        {
            var importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"No cluster picture at {SpritePath}; the prefab keeps its current sprite.");
                return null;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
            importer.spritePixelsPerUnit = Mathf.Max(1, Mathf.Max(sourceWidth, sourceHeight));
            importer.maxTextureSize = ImportSize;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        private static void EnsureSettings()
        {
            if (AssetDatabase.LoadAssetAtPath<HoneydewDropSettings>(SettingsPath) != null)
            {
                return;
            }

            var settings = ScriptableObject.CreateInstance<HoneydewDropSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            Debug.Log("Made HoneydewDropSettings.");
        }

        private static void EnsureClusterPrefab(Sprite sprite)
        {
            bool isNew = AssetDatabase.LoadAssetAtPath<GameObject>(ClusterPath) == null;
            GameObject root;
            if (!isNew)
            {
                root = PrefabUtility.LoadPrefabContents(ClusterPath);
            }
            else
            {
                root = new GameObject("HoneydewCluster");
                root.AddComponent<SpriteRenderer>();
                root.AddComponent<HoneydewCluster>();
            }

            root.transform.localScale = Vector3.one * ClusterScale;
            var renderer = root.GetComponent<SpriteRenderer>();
            if (sprite != null)
            {
                renderer.sprite = sprite;
            }
            renderer.color = Color.white;
            renderer.sortingOrder = SortingOrder;

            PrefabUtility.SaveAsPrefabAsset(root, ClusterPath);
            if (isNew)
            {
                Object.DestroyImmediate(root);
            }
            else
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireLevel(string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                Debug.LogWarning($"{scenePath} does not exist yet; run Build Home and Levels first.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Loaded after the scene opened: opening a scene unloads loose assets.
            var settings = AssetDatabase.LoadAssetAtPath<HoneydewDropSettings>(SettingsPath);
            var cluster = AssetDatabase.LoadAssetAtPath<GameObject>(ClusterPath);
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            HoneydewWallet wallet = AlphaRunFrameBuilder.FindInScene<HoneydewWallet>(scene);
            if (wallet == null)
            {
                Debug.LogWarning($"{scenePath} has no HoneydewWallet; clusters there will pay nothing.");
            }

            LevelHoneydewDrops drops = AlphaRunFrameBuilder.FindInScene<LevelHoneydewDrops>(scene);
            if (drops == null)
            {
                drops = new GameObject("Honeydew Drops").AddComponent<LevelHoneydewDrops>();
            }

            var so = new SerializedObject(drops);
            so.FindProperty("_settings").objectReferenceValue = settings;
            so.FindProperty("_clusterPrefab").objectReferenceValue = cluster != null ? cluster.GetComponent<HoneydewCluster>() : null;
            so.FindProperty("_wallet").objectReferenceValue = wallet;
            so.FindProperty("_actions").objectReferenceValue = actions;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // Opens each saved scene again and says what it holds, so a batch log shows the truth.
        private static void ReportAfterReload()
        {
            foreach (string scenePath in LevelScenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
                {
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                LevelHoneydewDrops drops = AlphaRunFrameBuilder.FindInScene<LevelHoneydewDrops>(scene);
                if (drops == null)
                {
                    Debug.LogError($"{scene.name}: no Honeydew Drops object.");
                    continue;
                }

                var so = new SerializedObject(drops);
                Debug.Log($"{scene.name}: honeydew drops settings = {AlphaRunFrameBuilder.Name(so, "_settings")}, " +
                    $"cluster = {AlphaRunFrameBuilder.Name(so, "_clusterPrefab")}, wallet = {AlphaRunFrameBuilder.Name(so, "_wallet")}, " +
                    $"actions = {AlphaRunFrameBuilder.Name(so, "_actions")}");
            }
        }
    }
}
