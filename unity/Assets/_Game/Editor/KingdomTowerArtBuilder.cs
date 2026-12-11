using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Puts the full ant-kingdom tower stack in the game (Nilly 2026-12-06). Imports the 64 px sheets that
    /// B:\Library\Tools\hth-kingdom-tower-art\prep.py copies into Features/Kingdoms/Art/&lt;k&gt;: the
    /// towers (idle, attack), their upgrades (path A: a1 at level 2, a2 at level 3), their attack effects
    /// (travel, impact) and the kingdom's mound (build, idle). Makes one <see cref="KingdomTowerArt"/> per
    /// kingdom plus the plain brown set used before a kingdom is chosen; gives all eight tower prefabs the
    /// plain look as their own, a <see cref="KingdomTowerSkin"/>, a mound (<see cref="KingdomTowerMound"/>)
    /// and the effects (<see cref="KingdomTowerFx"/>); gives the shop card a <see cref="KingdomTowerCardIcon"/>;
    /// makes the two new towers (Trap-Jaw Ant, Matabele Ant) and puts them on offer in every level and the shop.
    /// </summary>
    /// <remarks>
    /// Her mapping of art class to tower is <see cref="Map"/>. The card picture is the first idle frame
    /// (her pick: a still frame at 64 px until the icons are found). Safe to run again: assets are
    /// kept and their fields rewritten; offers and shop entries are only appended when missing.
    /// Run after Build Kingdom Data (the roster) and before Lay Out Battle Screen (the card sizes).
    /// Changes Adam's TowerCardBase prefab and UI scene list (teammate rule lifted 11-19; name them in the PR).
    /// </remarks>
    internal static class KingdomTowerArtBuilder
    {
        private const string TowerArtFolder = KingdomDataBuilder.DataFolder + "/TowerArt";
        private const string TowerDataFolder = "Assets/_Game/Features/Towers/Data";
        private const string CardPrefabPath = "Assets/_Game/Features/UI/TowerCardAssets/TowerCardBase.prefab";
        private const string TowerListPrefabPath = "Assets/_Game/Features/UI/TowerListPrefab/TowerList.prefab";
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";
        /// <summary>The plain brown set's folder and file prefix (made by px64\kingdoms\plain\make_plain.py).</summary>
        internal const string PlainId = "plain";

        // 64 px frames at 64 per unit fill one grid cell.
        private const float MapPixelsPerUnit = 64f;

        // Path A of the upgrade art: level 2, level 3.
        private static readonly string[] UpgradeSteps = { "a1", "a2" };

        private static readonly string[] LevelScenes =
        {
            "Assets/_Game/Scenes/Levels/Hill01/Hill01_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/L00_TutorialHill/L00_TutorialHill_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/L01_Meadow/L01_Meadow_Gameplay.unity",
        };

        /// <summary>Nilly's mapping (2026-12-06): tower data name, art class.</summary>
        internal static readonly (string Data, string ArtClass)[] Map =
        {
            ("Ant", "tank"),
            ("BulletAnt", "sniper"),
            ("CrazyAnt", "assassin"),
            ("FireAnt", "alchemist"),
            ("SapAnt", "artificer"),
            ("CarpenterAnt", "knight"),
            ("TrapJawAnt", "monk"),
            ("MatabeleAnt", "cleric"),
        };

        // The two towers that came with the art: their descriptions and which class draws their own look.
        private static readonly (string Data, string Description)[] NewTowers =
        {
            ("TrapJawAnt", "Snaps bugs back down the road and stuns them."),
            ("MatabeleAnt", "No attack. Rallies nearby ants to attack faster."),
        };

        [Serializable]
        private class Sheet
        {
            public Frame[] frames;
            public Meta meta;
        }

        [Serializable]
        private class Frame
        {
            public string filename;
            public Rect32 frame;
            public int duration;
        }

        [Serializable]
        private class Rect32
        {
            public int x;
            public int y;
            public int w;
            public int h;
        }

        [Serializable]
        private class Meta
        {
            public Tag[] frameTags;
        }

        [Serializable]
        private class Tag
        {
            public string name;
            public int from;
            public int to;
        }

        [MenuItem("Tools/Hold the Hill/Kingdoms/Build Tower Art")]
        private static void BuildMenu()
        {
            if (!BuilderFreeze.Allow(nameof(KingdomTowerArtBuilder)))
            {
                return;
            }

            Build();
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.KingdomTowerArtBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(KingdomTowerArtBuilder)))
            {
                return;
            }

            Build();
        }

        internal static void Build()
        {
            // The two new prefabs and their shop data (kept when they exist).
            AlphaCoreLoopBuilder.EnsureTowerAssets();

            int imported = 0;
            int wanted = 0;
            foreach (string id in ArtIds())
            {
                foreach (string path in SheetPaths(id))
                {
                    wanted++;
                    imported += ImportSheet(path, MapPixelsPerUnit) ? 1 : 0;
                }
            }

            Debug.Log($"Tower art: {imported} of {wanted} sheets imported and cut.");

            BuildKingdomArt();
            DressPlainLooks();
            DressPrefabs();
            AssetDatabase.SaveAssets();

            foreach (string scene in LevelScenes)
            {
                AddOffers(scene);
            }

            AddToShop();
            AssetDatabase.SaveAssets();
            Report();
        }

        private static string MapSheetPath(string kingdom, string artClass) =>
            $"{KingdomDataBuilder.ArtFolder}/{kingdom}/towers/{kingdom}_{artClass}.png";

        private static string UpgradeSheetPath(string kingdom, string artClass, string step) =>
            $"{KingdomDataBuilder.ArtFolder}/{kingdom}/towers/upgrades/{kingdom}_{artClass}_{step}.png";

        private static string FxSheetPath(string kingdom, string artClass) =>
            $"{KingdomDataBuilder.ArtFolder}/{kingdom}/towers/fx/{kingdom}_{artClass}_fx.png";

        // Written by prep.py from the kingdom's NOTES.md; the plain set has none.
        private static string NamesPath(string kingdom) =>
            $"{KingdomDataBuilder.ArtFolder}/{kingdom}/towers/names.json";

        private static string MoundSheetPath(string kingdom) =>
            $"{KingdomDataBuilder.ArtFolder}/{kingdom}/mound/{kingdom}_mound.png";

        // Every kingdom, then the plain set.
        private static IEnumerable<string> ArtIds()
        {
            foreach (KingdomInfo kingdom in KingdomCatalogue.All)
            {
                yield return kingdom.Id;
            }

            yield return PlainId;
        }

        private static IEnumerable<string> SheetPaths(string id)
        {
            foreach (var (_, artClass) in Map)
            {
                yield return MapSheetPath(id, artClass);
                foreach (string step in UpgradeSteps)
                {
                    yield return UpgradeSheetPath(id, artClass, step);
                }

                yield return FxSheetPath(id, artClass);
            }

            yield return MoundSheetPath(id);
        }

        private static string DataPath(string data) => $"{TowerDataFolder}/{data}.asset";

        private static string PrefabPath(string data) => $"Assets/_Game/Features/Towers/Prefabs/Tower_{data}.prefab";

        // ---- Sheets ---------------------------------------------------------------------------

        private static Sheet ReadSheet(string pngPath)
        {
            string jsonPath = pngPath.Substring(0, pngPath.Length - ".png".Length) + ".json";
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonPath);
            if (json == null)
            {
                Debug.LogError($"{jsonPath} is missing; run prep.py (see the builder's notes).");
                return null;
            }

            return JsonUtility.FromJson<Sheet>(json.text);
        }

        // names.json: one tower name per art class (JsonUtility reads it by field name).
        [Serializable]
        private class TowerNames
        {
            public string tank;
            public string knight;
            public string monk;
            public string assassin;
            public string alchemist;
            public string sniper;
            public string cleric;
            public string artificer;

            public string For(string artClass)
            {
                switch (artClass)
                {
                    case "tank": return tank;
                    case "knight": return knight;
                    case "monk": return monk;
                    case "assassin": return assassin;
                    case "alchemist": return alchemist;
                    case "sniper": return sniper;
                    case "cleric": return cleric;
                    case "artificer": return artificer;
                    default: return null;
                }
            }
        }

        // The kingdom's name for the tower drawn as artClass; empty for the plain set.
        private static string TowerNameFor(string kingdom, string artClass)
        {
            if (kingdom == PlainId)
            {
                return string.Empty;
            }

            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(NamesPath(kingdom));
            string name = json != null ? JsonUtility.FromJson<TowerNames>(json.text).For(artClass) : null;
            if (string.IsNullOrEmpty(name))
            {
                Debug.LogError($"{NamesPath(kingdom)} has no name for {artClass}; run prep.py (see the builder's notes).");
                return string.Empty;
            }

            return name;
        }

        // Pixel art (UNITY_RULES 24): Point filter, no compression, no mipmaps; one sprite per frame, cut by the JSON.
        private static bool ImportSheet(string path, float pixelsPerUnit)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Sheet sheet = ReadSheet(path);
            if (importer == null || sheet == null || sheet.frames == null || sheet.frames.Length == 0)
            {
                Debug.LogError($"{path} is missing or has no frames; run prep.py.");
                return false;
            }

            if (importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Multiple
                || !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit)
                || importer.filterMode != FilterMode.Point
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.mipmapEnabled
                || !importer.alphaIsTransparency)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            importer.GetSourceTextureWidthAndHeight(out int _, out int height);
            SpriteRect[] current = provider.GetSpriteRects();
            SpriteRect[] wanted = FrameRects(path, sheet, height, current);
            if (SameRects(current, wanted))
            {
                return true;
            }

            provider.SetSpriteRects(wanted);
            provider.Apply();
            importer.SaveAndReimport();
            return true;
        }

        // Aseprite counts y from the top, Unity from the bottom. A frame keeps its id across re-cuts.
        private static SpriteRect[] FrameRects(string path, Sheet sheet, int textureHeight, SpriteRect[] current)
        {
            var existing = new Dictionary<string, GUID>();
            foreach (SpriteRect rect in current)
            {
                if (!string.IsNullOrEmpty(rect.name) && !existing.ContainsKey(rect.name))
                {
                    existing.Add(rect.name, rect.spriteID);
                }
            }

            var rects = new SpriteRect[sheet.frames.Length];
            for (int i = 0; i < sheet.frames.Length; i++)
            {
                Frame frame = sheet.frames[i];
                Rect32 r = frame.frame;
                rects[i] = new SpriteRect
                {
                    name = frame.filename,
                    rect = new Rect(r.x, textureHeight - r.y - r.h, r.w, r.h),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero,
                    spriteID = existing.TryGetValue(frame.filename, out GUID id) ? id : StableId(path + "/" + frame.filename),
                };
            }

            return rects;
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
                if (match == null || match.rect != wanted[i].rect || match.alignment != SpriteAlignment.Center)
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

        private static Tag FindTag(Sheet sheet, string name) =>
            sheet != null && sheet.meta?.frameTags != null ? Array.Find(sheet.meta.frameTags, t => t.name == name) : null;

        // A tower sheet's idle and attack rows; null (with an error) when the sheet is broken.
        private static KingdomTowerArt.Look LoadLook(string path)
        {
            Sheet sheet = ReadSheet(path);
            Tag idleTag = FindTag(sheet, "idle");
            Tag attackTag = FindTag(sheet, "attack");
            if (idleTag == null || attackTag == null)
            {
                Debug.LogError($"{path} has no idle or attack tag.");
                return null;
            }

            Dictionary<string, Sprite> sprites = SpritesByName(path);
            var look = new KingdomTowerArt.Look
            {
                Idle = Row(sheet, idleTag, sprites, path),
                Attack = Row(sheet, attackTag, sprites, path),
                IdleFrameSeconds = Mathf.Max(0.01f, sheet.frames[idleTag.from].duration / 1000f),
            };

            // The attack row's times are uneven (wind-up, a short hit, a slower follow-through); the
            // flipbook plays one time per frame, so it gets the average, and the blow lands on the shortest.
            look.AttackFrameSeconds = AverageSeconds(sheet, attackTag);
            int shortest = attackTag.from;
            for (int i = attackTag.from; i <= attackTag.to; i++)
            {
                if (sheet.frames[i].duration < sheet.frames[shortest].duration)
                {
                    shortest = i;
                }
            }

            look.HitFrame = shortest - attackTag.from;
            if (look.Idle == null || look.Attack == null || look.Idle.Length == 0)
            {
                Debug.LogError($"{path}: frames are missing; the sheet was not cut.");
                return null;
            }

            return look;
        }

        private static float AverageSeconds(Sheet sheet, Tag tag)
        {
            int total = 0;
            for (int i = tag.from; i <= tag.to; i++)
            {
                total += sheet.frames[i].duration;
            }

            return Mathf.Max(0.01f, total / 1000f / (tag.to - tag.from + 1));
        }

        // One tower's whole look in one kingdom: base, path A upgrades and the attack effect.
        private static KingdomTowerArt.Entry LoadEntry(string kingdom, string artClass, TowerData tower)
        {
            KingdomTowerArt.Look look = LoadLook(MapSheetPath(kingdom, artClass));
            if (look == null)
            {
                return null;
            }

            var upgrades = new List<KingdomTowerArt.Look>();
            foreach (string step in UpgradeSteps)
            {
                KingdomTowerArt.Look upgrade = LoadLook(UpgradeSheetPath(kingdom, artClass, step));
                if (upgrade == null)
                {
                    break;
                }

                upgrades.Add(upgrade);
            }

            var entry = new KingdomTowerArt.Entry
            {
                Tower = tower,
                ArtClass = artClass,
                DisplayName = TowerNameFor(kingdom, artClass),
                Idle = look.Idle,
                IdleFrameSeconds = look.IdleFrameSeconds,
                Attack = look.Attack,
                AttackFrameSeconds = look.AttackFrameSeconds,
                HitFrame = look.HitFrame,
                Card = look.Idle[0],
                Upgrades = upgrades.ToArray(),
            };

            // Melee classes have no travel row; Cleric's aura row is not used (the impact plays on her rally).
            string fxPath = FxSheetPath(kingdom, artClass);
            Sheet fx = ReadSheet(fxPath);
            Dictionary<string, Sprite> fxSprites = SpritesByName(fxPath);
            Tag travel = FindTag(fx, "travel");
            Tag impact = FindTag(fx, "impact");
            if (travel != null)
            {
                entry.Travel = Row(fx, travel, fxSprites, fxPath) ?? Array.Empty<Sprite>();
                entry.TravelFrameSeconds = AverageSeconds(fx, travel);
            }

            if (impact != null)
            {
                entry.Impact = Row(fx, impact, fxSprites, fxPath) ?? Array.Empty<Sprite>();
                entry.ImpactFrameSeconds = AverageSeconds(fx, impact);
            }

            return entry;
        }

        // The mound's build (each frame keeps its own time) and idle loop.
        private static void LoadMound(string kingdom, KingdomTowerArt art)
        {
            string path = MoundSheetPath(kingdom);
            Sheet sheet = ReadSheet(path);
            Tag build = FindTag(sheet, "build");
            Tag idle = FindTag(sheet, "idle");
            if (build == null || idle == null)
            {
                Debug.LogError($"{path} has no build or idle tag.");
                return;
            }

            Dictionary<string, Sprite> sprites = SpritesByName(path);
            Sprite[] buildFrames = Row(sheet, build, sprites, path);
            Sprite[] idleFrames = Row(sheet, idle, sprites, path);
            if (buildFrames == null || idleFrames == null)
            {
                return;
            }

            var seconds = new float[buildFrames.Length];
            for (int i = 0; i < seconds.Length; i++)
            {
                seconds[i] = Mathf.Max(0.01f, sheet.frames[build.from + i].duration / 1000f);
            }

            art.SetMoundForBuilder(buildFrames, seconds, idleFrames, AverageSeconds(sheet, idle));
        }

        private static Dictionary<string, Sprite> SpritesByName(string path)
        {
            var byName = new Dictionary<string, Sprite>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    byName[sprite.name] = sprite;
                }
            }

            return byName;
        }

        private static Sprite[] Row(Sheet sheet, Tag tag, Dictionary<string, Sprite> sprites, string path)
        {
            var row = new Sprite[tag.to - tag.from + 1];
            for (int i = tag.from; i <= tag.to; i++)
            {
                if (!sprites.TryGetValue(sheet.frames[i].filename, out row[i - tag.from]))
                {
                    Debug.LogError($"{path} has no sprite named \"{sheet.frames[i].filename}\".");
                    return null;
                }
            }

            return row;
        }

        // ---- Kingdom data ---------------------------------------------------------------------

        private static TowerData[] LoadTowers()
        {
            var towers = new TowerData[Map.Length];
            for (int i = 0; i < Map.Length; i++)
            {
                towers[i] = AssetDatabase.LoadAssetAtPath<TowerData>(DataPath(Map[i].Data));
                if (towers[i] == null)
                {
                    Debug.LogError($"Tower data {DataPath(Map[i].Data)} is missing.");
                }
            }

            return towers;
        }

        private static void BuildKingdomArt()
        {
            AlphaCoreLoopBuilder.EnsureFolder(TowerArtFolder);
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            if (roster == null)
            {
                Debug.LogError("No KingdomRoster; run Build Kingdom Data first.");
                return;
            }

            TowerData[] towers = LoadTowers();
            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                if (kingdom == null)
                {
                    continue;
                }

                kingdom.SetTowerArtForBuilder(BuildArt(kingdom.Id, towers));
                EditorUtility.SetDirty(kingdom);
            }

            roster.SetPlainTowerArtForBuilder(BuildArt(PlainId, towers));
            EditorUtility.SetDirty(roster);
        }

        private static KingdomTowerArt BuildArt(string id, TowerData[] towers)
        {
            var entries = new List<KingdomTowerArt.Entry>();
            for (int i = 0; i < Map.Length; i++)
            {
                KingdomTowerArt.Entry entry = towers[i] != null ? LoadEntry(id, Map[i].ArtClass, towers[i]) : null;
                if (entry != null)
                {
                    entries.Add(entry);
                }
            }

            string path = $"{TowerArtFolder}/TowerArt_{id}.asset";
            var art = AssetDatabase.LoadAssetAtPath<KingdomTowerArt>(path);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<KingdomTowerArt>();
                AssetDatabase.CreateAsset(art, path);
            }

            art.SetForBuilder(id, entries);
            LoadMound(id, art);
            EditorUtility.SetDirty(art);
            return art;
        }

        // ---- Prefabs --------------------------------------------------------------------------

        // Every tower's own look (before a kingdom is chosen, and in scenes without a roster) is the
        // plain brown set (her pick 12-06: the old art goes); its shop icon is the plain card picture.
        // The two new towers also get a description when they have none.
        private static void DressPlainLooks()
        {
            TowerData[] towers = LoadTowers();
            for (int i = 0; i < Map.Length; i++)
            {
                string data = Map[i].Data;
                KingdomTowerArt.Entry look = towers[i] != null ? LoadEntry(PlainId, Map[i].ArtClass, towers[i]) : null;
                if (look == null)
                {
                    continue;
                }

                towers[i].towerIcon = look.Card;
                int fresh = Array.FindIndex(NewTowers, n => n.Data == data);
                if (fresh >= 0 && string.IsNullOrEmpty(towers[i].towerDescription))
                {
                    towers[i].towerDescription = NewTowers[fresh].Description;
                }

                EditorUtility.SetDirty(towers[i]);

                EditPrefab(PrefabPath(data), root =>
                {
                    var renderer = root.GetComponent<SpriteRenderer>();
                    renderer.sprite = look.Idle[0];
                    renderer.color = Color.white;

                    SpriteFlipbook idle = Ensure<SpriteFlipbook>(root);
                    var idleSo = new SerializedObject(idle);
                    idleSo.FindProperty("_renderer").objectReferenceValue = renderer;
                    idleSo.FindProperty("_frameSeconds").floatValue = look.IdleFrameSeconds;
                    SetSprites(idleSo.FindProperty("_frames"), look.Idle);
                    idleSo.ApplyModifiedPropertiesWithoutUndo();

                    var attackSo = new SerializedObject(Ensure<TowerAttackAnimation>(root));
                    attackSo.FindProperty("_renderer").objectReferenceValue = renderer;
                    attackSo.FindProperty("_idle").objectReferenceValue = idle;
                    attackSo.FindProperty("_frameSeconds").floatValue = look.AttackFrameSeconds;
                    attackSo.FindProperty("_hitFrame").intValue = look.HitFrame;
                    SetSprites(attackSo.FindProperty("_frames"), look.Attack);
                    attackSo.ApplyModifiedPropertiesWithoutUndo();
                });
            }
        }

        private static void DressPrefabs()
        {
            foreach (var (data, _) in Map)
            {
                EditPrefab(PrefabPath(data), root =>
                {
                    // Loaded inside the edit: LoadPrefabContents opens a preview scene.
                    var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
                    var towerData = AssetDatabase.LoadAssetAtPath<TowerData>(DataPath(data));
                    var so = new SerializedObject(Ensure<KingdomTowerSkin>(root));
                    so.FindProperty("_roster").objectReferenceValue = roster;
                    so.FindProperty("_tower").objectReferenceValue = towerData;
                    so.FindProperty("_idle").objectReferenceValue = root.GetComponent<SpriteFlipbook>();
                    so.FindProperty("_attack").objectReferenceValue = root.GetComponent<TowerAttackAnimation>();
                    so.ApplyModifiedPropertiesWithoutUndo();

                    // The mound: a child drawn just under the tower, on the same layer.
                    var towerRenderer = root.GetComponent<SpriteRenderer>();
                    Transform moundChild = root.transform.Find(MoundChildName);
                    if (moundChild == null)
                    {
                        moundChild = new GameObject(MoundChildName, typeof(SpriteRenderer)).transform;
                        moundChild.SetParent(root.transform, false);
                    }

                    moundChild.localPosition = Vector3.zero;
                    var moundRenderer = moundChild.GetComponent<SpriteRenderer>();
                    moundRenderer.sortingLayerID = towerRenderer.sortingLayerID;
                    moundRenderer.sortingOrder = towerRenderer.sortingOrder - 1;
                    moundRenderer.sprite = roster != null && roster.PlainTowerArt != null && roster.PlainTowerArt.MoundIdle.Count > 0
                        ? roster.PlainTowerArt.MoundIdle[0]
                        : null;

                    var moundSo = new SerializedObject(Ensure<KingdomTowerMound>(root));
                    moundSo.FindProperty("_roster").objectReferenceValue = roster;
                    moundSo.FindProperty("_mound").objectReferenceValue = moundRenderer;
                    moundSo.FindProperty("_towerRenderer").objectReferenceValue = towerRenderer;
                    moundSo.ApplyModifiedPropertiesWithoutUndo();

                    var fxSo = new SerializedObject(Ensure<KingdomTowerFx>(root));
                    fxSo.FindProperty("_roster").objectReferenceValue = roster;
                    fxSo.FindProperty("_tower").objectReferenceValue = towerData;
                    fxSo.ApplyModifiedPropertiesWithoutUndo();
                });
            }

            EditPrefab(CardPrefabPath, root =>
            {
                var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
                var so = new SerializedObject(Ensure<KingdomTowerCardIcon>(root));
                so.FindProperty("_roster").objectReferenceValue = roster;
                so.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private const string MoundChildName = "Mound";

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
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogError($"No prefab at {path}.");
                return;
            }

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

        // ---- Levels and shop ------------------------------------------------------------------

        // Appends the towers a level's placer does not offer yet, in key order; existing offers stay.
        private static void AddOffers(string scenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                Debug.LogWarning($"{scenePath} does not exist; no offers added.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            TowerPlacer placer = AlphaRunFrameBuilder.FindInScene<TowerPlacer>(scene);
            if (placer == null)
            {
                Debug.LogError($"{scenePath} has no TowerPlacer.");
                return;
            }

            var so = new SerializedObject(placer);
            SerializedProperty offers = so.FindProperty("_offers");
            int added = 0;
            foreach (var (data, _) in Map)
            {
                var towerData = AssetDatabase.LoadAssetAtPath<TowerData>(DataPath(data));
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(data));
                if (towerData == null || prefab == null)
                {
                    Debug.LogError($"{data}: data or prefab missing; not offered in {scenePath}.");
                    continue;
                }

                bool offered = false;
                for (int i = 0; i < offers.arraySize; i++)
                {
                    offered |= offers.GetArrayElementAtIndex(i).FindPropertyRelative("Data").objectReferenceValue == towerData;
                }

                if (offered)
                {
                    continue;
                }

                offers.arraySize++;
                SerializedProperty offer = offers.GetArrayElementAtIndex(offers.arraySize - 1);
                offer.FindPropertyRelative("Data").objectReferenceValue = towerData;
                offer.FindPropertyRelative("Prefab").objectReferenceValue = prefab.GetComponent<Tower>();
                added++;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            if (added > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log($"{System.IO.Path.GetFileNameWithoutExtension(scenePath)}: {added} offers added, {offers.arraySize} in all.");
        }

        // Appends the towers Adam's shop list does not show yet, in key order; existing entries stay.
        // Both the TowerList prefab and its instance in the UI scene (which may override the list).
        private static void AddToShop()
        {
            EditPrefab(TowerListPrefabPath, root =>
            {
                TowerShopManager prefabShop = root.GetComponent<TowerShopManager>();
                if (prefabShop != null)
                {
                    Debug.Log($"TowerList prefab: {AppendTowers(prefabShop)} towers added.");
                }
            });

            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            TowerShopManager shop = AlphaRunFrameBuilder.FindInScene<TowerShopManager>(ui);
            if (shop == null)
            {
                Debug.LogError("The UI scene has no TowerList (Adam's shop).");
                return;
            }

            int added = AppendTowers(shop);
            if (added > 0)
            {
                EditorSceneManager.MarkSceneDirty(ui);
                EditorSceneManager.SaveScene(ui);
            }

            Debug.Log($"Shop: {added} towers added in the UI scene, {shop.availableTowers.Count} in all.");
        }

        private static int AppendTowers(TowerShopManager shop)
        {
            var so = new SerializedObject(shop);
            SerializedProperty list = so.FindProperty("availableTowers");
            int added = 0;
            foreach (var (data, _) in Map)
            {
                var towerData = AssetDatabase.LoadAssetAtPath<TowerData>(DataPath(data));
                bool listed = false;
                for (int i = 0; i < list.arraySize; i++)
                {
                    listed |= list.GetArrayElementAtIndex(i).objectReferenceValue == towerData;
                }

                if (towerData == null || listed)
                {
                    continue;
                }

                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = towerData;
                added++;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return added;
        }

        // Reads the saved assets back, so a batch log shows the truth.
        private static void Report()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            var text = new StringBuilder("Tower art report:");
            if (roster != null)
            {
                foreach (KingdomData kingdom in roster.Kingdoms)
                {
                    int count = kingdom != null && kingdom.TowerArt != null ? kingdom.TowerArt.Towers.Count : -1;
                    text.Append($" {(kingdom != null ? kingdom.Id : "null")}={count}");
                }

                KingdomTowerArt plain = roster.PlainTowerArt;
                text.Append(plain != null
                    ? $"\n  plain={plain.Towers.Count}, mound {plain.MoundBuild.Count}+{plain.MoundIdle.Count} frames, build {plain.MoundBuildSeconds:0.00}s"
                    : "\n  plain MISSING");
                if (plain != null)
                {
                    foreach (KingdomTowerArt.Entry entry in plain.Towers)
                    {
                        text.Append($"\n    {entry.ArtClass} \"{entry.DisplayName}\": upgrades {entry.Upgrades.Length}, travel {entry.Travel.Length}, impact {entry.Impact.Length}");
                    }
                }
            }

            foreach (var (data, artClass) in Map)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(data));
                KingdomTowerSkin skin = prefab != null ? prefab.GetComponent<KingdomTowerSkin>() : null;
                string ability = prefab == null ? "MISSING"
                    : prefab.GetComponent<SnapKnockback>() != null ? "snap"
                    : prefab.GetComponent<RallyAura>() != null ? "rally"
                    : prefab.GetComponent<SlowAura>() != null ? "slow"
                    : prefab.GetComponent<MineLayer>() != null ? "mines" : "attack";
                bool mound = prefab != null && prefab.GetComponent<KingdomTowerMound>() != null && prefab.transform.Find(MoundChildName) != null;
                bool fx = prefab != null && prefab.GetComponent<KingdomTowerFx>() != null;
                text.Append($"\n  {data} ({artClass}): skin {(skin != null ? "yes" : "MISSING")}, mound {(mound ? "yes" : "MISSING")}, fx {(fx ? "yes" : "MISSING")}, {ability}");
            }

            var card = AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefabPath);
            text.Append($"\n  card icon: {(card != null && card.GetComponent<KingdomTowerCardIcon>() != null ? "yes" : "MISSING")}");
            Debug.Log(text.ToString());
        }
    }
}
