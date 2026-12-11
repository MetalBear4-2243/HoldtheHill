using UnityEditor;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// The approved Amber Sky art in <c>Features/SkillTree/Art/</c> (Nodes, Root, Icons, Sky, Lines), copied
    /// from <c>Source/2D/hold-the-hill-skill-tree</c>. The one place the skill tree builders load it: each
    /// load first makes sure the PNG imports as pixel art, then returns its sprite.
    /// </summary>
    /// <remarks>
    /// Import settings: Sprite (2D and UI), Point filter, no compression, no mipmaps, 1 pixel per unit (as
    /// the kingdom UI kits), full-rect mesh. Lines wrap with Repeat so a Tiled Image repeats them along its
    /// length; the focus ring has an 8 px border so a Sliced Image keeps its corner brackets at 2x on any
    /// size. The page draws every sprite at 2x; <see cref="TwoXMultiplier"/> gives Tiled and Sliced images
    /// the pixels-per-unit multiplier for that. Runtime code never loads by path: the builders assign
    /// every sprite to serialized fields.
    /// </remarks>
    internal static class SkillTreeArt
    {
        internal const string Folder = "Assets/_Game/Features/SkillTree/Art";
        internal const float PixelsPerUnit = 1f;
        private const int FocusBorder = 8;

        internal static string IconPath(string id)
        {
            return "Icons/" + id;
        }

        internal static string AvailableIconPath(string id)
        {
            return "Icons/Available/" + id;
        }

        internal static string LockedIconPath(string id)
        {
            return "Icons/Locked/" + id;
        }

        /// <summary>
        /// Loads <c>Art/&lt;relative&gt;.png</c> as a sprite, fixing its import settings first; null when the
        /// file is missing.
        /// </summary>
        internal static Sprite LoadSprite(string relative)
        {
            string path = Folder + "/" + relative + ".png";
            if (AssetDatabase.LoadMainAssetAtPath(path) == null)
            {
                return null;
            }

            EnsureImport(path, relative.StartsWith("Lines/"), relative == "Nodes/node_focus" ? FocusBorder : 0);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"{path} exists but holds no Sprite.");
            }

            return sprite;
        }

        /// <summary>
        /// The pixels-per-unit multiplier that draws a Tiled or Sliced <paramref name="sprite"/> at 2x on a
        /// canvas with <paramref name="referencePixelsPerUnit"/>: one art pixel is two canvas units.
        /// </summary>
        internal static float TwoXMultiplier(Sprite sprite, float referencePixelsPerUnit)
        {
            float spritePixelsPerUnit = sprite != null ? sprite.pixelsPerUnit : PixelsPerUnit;
            return referencePixelsPerUnit / spritePixelsPerUnit / 2f;
        }

        private static void EnsureImport(string path, bool repeat, int border)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                return;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            var spriteBorder = new Vector4(border, border, border, border);
            TextureWrapMode wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            bool changed = importer.textureType != TextureImporterType.Sprite
                           || importer.spriteImportMode != SpriteImportMode.Single
                           || importer.filterMode != FilterMode.Point
                           || importer.textureCompression != TextureImporterCompression.Uncompressed
                           || importer.mipmapEnabled
                           || !importer.alphaIsTransparency
                           || !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit)
                           || importer.wrapMode != wrap
                           || importer.spriteBorder != spriteBorder
                           || settings.spriteMeshType != SpriteMeshType.FullRect;
            if (!changed)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.wrapMode = wrap;
            importer.spriteBorder = spriteBorder;
            importer.SaveAndReimport();
        }
    }
}
