using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// The Hold the Hill skin as Unity imported it: every sprite set up for pixel art with its slice
    /// border, and the one TTF turned into a TextMeshPro font without smoothing.
    /// </summary>
    public class SkinImportTests
    {
        private const string Sprites = "Packages/com.nilly.gameuikit/Skins/HoldTheHill/Sprites/";
        private const string Fonts = "Packages/com.nilly.gameuikit/Skins/HoldTheHill/Font/";
        private const string EveryLabel =
            "Settings Audio Display Gameplay Accessibility Master Music Effects volume Mute Fullscreen VSync " +
            "UI size Small Normal Large Auto-start waves Show damage numbers Reduced motion Pause on focus loss " +
            "Reset to defaults Back Cancel Reset all settings to their defaults? 0123456789%";

        // Name, then the border as left, bottom, right, top (Unity's order), in sprite pixels.
        private static readonly object[] SpriteBorders =
        {
            new object[] { "Arrow", 0, 0, 0, 0 },
            new object[] { "ArrowHover", 0, 0, 0, 0 },
            new object[] { "Button", 5, 5, 5, 5 },
            new object[] { "ButtonDisabled", 5, 5, 5, 5 },
            new object[] { "ButtonHover", 5, 5, 5, 5 },
            new object[] { "ButtonPressed", 5, 5, 5, 5 },
            new object[] { "Divider", 0, 0, 0, 0 },
            new object[] { "FocusRing", 6, 6, 6, 6 },
            new object[] { "Panel", 6, 6, 6, 6 },
            new object[] { "SliderFill", 1, 1, 1, 1 },
            new object[] { "SliderHandle", 3, 3, 3, 3 },
            new object[] { "SliderHandleHover", 3, 3, 3, 3 },
            new object[] { "TabActive", 5, 2, 5, 5 },
            new object[] { "TabHover", 5, 5, 5, 5 },
            new object[] { "TabInactive", 5, 5, 5, 5 },
            new object[] { "ToggleBox", 3, 3, 3, 3 },
            new object[] { "ToggleBoxHover", 3, 3, 3, 3 },
            new object[] { "ToggleCheck", 0, 0, 0, 0 },
            new object[] { "Well", 3, 3, 3, 3 },
        };

        [TestCaseSource(nameof(SpriteBorders))]
        public void Sprite_IsImportedForPixelArt_WithItsSliceBorder(string name, int left, int bottom, int right, int top)
        {
            string path = Sprites + name + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.IsNotNull(sprite, path + " is not a sprite");

            Assert.AreEqual(32f, sprite.pixelsPerUnit, "pixels per unit");
            Assert.AreEqual(new Vector4(left, bottom, right, top), sprite.border, "slice border");
            Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode, "filter");
            Assert.AreEqual(1, sprite.texture.mipmapCount, "mipmaps");
            Assert.AreEqual(sprite.texture.width, (int)sprite.rect.width, "the sprite is the whole texture");

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, "compression");
            Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale, "no resize to a power of two");
        }

        [Test]
        public void TextMeshProFont_IsAnUnsmoothedSize10Atlas_WithEveryLabelCharacter()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fonts + "HoldTheHillPixel-TMP.asset");
            Assert.IsNotNull(font, "no TextMeshPro font asset");

            Assert.AreEqual(GlyphRenderMode.RASTER, font.atlasRenderMode);
            Assert.AreEqual(10f, font.faceInfo.pointSize);
            Assert.AreEqual(FilterMode.Point, font.atlasTexture.filterMode);
            Assert.AreEqual(TMPro.AtlasPopulationMode.Static, font.atlasPopulationMode);
            Assert.IsTrue(font.HasCharacters(EveryLabel), "a label character is missing from the atlas");
        }
    }
}
