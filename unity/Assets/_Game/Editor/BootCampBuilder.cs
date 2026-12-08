using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Boot Camp B1, First Dig (docs/TUTORIAL_PLAN.md). Turns L00 into the first Boot Camp level:
    /// three waves of Basics and Scarabs with no hazards, 200 Honeydew to start, a shop of just the
    /// Ant and the Bullet Ant, and a <see cref="TutorialRunner"/> that plays the Queen's twelve lessons.
    /// In the UI scene it adds the lesson box and the pointer ring.
    /// </summary>
    /// <remarks>
    /// Safe to run again: the lesson asset is rewritten from the list below, scene objects are found
    /// by component and only their references refreshed. Run it after the Alpha builders, since a
    /// rerun of Build Home and Levels copies L00 from the template again.
    /// </remarks>
    internal static class BootCampBuilder
    {
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";
        private const string B1ScenePath = "Assets/_Game/Scenes/Levels/L00_TutorialHill/L00_TutorialHill_Gameplay.unity";
        private const string B1WavesPath = "Assets/_Game/Features/Enemies/Data/L00_TutorialHill_Waves.asset";
        private const string B1HazardsPath = "Assets/_Game/Features/Hazards/Data/L00_TutorialHill_Hazards.asset";
        private const string TutorialDataFolder = "Assets/_Game/Features/Tutorial/Data";
        private const string TutorialArtFolder = "Assets/_Game/Features/Tutorial/Art";
        private const string B1ScriptPath = TutorialDataFolder + "/B1_FirstDig_Tutorial.asset";
        private const string RingPath = TutorialArtFolder + "/TutorialRing.png";
        private const string AntPath = "Assets/_Game/Features/Towers/Data/Ant.asset";
        private const string BulletAntPath = "Assets/_Game/Features/Towers/Data/BulletAnt.asset";
        private const string BasicPath = "Assets/_Game/Features/Enemies/Prefabs/Enemy_Basic.prefab";
        private const string ScarabPath = "Assets/_Game/Features/Enemies/Prefabs/Enemy_Scarab.prefab";

        private const int B1StartingHoneydew = 200;

        // The road runs along y = 0.5 to x = 0.5, then turns down. This cell sits just above it,
        // where an Ant reaches both legs of the first bend.
        private static readonly Vector2 FirstBuildCell = new Vector2(-0.5f, 1.5f);

        private static readonly Color BoxColor = new Color(0.08f, 0.07f, 0.06f, 0.88f);
        private static readonly Color SpeakerColor = new Color(1f, 0.82f, 0.3f, 1f);
        private static readonly Color RingColor = new Color(1f, 0.85f, 0.25f, 1f);
        private static readonly Vector2 BoxSize = new Vector2(880f, 84f);
        // Under the wave counter and the Queen bar, where the wave line sits on other levels (B1 leaves that blank).
        private const float BoxTopOffset = -172f;

        [MenuItem("Tools/Hold the Hill/Boot Camp/Build B1 First Dig")]
        private static void Build()
        {
            // Data first: opening a scene unloads loose ScriptableObjects (see the Unity rules).
            Sprite ring = EnsureRingSprite();
            WriteB1Waves();
            ClearB1Hazards();
            WriteB1Script();
            AssetDatabase.SaveAssets();

            Scene level = EditorSceneManager.OpenScene(B1ScenePath, OpenSceneMode.Single);
            WireB1Level(level);
            EditorSceneManager.MarkSceneDirty(level);
            EditorSceneManager.SaveScene(level);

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
            Build();
        }

        // ---- The lessons ----------------------------------------------------------------------

        private static List<TutorialStep> B1Steps(TowerData ant, TowerData bulletAnt)
        {
            return new List<TutorialStep>
            {
                new TutorialStep
                {
                    Id = "pick-ant", Trigger = TutorialTrigger.Immediately,
                    Line = "Enemies are marching on our hill. Build an Ant: press 1 or click its card.",
                    Target = TutorialTarget.ShopCard, Tower = ant,
                    Done = TutorialDone.PlacementStarted, Gate = true,
                },
                new TutorialStep
                {
                    Id = "place-ant", Trigger = TutorialTrigger.PlacementStarted,
                    Line = "Click a bright square beside the road. Red means you can't build there.",
                    Target = TutorialTarget.MapPoint, WorldPoint = FirstBuildCell,
                    Done = TutorialDone.TowerBuilt, Gate = true,
                },
                // Upgrade before the first fight: a fresh Ant alone can't finish a Basic.
                new TutorialStep
                {
                    Id = "upgrade", Trigger = TutorialTrigger.TowersBuilt, Amount = 1,
                    Line = "One Ant is weak. Click your Ant, then press U to make it stronger.",
                    Target = TutorialTarget.UpgradeFlow,
                    Done = TutorialDone.TowerUpgraded, Gate = true,
                },
                new TutorialStep
                {
                    Id = "second-ant", Trigger = TutorialTrigger.Immediately,
                    Line = "Honeydew left over? Build a second Ant near the bend.",
                    Target = TutorialTarget.ShopCard, Tower = ant,
                    Done = TutorialDone.TowerBuilt, Seconds = 12f,
                },
                new TutorialStep
                {
                    Id = "send-wave", Trigger = TutorialTrigger.Immediately,
                    Line = "Ready? Press Space to send the wave.",
                    Target = TutorialTarget.NextWaveButton,
                    Done = TutorialDone.WaveSent, Gate = true,
                },
                new TutorialStep
                {
                    Id = "honeydew", Trigger = TutorialTrigger.FirstKill,
                    Line = "Each kill pays Honeydew. Spend it on more ants.",
                    Target = TutorialTarget.Honeydew,
                    Done = TutorialDone.Timer, Seconds = 3f,
                },
                new TutorialStep
                {
                    Id = "queen-bar", Trigger = TutorialTrigger.QueenHurt, Wave = 1,
                    Line = "That bar is me. If it empties, the hill falls.",
                    Target = TutorialTarget.QueenBar,
                    Done = TutorialDone.Timer, Seconds = 3.5f,
                },
                new TutorialStep
                {
                    Id = "wave-pay", Trigger = TutorialTrigger.WaveCleared, Wave = 1,
                    Line = "Clearing a wave pays 50 more. Spend it before the next one.",
                    Target = TutorialTarget.Honeydew,
                    Done = TutorialDone.Timer, Seconds = 4f,
                },
                new TutorialStep
                {
                    Id = "scarabs", Trigger = TutorialTrigger.WaveStarted, Wave = 2,
                    Line = "Scarabs! Fast, weak, and many. More ants help more than bigger ones.",
                    Done = TutorialDone.Timer, Seconds = 4f,
                },
                new TutorialStep
                {
                    Id = "sell", Trigger = TutorialTrigger.WaveCleared, Wave = 2,
                    Line = "Ants in the wrong place? Select one and press Sell for 75% back.",
                    Target = TutorialTarget.SellFlow,
                    Done = TutorialDone.TowerSold, Seconds = 8f,
                },
                new TutorialStep
                {
                    Id = "speed", Trigger = TutorialTrigger.WaveStarted, Wave = 3,
                    Line = "Press T to double the speed. Press it again to slow down.",
                    Done = TutorialDone.SpeedToggled, Seconds = 8f,
                },
                new TutorialStep
                {
                    Id = "bullet-ant", Trigger = TutorialTrigger.HoneydewAtLeast, Amount = bulletAnt != null ? bulletAnt.honeydewCost : 100,
                    Line = "The Bullet Ant shoots from far away. Try one on a long straight.",
                    Target = TutorialTarget.ShopCard, Tower = bulletAnt,
                    Done = TutorialDone.Timer, Seconds = 5f,
                },
            };
        }

        private static void WriteB1Script()
        {
            AlphaCoreLoopBuilder.EnsureFolder(TutorialDataFolder);
            var script = AssetDatabase.LoadAssetAtPath<TutorialScript>(B1ScriptPath);
            if (script == null)
            {
                script = ScriptableObject.CreateInstance<TutorialScript>();
                AssetDatabase.CreateAsset(script, B1ScriptPath);
            }

            script.Steps = B1Steps(AssetDatabase.LoadAssetAtPath<TowerData>(AntPath),
                AssetDatabase.LoadAssetAtPath<TowerData>(BulletAntPath));
            EditorUtility.SetDirty(script);
        }

        // ---- Waves and hazards ----------------------------------------------------------------

        private static void WriteB1Waves()
        {
            var waves = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>(B1WavesPath);
            GameObject basic = AssetDatabase.LoadAssetAtPath<GameObject>(BasicPath);
            GameObject scarab = AssetDatabase.LoadAssetAtPath<GameObject>(ScarabPath);
            if (waves == null || basic == null || scarab == null)
            {
                Debug.LogError($"Boot Camp B1 needs {B1WavesPath}, {BasicPath} and {ScarabPath}.");
                return;
            }

            // The Queen's lessons speak between waves, so the wave lines stay blank (blank shows nothing).
            waves.waves = new List<Wave>
            {
                // Three Basics, spaced so one upgraded Ant finishes each before the next arrives.
                MakeWave(1, (basic, 3, 2.6f)),
                MakeWave(2, (basic, 3, 1.2f), (scarab, 8, 0.35f)),
                MakeWave(3, (basic, 3, 1f), (scarab, 5, 0.35f), (basic, 3, 1f), (scarab, 5, 0.35f)),
            };
            EditorUtility.SetDirty(waves);
        }

        private static Wave MakeWave(int number, params (GameObject prefab, int count, float delay)[] groups)
        {
            var wave = new Wave { waveName = $"Wave {number}", waveDescription = string.Empty };
            foreach ((GameObject prefab, int count, float delay) in groups)
            {
                for (int i = 0; i < count; i++)
                {
                    wave.enemies.Add(new EnemySpawnEntry { enemyPrefab = prefab, delayBeforeNext = delay });
                }
            }

            return wave;
        }

        private static void ClearB1Hazards()
        {
            var schedule = AssetDatabase.LoadAssetAtPath<LevelHazardSchedule>(B1HazardsPath);
            if (schedule != null && schedule.Entries.Count > 0)
            {
                schedule.Entries.Clear();
                EditorUtility.SetDirty(schedule);
            }
        }

        // ---- The level scene ------------------------------------------------------------------

        private static void WireB1Level(Scene scene)
        {
            // Loaded after the scene opened: opening a scene unloads loose assets.
            var script = AssetDatabase.LoadAssetAtPath<TutorialScript>(B1ScriptPath);
            var ant = AssetDatabase.LoadAssetAtPath<TowerData>(AntPath);
            var bulletAnt = AssetDatabase.LoadAssetAtPath<TowerData>(BulletAntPath);

            LevelRun run = AlphaRunFrameBuilder.FindInScene<LevelRun>(scene);
            Camera camera = AlphaRunFrameBuilder.FindInScene<Camera>(scene);
            if (run == null)
            {
                Debug.LogError($"{B1ScenePath} has no Level Run; run the Alpha builders first.");
                return;
            }

            HoneydewWallet wallet = AlphaRunFrameBuilder.FindInScene<HoneydewWallet>(scene);
            if (wallet != null)
            {
                var walletSo = new SerializedObject(wallet);
                walletSo.FindProperty("_startingHoneydew").intValue = B1StartingHoneydew;
                walletSo.ApplyModifiedPropertiesWithoutUndo();
            }

            TowerPlacer placer = AlphaRunFrameBuilder.FindInScene<TowerPlacer>(scene);
            if (placer != null)
            {
                KeepOffers(placer, ant, bulletAnt);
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

        // Keeps only the given towers on offer, in that order (so 1 is the Ant and 2 the Bullet Ant).
        private static void KeepOffers(TowerPlacer placer, params TowerData[] keep)
        {
            var so = new SerializedObject(placer);
            SerializedProperty offers = so.FindProperty("_offers");
            var found = new List<(Object data, Object prefab)>();
            foreach (TowerData data in keep)
            {
                for (int i = 0; i < offers.arraySize; i++)
                {
                    SerializedProperty offer = offers.GetArrayElementAtIndex(i);
                    if (offer.FindPropertyRelative("Data").objectReferenceValue == data)
                    {
                        found.Add((data, offer.FindPropertyRelative("Prefab").objectReferenceValue));
                        break;
                    }
                }
            }

            if (found.Count != keep.Length)
            {
                Debug.LogError($"L00's placer lacks one of the Boot Camp B1 towers; offers left as they are ({offers.arraySize}).");
                return;
            }

            offers.arraySize = found.Count;
            for (int i = 0; i < found.Count; i++)
            {
                SerializedProperty offer = offers.GetArrayElementAtIndex(i);
                offer.FindPropertyRelative("Data").objectReferenceValue = found[i].data;
                offer.FindPropertyRelative("Prefab").objectReferenceValue = found[i].prefab;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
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

                TextMeshProUGUI speaker = AlphaRunFrameBuilder.MakeText(back.transform, "Speaker", "The Queen", 20,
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
            line.textWrappingMode = TextWrappingModes.Normal;
            line.alignment = TextAlignmentOptions.Center;
            line.rectTransform.anchorMin = Vector2.zero;
            line.rectTransform.anchorMax = Vector2.one;
            line.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            line.rectTransform.offsetMin = new Vector2(24f, 8f);
            line.rectTransform.offsetMax = new Vector2(-64f, -28f);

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
            if (card != null)
            {
                var cardSo = new SerializedObject(card);
                var upgradeButton = cardSo.FindProperty("_upgrade").objectReferenceValue as Button;
                var sellButton = cardSo.FindProperty("_sell").objectReferenceValue as Button;
                upgrade = upgradeButton != null ? upgradeButton.transform : null;
                sell = sellButton != null ? sellButton.transform : null;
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
            so.ApplyModifiedPropertiesWithoutUndo();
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
            var script = AssetDatabase.LoadAssetAtPath<TutorialScript>(B1ScriptPath);
            var waves = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>(B1WavesPath);
            var hazards = AssetDatabase.LoadAssetAtPath<LevelHazardSchedule>(B1HazardsPath);
            string data = $"lessons {(script != null ? script.Steps.Count : -1)}, waves {(waves != null ? waves.waves.Count : -1)}, "
                          + $"hazards {(hazards != null ? hazards.Entries.Count : -1)}";

            Scene level = EditorSceneManager.OpenScene(B1ScenePath, OpenSceneMode.Single);
            TutorialRunner runner = AlphaRunFrameBuilder.FindInScene<TutorialRunner>(level);
            TowerPlacer placer = AlphaRunFrameBuilder.FindInScene<TowerPlacer>(level);
            HoneydewWallet wallet = AlphaRunFrameBuilder.FindInScene<HoneydewWallet>(level);
            string levelText = $"runner {(runner != null ? "present" : "MISSING")}, "
                               + $"offers {(placer != null ? new SerializedObject(placer).FindProperty("_offers").arraySize : -1)}, "
                               + $"start Honeydew {(wallet != null ? new SerializedObject(wallet).FindProperty("_startingHoneydew").intValue : -1)}";

            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            TutorialHud hud = AlphaRunFrameBuilder.FindInScene<TutorialHud>(ui);
            string uiText = "hud MISSING";
            if (hud != null)
            {
                var so = new SerializedObject(hud);
                var missing = new List<string>();
                foreach (string field in new[] { "_lineBox", "_lineText", "_readTimer", "_pointer", "_nextWaveButton", "_honeydew", "_queenBar", "_upgradeButton", "_sellButton", "_shopCards" })
                {
                    if (so.FindProperty(field).objectReferenceValue == null)
                    {
                        missing.Add(field);
                    }
                }

                uiText = missing.Count == 0 ? "hud wired" : "hud missing " + string.Join(", ", missing);
            }

            Debug.Log($"[BootCamp] B1 First Dig: {data}; {levelText}; {uiText}.");
        }
    }
}
