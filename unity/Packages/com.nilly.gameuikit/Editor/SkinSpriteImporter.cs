using System.IO;
using UnityEditor;
using UnityEngine;

namespace Nilly.GameUiKit.EditorTools
{
    /// <summary>
    /// Imports every PNG under Packages/com.nilly.gameuikit/Skins/&lt;skin&gt;/Sprites as a crisp 9-slice UI sprite: Point filter,
    /// no compression, no mipmaps, 32 pixels per unit, and the slice border that belongs to the file name.
    /// Borders live here, not in the Sprite Editor, so a redrawn PNG or a new skin never loses them.
    /// Carried from the earlier kit's UiKitSpriteImporter; the pixels per unit changed from 100 to 32.
    /// </summary>
    public class SkinSpriteImporter : AssetPostprocessor
    {
        public const string SkinsFolder = "Packages/com.nilly.gameuikit/Skins";

        /// <summary>Sprite pixels per unit. The uGUI canvas and the UI Toolkit panel both use the same number.</summary>
        public const int PixelsPerUnit = 32;

        // Raise this when the settings below change, so Unity imports the sprites again.
        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(SkinsFolder + "/") || !assetPath.Contains("/Sprites/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; // sliced sprites need the full rectangle
            settings.spriteBorder = BorderFor(Path.GetFileNameWithoutExtension(assetPath));
            importer.SetTextureSettings(settings);
        }

        /// <summary>The slice border for a sprite file name, as left, bottom, right, top in sprite pixels.</summary>
        public static Vector4 BorderFor(string name)
        {
            if (name == "TabActive") return new Vector4(5, 2, 5, 5); // open at the bottom
            if (name.StartsWith("Button") || name.StartsWith("Tab")) return new Vector4(5, 5, 5, 5);
            if (name == "Panel" || name == "FocusRing") return new Vector4(6, 6, 6, 6);
            if (name == "Well" || name.StartsWith("ToggleBox") || name.StartsWith("SliderHandle")) return new Vector4(3, 3, 3, 3);
            if (name == "SliderFill") return new Vector4(1, 1, 1, 1);
            return Vector4.zero; // Arrow, ToggleCheck, Divider: drawn whole
        }

        [MenuItem("Tools/Game UI Kit/Reimport Skin Sprites")]
        public static void ReimportAll()
        {
            AssetDatabase.ImportAsset(SkinsFolder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
