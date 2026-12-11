using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.Towers;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Beta hazards: makes the prefabs of the four new hazards and the Antlion's pit:
    /// <c>Hazard_WindGust</c>, <c>Hazard_SapDrip</c> (and its puddle, a variant of the Sap Ant's),
    /// <c>Hazard_Sunbeam</c> and <c>Hazard_SandPit</c> (variants of the dust patch) and
    /// <c>Hazard_Eclipse</c>. Every picture is a tinted stand-in on one named SpriteRenderer until the
    /// art package wires the real sprites.
    /// </summary>
    /// <remarks>
    /// Safe to run again: a prefab that exists is kept (Inspector tuning survives). Touches no scene
    /// and no schedule: fights place these through the hazard scheduler. Runs after the Alpha hazards
    /// builder (the dust patch) and the towers builder (the sap puddle).
    /// </remarks>
    internal static class BetaHazardsBuilder
    {
        private const string HazardPrefabFolder = "Assets/_Game/Features/Hazards/Prefabs";
        private const string DustPath = HazardPrefabFolder + "/Hazard_DiatomaceousEarth.prefab";
        private const string SapPuddlePath = "Assets/_Game/Features/Towers/Prefabs/Fx_SapPuddle.prefab";

        private const string WindGustPath = HazardPrefabFolder + "/Hazard_WindGust.prefab";
        private const string SapDripPath = HazardPrefabFolder + "/Hazard_SapDrip.prefab";
        private const string SapDripPuddlePath = HazardPrefabFolder + "/Hazard_SapDrip_Puddle.prefab";
        private const string SunbeamPath = HazardPrefabFolder + "/Hazard_Sunbeam.prefab";
        private const string EclipsePath = HazardPrefabFolder + "/Hazard_Eclipse.prefab";
        private const string SandPitPath = HazardPrefabFolder + "/Hazard_SandPit.prefab";

        // The map is 20 x 10 units; the full-map pictures overshoot it a little.
        private static readonly Vector2 MapCover = new Vector2(24f, 14f);

        private const float DripPuddleSeconds = 10f;
        private const float DripPuddleRadius = 0.8f;

        [MenuItem("Tools/Hold the Hill/Beta/Build Hazards (Wind Gust, Sap Drip, Sunbeam, Eclipse, Sand Pit)")]
        private static void Build()
        {
            if (!BuilderFreeze.Allow(nameof(BetaHazardsBuilder)))
            {
                return;
            }

            Sprite circle = AlphaCoreLoopBuilder.EnsureSprite("Circle", circle: true);
            Sprite square = AlphaCoreLoopBuilder.EnsureSprite("Square", circle: false);
            AlphaCoreLoopBuilder.EnsureFolder(HazardPrefabFolder);

            EnsureWindGust(square);
            EnsureSapDripPuddle();
            EnsureSapDrip(circle);
            EnsureDustVariant(SunbeamPath, "Hazard_Sunbeam", HazardKind.Sunbeam, new Color(1f, 0.93f, 0.4f, 0.5f),
                radius: 0.9f, settle: 2f, duration: 8f, tick: 0.5f, damage: 6f, drift: new Vector2(0.8f, 0f), sparesBurrowed: true);
            EnsureDustVariant(SandPitPath, "Hazard_SandPit", HazardKind.SandPit, new Color(0.8f, 0.65f, 0.4f, 0.6f),
                radius: 1.3f, settle: 0f, duration: 8f, tick: 0.5f, damage: 0f, drift: Vector2.zero, sparesBurrowed: true);
            EnsureEclipse(square);

            AssetDatabase.SaveAssets();
            ReportAfterReload();
        }

        /// <summary>Entry point for a batch run: <c>-executeMethod HoldTheHill.EditorTools.BetaHazardsBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(BetaHazardsBuilder)))
            {
                return;
            }

            Build();
        }

        // A pale band across the whole map. WindGust stretches it to the band's height and fades it in.
        private static void EnsureWindGust(Sprite square)
        {
            if (Exists(WindGustPath))
            {
                return;
            }

            var go = new GameObject("Hazard_WindGust");
            var gust = go.AddComponent<WindGust>();
            SpriteRenderer band = Art(go, "Band", square, new Color(0.85f, 0.95f, 0.8f, 0f), new Vector3(MapCover.x, 3f, 1f), sortingOrder: 55);
            Set(gust, "_band", band);
            SavePrefab(go, WindGustPath);
        }

        // The Sap Ant's puddle, bigger and longer-lived: a prefab variant, so its art follows the tower's.
        private static void EnsureSapDripPuddle()
        {
            if (Exists(SapDripPuddlePath))
            {
                return;
            }

            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SapPuddlePath);
            if (basePrefab == null)
            {
                Debug.LogError($"{SapPuddlePath} does not exist; run the towers builder first. Sap Drip will leave no puddle.");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = "Hazard_SapDrip_Puddle";
            SapPuddle puddle = instance.GetComponent<SapPuddle>();
            var so = new SerializedObject(puddle);
            float baseRadius = so.FindProperty("_radius").floatValue;
            so.FindProperty("_seconds").floatValue = DripPuddleSeconds;
            so.FindProperty("_radius").floatValue = DripPuddleRadius;
            so.ApplyModifiedPropertiesWithoutUndo();
            // The picture grows with the radius.
            if (baseRadius > 0f)
            {
                instance.transform.localScale *= DripPuddleRadius / baseRadius;
            }

            SavePrefab(instance, SapDripPuddlePath);
        }

        // A dark round shadow that grows where the drop will land.
        private static void EnsureSapDrip(Sprite circle)
        {
            if (Exists(SapDripPath))
            {
                return;
            }

            var go = new GameObject("Hazard_SapDrip");
            var drip = go.AddComponent<SapDrip>();
            SpriteRenderer shadow = Art(go, "Shadow", circle, new Color(0.25f, 0.15f, 0.02f, 0.5f), Vector3.one, sortingOrder: 45);
            Set(drip, "_shadow", shadow);
            Set(drip, "_puddlePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(SapDripPuddlePath));
            SavePrefab(go, SapDripPath);
        }

        // A variant of the dust patch with other numbers: the Sunbeam drifts, the sand pit only stuns.
        private static void EnsureDustVariant(string path, string name, HazardKind kind, Color tint, float radius, float settle,
            float duration, float tick, float damage, Vector2 drift, bool sparesBurrowed)
        {
            if (Exists(path))
            {
                return;
            }

            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DustPath);
            if (basePrefab == null)
            {
                Debug.LogError($"{DustPath} does not exist; run the Alpha hazards builder first. {name} was not made.");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = name;
            var so = new SerializedObject(instance.GetComponent<DiatomaceousEarth>());
            so.FindProperty("_radius").floatValue = radius;
            so.FindProperty("_settleSeconds").floatValue = settle;
            so.FindProperty("_duration").floatValue = duration;
            so.FindProperty("_tickInterval").floatValue = tick;
            so.FindProperty("_damagePerTick").floatValue = damage;
            so.FindProperty("_kind").enumValueIndex = (int)kind;
            so.FindProperty("_drift").vector2Value = drift;
            so.FindProperty("_sparesBurrowed").boolValue = sparesBurrowed;
            so.ApplyModifiedPropertiesWithoutUndo();

            SpriteRenderer renderer = instance.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = tint;
            }

            SavePrefab(instance, path);
        }

        // A dark veil over the whole map; Eclipse fades it in and out.
        private static void EnsureEclipse(Sprite square)
        {
            if (Exists(EclipsePath))
            {
                return;
            }

            var go = new GameObject("Hazard_Eclipse");
            var eclipse = go.AddComponent<Eclipse>();
            SpriteRenderer veil = Art(go, "Veil", square, new Color(0.05f, 0.05f, 0.15f, 0f), new Vector3(MapCover.x, MapCover.y, 1f), sortingOrder: 58);
            Set(eclipse, "_veil", veil);
            SavePrefab(go, EclipsePath);
        }

        // The hazard's one picture: a child with a SpriteRenderer, named for what it shows.
        private static SpriteRenderer Art(GameObject parent, string name, Sprite sprite, Color color, Vector3 scale, int sortingOrder)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            child.transform.localScale = scale;
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool Exists(string path)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        }

        private static void SavePrefab(GameObject go, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            Debug.Log($"Made {System.IO.Path.GetFileNameWithoutExtension(path)}.");
        }

        // Loads the saved prefabs again and says what they hold, so a batch log shows the truth.
        private static void ReportAfterReload()
        {
            var text = new System.Text.StringBuilder("Beta hazards built.");

            var gust = Load<WindGust>(WindGustPath);
            text.Append($"\n  Hazard_WindGust: {Describe(gust, "_warningSeconds", "_bandHalfHeight", "_knockback", "_missSeconds")}, band = {Ref(gust, "_band")}");

            var drip = Load<SapDrip>(SapDripPath);
            text.Append($"\n  Hazard_SapDrip: {Describe(drip, "_warningSeconds", "_towerRadius", "_gumSeconds")}, shadow = {Ref(drip, "_shadow")}, puddle = {Ref(drip, "_puddlePrefab")}");

            var puddle = Load<SapPuddle>(SapDripPuddlePath);
            text.Append($"\n  Hazard_SapDrip_Puddle: {Describe(puddle, "_radius", "_slowMultiplier", "_seconds")}");

            string[] dustLike = { SunbeamPath, SandPitPath };
            for (int i = 0; i < dustLike.Length; i++)
            {
                var patch = Load<DiatomaceousEarth>(dustLike[i]);
                string kind = patch != null ? patch.Kind.ToString() : "MISSING";
                text.Append($"\n  {System.IO.Path.GetFileNameWithoutExtension(dustLike[i])}: kind {kind}, "
                            + Describe(patch, "_radius", "_settleSeconds", "_duration", "_tickInterval", "_damagePerTick", "_sparesBurrowed")
                            + (patch != null ? $", drift {new SerializedObject(patch).FindProperty("_drift").vector2Value}" : string.Empty));
            }

            var eclipse = Load<Eclipse>(EclipsePath);
            text.Append($"\n  Hazard_Eclipse: {Describe(eclipse, "_warningSeconds", "_duration", "_rangeFactor")}, veil = {Ref(eclipse, "_veil")}");

            Debug.Log(text.ToString());
        }

        private static T Load<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null ? prefab.GetComponent<T>() : null;
        }

        private static string Describe(Object target, params string[] properties)
        {
            if (target == null)
            {
                return "MISSING";
            }

            var so = new SerializedObject(target);
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < properties.Length; i++)
            {
                SerializedProperty property = so.FindProperty(properties[i]);
                string value = property == null ? "?"
                    : property.propertyType == SerializedPropertyType.Boolean ? property.boolValue.ToString()
                    : property.floatValue.ToString("0.##");
                text.Append(i > 0 ? ", " : string.Empty).Append(properties[i].TrimStart('_')).Append(' ').Append(value);
            }

            return text.ToString();
        }

        private static string Ref(Object target, string property)
        {
            if (target == null)
            {
                return "MISSING";
            }

            Object value = new SerializedObject(target).FindProperty(property).objectReferenceValue;
            return value != null ? value.name : "none";
        }
    }
}
