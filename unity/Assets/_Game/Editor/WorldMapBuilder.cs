using System;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.WorldMap;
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
    /// The World Map: placeholder hex and icon art, the three regions (Garden, Swamp, Dunes) with their
    /// normal and boss wave lists, the hand-made 8 x 6 board, the <c>Hex_Base</c> prefab and the
    /// <c>WorldMap</c> scene (board on the left, side panel on the right). Adds the scene to the Build
    /// Settings list, which writes ProjectSettings/EditorBuildSettings.asset: commit that only with a yes.
    /// </summary>
    /// <remarks>
    /// Safe to run again. The wave lists, the board, the prefab and the scene are rewritten each run
    /// (they are generated). A region keeps its difficulty numbers (health and enemies per step, boss
    /// health) once it exists, so Inspector tuning survives; its name, colour, text and wave lists are
    /// refreshed. Art is drawn once and kept.
    /// </remarks>
    internal static class WorldMapBuilder
    {
        private const string Root = "Assets/_Game/Features/WorldMap";
        private const string ArtFolder = Root + "/Art";
        private const string DataFolder = Root + "/Data";
        private const string PrefabFolder = Root + "/Prefabs";
        private const string HexPrefabPath = PrefabFolder + "/Hex_Base.prefab";
        private const string LayoutPath = DataFolder + "/Map_Handmade.asset";
        private const string ScenePath = "Assets/_Game/Scenes/WorldMap.unity";
        private const string LayoutId = "handmade-v1";

        private const string EnemyFolder = "Assets/_Game/Features/Enemies/Prefabs";
        private const string MeadowWavesPath = "Assets/_Game/Features/Enemies/Data/L01_Meadow_Waves.asset";
        private const string LevelId = "L01_Meadow";

        private const float GapBeforeBoss = 3f; // as AlphaBossesBuilder: a beat between the last escort and the boss

        // Art: 128 px = 1 unit, so a hex drawn with a 64 px corner radius matches HexSize below.
        private const int PixelsPerUnit = 128;
        private const int HexTexture = 128;
        private const int IconTexture = 64;
        private const float HexSize = 0.5f;

        private static readonly Color Background = new Color32(0x14, 0x16, 0x1b, 0xff);
        private static readonly Color PanelColour = new Color(0.1f, 0.11f, 0.14f, 0.94f);
        private static readonly Color DisabledButton = new Color(0.45f, 0.45f, 0.48f, 0.6f);
        private static readonly Color NoteColour = new Color(1f, 0.85f, 0.45f);
        private static readonly Color IconOutline = new Color32(0x1d, 0x1d, 0x1d, 0xff);
        private const float CameraSize = 3.4f;
        private static readonly Vector3 BoardOffset = new Vector3(-1.75f, 0.15f, 0f); // centres the board left of the panel

        private sealed class RegionSpec
        {
            public string Name;
            public string Id;
            public Color Colour;
            public string[] Family;
            public string Boss;
            public string BossName;
            public string EnemiesText;
            public float BossHealthFactor = 1f;
        }

        private static readonly RegionSpec[] Regions =
        {
            new RegionSpec
            {
                Name = "Garden", Id = "garden", Colour = new Color32(0x5f, 0x9a, 0x3c, 0xff),
                Family = new[] { "Enemy_Basic", "Enemy_RollyPolly", "Enemy_MantisSpawn" },
                Boss = "Enemy_QueenMantis", BossName = "Queen Mantis",
                EnemiesText = "Basic, Rolly Polly, Mantis Spawn",
            },
            new RegionSpec
            {
                Name = "Swamp", Id = "swamp", Colour = new Color32(0x3f, 0x7f, 0x74, 0xff),
                Family = new[] { "Enemy_Silverfish", "Enemy_Wasp", "Enemy_Basic" },
                Boss = "Enemy_Centipede", BossName = "Centipede",
                EnemiesText = "Silverfish, Wasp, Basic",
            },
            new RegionSpec
            {
                Name = "Dunes", Id = "dunes", Colour = new Color32(0xc9, 0xa2, 0x5a, 0xff),
                Family = new[] { "Enemy_Scarab", "Enemy_RhinoBeetle" },
                Boss = "Enemy_RhinoBeetle", BossName = "Rhino Brute",
                EnemiesText = "Scarab, Rhino Beetle",
                BossHealthFactor = 3f,
            },
        };

        // The mockup board, 8 columns x 6 rows, odd rows pushed half a hex right (odd-r offset).
        // S Swamp, G Garden, D Dunes, M Moon; '*' marks the region's boss hex. Starts are listed below.
        private static readonly string[] Board =
        {
            "S  S  S  S  S  S  S  M",
            "S  S  S  S* S  D  D  D",
            "S  S  S  S  S  D  D  D",
            "G  G  G  G  D  D  D* D",
            "G  G  G* G  D  D  D  D",
            "G  G  G  G  D  D  D  D",
        };

        private static readonly Vector2Int[] Starts = { new Vector2Int(0, 0), new Vector2Int(0, 5), new Vector2Int(7, 5) };

        [MenuItem("Tools/Hold the Hill/World Map/Build World Map")]
        private static void BuildMenu()
        {
            Build();
        }

        /// <summary>
        /// Batch entry: <c>-executeMethod HoldTheHill.EditorTools.WorldMapBuilder.BuildFromCommandLine</c>.
        /// Builds the World Map, then reruns the Home builder (Campaign button, and the UI scene's Back to map).
        /// </summary>
        public static void BuildFromCommandLine()
        {
            Build();
            AlphaHomeAndLevelsBuilder.BuildHome();
            AssetDatabase.SaveAssets();
        }

        private static void Build()
        {
            AlphaCoreLoopBuilder.EnsureFolder(ArtFolder);
            AlphaCoreLoopBuilder.EnsureFolder(DataFolder);
            AlphaCoreLoopBuilder.EnsureFolder(PrefabFolder);

            DrawArt();
            BuildData();
            BuildHexPrefab();
            AssetDatabase.SaveAssets();

            BuildScene();
            EnsureInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            ReportAfterReload();
            Debug.Log("World Map built: open Bootstrap, press Play, then Campaign on the Home screen.");
        }

        // ---- Art ------------------------------------------------------------------------------

        private static string ArtPath(string name) => $"{ArtFolder}/{name}.png";

        private static void DrawArt()
        {
            const float sqrt3 = 1.7320508f;
            Func<float, float, float, bool> hex = (x, y, r) => Mathf.Abs(x) <= r * sqrt3 / 2f && Mathf.Abs(x) / sqrt3 + Mathf.Abs(y) <= r;

            // A small gap (61 of 64 px) lets the dark background draw the lines between hexes.
            EnsureArt("Hex_Fill", HexTexture, (x, y) => hex(x, y, 61f), withOutline: false);
            EnsureArt("Hex_Outline", HexTexture, (x, y) => hex(x, y, 62f) && !hex(x, y, 54f), withOutline: false);

            EnsureArt("Icon_Flag", IconTexture, (x, y) =>
                (x >= -14f && x <= -9f && y >= -24f && y <= 24f)
                || InTriangle(x, y, new Vector2(-9f, 22f), new Vector2(-9f, 2f), new Vector2(18f, 12f)), withOutline: true);

            EnsureArt("Icon_Skull", IconTexture, (x, y) =>
            {
                bool head = Circle(x, y, 0f, 6f, 17f) || (x >= -10f && x <= 10f && y >= -18f && y <= -4f);
                bool eyes = Circle(x, y, -7f, 6f, 5f) || Circle(x, y, 7f, 6f, 5f);
                bool teeth = y <= -11f && (Mathf.Abs(x) <= 1f || Mathf.Abs(x - 5f) <= 1f || Mathf.Abs(x + 5f) <= 1f);
                return head && !eyes && !teeth;
            }, withOutline: true);

            EnsureArt("Icon_Moon", IconTexture, (x, y) => Circle(x, y, 0f, 0f, 22f) && !Circle(x, y, 9f, 6f, 19f), withOutline: true);
        }

        private static bool Circle(float x, float y, float cx, float cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;

        private static bool InTriangle(float x, float y, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (x - b.x) * (a.y - b.y) - (a.x - b.x) * (y - b.y);
            float d2 = (x - c.x) * (b.y - c.y) - (b.x - c.x) * (y - c.y);
            float d3 = (x - a.x) * (c.y - a.y) - (c.x - a.x) * (y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0;
            bool pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        // White shape (tinted at runtime), anti-aliased by 4 x 4 samples per pixel; icons get a dark rim
        // three pixels wide so they read on any region colour. Coordinates: pixels from the centre, y up.
        private static void EnsureArt(string name, int size, Func<float, float, bool> inside, bool withOutline)
        {
            string path = ArtPath(name);
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path) != null)
            {
                return;
            }

            const int samples = 4;
            const float rim = 3f;
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float white = 0f;
                    float dark = 0f;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float x = px + (sx + 0.5f) / samples - half;
                            float y = py + (sy + 0.5f) / samples - half;
                            if (inside(x, y))
                            {
                                white += 1f;
                                dark += 1f;
                            }
                            else if (withOutline && NearShape(inside, x, y, rim))
                            {
                                dark += 1f;
                            }
                        }
                    }

                    white /= samples * samples;
                    dark /= samples * samples;
                    Color c = withOutline ? Color.Lerp(IconOutline, Color.white, dark > 0f ? white / dark : 0f) : Color.white;
                    c.a = withOutline ? dark : white;
                    pixels[py * size + px] = c;
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            Debug.Log($"Drew {path}.");
        }

        private static bool NearShape(Func<float, float, bool> inside, float x, float y, float radius)
        {
            const int steps = 12;
            for (int i = 0; i < steps; i++)
            {
                float a = i * Mathf.PI * 2f / steps;
                if (inside(x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius) || inside(x + Mathf.Cos(a) * radius * 0.5f, y + Mathf.Sin(a) * radius * 0.5f))
                {
                    return true;
                }
            }
            return false;
        }

        // ---- Data -----------------------------------------------------------------------------

        private static string RegionPath(string name) => $"{DataFolder}/Region_{name}.asset";

        private static void BuildData()
        {
            var meadow = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>(MeadowWavesPath);
            if (meadow == null)
            {
                Debug.LogError($"{MeadowWavesPath} is missing; run Build Home and Levels and Build Bosses first.");
                return;
            }

            var regions = new Dictionary<char, RegionData>();
            foreach (RegionSpec spec in Regions)
            {
                GameObject[] family = Array.ConvertAll(spec.Family, LoadEnemy);
                GameObject boss = LoadEnemy(spec.Boss);
                if (Array.Exists(family, p => p == null) || boss == null)
                {
                    Debug.LogError($"{spec.Name}: an enemy prefab is missing under {EnemyFolder}.");
                    return;
                }

                List<Wave> normal = RegionWaves(meadow, family);
                List<Wave> withBoss = RegionWaves(meadow, family);
                AppendBoss(withBoss, boss, spec.BossName);

                MapWaveDataSO normalAsset = WriteWaves($"{DataFolder}/Waves_{spec.Name}.asset", spec.Name, normal);
                MapWaveDataSO bossAsset = WriteWaves($"{DataFolder}/Waves_{spec.Name}_Boss.asset", spec.Name + "_Boss", withBoss);
                regions[spec.Name[0]] = WriteRegion(spec, normalAsset, bossAsset);
            }

            WriteLayout(regions);
        }

        private static GameObject LoadEnemy(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{name}.prefab");

        // A copy of the Meadow waves: the Queen Mantis taken out, and each Meadow enemy type swapped for
        // one family member (types mapped in first-seen order, cycling through the family), so a wave of
        // one type stays a wave of one type. Delays kept. Descriptions go back to the default (hidden),
        // since Meadow's name enemies this region does not have.
        private static List<Wave> RegionWaves(MapWaveDataSO meadow, GameObject[] family)
        {
            var result = new List<Wave>(meadow.waves.Count);
            var swap = new Dictionary<GameObject, GameObject>();
            foreach (Wave source in meadow.waves)
            {
                var wave = new Wave { waveName = source.waveName, waveDescription = Wave.DefaultWaveDescription };
                foreach (EnemySpawnEntry entry in source.enemies)
                {
                    if (entry == null || entry.enemyPrefab == null || entry.enemyPrefab.GetComponent<QueenMantisBoss>() != null)
                    {
                        continue;
                    }

                    wave.enemies.Add(new EnemySpawnEntry
                    {
                        enemyPrefab = Swap(swap, entry.enemyPrefab, family),
                        delayBeforeNext = entry.delayBeforeNext,
                    });
                }
                result.Add(wave);
            }
            return result;
        }

        private static GameObject Swap(Dictionary<GameObject, GameObject> swap, GameObject meadowType, GameObject[] family)
        {
            if (!swap.TryGetValue(meadowType, out GameObject replacement))
            {
                replacement = family[swap.Count % family.Length];
                swap.Add(meadowType, replacement);
            }
            return replacement;
        }

        private static void AppendBoss(List<Wave> waves, GameObject boss, string bossName)
        {
            Wave last = waves[waves.Count - 1];
            if (last.enemies.Count > 0)
            {
                EnemySpawnEntry before = last.enemies[last.enemies.Count - 1];
                before.delayBeforeNext = Mathf.Max(before.delayBeforeNext, GapBeforeBoss);
            }
            last.enemies.Add(new EnemySpawnEntry { enemyPrefab = boss, delayBeforeNext = 0f });
            last.waveDescription = $"{bossName} incoming!";
        }

        private static MapWaveDataSO WriteWaves(string path, string mapId, List<Wave> waves)
        {
            var asset = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<MapWaveDataSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.mapId = mapId;
            asset.waves = waves;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static RegionData WriteRegion(RegionSpec spec, MapWaveDataSO normal, MapWaveDataSO boss)
        {
            string path = RegionPath(spec.Name);
            var region = AssetDatabase.LoadAssetAtPath<RegionData>(path);
            if (region == null)
            {
                region = ScriptableObject.CreateInstance<RegionData>();
                region.BossHealthFactor = spec.BossHealthFactor; // tuning: written once, then the Inspector's
                AssetDatabase.CreateAsset(region, path);
            }

            region.Id = spec.Id;
            region.DisplayName = spec.Name;
            region.Colour = spec.Colour;
            region.EnemiesText = spec.EnemiesText;
            region.BossName = spec.BossName;
            region.NormalWaves = normal;
            region.BossWaves = boss;
            region.LevelId = LevelId;
            EditorUtility.SetDirty(region);
            return region;
        }

        private static void WriteLayout(Dictionary<char, RegionData> regions)
        {
            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>(LayoutPath);
            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<MapLayout>();
                AssetDatabase.CreateAsset(layout, LayoutPath);
            }

            layout.LayoutId = LayoutId;
            layout.Hexes = new List<HexEntry>();
            for (int row = 0; row < Board.Length; row++)
            {
                string[] cells = Board[row].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                for (int col = 0; col < cells.Length; col++)
                {
                    string cell = cells[col];
                    var entry = new HexEntry { Coord = OffsetToAxial(col, row) };
                    if (cell[0] == 'M')
                    {
                        entry.Kind = HexKind.Moon;
                    }
                    else
                    {
                        entry.Region = regions[cell[0]];
                        entry.Kind = cell.EndsWith("*") ? HexKind.Boss
                            : Array.IndexOf(Starts, new Vector2Int(col, row)) >= 0 ? HexKind.Start
                            : HexKind.Normal;
                    }
                    layout.Hexes.Add(entry);
                }
            }
            EditorUtility.SetDirty(layout);
        }

        // Odd-r offset (odd rows pushed right) to pointy-top axial.
        internal static HexCoord OffsetToAxial(int col, int row) => new HexCoord(col - (row - (row & 1)) / 2, row);

        // ---- Hex prefab -----------------------------------------------------------------------

        private static void BuildHexPrefab()
        {
            var root = new GameObject("Hex_Base");
            HexTile tile = root.AddComponent<HexTile>();
            var collider = root.GetComponent<PolygonCollider2D>();
            var corners = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float a = (30f + 60f * i) * Mathf.Deg2Rad;
                corners[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * HexSize;
            }
            collider.points = corners;

            SpriteRenderer fill = Child(root, "Fill", ArtPath("Hex_Fill"), 0);
            SpriteRenderer outline = Child(root, "Outline", ArtPath("Hex_Outline"), 1);
            outline.enabled = false;
            SpriteRenderer icon = Child(root, "Icon", null, 2);

            var so = new SerializedObject(tile);
            so.FindProperty("_fill").objectReferenceValue = fill;
            so.FindProperty("_outline").objectReferenceValue = outline;
            so.FindProperty("_icon").objectReferenceValue = icon;
            so.FindProperty("_startFlag").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath("Icon_Flag"));
            so.FindProperty("_bossSkull").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath("Icon_Skull"));
            so.FindProperty("_moonIcon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath("Icon_Moon"));
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, HexPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static SpriteRenderer Child(GameObject parent, string name, string spritePath, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = spritePath != null ? AssetDatabase.LoadAssetAtPath<Sprite>(spritePath) : null;
            renderer.sortingOrder = order;
            return renderer;
        }

        // ---- Scene ----------------------------------------------------------------------------

        // Rebuilt from empty each run. No EventSystem or AudioListener: the persistent UI and
        // Bootstrap scenes have them, and this scene always loads beside them.
        private static void BuildScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Loaded after the scene opened: opening a scene unloads loose assets (fileID 0 otherwise).
            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>(LayoutPath);
            var hexPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HexPrefabPath);
            int uiLayer = LayerMask.NameToLayer("UI");

            var cameraGo = new GameObject("World Map Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            var boardGo = new GameObject("Hex Map");
            boardGo.transform.position = BoardOffset;
            HexMapView view = boardGo.AddComponent<HexMapView>();
            var viewSo = new SerializedObject(view);
            viewSo.FindProperty("_hexPrefab").objectReferenceValue = hexPrefab != null ? hexPrefab.GetComponent<HexTile>() : null;
            viewSo.FindProperty("_hexSize").floatValue = HexSize;
            viewSo.ApplyModifiedPropertiesWithoutUndo();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform)) { layer = uiLayer };
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = AlphaRunFrameBuilder.ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            Transform ui = canvasGo.transform;

            MapSidePanel panel = MakeSidePanel(ui, uiLayer);

            Button home = AlphaRunFrameBuilder.MakeButton(ui, "Home Button", WorldMapStrings.Home, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)home.transform, new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(220f, 64f));
            Button newCampaign = AlphaRunFrameBuilder.MakeButton(ui, "New Campaign Button", WorldMapStrings.NewCampaign, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)newCampaign.transform, new Vector2(0f, 1f), new Vector2(264f, -24f), new Vector2(260f, 64f));

            // Complete teaser: a box over the board, so the map stays in view around it.
            Image complete = AlphaRunFrameBuilder.MakeImage(ui, "Complete Panel", PanelColour, uiLayer);
            AlphaRunFrameBuilder.Anchor(complete.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-280f, 0f), new Vector2(900f, 420f));
            TextMeshProUGUI completeTitle = Text(complete.transform, "Title", WorldMapStrings.CompleteTitle, 56, new Vector2(0f, 130f), new Vector2(840f, 80f), uiLayer);
            TextMeshProUGUI completeBody = Text(complete.transform, "Body", WorldMapStrings.CompleteBody, 36, new Vector2(0f, 40f), new Vector2(840f, 60f), uiLayer);
            Button startOver = AlphaRunFrameBuilder.MakeButton(complete.transform, "Start Over", WorldMapStrings.StartOver, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)startOver.transform, new Vector2(0.5f, 0.5f), new Vector2(-180f, -110f), AlphaRunFrameBuilder.MenuButtonSize);
            Button keepViewing = AlphaRunFrameBuilder.MakeButton(complete.transform, "Keep Viewing", WorldMapStrings.KeepViewing, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)keepViewing.transform, new Vector2(0.5f, 0.5f), new Vector2(180f, -110f), AlphaRunFrameBuilder.MenuButtonSize);
            complete.gameObject.SetActive(false);

            // Abandon-campaign confirm: dims the whole screen.
            Image confirm = AlphaRunFrameBuilder.MakeImage(ui, "Confirm Panel", new Color(0f, 0f, 0f, 0.7f), uiLayer);
            AlphaRunFrameBuilder.Stretch(confirm.rectTransform, Vector2.zero);
            TextMeshProUGUI confirmText = Text(confirm.transform, "Text", WorldMapStrings.ConfirmNewCampaign, 44, new Vector2(0f, 80f), new Vector2(1200f, 80f), uiLayer);
            Button yes = AlphaRunFrameBuilder.MakeButton(confirm.transform, "Yes", WorldMapStrings.Yes, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)yes.transform, new Vector2(0.5f, 0.5f), new Vector2(-180f, -40f), AlphaRunFrameBuilder.MenuButtonSize);
            Button no = AlphaRunFrameBuilder.MakeButton(confirm.transform, "No", WorldMapStrings.No, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)no.transform, new Vector2(0.5f, 0.5f), new Vector2(180f, -40f), AlphaRunFrameBuilder.MenuButtonSize);
            confirm.gameObject.SetActive(false);

            var screenGo = new GameObject("World Map Screen");
            WorldMapScreen screen = screenGo.AddComponent<WorldMapScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("_layout").objectReferenceValue = layout;
            so.FindProperty("_view").objectReferenceValue = view;
            so.FindProperty("_panel").objectReferenceValue = panel;
            so.FindProperty("_completePanel").objectReferenceValue = complete.gameObject;
            so.FindProperty("_completeTitle").objectReferenceValue = completeTitle;
            so.FindProperty("_completeBody").objectReferenceValue = completeBody;
            so.FindProperty("_startOverButton").objectReferenceValue = startOver;
            so.FindProperty("_keepViewingButton").objectReferenceValue = keepViewing;
            so.FindProperty("_homeButton").objectReferenceValue = home;
            so.FindProperty("_newCampaignButton").objectReferenceValue = newCampaign;
            so.FindProperty("_confirmPanel").objectReferenceValue = confirm.gameObject;
            so.FindProperty("_confirmText").objectReferenceValue = confirmText;
            so.FindProperty("_confirmYesButton").objectReferenceValue = yes;
            so.FindProperty("_confirmNoButton").objectReferenceValue = no;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // Layout A: a tall panel down the right edge, region details at the top, the action at the bottom.
        private static MapSidePanel MakeSidePanel(Transform ui, int layer)
        {
            Image back = AlphaRunFrameBuilder.MakeImage(ui, "Side Panel", PanelColour, layer);
            RectTransform rect = back.rectTransform;
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-24f, 0f);
            rect.sizeDelta = new Vector2(520f, -48f);

            TextMeshProUGUI title = PanelText(back.transform, "Title", 48, -40f, 130f, layer);
            TextMeshProUGUI enemies = PanelText(back.transform, "Enemies", 30, -190f, 110f, layer);
            TextMeshProUGUI boss = PanelText(back.transform, "Boss", 30, -310f, 50f, layer);
            TextMeshProUGUI distance = PanelText(back.transform, "Distance", 30, -370f, 50f, layer);
            TextMeshProUGUI note = PanelText(back.transform, "Note", 28, -440f, 100f, layer);
            note.color = NoteColour;

            Button action = AlphaRunFrameBuilder.MakeButton(back.transform, "Action Button", WorldMapStrings.StartHere, layer);
            AlphaRunFrameBuilder.Anchor((RectTransform)action.transform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(360f, 80f));
            ColorBlock colours = action.colors;
            colours.disabledColor = DisabledButton;
            action.colors = colours;

            MapSidePanel panel = back.gameObject.AddComponent<MapSidePanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_enemies").objectReferenceValue = enemies;
            so.FindProperty("_boss").objectReferenceValue = boss;
            so.FindProperty("_distance").objectReferenceValue = distance;
            so.FindProperty("_note").objectReferenceValue = note;
            so.FindProperty("_actionButton").objectReferenceValue = action;
            so.FindProperty("_actionLabel").objectReferenceValue = action.GetComponentInChildren<TMP_Text>(true);
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        private static TextMeshProUGUI PanelText(Transform parent, string name, int fontSize, float top, float height, int layer)
        {
            TextMeshProUGUI text = AlphaRunFrameBuilder.MakeText(parent, name, string.Empty, fontSize, TextAlignmentOptions.TopLeft, layer);
            AlphaRunFrameBuilder.Anchor(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(460f, height));
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string content, int fontSize, Vector2 position, Vector2 size, int layer)
        {
            TextMeshProUGUI text = AlphaRunFrameBuilder.MakeText(parent, name, content, fontSize, TextAlignmentOptions.Center, layer);
            AlphaRunFrameBuilder.Anchor(text.rectTransform, new Vector2(0.5f, 0.5f), position, size);
            return text;
        }

        // ---- Build Settings -------------------------------------------------------------------

        // SceneLoader loads by name, which needs the scene on the Build Settings list (in the Editor too).
        private static void EnsureInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == scenePath))
            {
                return;
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"Added {scenePath} to the Build Settings scene list (ProjectSettings/EditorBuildSettings.asset: commit only with a yes).");
        }

        // ---- Report ---------------------------------------------------------------------------

        // Reopens what was saved and says what it holds, so a batch log shows the truth.
        private static void ReportAfterReload()
        {
            foreach (RegionSpec spec in Regions)
            {
                var region = AssetDatabase.LoadAssetAtPath<RegionData>(RegionPath(spec.Name));
                if (region == null)
                {
                    Debug.LogError($"Region_{spec.Name} is missing after the build.");
                    continue;
                }

                Wave last = region.BossWaves != null && region.BossWaves.waves.Count > 0 ? region.BossWaves.waves[region.BossWaves.waves.Count - 1] : null;
                Debug.Log($"Region_{spec.Name}: id {region.Id}, normal {(region.NormalWaves != null ? region.NormalWaves.name : "NONE")}, "
                          + $"boss {(region.BossWaves != null ? region.BossWaves.name : "NONE")}, boss health x{region.BossHealthFactor}, "
                          + $"last wave {(last != null ? AlphaEnemiesBuilder.Describe(last) : "none")}");
            }

            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>(LayoutPath);
            Debug.Log(layout == null ? "Map_Handmade is MISSING." : $"Map_Handmade: {layout.Hexes.Count} hexes, layout id {layout.LayoutId}");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            WorldMapScreen screen = AlphaRunFrameBuilder.FindInScene<WorldMapScreen>(scene);
            if (screen == null)
            {
                Debug.LogError("World Map Screen is missing from the WorldMap scene after save and reopen.");
                return;
            }

            var so = new SerializedObject(screen);
            Debug.Log($"World Map Screen: layout = {AlphaRunFrameBuilder.Name(so, "_layout")}, view = {AlphaRunFrameBuilder.Name(so, "_view")}, "
                      + $"panel = {AlphaRunFrameBuilder.Name(so, "_panel")}, complete = {AlphaRunFrameBuilder.Name(so, "_completePanel")}, "
                      + $"home = {AlphaRunFrameBuilder.Name(so, "_homeButton")}, new campaign = {AlphaRunFrameBuilder.Name(so, "_newCampaignButton")}, "
                      + $"confirm = {AlphaRunFrameBuilder.Name(so, "_confirmPanel")}");

            HexMapView view = AlphaRunFrameBuilder.FindInScene<HexMapView>(scene);
            Debug.Log($"Hex Map: prefab = {(view != null ? AlphaRunFrameBuilder.Name(new SerializedObject(view), "_hexPrefab") : "VIEW MISSING")}");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HexPrefabPath);
            HexTile tile = prefab != null ? prefab.GetComponent<HexTile>() : null;
            if (tile != null)
            {
                var tileSo = new SerializedObject(tile);
                Debug.Log($"Hex_Base: fill = {AlphaRunFrameBuilder.Name(tileSo, "_fill")}, outline = {AlphaRunFrameBuilder.Name(tileSo, "_outline")}, "
                          + $"flag = {AlphaRunFrameBuilder.Name(tileSo, "_startFlag")}, skull = {AlphaRunFrameBuilder.Name(tileSo, "_bossSkull")}, moon = {AlphaRunFrameBuilder.Name(tileSo, "_moonIcon")}");
            }
            else
            {
                Debug.LogError("Hex_Base has no HexTile after the build.");
            }
        }
    }
}
