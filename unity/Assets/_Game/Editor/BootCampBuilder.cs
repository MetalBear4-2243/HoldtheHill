using System;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.Almanac;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Boot Camp, the four teaching levels (docs/TUTORIAL_PLAN.md, DESIGN.md section 8), written from
    /// <see cref="BootCampPlan"/>: B1 First Dig is L00; B2 Know Your Ants, B3 Weather the Hill and B4
    /// Royal Decree are copies of L00's scene pair with their own waves, hazards, power-up settings
    /// and lessons. Every level offers all eight towers; the ones not taught yet are locked by the
    /// level's <see cref="TutorialScript"/>. In the UI scene it adds the lesson box and pointer, the
    /// objective banner, the loss hint, the name card, the coach mark and the tooltips. It also
    /// corrects the Meadow's wave lines and adds hazard and power-up pages (and any missing tower page) to the Almanac.
    /// </summary>
    /// <remarks>
    /// Safe to run again: assets are rewritten from the plan, scene objects are found by component or
    /// name and only refreshed. Run it after the Alpha builders (a rerun of Build Home and Levels
    /// copies L00 from the template again) and before the HUD layout pass, which places what this adds.
    /// </remarks>
    internal static class BootCampBuilder
    {
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";
        private const string LevelsFolder = "Assets/_Game/Scenes/Levels";
        private const string MeadowScenePath = LevelsFolder + "/L01_Meadow/L01_Meadow_Gameplay.unity";
        private const string MeadowWavesPath = "Assets/_Game/Features/Enemies/Data/L01_Meadow_Waves.asset";
        private const string WaveDataFolder = "Assets/_Game/Features/Enemies/Data";
        private const string HazardDataFolder = "Assets/_Game/Features/Hazards/Data";
        private const string HazardPrefabFolder = "Assets/_Game/Features/Hazards/Prefabs";
        private const string EnemyPrefabFolder = "Assets/_Game/Features/Enemies/Prefabs";
        private const string TowerDataFolder = "Assets/_Game/Features/Towers/Data";
        private const string PowerUpDataFolder = "Assets/_Game/Features/PowerUps/Data";
        private const string PowerUpSettingsPath = PowerUpDataFolder + "/PowerUpSettings.asset";
        private const string TutorialDataFolder = "Assets/_Game/Features/Tutorial/Data";
        private const string TutorialArtFolder = "Assets/_Game/Features/Tutorial/Art";
        private const string RingPath = TutorialArtFolder + "/TutorialRing.png";
        private const string AlmanacCataloguePath = "Assets/_Game/Features/Almanac/Data/AlmanacCatalogue.asset";
        private const string AlmanacEntriesFolder = "Assets/_Game/Features/Almanac/Data/Entries";

        private static readonly Color BoxColor = new Color(0.08f, 0.07f, 0.06f, 0.88f);
        private static readonly Color CardColor = new Color(0.1f, 0.085f, 0.07f, 0.96f);
        // White on the dark box (visual critique 12-08: yellow titles were hard to read).
        private static readonly Color SpeakerColor = new Color(0.97f, 0.97f, 0.95f, 1f);
        private static readonly Color RingColor = new Color(1f, 0.85f, 0.25f, 1f);
        private static readonly Vector2 BoxSize = new Vector2(880f, 84f);
        // Under the wave counter and the Queen bar, where the wave line sits on other levels (Boot Camp leaves that blank).
        private const float BoxTopOffset = -172f;

        // The map window is 1520 x 760 between a 104 px top bar and a 216 px bottom bar, so its centre
        // sits 56 px above the screen's. Everything this builder adds is placed inside it.
        private const float MapCentreY = 56f;
        private const float BottomBar = 216f;

        [MenuItem("Tools/Hold the Hill/Boot Camp/Build Boot Camp (B1 to B4)")]
        private static void Build()
        {
            if (!BuilderFreeze.Allow(nameof(BootCampBuilder)))
            {
                return;
            }

            // Read what lives in scenes first; nothing is held across the scene loads but plain values.
            List<(string data, string prefab)> offers = ReadMeadowOffers();
            int wavePay = ReadWavePay(GameplayPath(BootCampPlan.B1));
            if (offers.Count == 0)
            {
                Debug.LogError("[BootCamp] The Meadow's placer has no offers to copy; nothing built.");
                return;
            }

            // Data next: opening a scene unloads loose ScriptableObjects (see the Unity rules).
            EnsureRingSprite();
            foreach (BootCampPlan.Level level in BootCampPlan.Levels)
            {
                EnsureScenes(level);
                WriteWaves(level);
                WriteHazards(level);
                WritePowerUps(level);
                WriteScript(level, wavePay);
            }

            FixMeadowWaveLines();
            WriteAlmanacEntries();
            AssetDatabase.SaveAssets();

            foreach (BootCampPlan.Level level in BootCampPlan.Levels)
            {
                Scene scene = EditorSceneManager.OpenScene(GameplayPath(level.Id), OpenSceneMode.Single);
                WireLevel(scene, level, offers);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                EnsureInBuildSettings(TerrainPath(level.Id), GameplayPath(level.Id));
            }

            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            WireUi(ui, AssetDatabase.LoadAssetAtPath<Sprite>(RingPath));
            EditorSceneManager.MarkSceneDirty(ui);
            EditorSceneManager.SaveScene(ui);

            AssetDatabase.SaveAssets();
            Report();
        }

        /// <summary>Entry point for a batch run: <c>-executeMethod HoldTheHill.EditorTools.BootCampBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(BootCampBuilder)))
            {
                return;
            }

            Build();
        }

        private static string GameplayPath(string levelId) => $"{LevelsFolder}/{levelId}/{levelId}_Gameplay.unity";

        private static string TerrainPath(string levelId) => $"{LevelsFolder}/{levelId}/{levelId}_Terrain.unity";

        private static string WavesPath(string levelId) => $"{WaveDataFolder}/{levelId}_Waves.asset";

        private static string HazardsPath(string levelId) => $"{HazardDataFolder}/{levelId}_Hazards.asset";

        private static string PowerUpsPath(BootCampPlan.Level level) => $"{PowerUpDataFolder}/{level.Short}_PowerUpSettings.asset";

        private static string ScriptPath(BootCampPlan.Level level) =>
            $"{TutorialDataFolder}/{level.Short}_{level.Title.Replace(" ", string.Empty)}_Tutorial.asset";

        private static TowerData LoadTower(string assetName) =>
            AssetDatabase.LoadAssetAtPath<TowerData>($"{TowerDataFolder}/{assetName}.asset");

        // ---- Reading the scenes ---------------------------------------------------------------

        // The Meadow's placer offers every tower; Boot Camp's levels offer the same, in the same order.
        private static List<(string data, string prefab)> ReadMeadowOffers()
        {
            var found = new List<(string, string)>();
            Scene scene = EditorSceneManager.OpenScene(MeadowScenePath, OpenSceneMode.Single);
            TowerPlacer placer = AlphaRunFrameBuilder.FindInScene<TowerPlacer>(scene);
            if (placer == null)
            {
                return found;
            }

            SerializedProperty offers = new SerializedObject(placer).FindProperty("_offers");
            for (int i = 0; i < offers.arraySize; i++)
            {
                SerializedProperty offer = offers.GetArrayElementAtIndex(i);
                Object data = offer.FindPropertyRelative("Data").objectReferenceValue;
                Object prefab = offer.FindPropertyRelative("Prefab").objectReferenceValue;
                if (data != null && prefab != null)
                {
                    found.Add((AssetDatabase.GetAssetPath(data), AssetDatabase.GetAssetPath(prefab)));
                }
            }

            return found;
        }

        // What a cleared wave pays in First Dig, for the Queen's "pays N more" line.
        private static int ReadWavePay(string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                return 50;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null)
                    {
                        continue;
                    }

                    SerializedProperty pay = new SerializedObject(behaviour).FindProperty("_honeydewPerWave");
                    if (pay != null && pay.propertyType == SerializedPropertyType.Integer)
                    {
                        return pay.intValue;
                    }
                }
            }

            return 50;
        }

        // ---- Data -----------------------------------------------------------------------------

        // B2 to B4 play on Tutorial Hill's map: their scene pairs start as copies of L00's.
        private static void EnsureScenes(BootCampPlan.Level level)
        {
            if (level.Id == BootCampPlan.B1)
            {
                return;
            }

            AlphaCoreLoopBuilder.EnsureFolder($"{LevelsFolder}/{level.Id}");
            CopySceneIfMissing(TerrainPath(BootCampPlan.B1), TerrainPath(level.Id));
            CopySceneIfMissing(GameplayPath(BootCampPlan.B1), GameplayPath(level.Id));
        }

        private static void CopySceneIfMissing(string from, string to)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(to) != null)
            {
                return;
            }

            if (!AssetDatabase.CopyAsset(from, to))
            {
                Debug.LogError($"[BootCamp] Could not copy {from} to {to}.");
            }
        }

        private static void WriteWaves(BootCampPlan.Level level)
        {
            string path = WavesPath(level.Id);
            var waves = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>(path);
            if (waves == null)
            {
                waves = ScriptableObject.CreateInstance<MapWaveDataSO>();
                AssetDatabase.CreateAsset(waves, path);
            }

            waves.mapId = level.Id;
            var list = new List<Wave>();
            for (int w = 0; w < level.Waves.Length; w++)
            {
                // The Queen's lessons speak between waves, so the wave lines stay blank (blank shows nothing).
                var wave = new Wave { waveName = $"Wave {w + 1}", waveDescription = string.Empty };
                foreach (BootCampPlan.Group group in level.Waves[w])
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyPrefabFolder}/{group.Prefab}.prefab");
                    if (prefab == null)
                    {
                        Debug.LogError($"[BootCamp] {level.Short} wave {w + 1} needs {group.Prefab}, which is missing.");
                        continue;
                    }

                    for (int i = 0; i < group.Count; i++)
                    {
                        wave.enemies.Add(new EnemySpawnEntry { enemyPrefab = prefab, delayBeforeNext = group.Delay });
                    }
                }

                list.Add(wave);
            }

            waves.waves = list;
            EditorUtility.SetDirty(waves);
        }

        private static void WriteHazards(BootCampPlan.Level level)
        {
            string path = HazardsPath(level.Id);
            var schedule = AssetDatabase.LoadAssetAtPath<LevelHazardSchedule>(path);
            if (schedule == null)
            {
                schedule = ScriptableObject.CreateInstance<LevelHazardSchedule>();
                AssetDatabase.CreateAsset(schedule, path);
            }

            schedule.Entries.Clear();
            foreach (BootCampPlan.HazardSpec spec in level.Hazards)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{HazardPrefabFolder}/{spec.Prefab}.prefab");
                if (prefab == null)
                {
                    Debug.LogError($"[BootCamp] {level.Short} needs {spec.Prefab}, which is missing.");
                    continue;
                }

                schedule.Entries.Add(new LevelHazardSchedule.Entry
                {
                    Wave = spec.Wave, Delay = spec.Delay, Hazard = prefab, Position = spec.Position,
                });
            }

            EditorUtility.SetDirty(schedule);
        }

        // Every level reads the one PowerUpSettings asset; a Boot Camp level only overrides its drop
        // chance on its own Power Ups object (none before power-ups are taught, 0.25 in the level that
        // teaches them; see WireLevel). The per-level copies an earlier build made went stale as soon
        // as the settings gained kinds, so they are removed.
        private static void WritePowerUps(BootCampPlan.Level level)
        {
            string path = PowerUpsPath(level);
            if (AssetDatabase.LoadAssetAtPath<PowerUpSettings>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static void WriteScript(BootCampPlan.Level level, int wavePay)
        {
            AlphaCoreLoopBuilder.EnsureFolder(TutorialDataFolder);
            string path = ScriptPath(level);
            var script = AssetDatabase.LoadAssetAtPath<TutorialScript>(path);
            if (script == null)
            {
                script = ScriptableObject.CreateInstance<TutorialScript>();
                AssetDatabase.CreateAsset(script, path);
            }

            script.Steps = BootCampPlan.Steps(level.Id, LoadTower, wavePay);
            script.Locked = new List<TutorialScript.LockedTower>();
            foreach (BootCampPlan.Lock locked in level.Locked)
            {
                TowerData tower = LoadTower(locked.Tower);
                if (tower == null)
                {
                    Debug.LogError($"[BootCamp] {level.Short} locks {locked.Tower}, which has no TowerData.");
                    continue;
                }

                script.Locked.Add(new TutorialScript.LockedTower { Tower = tower, TaughtIn = locked.TaughtIn });
            }

            script.PromisedDrops = new List<string>(level.PromisedDrops);
            EditorUtility.SetDirty(script);
        }

        // The Meadow's wave lines that were wrong or still the placeholder (alpha feedback). Jason's
        // asset; only those lines are touched, and only while they still read as they did.
        private static void FixMeadowWaveLines()
        {
            var waves = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>(MeadowWavesPath);
            if (waves == null)
            {
                return;
            }

            bool changed = false;
            foreach ((int wave, string was, string line) in BootCampPlan.MeadowWaveLines)
            {
                if (wave - 1 < waves.waves.Count && waves.waves[wave - 1].waveDescription == was)
                {
                    waves.waves[wave - 1].waveDescription = line;
                    changed = true;
                }
            }

            if (changed)
            {
                EditorUtility.SetDirty(waves);
            }
        }

        // A page in the Almanac for each hazard and power-up that exists in the project, from its name card,
        // and one for each tower that has none.
        /// <summary>The Almanac pages alone, for <see cref="BetaBuildAll"/> to run again once the art is on the prefabs.</summary>
        internal static void RefreshAlmanacPages()
        {
            WriteAlmanacEntries();
            AssetDatabase.SaveAssets();
        }

        private static void WriteAlmanacEntries()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<AlmanacCatalogue>(AlmanacCataloguePath);
            if (catalogue == null)
            {
                Debug.LogWarning("[BootCamp] No Almanac catalogue; run Build Almanac first. No hazard or power-up pages written.");
                return;
            }

            var settings = AssetDatabase.LoadAssetAtPath<PowerUpSettings>(PowerUpSettingsPath);
            var made = new List<AlmanacEntry>();
            foreach (KeyValuePair<string, string> pair in LessonStrings.KeysByName)
            {
                if (!LessonStrings.TryGet(pair.Value, out LessonText card))
                {
                    continue;
                }

                AlmanacCategory category;
                Sprite icon = null;
                string what = card.What;
                if (pair.Value.StartsWith("enemy-", StringComparison.Ordinal) || pair.Value.StartsWith("boss-", StringComparison.Ordinal))
                {
                    // Enemies and bosses: Adam's Build Almanac owns the nine Alpha pages. A prefab that has
                    // no page yet (the Beta enemies and bosses) gets one here, from its name card.
                    AlmanacEntry enemyEntry = WriteEnemyEntry(pair.Key, card, pair.Value.StartsWith("boss-", StringComparison.Ordinal));
                    if (enemyEntry != null)
                    {
                        made.Add(enemyEntry);
                    }

                    continue;
                }

                if (pair.Value.StartsWith("haz-", StringComparison.Ordinal))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{HazardPrefabFolder}/{pair.Key}.prefab");
                    if (prefab == null)
                    {
                        continue;
                    }

                    category = AlmanacCategory.Hazard;
                    SpriteRenderer art = prefab.GetComponentInChildren<SpriteRenderer>(true);
                    icon = art != null ? art.sprite : null;
                }
                else if (pair.Value.StartsWith("pu-", StringComparison.Ordinal))
                {
                    if (!Enum.TryParse(pair.Key, out PowerUpKind kind))
                    {
                        continue;
                    }

                    category = AlmanacCategory.PowerUp;
                    icon = settings != null ? settings.IconFor(kind) : null;
                    // The slot's own line with the asset's numbers, so the page can't disagree with it.
                    what = PowerUpStrings.Description(kind, settings);
                }
                else
                {
                    continue;
                }

                string path = $"{AlmanacEntriesFolder}/{(category == AlmanacCategory.Hazard ? "Hazard" : "PowerUp")}_{pair.Key.Replace("Hazard_", string.Empty)}.asset";
                var entry = AssetDatabase.LoadAssetAtPath<AlmanacEntry>(path);
                if (entry == null)
                {
                    entry = ScriptableObject.CreateInstance<AlmanacEntry>();
                    AssetDatabase.CreateAsset(entry, path);
                }

                var so = new SerializedObject(entry);
                so.FindProperty("_category").intValue = (int)category;
                so.FindProperty("_displayName").stringValue = card.Title;
                so.FindProperty("_icon").objectReferenceValue = PortraitOr(entry, icon);
                so.FindProperty("_description").stringValue = what + "\n" + string.Format(LessonStrings.CardTipFormat, card.Tip);
                so.FindProperty("_personality").stringValue = AlmanacLines.TryGetValue(pair.Value, out string own) ? own : card.Line;
                so.ApplyModifiedPropertiesWithoutUndo();
                made.Add(entry);
            }

            // A page for each tower that has none yet (the Trap-Jaw and Matabele Ants came after Adam's Build
            // Almanac last ran). Made the way his builder makes them: the name and words come from the TowerData,
            // and the personality line is left for him to write. A page that exists is never touched.
            foreach (string guid in AssetDatabase.FindAssets("t:TowerData", new[] { TowerDataFolder }))
            {
                var tower = AssetDatabase.LoadAssetAtPath<TowerData>(AssetDatabase.GUIDToAssetPath(guid));
                string towerPath = tower != null ? $"{AlmanacEntriesFolder}/Tower_{tower.name}.asset" : null;
                if (towerPath == null || AssetDatabase.LoadAssetAtPath<AlmanacEntry>(towerPath) != null)
                {
                    continue;
                }

                var towerEntry = ScriptableObject.CreateInstance<AlmanacEntry>();
                AssetDatabase.CreateAsset(towerEntry, towerPath);
                var towerSo = new SerializedObject(towerEntry);
                towerSo.FindProperty("_category").intValue = (int)AlmanacCategory.Tower;
                towerSo.FindProperty("_isBoss").boolValue = false;
                towerSo.FindProperty("_tower").objectReferenceValue = tower;
                towerSo.ApplyModifiedPropertiesWithoutUndo();
                made.Add(towerEntry);
            }

            var catalogueSo = new SerializedObject(catalogue);
            SerializedProperty entries = catalogueSo.FindProperty("_entries");
            foreach (AlmanacEntry entry in made)
            {
                bool listed = false;
                for (int i = 0; i < entries.arraySize; i++)
                {
                    listed |= entries.GetArrayElementAtIndex(i).objectReferenceValue == entry;
                }

                if (!listed)
                {
                    entries.arraySize++;
                    entries.GetArrayElementAtIndex(entries.arraySize - 1).objectReferenceValue = entry;
                }
            }

            catalogueSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // A page's own line where the card's Queen line is a lesson that only makes sense in the moment: the Swarm
        // Frenzy card's line is Royal Decree's slot lesson (approved words, kept), which read as a stray tutorial
        // line in the Almanac.
        private static readonly Dictionary<string, string> AlmanacLines = new Dictionary<string, string>
        {
            ["pu-frenzy"] = "Swarm Frenzy! Every ant bites faster.",
        };

        // A page that already shows its F5 portrait (Almanac > Import Portraits) keeps it; the body or slot sprite
        // is only the icon for a page with no portrait. Without this, a rerun put the body sprites back.
        private static Sprite PortraitOr(AlmanacEntry entry, Sprite fallback)
        {
            Sprite current = entry.Icon;
            bool portrait = current != null
                && AssetDatabase.GetAssetPath(current).StartsWith(AlmanacPortraitImporter.PortraitFolder + "/", StringComparison.Ordinal);
            return portrait ? current : fallback;
        }

        private static readonly HashSet<string> AlphaAlmanacEnemies = new HashSet<string>
        {
            "Enemy_Basic", "Enemy_Scarab", "Enemy_RhinoBeetle", "Enemy_Wasp", "Enemy_RollyPolly", "Enemy_Silverfish",
            "Enemy_MantisSpawn", "Enemy_Centipede", "Enemy_QueenMantis",
        };

        // One Almanac page for a Beta enemy or boss, written like Build Almanac writes its own: the
        // words from the name card, the numbers copied from the prefab (a rerun refreshes them).
        private static AlmanacEntry WriteEnemyEntry(string prefabName, LessonText card, bool boss)
        {
            if (AlphaAlmanacEnemies.Contains(prefabName))
            {
                return null;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyPrefabFolder}/{prefabName}.prefab");
            BasicEnemy enemy = prefab != null ? prefab.GetComponent<BasicEnemy>() : null;
            if (enemy == null)
            {
                return null;
            }

            string path = $"{AlmanacEntriesFolder}/{prefabName}.asset";
            var entry = AssetDatabase.LoadAssetAtPath<AlmanacEntry>(path);
            if (entry == null)
            {
                entry = ScriptableObject.CreateInstance<AlmanacEntry>();
                AssetDatabase.CreateAsset(entry, path);
            }

            SpriteRenderer art = prefab.GetComponentInChildren<SpriteRenderer>(true);
            var stats = new SerializedObject(enemy);
            var so = new SerializedObject(entry);
            so.FindProperty("_category").intValue = (int)AlmanacCategory.Enemy;
            so.FindProperty("_isBoss").boolValue = boss;
            so.FindProperty("_enemyPrefab").objectReferenceValue = prefab;
            so.FindProperty("_displayName").stringValue = card.Title;
            so.FindProperty("_icon").objectReferenceValue = PortraitOr(entry, art != null ? art.sprite : null);
            so.FindProperty("_description").stringValue = card.What + "\n" + string.Format(LessonStrings.CardTipFormat, card.Tip);
            so.FindProperty("_personality").stringValue = card.Line;
            so.FindProperty("_health").doubleValue = stats.FindProperty("_maxHealth").doubleValue;
            so.FindProperty("_damage").intValue = stats.FindProperty("_damage").intValue;
            so.FindProperty("_speed").floatValue = stats.FindProperty("_moveSpeed").floatValue;
            so.ApplyModifiedPropertiesWithoutUndo();
            return entry;
        }

        // ---- The level scenes -----------------------------------------------------------------

        private static void WireLevel(Scene scene, BootCampPlan.Level level, List<(string data, string prefab)> offers)
        {
            // Loaded after the scene opened: opening a scene unloads loose assets.
            var script = AssetDatabase.LoadAssetAtPath<TutorialScript>(ScriptPath(level));
            var waves = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>(WavesPath(level.Id));
            var hazards = AssetDatabase.LoadAssetAtPath<LevelHazardSchedule>(HazardsPath(level.Id));
            var powerUps = AssetDatabase.LoadAssetAtPath<PowerUpSettings>(PowerUpSettingsPath);

            LevelRun run = AlphaRunFrameBuilder.FindInScene<LevelRun>(scene);
            Camera camera = AlphaRunFrameBuilder.FindInScene<Camera>(scene);
            if (run == null || script == null || waves == null)
            {
                Debug.LogError($"[BootCamp] {level.Short}: the scene has no Level Run, or its lessons or waves are missing; run the Alpha builders first.");
                return;
            }

            HoneydewWallet wallet = AlphaRunFrameBuilder.FindInScene<HoneydewWallet>(scene);
            if (wallet != null)
            {
                var walletSo = new SerializedObject(wallet);
                walletSo.FindProperty("_startingHoneydew").intValue = level.StartHoneydew;
                walletSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EnemySpawner spawner = AlphaRunFrameBuilder.FindInScene<EnemySpawner>(scene);
            if (spawner != null)
            {
                var spawnerSo = new SerializedObject(spawner);
                spawnerSo.FindProperty("activeMapId").stringValue = level.Id;
                spawnerSo.FindProperty("activeMapConfigOverride").objectReferenceValue = waves;
                spawnerSo.ApplyModifiedPropertiesWithoutUndo();
            }

            HazardScheduler scheduler = AlphaRunFrameBuilder.FindInScene<HazardScheduler>(scene);
            if (scheduler != null && hazards != null)
            {
                var schedulerSo = new SerializedObject(scheduler);
                schedulerSo.FindProperty("_schedule").objectReferenceValue = hazards;
                schedulerSo.ApplyModifiedPropertiesWithoutUndo();
            }

            LevelPowerUps levelPowerUps = AlphaRunFrameBuilder.FindInScene<LevelPowerUps>(scene);
            if (levelPowerUps != null && powerUps != null)
            {
                var powerUpsSo = new SerializedObject(levelPowerUps);
                powerUpsSo.FindProperty("_settings").objectReferenceValue = powerUps;
                powerUpsSo.FindProperty("_dropChanceOverride").floatValue = level.DropChance;
                powerUpsSo.ApplyModifiedPropertiesWithoutUndo();
            }

            TowerPlacer placer = AlphaRunFrameBuilder.FindInScene<TowerPlacer>(scene);
            if (placer != null)
            {
                SetOffers(placer, offers);
            }

            TutorialRunner runner = AlphaRunFrameBuilder.FindInScene<TutorialRunner>(scene);
            if (runner == null)
            {
                runner = new GameObject("Tutorial").AddComponent<TutorialRunner>();
                SceneManager.MoveGameObjectToScene(runner.gameObject, scene);
            }

            var so = new SerializedObject(runner);
            so.FindProperty("_script").objectReferenceValue = script;
            so.FindProperty("_run").objectReferenceValue = run;
            so.FindProperty("_worldCamera").objectReferenceValue = camera;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Every tower on offer, in the Meadow's order, so the shop bar has the same eight cards in every level.
        private static void SetOffers(TowerPlacer placer, List<(string data, string prefab)> offers)
        {
            var so = new SerializedObject(placer);
            SerializedProperty list = so.FindProperty("_offers");
            list.arraySize = offers.Count;
            for (int i = 0; i < offers.Count; i++)
            {
                SerializedProperty offer = list.GetArrayElementAtIndex(i);
                offer.FindPropertyRelative("Data").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TowerData>(offers[i].data);
                offer.FindPropertyRelative("Prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Tower>(offers[i].prefab);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Scenes load by name only when they are on the Build Settings list, in the Editor too.
        private static void EnsureInBuildSettings(params string[] scenePaths)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool changed = false;
            foreach (string path in scenePaths)
            {
                if (!scenes.Exists(s => s.path == path))
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                    changed = true;
                }
            }

            if (changed)
            {
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        // ---- The UI scene ---------------------------------------------------------------------

        private static void WireUi(Scene scene, Sprite ring)
        {
            int layer = LayerMask.NameToLayer("UI");
            Canvas canvas = AlphaRunFrameBuilder.FindInScene<Canvas>(scene);
            if (canvas == null)
            {
                Debug.LogError("The UI scene has no Canvas; run Build Run Frame first.");
                return;
            }

            TutorialHud hud = AlphaRunFrameBuilder.FindInScene<TutorialHud>(scene);
            GameObject box;
            TextMeshProUGUI line;
            Image pointer;
            if (hud == null)
            {
                var root = new GameObject("Tutorial", typeof(RectTransform));
                root.layer = layer;
                root.transform.SetParent(canvas.transform, worldPositionStays: false);
                AlphaRunFrameBuilder.Stretch((RectTransform)root.transform, Vector2.zero);

                Image back = AlphaRunFrameBuilder.MakeImage(root.transform, "Queen Line", BoxColor, layer);
                back.raycastTarget = false;
                box = back.gameObject;

                TextMeshProUGUI speaker = AlphaRunFrameBuilder.MakeText(back.transform, "Speaker", LessonStrings.Speaker, (int)HudLayoutBuilder.MinReadable,
                    TextAlignmentOptions.TopLeft, layer);
                speaker.color = SpeakerColor;
                speaker.fontStyle = FontStyles.Bold;
                AlphaRunFrameBuilder.Anchor(speaker.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(240f, 26f));

                line = AlphaRunFrameBuilder.MakeText(back.transform, "Line", string.Empty, 26, TextAlignmentOptions.Center, layer);
                line.name = "Line";

                pointer = AlphaRunFrameBuilder.MakeImage(root.transform, "Pointer", RingColor, layer);
                pointer.raycastTarget = false;

                hud = root.AddComponent<TutorialHud>();
            }
            else
            {
                var hudSo = new SerializedObject(hud);
                box = (GameObject)hudSo.FindProperty("_lineBox").objectReferenceValue;
                line = (TextMeshProUGUI)hudSo.FindProperty("_lineText").objectReferenceValue;
                pointer = ((RectTransform)hudSo.FindProperty("_pointer").objectReferenceValue).GetComponent<Image>();
            }

            // The lesson draws over the HUD and the shop, but under the pause and result panels.
            hud.transform.SetAsLastSibling();
            PauseMenu pause = AlphaRunFrameBuilder.FindInScene<PauseMenu>(scene);
            if (pause != null && pause.transform.parent == canvas.transform)
            {
                hud.transform.SetSiblingIndex(pause.transform.GetSiblingIndex());
            }

            RectTransform boxRect = (RectTransform)box.transform;
            AlphaRunFrameBuilder.Anchor(boxRect, new Vector2(0.5f, 1f), new Vector2(0f, BoxTopOffset), BoxSize);
            // AX 5 (12-08): the speaker's name was 20; nothing under 21 at 1080.
            Transform speakerName = box.transform.Find("Speaker");
            if (speakerName != null && speakerName.TryGetComponent(out TMP_Text speakerText) && speakerText.fontSize < HudLayoutBuilder.MinReadable)
            {
                speakerText.fontSize = HudLayoutBuilder.MinReadable;
            }
            line.textWrappingMode = TextWrappingModes.Normal;
            line.alignment = TextAlignmentOptions.Center;
            line.rectTransform.anchorMin = Vector2.zero;
            line.rectTransform.anchorMax = Vector2.one;
            line.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            line.rectTransform.offsetMin = new Vector2(24f, 8f);
            line.rectTransform.offsetMax = new Vector2(-72f, -28f);
            // A long line wraps to two rows; it shrinks to stay under the speaker's name.
            line.enableAutoSizing = true;
            line.fontSizeMin = HudLayoutBuilder.MinReadable; // AX 5: nothing under 21 at 1080
            line.fontSizeMax = 26f;

            // A small ring at the box's right end that drains while a lesson counts down to move on.
            Transform timerTransform = box.transform.Find("Read Timer");
            Image readTimer = timerTransform != null ? timerTransform.GetComponent<Image>() : null;
            if (readTimer == null)
            {
                readTimer = AlphaRunFrameBuilder.MakeImage(box.transform, "Read Timer", SpeakerColor, layer);
            }

            readTimer.raycastTarget = false;
            readTimer.sprite = ring;
            readTimer.color = SpeakerColor;
            readTimer.type = Image.Type.Filled;
            readTimer.fillMethod = Image.FillMethod.Radial360;
            readTimer.fillOrigin = (int)Image.Origin360.Top;
            readTimer.fillClockwise = false;
            readTimer.fillAmount = 1f;
            AlphaRunFrameBuilder.Anchor(readTimer.rectTransform, new Vector2(1f, 0.5f), new Vector2(-32f, -6f), new Vector2(38f, 38f));
            readTimer.gameObject.SetActive(false);

            pointer.sprite = ring;
            pointer.color = RingColor;
            AlphaRunFrameBuilder.Anchor(pointer.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132f, 132f));
            pointer.gameObject.SetActive(false);
            box.SetActive(false);

            NextWaveButton next = AlphaRunFrameBuilder.FindInScene<NextWaveButton>(scene);
            HoneydewLabel honeydew = AlphaRunFrameBuilder.FindInScene<HoneydewLabel>(scene);
            QueenHealthBar queenBar = AlphaRunFrameBuilder.FindInScene<QueenHealthBar>(scene);
            TowerCardPanel card = AlphaRunFrameBuilder.FindInScene<TowerCardPanel>(scene);
            TowerShopManager shop = AlphaRunFrameBuilder.FindInScene<TowerShopManager>(scene);

            Object upgrade = null;
            Object sell = null;
            Object burrow = null;
            Object order = null;
            if (card != null)
            {
                var cardSo = new SerializedObject(card);
                var upgradeButton = cardSo.FindProperty("_upgrade").objectReferenceValue as Button;
                var sellButton = cardSo.FindProperty("_sell").objectReferenceValue as Button;
                upgrade = upgradeButton != null ? upgradeButton.transform : null;
                sell = sellButton != null ? sellButton.transform : null;
                var burrowButton = cardSo.FindProperty("_burrow").objectReferenceValue as Button;
                burrow = burrowButton != null ? burrowButton.transform : null;
                SerializedProperty orders = cardSo.FindProperty("_orderButtons");
                var orderButton = orders != null && orders.arraySize > 0 ? orders.GetArrayElementAtIndex(0).objectReferenceValue as Button : null;
                order = orderButton != null ? orderButton.transform : null;
            }

            var so = new SerializedObject(hud);
            so.FindProperty("_lineBox").objectReferenceValue = box;
            so.FindProperty("_lineText").objectReferenceValue = line;
            so.FindProperty("_readTimer").objectReferenceValue = readTimer;
            so.FindProperty("_pointer").objectReferenceValue = pointer.rectTransform;
            so.FindProperty("_nextWaveButton").objectReferenceValue = next != null ? next.transform : null;
            so.FindProperty("_honeydew").objectReferenceValue = honeydew != null ? honeydew.transform : null;
            so.FindProperty("_queenBar").objectReferenceValue = queenBar != null ? queenBar.transform : null;
            so.FindProperty("_upgradeButton").objectReferenceValue = upgrade;
            so.FindProperty("_sellButton").objectReferenceValue = sell;
            so.FindProperty("_shopCards").objectReferenceValue = shop != null ? shop.shopContainer : null;
            so.FindProperty("_burrowButton").objectReferenceValue = burrow;
            so.FindProperty("_orderButton").objectReferenceValue = order;
            PowerUpSlotPanel slot = AlphaRunFrameBuilder.FindInScene<PowerUpSlotPanel>(scene);
            so.FindProperty("_powerUpSlot").objectReferenceValue = slot != null ? slot.transform : null;
            so.FindProperty("_hudRoot").objectReferenceValue = canvas.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            WireLessonUi(scene, hud.transform, ring, layer);
        }

        // ---- The lesson pieces of the UI scene ------------------------------------------------

        // Everything here hangs under the Tutorial root (stretched over the canvas) and is anchored
        // inside the map window; the HUD layout pass may move it.
        private static void WireLessonUi(Scene scene, Transform root, Sprite ring, int layer)
        {
            WireDirector(scene, root, layer);
            EnsureCoachMark(root, ring, layer);
            WireHoverBox(root, layer);
            WireNameCard(root, layer);
            AttachTips(scene);
        }

        private static void WireDirector(Scene scene, Transform root, int layer)
        {
            RectTransform holder = AlphaRunFrameBuilder.EnsureStretchedChild(root, "Lesson Director", layer);
            LessonDirector director = holder.GetComponent<LessonDirector>();
            if (director == null)
            {
                director = holder.gameObject.AddComponent<LessonDirector>();
            }

            Image objective = EnsureImage(holder, "Objective", BoxColor, layer);
            objective.raycastTarget = false;
            AlphaRunFrameBuilder.Anchor(objective.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -270f), new Vector2(760f, 78f));
            TextMeshProUGUI objectiveText = EnsureText(objective.transform, "Objective Text", 26, TextAlignmentOptions.Center, layer);
            objectiveText.color = SpeakerColor;
            objectiveText.fontStyle = FontStyles.Bold;
            objectiveText.text = LessonStrings.Objective;
            AlphaRunFrameBuilder.Anchor(objectiveText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(740f, 36f));
            TextMeshProUGUI objectiveWaves = EnsureText(objective.transform, "Objective Waves", (int)HudLayoutBuilder.MinReadable, TextAlignmentOptions.Center, layer);
            AlphaRunFrameBuilder.Anchor(objectiveWaves.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(740f, 28f));

            Image hint = EnsureImage(holder, "Loss Hint", BoxColor, layer);
            hint.raycastTarget = false;
            AlphaRunFrameBuilder.Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, BottomBar + 20f), new Vector2(900f, 60f));
            TextMeshProUGUI hintText = EnsureText(hint.transform, "Hint Text", 24, TextAlignmentOptions.Center, layer);
            AlphaRunFrameBuilder.Stretch(hintText.rectTransform, new Vector2(16f, 6f));

            objective.gameObject.SetActive(false);
            hint.gameObject.SetActive(false);

            var so = new SerializedObject(director);
            so.FindProperty("_speech").objectReferenceValue = AlphaRunFrameBuilder.FindInScene<WaveDescriptionLabel>(scene);
            so.FindProperty("_objectiveBox").objectReferenceValue = objective.gameObject;
            so.FindProperty("_objectiveText").objectReferenceValue = objectiveText;
            so.FindProperty("_objectiveWaves").objectReferenceValue = objectiveWaves;
            so.FindProperty("_hintBox").objectReferenceValue = hint.gameObject;
            so.FindProperty("_hintText").objectReferenceValue = hintText;
            so.FindProperty("_objectiveSeconds").floatValue = 4f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Adds (or refreshes) a coach mark under <paramref name="parent"/>, which must sit on a
        /// screen-space overlay canvas. The UI scene gets one here; another scene's builder (Home, the
        /// world map) can call this for its own canvas.
        /// </summary>
        internal static CoachMark EnsureCoachMark(Transform parent, Sprite ring, int layer)
        {
            RectTransform holder = AlphaRunFrameBuilder.EnsureStretchedChild(parent, "Coach Mark", layer);
            CoachMark mark = holder.GetComponent<CoachMark>();
            if (mark == null)
            {
                mark = holder.gameObject.AddComponent<CoachMark>();
            }

            Image ringImage = EnsureImage(holder, "Ring", RingColor, layer);
            ringImage.sprite = ring;
            ringImage.raycastTarget = false;
            AlphaRunFrameBuilder.Anchor(ringImage.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132f, 132f));

            Image bubble = EnsureImage(holder, "Bubble", CardColor, layer);
            AlphaRunFrameBuilder.Anchor(bubble.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, MapCentreY), new Vector2(520f, 92f));
            Button close = bubble.GetComponent<Button>();
            if (close == null)
            {
                close = bubble.gameObject.AddComponent<Button>();
            }

            close.targetGraphic = bubble;
            close.transition = Selectable.Transition.None;
            TextMeshProUGUI text = EnsureText(bubble.transform, "Text", 22, TextAlignmentOptions.Center, layer);
            text.textWrappingMode = TextWrappingModes.Normal;
            AlphaRunFrameBuilder.Stretch(text.rectTransform, new Vector2(18f, 10f));

            ringImage.gameObject.SetActive(false);
            bubble.gameObject.SetActive(false);

            var so = new SerializedObject(mark);
            so.FindProperty("_bubble").objectReferenceValue = bubble.rectTransform;
            so.FindProperty("_text").objectReferenceValue = text;
            so.FindProperty("_ring").objectReferenceValue = ringImage.rectTransform;
            so.FindProperty("_close").objectReferenceValue = close;
            so.ApplyModifiedPropertiesWithoutUndo();
            return mark;
        }

        private static void WireHoverBox(Transform root, int layer)
        {
            RectTransform holder = AlphaRunFrameBuilder.EnsureStretchedChild(root, "Hover Tip", layer);
            HoverTipBox box = holder.GetComponent<HoverTipBox>();
            if (box == null)
            {
                box = holder.gameObject.AddComponent<HoverTipBox>();
            }

            Image back = EnsureImage(holder, "Box", CardColor, layer);
            back.raycastTarget = false;
            AlphaRunFrameBuilder.Anchor(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, MapCentreY), new Vector2(460f, 56f));
            TextMeshProUGUI text = EnsureText(back.transform, "Text", (int)HudLayoutBuilder.MinReadable, TextAlignmentOptions.Center, layer);
            text.textWrappingMode = TextWrappingModes.Normal;
            AlphaRunFrameBuilder.Stretch(text.rectTransform, new Vector2(12f, 6f));
            back.gameObject.SetActive(false);

            var so = new SerializedObject(box);
            so.FindProperty("_box").objectReferenceValue = back.rectTransform;
            so.FindProperty("_text").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireNameCard(Transform root, int layer)
        {
            RectTransform holder = AlphaRunFrameBuilder.EnsureStretchedChild(root, "Name Card", layer);
            holder.SetAsLastSibling();
            NameCardPanel panel = holder.GetComponent<NameCardPanel>();
            if (panel == null)
            {
                panel = holder.gameObject.AddComponent<NameCardPanel>();
            }

            Image card = EnsureImage(holder, "Card", CardColor, layer);
            AlphaRunFrameBuilder.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, MapCentreY), new Vector2(620f, 260f));
            Button close = card.GetComponent<Button>();
            if (close == null)
            {
                close = card.gameObject.AddComponent<Button>();
            }

            close.targetGraphic = card;
            close.transition = Selectable.Transition.None;

            Image art = EnsureImage(card.transform, "Art", Color.white, layer);
            art.raycastTarget = false;
            art.preserveAspect = true;
            AlphaRunFrameBuilder.Anchor(art.rectTransform, new Vector2(0f, 0.5f), new Vector2(28f, 8f), new Vector2(140f, 140f));

            TextMeshProUGUI title = EnsureText(card.transform, "Title", 32, TextAlignmentOptions.TopLeft, layer);
            title.color = SpeakerColor;
            title.fontStyle = FontStyles.Bold;
            AlphaRunFrameBuilder.Anchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(196f, -22f), new Vector2(400f, 42f));

            TextMeshProUGUI what = EnsureText(card.transform, "What", 22, TextAlignmentOptions.TopLeft, layer);
            what.textWrappingMode = TextWrappingModes.Normal;
            AlphaRunFrameBuilder.Anchor(what.rectTransform, new Vector2(0f, 1f), new Vector2(196f, -72f), new Vector2(400f, 86f));

            TextMeshProUGUI tip = EnsureText(card.transform, "Tip", (int)HudLayoutBuilder.MinReadable, TextAlignmentOptions.TopLeft, layer);
            tip.color = SpeakerColor;
            tip.textWrappingMode = TextWrappingModes.Normal;
            AlphaRunFrameBuilder.Anchor(tip.rectTransform, new Vector2(0f, 1f), new Vector2(196f, -162f), new Vector2(400f, 58f));

            TextMeshProUGUI go = EnsureText(card.transform, "Continue", (int)HudLayoutBuilder.MinReadable, TextAlignmentOptions.BottomRight, layer);
            go.text = LessonStrings.CardContinue;
            go.color = new Color(1f, 1f, 1f, 0.7f);
            AlphaRunFrameBuilder.Anchor(go.rectTransform, new Vector2(1f, 0f), new Vector2(-18f, 8f), new Vector2(260f, 26f));

            card.gameObject.SetActive(false);

            var so = new SerializedObject(panel);
            so.FindProperty("_panel").objectReferenceValue = card.gameObject;
            so.FindProperty("_art").objectReferenceValue = art;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_what").objectReferenceValue = what;
            so.FindProperty("_tip").objectReferenceValue = tip;
            so.FindProperty("_close").objectReferenceValue = close;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // One-line tooltips on the HUD pieces that exist in the scene. A piece gets one only when it
        // (or its button) already draws something the mouse can be over; nothing is moved.
        internal static void AttachTips(Scene scene)
        {
            Tip(AlphaRunFrameBuilder.FindInScene<HoneydewLabel>(scene), "tip-honeydew");
            Tip(AlphaRunFrameBuilder.FindInScene<QueenHealthBar>(scene), "tip-queen");
            Tip(AlphaRunFrameBuilder.FindInScene<WaveLabel>(scene), "tip-wave");
            Tip(AlphaRunFrameBuilder.FindInScene<NextWaveButton>(scene), "tip-next-wave");
            Tip(AlphaRunFrameBuilder.FindInScene<PowerUpSlotPanel>(scene), "tip-slot", "_button");
            Tip(AlphaRunFrameBuilder.FindInScene<ChosenKingdomBadge>(scene), "tip-kingdom");
            Tip(AlphaRunFrameBuilder.FindInScene<AlmanacPanel>(scene), "tip-almanac", "_button");

            TowerCardPanel card = AlphaRunFrameBuilder.FindInScene<TowerCardPanel>(scene);
            if (card != null)
            {
                Tip(card, "tip-upgrade", "_upgrade");
                Tip(card, "tip-sell", "_sell");
                Tip(card, "tip-burrow", "_burrow");
                SerializedProperty orders = new SerializedObject(card).FindProperty("_orderButtons");
                for (int i = 0; orders != null && i < orders.arraySize; i++)
                {
                    Tip(orders.GetArrayElementAtIndex(i).objectReferenceValue as Component, "tip-order");
                }
            }

            foreach ((string name, string key) in new[]
                     {
                         ("Speed Button", "tip-speed"), ("Help Button", "tip-help"), ("Pause Button", "tip-pause"),
                         ("Objective Block", "tip-objective"), (BootCampPlan.TrackerBlock, "tip-tracker"),
                         (BootCampPlan.ForecastBlock, "tip-forecast"), ("Counter Triangle", "tip-triangle"),
                         ("Buffs Block", "tip-buffs"), ("Burrow All Button", "tip-burrow-all"),
                     })
            {
                Tip(FindByName(scene, name), key);
            }
        }

        // The tooltip goes on the object a serialized field of the piece points at (its button), or on the piece itself.
        private static void Tip(Component piece, string key, string field = null)
        {
            if (piece == null)
            {
                return;
            }

            Component target = piece;
            if (field != null)
            {
                SerializedProperty property = new SerializedObject(piece).FindProperty(field);
                target = property != null ? property.objectReferenceValue as Component : null;
                if (target == null)
                {
                    return;
                }
            }

            Graphic graphic = target.GetComponent<Graphic>();
            if (graphic == null)
            {
                return;
            }

            graphic.raycastTarget = true;
            HoverTip tip = target.GetComponent<HoverTip>();
            if (tip == null)
            {
                tip = target.gameObject.AddComponent<HoverTip>();
            }

            tip.Key = key;
            EditorUtility.SetDirty(tip);
        }

        private static Component FindByName(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
                {
                    if (rect.name == name)
                    {
                        return rect;
                    }
                }
            }

            return null;
        }

        private static Image EnsureImage(Transform parent, string name, Color color, int layer)
        {
            Transform existing = parent.Find(name);
            Image image = existing != null ? existing.GetComponent<Image>() : null;
            if (image == null)
            {
                image = AlphaRunFrameBuilder.MakeImage(parent, name, color, layer);
            }

            image.color = color;
            return image;
        }

        private static TextMeshProUGUI EnsureText(Transform parent, string name, int size, TextAlignmentOptions alignment, int layer)
        {
            Transform existing = parent.Find(name);
            TextMeshProUGUI text = existing != null ? existing.GetComponent<TextMeshProUGUI>() : null;
            if (text == null)
            {
                text = AlphaRunFrameBuilder.MakeText(parent, name, string.Empty, size, alignment, layer);
            }

            text.fontSize = size;
            text.alignment = alignment;
            return text;
        }

        // A soft gold ring, drawn once into a PNG so it imports like any other sprite.
        private static Sprite EnsureRingSprite()
        {
            AlphaCoreLoopBuilder.EnsureFolder(TutorialArtFolder);
            if (!File.Exists(RingPath))
            {
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float centre = (size - 1) / 2f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre));
                        // Solid between radius 52 and 60, with a pixel of soft edge each side.
                        float alpha = Mathf.Clamp01(Mathf.Min(d - 51f, 61f - d));
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }

                File.WriteAllBytes(RingPath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(RingPath, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(RingPath);
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(RingPath);
        }

        // ---- Report ---------------------------------------------------------------------------

        // Opens the saved scenes again and says what they hold, so a batch log shows the truth.
        private static void Report()
        {
            foreach (BootCampPlan.Level level in BootCampPlan.Levels)
            {
                var script = AssetDatabase.LoadAssetAtPath<TutorialScript>(ScriptPath(level));
                var waves = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>(WavesPath(level.Id));
                var hazards = AssetDatabase.LoadAssetAtPath<LevelHazardSchedule>(HazardsPath(level.Id));
                string data = $"lessons {(script != null ? script.Steps.Count : -1)}, locked {(script != null ? script.Locked.Count : -1)}, "
                              + $"waves {(waves != null ? waves.waves.Count : -1)}, hazards {(hazards != null ? hazards.Entries.Count : -1)}";

                Scene scene = EditorSceneManager.OpenScene(GameplayPath(level.Id), OpenSceneMode.Single);
                TutorialRunner runner = AlphaRunFrameBuilder.FindInScene<TutorialRunner>(scene);
                TowerPlacer placer = AlphaRunFrameBuilder.FindInScene<TowerPlacer>(scene);
                HoneydewWallet wallet = AlphaRunFrameBuilder.FindInScene<HoneydewWallet>(scene);
                bool scripted = runner != null && new SerializedObject(runner).FindProperty("_script").objectReferenceValue != null;
                Debug.Log($"[BootCamp] {level.Short} {level.Title}: {data}; runner {(scripted ? "wired" : "MISSING")}, "
                          + $"offers {(placer != null ? new SerializedObject(placer).FindProperty("_offers").arraySize : -1)}, "
                          + $"start Honeydew {(wallet != null ? new SerializedObject(wallet).FindProperty("_startingHoneydew").intValue : -1)}.");
            }

            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            TutorialHud hud = AlphaRunFrameBuilder.FindInScene<TutorialHud>(ui);
            string uiText = "hud MISSING";
            if (hud != null)
            {
                var so = new SerializedObject(hud);
                var missing = new List<string>();
                foreach (string field in new[]
                         {
                             "_lineBox", "_lineText", "_readTimer", "_pointer", "_nextWaveButton", "_honeydew", "_queenBar",
                             "_upgradeButton", "_sellButton", "_burrowButton", "_orderButton", "_powerUpSlot", "_hudRoot", "_shopCards",
                         })
                {
                    if (so.FindProperty(field).objectReferenceValue == null)
                    {
                        missing.Add(field);
                    }
                }

                uiText = missing.Count == 0 ? "hud wired" : "hud missing " + string.Join(", ", missing);
            }

            int tips = 0;
            foreach (GameObject root in ui.GetRootGameObjects())
            {
                tips += root.GetComponentsInChildren<HoverTip>(true).Length;
            }

            Debug.Log($"[BootCamp] UI: {uiText}; director {Has<LessonDirector>(ui)}, name card {Has<NameCardPanel>(ui)}, "
                      + $"coach mark {Has<CoachMark>(ui)}, hover box {Has<HoverTipBox>(ui)}, tooltips {tips}.");
        }

        private static string Has<T>(Scene scene) where T : Component
        {
            return AlphaRunFrameBuilder.FindInScene<T>(scene) != null ? "present" : "MISSING";
        }
    }
}
