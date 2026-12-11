using System.Collections.Generic;
using System.Linq;
using HoldTheHill.Features.Almanac;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Towers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// The almanac: one <see cref="AlmanacEntry"/> per tower (from its <see cref="TowerData"/>) and
    /// per enemy prefab, bosses included, an <see cref="AlmanacCatalogue"/> listing them, and in the
    /// <c>UI</c> scene an Almanac button at the bottom left of the HUD with the thin scrolling window
    /// it opens (a quarter of the screen wide, drawn above the rest of the HUD).
    /// </summary>
    /// <remarks>
    /// Safe to run again: an entry that exists keeps its name, icon, description and personality;
    /// only its links, boss flag and enemy stats are refreshed, so rerun it after rebalancing an
    /// enemy. The catalogue's order is rewritten. The HUD objects are made only when missing. Runs
    /// after Build Run Frame, Build Towers, Build Enemies and Build Bosses.
    /// </remarks>
    internal static class AlphaAlmanacBuilder
    {
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";
        private const string TowerDataFolder = "Assets/_Game/Features/Towers/Data";
        private const string EnemyPrefabFolder = "Assets/_Game/Features/Enemies/Prefabs";
        private const string AlmanacFolder = "Assets/_Game/Features/Almanac";
        private const string DataFolder = AlmanacFolder + "/Data";
        private const string EntriesFolder = DataFolder + "/Entries";
        private const string CataloguePath = DataFolder + "/AlmanacCatalogue.asset";

        private const float Margin = 24f;
        private static readonly Vector2 ButtonSize = new Vector2(200f, 56f);
        private const float WindowGap = 12f;
        // Leaves the Honeydew count (top left, 48 high) in view above the window.
        private const float WindowTopClearance = 88f;
        private const float WidthShare = 1f / 4f;
        private const float ScrollbarWidth = 8f;
        // Fully opaque: the window covers the map behind it.
        private static readonly Color WindowColor = new Color(0.08f, 0.08f, 0.1f, 1f);
        private static readonly Color ScrollbarColor = new Color(1f, 1f, 1f, 0.08f);
        private static readonly Color HandleColor = new Color(1f, 1f, 1f, 0.45f);

        private sealed class EnemyEntrySpec
        {
            public EnemyEntrySpec(string prefab, string displayName, bool boss, string description)
            {
                Prefab = prefab;
                DisplayName = displayName;
                Boss = boss;
                Description = description;
            }

            public string Prefab { get; }
            public string DisplayName { get; }
            public bool Boss { get; }
            public string Description { get; }
        }

        // Listed in this order, bosses last. Descriptions come from the enemy classes and the Alpha
        // enemy and boss notes; edit them in the entry assets afterwards, a rerun keeps the edits.
        private static readonly EnemyEntrySpec[] EnemySpecs =
        {
            new EnemyEntrySpec("Enemy_Basic", "Basic Beetle", false,
                "Walks the road to the hill."),
            new EnemyEntrySpec("Enemy_Scarab", "Scarab", false,
                "Small, fragile and very fast. Comes in swarms."),
            new EnemyEntrySpec("Enemy_RhinoBeetle", "Rhino Beetle", false,
                "A shield soaks damage first and grows back after a few seconds without a hit."),
            new EnemyEntrySpec("Enemy_Wasp", "Wasp", false,
                "Flies over the road. Only ants that hit flyers can reach it."),
            new EnemyEntrySpec("Enemy_RollyPolly", "Rolly Polly", false,
                "Curls up when hit: takes less damage and rolls faster for a few tiles. Three curls per life."),
            new EnemyEntrySpec("Enemy_Silverfish", "Silverfish", false,
                "Click it to squash it instantly."),
            new EnemyEntrySpec("Enemy_MantisSpawn", "Mantis Spawn", false,
                "The Queen Mantis's young. She brings them in and raises fallen ones."),
            new EnemyEntrySpec("Enemy_Centipede", "Centipede", true,
                "Royal Decree's boss. Splits in two when it dies, and each piece is faster."),
            new EnemyEntrySpec("Enemy_QueenMantis", "Queen Mantis", true,
                "Meadow's boss. Each time she loses a third of her health she changes shade and stops to pray: your opening."),
        };

        [MenuItem("Tools/Hold the Hill/Alpha/Build Almanac")]
        private static void Build()
        {
            if (!BuilderFreeze.Allow(nameof(AlphaAlmanacBuilder)))
            {
                return;
            }

            EnsureFolder(AlmanacFolder, "Data");
            EnsureFolder(DataFolder, "Entries");

            var entries = new List<AlmanacEntry>();
            entries.AddRange(BuildTowerEntries());
            entries.AddRange(BuildEnemyEntries());
            AlmanacCatalogue catalogue = BuildCatalogue(entries);
            AssetDatabase.SaveAssets();

            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);

            // Opening a scene unloads assets nothing holds yet, the new catalogue among them, so load it again.
            catalogue = AssetDatabase.LoadAssetAtPath<AlmanacCatalogue>(CataloguePath);
            EnsurePanel(ui, catalogue);
            EditorSceneManager.MarkSceneDirty(ui);
            EditorSceneManager.SaveScene(ui);
            AssetDatabase.SaveAssets();

            ReportAfterReload();
            Debug.Log($"Almanac built: {catalogue.Entries.Count} entries. Write each one's personality in {EntriesFolder}.");
        }

        /// <summary>Entry point for a batch run: <c>-executeMethod HoldTheHill.EditorTools.AlphaAlmanacBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(AlphaAlmanacBuilder)))
            {
                return;
            }

            Build();
        }

        private static IEnumerable<AlmanacEntry> BuildTowerEntries()
        {
            List<TowerData> towers = AssetDatabase.FindAssets("t:TowerData", new[] { TowerDataFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<TowerData>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(data => data != null)
                .OrderBy(data => data.honeydewCost)
                .ToList();

            foreach (TowerData tower in towers)
            {
                AlmanacEntry entry = LoadOrCreateEntry($"{EntriesFolder}/Tower_{tower.name}.asset");
                var so = new SerializedObject(entry);
                so.FindProperty("_category").enumValueIndex = (int)AlmanacCategory.Tower;
                so.FindProperty("_isBoss").boolValue = false;
                so.FindProperty("_tower").objectReferenceValue = tower;
                so.ApplyModifiedPropertiesWithoutUndo();
                yield return entry;
            }
        }

        private static IEnumerable<AlmanacEntry> BuildEnemyEntries()
        {
            foreach (EnemyEntrySpec spec in EnemySpecs)
            {
                string prefabPath = $"{EnemyPrefabFolder}/{spec.Prefab}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                BasicEnemy enemy = prefab != null ? prefab.GetComponent<BasicEnemy>() : null;
                if (enemy == null)
                {
                    Debug.LogWarning($"No enemy prefab at {prefabPath}; its almanac entry is skipped.");
                    continue;
                }

                AlmanacEntry entry = LoadOrCreateEntry($"{EntriesFolder}/{spec.Prefab}.asset");
                var so = new SerializedObject(entry);
                so.FindProperty("_category").enumValueIndex = (int)AlmanacCategory.Enemy;
                so.FindProperty("_isBoss").boolValue = spec.Boss;
                so.FindProperty("_enemyPrefab").objectReferenceValue = prefab;
                SetIfEmpty(so.FindProperty("_displayName"), spec.DisplayName);
                SetIfEmpty(so.FindProperty("_description"), spec.Description);

                SerializedProperty icon = so.FindProperty("_icon");
                if (icon.objectReferenceValue == null)
                {
                    icon.objectReferenceValue = BodySprite(prefab);
                }

                // The enemy class keeps these private, so the entry holds a copy; a rerun refreshes it.
                var stats = new SerializedObject(enemy);
                so.FindProperty("_health").doubleValue = stats.FindProperty("_maxHealth").doubleValue;
                so.FindProperty("_damage").intValue = stats.FindProperty("_damage").intValue;
                so.FindProperty("_speed").floatValue = stats.FindProperty("_moveSpeed").floatValue;
                so.ApplyModifiedPropertiesWithoutUndo();
                yield return entry;
            }
        }

        // Towers first, then enemies, bosses last; entries made by hand in the Entries folder are kept, after the known ones of their kind.
        private static AlmanacCatalogue BuildCatalogue(List<AlmanacEntry> known)
        {
            IEnumerable<AlmanacEntry> handMade = AssetDatabase.FindAssets("t:AlmanacEntry", new[] { EntriesFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<AlmanacEntry>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(entry => entry != null && !known.Contains(entry))
                .OrderBy(entry => entry.name);

            List<AlmanacEntry> ordered = known.Concat(handMade)
                .OrderBy(entry => entry.Category)
                .ThenBy(entry => entry.IsBoss)
                .ToList();

            var catalogue = AssetDatabase.LoadAssetAtPath<AlmanacCatalogue>(CataloguePath);
            if (catalogue == null)
            {
                catalogue = ScriptableObject.CreateInstance<AlmanacCatalogue>();
                AssetDatabase.CreateAsset(catalogue, CataloguePath);
            }

            var so = new SerializedObject(catalogue);
            SerializedProperty list = so.FindProperty("_entries");
            list.arraySize = ordered.Count;
            for (int i = 0; i < ordered.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return catalogue;
        }

        private static void EnsurePanel(Scene scene, AlmanacCatalogue catalogue)
        {
            AlmanacPanel panel = AlphaRunFrameBuilder.FindInScene<AlmanacPanel>(scene);
            if (panel != null)
            {
                var existing = new SerializedObject(panel);
                existing.FindProperty("_catalogue").objectReferenceValue = catalogue;
                existing.ApplyModifiedPropertiesWithoutUndo();

                // Keep the window's place, size and colour in step with the builder on a rerun.
                var existingWindow = existing.FindProperty("_window").objectReferenceValue as GameObject;
                Image background = existingWindow != null ? existingWindow.GetComponent<Image>() : null;
                if (background != null)
                {
                    PlaceWindow((RectTransform)panel.transform, background);
                    EditorUtility.SetDirty(background);
                    EditorUtility.SetDirty(background.rectTransform);
                }
                return;
            }

            Canvas canvas = AlphaRunFrameBuilder.FindInScene<Canvas>(scene);
            Transform hud = canvas != null ? canvas.transform.Find("HUD") : null;
            if (hud == null)
            {
                Debug.LogError("The UI scene has no canvas with a HUD yet; run Build Run Frame first.");
                return;
            }

            int layer = canvas.gameObject.layer;
            RectTransform root = AlphaRunFrameBuilder.EnsureStretchedChild(hud, "Almanac", layer);

            Button button = AlphaRunFrameBuilder.MakeButton(root, "Almanac Button", AlmanacText.ButtonLabel, layer);
            AlphaRunFrameBuilder.Anchor((RectTransform)button.transform, Vector2.zero, new Vector2(Margin, Margin), ButtonSize);

            Image window = AlphaRunFrameBuilder.MakeImage(root, "Almanac Window", WindowColor, layer);
            PlaceWindow(root, window);

            RectTransform viewport = AlphaRunFrameBuilder.EnsureStretchedChild(window.transform, "Viewport", layer);
            viewport.offsetMin = new Vector2(8f, 8f);
            viewport.offsetMax = new Vector2(-(ScrollbarWidth + 12f), -8f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.layer = layer;
            var content = (RectTransform)contentObject.transform;
            content.SetParent(viewport, worldPositionStays: false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            VerticalLayoutGroup layout = contentObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Scrollbar scrollbar = MakeScrollbar(window.transform, layer);

            ScrollRect scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            window.gameObject.SetActive(false);

            panel = root.gameObject.AddComponent<AlmanacPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_catalogue").objectReferenceValue = catalogue;
            so.FindProperty("_button").objectReferenceValue = button;
            so.FindProperty("_window").objectReferenceValue = window.gameObject;
            so.FindProperty("_scroll").objectReferenceValue = scroll;
            so.FindProperty("_content").objectReferenceValue = content;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Drawn last under the HUD, so the open window covers the tutorial's controls box and the tower card;
        // a quarter of the screen wide, from above the button to under the Honeydew count, fully opaque.
        private static void PlaceWindow(RectTransform root, Image window)
        {
            Undo.RecordObject(root, "Almanac order");
            root.SetAsLastSibling();

            RectTransform windowRect = window.rectTransform;
            Undo.RecordObject(windowRect, "Almanac window size");
            windowRect.anchorMin = Vector2.zero;
            windowRect.anchorMax = new Vector2(WidthShare, 1f);
            windowRect.pivot = new Vector2(0f, 0f);
            windowRect.offsetMin = new Vector2(Margin, Margin + ButtonSize.y + WindowGap);
            windowRect.offsetMax = new Vector2(Margin, -WindowTopClearance);

            Undo.RecordObject(window, "Almanac window colour");
            window.color = WindowColor;
        }

        private static Scrollbar MakeScrollbar(Transform window, int layer)
        {
            Image track = AlphaRunFrameBuilder.MakeImage(window, "Scrollbar", ScrollbarColor, layer);
            RectTransform trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(1f, 0f);
            trackRect.anchorMax = new Vector2(1f, 1f);
            trackRect.pivot = new Vector2(1f, 0.5f);
            trackRect.anchoredPosition = new Vector2(-6f, 0f);
            trackRect.sizeDelta = new Vector2(ScrollbarWidth, -16f);

            RectTransform slidingArea = AlphaRunFrameBuilder.EnsureStretchedChild(track.transform, "Sliding Area", layer);
            Image handle = AlphaRunFrameBuilder.MakeImage(slidingArea, "Handle", HandleColor, layer);
            AlphaRunFrameBuilder.Stretch(handle.rectTransform, Vector2.zero);

            Scrollbar scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            return scrollbar;
        }

        private static AlmanacEntry LoadOrCreateEntry(string path)
        {
            var entry = AssetDatabase.LoadAssetAtPath<AlmanacEntry>(path);
            if (entry != null)
            {
                return entry;
            }

            entry = ScriptableObject.CreateInstance<AlmanacEntry>();
            AssetDatabase.CreateAsset(entry, path);
            return entry;
        }

        private static void SetIfEmpty(SerializedProperty property, string value)
        {
            if (string.IsNullOrWhiteSpace(property.stringValue))
            {
                property.stringValue = value;
            }
        }

        // The enemy's own picture: the renderer called Body, else the first with a sprite (not the beetle's shield ring or the Queen's heal pulse).
        private static Sprite BodySprite(GameObject prefab)
        {
            SpriteRenderer[] renderers = prefab.GetComponentsInChildren<SpriteRenderer>(true);
            SpriteRenderer body = renderers.FirstOrDefault(r => r.gameObject.name == "Body" && r.sprite != null)
                ?? renderers.FirstOrDefault(r => r.sprite != null);
            return body != null ? body.sprite : null;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        // Opens the saved scene again and says what it holds, so a batch log shows the truth.
        private static void ReportAfterReload()
        {
            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            AlmanacPanel panel = AlphaRunFrameBuilder.FindInScene<AlmanacPanel>(ui);
            if (panel == null)
            {
                Debug.LogError("The almanac is missing from the UI scene.");
                return;
            }

            var so = new SerializedObject(panel);
            Debug.Log($"Almanac: catalogue = {AlphaRunFrameBuilder.Name(so, "_catalogue")}, button = {AlphaRunFrameBuilder.Name(so, "_button")}, " +
                $"window = {AlphaRunFrameBuilder.Name(so, "_window")}, content = {AlphaRunFrameBuilder.Name(so, "_content")}");
        }
    }
}
