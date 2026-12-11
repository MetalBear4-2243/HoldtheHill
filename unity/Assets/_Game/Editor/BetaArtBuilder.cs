using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFeel;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.HoneydewDrops;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Beta art wiring (WP-I1): imports the Beta build art and points the battle at it. Enemies and
    /// bosses wear their 64 px sheets (walk, hurt, death and their special states); the spawn point is
    /// the enemy ant hill; the Queen's gold circle is the chosen kingdom's hill; hazards, power-ups and
    /// Honeydew drops show their sprites; the rails get their icons; and the small game-feel pieces
    /// (hit spark, death puff, coin fly-up, Queen-hit vignette and shake, wave banner) are put in.
    /// </summary>
    /// <remarks>
    /// Safe to run again. Art is copied from the art source folder when that folder exists (files whose
    /// bytes differ), so a machine without the source builds from the committed copies. Sheets are cut
    /// by their Aseprite-style JSON, one sprite per frame, named as in the JSON ("EnemyTick Walk 0").
    /// Runs in <see cref="BetaBuildAll"/> after the enemies, hazards and power-ups exist and before
    /// <see cref="HudLayoutBuilder"/>, which places the HUD pieces this builder only creates.
    /// Batch: <c>-executeMethod HoldTheHill.EditorTools.BetaArtBuilder.BuildFromCommandLine</c>
    /// (optional <c>-betaArt &lt;export folder&gt;</c>).
    /// </remarks>
    internal static class BetaArtBuilder
    {
        private const string DefaultArtSource = @"B:\Projects\GameDev\Source\2D\hold-the-hill-beta-build-art\export";

        internal const string CreatureArt = "Assets/_Game/Features/Enemies/Art/Creatures";
        internal const string HillArtFolder = "Assets/_Game/Features/Levels/Art/Hills";
        internal const string HazardArt = "Assets/_Game/Features/Hazards/Art";
        internal const string PowerUpArt = "Assets/_Game/Features/PowerUps/Art";
        internal const string HoneydewArt = "Assets/_Game/Features/HoneydewDrops/Art";
        internal const string FeelArt = "Assets/_Game/Features/GameFeel/Art";
        internal const string FrameArt = "Assets/_Game/Features/UI/Art/Frame";
        internal const string TowerBetaArt = "Assets/_Game/Features/Towers/Art/Beta";

        internal const string HillArtAssetPath = "Assets/_Game/Features/Levels/Data/HillArt.asset";
        private const string EnemyPrefabFolder = "Assets/_Game/Features/Enemies/Prefabs";
        private const string HazardPrefabFolder = "Assets/_Game/Features/Hazards/Prefabs";
        private const string PowerUpSettingsPath = "Assets/_Game/Features/PowerUps/Data/PowerUpSettings.asset";
        private const string PickupPrefabPath = "Assets/_Game/Features/PowerUps/Prefabs/PowerUp_Pickup.prefab";
        private const string HoneydewPrefabPath = "Assets/_Game/Features/HoneydewDrops/Prefabs/HoneydewCluster.prefab";
        private const string QueenMantisDataPath = "Assets/_Game/Features/Enemies/Data/QueenMantisData.asset";
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";

        internal const string FriendlyHillName = "Hill";
        internal const string EnemyHillName = "Enemy Ant Hill";
        internal const string BattleFeelName = "Battle Feel";
        internal const string ArtFeedName = "Battle Art Feed";
        internal const string VignetteName = "Queen Hit Vignette";
        internal const string BannerName = "Wave Banner";
        internal const string CoinsName = "Honeydew Coins";

        // Battle art is drawn at 64 px per world unit. Creatures are shown at the towers' pixel size
        // (a tower's root is 0.8), so a bug's pixels are never bigger than a tower's.
        private const float BattlePpu = 64f;
        internal const float CreatureScale = 0.8f;

        // Over the road and the enemies (5, 6), under the towers (mound 9, tower 10): a bug walks
        // out from under the enemy hill and in under the friendly one.
        internal const int HillSortingOrder = 7;

        /// <summary>The level gameplay scenes that get the two hills and the feel pieces.</summary>
        internal static readonly string[] GameplayScenes =
        {
            "Assets/_Game/Scenes/Levels/L00_TutorialHill/L00_TutorialHill_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/L01_Meadow/L01_Meadow_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/Hill01/Hill01_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/L10_Field/L10_Field_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/B2_KnowYourAnts/B2_KnowYourAnts_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/B3_WeatherTheHill/B3_WeatherTheHill_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/B4_RoyalDecree/B4_RoyalDecree_Gameplay.unity",
        };

        /// <summary>
        /// The kingdoms with a hill in the build: the Beta's five (KingdomCatalogue). The export folder
        /// still holds all 19 hills; only these are copied in.
        /// </summary>
        internal static readonly string[] HillKingdoms = { "fire", "carpenter", "army" };

        // ---- What is copied and how it is imported ----------------------------------------------

        private readonly struct Sheet
        {
            public readonly string Source;
            public readonly string Folder;
            public readonly string Name;
            public readonly float Ppu;
            public readonly bool FullRect;

            public Sheet(string source, string folder, string name, float ppu = BattlePpu, bool fullRect = false)
            {
                Source = source;
                Folder = folder;
                Name = name;
                Ppu = ppu;
                FullRect = fullRect;
            }

            public string Path => $"{Folder}/{Name}.png";
        }

        private static readonly string[] CreatureSheets =
        {
            "EnemyGrunt", "EnemyRunner", "EnemyHealer", "EnemyShielded", "EnemyWasp", "EnemyWasp_Shadow", "CritterPillbug",
            "EnemySilverfish", "EnemyCentipede", "CentipedeHead", "CentipedeBody", "CentipedeTail",
            "EnemyTick", "EnemyWolfSpider", "EnemySpiderling", "EnemyPondSkater", "EnemyBombardier", "EnemyMedicMite", "EnemyMoonAnt",
            "BossStagBeetle", "BossMarshToad", "BossAntlion", "BossMoonQueen", "BossMoonQueen_Crown",
            "QueenMantisTopDown_White", "QueenMantisTopDown_Shift1", "QueenMantisTopDown_Shift2", "QueenMantisTopDown_Shift3", "QueenMantisTopDown_Black",
            "Shield_Rhino", "Shield_Antlion", "Shield_MoonQueen", "BossToad_Mark", "Boss_DizzyStars",
        };

        internal const string OutlineSuffix = "_Outline";

        /// <summary>
        /// The creature sheet to draw for <paramref name="name"/>: F7's outlined copy when it is in the project
        /// (same frames, tags and timing, plus a 1 px dark edge that keeps a bug apart from any ground), else the sheet itself.
        /// </summary>
        internal static string CreatureSheet(string name)
        {
            // P1a-2 (12-08): the darkest bugs also get a light rim outside the outline; the black edge alone
            // did not lift them off the dark Garden and grey Moon roads.
            string rimmed = In(CreatureArt, name + RimSuffix);
            if (File.Exists(rimmed))
            {
                return rimmed;
            }

            string outlined = In(CreatureArt, name + OutlineSuffix);
            return File.Exists(outlined) ? outlined : In(CreatureArt, name);
        }

        internal const string RimSuffix = "_Rim";

        /// <summary>The colony buffs with a drawn 32 px icon ("icon32_buff_honeydew").</summary>
        internal static readonly string[] BuffIcons =
        {
            "honeydew", "damage", "speed", "queen", "builder", "honeypot", "brood", "amber", "parcel",
        };

        private static readonly string[] TrackerIcons =
        {
            "EnemyGrunt", "EnemyRunner", "EnemyHealer", "EnemyShielded", "EnemyWasp", "CritterPillbug", "EnemySilverfish",
            "EnemyCentipede", "EnemyTick", "EnemyWolfSpider", "EnemySpiderling", "EnemyPondSkater", "EnemyBombardier",
            "EnemyMedicMite", "EnemyMoonAnt", "BossStagBeetle", "BossMarshToad", "BossAntlion", "BossMoonQueen",
            "QueenMantisTopDown_White", "QueenMantisTopDown_Black",
        };

        /// <summary>The 32 px icon of a colony buff; null when the art is not in the project.</summary>
        internal static Sprite BuffIcon(string buff)
        {
            string path = In(FrameArt, "icon32_buff_" + buff);
            return File.Exists(path) ? FirstOfAny(path) : null;
        }

        private static List<Sheet> AllSheets()
        {
            var sheets = new List<Sheet>();
            foreach (string name in CreatureSheets)
            {
                sheets.Add(new Sheet("creatures", CreatureArt, name));
                // F7 (12-08): a 1 px dark outline copy of every enemy and boss sheet, drawn in its place.
                if (File.Exists(Path.Combine(ArtSource(), "creatures", name + OutlineSuffix + ".png"))
                    || File.Exists(In(CreatureArt, name + OutlineSuffix)))
                {
                    sheets.Add(new Sheet("creatures", CreatureArt, name + OutlineSuffix));
                }

                if (File.Exists(Path.Combine(ArtSource(), "creatures", name + RimSuffix + ".png"))
                    || File.Exists(In(CreatureArt, name + RimSuffix)))
                {
                    sheets.Add(new Sheet("creatures", CreatureArt, name + RimSuffix));
                }
            }

            // Tiles: laid out by a tiled SpriteRenderer, so their mesh is the full rectangle.
            sheets.Add(new Sheet("creatures", CreatureArt, "BossStag_ChargeLine", BattlePpu, fullRect: true));
            sheets.Add(new Sheet("creatures", CreatureArt, "BossToad_Tongue", BattlePpu, fullRect: true));

            sheets.Add(new Sheet("", HillArtFolder, "enemy_hill"));
            sheets.Add(new Sheet("", HillArtFolder, "plain_hill"));
            // F5 (12-08): Fire's hill (with the hit and fall rows) lives in the export's hills folder like the rest.
            foreach (string kingdom in HillKingdoms)
            {
                sheets.Add(new Sheet("hills", HillArtFolder, kingdom + "_hill"));
            }

            // Hazards whose script sizes the sprite as "one unit across" are imported one unit across:
            // the script's own scale then shows them at (almost exactly) 64 px per unit.
            sheets.Add(new Sheet("", HazardArt, "hazard_dust_patch", 160f));
            sheets.Add(new Sheet("content", HazardArt, "hazard_sunbeam", 128f));
            sheets.Add(new Sheet("content", HazardArt, "hazard_sandpit", 176f));
            sheets.Add(new Sheet("content", HazardArt, "hazard_sap_shadow", 96f));
            sheets.Add(new Sheet("", HazardArt, "hazard_bird_shadow"));
            sheets.Add(new Sheet("", HazardArt, "hazard_bird_strike"));
            // 32 x 32 since the art fixes: half a unit on the ground, so it is seen among the bugs.
            sheets.Add(new Sheet("", HazardArt, "hazard_wasp_stinger"));
            sheets.Add(new Sheet("", HazardArt, "hazard_wasp_burst"));
            sheets.Add(new Sheet("", HazardArt, "hazard_pesticide_cloud", BattlePpu, fullRect: true));
            sheets.Add(new Sheet("content", HazardArt, "hazard_gust_streak", BattlePpu, fullRect: true));
            sheets.Add(new Sheet("content", HazardArt, "hazard_gust_arrow"));
            sheets.Add(new Sheet("content", HazardArt, "hazard_sap_ring"));
            sheets.Add(new Sheet("content", HazardArt, "hazard_sap_drop"));
            sheets.Add(new Sheet("content", HazardArt, "hazard_sap_splat"));
            // F7 (12-08): the Sap Drip's own puddle (it borrowed the Sap Ant's honey glob): one unit across at 96 px.
            sheets.Add(new Sheet("content", HazardArt, "hazard_sap_puddle", 96f));
            sheets.Add(new Sheet("content", HazardArt, "hazard_sunbeam_dot"));
            // 380 x 190, drawn over the 20 x 10 map: 19 px per unit (the art is made for 4x).
            sheets.Add(new Sheet("content", HazardArt, "hazard_eclipse_veil", 19f));
            sheets.Add(new Sheet("content", HazardArt, "hazard_eclipse_sun"));
            foreach (string icon in new[] { "dust", "stinger", "bird", "pesticide", "rotten" })
            {
                sheets.Add(new Sheet("", HazardArt, "icon_hazard_" + icon));
            }
            foreach (string icon in new[] { "gust", "sap", "sunbeam", "eclipse", "sandpit" })
            {
                sheets.Add(new Sheet("content", HazardArt, "icon_hazard_" + icon));
            }

            foreach (string kind in new[] { "swarm_frenzy", "royal_gift" })
            {
                sheets.Add(new Sheet("", PowerUpArt, "pickup_" + kind));
                sheets.Add(new Sheet("", PowerUpArt, "icon_powerup_" + kind));
                sheets.Add(new Sheet("", PowerUpArt, "icon32_powerup_" + kind));
            }
            foreach (string kind in new[] { "royal_jelly", "sticky_flood", "acid_rain", "hard_shell" })
            {
                sheets.Add(new Sheet("content", PowerUpArt, "pickup_" + kind));
                sheets.Add(new Sheet("content", PowerUpArt, "icon_powerup_" + kind));
                sheets.Add(new Sheet("content", PowerUpArt, "icon32_powerup_" + kind));
            }
            foreach (string fx in new[] { "fx_jelly_heal", "fx_flood_drip", "fx_flood_wave", "fx_acid_rain", "fx_shell_cap" })
            {
                sheets.Add(new Sheet("content", PowerUpArt, fx));
            }
            sheets.Add(new Sheet("fixes", PowerUpArt, "fx_swarm_frenzy"));
            sheets.Add(new Sheet("fixes", PowerUpArt, "fx_royal_gift"));

            sheets.Add(new Sheet("", HoneydewArt, "pickup_honeydew"));
            sheets.Add(new Sheet("", HoneydewArt, "pickup_honeydew_rotten"));

            sheets.Add(new Sheet("content", FeelArt, "fx_hit_spark"));
            sheets.Add(new Sheet("content", FeelArt, "fx_death_puff"));

            // HUD art is 1:1 on the 1920 x 1080 canvas (100 px per unit is uGUI's reference).
            foreach (string hud in new[]
                     {
                         "rail_panel", "rail_block", "rail_plaque", "frame_inner_edge", "rail_pip", "rail_forecast_slot",
                         "rail_wedge_base", "rail_wedge_current", "rail_wedge_won", "icon_objective", "icon_forecast_clear",
                         "btn_next_wave", "btn_burrow_all", "icon_hud_wave", "icon_hud_brood", "icon_hud_timer",
                         "badge_no_honeydew", "badge_x", "wave_banner", "vignette_queen_hit", "fx_honeydew_coin",
                     })
            {
                sheets.Add(new Sheet("content", FrameArt, hud, 100f));
            }
            sheets.Add(new Sheet("", FrameArt, "icon_hud_honeydew", 100f));
            foreach (string buff in BuffIcons)
            {
                sheets.Add(new Sheet("fixes", FrameArt, "icon32_buff_" + buff, 100f));
            }
            // The wave tracker's own 40 px pictures of each creature (a 64 px walk frame shrunk was mush).
            foreach (string icon in TrackerIcons)
            {
                sheets.Add(new Sheet("fixes", FrameArt, "Icon40_" + icon, 100f));
            }

            sheets.Add(new Sheet("content", TowerBetaArt, "tower_burrow"));
            sheets.Add(new Sheet("content", TowerBetaArt, "place_marker"));
            sheets.Add(new Sheet("content", TowerBetaArt, "select_outline"));
            // F7 (12-08): the base pad under every tower, one 64 px frame per kingdom ("plain" for the brown set).
            sheets.Add(new Sheet("content", TowerBetaArt, "tower_pad"));
            // One unit across, as the placeholder ring it replaces: code sizes it by its radius.
            sheets.Add(new Sheet("content", TowerBetaArt, "range_ring_256", 256f));
            sheets.Add(new Sheet("content", TowerBetaArt, "range_ring_tile", BattlePpu, fullRect: true));
            return sheets;
        }

        // ---- Entry points -----------------------------------------------------------------------

        [MenuItem("Tools/Hold the Hill/Beta/Build Beta Art (enemies, hills, hazards, power-ups, feel)")]
        private static void BuildMenu()
        {
            if (!BuilderFreeze.Allow(nameof(BetaArtBuilder)))
            {
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Build();
            }
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.BetaArtBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(BetaArtBuilder)))
            {
                return;
            }

            Build();
        }

        private static void Build()
        {
            List<Sheet> sheets = AllSheets();
            CopyArt(sheets);
            foreach (Sheet sheet in sheets)
            {
                ImportSheet(sheet);
            }

            WireEnemies();
            WireQueenMantis();
            BuildHillArt();
            WireHazards();
            WirePowerUps();
            WireHoneydew();
            WireTowerPads();
            foreach (string path in GameplayScenes)
            {
                if (File.Exists(path))
                {
                    WireLevelScene(path);
                }
            }

            WireUiScene();
            AssetDatabase.SaveAssets();
            Debug.Log($"[BetaArtBuilder] done: {sheets.Count} sheets, {HillKingdoms.Length} kingdom hills + plain + enemy hill ({(File.Exists(HillArtAssetPath) ? "asset written" : "ASSET MISSING")}).");
        }

        // ---- Copy -------------------------------------------------------------------------------

        private static string ArtSource()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-betaArt")
                {
                    return args[i + 1];
                }
            }
            return DefaultArtSource;
        }

        private static void CopyArt(List<Sheet> sheets)
        {
            string source = ArtSource();
            if (!Directory.Exists(source))
            {
                Debug.Log($"[BetaArtBuilder] art source {source} not found; building from the copies in the project.");
                return;
            }

            int copied = 0;
            foreach (Sheet sheet in sheets)
            {
                AlphaCoreLoopBuilder.EnsureFolder(sheet.Folder);
                string from = Path.Combine(source, sheet.Source);
                foreach (string extension in new[] { ".png", ".json" })
                {
                    string src = Path.Combine(from, sheet.Name + extension);
                    string dst = $"{sheet.Folder}/{sheet.Name}{extension}";
                    if (!File.Exists(src))
                    {
                        if (!File.Exists(dst))
                        {
                            Debug.LogError($"[BetaArtBuilder] {src} is missing and the project has no copy.");
                        }
                        continue;
                    }

                    byte[] bytes = File.ReadAllBytes(src);
                    if (File.Exists(dst) && SameBytes(bytes, File.ReadAllBytes(dst)))
                    {
                        continue;
                    }

                    File.WriteAllBytes(dst, bytes);
                    copied++;
                }
            }

            if (copied > 0)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            Debug.Log($"[BetaArtBuilder] copied {copied} art files from {source}.");
        }

        private static bool SameBytes(byte[] a, byte[] b)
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

        // ---- Import -----------------------------------------------------------------------------

        [Serializable]
        private class AseSheet
        {
            public AseFrame[] frames;
            public AseMeta meta;
        }

        [Serializable]
        private class AseFrame
        {
            public string filename;
            public AseRect frame;
            public int duration;
        }

        [Serializable]
        private class AseRect
        {
            public int x;
            public int y;
            public int w;
            public int h;
        }

        [Serializable]
        private class AseMeta
        {
            public AseSlice slice9;
        }

        [Serializable]
        private class AseSlice
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        private static readonly Dictionary<string, AseSheet> s_sheetCache = new Dictionary<string, AseSheet>();

        private static AseSheet ReadSheet(string pngPath)
        {
            if (s_sheetCache.TryGetValue(pngPath, out AseSheet cached))
            {
                return cached;
            }

            string jsonPath = pngPath.Substring(0, pngPath.Length - ".png".Length) + ".json";
            if (!File.Exists(jsonPath))
            {
                Debug.LogError($"[BetaArtBuilder] {jsonPath} is missing.");
                return null;
            }

            AseSheet sheet = JsonUtility.FromJson<AseSheet>(File.ReadAllText(jsonPath));
            s_sheetCache[pngPath] = sheet;
            return sheet;
        }

        // Play-test 1 (12-10): a hill's pivot is where the road meets it (its gate), not the frame's centre, so a
        // hill placed on a road end has the road at its entrance. The heights live in HillArt.RoadPivotPixels;
        // sheets not listed there keep the centre pivot.
        private static Vector2 PivotFor(string sheetPath, float frameHeight)
        {
            string name = Path.GetFileNameWithoutExtension(sheetPath);
            return HillArt.RoadPivotPixels.TryGetValue(name, out float pixels) && frameHeight > 0f
                ? new Vector2(0.5f, pixels / frameHeight)
                : new Vector2(0.5f, 0.5f);
        }

        // Pixel art: Point filter, no compression, no mipmaps; one sprite per JSON frame, centre pivot (hills: see above).
        private static void ImportSheet(Sheet spec)
        {
            string path = spec.Path;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            AseSheet sheet = ReadSheet(path);
            if (importer == null || sheet == null || sheet.frames == null || sheet.frames.Length == 0)
            {
                Debug.LogError($"[BetaArtBuilder] {path} is missing or has no frames.");
                return;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            SpriteMeshType mesh = spec.FullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            TextureWrapMode wrap = spec.FullRect ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Multiple
                || !Mathf.Approximately(importer.spritePixelsPerUnit, spec.Ppu)
                || importer.filterMode != FilterMode.Point
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.mipmapEnabled
                || !importer.alphaIsTransparency
                || importer.maxTextureSize < 4096
                || settings.spriteMeshType != mesh
                || importer.wrapMode != wrap)
            {
                settings.textureType = TextureImporterType.Sprite;
                settings.spriteMode = (int)SpriteImportMode.Multiple;
                settings.spritePixelsPerUnit = spec.Ppu;
                settings.filterMode = FilterMode.Point;
                settings.mipmapEnabled = false;
                settings.alphaIsTransparency = true;
                settings.spriteMeshType = mesh;
                settings.wrapMode = wrap;
                importer.SetTextureSettings(settings);
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                // A 29-frame hill sheet is 2048 wide and a boss sheet wider: never let the import shrink it.
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }

            importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            importer.GetSourceTextureWidthAndHeight(out int _, out int height);
            SpriteRect[] current = provider.GetSpriteRects();
            Vector4 border = sheet.meta != null && sheet.meta.slice9 != null
                ? new Vector4(sheet.meta.slice9.left, sheet.meta.slice9.bottom, sheet.meta.slice9.right, sheet.meta.slice9.top)
                : Vector4.zero;

            var existing = new Dictionary<string, GUID>();
            foreach (SpriteRect rect in current)
            {
                if (!string.IsNullOrEmpty(rect.name) && !existing.ContainsKey(rect.name))
                {
                    existing.Add(rect.name, rect.spriteID);
                }
            }

            var wanted = new SpriteRect[sheet.frames.Length];
            for (int i = 0; i < wanted.Length; i++)
            {
                AseFrame frame = sheet.frames[i];
                wanted[i] = new SpriteRect
                {
                    name = frame.filename,
                    rect = new Rect(frame.frame.x, height - frame.frame.y - frame.frame.h, frame.frame.w, frame.frame.h),
                    alignment = PivotFor(path, frame.frame.h) == new Vector2(0.5f, 0.5f) ? SpriteAlignment.Center : SpriteAlignment.Custom,
                    pivot = PivotFor(path, frame.frame.h),
                    border = border,
                    spriteID = existing.TryGetValue(frame.filename, out GUID id) ? id : StableId(path + "/" + frame.filename),
                };
            }

            if (SameRects(current, wanted))
            {
                return;
            }

            provider.SetSpriteRects(wanted);
            provider.Apply();
            importer.SaveAndReimport();
        }

        private static bool SameRects(SpriteRect[] current, SpriteRect[] wanted)
        {
            if (current.Length != wanted.Length)
            {
                return false;
            }

            for (int i = 0; i < wanted.Length; i++)
            {
                SpriteRect match = Array.Find(current, c => c.name == wanted[i].name);
                if (match == null || match.rect != wanted[i].rect || match.alignment != wanted[i].alignment || (Vector2)match.pivot != (Vector2)wanted[i].pivot || match.border != wanted[i].border)
                {
                    return false;
                }
            }
            return true;
        }

        private static GUID StableId(string text)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(text));
                var hex = new StringBuilder(32);
                foreach (byte b in hash)
                {
                    hex.Append(b.ToString("x2"));
                }
                return new GUID(hex.ToString());
            }
        }

        // ---- Frames -----------------------------------------------------------------------------

        /// <summary>The frames of <paramref name="tag"/> in the sheet at <paramref name="path"/>, in order; empty when it has none.</summary>
        internal static Sprite[] Frames(string path, string tag)
        {
            AseSheet sheet = ReadSheet(path);
            if (sheet == null || sheet.frames == null)
            {
                return Array.Empty<Sprite>();
            }

            var byName = new Dictionary<string, Sprite>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    byName[sprite.name] = sprite;
                }
            }

            var frames = new List<Sprite>();
            foreach (AseFrame frame in sheet.frames)
            {
                string[] parts = frame.filename.Split(' ');
                if (parts.Length >= 2 && parts[1] == tag && byName.TryGetValue(frame.filename, out Sprite sprite))
                {
                    frames.Add(sprite);
                }
            }
            return frames.ToArray();
        }

        /// <summary>Seconds per frame of <paramref name="tag"/> (its first frame's duration).</summary>
        internal static float Seconds(string path, string tag)
        {
            AseSheet sheet = ReadSheet(path);
            if (sheet != null && sheet.frames != null)
            {
                foreach (AseFrame frame in sheet.frames)
                {
                    string[] parts = frame.filename.Split(' ');
                    if (parts.Length >= 2 && parts[1] == tag)
                    {
                        return Mathf.Max(0.01f, frame.duration / 1000f);
                    }
                }
            }
            return 0.1f;
        }

        private static Sprite First(string path, string tag)
        {
            Sprite[] frames = Frames(path, tag);
            if (frames.Length == 0)
            {
                Debug.LogError($"[BetaArtBuilder] {path} has no \"{tag}\" frames.");
                return null;
            }
            return frames[0];
        }

        internal static string In(string folder, string name) => $"{folder}/{name}.png";

        /// <summary>
        /// Copies one more sheet from the art source's <paramref name="source"/> folder and imports it
        /// the way every sheet here is imported. For the packages that bring their own art (the siege).
        /// </summary>
        internal static void ImportExtra(string source, string folder, string name, float ppu)
        {
            var sheet = new Sheet(source, folder, name, ppu);
            CopyArt(new List<Sheet> { sheet });
            ImportSheet(sheet);
        }

        // ---- 1. Enemies and bosses ----------------------------------------------------------------

        private sealed class EnemyLook
        {
            public string Prefab;
            public string Sheet;
            public string Walk = "Walk";

            /// <summary>State name (as the enemy's code plays it) to the sheet tag that shows it. A null tag: no art, plain walk.</summary>
            public (string state, string tag)[] States = Array.Empty<(string, string)>();

            public Action<GameObject, SpriteRenderer> Extra;
        }

        private static EnemyLook[] EnemyLooks() => new[]
        {
            // Enemy_Basic first: Scarab and Mantis Spawn are its variants and inherit its Body.
            new EnemyLook { Prefab = "Enemy_Basic", Sheet = "EnemyGrunt" },
            new EnemyLook { Prefab = "Enemy_Scarab", Sheet = "EnemyRunner" },
            new EnemyLook { Prefab = "Enemy_MantisSpawn", Sheet = "EnemyHealer" },
            new EnemyLook { Prefab = "Enemy_RhinoBeetle", Sheet = "EnemyShielded", Walk = "WalkBare", Extra = (root, body) => Shield(root, "Shield_Rhino") },
            new EnemyLook { Prefab = "Enemy_Wasp", Sheet = "EnemyWasp", Extra = WaspExtra },
            new EnemyLook { Prefab = "Enemy_RollyPolly", Sheet = "CritterPillbug", Extra = RollyExtra },
            new EnemyLook { Prefab = "Enemy_Silverfish", Sheet = "EnemySilverfish" },
            new EnemyLook { Prefab = "Enemy_Centipede", Sheet = "EnemyCentipede" },
            new EnemyLook { Prefab = "Enemy_Tick", Sheet = "EnemyTick", States = new[] { (TickEnemy.ClinkState, "Clink") } },
            new EnemyLook { Prefab = "Enemy_Spiderling", Sheet = "EnemySpiderling" },
            new EnemyLook { Prefab = "Enemy_WolfSpider", Sheet = "EnemyWolfSpider" },
            new EnemyLook { Prefab = "Enemy_PondSkater", Sheet = "EnemyPondSkater", States = new[] { (PondSkaterEnemy.NoGripState, "NoGrip") } },
            new EnemyLook
            {
                Prefab = "Enemy_Bombardier", Sheet = "EnemyBombardier",
                States = new[] { (BombardierEnemy.HotState, "WalkHot"), (BombardierEnemy.SwellState, "Swell") },
                Extra = (root, body) => Ring(root, "Blast Ring"),
            },
            new EnemyLook
            {
                Prefab = "Enemy_MedicMite", Sheet = "EnemyMedicMite", States = new[] { (EnemyHealAura.HealState, "Heal") },
                Extra = (root, body) => Ring(root, "Heal Pulse"),
            },
            new EnemyLook { Prefab = "Enemy_MoonAnt", Sheet = "EnemyMoonAnt" },
            new EnemyLook
            {
                Prefab = "Enemy_StagBeetle", Sheet = "BossStagBeetle",
                States = new[] { (StagBeetleBoss.WindUpState, "Windup"), (StagBeetleBoss.ChargeState, "Charge"), (StagBeetleBoss.WindedState, "Winded") },
                Extra = StagExtra,
            },
            new EnemyLook
            {
                Prefab = "Enemy_MarshToad", Sheet = "BossMarshToad",
                States = new[] { (MarshToadBoss.TongueState, "Tongue"), (MarshToadBoss.SwallowState, "Swallow") },
                Extra = ToadExtra,
            },
            new EnemyLook
            {
                Prefab = "Enemy_Antlion", Sheet = "BossAntlion", States = new[] { (AntlionBoss.DigState, "Dig") },
                Extra = (root, body) => Shield(root, "Shield_Antlion"),
            },
            new EnemyLook
            {
                Prefab = "Enemy_MoonQueen", Sheet = "BossMoonQueen",
                States = new[] { (MoonQueenBoss.FullMoonState, "FullMoon"), (MoonQueenBoss.NewMoonState, "NewMoon") },
                Extra = MoonQueenExtra,
            },
        };

        private static void WireEnemies()
        {
            foreach (EnemyLook look in EnemyLooks())
            {
                string path = $"{EnemyPrefabFolder}/{look.Prefab}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    Debug.LogError($"[BetaArtBuilder] {path} is missing; run Build Beta Enemies first.");
                    continue;
                }

                EditPrefab(path, root => WireEnemy(root, look));
            }
        }

        private static void WireEnemy(GameObject root, EnemyLook look)
        {
            string sheet = CreatureSheet(look.Sheet);
            Sprite[] walk = Frames(sheet, look.Walk);
            Transform bodyTransform = root.transform.Find("Body");
            SpriteRenderer body = bodyTransform != null ? bodyTransform.GetComponent<SpriteRenderer>() : null;
            if (walk.Length == 0 || body == null)
            {
                Debug.LogError($"[BetaArtBuilder] {look.Prefab}: no Body or no {look.Walk} frames in {sheet}; left as it is.");
                return;
            }

            body.sprite = walk[0];
            body.color = Color.white;
            body.drawMode = SpriteDrawMode.Simple;
            SetWorldScale(bodyTransform, root, CreatureScale);
            bodyTransform.localPosition = Vector3.zero;

            SpriteFlipbook loop = Ensure<SpriteFlipbook>(bodyTransform.gameObject);
            SetFlipbook(loop, body, walk, Seconds(sheet, look.Walk), randomStart: true);

            Set(Ensure<EnemyHurtAndDeath>(root), so =>
            {
                so.FindProperty("_body").objectReferenceValue = body;
                so.FindProperty("_walk").objectReferenceValue = loop;
                SetSprites(so.FindProperty("_hurtFrames"), Frames(sheet, "Hurt"));
                so.FindProperty("_hurtFrameSeconds").floatValue = Seconds(sheet, "Hurt");
                SetSprites(so.FindProperty("_deathFrames"), Frames(sheet, "Death"));
                so.FindProperty("_deathFrameSeconds").floatValue = Seconds(sheet, "Death");
            });

            // Every creature sheet faces east.
            Set(Ensure<FaceTravel>(root), so =>
            {
                so.FindProperty("_body").objectReferenceValue = bodyTransform;
                so.FindProperty("_artFacingDegrees").floatValue = 0f;
            });

            var states = root.GetComponent<EnemySpriteStates>();
            if (states != null)
            {
                Set(states, so =>
                {
                    so.FindProperty("_body").objectReferenceValue = body;
                    so.FindProperty("_walk").objectReferenceValue = loop;
                    SerializedProperty list = so.FindProperty("_states");
                    for (int i = 0; i < list.arraySize; i++)
                    {
                        SerializedProperty state = list.GetArrayElementAtIndex(i);
                        string name = state.FindPropertyRelative("Name").stringValue;
                        string tag = null;
                        foreach ((string stateName, string stateTag) in look.States)
                        {
                            if (stateName == name)
                            {
                                tag = stateTag;
                            }
                        }

                        SetSprites(state.FindPropertyRelative("Frames"), tag != null ? Frames(sheet, tag) : Array.Empty<Sprite>());
                        if (tag != null)
                        {
                            state.FindPropertyRelative("FrameSeconds").floatValue = Seconds(sheet, tag);
                        }
                        // The tint was the stand-in tell; the art carries the look now.
                        state.FindPropertyRelative("UseTint").boolValue = false;
                    }
                });
            }

            look.Extra?.Invoke(root, body);
        }

        // A shield bubble: the Idle loop of its own sheet, at the creature pixel size. The enemy's
        // code fades its alpha with the shield's strength.
        private static void Shield(GameObject root, string sheetName)
        {
            Transform shield = root.transform.Find("Shield");
            if (shield == null || !shield.TryGetComponent(out SpriteRenderer renderer))
            {
                Debug.LogError($"[BetaArtBuilder] {root.name} has no Shield child.");
                return;
            }

            string sheet = In(CreatureArt, sheetName);
            Sprite[] idle = Frames(sheet, "Idle");
            if (idle.Length == 0)
            {
                return;
            }

            renderer.sprite = idle[0];
            renderer.color = Color.white;
            SetWorldScale(shield, root, CreatureScale);
            SpriteFlipbook loop = Ensure<SpriteFlipbook>(shield.gameObject);
            SetFlipbook(loop, renderer, idle, Seconds(sheet, "Idle"), randomStart: true);

            // The Hit flicker and the Break burst, for the enemies whose shield has a strength to watch.
            var owner = root.GetComponent<RhinoBeetleEnemy>();
            if (owner != null)
            {
                Set(Ensure<EnemyShieldLook>(root), so =>
                {
                    so.FindProperty("_owner").objectReferenceValue = owner;
                    so.FindProperty("_renderer").objectReferenceValue = renderer;
                    so.FindProperty("_idle").objectReferenceValue = loop;
                    SetSprites(so.FindProperty("_hitFrames"), Frames(sheet, "Hit"));
                    so.FindProperty("_hitFrameSeconds").floatValue = Seconds(sheet, "Hit");
                    SetSprites(so.FindProperty("_breakFrames"), Frames(sheet, "Break"));
                    so.FindProperty("_breakFrameSeconds").floatValue = Seconds(sheet, "Break");
                });
            }
        }

        // Adds (or refills) one named look on the enemy's state list.
        private static void AddState(GameObject root, SpriteRenderer body, string sheet, string name, bool loop)
        {
            Sprite[] frames = Frames(sheet, name);
            if (frames.Length == 0)
            {
                Debug.LogError($"[BetaArtBuilder] {sheet} has no \"{name}\" frames.");
                return;
            }

            Set(Ensure<EnemySpriteStates>(root), so =>
            {
                so.FindProperty("_body").objectReferenceValue = body;
                so.FindProperty("_walk").objectReferenceValue = body.GetComponent<SpriteFlipbook>();
                SerializedProperty list = so.FindProperty("_states");
                SerializedProperty state = null;
                for (int i = 0; i < list.arraySize; i++)
                {
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("Name").stringValue == name)
                    {
                        state = list.GetArrayElementAtIndex(i);
                    }
                }

                if (state == null)
                {
                    list.arraySize++;
                    state = list.GetArrayElementAtIndex(list.arraySize - 1);
                    state.FindPropertyRelative("Name").stringValue = name;
                    state.FindPropertyRelative("Fallback").stringValue = string.Empty;
                    state.FindPropertyRelative("BareSeconds").floatValue = 0.25f;
                    state.FindPropertyRelative("Tint").colorValue = Color.white;
                }

                SetSprites(state.FindPropertyRelative("Frames"), frames);
                state.FindPropertyRelative("FrameSeconds").floatValue = Seconds(sheet, name);
                state.FindPropertyRelative("Loop").boolValue = loop;
                state.FindPropertyRelative("UseTint").boolValue = false;
            });
        }

        // The drawn curl: Roll once, then the Rolled loop. The art is the ball, so the stand-in
        // shrink and grey tint go.
        private static void RollyExtra(GameObject root, SpriteRenderer body)
        {
            string sheet = CreatureSheet("CritterPillbug");
            AddState(root, body, sheet, RollyPollyRollLook.RollState, loop: false);
            AddState(root, body, sheet, RollyPollyRollLook.RolledState, loop: true);
            Ensure<RollyPollyRollLook>(root);
            Set(root.GetComponent<RollyPollyEnemy>(), so =>
            {
                so.FindProperty("_curledScale").floatValue = 1f;
                so.FindProperty("_curledTint").colorValue = Color.white;
            });
        }

        private static void WaspExtra(GameObject root, SpriteRenderer body)
        {
            WaspShadow(root, body);
            if (root.GetComponent<WaspStingerDropper>() != null)
            {
                AddState(root, body, CreatureSheet("EnemyWasp"), WaspStingLook.StingState, loop: false);
                // F5 (12-08): the drop's Attack row and the take-off Spawn row.
                AddState(root, body, CreatureSheet("EnemyWasp"), WaspStingLook.AttackState, loop: false);
                AddState(root, body, CreatureSheet("EnemyWasp"), WaspStingLook.SpawnState, loop: false);
                Ensure<WaspStingLook>(root);
            }
        }

        // A small picture over the body that shows only in some states (the Stag's dizzy stars).
        private static void Overlay(GameObject root, SpriteRenderer body, string child, string sheetName, string tag, Vector2 offsetPixels, string[] showIn)
        {
            string sheet = In(CreatureArt, sheetName);
            Sprite[] frames = Frames(sheet, tag);
            var states = root.GetComponent<EnemySpriteStates>();
            if (frames.Length == 0 || states == null)
            {
                return;
            }

            Transform overlay = root.transform.Find(child);
            if (overlay == null)
            {
                overlay = new GameObject(child).transform;
                overlay.SetParent(root.transform, false);
                overlay.gameObject.AddComponent<SpriteRenderer>();
            }

            // After the Body: BasicEnemy takes the first SpriteRenderer it finds as the enemy's own.
            overlay.SetAsLastSibling();
            var renderer = overlay.GetComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder + 2;
            renderer.color = Color.white;
            renderer.enabled = false;
            SetWorldScale(overlay, root, CreatureScale);
            float rootScale = Mathf.Max(0.0001f, root.transform.localScale.x);
            overlay.localPosition = (Vector3)offsetPixels / BattlePpu * CreatureScale / rootScale;
            SetFlipbook(Ensure<SpriteFlipbook>(overlay.gameObject), renderer, frames, Seconds(sheet, tag), randomStart: false);
            Set(Ensure<EnemyStateOverlay>(overlay.gameObject), so =>
            {
                so.FindProperty("_states").objectReferenceValue = states;
                so.FindProperty("_renderer").objectReferenceValue = renderer;
                SerializedProperty list = so.FindProperty("_showIn");
                list.arraySize = showIn.Length;
                for (int i = 0; i < showIn.Length; i++)
                {
                    list.GetArrayElementAtIndex(i).stringValue = showIn[i];
                }
            });
        }

        // A ring the enemy's code sizes by its radius: the white range ring, one unit across.
        private static void Ring(GameObject root, string child)
        {
            Transform ring = root.transform.Find(child);
            if (ring != null && ring.TryGetComponent(out SpriteRenderer renderer))
            {
                renderer.sprite = First(In(TowerBetaArt, "range_ring_256"), "ring");
            }
        }

        private static void WaspShadow(GameObject root, SpriteRenderer body)
        {
            string sheet = In(CreatureArt, "EnemyWasp_Shadow");
            Sprite[] fly = Frames(sheet, "Fly");
            if (fly.Length == 0)
            {
                return;
            }

            Transform shadow = root.transform.Find("Shadow");
            if (shadow == null)
            {
                shadow = new GameObject("Shadow").transform;
                shadow.SetParent(root.transform, false);
                shadow.gameObject.AddComponent<SpriteRenderer>();
            }

            // After the Body: BasicEnemy takes the first SpriteRenderer it finds as the enemy's own.
            shadow.SetAsLastSibling();
            var renderer = shadow.GetComponent<SpriteRenderer>();
            renderer.sprite = fly[0];
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder - 1;
            // Pure black art; the alpha makes it a shadow.
            renderer.color = new Color(1f, 1f, 1f, 0.4f);
            SetWorldScale(shadow, root, CreatureScale);
            float rootScale = Mathf.Max(0.0001f, root.transform.localScale.x);
            shadow.localPosition = new Vector3(6f, -10f, 0f) / BattlePpu * CreatureScale / rootScale;
            SetFlipbook(Ensure<SpriteFlipbook>(shadow.gameObject), renderer, fly, Seconds(sheet, "Fly"), randomStart: false);
        }

        private static void StagExtra(GameObject root, SpriteRenderer body)
        {
            string sheet = In(CreatureArt, "BossStag_ChargeLine");
            Sprite[] flow = Frames(sheet, "Flow");
            for (int i = 0; flow.Length > 0; i++)
            {
                Transform line = root.transform.Find($"Charge Line {i}");
                if (line == null || !line.TryGetComponent(out SpriteRenderer renderer))
                {
                    break;
                }

                renderer.sprite = flow[0];
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.tileMode = SpriteTileMode.Continuous;
                renderer.size = new Vector2(1f, 0.25f);
                renderer.color = Color.white;
                SetFlipbook(Ensure<SpriteFlipbook>(line.gameObject), renderer, flow, Seconds(sheet, "Flow"), randomStart: false);
            }

            // The tile is 16 px (a quarter unit) tall.
            Set(root.GetComponent<StagBeetleBoss>(), so => so.FindProperty("_chargeLineWidth").floatValue = 0.25f);

            // Winded: stars spin over his head, so the opening to hit him is plain.
            Overlay(root, body, "Dizzy Stars", "Boss_DizzyStars", "Spin", new Vector2(0f, 34f), new[] { StagBeetleBoss.WindedState });
        }

        private static void ToadExtra(GameObject root, SpriteRenderer body)
        {
            Transform tongue = root.transform.Find("Tongue");
            if (tongue != null && tongue.TryGetComponent(out SpriteRenderer line))
            {
                line.sprite = First(In(CreatureArt, "BossToad_Tongue"), "Segment");
                line.drawMode = SpriteDrawMode.Tiled;
                line.tileMode = SpriteTileMode.Continuous;
                line.size = new Vector2(1f, 0.25f);
                line.color = Color.white;
            }

            string markSheet = In(CreatureArt, "BossToad_Mark");
            Sprite[] mark = Frames(markSheet, "Mark");
            Transform ring = root.transform.Find("Target Ring");
            if (ring != null && mark.Length > 0 && ring.TryGetComponent(out SpriteRenderer target))
            {
                target.sprite = mark[0];
                target.color = Color.white;
                SetFlipbook(Ensure<SpriteFlipbook>(ring.gameObject), target, mark, Seconds(markSheet, "Mark"), randomStart: false);
            }

            Set(root.GetComponent<MarshToadBoss>(), so => so.FindProperty("_tongueWidth").floatValue = 0.25f);
        }

        private static void MoonQueenExtra(GameObject root, SpriteRenderer body)
        {
            Shield(root, "Shield_MoonQueen");
            Transform veil = root.transform.Find("Moon Veil");
            if (veil != null && veil.TryGetComponent(out SpriteRenderer renderer))
            {
                // The eclipse's flat veil; her code stretches it over the map. The alpha makes it a dusk.
                renderer.sprite = First(In(HazardArt, "hazard_eclipse_veil"), "full");
                renderer.color = new Color(1f, 1f, 1f, 0.45f);
            }

            // The small moon over her counts the New Moon down (her own sheet shows which phase she is in).
            Sprite[] phases = Frames(In(CreatureArt, "BossMoonQueen_Crown"), "Phase");
            var boss = root.GetComponent<MoonQueenBoss>();
            if (phases.Length > 0 && boss != null)
            {
                Transform crown = root.transform.Find("Crown");
                if (crown == null)
                {
                    crown = new GameObject("Crown").transform;
                    crown.SetParent(root.transform, false);
                    crown.gameObject.AddComponent<SpriteRenderer>();
                }

                crown.SetAsLastSibling();
                var crownRenderer = crown.GetComponent<SpriteRenderer>();
                crownRenderer.sprite = phases[0];
                crownRenderer.sharedMaterial = body.sharedMaterial;
                crownRenderer.sortingLayerID = body.sortingLayerID;
                crownRenderer.sortingOrder = body.sortingOrder + 2;
                crownRenderer.color = Color.white;
                crownRenderer.enabled = false;
                // 16 px art at twice the creature size, so the phase is read at a glance.
                SetWorldScale(crown, root, CreatureScale * 2f);
                Set(Ensure<MoonQueenCrownLook>(crown.gameObject), so =>
                {
                    so.FindProperty("_boss").objectReferenceValue = boss;
                    so.FindProperty("_renderer").objectReferenceValue = crownRenderer;
                    SetSprites(so.FindProperty("_phases"), phases);
                });
            }
        }

        // The Queen Mantis is drawn by QueenMantisLook from her data asset: the five shade sheets
        // (east-facing now), a walk loop per shade, and the real ring for her heal pulse.
        private static void WireQueenMantis()
        {
            var data = AssetDatabase.LoadAssetAtPath<QueenMantisData>(QueenMantisDataPath);
            string prefabPath = $"{EnemyPrefabFolder}/Enemy_QueenMantis.prefab";
            if (data == null || AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogError("[BetaArtBuilder] the Queen Mantis data or prefab is missing; she keeps her old picture.");
                return;
            }

            string white = CreatureSheet("QueenMantisTopDown_White");
            string black = CreatureSheet("QueenMantisTopDown_Black");
            data.WhiteWalk = Frames(white, "Walk");
            data.BlackWalk = Frames(black, "Walk");
            data.WalkFrameSeconds = Seconds(white, "Walk");
            data.WhiteSprite = First(white, "Walk");
            data.BlackSprite = First(black, "Walk");
            data.ShiftFrames = new[]
            {
                First(CreatureSheet("QueenMantisTopDown_Shift1"), "Walk"),
                First(CreatureSheet("QueenMantisTopDown_Shift2"), "Walk"),
                First(CreatureSheet("QueenMantisTopDown_Shift3"), "Walk"),
            };
            data.ArtFacingDegrees = 0f;
            data.RingSprite = First(In(TowerBetaArt, "range_ring_256"), "ring");
            EditorUtility.SetDirty(data);

            EditPrefab(prefabPath, root =>
            {
                Transform body = root.transform.Find("Body");
                if (body != null && body.TryGetComponent(out SpriteRenderer renderer))
                {
                    renderer.sprite = First(CreatureSheet("QueenMantisTopDown_White"), "Walk");
                    renderer.color = Color.white;
                    SetWorldScale(body, root, CreatureScale);
                    body.localRotation = Quaternion.identity;
                }

                Ring(root, "Heal Pulse");
                if (body != null && body.TryGetComponent(out SpriteRenderer shown))
                {
                    Set(Ensure<QueenMantisDeathLook>(root), so =>
                    {
                        so.FindProperty("_body").objectReferenceValue = shown;
                        SetSprites(so.FindProperty("_whiteDeath"), Frames(white, "Death"));
                        SetSprites(so.FindProperty("_blackDeath"), Frames(black, "Death"));
                        so.FindProperty("_frameSeconds").floatValue = Seconds(white, "Death");
                    });
                }
            });
        }

        // ---- 2 and 3. The two hills ---------------------------------------------------------------

        private static HillArt BuildHillArt()
        {
            AlphaCoreLoopBuilder.EnsureFolder(Path.GetDirectoryName(HillArtAssetPath).Replace('\\', '/'));
            var art = AssetDatabase.LoadAssetAtPath<HillArt>(HillArtAssetPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<HillArt>();
                AssetDatabase.CreateAsset(art, HillArtAssetPath);
            }

            art.Hills.Clear();
            foreach (string kingdom in HillKingdoms)
            {
                art.Hills.Add(HillFrom(In(HillArtFolder, kingdom + "_hill"), kingdom));
            }

            // F5 (12-08): the plain hill has a build row now too (a rising mound).
            art.Plain = HillFrom(In(HillArtFolder, "plain_hill"), string.Empty);

            string enemy = In(HillArtFolder, "enemy_hill");
            art.EnemyIdle = Frames(enemy, "idle");
            art.EnemySpawn = Frames(enemy, "spawn");
            art.EnemyDestroyed = First(enemy, "destroyed");
            art.EnemyCaptured = First(enemy, "captured");
            art.EnemyIdleFrameSeconds = Seconds(enemy, "idle");
            art.EnemySpawnFrameSeconds = Seconds(enemy, "spawn");
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            return art;
        }

        /// <summary>
        /// One friendly hill's rows from its sheet: build, the three loops, the ruin, and (F5, 12-08) the hit
        /// rows over each loop and the fall before the ruin. A row the sheet does not draw stays empty.
        /// </summary>
        internal static HillArt.Hill HillFrom(string sheet, string kingdomId)
        {
            Sprite[] ruined = Frames(sheet, "ruined");
            return new HillArt.Hill
            {
                KingdomId = kingdomId,
                Build = Frames(sheet, "build"),
                Idle = Frames(sheet, "idle"),
                Damaged = Frames(sheet, "damaged"),
                Critical = Frames(sheet, "critical"),
                Ruined = ruined.Length > 0 ? ruined[0] : null,
                Hurt = Frames(sheet, "hurt"),
                HurtDamaged = Frames(sheet, "hurt_damaged"),
                HurtCritical = Frames(sheet, "hurt_critical"),
                Fallen = Frames(sheet, "fallen"),
                BuildFrameSeconds = Seconds(sheet, "build"),
                FrameSeconds = Seconds(sheet, "idle"),
                HurtFrameSeconds = Seconds(sheet, "hurt"),
                FallenFrameSeconds = Seconds(sheet, "fallen"),
            };
        }

        private static void WireLevelScene(string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            // Loaded after the scene: opening a scene lets loose assets go.
            var art = AssetDatabase.LoadAssetAtPath<HillArt>(HillArtAssetPath);
            Queen queen = AlphaRunFrameBuilder.FindInScene<Queen>(scene);
            EnemySpawner spawner = AlphaRunFrameBuilder.FindInScene<EnemySpawner>(scene);
            EnemyPath road = AlphaRunFrameBuilder.FindInScene<EnemyPath>(scene);
            if (art == null || queen == null)
            {
                Debug.LogError($"[BetaArtBuilder] {path}: no Queen or no hill art; scene left as it is.");
                return;
            }

            // -- Friendly hill: a child of the Queen, so it goes where she is put (BattlefieldLoader moves her).
            if (queen.TryGetComponent(out SpriteRenderer circle))
            {
                Object.DestroyImmediate(circle);
            }

            Transform hill = queen.transform.Find(FriendlyHillName);
            if (hill == null)
            {
                hill = new GameObject(FriendlyHillName).transform;
                hill.SetParent(queen.transform, false);
            }

            // The hill canvas is 128 x 192 with pixel (64, 96) on the road's end: its centre, so no offset.
            // Whatever scale the old circle gave the Queen is undone: the hill is drawn at 64 px per unit.
            hill.localPosition = Vector3.zero;
            SetWorldScale(hill, queen.gameObject, 1f);
            bool field = AlphaRunFrameBuilder.FindInScene<BattlefieldLoader>(scene) != null;
            if (!field)
            {
                // A drawn level's road ends at the map's edge: the hill is pulled in so all of it shows.
                hill.position = InsideMap(queen.transform.position, 1f, 1.5f);
            }
            SpriteRenderer hillRenderer = Ensure<SpriteRenderer>(hill.gameObject);
            hillRenderer.sprite = art.Plain.Idle.Length > 0 ? art.Plain.Idle[0] : null;
            hillRenderer.color = Color.white;
            hillRenderer.sortingOrder = HillSortingOrder;
            Set(Ensure<FriendlyHillView>(hill.gameObject), so =>
            {
                so.FindProperty("_queen").objectReferenceValue = queen;
                so.FindProperty("_renderer").objectReferenceValue = hillRenderer;
                so.FindProperty("_art").objectReferenceValue = art;
            });

            // -- Enemy ant hill at the first waypoint (L10_Field already has the object; its loader moves it).
            GameObject enemyHill = FindByName(scene, EnemyHillName);
            if (enemyHill == null)
            {
                enemyHill = new GameObject(EnemyHillName);
                SceneManager.MoveGameObjectToScene(enemyHill, scene);
                Transform first = road != null && road.transform.childCount > 0 ? FirstWaypoint(road.transform) : null;
                enemyHill.transform.position = first != null ? new Vector3(first.position.x, first.position.y, 0f) : Vector3.zero;
            }

            if (!field)
            {
                Transform first = road != null && road.transform.childCount > 0 ? FirstWaypoint(road.transform) : null;
                if (first != null)
                {
                    enemyHill.transform.position = InsideMap(first.position, 1f, 1f);
                }
            }

            SpriteRenderer enemyRenderer = Ensure<SpriteRenderer>(enemyHill);
            enemyRenderer.sprite = art.EnemyIdle.Length > 0 ? art.EnemyIdle[0] : null;
            enemyRenderer.color = Color.white;
            enemyRenderer.sortingOrder = HillSortingOrder;
            enemyHill.transform.localScale = Vector3.one;
            Set(Ensure<EnemyHillView>(enemyHill), so =>
            {
                so.FindProperty("_renderer").objectReferenceValue = enemyRenderer;
                so.FindProperty("_art").objectReferenceValue = art;
                so.FindProperty("_spawner").objectReferenceValue = spawner;
            });

            // -- Feel: hit spark, death puff, camera shake; and the hazards' landing pictures.
            GameObject feel = FindByName(scene, BattleFeelName);
            if (feel == null)
            {
                feel = new GameObject(BattleFeelName);
                SceneManager.MoveGameObjectToScene(feel, scene);
            }

            string spark = In(FeelArt, "fx_hit_spark");
            string puff = In(FeelArt, "fx_death_puff");
            Set(Ensure<EnemyHitFx>(feel), so =>
            {
                SetSprites(so.FindProperty("_sparkFrames"), Frames(spark, "hit"));
                so.FindProperty("_sparkFrameSeconds").floatValue = Seconds(spark, "hit");
                SetSprites(so.FindProperty("_puffFrames"), Frames(puff, "pop"));
                so.FindProperty("_puffFrameSeconds").floatValue = Seconds(puff, "pop");
            });

            // -- The placement marker's three drawn states (64 px, one cell).
            string marker = In(TowerBetaArt, "place_marker");
            Set(AlphaRunFrameBuilder.FindInScene<TowerPlacer>(scene), so =>
            {
                so.FindProperty("_freeCellSprite").objectReferenceValue = First(marker, "valid");
                so.FindProperty("_blockedCellSprite").objectReferenceValue = First(marker, "blocked");
                so.FindProperty("_unaffordableSprite").objectReferenceValue = First(marker, "cant_afford");
                // The drawn range ring (thicker since the art fixes), near-opaque so it reads on every ground.
                so.FindProperty("_rangeRingSprite").objectReferenceValue = First(In(TowerBetaArt, "range_ring_256"), "ring");
                so.FindProperty("_rangeColor").colorValue = new Color(1f, 1f, 1f, 0.9f);
                // Alpha #54 "colours too muted for selection", then the visual critique (12-08): a filled
                // square hid the tower, so the picked cell gets a 2 px outline with corner brackets, #40e0f0.
                so.FindProperty("_selectionColor").colorValue = new Color(0.25f, 0.88f, 0.94f, 1f);
                so.FindProperty("_selectionSprite").objectReferenceValue = First(In(TowerBetaArt, "select_outline"), "mark");
            });

            // The "not enough Honeydew" hook: a refused build or upgrade plays this (no clip picked yet).
            TowerPlacer refusing = AlphaRunFrameBuilder.FindInScene<TowerPlacer>(scene);
            if (refusing != null)
            {
                Set(Ensure<RefusedSound>(refusing.gameObject), so => so.FindProperty("_placer").objectReferenceValue = refusing);
            }

            Camera camera = AlphaRunFrameBuilder.FindInScene<Camera>(scene);
            Set(Ensure<QueenHitShake>(feel), so => so.FindProperty("_camera").objectReferenceValue = camera);

            Set(Ensure<HazardLandingFx>(feel), so =>
            {
                SerializedProperty list = so.FindProperty("_entries");
                list.arraySize = 0;
                AddLanding(list, HazardKind.Stinger, false, In(HazardArt, "hazard_wasp_burst"), "burst", 0f);
                AddLanding(list, HazardKind.SapDrip, false, In(HazardArt, "hazard_sap_splat"), "splat", 0f);
                // The warning ring closes over the drip's 2 s warning: four frames, half a second each.
                AddLanding(list, HazardKind.SapDrip, true, In(HazardArt, "hazard_sap_ring"), "warn", 0.5f, sortingOrder: HazardGroundOrder);
                // The bird's strike ring pulses where it will land for as long as the warning lasts.
                AddLanding(list, HazardKind.Bird, true, In(HazardArt, "hazard_bird_strike"), "warn", 0f, loopUntilHit: true,
                    sortingOrder: HazardGroundOrder);
            });

            // -- Burrowed towers go under a drawn cap.
            string burrow = In(TowerBetaArt, "tower_burrow");
            Set(Ensure<TowerBurrowCaps>(feel), so =>
            {
                SetSprites(so.FindProperty("_in"), Frames(burrow, "in"));
                SetSprites(so.FindProperty("_idle"), Frames(burrow, "idle"));
                SetSprites(so.FindProperty("_out"), Frames(burrow, "out"));
                so.FindProperty("_inOutFrameSeconds").floatValue = Seconds(burrow, "in");
                so.FindProperty("_idleFrameSeconds").floatValue = Seconds(burrow, "idle");
            });

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // Warning rings lie on the ground (VC 6); bursts and splats play over everything (46).
        private static void AddLanding(SerializedProperty list, HazardKind kind, bool onWarning, string sheet, string tag, float seconds,
            bool loopUntilHit = false, int sortingOrder = 46)
        {
            list.arraySize++;
            SerializedProperty entry = list.GetArrayElementAtIndex(list.arraySize - 1);
            entry.FindPropertyRelative("Kind").enumValueIndex = (int)kind;
            entry.FindPropertyRelative("OnWarning").boolValue = onWarning;
            SetSprites(entry.FindPropertyRelative("Frames"), Frames(sheet, tag));
            entry.FindPropertyRelative("FrameSeconds").floatValue = seconds > 0f ? seconds : Seconds(sheet, tag);
            entry.FindPropertyRelative("SortingOrder").intValue = sortingOrder;
            entry.FindPropertyRelative("LoopUntilHit").boolValue = loopUntilHit;
        }

        // The map is 20 x 10 units around the origin; a picture is kept whole inside it.
        private static Vector3 InsideMap(Vector3 at, float halfWidth, float halfHeight)
        {
            return new Vector3(Mathf.Clamp(at.x, -10f + halfWidth, 10f - halfWidth), Mathf.Clamp(at.y, -5f + halfHeight, 5f - halfHeight), 0f);
        }

        private static Transform FirstWaypoint(Transform road)
        {
            Transform named = road.Find("Waypoint 0");
            return named != null ? named : road.GetChild(0);
        }

        // ---- 4. Hazards, power-ups, Honeydew ------------------------------------------------------

        private static void WireHazards()
        {
            // Dust and its two variants: the script scales the root to the patch's diameter and fades its alpha.
            Patch("Hazard_DiatomaceousEarth", "hazard_dust_patch", "settled", 0.95f, DustShade);
            Patch("Hazard_Sunbeam", "hazard_sunbeam", "loop", 1f, SunbeamShade);
            Patch("Hazard_SandPit", "hazard_sandpit", "loop", 1f, SandPitShade);

            Hazard("Hazard_BirdShadow", root =>
            {
                string sheet = In(HazardArt, "hazard_bird_shadow");
                var renderer = root.GetComponent<SpriteRenderer>();
                Sprite[] fly = Frames(sheet, "fly");
                renderer.sprite = fly[0];
                // Pure black art: the alpha makes it a shadow. Native size (2 x 1.5 units).
                renderer.color = new Color(1f, 1f, 1f, 0.45f);
                // VC 6 (12-08): a shadow on the ground, under the bugs and towers it crosses.
                renderer.sortingOrder = HazardGroundOrder;
                root.transform.localScale = Vector3.one;
                SetFlipbook(Ensure<SpriteFlipbook>(root), renderer, fly, Seconds(sheet, "fly"), randomStart: false);
            });

            Hazard("Hazard_WaspStinger", root =>
            {
                var renderer = root.GetComponent<SpriteRenderer>();
                renderer.sprite = First(In(HazardArt, "hazard_wasp_stinger"), "idle") ?? FirstOfAny(In(HazardArt, "hazard_wasp_stinger"));
                renderer.color = Color.white;
                // 32 px at 64 per unit: half a unit; the script swells it.
                root.transform.localScale = Vector3.one;
                // VC 6 (12-08): the towers it will stun are the ones inside this red ground shade, which
                // holds its size while the stinger swells.
                float radius = 1.5f;
                Set(root.GetComponent<WaspStinger>(), so => radius = so.FindProperty("_radius").floatValue);
                AreaShade(root.transform, null, StingerShade, StingerShadeAlpha, Vector2.one * (radius * 2f), HazardGroundOrder - 1);
            });

            Hazard("Hazard_PesticideHuman", root =>
            {
                Transform cloud = root.transform.Find("Cloud");
                var renderer = cloud.GetComponent<SpriteRenderer>();
                string sheet = In(HazardArt, "hazard_pesticide_cloud");
                Sprite[] loop = Frames(sheet, "loop");
                renderer.sprite = loop[0];
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.tileMode = SpriteTileMode.Continuous;
                // Whole tiles (10 x 5 units each), so no tile is cut at the cloud's edge.
                renderer.size = new Vector2(30f, 15f);
                cloud.localScale = Vector3.one;
                renderer.color = new Color(1f, 1f, 1f, 0f);
                SetFlipbook(Ensure<SpriteFlipbook>(cloud.gameObject), renderer, loop, Seconds(sheet, "loop"), randomStart: false);
                // The redrawn cloud is thin wisps on a 10 x 5 unit tile, made to be shown at 0.5 to 0.6:
                // the road, the bugs and the towers stay readable under it.
                Set(root.GetComponent<PesticideHuman>(), so => so.FindProperty("_peakAlpha").floatValue = 0.55f);
            });

            Hazard("Hazard_WindGust", root =>
            {
                Transform band = root.transform.Find("Band");
                var renderer = band.GetComponent<SpriteRenderer>();
                string sheet = In(HazardArt, "hazard_gust_streak");
                Sprite[] blow = Frames(sheet, "blow");
                renderer.sprite = blow[0];
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.tileMode = SpriteTileMode.Continuous;
                renderer.size = new Vector2(24f, 3f);
                band.localScale = Vector3.one;
                renderer.color = new Color(1f, 1f, 1f, 0f);
                SetFlipbook(Ensure<SpriteFlipbook>(band.gameObject), renderer, blow, Seconds(sheet, "blow"), randomStart: false);
                // VC 6 (12-08): the strip lies on the ground under the bugs and towers, its dashed edges and
                // arrows at full strength while it warns, over a pale shade of the whole strip. At 0.85 with
                // no shade it read as a few faint lines across the field.
                renderer.sortingOrder = HazardGroundOrder;
                float halfHeight = 1.5f;
                Set(root.GetComponent<WindGust>(), so =>
                {
                    so.FindProperty("_peakAlpha").floatValue = 1f;
                    halfHeight = so.FindProperty("_bandHalfHeight").floatValue;
                    SetSprites(so.FindProperty("_warnFrames"), Frames(sheet, "warn"));
                    so.FindProperty("_warnFrameSeconds").floatValue = Seconds(sheet, "warn");
                });
                AreaShade(band, renderer, GustShade, GustShadeAlpha, new Vector2(renderer.size.x, halfHeight * 2f), HazardGroundOrder - 1, square: true);
            });

            Hazard("Hazard_SapDrip", root =>
            {
                Transform shadow = root.transform.Find("Shadow");
                var renderer = shadow.GetComponent<SpriteRenderer>();
                string sheet = In(HazardArt, "hazard_sap_shadow");
                Sprite[] grow = Frames(sheet, "grow");
                // The last (largest) frame; the script grows it by scale. Pure black: alpha makes the shadow.
                renderer.sprite = grow[grow.Length - 1];
                renderer.color = new Color(1f, 1f, 1f, 0.45f);
                // VC 6 (12-08): on the ground, under the towers it will glue.
                renderer.sortingOrder = HazardGroundOrder;
            });

            // F7 (12-08): the drip's puddle wears its own art, kept inside its gum area (it borrowed the Sap Ant's glob).
            Hazard("Hazard_SapDrip_Puddle", root =>
            {
                string sheet = In(HazardArt, "hazard_sap_puddle");
                Sprite[] stuck = Frames(sheet, "stuck");
                var puddle = root.GetComponent<SapPuddle>();
                var renderer = root.GetComponentInChildren<SpriteRenderer>();
                if (stuck.Length == 0 || puddle == null || renderer == null)
                {
                    Debug.LogError("[BetaArtBuilder] Hazard_SapDrip_Puddle: no puddle, renderer or stuck frames.");
                    return;
                }

                renderer.sprite = stuck[0];
                renderer.color = Color.white;
                float radius = 0.35f;
                Set(puddle, so =>
                {
                    radius = so.FindProperty("_radius").floatValue;
                    SetSprites(so.FindProperty("_splatFrames"), stuck);
                    so.FindProperty("_splatFrameSeconds").floatValue = Seconds(sheet, "stuck");
                });
                // The art's outer keyline is the area's edge: one unit across, so the root is the diameter.
                root.transform.localScale = Vector3.one * (radius * 2f);
            });

            Hazard("Hazard_Eclipse", root =>
            {
                Transform veil = root.transform.Find("Veil");
                var renderer = veil.GetComponent<SpriteRenderer>();
                renderer.sprite = First(In(HazardArt, "hazard_eclipse_veil"), "full");
                // The veil is 20 x 10 units as imported (the whole map).
                veil.localScale = Vector3.one;
                renderer.color = new Color(1f, 1f, 1f, 0f);
                Set(root.GetComponent<Eclipse>(), so => so.FindProperty("_peakAlpha").floatValue = 0.5f);
            });
        }

        private static Sprite FirstOfAny(string path)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    return sprite;
                }
            }
            return null;
        }

        // VC 6 (12-08): hazard areas lie on the ground under the bugs (5), the towers (8) and the hills (3, 4):
        // above the road (-10) and the patch art, below everything that walks or stands.
        internal const int HazardGroundOrder = 2;

        // Each area's ground shade. Dark shades read on light ground (sand, snow) and still darken dark ground.
        private static readonly Color DustShade = new Color(0.28f, 0.24f, 0.16f, 1f);
        private static readonly Color SunbeamShade = new Color(1f, 0.62f, 0.12f, 1f);
        private static readonly Color SandPitShade = new Color(0.3f, 0.18f, 0.06f, 1f);
        private static readonly Color StingerShade = new Color(0.85f, 0.08f, 0.06f, 1f);
        private static readonly Color GustShade = new Color(0.86f, 0.95f, 1f, 1f);
        private const float PatchShadeAlpha = 0.32f;
        private const float StingerShadeAlpha = 0.3f;
        private const float GustShadeAlpha = 0.3f;
        private const string AreaShadeName = "Area Shade";

        /// <summary>
        /// A flat shade over a hazard's area (<see cref="HazardAreaShade"/>): a one-unit disc (or square) under
        /// <paramref name="parent"/>, scaled by it or held at <paramref name="worldSize"/>, fading with <paramref name="follow"/>.
        /// </summary>
        private static void AreaShade(Transform parent, SpriteRenderer follow, Color colour, float alpha, Vector2 worldSize, int sortingOrder,
            bool square = false)
        {
            Transform t = parent.Find(AreaShadeName);
            GameObject go = t != null ? t.gameObject : new GameObject(AreaShadeName);
            go.transform.SetParent(parent, false);
            go.transform.SetAsLastSibling();
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = worldSize.x > 0f && worldSize.y > 0f
                ? new Vector3(worldSize.x / Mathf.Max(0.0001f, parent.lossyScale.x), worldSize.y / Mathf.Max(0.0001f, parent.lossyScale.y), 1f)
                : Vector3.one;
            var renderer = Ensure<SpriteRenderer>(go);
            renderer.sprite = ShadeSprite(square);
            renderer.drawMode = SpriteDrawMode.Simple;
            renderer.color = new Color(colour.r, colour.g, colour.b, follow != null ? 0f : alpha);
            renderer.sortingOrder = sortingOrder;
            Set(Ensure<HazardAreaShade>(go), so =>
            {
                so.FindProperty("_follow").objectReferenceValue = follow;
                so.FindProperty("_alpha").floatValue = alpha;
                so.FindProperty("_worldSize").vector2Value = worldSize;
            });
        }

        private const int ShadeSpriteSize = 64;

        /// <summary>
        /// The shade's own one-unit disc or square, in the hazard art folder. The placeholder Circle and Square it
        /// first used are stand-ins, and BetaArtWiringTests keeps stand-ins off the hazard prefabs. Made once; a
        /// rerun reuses the file.
        /// </summary>
        private static Sprite ShadeSprite(bool square)
        {
            string path = $"{HazardArt}/{(square ? "hazard_area_square" : "hazard_area_disc")}.png";
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
            {
                var texture = new Texture2D(ShadeSpriteSize, ShadeSpriteSize, TextureFormat.RGBA32, false);
                var pixels = new Color32[ShadeSpriteSize * ShadeSpriteSize];
                float radius = ShadeSpriteSize * 0.5f;
                for (int y = 0; y < ShadeSpriteSize; y++)
                {
                    for (int x = 0; x < ShadeSpriteSize; x++)
                    {
                        float dx = x + 0.5f - radius;
                        float dy = y + 0.5f - radius;
                        bool inside = square || dx * dx + dy * dy <= radius * radius;
                        pixels[y * ShadeSpriteSize + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ShadeSpriteSize;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void Patch(string prefab, string sheetName, string tag, float alpha, Color shade)
        {
            Hazard(prefab, root =>
            {
                string sheet = In(HazardArt, sheetName);
                Sprite[] loop = Frames(sheet, tag);
                var renderer = root.GetComponentInChildren<SpriteRenderer>();
                if (renderer == null || loop.Length == 0)
                {
                    Debug.LogError($"[BetaArtBuilder] {prefab}: no renderer or no {tag} frames.");
                    return;
                }

                renderer.sprite = loop[0];
                renderer.color = new Color(1f, 1f, 1f, alpha);
                SetFlipbook(Ensure<SpriteFlipbook>(renderer.gameObject), renderer, loop, Seconds(sheet, tag), randomStart: false);
                // The ring art is one unit across and the script scales the root to the patch's diameter, so a
                // one-unit shade under it covers the area exactly.
                AreaShade(renderer.transform, renderer, shade, PatchShadeAlpha, Vector2.zero, renderer.sortingOrder - 1);
            });
        }

        private static void Hazard(string prefab, Action<GameObject> edit)
        {
            string path = $"{HazardPrefabFolder}/{prefab}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogError($"[BetaArtBuilder] {path} is missing; run Build Hazards first.");
                return;
            }

            EditPrefab(path, edit);
        }

        private static void WirePowerUps()
        {
            EditPrefab(PickupPrefabPath, root =>
            {
                var renderer = root.GetComponent<SpriteRenderer>();
                renderer.sprite = First(In(PowerUpArt, "pickup_swarm_frenzy"), "shimmer");
                renderer.color = Color.white;
                // 32 px at 64 per unit: half a unit, at the art's own pixel size.
                root.transform.localScale = Vector3.one;
                // Empty: LevelPowerUps gives it the dropped kind's shimmer frames.
                SetFlipbook(Ensure<SpriteFlipbook>(root), renderer, Array.Empty<Sprite>(), 0.16f, randomStart: false);
            });

            var settings = AssetDatabase.LoadAssetAtPath<PowerUpSettings>(PowerUpSettingsPath);
            if (settings == null)
            {
                Debug.LogError($"[BetaArtBuilder] {PowerUpSettingsPath} is missing.");
                return;
            }

            for (int i = 0; i < PowerUpRule.KindCount; i++)
            {
                var kind = (PowerUpKind)i;
                PowerUpSettings.Look look = settings.LookFor(kind);
                if (look == null)
                {
                    look = new PowerUpSettings.Look { Kind = kind };
                    settings.Looks.Add(look);
                }

                string pickup = In(PowerUpArt, PowerUpStrings.PickupKey(kind));
                look.HudIcon = First(In(PowerUpArt, PowerUpStrings.IconKey(kind)), "icon");
                look.PickupFrames = Frames(pickup, "shimmer");
                look.PickupSprite = look.PickupFrames.Length > 0 ? look.PickupFrames[0] : look.HudIcon;
                look.FrameSeconds = Seconds(pickup, "shimmer");
                look.Tint = Color.white;
                switch (kind)
                {
                    case PowerUpKind.RoyalJelly:
                        look.FxFrames = Frames(In(PowerUpArt, "fx_jelly_heal"), "heal");
                        break;
                    case PowerUpKind.StickyFlood:
                        look.FxFrames = Frames(In(PowerUpArt, "fx_flood_drip"), "drip");
                        break;
                    case PowerUpKind.AcidRain:
                        look.FxFrames = Concat(Frames(In(PowerUpArt, "fx_acid_rain"), "streak"), Frames(In(PowerUpArt, "fx_acid_rain"), "splash"));
                        break;
                    case PowerUpKind.HardShell:
                        look.FxFrames = Frames(In(PowerUpArt, "fx_shell_cap"), "idle");
                        break;
                    case PowerUpKind.SwarmFrenzy:
                        look.FxFrames = Frames(In(PowerUpArt, "fx_swarm_frenzy"), "loop");
                        look.FxFrameSeconds = Seconds(In(PowerUpArt, "fx_swarm_frenzy"), "loop");
                        break;
                    case PowerUpKind.RoyalGift:
                        look.FxFrames = Frames(In(PowerUpArt, "fx_royal_gift"), "loop");
                        look.FxFrameSeconds = Seconds(In(PowerUpArt, "fx_royal_gift"), "loop");
                        break;
                    default:
                        look.FxFrames = look.PickupFrames;
                        break;
                }

                look.FxSprite = look.FxFrames.Length > 0 ? look.FxFrames[0] : look.HudIcon;
            }

            settings.FrenzyIcon = First(In(PowerUpArt, "icon_powerup_swarm_frenzy"), "icon");
            settings.GiftIcon = First(In(PowerUpArt, "icon_powerup_royal_gift"), "icon");
            EditorUtility.SetDirty(settings);
        }

        private static Sprite[] Concat(Sprite[] a, Sprite[] b)
        {
            var all = new Sprite[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }

        // Adam's cluster keeps its script; its 2048 px painting is swapped for the 32 px pixel drop,
        // and a look component beside it plays the good or the rotten shimmer.
        private static void WireHoneydew()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HoneydewPrefabPath) == null)
            {
                Debug.LogWarning("[BetaArtBuilder] HoneydewCluster.prefab is missing; Honeydew drops keep their look.");
                return;
            }

            EditPrefab(HoneydewPrefabPath, root =>
            {
                string good = In(HoneydewArt, "pickup_honeydew");
                string rotten = In(HoneydewArt, "pickup_honeydew_rotten");
                var renderer = root.GetComponent<SpriteRenderer>();
                Sprite[] goodFrames = Frames(good, "shimmer");
                if (renderer == null || goodFrames.Length == 0)
                {
                    return;
                }

                renderer.sprite = goodFrames[0];
                renderer.drawMode = SpriteDrawMode.Simple;
                renderer.color = Color.white;
                root.transform.localScale = Vector3.one;
                Set(Ensure<HoneydewClusterLook>(root), so =>
                {
                    SetSprites(so.FindProperty("_goodFrames"), goodFrames);
                    SetSprites(so.FindProperty("_rottenFrames"), Frames(rotten, "shimmer"));
                    so.FindProperty("_frameSeconds").floatValue = Seconds(good, "shimmer");
                });
            });
        }

        // F7 (12-08): a pad under every tower prefab that has a kingdom mound, one sorting step under the mound.
        // The pad picks the frame of the kingdom whose art the towers wear (KingdomTowerPad). Adam's tower
        // prefabs get one child and one component; nothing of theirs is changed.
        private const string TowerPrefabFolder = "Assets/_Game/Features/Towers/Prefabs";
        internal const string PadChildName = "Pad";

        private static void WireTowerPads()
        {
            string sheet = In(TowerBetaArt, "tower_pad");
            AseSheet data = ReadSheet(sheet);
            if (data == null || data.frames == null)
            {
                Debug.LogError("[BetaArtBuilder] tower_pad is missing; towers keep no pad.");
                return;
            }

            var pads = new List<KingdomTowerPad.Entry>();
            foreach (AseFrame frame in data.frames)
            {
                string[] parts = frame.filename.Split(' ');
                // The pad sheet still has a frame for every one of the 19 kingdoms; only the plain pad and
                // the catalogue's kingdoms are wired.
                bool inGame = parts.Length >= 2 && (parts[1] == "plain" || KingdomCatalogue.TryFind(parts[1], out _));
                Sprite first = inGame ? First(sheet, parts[1]) : null;
                if (first != null && !pads.Exists(p => p.KingdomId == parts[1]))
                {
                    pads.Add(new KingdomTowerPad.Entry { KingdomId = parts[1], Sprite = first });
                }
            }

            int wired = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { TowerPrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponent<KingdomTowerMound>() == null || prefab.GetComponent<SpriteRenderer>() == null)
                {
                    continue;
                }

                EditPrefab(path, root =>
                {
                    var tower = root.GetComponent<SpriteRenderer>();
                    Transform pad = root.transform.Find(PadChildName);
                    if (pad == null)
                    {
                        pad = new GameObject(PadChildName, typeof(SpriteRenderer)).transform;
                        pad.SetParent(root.transform, false);
                    }

                    pad.localPosition = Vector3.zero;
                    pad.localRotation = Quaternion.identity;
                    pad.localScale = Vector3.one;
                    var renderer = pad.GetComponent<SpriteRenderer>();
                    renderer.sharedMaterial = tower.sharedMaterial;
                    renderer.sortingLayerID = tower.sortingLayerID;
                    // Under the mound (tower - 1), over the hills (7) and the road and bugs (0 to 6).
                    renderer.sortingOrder = tower.sortingOrder - 2;
                    renderer.color = Color.white;
                    renderer.sprite = pads.Find(p => p.KingdomId == KingdomTowerPad.PlainId)?.Sprite;
                    Ensure<KingdomTowerPad>(root).SetForBuilder(renderer, pads.ToArray());
                });
                wired++;
            }

            Debug.Log($"[BetaArtBuilder] tower pads on {wired} tower prefab(s).");
        }

        // ---- 5. The UI scene: rail icons and the HUD feel pieces --------------------------------------

        private static void WireUiScene()
        {
            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            Canvas canvas = AlphaRunFrameBuilder.FindInScene<Canvas>(ui);
            Transform hud = canvas != null ? canvas.transform.Find("HUD") : null;
            if (hud == null)
            {
                Debug.LogError("[BetaArtBuilder] the UI scene has no canvas with a HUD; rail icons and HUD feel not wired.");
                return;
            }

            int layer = LayerMask.NameToLayer("UI");

            // -- Icons for the wave tracker and the hazard forecast.
            RailArtFeed feed = Ensure<RailArtFeed>(Child(hud, ArtFeedName, layer).gameObject);
            Set(feed, so =>
            {
                SerializedProperty prefabs = so.FindProperty("_prefabIcons");
                prefabs.arraySize = 0;
                foreach (EnemyLook look in EnemyLooks())
                {
                    AddIcon(prefabs, "PrefabName", look.Prefab, TrackerIcon(look.Sheet, look.Walk));
                }
                AddIcon(prefabs, "PrefabName", "Enemy_QueenMantis", TrackerIcon("QueenMantisTopDown_White", "Walk"));
                foreach ((string prefab, string icon) in HazardIcons)
                {
                    AddIcon(prefabs, "PrefabName", prefab, First(In(HazardArt, icon), "icon"));
                }

                SerializedProperty keys = so.FindProperty("_keyIcons");
                keys.arraySize = 0;
                foreach (HazardKind kind in Enum.GetValues(typeof(HazardKind)))
                {
                    string key = HazardStrings.IconKey(kind);
                    AddIcon(keys, "Key", key, First(In(HazardArt, key), "icon"));
                }
                for (int i = 0; i < PowerUpRule.KindCount; i++)
                {
                    string key = PowerUpStrings.IconKey((PowerUpKind)i);
                    AddIcon(keys, "Key", key, First(In(PowerUpArt, key), "icon"));
                }
            });

            // -- Queen-hit vignette over the map window.
            RectTransform vignette = Child(hud, VignetteName, layer);
            Image vignetteImage = Ensure<Image>(vignette.gameObject);
            Sprite[] hit = Frames(In(FrameArt, "vignette_queen_hit"), "hit");
            vignetteImage.sprite = hit.Length > 0 ? hit[Mathf.Min(1, hit.Length - 1)] : null;
            vignetteImage.type = Image.Type.Simple;
            vignetteImage.raycastTarget = false;
            vignetteImage.color = new Color(1f, 1f, 1f, 0f);
            Set(Ensure<QueenHitVignette>(vignette.gameObject), so => so.FindProperty("_image").objectReferenceValue = vignetteImage);

            // -- Wave banner.
            RectTransform banner = Child(hud, BannerName, layer);
            Image plate = Ensure<Image>(banner.gameObject);
            plate.sprite = First(In(FrameArt, "wave_banner"), "idle");
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;
            plate.color = Color.white;
            CanvasGroup group = Ensure<CanvasGroup>(banner.gameObject);
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            RectTransform label = Child(banner, "Text", layer);
            TextMeshProUGUI text = Ensure<TextMeshProUGUI>(label.gameObject);
            text.text = WaveBanner.Line(1, 5);
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 30f;
            text.fontStyle = FontStyles.Bold;
            // Near-white on the dark banner (pale yellow is hard to read).
            text.color = new Color(0.97f, 0.97f, 0.95f, 1f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            TMP_Text like = AlphaRunFrameBuilder.FindInScene<WaveLabel>(ui) != null ? AlphaRunFrameBuilder.FindInScene<WaveLabel>(ui).GetComponent<TMP_Text>() : null;
            if (like != null)
            {
                text.font = like.font;
            }
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = new Vector2(32f, 0f);
            label.offsetMax = new Vector2(-32f, 0f);
            Set(Ensure<WaveBanner>(banner.gameObject), so =>
            {
                so.FindProperty("_group").objectReferenceValue = group;
                so.FindProperty("_text").objectReferenceValue = text;
            });

            // -- Honeydew coins flying to the counter.
            const int CoinCount = 10;
            RectTransform coins = Child(hud, CoinsName, layer);
            string coinSheet = In(FrameArt, "fx_honeydew_coin");
            Sprite[] spin = Frames(coinSheet, "spin");
            var images = new Image[CoinCount];
            for (int i = 0; i < CoinCount; i++)
            {
                RectTransform coin = Child(coins, $"Coin {i}", layer);
                // 16 px art at 2x: a whole multiple, so the pixels stay square.
                coin.sizeDelta = new Vector2(32f, 32f);
                images[i] = Ensure<Image>(coin.gameObject);
                images[i].sprite = spin.Length > 0 ? spin[0] : null;
                images[i].raycastTarget = false;
                images[i].enabled = false;
            }

            HoneydewLabel counter = AlphaRunFrameBuilder.FindInScene<HoneydewLabel>(ui);
            Set(Ensure<HoneydewCoinFly>(coins.gameObject), so =>
            {
                SerializedProperty list = so.FindProperty("_coins");
                list.arraySize = CoinCount;
                for (int i = 0; i < CoinCount; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = images[i];
                }
                so.FindProperty("_target").objectReferenceValue = counter != null ? counter.transform as RectTransform : null;
                SetSprites(so.FindProperty("_frames"), spin);
                so.FindProperty("_frameSeconds").floatValue = Seconds(coinSheet, "spin");
            });

            LayOutFeel(hud);
            EditorSceneManager.MarkSceneDirty(ui);
            EditorSceneManager.SaveScene(ui);
        }

        // A creature's 40 px tracker picture; its first walk frame when none was drawn.
        private static Sprite TrackerIcon(string sheetName, string walk)
        {
            string icon = In(FrameArt, "Icon40_" + sheetName);
            Sprite drawn = File.Exists(icon) ? FirstOfAny(icon) : null;
            return drawn != null ? drawn : First(In(CreatureArt, sheetName), walk);
        }

        private static readonly (string prefab, string icon)[] HazardIcons =
        {
            ("Hazard_DiatomaceousEarth", "icon_hazard_dust"), ("Hazard_PesticideHuman", "icon_hazard_pesticide"),
            ("Hazard_BirdShadow", "icon_hazard_bird"), ("Hazard_WaspStinger", "icon_hazard_stinger"),
            ("Hazard_WindGust", "icon_hazard_gust"), ("Hazard_SapDrip", "icon_hazard_sap"),
            ("Hazard_Sunbeam", "icon_hazard_sunbeam"), ("Hazard_Eclipse", "icon_hazard_eclipse"),
            ("Hazard_SandPit", "icon_hazard_sandpit"),
        };

        private static void AddIcon(SerializedProperty list, string keyField, string key, Sprite icon)
        {
            if (icon == null)
            {
                return;
            }

            list.arraySize++;
            SerializedProperty entry = list.GetArrayElementAtIndex(list.arraySize - 1);
            entry.FindPropertyRelative(keyField).stringValue = key;
            entry.FindPropertyRelative("Icon").objectReferenceValue = icon;
        }

        /// <summary>
        /// Places the HUD feel pieces. Called by <see cref="HudLayoutBuilder"/> (the one builder that
        /// places HUD pieces) after it has remade the frame, and by this builder for a run on its own.
        /// </summary>
        internal static void LayOutFeel(Transform hud)
        {
            if (hud.Find(VignetteName) is RectTransform vignette)
            {
                // Exactly the map window: between the rails and the bars.
                vignette.anchorMin = Vector2.zero;
                vignette.anchorMax = Vector2.one;
                vignette.offsetMin = new Vector2(HudLayoutBuilder.RailWidth, HudLayoutBuilder.BottomBarHeight);
                vignette.offsetMax = new Vector2(-HudLayoutBuilder.RailWidth, -HudLayoutBuilder.TopBarHeight);
                vignette.SetAsFirstSibling();
            }

            if (hud.Find(BannerName) is RectTransform banner)
            {
                // Top centre of the window, under the boss bar's row.
                banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 1f);
                banner.pivot = new Vector2(0.5f, 1f);
                banner.anchoredPosition = new Vector2(0f, -HudLayoutBuilder.TopBarHeight - 96f);
                banner.sizeDelta = new Vector2(360f, 48f);
                banner.SetSiblingIndex(Mathf.Min(1, hud.childCount - 1));
            }

            if (hud.Find(CoinsName) is RectTransform coins)
            {
                coins.anchorMin = Vector2.zero;
                coins.anchorMax = Vector2.one;
                coins.offsetMin = coins.offsetMax = Vector2.zero;
                // Over the top bar, so a coin is seen landing on the counter.
                coins.SetAsLastSibling();
            }
        }

        // ---- Helpers ------------------------------------------------------------------------------

        private static RectTransform Child(Transform parent, string name, int layer)
        {
            Transform found = parent.Find(name);
            if (found == null)
            {
                var go = new GameObject(name, typeof(RectTransform)) { layer = layer };
                go.transform.SetParent(parent, false);
                found = go.transform;
            }
            return (RectTransform)found;
        }

        private static GameObject FindByName(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name)
                    {
                        return t.gameObject;
                    }
                }
            }
            return null;
        }

        private static void SetWorldScale(Transform child, GameObject root, float world)
        {
            float rootScale = child == root.transform ? 1f : Mathf.Max(0.0001f, Mathf.Abs(root.transform.lossyScale.x));
            child.localScale = Vector3.one * (world / rootScale);
        }

        private static void SetFlipbook(SpriteFlipbook flipbook, SpriteRenderer renderer, Sprite[] frames, float seconds, bool randomStart)
        {
            Set(flipbook, so =>
            {
                so.FindProperty("_renderer").objectReferenceValue = renderer;
                so.FindProperty("_frameSeconds").floatValue = Mathf.Max(0.01f, seconds);
                so.FindProperty("_randomStart").boolValue = randomStart;
                SetSprites(so.FindProperty("_frames"), frames);
            });
        }

        private static void SetSprites(SerializedProperty list, Sprite[] sprites)
        {
            list.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            T found = go.GetComponent<T>();
            return found != null ? found : go.AddComponent<T>();
        }

        private static void Set(Object target, Action<SerializedObject> write)
        {
            if (target == null)
            {
                return;
            }

            var so = new SerializedObject(target);
            write(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
