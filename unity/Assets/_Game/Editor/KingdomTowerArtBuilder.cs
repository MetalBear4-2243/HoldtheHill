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
    /// Puts the ant-kingdom tower art in the game (Nilly 2026-12-06). Imports the sheets that
    /// B:\Library\Tools\hth-kingdom-tower-art\prep.py copies into Features/Kingdoms/Art/&lt;k&gt;/towers
    /// (64 px, the map) and towers/card (32 px, the shop card); makes one <see cref="KingdomTowerArt"/>
    /// per kingdom and hangs it on the kingdom's <see cref="KingdomData"/>; gives all eight tower prefabs
    /// a <see cref="KingdomTowerSkin"/> and the shop card a <see cref="KingdomTowerCardIcon"/>; makes the
    /// two new towers (Trap-Jaw Ant, Matabele Ant) and puts them on offer in every level and the shop.
    /// </summary>
    /// <remarks>
    /// Her mapping of art class to tower is <see cref="Map"/>. The new towers' own art (shown before a
    /// kingdom is chosen) is the Fire kingdom's, as the queen corner does. Safe to run again: assets are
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
        private const string DefaultKingdom = "fire";

        // 64 px frames at 64 per unit fill one grid cell, as the 32 px placeholders do at 32.
        private const float MapPixelsPerUnit = 64f;
        private const float CardPixelsPerUnit = 32f;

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
            ("TrapJawAnt", "Close range ant who snaps enemies back and stuns them."),
            ("MatabeleAnt", "Field medic: towers near her attack faster."),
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
            Build();
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.KingdomTowerArtBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            Build();
        }

        internal static void Build()
        {
            // The two new prefabs and their shop data (kept when they exist).
            AlphaCoreLoopBuilder.EnsureTowerAssets();

            int imported = 0;
            foreach (KingdomInfo kingdom in KingdomCatalogue.All)
            {
                foreach (var (_, artClass) in Map)
                {
                    imported += ImportSheet(MapSheetPath(kingdom.Id, artClass), MapPixelsPerUnit) ? 1 : 0;
                    imported += ImportSheet(CardSheetPath(kingdom.Id, artClass), CardPixelsPerUnit) ? 1 : 0;
                }
            }

            Debug.Log($"Tower art: {imported} of {KingdomCatalogue.All.Count * Map.Length * 2} sheets imported and cut.");

            BuildKingdomArt();
            DressNewTowers();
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

        private static string CardSheetPath(string kingdom, string artClass) =>
            $"{KingdomDataBuilder.ArtFolder}/{kingdom}/towers/card/{kingdom}_{artClass}.png";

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

        /// <summary>One tower's frames from a kingdom's sheets.</summary>
        private class Look
        {
            public Sprite[] Idle;
            public float IdleSeconds;
            public Sprite[] Attack;
            public float AttackSeconds;
            public int HitFrame;
            public Sprite Card;
        }

        private static Look LoadLook(string kingdom, string artClass)
        {
            string mapPath = MapSheetPath(kingdom, artClass);
            Sheet sheet = ReadSheet(mapPath);
            Tag idleTag = sheet != null && sheet.meta?.frameTags != null ? Array.Find(sheet.meta.frameTags, t => t.name == "idle") : null;
            Tag attackTag = sheet != null && sheet.meta?.frameTags != null ? Array.Find(sheet.meta.frameTags, t => t.name == "attack") : null;
            if (idleTag == null || attackTag == null)
            {
                Debug.LogError($"{mapPath} has no idle or attack tag.");
                return null;
            }

            Dictionary<string, Sprite> sprites = SpritesByName(mapPath);
            var look = new Look
            {
                Idle = Row(sheet, idleTag, sprites, mapPath),
                Attack = Row(sheet, attackTag, sprites, mapPath),
                IdleSeconds = Mathf.Max(0.01f, sheet.frames[idleTag.from].duration / 1000f),
            };

            // The attack row's times are uneven (wind-up, a short hit, a slower follow-through); the
            // flipbook plays one time per frame, so it gets the average, and the blow lands on the shortest.
            int total = 0;
            int shortest = attackTag.from;
            for (int i = attackTag.from; i <= attackTag.to; i++)
            {
                total += sheet.frames[i].duration;
                if (sheet.frames[i].duration < sheet.frames[shortest].duration)
                {
                    shortest = i;
                }
            }

            look.AttackSeconds = Mathf.Max(0.01f, total / 1000f / (attackTag.to - attackTag.from + 1));
            look.HitFrame = shortest - attackTag.from;

            string cardPath = CardSheetPath(kingdom, artClass);
            Sheet cardSheet = ReadSheet(cardPath);
            Dictionary<string, Sprite> cardSprites = SpritesByName(cardPath);
            if (cardSheet != null && cardSheet.frames.Length > 0)
            {
                cardSprites.TryGetValue(cardSheet.frames[0].filename, out look.Card);
            }

            if (look.Idle == null || look.Attack == null || look.Card == null)
            {
                Debug.LogError($"{kingdom} {artClass}: frames are missing; the sheets were not cut.");
                return null;
            }

            return look;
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

        private static void BuildKingdomArt()
        {
            AlphaCoreLoopBuilder.EnsureFolder(TowerArtFolder);
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            if (roster == null)
            {
                Debug.LogError("No KingdomRoster; run Build Kingdom Data first.");
                return;
            }

            var towers = new TowerData[Map.Length];
            for (int i = 0; i < Map.Length; i++)
            {
                towers[i] = AssetDatabase.LoadAssetAtPath<TowerData>(DataPath(Map[i].Data));
                if (towers[i] == null)
                {
                    Debug.LogError($"Tower data {DataPath(Map[i].Data)} is missing.");
                }
            }

            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                if (kingdom == null)
                {
                    continue;
                }

                var entries = new List<KingdomTowerArt.Entry>();
                for (int i = 0; i < Map.Length; i++)
                {
                    Look look = LoadLook(kingdom.Id, Map[i].ArtClass);
                    if (look == null || towers[i] == null)
                    {
                        continue;
                    }

                    entries.Add(new KingdomTowerArt.Entry
                    {
                        Tower = towers[i],
                        ArtClass = Map[i].ArtClass,
                        Idle = look.Idle,
                        IdleFrameSeconds = look.IdleSeconds,
                        Attack = look.Attack,
                        AttackFrameSeconds = look.AttackSeconds,
                        HitFrame = look.HitFrame,
                        Card = look.Card,
                    });
                }

                string path = $"{TowerArtFolder}/TowerArt_{kingdom.Id}.asset";
                var art = AssetDatabase.LoadAssetAtPath<KingdomTowerArt>(path);
                if (art == null)
                {
                    art = ScriptableObject.CreateInstance<KingdomTowerArt>();
                    AssetDatabase.CreateAsset(art, path);
                }

                art.SetForBuilder(kingdom.Id, entries);
                EditorUtility.SetDirty(art);
                kingdom.SetTowerArtForBuilder(art);
                EditorUtility.SetDirty(kingdom);
            }
        }

        // ---- Prefabs --------------------------------------------------------------------------

        // The new towers have no older sheet, so their own look (before a kingdom is chosen) is Fire's;
        // their shop data gets Fire's card picture and a description.
        private static void DressNewTowers()
        {
            foreach (var (data, description) in NewTowers)
            {
                string artClass = Array.Find(Map, m => m.Data == data).ArtClass;
                Look look = LoadLook(DefaultKingdom, artClass);
                if (look == null)
                {
                    continue;
                }

                var towerData = AssetDatabase.LoadAssetAtPath<TowerData>(DataPath(data));
                if (towerData != null)
                {
                    towerData.towerIcon = look.Card;
                    if (string.IsNullOrEmpty(towerData.towerDescription))
                    {
                        towerData.towerDescription = description;
                    }

                    EditorUtility.SetDirty(towerData);
                }

                EditPrefab(PrefabPath(data), root =>
                {
                    var renderer = root.GetComponent<SpriteRenderer>();
                    renderer.sprite = look.Idle[0];
                    renderer.color = Color.white;

                    SpriteFlipbook idle = Ensure<SpriteFlipbook>(root);
                    var idleSo = new SerializedObject(idle);
                    idleSo.FindProperty("_renderer").objectReferenceValue = renderer;
                    idleSo.FindProperty("_frameSeconds").floatValue = look.IdleSeconds;
                    SetSprites(idleSo.FindProperty("_frames"), look.Idle);
                    idleSo.ApplyModifiedPropertiesWithoutUndo();

                    var attackSo = new SerializedObject(Ensure<TowerAttackAnimation>(root));
                    attackSo.FindProperty("_renderer").objectReferenceValue = renderer;
                    attackSo.FindProperty("_idle").objectReferenceValue = idle;
                    attackSo.FindProperty("_frameSeconds").floatValue = look.AttackSeconds;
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
                text.Append($"\n  {data} ({artClass}): skin {(skin != null ? "yes" : "MISSING")}, {ability}");
            }

            var card = AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefabPath);
            text.Append($"\n  card icon: {(card != null && card.GetComponent<KingdomTowerCardIcon>() != null ? "yes" : "MISSING")}");
            Debug.Log(text.ToString());
        }
    }
}
