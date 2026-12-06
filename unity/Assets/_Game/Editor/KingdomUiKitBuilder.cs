using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Makes one <see cref="KingdomUiKit"/> per kingdom, plus the plain kit, from the art that
    /// B:\Library\Tools\hth-kingdom-select\prep_uikits.py copies into Features/Kingdoms/Art/&lt;kingdom&gt;/ui:
    /// cuts each piece's frame strip into sprites with its 9-slice border, makes the title and body pixel fonts
    /// into TextMeshPro font assets (one font pixel = size 10, no smoothing), and links each kit to its
    /// <see cref="KingdomData"/> and the plain kit to the <see cref="KingdomRoster"/>. Run Build Kingdom Data first.
    /// Safe to run again: sprites keep their ids, kits are rewritten, and existing font assets are kept
    /// (delete one to remake it).
    /// </summary>
    internal static class KingdomUiKitBuilder
    {
        internal const string PlainId = "plain";

        /// <summary>
        /// The kits' shared pale yellow text (#fff19b) is white in the game: Nilly found the yellow hard to read
        /// (12-06). The kit sources (ant-kingdoms/ui) keep their colours; every other colour is used as given.
        /// </summary>
        internal const string ReplacedTextColour = "#fff19b";

        internal static string GameTextColour(string kitColour)
        {
            return string.Equals(kitColour, ReplacedTextColour, System.StringComparison.OrdinalIgnoreCase) ? "#ffffff" : kitColour;
        }
        internal const string KitFolder = KingdomDataBuilder.DataFolder + "/UiKits";
        private const string FontFolder = KitFolder + "/Fonts";
        private const int FontSamplingSize = 10;
        private const int FontAtlasSize = 256;
        private const string FontCharacters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";

        [Serializable]
        private class PieceTable
        {
            public string kingdom;
            public List<PieceRow> pieces = new List<PieceRow>();
        }

        [Serializable]
        private class PieceRow
        {
            public string name;
            public string kind;
            public int[] canvas;
            public int frames;
            public int[] ms;
            public string text;
            public int[] border;
        }

        [MenuItem("Tools/Hold the Hill/Kingdoms/Build UI Kits")]
        private static void BuildMenu()
        {
            Build();
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.KingdomUiKitBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            Build();
        }

        /// <summary>Builds every kit; returns false when art or the kingdom data is missing.</summary>
        internal static bool Build()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            if (roster == null)
            {
                Debug.LogError($"No kingdom roster at {KingdomDataBuilder.RosterPath}; run Build Kingdom Data first.");
                return false;
            }

            AlphaCoreLoopBuilder.EnsureFolder(KitFolder);
            AlphaCoreLoopBuilder.EnsureFolder(FontFolder);

            bool ok = true;
            foreach (KingdomInfo info in KingdomCatalogue.All)
            {
                KingdomUiKit kit = BuildKit(info.Id);
                KingdomData data = roster.Find(info.Id);
                if (kit == null || data == null)
                {
                    ok = false;
                    continue;
                }

                var so = new SerializedObject(data);
                so.FindProperty("_uiKit").objectReferenceValue = kit;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
            }

            KingdomUiKit plain = BuildKit(PlainId);
            var rosterSo = new SerializedObject(roster);
            rosterSo.FindProperty("_plainKit").objectReferenceValue = plain;
            rosterSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(roster);
            ok &= plain != null;

            AssetDatabase.SaveAssets();
            Debug.Log(ok ? "Built 19 kingdom UI kits and the plain kit." : "UI kits built with errors; see above.");
            return ok;
        }

        private static KingdomUiKit BuildKit(string id)
        {
            string folder = $"{KingdomDataBuilder.ArtFolder}/{id}/ui";
            string tablePath = $"{folder}/pieces.json";
            if (!File.Exists(tablePath))
            {
                Debug.LogError($"No UI kit art for '{id}' at {folder}; run prep_uikits.py first.");
                return null;
            }

            PieceTable table = JsonUtility.FromJson<PieceTable>(File.ReadAllText(tablePath));
            var pieces = new List<KitPiece>();
            foreach (KitSlot slot in Enum.GetValues(typeof(KitSlot)))
            {
                string name = FileName(slot);
                PieceRow row = table.pieces.Find(p => p.name == name);
                if (row == null)
                {
                    Debug.LogError($"UI kit '{id}' has no {name} piece.");
                    pieces.Add(null);
                    continue;
                }

                Sprite[] frames = CutStrip($"{folder}/{name}.png", row);
                float[] seconds = row.ms != null ? row.ms.Select(ms => ms / 1000f).ToArray() : null;
                bool hasText = !string.IsNullOrEmpty(row.text) && ColorUtility.TryParseHtmlString(row.text, out _);
                Color text = Color.white;
                if (hasText)
                {
                    ColorUtility.TryParseHtmlString(GameTextColour(row.text), out text);
                }

                pieces.Add(new KitPiece(frames, seconds, row.kind == "slice", hasText, text));
            }

            TMP_FontAsset title = BuildFont($"{folder}/fonts/{id}_title.ttf", $"{FontFolder}/{id}_title.asset");
            TMP_FontAsset body = BuildFont($"{folder}/fonts/{id}_body.ttf", $"{FontFolder}/{id}_body.asset");

            string kitPath = $"{KitFolder}/UiKit_{id}.asset";
            var kit = AssetDatabase.LoadAssetAtPath<KingdomUiKit>(kitPath);
            if (kit == null)
            {
                kit = ScriptableObject.CreateInstance<KingdomUiKit>();
                AssetDatabase.CreateAsset(kit, kitPath);
            }

            kit.SetForBuilder(id, pieces, title, body);
            EditorUtility.SetDirty(kit);
            return kit;
        }

        /// <summary>The art file name of a slot: ButtonNormal is button_normal.</summary>
        internal static string FileName(KitSlot slot)
        {
            return Regex.Replace(slot.ToString(), "(?<!^)([A-Z])", "_$1").ToLowerInvariant();
        }

        /// <summary>Cuts a one-row sheet of <paramref name="frames"/> frames, each w x h, into point-filtered 1 ppu sprites.</summary>
        internal static Sprite[] CutRow(string path, int w, int h, int frames)
        {
            return CutStrip(path, new PieceRow { name = Path.GetFileNameWithoutExtension(path), canvas = new[] { w, h }, frames = frames });
        }

        // A piece PNG is one row of frames, each canvas[0] x canvas[1], left to right.
        private static Sprite[] CutStrip(string path, PieceRow row)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"{path} is missing; run prep_uikits.py.");
                return new Sprite[0];
            }

            importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
            int needed = Mathf.NextPowerOfTwo(Mathf.Max(sourceWidth, sourceHeight));
            if (importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Multiple
                || !Mathf.Approximately(importer.spritePixelsPerUnit, 1f)
                || importer.filterMode != FilterMode.Point
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.mipmapEnabled
                || !importer.alphaIsTransparency
                || importer.wrapMode != TextureWrapMode.Clamp
                || importer.maxTextureSize < needed)
            {
                // Long strips (the 24-frame queen sheets are 2304 px) must not be shrunk to the 2048 default.
                importer.maxTextureSize = Mathf.Max(importer.maxTextureSize, needed);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = 1f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);

            int w = row.canvas[0];
            int h = row.canvas[1];
            int count = Mathf.Max(1, Mathf.Min(row.frames, width / w));
            if (width != w * row.frames || height != h)
            {
                Debug.LogWarning($"{path} is {width}x{height}; expected {row.frames} frames of {w}x{h}.");
            }

            Vector4 border = row.border != null && row.border.Length == 4
                ? new Vector4(row.border[0], row.border[1], row.border[2], row.border[3])
                : Vector4.zero;
            string baseName = Path.GetFileNameWithoutExtension(path);
            SpriteRect[] current = provider.GetSpriteRects();
            var wanted = new SpriteRect[count];
            for (int i = 0; i < count; i++)
            {
                string name = $"{baseName}_{i}";
                SpriteRect old = Array.Find(current, r => r.name == name);
                wanted[i] = new SpriteRect
                {
                    name = name,
                    rect = new Rect(i * w, height - h, w, h),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = border,
                    spriteID = old != null ? old.spriteID : GUID.Generate(),
                };
            }

            if (!SameRects(current, wanted))
            {
                provider.SetSpriteRects(wanted);
                provider.Apply();
                importer.SaveAndReimport();
            }

            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            var ordered = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                ordered[i] = Array.Find(sprites, s => s.name == $"{baseName}_{i}");
            }

            return ordered;
        }

        private static bool SameRects(SpriteRect[] current, SpriteRect[] wanted)
        {
            if (current.Length != wanted.Length)
            {
                return false;
            }

            foreach (SpriteRect want in wanted)
            {
                SpriteRect have = Array.Find(current, c => c.name == want.name);
                if (have == null || have.rect != want.rect || have.border != want.border)
                {
                    return false;
                }
            }

            return true;
        }

        // A static, unsmoothed atlas of printable ASCII, sampled at one font pixel per atlas pixel. Point filtering
        // keeps the pixels square when the text is drawn at whole multiples of size 10.
        private static TMP_FontAsset BuildFont(string ttfPath, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogError($"No font at {ttfPath}; run prep_uikits.py.");
                return null;
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, FontSamplingSize, 1, GlyphRenderMode.RASTER,
                FontAtlasSize, FontAtlasSize, AtlasPopulationMode.Dynamic, false);
            if (asset == null)
            {
                Debug.LogError($"TextMeshPro could not read {ttfPath}.");
                return null;
            }

            asset.name = Path.GetFileNameWithoutExtension(assetPath);
            if (!asset.TryAddCharacters(FontCharacters, out string missing))
            {
                Debug.LogWarning($"{asset.name} has no glyph for: {missing}");
            }

            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(asset, assetPath);
            foreach (Texture2D atlas in asset.atlasTextures)
            {
                atlas.name = asset.name + " Atlas";
                atlas.filterMode = FilterMode.Point;
                AssetDatabase.AddObjectToAsset(atlas, asset);
            }

            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
