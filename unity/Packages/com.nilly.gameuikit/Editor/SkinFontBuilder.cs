using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Nilly.GameUiKit.EditorTools
{
    /// <summary>
    /// Turns the skin's one TTF into the TextMeshPro font asset uGUI draws with, sampled at 10 px, where
    /// one font pixel is exactly one texel, with no smoothing and Point filtering, so text scales like the
    /// sprites. Menu: Tools > Game UI Kit > Build Skin Fonts. Running it again refills the same asset, so
    /// scenes keep their links. Carried from the earlier kit; the UI Toolkit half went with that side
    /// (tag <c>bakeoff-final</c>).
    /// </summary>
    public static class SkinFontBuilder
    {
        private const string FontFolder = "Packages/com.nilly.gameuikit/Skins/HoldTheHill/Font/";
        public const string TtfPath = FontFolder + "HoldTheHillPixel-Regular.ttf";
        public const string TmpPath = FontFolder + "HoldTheHillPixel-TMP.asset";

        /// <summary>The size the font was drawn for. The title uses twice this.</summary>
        public const int BodySize = 10;

        private const int AtlasSize = 256;
        private const int AtlasPadding = 1;

        // Every character the pixel font has, as inclusive ranges (the TTF's character map).
        // E000 and up are the inline icons and the key, mouse and gamepad prompts.
        private static readonly int[] GlyphRanges =
        {
            0x0020, 0x007E, 0x00A1, 0x00A1, 0x00B0, 0x00B1, 0x00B7, 0x00B7, 0x00BF, 0x00C4,
            0x00C7, 0x00CF, 0x00D1, 0x00D7, 0x00D9, 0x00DD, 0x00DF, 0x00E4, 0x00E7, 0x00EF,
            0x00F1, 0x00F6, 0x00F9, 0x00FD, 0x00FF, 0x00FF, 0x2013, 0x2014, 0x2018, 0x2019,
            0x201C, 0x201D, 0x2022, 0x2022, 0x2026, 0x2026, 0x2190, 0x2193, 0x221E, 0x221E,
            0x24B6, 0x24B7, 0x24C1, 0x24C1, 0x24C7, 0x24C7, 0x24CD, 0x24CE, 0x25B2, 0x25B2,
            0x25B6, 0x25B6, 0x25BC, 0x25BC, 0x25C0, 0x25C0, 0x25CF, 0x25CF, 0x2605, 0x2606,
            0x2665, 0x2665, 0x2713, 0x2713, 0x2715, 0x2715, 0xE000, 0xE00B, 0xE010, 0xE019,
            0xE020, 0xE039, 0xE040, 0xE04B, 0xE050, 0xE053, 0xE060, 0xE06F, 0xE080, 0xE0A0,
        };

        [MenuItem("Tools/Game UI Kit/Build Skin Fonts")]
        public static void Build()
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
            if (ttf == null)
            {
                Debug.LogError($"[Skin] Pixel font not found at {TtfPath}.");
                return;
            }

            string glyphs = AllGlyphs();
            BuildTextMeshPro(ttf, glyphs);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Batch entry point: imports the sprites again and builds the font.</summary>
        public static void ImportSkin()
        {
            SkinSpriteImporter.ReimportAll();
            Build();
        }

        private static void BuildTextMeshPro(Font ttf, string glyphs)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpPath);
            if (font == null)
            {
                font = TMP_FontAsset.CreateFontAsset(
                    ttf, BodySize, AtlasPadding, GlyphRenderMode.RASTER, AtlasSize, AtlasSize, TMPro.AtlasPopulationMode.Dynamic, false);
                font.name = "HoldTheHillPixel-TMP";
                AssetDatabase.CreateAsset(font, TmpPath);
                font.material.name = "HoldTheHillPixel-TMP Material";
                AssetDatabase.AddObjectToAsset(font.material, font);
                font.atlasTexture.name = "HoldTheHillPixel-TMP Atlas";
                AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            }
            else
            {
                font.atlasPopulationMode = TMPro.AtlasPopulationMode.Dynamic; // brings the TTF back as the source
                font.ClearFontAssetData(false);
            }

            if (!font.TryAddCharacters(glyphs, out string missing) && !string.IsNullOrEmpty(missing))
            {
                Debug.LogError($"[Skin] The TextMeshPro font could not take {missing.Length} characters: {Codes(missing)}");
            }

            font.atlasTexture.filterMode = FilterMode.Point;
            // Static: the atlas is complete, and a dynamic one would rewrite the asset during Play.
            font.atlasPopulationMode = TMPro.AtlasPopulationMode.Static;
            EditorUtility.SetDirty(font);
            EditorUtility.SetDirty(font.atlasTexture);
            Debug.Log($"[Skin] Built {TmpPath}: {font.characterTable.Count} characters.");
        }

        private static string AllGlyphs()
        {
            var glyphs = new StringBuilder();
            for (int i = 0; i < GlyphRanges.Length; i += 2)
            {
                for (int code = GlyphRanges[i]; code <= GlyphRanges[i + 1]; code++) glyphs.Append((char)code);
            }

            return glyphs.ToString();
        }

        private static string Codes(string characters) =>
            string.Join(" ", characters.Select(c => ((int)c).ToString("X4")));
    }
}
