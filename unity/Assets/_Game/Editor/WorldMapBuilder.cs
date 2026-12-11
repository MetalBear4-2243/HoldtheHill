using System;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.Home;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
using HoldTheHill.Core;
using HoldTheHill.Features.UI;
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
    /// The World Map of the six-fights campaign: the map art (copied in from the art export), the four
    /// regions (Garden, Swamp, Dunes, Moon) with their rosters, bosses, champions and hazards, the hex
    /// bonuses, the hand-made 6 x 4 board with a named reward on every hex, the <c>Hex_Base</c> prefab
    /// and the <c>WorldMap</c> scene (board on the left, side panel on the right). Adds the scene to the
    /// Build Settings list, which writes ProjectSettings/EditorBuildSettings.asset: commit that only with a yes.
    /// </summary>
    /// <remarks>
    /// Safe to run again. The board, the prefab and the scene are rewritten each run (they are
    /// generated); the scene is rebuilt from empty. A region's roster, boss, champion and hazards are
    /// refreshed; a bonus keeps its amount and text once it exists; the layout keeps its campaign
    /// numbers (<see cref="FightTuning"/>) once it exists, so Inspector tuning survives. Art is copied
    /// from the export folder when that folder is on this computer; otherwise the copies in the
    /// project are used as they are.
    /// </remarks>
    internal static class WorldMapBuilder
    {
        private const string Root = "Assets/_Game/Features/WorldMap";
        private const string ArtFolder = Root + "/Art";
        private const string MapArtFolder = ArtFolder + "/Map";
        private const string DataFolder = Root + "/Data";
        private const string PrefabFolder = Root + "/Prefabs";
        private const string HexPrefabPath = PrefabFolder + "/Hex_Base.prefab";
        private const string LayoutPath = DataFolder + "/Map_Handmade.asset";
        private const string ScenePath = "Assets/_Game/Scenes/WorldMap.unity";

        // "handmade-v2" since the five-kingdom board (KC, 12-08, owner): the hexes moved, so a campaign
        // saved on the 8 x 6 board ("handmade-v1") starts again (WorldMapScreen.Reconcile). Unlocks, amber,
        // the skill tree and Boot Camp wins are not part of the campaign and are kept.
        // "handmade-v3" since the three-kingdom board (12-09, owner): two kingdom tiles became tower hexes and
        // Army moved, so a five-kingdom campaign starts again too. That board was hand-edited into
        // Map_Handmade.asset (this builder is frozen); the Board below is kept in step as the record.
        private const string LayoutId = "handmade-v3";

        private const string EnemyFolder = "Assets/_Game/Features/Enemies/Prefabs";
        private const string HazardFolder = "Assets/_Game/Features/Hazards/Prefabs";
        private const string FieldsPath = "Assets/_Game/Features/Levels/Data/BattlefieldSet.asset";

        // Where the map art is drawn (Aseprite exports). Only read when it exists on this computer.
        private const string ArtExportFolder = "B:/Projects/GameDev/Source/2D/hold-the-hill-beta-build-art/export";

        // Art: 128 px = 1 unit, so a hex drawn with a 64 px corner radius matches HexSize below.
        private const int PixelsPerUnit = 128;
        private const int HexTexture = 128;
        private const int IconTexture = 64;
        private const float HexSize = 0.5f;

        private static readonly Color Background = new Color32(0x14, 0x16, 0x1b, 0xff);
        private static readonly Color IconOutline = new Color32(0x1d, 0x1d, 0x1d, 0xff);
        private const float CameraSize = 3.4f;

        // Draw order inside a hex, bottom to top.
        private const int OrderFill = 0;
        private const int OrderGround = 10;
        private const int OrderRim = 12;
        private const int OrderDividers = 15;
        private const int OrderWedgeFill = 20;
        private const int OrderShade = 30;
        private const int OrderWedgeLine = 40;
        private const int OrderWonMark = 42;
        private const int OrderWonCheck = 44;
        private const int OrderThread = 55;     // under the emblems (60): threads never cross a medallion
        private const int OrderClaimed = 50;
        private const int OrderNextArrow = 58;  // over the threads, under the emblems
        private const int OrderReward = 60;
        private const int OrderBadge = 62;
        private const int OrderMarker = 70;
        private const int OrderCrack = 72;
        private const int OrderSelect = 80;

        private sealed class Roster
        {
            public readonly string Prefab;
            public readonly string Name;
            public readonly float Cost;
            public readonly int MinWedge;
            public readonly float Weight;
            public readonly bool Guest;

            public Roster(string prefab, string name, float cost, int minWedge, float weight, bool guest = false)
            {
                Prefab = prefab;
                Name = name;
                Cost = cost;
                MinWedge = minWedge;
                Weight = weight;
                Guest = guest;
            }
        }

        private sealed class RegionSpec
        {
            public string Name;
            public string Id;
            public string EnemiesText;
            public Color Colour;
            public Roster[] Roster;
            public string Boss;
            public string BossName;
            public string Champion;
            public string ChampionName;
            public float ChampionHealth = 4f;
            public float ChampionScale = 1.4f;
            public string MidChampion;
            public string MidChampionName;
            public string FirstHazard;
            public string FirstHazardName;
            public string SecondHazard;
            public string SecondHazardName;
            public string Ground;
        }

        // DESIGN 3.4: who lives where, what each costs the wave budget, and the wedge each first shows in.
        // The weight says how often the generator picks it; wedge 1 uses the two heaviest only.
        private static readonly RegionSpec[] Regions =
        {
            new RegionSpec
            {
                Name = "Garden", Id = "garden", Colour = new Color32(0x5f, 0x9a, 0x3c, 0xff), Ground = "hex_ground_garden",
                EnemiesText = "Basic Beetle, Mantis Spawn, Rolly Polly, Tick, Wolf Spider",
                Roster = new[]
                {
                    new Roster("Enemy_Basic", "Basic Beetle", 1.0f, 1, 3f),
                    new Roster("Enemy_MantisSpawn", "Mantis Spawn", 0.5f, 1, 2f),
                    new Roster("Enemy_RollyPolly", "Rolly Polly", 2.5f, 2, 1.5f),
                    new Roster("Enemy_Tick", "Tick", 2.5f, 2, 1f),
                    new Roster("Enemy_WolfSpider", "Wolf Spider", 4.0f, 4, 1f),
                    new Roster("Enemy_Bombardier", "Bombardier Beetle", 3.0f, 5, 1f, guest: true),
                },
                Boss = "Enemy_StagBeetle", BossName = "Stag Beetle",
                Champion = "Enemy_WolfSpider", ChampionName = "Wolf Spider",
                FirstHazard = "Hazard_WindGust", FirstHazardName = "Wind Gust",
                SecondHazard = "Hazard_BirdShadow", SecondHazardName = "Bird",
            },
            new RegionSpec
            {
                Name = "Swamp", Id = "swamp", Colour = new Color32(0x3f, 0x7f, 0x74, 0xff), Ground = "hex_ground_swamp",
                EnemiesText = "Basic Beetle, Silverfish, Wasp, Pond Skater, Medic Mite",
                Roster = new[]
                {
                    new Roster("Enemy_Basic", "Basic Beetle", 1.0f, 1, 3f),
                    new Roster("Enemy_Silverfish", "Silverfish", 1.2f, 1, 2f),
                    new Roster("Enemy_Wasp", "Wasp", 2.0f, 2, 1.5f),
                    new Roster("Enemy_PondSkater", "Pond Skater", 2.0f, 2, 1.5f),
                    new Roster("Enemy_MedicMite", "Medic Mite", 3.0f, 4, 1f),
                    new Roster("Enemy_WolfSpider", "Wolf Spider", 4.0f, 5, 1f, guest: true),
                },
                Boss = "Enemy_MarshToad", BossName = "Marsh Toad",
                Champion = "Enemy_Centipede", ChampionName = "Centipede", ChampionHealth = 1f, ChampionScale = 1f,
                FirstHazard = "Hazard_SapDrip", FirstHazardName = "Sap Drip",
                SecondHazard = "Hazard_PesticideHuman", SecondHazardName = "Pesticide",
            },
            new RegionSpec
            {
                Name = "Dunes", Id = "dunes", Colour = new Color32(0xc9, 0xa2, 0x5a, 0xff), Ground = "hex_ground_dunes",
                EnemiesText = "Scarab, Bombardier Beetle, Rhino Beetle, Basic Beetle",
                Roster = new[]
                {
                    new Roster("Enemy_Scarab", "Scarab", 0.6f, 1, 3f),
                    new Roster("Enemy_Bombardier", "Bombardier Beetle", 3.0f, 2, 1.5f),
                    new Roster("Enemy_RhinoBeetle", "Rhino Beetle", 4.0f, 2, 1f),
                    new Roster("Enemy_Basic", "Basic Beetle", 1.0f, 3, 2f),
                    new Roster("Enemy_MedicMite", "Medic Mite", 3.0f, 5, 1f, guest: true),
                },
                Boss = "Enemy_Antlion", BossName = "Antlion",
                Champion = "Enemy_RhinoBeetle", ChampionName = "Rhino Beetle",
                FirstHazard = "Hazard_DiatomaceousEarth", FirstHazardName = "Dust",
                SecondHazard = "Hazard_Sunbeam", SecondHazardName = "Sunbeam",
            },
            new RegionSpec
            {
                Name = "Moon", Id = "moon", Colour = new Color32(0x4a, 0x4f, 0x7a, 0xff), Ground = "hex_ground_moon",
                EnemiesText = "Moon Ants and every creature she commands",
                Roster = new[]
                {
                    new Roster("Enemy_MoonAnt", "Moon Ant", 1.5f, 1, 3f),
                    new Roster("Enemy_Scarab", "Scarab", 0.6f, 1, 2f),
                    new Roster("Enemy_MantisSpawn", "Mantis Spawn", 0.5f, 1, 1.5f),
                    new Roster("Enemy_Silverfish", "Silverfish", 1.2f, 1, 1.5f),
                    new Roster("Enemy_PondSkater", "Pond Skater", 2.0f, 1, 1f),
                    new Roster("Enemy_RollyPolly", "Rolly Polly", 2.5f, 2, 1f),
                    new Roster("Enemy_Wasp", "Wasp", 2.0f, 2, 1f),
                    new Roster("Enemy_Tick", "Tick", 2.5f, 2, 1f),
                    new Roster("Enemy_MedicMite", "Medic Mite", 3.0f, 2, 0.8f),
                    new Roster("Enemy_Bombardier", "Bombardier Beetle", 3.0f, 2, 0.8f),
                    new Roster("Enemy_RhinoBeetle", "Rhino Beetle", 4.0f, 3, 0.8f),
                    new Roster("Enemy_WolfSpider", "Wolf Spider", 4.0f, 3, 0.8f),
                },
                Boss = "Enemy_MoonQueen", BossName = "Moon Queen",
                // The Moon is always a boss hex: wedge 6 ends with the Moon Queen (the boss), wedge 3 with the
                // Queen Mantis (the mid champion). The champion line is never fielded; fight 7 is the real siege.
                Champion = "Enemy_QueenMantis", ChampionName = "Queen Mantis", ChampionHealth = 1f, ChampionScale = 1f,
                MidChampion = "Enemy_QueenMantis", MidChampionName = "Queen Mantis",
                FirstHazard = "Hazard_Eclipse", FirstHazardName = "Eclipse",
                SecondHazard = "Hazard_PesticideHuman", SecondHazardName = "Pesticide",
            },
        };

        // The board, 6 columns x 4 rows (24 hexes: 3 starts, 3 bosses, the Moon, the 3 kingdoms, 12 bonuses and
        // 2 tower hexes), odd rows pushed half a hex right (odd-r offset). Every kingdom of the catalogue has one
        // tile, a rival hill: its siege cuts a thread and frees nobody. The two tower hexes (row 0 column 2,
        // row 1 column 4) will unlock towers (HexEntry.Unlocks); until then they carry a placeholder bonus
        // (S and W). Each cell is
        // region:prize. Regions: S Swamp, G Garden, D Dunes, M Moon. Prizes: ST a start, BOSS the region's
        // boss, MOON the Moon Hill, k-<id> a kingdom tile, or a bonus letter:
        // H Honeydew, D damage, S speed, Q Queen health, C builder, W honeypot, B brood, A amber, P parcel.
        private static readonly string[] Board =
        {
            "S:ST  S:H            S:S         S:D       S:P       M:MOON",
            "S:W   S:BOSS         S:k-army    D:Q       D:W       D:B",
            "G:Q   G:k-carpenter  G:S         D:C       D:BOSS    D:H",
            "G:ST  G:A            G:BOSS      D:k-fire  D:D       D:ST",
        };

        private sealed class BuffSpec
        {
            public string Code;
            public string Name;
            public HexBuffKind Kind;
            public int Amount;
            public string Text;
            public int BossAmount;
            public string BossText;
            public string Emblem;
        }

        // Amounts and texts from DESIGN 3.5. The first four also have a doubled asset for a boss hex.
        private static readonly BuffSpec[] Buffs =
        {
            new BuffSpec { Code = "H", Name = "Honeydew", Kind = HexBuffKind.StartingHoneydew, Amount = 25, Text = "+25 Honeydew at start", BossAmount = 50, BossText = "+50 Honeydew at start", Emblem = "emblem_bonus_honeydew" },
            new BuffSpec { Code = "D", Name = "Damage", Kind = HexBuffKind.TowerDamagePercent, Amount = 3, Text = "+3% tower damage", BossAmount = 6, BossText = "+6% tower damage", Emblem = "emblem_bonus_damage" },
            new BuffSpec { Code = "S", Name = "Speed", Kind = HexBuffKind.AttackSpeedPercent, Amount = 3, Text = "+3% attack speed", BossAmount = 6, BossText = "+6% attack speed", Emblem = "emblem_bonus_speed" },
            new BuffSpec { Code = "Q", Name = "Queen", Kind = HexBuffKind.QueenHealth, Amount = 10, Text = "+10 Queen health", BossAmount = 20, BossText = "+20 Queen health", Emblem = "emblem_bonus_queen" },
            new BuffSpec { Code = "C", Name = "Builder", Kind = HexBuffKind.BuildCostPercent, Amount = 5, Text = "towers cost 5% less", Emblem = "emblem_bonus_builder" },
            new BuffSpec { Code = "W", Name = "Honeypot", Kind = HexBuffKind.WaveReward, Amount = 5, Text = "+5 Honeydew per wave", Emblem = "emblem_bonus_honeypot" },
            new BuffSpec { Code = "B", Name = "Brood", Kind = HexBuffKind.SiegeBrood, Amount = 10, Text = "+10 ants in every siege", Emblem = "emblem_bonus_brood" },
            new BuffSpec { Code = "A", Name = "Amber", Kind = HexBuffKind.AmberCache, Amount = 10, Text = "10 amber, once", Emblem = "emblem_bonus_amber" },
            new BuffSpec { Code = "P", Name = "Parcel", Kind = HexBuffKind.StartPowerUp, Amount = 1, Text = "a power-up at the start of every fight", Emblem = "emblem_bonus_parcel" },
        };

        // Which doubled bonus each region's boss hex gives.
        private static readonly Dictionary<char, HexBuffKind> BossBuffByRegion = new Dictionary<char, HexBuffKind>
        {
            { 'G', HexBuffKind.StartingHoneydew },
            { 'S', HexBuffKind.TowerDamagePercent },
            { 'D', HexBuffKind.AttackSpeedPercent },
        };

        // Strips in the art export that are cut into one file per frame (frame width in pixels).
        private static readonly Dictionary<string, int> Strips = new Dictionary<string, int>
        {
            { "wedge_fill", 128 }, { "wedge_outline", 128 }, { "wedge_won", 128 }, { "hex_moon_hill", 128 },
            { "map_marker_siege", 64 },
            // From export/fixes. Square frames except the strand (64 x 8); wedge_next has two rows of frames.
            { "wedge_next", 128 }, { "map_thread_strand", 64 }, { "map_thread_cap", 16 }, { "map_badge_siege", 48 },
        };

        // Frame heights of the strips that are more than one row high or not square.
        private static readonly Dictionary<string, int> StripHeights = new Dictionary<string, int>
        {
            { "wedge_next", 128 }, { "map_thread_strand", 8 },
        };

        // The hazard pictures the side panel shows (drawn for the battle rail; only read here).
        private const string HazardArtFolder = "Assets/_Game/Features/Hazards/Art";
        private static readonly Dictionary<string, string> HazardIcons = new Dictionary<string, string>
        {
            { "Hazard_WindGust", "icon_hazard_gust" }, { "Hazard_BirdShadow", "icon_hazard_bird" },
            { "Hazard_SapDrip", "icon_hazard_sap" }, { "Hazard_PesticideHuman", "icon_hazard_pesticide" },
            { "Hazard_DiatomaceousEarth", "icon_hazard_dust" }, { "Hazard_Sunbeam", "icon_hazard_sunbeam" },
            { "Hazard_Eclipse", "icon_hazard_eclipse" },
        };

        [MenuItem("Tools/Hold the Hill/World Map/Build World Map")]
        private static void BuildMenu()
        {
            if (!BuilderFreeze.Allow(nameof(WorldMapBuilder)))
            {
                return;
            }

            Build();
        }

        /// <summary>
        /// Batch entry: <c>-executeMethod HoldTheHill.EditorTools.WorldMapBuilder.BuildFromCommandLine</c>.
        /// Builds the World Map only. It touches no other scene, so it is safe as a step of <see cref="BetaBuildAll"/>.
        /// </summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(WorldMapBuilder)))
            {
                return;
            }

            Build();
            AssetDatabase.SaveAssets();
        }

        private static void Build()
        {
            AlphaCoreLoopBuilder.EnsureFolder(ArtFolder);
            AlphaCoreLoopBuilder.EnsureFolder(MapArtFolder);
            AlphaCoreLoopBuilder.EnsureFolder(DataFolder);
            AlphaCoreLoopBuilder.EnsureFolder(PrefabFolder);

            DrawArt();
            ImportMapArt();
            if (!BuildData())
            {
                return;
            }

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
            EnsureArt("Hex_Select", HexTexture, (x, y) => hex(x, y, 64f) && !hex(x, y, 58f), withOutline: false);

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

            // Buff icons, drawn in the kind's colour: a drop, a sword, a double chevron, a crown.
            EnsureArt("Icon_Buff_Honeydew", IconTexture, (x, y) =>
                Circle(x, y, 0f, -6f, 15f) || InTriangle(x, y, new Vector2(-13.5f, -1f), new Vector2(13.5f, -1f), new Vector2(0f, 25f)),
                withOutline: true, fill: new Color32(0xf2, 0xb3, 0x3d, 0xff));

            EnsureArt("Icon_Buff_Damage", IconTexture, (x, y) =>
                (Mathf.Abs(x) <= 4f && y >= -7f && y <= 19f)
                || InTriangle(x, y, new Vector2(-4f, 19f), new Vector2(4f, 19f), new Vector2(0f, 27f))
                || (Mathf.Abs(x) <= 13f && y >= -12f && y <= -7f)
                || (Mathf.Abs(x) <= 3f && y >= -21f && y <= -12f)
                || Circle(x, y, 0f, -23f, 4.5f),
                withOutline: true, fill: new Color32(0xe8, 0x58, 0x4a, 0xff));

            Func<float, float, float, bool> chevron = (x, y, tip) =>
                Mathf.Abs(y) <= 19f && x <= tip - 0.85f * Mathf.Abs(y) && x >= tip - 0.85f * Mathf.Abs(y) - 9f;
            EnsureArt("Icon_Buff_Speed", IconTexture, (x, y) => chevron(x, y, 3f) || chevron(x, y, 21f),
                withOutline: true, fill: new Color32(0x4f, 0xc3, 0xf7, 0xff));

            EnsureArt("Icon_Buff_Queen", IconTexture, (x, y) =>
            {
                bool jewels = Circle(x, y, 0f, 17f, 4f) || Circle(x, y, -19f, 15f, 4f) || Circle(x, y, 19f, 15f, 4f);
                if (Mathf.Abs(x) > 19f || y < -15f) return jewels;
                float ax = Mathf.Abs(x);
                float top = ax <= 9.5f ? Mathf.Lerp(16f, 1f, ax / 9.5f) : Mathf.Lerp(1f, 15f, (ax - 9.5f) / 9.5f);
                return y <= top || jewels;
            }, withOutline: true, fill: new Color32(0xd9, 0x59, 0x8c, 0xff));

            EnsureWonCheck();
        }

        private static bool Circle(float x, float y, float cx, float cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;

        // The won wedge's check badge, crisp pixels at the map art's scale (128 px a hex): a 26 px disc with a
        // 2 px dark rim and a dark tick, so won reads by shape on any ground and in every colour vision (AX 13).
        // About twice the area of the coin in the old won art, which still fits between medallion and edge.
        private const int WonCheckSize = 26;
        private static readonly Color32 WonCheckRim = new Color32(0x1d, 0x1a, 0x14, 0xff);
        private static readonly Color32 WonCheckFill = new Color32(0xa6, 0xea, 0x9c, 0xff);

        private static void EnsureWonCheck()
        {
            string path = ArtPath("Won_Check");
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path) != null)
            {
                return;
            }

            var pixels = new Color32[WonCheckSize * WonCheckSize];
            float half = WonCheckSize * 0.5f;
            var a = new Vector2(-6f, 0.5f);
            var b = new Vector2(-2f, -3.5f);
            var c = new Vector2(6f, 5f);
            for (int py = 0; py < WonCheckSize; py++)
            {
                for (int px = 0; px < WonCheckSize; px++)
                {
                    var p = new Vector2(px + 0.5f - half, py + 0.5f - half);
                    float d = p.magnitude;
                    Color32 colour = new Color32(0, 0, 0, 0);
                    if (d <= half)
                    {
                        bool tick = SegmentDistance(p, a, b) <= 1.6f || SegmentDistance(p, b, c) <= 1.6f;
                        colour = d > half - 2f || tick ? WonCheckRim : WonCheckFill;
                    }
                    pixels[py * WonCheckSize + px] = colour;
                }
            }

            var texture = new Texture2D(WonCheckSize, WonCheckSize, TextureFormat.RGBA32, false);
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
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            Debug.Log($"Drew {path}.");
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + t * ab)).magnitude;
        }

        // Where wedge i's check sits: on the line from the centre through the wedge's middle (wedge 1 points up
        // and right at 60 degrees, then clockwise), 0.67 of the way to the edge, clear of the medallion.
        internal static Vector3 WonCheckPosition(int wedge)
        {
            float angle = (60f - 60f * wedge) * Mathf.Deg2Rad;
            float apothem = HexSize * 0.8660254f;
            float distance = apothem * 0.775f;
            return new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, 0f);
        }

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
        private static void EnsureArt(string name, int size, Func<float, float, bool> inside, bool withOutline, Color? fill = null)
        {
            Color fillColour = fill ?? Color.white;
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
                    Color c = withOutline ? Color.Lerp(IconOutline, fillColour, dark > 0f ? white / dark : 0f) : fillColour;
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

        // ---- Map art (from the art export) ----------------------------------------------------

        private static string MapArtPath(string name) => $"{MapArtFolder}/{name}.png";

        /// <summary>A map sprite by its export name ("emblem_kingdom_sugar"; a strip's frame is "wedge_fill_1"). Null when it is not in the project.</summary>
        private static Sprite MapSprite(string name)
        {
            return string.IsNullOrEmpty(name) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(MapArtPath(name));
        }

        // The export folder keeps the land and emblem of every kingdom ever drawn ("hex_kingdom_bull",
        // "emblem_kingdom_bull"); only the catalogue's kingdoms come into the project. The region rims
        // ("hex_kingdom_rim_garden_a") are not a kingdom's and always come in.
        internal static bool IsArtOfAKingdomNotInTheGame(string name)
        {
            foreach (string prefix in new[] { "hex_kingdom_", "emblem_kingdom_" })
            {
                if (!name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string id = name.Substring(prefix.Length);
                return !id.StartsWith("rim_", StringComparison.Ordinal) && !KingdomCatalogue.TryFind(id, out _);
            }

            return false;
        }

        // Copies the map pieces in when the export folder is here and a piece is new or changed, cuts
        // the strips into one file per frame, and sets every piece to the pixel-art import.
        private static void ImportMapArt()
        {
            if (Directory.Exists(ArtExportFolder))
            {
                int copied = 0;
                var sources = new List<string>(Directory.GetFiles(ArtExportFolder, "*.png"));
                string fixes = ArtExportFolder + "/fixes";
                if (Directory.Exists(fixes))
                {
                    sources.AddRange(Directory.GetFiles(fixes, "*.png"));
                }

                foreach (string source in sources)
                {
                    string name = Path.GetFileNameWithoutExtension(source);
                    bool wanted = name.StartsWith("hex_") || name.StartsWith("emblem_") || name.StartsWith("map_") || name.StartsWith("wedge_")
                        || name.StartsWith("Icon40_");
                    if (!wanted || IsArtOfAKingdomNotInTheGame(name))
                    {
                        continue;
                    }

                    byte[] bytes = File.ReadAllBytes(source);
                    if (Strips.TryGetValue(name, out int frameWidth))
                    {
                        copied += CutStrip(name, bytes, frameWidth);
                    }
                    else if (WriteIfChanged(MapArtPath(name), bytes))
                    {
                        copied++;
                    }
                }

                Debug.Log($"Map art: {copied} piece(s) copied from {ArtExportFolder}.");
            }
            else
            {
                Debug.Log($"Map art: {ArtExportFolder} is not on this computer; using the copies in {MapArtFolder}.");
            }

            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(MapArtFolder, "*.png"))
            {
                var importer = AssetImporter.GetAtPath(file.Replace('\\', '/')) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                // The thread strand is tiled along its line, which needs a full-rectangle mesh.
                bool tiled = Path.GetFileName(file).StartsWith("map_thread_strand");
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                SpriteMeshType mesh = tiled ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
                TextureWrapMode wrap = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                bool right = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                    && Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit) && importer.filterMode == FilterMode.Point
                    && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed
                    && (!tiled || (settings.spriteMeshType == mesh && importer.wrapMode == wrap));
                if (right)
                {
                    continue;
                }

                if (tiled)
                {
                    settings.spriteMeshType = mesh;
                    importer.SetTextureSettings(settings);
                    importer.wrapMode = wrap;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static int CutStrip(string name, byte[] bytes, int frameWidth)
        {
            var strip = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            int written = 0;
            try
            {
                if (!strip.LoadImage(bytes))
                {
                    Debug.LogError($"Map art: could not read the strip {name}.png.");
                    return 0;
                }

                // Frames run left to right, then down the rows (a texture's y starts at the bottom).
                int frameHeight = StripHeights.TryGetValue(name, out int tall) ? tall : strip.height;
                int columns = strip.width / frameWidth;
                int frames = columns * (strip.height / frameHeight);
                for (int i = 0; i < frames; i++)
                {
                    var frame = new Texture2D(frameWidth, frameHeight, TextureFormat.RGBA32, false);
                    int y = strip.height - (i / columns + 1) * frameHeight;
                    frame.SetPixels(strip.GetPixels((i % columns) * frameWidth, y, frameWidth, frameHeight));
                    frame.Apply();
                    if (WriteIfChanged(MapArtPath($"{name}_{i + 1}"), frame.EncodeToPNG()))
                    {
                        written++;
                    }

                    Object.DestroyImmediate(frame);
                }
            }
            finally
            {
                Object.DestroyImmediate(strip);
            }

            return written;
        }

        private static bool WriteIfChanged(string path, byte[] bytes)
        {
            if (File.Exists(path))
            {
                byte[] old = File.ReadAllBytes(path);
                if (old.Length == bytes.Length)
                {
                    bool same = true;
                    for (int i = 0; i < old.Length && same; i++)
                    {
                        same = old[i] == bytes[i];
                    }

                    if (same)
                    {
                        return false;
                    }
                }
            }

            File.WriteAllBytes(path, bytes);
            return true;
        }

        // ---- Data -----------------------------------------------------------------------------

        private static string RegionPath(string name) => $"{DataFolder}/Region_{name}.asset";

        private static string BuffPath(string name) => $"{DataFolder}/Buff_{name}.asset";

        private static bool BuildData()
        {
            var regions = new Dictionary<char, RegionData>();
            foreach (RegionSpec spec in Regions)
            {
                RegionData region = WriteRegion(spec);
                if (region == null)
                {
                    return false;
                }

                regions[spec.Name[0]] = region;
            }

            var normalBuffs = new Dictionary<string, HexBuffData>();
            var bossBuffs = new Dictionary<HexBuffKind, HexBuffData>();
            foreach (BuffSpec spec in Buffs)
            {
                Sprite icon = MapSprite(spec.Emblem);
                normalBuffs[spec.Code] = WriteBuff(BuffPath(spec.Name), spec.Kind, spec.Amount, spec.Text, icon);
                if (spec.BossAmount > 0)
                {
                    bossBuffs[spec.Kind] = WriteBuff(BuffPath(spec.Name + "_Boss"), spec.Kind, spec.BossAmount, spec.BossText, icon);
                }
            }

            return WriteLayout(regions, normalBuffs, bossBuffs);
        }

        // Amount and text are written once (Inspector tuning survives a rerun); kind and icon are refreshed.
        private static HexBuffData WriteBuff(string path, HexBuffKind kind, int amount, string text, Sprite icon)
        {
            var buff = AssetDatabase.LoadAssetAtPath<HexBuffData>(path);
            if (buff == null)
            {
                buff = ScriptableObject.CreateInstance<HexBuffData>();
                buff.Amount = amount;
                buff.DisplayText = text;
                AssetDatabase.CreateAsset(buff, path);
            }

            buff.Kind = kind;
            if (icon != null)
            {
                buff.Icon = icon;
            }

            EditorUtility.SetDirty(buff);
            return buff;
        }

        private static GameObject LoadEnemy(string name) =>
            string.IsNullOrEmpty(name) ? null : AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{name}.prefab");

        private static GameObject LoadHazard(string name) =>
            string.IsNullOrEmpty(name) ? null : AssetDatabase.LoadAssetAtPath<GameObject>($"{HazardFolder}/{name}.prefab");

        private static RegionData WriteRegion(RegionSpec spec)
        {
            var roster = new List<RosterEntry>();
            foreach (Roster line in spec.Roster)
            {
                GameObject prefab = LoadEnemy(line.Prefab);
                if (prefab == null)
                {
                    Debug.LogError($"{spec.Name}: {line.Prefab} is missing under {EnemyFolder}; run Beta > Build Everything first.");
                    return null;
                }

                roster.Add(new RosterEntry
                {
                    Prefab = prefab, DisplayName = line.Name, Cost = line.Cost, MinWedge = line.MinWedge,
                    Weight = line.Weight, Guest = line.Guest,
                });
            }

            GameObject boss = LoadEnemy(spec.Boss);
            GameObject champion = LoadEnemy(spec.Champion);
            GameObject mid = LoadEnemy(spec.MidChampion);
            GameObject first = LoadHazard(spec.FirstHazard);
            GameObject second = LoadHazard(spec.SecondHazard);
            if (boss == null || champion == null || first == null || second == null || (spec.MidChampion != null && mid == null))
            {
                Debug.LogError($"{spec.Name}: a boss, champion or hazard prefab is missing; run Beta > Build Everything first.");
                return null;
            }

            string path = RegionPath(spec.Name);
            var region = AssetDatabase.LoadAssetAtPath<RegionData>(path);
            if (region == null)
            {
                region = ScriptableObject.CreateInstance<RegionData>();
                AssetDatabase.CreateAsset(region, path);
            }

            region.Id = spec.Id;
            region.DisplayName = spec.Name;
            region.Colour = spec.Colour;
            region.EnemiesText = spec.EnemiesText;
            region.BossName = spec.BossName;
            region.Roster = roster;
            region.Boss = boss;
            region.Champion = champion;
            region.ChampionName = spec.ChampionName;
            region.ChampionHealthFactor = spec.ChampionHealth;
            region.ChampionScale = spec.ChampionScale;
            region.MidChampion = mid;
            region.MidChampionName = spec.MidChampionName ?? "";
            region.FirstHazard = first;
            region.FirstHazardName = spec.FirstHazardName;
            region.SecondHazard = second;
            region.SecondHazardName = spec.SecondHazardName;
            region.LevelId = LevelCatalogue.FieldLevelId;
            EditorUtility.SetDirty(region);
            return region;
        }

        private static bool WriteLayout(Dictionary<char, RegionData> regions,
            Dictionary<string, HexBuffData> normalBuffs, Dictionary<HexBuffKind, HexBuffData> bossBuffs)
        {
            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>(LayoutPath);
            if (layout == null)
            {
                layout = ScriptableObject.CreateInstance<MapLayout>();
                AssetDatabase.CreateAsset(layout, LayoutPath);
            }

            layout.LayoutId = LayoutId;
            layout.MoonRegion = regions['M'];
            layout.Fields = AssetDatabase.LoadAssetAtPath<BattlefieldSet>(FieldsPath);
            if (layout.Fields == null)
            {
                Debug.LogError($"{FieldsPath} is missing; run the battlefield builder first.");
                return false;
            }

            if (layout.Tuning == null)
            {
                layout.Tuning = new FightTuning();
            }

            layout.Hexes = new List<HexEntry>();
            var bossesSeen = new Dictionary<char, int>();
            for (int row = 0; row < Board.Length; row++)
            {
                string[] cells = Board[row].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                for (int col = 0; col < cells.Length; col++)
                {
                    char regionCode = cells[col][0];
                    string prize = cells[col].Substring(2);
                    RegionSpec spec = Array.Find(Regions, r => r.Name[0] == regionCode);
                    var entry = new HexEntry { Coord = OffsetToAxial(col, row), KingdomId = "" };

                    if (prize == "MOON")
                    {
                        entry.Kind = HexKind.Moon;
                        entry.Ground = MapSprite("hex_moon_hill_1");
                        entry.Emblem = MapSprite("emblem_moon");
                    }
                    else if (prize == "ST")
                    {
                        entry.Region = regions[regionCode];
                        entry.Kind = HexKind.Start;
                        entry.Ground = GroundFor(spec, entry.Coord);
                        entry.Emblem = MapSprite("map_marker_start");
                    }
                    else if (prize == "BOSS")
                    {
                        entry.Region = regions[regionCode];
                        entry.Kind = HexKind.Boss;
                        entry.Buff = bossBuffs[BossBuffByRegion[regionCode]];
                        // F5: each region's own blighted boss ground, a then b; the shared one if missing.
                        bossesSeen.TryGetValue(regionCode, out int seen);
                        bossesSeen[regionCode] = seen + 1;
                        entry.Ground = MapSprite($"hex_ground_boss_{spec.Id}_{(seen % 2 == 0 ? "a" : "b")}")
                            ?? MapSprite("hex_ground_boss");
                        entry.Emblem = MapSprite("emblem_boss");
                    }
                    else if (prize.StartsWith("k-"))
                    {
                        string kingdom = prize.Substring(2);
                        if (!KingdomCatalogue.TryFind(kingdom, out _))
                        {
                            Debug.LogError($"The board names a kingdom the catalogue does not have: {kingdom}.");
                            return false;
                        }

                        entry.Region = regions[regionCode];
                        entry.Kind = HexKind.Normal;
                        entry.KingdomId = kingdom;
                        entry.Ground = MapSprite("hex_kingdom_" + kingdom);
                        // F5: the region's rim over the kingdom land (variant by hex parity).
                        entry.Rim = MapSprite($"hex_kingdom_rim_{spec.Id}_{((col + row) % 2 == 0 ? "a" : "b")}");
                        entry.Emblem = MapSprite("emblem_kingdom_" + kingdom);
                    }
                    else
                    {
                        if (!normalBuffs.TryGetValue(prize, out HexBuffData buff))
                        {
                            Debug.LogError($"The board has a prize code with no bonus: {prize}.");
                            return false;
                        }

                        entry.Region = regions[regionCode];
                        entry.Kind = HexKind.Normal;
                        entry.Buff = buff;
                        entry.Ground = GroundFor(spec, entry.Coord);
                        entry.Emblem = buff.Icon;
                    }

                    layout.Hexes.Add(entry);
                }
            }

            layout.Icons = BuildIcons();
            EditorUtility.SetDirty(layout);
            return true;
        }

        // Three drawings of each region's ground, spread so that no two neighbours match.
        private static Sprite GroundFor(RegionSpec spec, HexCoord coord)
        {
            int pick = (((coord.Q + 2 * coord.R) % 3) + 3) % 3;
            Sprite variant = pick == 0 ? null : MapSprite(spec.Ground + (pick == 1 ? "_b" : "_c"));
            return variant != null ? variant : MapSprite(spec.Ground);
        }

        // The pictures the side panel shows on a fight's row: every enemy prefab (its 40 px icon when one
        // is drawn for its sprite sheet, else its own sprite) and every hazard with a rail icon.
        private static List<MapIcon> BuildIcons()
        {
            var icons = new List<MapIcon>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { EnemyFolder }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                SpriteRenderer body = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
                if (body == null || body.sprite == null)
                {
                    continue;
                }

                Sprite drawn = body.sprite.texture != null ? MapSprite("Icon40_" + PlainSheetName(body.sprite.texture.name)) : null;
                icons.Add(new MapIcon { Name = prefab.name, Icon = drawn != null ? drawn : body.sprite });
            }

            foreach (KeyValuePair<string, string> hazard in HazardIcons)
            {
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{HazardArtFolder}/{hazard.Value}.png");
                if (icon != null)
                {
                    icons.Add(new MapIcon { Name = hazard.Key, Icon = icon });
                }
            }

            return icons;
        }

        // The outlined and rimmed copies of a creature sheet ("EnemyTick_Outline", "EnemyGrunt_Rim") share the
        // plain sheet's 40 px icon.
        private static string PlainSheetName(string sheet)
        {
            foreach (string suffix in new[] { BetaArtBuilder.RimSuffix, BetaArtBuilder.OutlineSuffix })
            {
                if (sheet.EndsWith(suffix, StringComparison.Ordinal))
                {
                    return sheet.Substring(0, sheet.Length - suffix.Length);
                }
            }

            return sheet;
        }

        // Odd-r offset (odd rows pushed right) to pointy-top axial.
        internal static HexCoord OffsetToAxial(int col, int row) => new HexCoord(col - (row - (row & 1)) / 2, row);

        // ---- Hex prefab -----------------------------------------------------------------------

        // Every visual is its own named SpriteRenderer, so art wiring can swap a sprite without code.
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

            Sprite hexFill = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath("Hex_Fill"));
            SpriteRenderer fill = Child(root, "Fill", hexFill, OrderFill);
            SpriteRenderer ground = Child(root, "Ground", null, OrderGround);
            // A kingdom tile's region rim (F5), over its land.
            SpriteRenderer rim = Child(root, "Rim", null, OrderRim);
            rim.enabled = false;
            // The six-way split, always drawn: every hex reads as six fights before any is won.
            SpriteRenderer dividers = Child(root, "Dividers", MapSprite("wedge_dividers"), OrderDividers);
            SpriteRenderer shade = Child(root, "Shade", hexFill, OrderShade);
            shade.color = new Color(0f, 0f, 0f, 0f);
            shade.enabled = false;

            var wedgeFills = new SpriteRenderer[FightTuning.WedgesPerHex];
            var wedgeLines = new SpriteRenderer[FightTuning.WedgesPerHex];
            var wonMarks = new SpriteRenderer[FightTuning.WedgesPerHex];
            var wonChecks = new SpriteRenderer[FightTuning.WedgesPerHex];
            Sprite check = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath("Won_Check"));
            for (int i = 0; i < FightTuning.WedgesPerHex; i++)
            {
                wedgeFills[i] = Child(root, $"Wedge {i + 1} Fill", MapSprite($"wedge_fill_{i + 1}"), OrderWedgeFill);
                wedgeLines[i] = Child(root, $"Wedge {i + 1} Outline", MapSprite($"wedge_outline_{i + 1}"), OrderWedgeLine);
                // The won wedge's green border: the outline art (the old won art's small coin gave way to the big
                // check badge below), tinted by HexTile.WonTint.
                wonMarks[i] = Child(root, $"Wedge {i + 1} Won Mark", MapSprite($"wedge_outline_{i + 1}"), OrderWonMark);
                wonChecks[i] = Child(root, $"Wedge {i + 1} Won Check", check, OrderWonCheck);
                wonChecks[i].transform.localPosition = WonCheckPosition(i);
                wedgeFills[i].enabled = false;
                wedgeLines[i].enabled = false;
                wonMarks[i].enabled = false;
                wonChecks[i].enabled = false;
            }

            Sprite claimed = MapSprite("map_overlay_claimed");
            SpriteRenderer outline = Child(root, "Claimed Outline", claimed != null ? claimed : AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath("Hex_Outline")), OrderClaimed);
            outline.enabled = false;
            SpriteRenderer reward = Child(root, "Reward Emblem", null, OrderReward);
            reward.transform.localScale = Vector3.one;
            SpriteRenderer buffIcon = Child(root, "Buff Badge", null, OrderBadge);
            buffIcon.enabled = false;
            // The next wedge's arrow: HexTile draws its sprite at run time, pointing at the medallion.
            SpriteRenderer nextArrow = Child(root, "Next Arrow", null, OrderNextArrow);
            nextArrow.enabled = false;
            SpriteRenderer marker = Child(root, "Thread Marker", null, OrderMarker);
            marker.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            marker.transform.localScale = Vector3.one * 0.6f;
            marker.enabled = false;
            SpriteRenderer crack = Child(root, "Lost Crack", MapSprite("wedge_crack"), OrderCrack);
            crack.transform.localPosition = new Vector3(-0.26f, -0.2f, 0f);
            crack.transform.localScale = Vector3.one * 1.5f;
            crack.enabled = false;
            SpriteRenderer select = Child(root, "Select Ring", AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath("Hex_Select")), OrderSelect);
            select.enabled = false;

            var so = new SerializedObject(tile);
            so.FindProperty("_fill").objectReferenceValue = fill;
            so.FindProperty("_ground").objectReferenceValue = ground;
            so.FindProperty("_rim").objectReferenceValue = rim;
            so.FindProperty("_shade").objectReferenceValue = shade;
            SetArray(so.FindProperty("_wedgeFills"), wedgeFills);
            SetArray(so.FindProperty("_wedgeOutlines"), wedgeLines);
            SetArray(so.FindProperty("_wedgeWonMarks"), wonMarks);
            SetArray(so.FindProperty("_wedgeWonChecks"), wonChecks);
            so.FindProperty("_outline").objectReferenceValue = outline;
            so.FindProperty("_reward").objectReferenceValue = reward;
            so.FindProperty("_buffIcon").objectReferenceValue = buffIcon;
            so.FindProperty("_marker").objectReferenceValue = marker;
            so.FindProperty("_crack").objectReferenceValue = crack;
            so.FindProperty("_select").objectReferenceValue = select;
            so.FindProperty("_tiedMarker").objectReferenceValue = MapSprite("map_marker_siege_1");
            so.FindProperty("_dividers").objectReferenceValue = dividers;
            so.FindProperty("_nextArrow").objectReferenceValue = nextArrow;
            SetArray(so.FindProperty("_siegeBadgeFrames"), new Object[]
            {
                MapSprite("map_badge_siege_1"), MapSprite("map_badge_siege_2"), MapSprite("map_badge_siege_3"), MapSprite("map_badge_siege_4"),
            });
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, HexPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void SetArray(SerializedProperty array, Object[] items)
        {
            array.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static SpriteRenderer Child(GameObject parent, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        // ---- Scene ----------------------------------------------------------------------------

        // The map screen's frame, at the 1920 x 1080 reference: a top bar, the side panel down the right,
        // thin rails left and below. Opaque, like the battle frame, so the board never runs under the UI.
        private const float TopBarHeight = 104f;

        // The kit button's own height (32 kit px): its frame is 11 kit px top and bottom and 12-14 at the sides, so
        // anything shorter squeezes the label in some kits (Sugar). Every map FrameButton uses it, and each width
        // leaves the widest frame (14 kit px = 42 a side) a middle wider than the label.
        private const float KitButtonHeight = 96f;
        private const float TopButtonHeight = KitButtonHeight;
        private const float PanelWidth = 540f;
        private const float RailThickness = 24f;
        private const float PanelPad = 32f;
        private const float PanelInner = PanelWidth - 2f * PanelPad;
        private const float TextSize = 24f; // 16 px on a 1280 x 720 screen: the smallest text on the map
        private const int FightRows = FightTuning.WedgesPerHex + 1;
        private const float RowsTop = -170f;
        private const float RowPitch = 74f;
        private const float RowHeight = 70f;
        private const float IconPlate = 40f;
        private const float IconPitch = 42f;
        private const int ColonyChips = 8;

        private static readonly Color ButtonBase = new Color(0.3f, 0.38f, 0.32f, 1f);
        private static readonly Color ActionBase = new Color(0.98f, 0.76f, 0.22f, 1f);
        private static readonly Color ActionText = new Color(0.1f, 0.08f, 0.03f, 1f);
        private static readonly Color EdgeColour = new Color(0.27f, 0.33f, 0.28f, 1f);
        private static readonly Color GoodText = new Color(0.72f, 0.95f, 0.66f, 1f);
        private static readonly Color NoteText = new Color(1f, 0.74f, 0.42f, 1f);

        // Rebuilt from empty each run. No EventSystem or AudioListener: the persistent UI and
        // Bootstrap scenes have them, and this scene always loads beside them.
        private static void BuildScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Loaded after the scene opened: opening a scene unloads loose assets (fileID 0 otherwise).
            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>(LayoutPath);
            var hexPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HexPrefabPath);
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            int uiLayer = LayerMask.NameToLayer("UI");

            var cameraGo = new GameObject("World Map Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            var boardGo = new GameObject("Hex Map");
            HexMapView view = boardGo.AddComponent<HexMapView>();
            var viewSo = new SerializedObject(view);
            viewSo.FindProperty("_hexPrefab").objectReferenceValue = hexPrefab != null ? hexPrefab.GetComponent<HexTile>() : null;
            viewSo.FindProperty("_hexSize").floatValue = HexSize;
            viewSo.FindProperty("_threadSprite").objectReferenceValue = MapSprite("map_thread");
            SetArray(viewSo.FindProperty("_strandFrames"), new Object[]
            {
                MapSprite("map_thread_strand_1"), MapSprite("map_thread_strand_2"), MapSprite("map_thread_strand_3"), MapSprite("map_thread_strand_4"),
            });
            viewSo.FindProperty("_strandCut").objectReferenceValue = MapSprite("map_thread_strand_9");
            viewSo.FindProperty("_capKnot").objectReferenceValue = MapSprite("map_thread_cap_1");
            viewSo.FindProperty("_capMoon").objectReferenceValue = MapSprite("map_thread_cap_2");
            viewSo.FindProperty("_capCut").objectReferenceValue = MapSprite("map_thread_cap_3");
            viewSo.FindProperty("_threadWidth").floatValue = 8f / PixelsPerUnit;
            viewSo.FindProperty("_threadSortingOrder").intValue = OrderThread;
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
            // The Settings UI size: the words grow or shrink inside the same boxes (the layout has no room to grow).
            canvasGo.AddComponent<SettingsTextSize>();
            Transform ui = canvasGo.transform;

            // The map wears the chosen kingdom's UI kit, like the battle frame; the plain kit before a choice.
            KingdomThemeSource theme = canvasGo.AddComponent<KingdomThemeSource>();
            var themeSo = new SerializedObject(theme);
            themeSo.FindProperty("_roster").objectReferenceValue = roster;
            themeSo.FindProperty("_plainWhenNone").boolValue = true;
            themeSo.ApplyModifiedPropertiesWithoutUndo();

            // The window the board shows through, and the frame round it.
            var windowGo = new GameObject("Board Window", typeof(RectTransform)) { layer = uiLayer };
            var window = (RectTransform)windowGo.transform;
            window.SetParent(ui, false);
            window.anchorMin = Vector2.zero;
            window.anchorMax = Vector2.one;
            window.offsetMin = new Vector2(RailThickness, RailThickness);
            window.offsetMax = new Vector2(-PanelWidth, -TopBarHeight);

            FramePiece(ui, "Left Rail", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(RailThickness, -TopBarHeight), uiLayer);
            FramePiece(ui, "Bottom Rail", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(-PanelWidth, RailThickness), uiLayer);
            Image topBar = FramePiece(ui, "Top Bar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -TopBarHeight), new Vector2(0f, 0f), uiLayer,
                KitSlot.MapTopBar);
            Image side = FramePiece(ui, "Side Panel", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-PanelWidth, 0f), new Vector2(0f, -TopBarHeight), uiLayer,
                KitSlot.MapSidePanel);
            WindowEdge(ui, uiLayer);

            MapSidePanel panel = MakeSidePanel(side, uiLayer);

            // Top bar, left to right: Home, Start over, threads cut, amber, the kingdom's badge. The two buttons are
            // the kit button's own 96 high (32 kit px): its frame is 11 kit px top and bottom and 12-14 at the sides,
            // so at 72 high the frame squeezed the label (Sugar). 96 leaves a 30 px middle for the 30 px label, and
            // the widths leave the widest frame (14 kit px a side) a middle wider than the label.
            float barMid = -(TopBarHeight - TopButtonHeight) / 2f;
            Button home = FrameButton(topBar.transform, "Home Button", WorldMapStrings.Home, 30, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)home.transform, new Vector2(0f, 1f), new Vector2(RailThickness, barMid), new Vector2(200f, TopButtonHeight));
            Button newCampaign = FrameButton(topBar.transform, "New Campaign Button", WorldMapStrings.NewCampaignShort, 30, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)newCampaign.transform, new Vector2(0f, 1f), new Vector2(RailThickness + 212f, barMid), new Vector2(280f, TopButtonHeight));

            TextMeshProUGUI threads = FrameText(topBar.transform, "Threads", string.Format(CampaignStrings.ThreadsFormat, 0, new FightTuning().ThreadsToReachMoon), 38, TextAlignmentOptions.Left, uiLayer, KitSlot.MapTopBar);
            AlphaRunFrameBuilder.Anchor(threads.rectTransform, new Vector2(0f, 0.5f), new Vector2(548f, 0f), new Vector2(400f, 64f));
            threads.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI amber = FrameText(topBar.transform, "Amber", string.Format(WorldMapStrings.AmberFormat, 0), 38, TextAlignmentOptions.Left, uiLayer, KitSlot.MapTopBar);
            AlphaRunFrameBuilder.Anchor(amber.rectTransform, new Vector2(0f, 0.5f), new Vector2(978f, 0f), new Vector2(300f, 64f));
            amber.textWrappingMode = TextWrappingModes.NoWrap;

            var badgeGo = new GameObject("Kingdom Badge", typeof(RectTransform)) { layer = uiLayer };
            badgeGo.transform.SetParent(topBar.transform, false);
            AlphaRunFrameBuilder.Anchor((RectTransform)badgeGo.transform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(PanelWidth - 48f, 72f));
            Image crest = AlphaRunFrameBuilder.MakeImage(badgeGo.transform, "Crest", Color.white, uiLayer);
            AlphaRunFrameBuilder.Anchor(crest.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            crest.preserveAspect = true;
            crest.raycastTarget = false;
            TextMeshProUGUI kingdomName = FrameText(badgeGo.transform, "Name", string.Empty, 38, TextAlignmentOptions.Left, uiLayer, KitSlot.MapTopBar);
            kingdomName.rectTransform.anchorMin = Vector2.zero;
            kingdomName.rectTransform.anchorMax = Vector2.one;
            kingdomName.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            kingdomName.rectTransform.offsetMin = new Vector2(76f, 0f);
            kingdomName.rectTransform.offsetMax = Vector2.zero;
            kingdomName.textWrappingMode = TextWrappingModes.NoWrap;
            kingdomName.enableAutoSizing = true;
            kingdomName.fontSizeMin = TextSize;
            kingdomName.fontSizeMax = 38;

            MapTopBar bar = topBar.gameObject.AddComponent<MapTopBar>();
            var barSo = new SerializedObject(bar);
            barSo.FindProperty("_amber").objectReferenceValue = amber;
            barSo.FindProperty("_threads").objectReferenceValue = threads;
            barSo.FindProperty("_roster").objectReferenceValue = roster;
            barSo.FindProperty("_badge").objectReferenceValue = badgeGo;
            barSo.FindProperty("_crest").objectReferenceValue = crest;
            barSo.FindProperty("_kingdom").objectReferenceValue = kingdomName;
            barSo.ApplyModifiedPropertiesWithoutUndo();

            // The ending: a box over the board on a 60% scrim, so the map (every thread cut) still shows through
            // but the box reads as the one thing to act on. One primary button (Keep playing); Start over is smaller.
            Image endingScrim = AlphaRunFrameBuilder.MakeImage(ui, "Ending Scrim", new Color(0f, 0f, 0f, 0.6f), uiLayer);
            AlphaRunFrameBuilder.Stretch(endingScrim.rectTransform, Vector2.zero);
            Image complete = AlphaRunFrameBuilder.MakeImage(endingScrim.transform, "Ending Panel", HudLayoutBuilder.FrameColor, uiLayer);
            AlphaRunFrameBuilder.Anchor(complete.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-(PanelWidth - RailThickness) / 2f, -TopBarHeight / 2f + RailThickness / 2f), new Vector2(980f, 480f));
            KitDressing.Image(complete, KitSlot.Dialog);
            TextMeshProUGUI completeTitle = FrameText(complete.transform, "Title", CampaignStrings.EndingTitle, 56, TextAlignmentOptions.Center, uiLayer, KitSlot.Dialog);
            AlphaRunFrameBuilder.Anchor(completeTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(900f, 80f));
            TextMeshProUGUI completeBody = FrameText(complete.transform, "Body", CampaignStrings.EndingBody, 32, TextAlignmentOptions.Center, uiLayer, KitSlot.Dialog);
            AlphaRunFrameBuilder.Anchor(completeBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(860f, 140f));
            Button keepViewing = ActionButton(complete.transform, "Keep Playing", CampaignStrings.EndingKeepPlaying, 40, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)keepViewing.transform, new Vector2(0.5f, 0.5f), new Vector2(-120f, -150f), new Vector2(420f, 96f));
            Button startOver = FrameButton(complete.transform, "Start Over", WorldMapStrings.StartOver, 30, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)startOver.transform, new Vector2(0.5f, 0.5f), new Vector2(260f, -150f), new Vector2(280f, KitButtonHeight));
            endingScrim.gameObject.SetActive(false);

            // Abandon-campaign confirm: dims the whole screen, with the question in a box.
            Image confirm = AlphaRunFrameBuilder.MakeImage(ui, "Confirm Panel", new Color(0f, 0f, 0f, 0.7f), uiLayer);
            AlphaRunFrameBuilder.Stretch(confirm.rectTransform, Vector2.zero);
            Image confirmBox = AlphaRunFrameBuilder.MakeImage(confirm.transform, "Box", HudLayoutBuilder.FrameColor, uiLayer);
            AlphaRunFrameBuilder.Anchor(confirmBox.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 320f));
            KitDressing.Image(confirmBox, KitSlot.Dialog);
            TextMeshProUGUI confirmText = FrameText(confirmBox.transform, "Text", WorldMapStrings.ConfirmNewCampaign, 40, TextAlignmentOptions.Center, uiLayer, KitSlot.Dialog);
            AlphaRunFrameBuilder.Anchor(confirmText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(900f, 110f));
            // Yes at the kit button's height, and No beside it at the same height so the pair lines up.
            Button no = ActionButton(confirmBox.transform, "No", WorldMapStrings.No, 34, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)no.transform, new Vector2(0.5f, 0.5f), new Vector2(-190f, -80f), new Vector2(340f, KitButtonHeight));
            Button yes = FrameButton(confirmBox.transform, "Yes", WorldMapStrings.Yes, 34, uiLayer);
            AlphaRunFrameBuilder.Anchor((RectTransform)yes.transform, new Vector2(0.5f, 0.5f), new Vector2(190f, -80f), new Vector2(340f, KitButtonHeight));
            confirm.gameObject.SetActive(false);

            // No coach mark of its own: the UI scene's (always loaded) shows the map's lessons. Two of them stacked
            // every hint twice and a click closed only one (R2 #8).

            var screenGo = new GameObject("World Map Screen");
            WorldMapScreen screen = screenGo.AddComponent<WorldMapScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("_layout").objectReferenceValue = layout;
            so.FindProperty("_view").objectReferenceValue = view;
            so.FindProperty("_panel").objectReferenceValue = panel;
            so.FindProperty("_topBar").objectReferenceValue = bar;
            so.FindProperty("_completePanel").objectReferenceValue = endingScrim.gameObject;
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

            MapBoardFit fit = cameraGo.AddComponent<MapBoardFit>();
            var fitSo = new SerializedObject(fit);
            fitSo.FindProperty("_camera").objectReferenceValue = camera;
            fitSo.FindProperty("_view").objectReferenceValue = view;
            fitSo.FindProperty("_layout").objectReferenceValue = layout;
            fitSo.FindProperty("_window").objectReferenceValue = window;
            fitSo.FindProperty("_hexSize").floatValue = HexSize;
            fitSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // One opaque piece of the frame, in the kit's panel art once a kingdom is chosen.
        private static Image FramePiece(Transform ui, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, int layer,
            KitSlot slot = KitSlot.Panel)
        {
            Image piece = AlphaRunFrameBuilder.MakeImage(ui, name, HudLayoutBuilder.FrameColor, layer);
            RectTransform rect = piece.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            KitDressing.Image(piece, slot);
            return piece;
        }

        // The board window's edge, drawn over the inner sides of the bars and rails so the frame reads as one
        // piece, as in the battle (HudLayoutBuilder.InnerEdge): the kit's well border with its middle left open,
        // over thin flat strips (the look with no kit). Never catches the pointer.
        private const float EdgeOverlap = 8f;

        private static void WindowEdge(Transform ui, int layer)
        {
            const float strip = 3f;
            Image edge = AlphaRunFrameBuilder.MakeImage(ui, "Window Edge", new Color(1f, 1f, 1f, 0f), layer);
            RectTransform rect = edge.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(RailThickness - EdgeOverlap, RailThickness - EdgeOverlap);
            rect.offsetMax = new Vector2(-(PanelWidth - EdgeOverlap), -(TopBarHeight - EdgeOverlap));
            edge.raycastTarget = false;
            edge.type = Image.Type.Sliced;
            edge.fillCenter = false;
            // F6: the kit's map-window border (centre clear), like the battle board's.
            KitDressing.Image(edge, KitSlot.RailInnerEdge, animate: false);

            float inset = EdgeOverlap - strip;
            for (int i = 0; i < 4; i++)
            {
                bool horizontal = i < 2;
                bool far = i % 2 == 1;
                Image line = AlphaRunFrameBuilder.MakeImage(rect, $"Strip {i}", EdgeColour, layer);
                line.raycastTarget = false;
                RectTransform r = line.rectTransform;
                if (horizontal)
                {
                    r.anchorMin = new Vector2(0f, far ? 1f : 0f);
                    r.anchorMax = new Vector2(1f, far ? 1f : 0f);
                    r.pivot = new Vector2(0.5f, far ? 1f : 0f);
                    r.offsetMin = new Vector2(inset, far ? -inset - strip : inset);
                    r.offsetMax = new Vector2(-inset, far ? -inset : inset + strip);
                }
                else
                {
                    r.anchorMin = new Vector2(far ? 1f : 0f, 0f);
                    r.anchorMax = new Vector2(far ? 1f : 0f, 1f);
                    r.pivot = new Vector2(far ? 1f : 0f, 0.5f);
                    r.offsetMin = new Vector2(far ? -inset - strip : inset, inset);
                    r.offsetMax = new Vector2(far ? -inset : inset + strip, -inset);
                }
            }
        }

        // Frame text: the team font (the thin pixel fonts are too hard to read small), near-white, never
        // pale yellow; in a kit it takes the colour the kit gives text on that piece.
        private static TextMeshProUGUI FrameText(Transform parent, string name, string content, float size,
            TextAlignmentOptions alignment, int layer, KitSlot colourFrom)
        {
            TextMeshProUGUI text = AlphaRunFrameBuilder.MakeText(parent, name, content, Mathf.RoundToInt(size), alignment, layer);
            text.color = HudLayoutBuilder.PlateTextColor;
            text.textWrappingMode = TextWrappingModes.Normal;
            KitDressing.Text(text, KitText.Role.Small, colourFrom);
            return text;
        }

        // A frame button: a flat block that lights up under the pointer and with keyboard focus; the
        // kit's button pieces once a kingdom is chosen. Never the default white uGUI button.
        private static Button FrameButton(Transform parent, string name, string label, float size, int layer)
        {
            Button button = AlphaRunFrameBuilder.MakeButton(parent, name, label, layer);
            Style(button, ButtonBase, HudLayoutBuilder.PlateTextColor, size);
            return button;
        }

        // The one bright button of a screen or box: what the player most likely wants next.
        private static Button ActionButton(Transform parent, string name, string label, float size, int layer)
        {
            Button button = AlphaRunFrameBuilder.MakeButton(parent, name, label, layer);
            Style(button, ActionBase, ActionText, size, fight: true);
            return button;
        }

        // fight: the kit's own Fight looks (F6, accent face) instead of its plain buttons.
        private static void Style(Button button, Color fill, Color textColour, float size, bool fight = false)
        {
            if (button.targetGraphic is Image graphic)
            {
                graphic.sprite = null;
                graphic.type = Image.Type.Simple;
                graphic.color = fill;
            }

            ColorBlock colours = button.colors;
            colours.normalColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colours.highlightedColor = Color.white;
            colours.selectedColor = Color.white;
            colours.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
            colours.disabledColor = new Color(0.42f, 0.42f, 0.42f, 0.75f);
            colours.fadeDuration = 0.05f;
            button.colors = colours;

            KitSlot normal = fight ? KitSlot.FightNormal : KitSlot.ButtonNormal;
            if (fight)
            {
                KitDressing.Button(button, KitSlot.FightNormal, KitSlot.FightHover, KitSlot.FightPressed, KitSlot.FightDisabled);
            }
            else
            {
                KitDressing.Button(button);
            }

            foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true))
            {
                text.fontSize = size;
                text.color = textColour;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                KitDressing.Text(text, KitText.Role.Small, normal);
            }
        }

        // The side panel's contents. Top down: the hex's name, its region and distance, its prize, the
        // fights. Bottom up: the Fight button, the colony's bonuses (or "Change start").
        private static MapSidePanel MakeSidePanel(Image back, int layer)
        {
            TextMeshProUGUI title = PanelText(back.transform, "Title", 38, -24f, 44f, layer);
            title.enableAutoSizing = true;
            title.fontSizeMin = 26;
            title.fontSizeMax = 38;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI region = PanelText(back.transform, "Region", TextSize, -68f, 30f, layer);
            region.textWrappingMode = TextWrappingModes.NoWrap;

            // The prize: the same emblem the hex shows, with its words beside it.
            Image emblem = AlphaRunFrameBuilder.MakeImage(back.transform, "Reward Emblem", Color.white, layer);
            TopLeft(emblem.rectTransform, new Vector2(PanelPad, -100f), new Vector2(64f, 64f));
            emblem.preserveAspect = true;
            emblem.raycastTarget = false;
            TextMeshProUGUI reward = AlphaRunFrameBuilder.MakeText(back.transform, "Reward", string.Empty, 26, TextAlignmentOptions.Left, layer);
            TopLeft(reward.rectTransform, new Vector2(PanelPad + 76f, -100f), new Vector2(PanelInner - 76f, 64f));
            reward.textWrappingMode = TextWrappingModes.Normal;
            reward.enableAutoSizing = true;
            reward.fontSizeMin = TextSize;
            reward.fontSizeMax = 26;
            reward.color = GoodText;

            var rows = new GameObject[FightRows];
            var rowBacks = new Image[FightRows];
            var rowTitles = new TMP_Text[FightRows];
            var rowDetails = new TMP_Text[FightRows];
            var rowStates = new TMP_Text[FightRows];
            var rowMore = new TMP_Text[FightRows];
            var enemyIcons = new Image[FightRows * MapSidePanel.EnemySlots];
            var hazardIcons = new Image[FightRows * MapSidePanel.HazardSlots];
            var contents = new RectTransform[FightRows];
            var kitLater = new KitImage[FightRows];
            var kitNext = new KitImage[FightRows];
            var kitWon = new KitImage[FightRows];
            for (int i = 0; i < FightRows; i++)
            {
                Image row = AlphaRunFrameBuilder.MakeImage(back.transform, $"Fight Row {i + 1}", new Color(0f, 0f, 0f, 0.45f), layer);
                TopLeft(row.rectTransform, new Vector2(PanelPad, RowsTop - i * RowPitch), new Vector2(PanelInner, RowHeight));
                row.raycastTarget = false;

                // F6: the kit's row pieces, one per state, behind everything (MapSidePanel shows one). Clear with no kit.
                kitLater[i] = RowKitPiece(row.transform, "Kit Later", KitSlot.MapRowNormal, RowKitHeight, layer);
                kitNext[i] = RowKitPiece(row.transform, "Kit Next", KitSlot.MapRowNext, RowKitNextHeight, layer);
                kitWon[i] = RowKitPiece(row.transform, "Kit Won", KitSlot.MapRowWon, RowKitHeight, layer);

                // Everything on the row. On a kit row MapSidePanel insets it clear of the piece's sides (its state
                // icon on the left, its frame on the right); the state word and the hazards hang from its right edge.
                var contentGo = new GameObject("Content", typeof(RectTransform)) { layer = layer };
                contentGo.transform.SetParent(row.transform, false);
                var content = (RectTransform)contentGo.transform;
                content.anchorMin = Vector2.zero;
                content.anchorMax = Vector2.one;
                content.pivot = new Vector2(0f, 1f);
                content.offsetMin = Vector2.zero;
                content.offsetMax = Vector2.zero;
                contents[i] = content;

                TextMeshProUGUI rowTitle = AlphaRunFrameBuilder.MakeText(content, "Title", string.Empty, 26, TextAlignmentOptions.TopLeft, layer);
                TopLeft(rowTitle.rectTransform, new Vector2(10f, -1f), new Vector2(330f, 30f));
                rowTitle.textWrappingMode = TextWrappingModes.NoWrap;
                rowTitle.fontStyle = FontStyles.Bold;

                TextMeshProUGUI rowState = AlphaRunFrameBuilder.MakeText(content, "State", string.Empty, (int)TextSize, TextAlignmentOptions.TopRight, layer);
                TopRight(rowState.rectTransform, new Vector2(-10f, -2f), new Vector2(150f, 30f));
                rowState.textWrappingMode = TextWrappingModes.NoWrap;
                rowState.fontStyle = FontStyles.Bold;

                // Words, for a row with no pictures (a Boot Camp lesson, the siege): one line, to the row's right edge.
                TextMeshProUGUI rowDetail = AlphaRunFrameBuilder.MakeText(content, "Detail", string.Empty, (int)TextSize, TextAlignmentOptions.TopLeft, layer);
                RectTransform detailRect = rowDetail.rectTransform;
                detailRect.anchorMin = new Vector2(0f, 1f);
                detailRect.anchorMax = new Vector2(1f, 1f);
                detailRect.pivot = new Vector2(0f, 1f);
                detailRect.offsetMin = new Vector2(10f, -34f - 32f);
                detailRect.offsetMax = new Vector2(-10f, -34f);
                rowDetail.textWrappingMode = TextWrappingModes.NoWrap;
                rowDetail.overflowMode = TextOverflowModes.Ellipsis;

                // Pictures: the enemies from the left, the hazards against the right edge.
                for (int slot = 0; slot < MapSidePanel.EnemySlots; slot++)
                {
                    enemyIcons[i * MapSidePanel.EnemySlots + slot] = IconPlateAt(content, $"Enemy {slot + 1}", 8f + slot * IconPitch, layer);
                }

                TextMeshProUGUI more = AlphaRunFrameBuilder.MakeText(content, "More", string.Empty, (int)TextSize, TextAlignmentOptions.Left, layer);
                TopLeft(more.rectTransform, new Vector2(8f + MapSidePanel.EnemySlots * IconPitch, -33f), new Vector2(44f, 34f));
                more.textWrappingMode = TextWrappingModes.NoWrap;
                more.gameObject.SetActive(false);

                for (int slot = 0; slot < MapSidePanel.HazardSlots; slot++)
                {
                    float fromRight = 8f + (MapSidePanel.HazardSlots - 1 - slot) * IconPitch;
                    Image hazard = IconPlateAt(content, $"Hazard {slot + 1}", 0f, layer);
                    TopRight((RectTransform)hazard.transform.parent, new Vector2(-fromRight, -32f), new Vector2(IconPlate, 36f));
                    hazardIcons[i * MapSidePanel.HazardSlots + slot] = hazard;
                }

                rows[i] = row.gameObject;
                rowBacks[i] = row;
                rowTitles[i] = rowTitle;
                rowDetails[i] = rowDetail;
                rowStates[i] = rowState;
                rowMore[i] = more;
            }

            TextMeshProUGUI note = PanelText(back.transform, "Note", TextSize, RowsTop - FightRows * RowPitch - 2f, 58f, layer);
            note.color = NoteText;

            // Bottom up.
            Button action = ActionButton(back.transform, "Action Button", CampaignStrings.Fight, 44, layer);
            AlphaRunFrameBuilder.Anchor((RectTransform)action.transform, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(PanelInner, 92f));
            foreach (TMP_Text label in action.GetComponentsInChildren<TMP_Text>(true))
            {
                label.fontStyle = FontStyles.Bold;
            }

            // Between the action button (26-118) and the note's box (bottom at 228); it takes the colony line's place.
            Button secondary = FrameButton(back.transform, "Secondary Button", WorldMapStrings.ChangeStart, 30, layer);
            AlphaRunFrameBuilder.Anchor((RectTransform)secondary.transform, new Vector2(0.5f, 0f), new Vector2(0f, 124f), new Vector2(360f, KitButtonHeight));

            // The colony's bonuses: a heading and two rows of four picture-and-total chips.
            TextMeshProUGUI colony = FrameText(back.transform, "Colony", WorldMapStrings.ColonyEmpty, TextSize, TextAlignmentOptions.BottomLeft, layer, KitSlot.MapSidePanel);
            AlphaRunFrameBuilder.Anchor(colony.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(PanelInner, 30f));
            colony.textWrappingMode = TextWrappingModes.NoWrap;

            var colonyRow = new GameObject("Colony Chips", typeof(RectTransform)) { layer = layer };
            colonyRow.transform.SetParent(back.transform, false);
            AlphaRunFrameBuilder.Anchor((RectTransform)colonyRow.transform, new Vector2(0.5f, 0f), new Vector2(0f, 122f), new Vector2(PanelInner, 66f));
            var chipIcons = new Image[ColonyChips];
            var chipTexts = new TMP_Text[ColonyChips];
            float chipWidth = PanelInner / 4f;
            for (int i = 0; i < ColonyChips; i++)
            {
                float x = (i % 4) * chipWidth;
                float y = -(i / 4) * 34f;
                Image icon = AlphaRunFrameBuilder.MakeImage(colonyRow.transform, $"Chip {i + 1} Icon", Color.white, layer);
                TopLeft(icon.rectTransform, new Vector2(x, y), new Vector2(32f, 32f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                TextMeshProUGUI text = FrameText(colonyRow.transform, $"Chip {i + 1} Text", string.Empty, TextSize, TextAlignmentOptions.Left, layer, KitSlot.MapSidePanel);
                TopLeft(text.rectTransform, new Vector2(x + 36f, y), new Vector2(chipWidth - 38f, 32f));
                text.textWrappingMode = TextWrappingModes.NoWrap;
                chipIcons[i] = icon;
                chipTexts[i] = text;
            }

            colonyRow.SetActive(false);

            MapSidePanel panel = back.gameObject.AddComponent<MapSidePanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_region").objectReferenceValue = region;
            so.FindProperty("_emblem").objectReferenceValue = emblem;
            so.FindProperty("_reward").objectReferenceValue = reward;
            SetArray(so.FindProperty("_rows"), rows);
            SetArray(so.FindProperty("_rowBacks"), rowBacks);
            SetArray(so.FindProperty("_rowTitles"), rowTitles);
            SetArray(so.FindProperty("_rowDetails"), rowDetails);
            SetArray(so.FindProperty("_rowStates"), rowStates);
            SetArray(so.FindProperty("_rowEnemyIcons"), enemyIcons);
            SetArray(so.FindProperty("_rowHazardIcons"), hazardIcons);
            SetArray(so.FindProperty("_rowMore"), rowMore);
            SetArray(so.FindProperty("_rowContents"), contents);
            SetArray(so.FindProperty("_rowKitLater"), kitLater);
            SetArray(so.FindProperty("_rowKitNext"), kitNext);
            SetArray(so.FindProperty("_rowKitWon"), kitWon);
            so.FindProperty("_note").objectReferenceValue = note;
            so.FindProperty("_actionButton").objectReferenceValue = action;
            so.FindProperty("_actionLabel").objectReferenceValue = action.GetComponentInChildren<TMP_Text>(true);
            so.FindProperty("_colony").objectReferenceValue = colony;
            so.FindProperty("_colonyRow").objectReferenceValue = colonyRow;
            SetArray(so.FindProperty("_colonyIcons"), chipIcons);
            SetArray(so.FindProperty("_colonyTexts"), chipTexts);
            so.FindProperty("_secondaryButton").objectReferenceValue = secondary;
            so.FindProperty("_secondaryLabel").objectReferenceValue = secondary.GetComponentInChildren<TMP_Text>(true);
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        // A fight row's kit piece for one state (F6 MapRow*), hidden until MapSidePanel shows it, centred on the
        // 70-high row. 474 wide: the piece's 158 kit px, so no part tile at the right. The later and won pieces are
        // 74 high (the rows are 74 apart; Tiled draws the left edge from the bottom up, and 74 keeps the Won check
        // whole). The next piece has a thicker frame, so it keeps its own 84 (28 kit px): its frame then clears the
        // title and the pictures, and it reaches only into the next rows' clear margins.
        private const float RowKitWidth = 474f;
        private const float RowKitHeight = 74f;
        private const float RowKitNextHeight = 84f;

        private static KitImage RowKitPiece(Transform row, string name, KitSlot slot, float height, int layer)
        {
            Image image = AlphaRunFrameBuilder.MakeImage(row, name, new Color(1f, 1f, 1f, 0f), layer);
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(RowKitWidth, height);
            KitImage kit = KitDressing.Image(image, slot, animate: false);
            image.gameObject.SetActive(false);
            return kit;
        }

        // A plate with a picture on it, on a fight row's second line. Returns the picture.
        private static Image IconPlateAt(Transform row, string name, float x, int layer)
        {
            Image plate = AlphaRunFrameBuilder.MakeImage(row, name, new Color(0f, 0f, 0f, 0.35f), layer);
            TopLeft(plate.rectTransform, new Vector2(x, -32f), new Vector2(IconPlate, 36f));
            plate.raycastTarget = false;
            Image icon = AlphaRunFrameBuilder.MakeImage(plate.transform, "Icon", Color.white, layer);
            AlphaRunFrameBuilder.Stretch(icon.rectTransform, Vector2.zero);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            plate.gameObject.SetActive(false);
            return icon;
        }

        // Anchored to the parent's top-left corner, measured from it (y down is negative).
        private static void TopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // Anchored to the parent's top-right corner, measured from it (x left and y down are negative).
        private static void TopRight(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static TextMeshProUGUI PanelText(Transform parent, string name, float fontSize, float top, float height, int layer)
        {
            TextMeshProUGUI text = FrameText(parent, name, string.Empty, fontSize, TextAlignmentOptions.TopLeft, layer, KitSlot.MapSidePanel);
            TopLeft(text.rectTransform, new Vector2(PanelPad, top), new Vector2(PanelInner, height));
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

                Debug.Log($"Region_{spec.Name}: id {region.Id}, roster {region.Roster.Count}, boss {Named(region.Boss)}, "
                          + $"champion {Named(region.Champion)} x{region.ChampionHealthFactor}, mid {Named(region.MidChampion)}, "
                          + $"hazards {Named(region.FirstHazard)} + {Named(region.SecondHazard)}");
            }

            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>(LayoutPath);
            Debug.Log(layout == null ? "Map_Handmade is MISSING." : $"Map_Handmade: {layout.Hexes.Count} hexes, layout id {layout.LayoutId}, "
                + $"{layout.KingdomTileCount} kingdom tiles, fields {Named(layout.Fields)}, moon region {Named(layout.MoonRegion)}");
            if (layout != null)
            {
                var counts = new Dictionary<string, int>();
                int noGround = 0;
                int noEmblem = 0;
                foreach (HexEntry e in layout.Hexes)
                {
                    string key = e.IsKingdomTile ? "kingdom" : e.Buff != null ? e.Buff.name : $"none ({e.Kind})";
                    counts.TryGetValue(key, out int n);
                    counts[key] = n + 1;
                    if (e.Ground == null) noGround++;
                    if (e.Emblem == null) noEmblem++;
                }
                var parts = new List<string>();
                foreach (KeyValuePair<string, int> kv in counts) parts.Add($"{kv.Key} x{kv.Value}");
                Debug.Log("Map_Handmade prizes: " + string.Join(", ", parts) + $"; hexes with no ground art {noGround}, no emblem {noEmblem}");
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            WorldMapScreen screen = AlphaRunFrameBuilder.FindInScene<WorldMapScreen>(scene);
            if (screen == null)
            {
                Debug.LogError("World Map Screen is missing from the WorldMap scene after save and reopen.");
                return;
            }

            var so = new SerializedObject(screen);
            Debug.Log($"World Map Screen: layout = {AlphaRunFrameBuilder.Name(so, "_layout")}, view = {AlphaRunFrameBuilder.Name(so, "_view")}, "
                      + $"panel = {AlphaRunFrameBuilder.Name(so, "_panel")}, ending = {AlphaRunFrameBuilder.Name(so, "_completePanel")}, "
                      + $"home = {AlphaRunFrameBuilder.Name(so, "_homeButton")}, new campaign = {AlphaRunFrameBuilder.Name(so, "_newCampaignButton")}, "
                      + $"confirm = {AlphaRunFrameBuilder.Name(so, "_confirmPanel")}, coach mark = {(AlphaRunFrameBuilder.FindInScene<CoachMark>(scene) != null ? "DUPLICATE" : "the UI scene's")}");

            MapSidePanel panel = AlphaRunFrameBuilder.FindInScene<MapSidePanel>(scene);
            if (panel != null)
            {
                var panelSo = new SerializedObject(panel);
                Debug.Log($"Side Panel: rows = {panelSo.FindProperty("_rows").arraySize}, emblem = {AlphaRunFrameBuilder.Name(panelSo, "_emblem")}, "
                          + $"reward = {AlphaRunFrameBuilder.Name(panelSo, "_reward")}, threads = {AlphaRunFrameBuilder.Name(panelSo, "_threads")}, "
                          + $"colony = {AlphaRunFrameBuilder.Name(panelSo, "_colony")}, secondary = {AlphaRunFrameBuilder.Name(panelSo, "_secondaryButton")}");
            }

            HexMapView view = AlphaRunFrameBuilder.FindInScene<HexMapView>(scene);
            if (view != null)
            {
                var viewSo = new SerializedObject(view);
                Debug.Log($"Hex Map: prefab = {AlphaRunFrameBuilder.Name(viewSo, "_hexPrefab")}, thread = {AlphaRunFrameBuilder.Name(viewSo, "_threadSprite")}");
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HexPrefabPath);
            HexTile tile = prefab != null ? prefab.GetComponent<HexTile>() : null;
            if (tile != null)
            {
                var tileSo = new SerializedObject(tile);
                Debug.Log($"Hex_Base: fill = {AlphaRunFrameBuilder.Name(tileSo, "_fill")}, ground = {AlphaRunFrameBuilder.Name(tileSo, "_ground")}, "
                          + $"wedges = {tileSo.FindProperty("_wedgeFills").arraySize}, claimed = {AlphaRunFrameBuilder.Name(tileSo, "_outline")}, "
                          + $"reward = {AlphaRunFrameBuilder.Name(tileSo, "_reward")}, marker sprite = {AlphaRunFrameBuilder.Name(tileSo, "_tiedMarker")}, "
                          + $"select = {AlphaRunFrameBuilder.Name(tileSo, "_select")}");
            }
            else
            {
                Debug.LogError("Hex_Base has no HexTile after the build.");
            }
        }

        private static string Named(Object o) => o != null ? o.name : "NONE";
    }
}
