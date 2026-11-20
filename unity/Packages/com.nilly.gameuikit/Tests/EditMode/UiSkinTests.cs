using System;
using Nilly.GameUiKit.UGui;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// The two skin assets (milestone 2, step 6): every slot filled in both, and the two agree on every
    /// sprite's size and slice border, so swapping skins moves no rectangle.
    /// </summary>
    /// <remarks>
    /// The assets and the builder that fills them live in the package (task 9).
    /// </remarks>
    public class UiSkinTests
    {
        private const string HoldTheHillPath = "Packages/com.nilly.gameuikit/Skins/HoldTheHill/HoldTheHill.asset";
        private const string PlainPath = "Packages/com.nilly.gameuikit/Skins/Plain/Plain.asset";

        private static readonly string[] Paths = { HoldTheHillPath, PlainPath };

        private static UiSkin Load(string path)
        {
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(path);
            Assert.IsNotNull(skin, path + " is missing: run Tools > Game UI Kit > Build Skins");
            return skin;
        }

        [Test]
        public void Slots_AreNineteen_OneForEverySpriteFile()
        {
            Assert.AreEqual(19, Enum.GetValues(typeof(UiSkinSlot)).Length);
        }

        [TestCaseSource(nameof(Paths))]
        public void Skin_HasEverySlotFilled_AndTheFont(string path)
        {
            UiSkin skin = Load(path);
            foreach (UiSkinSlot slot in Enum.GetValues(typeof(UiSkinSlot)))
            {
                Assert.IsTrue(skin.GetSprite(slot), path + " has no sprite in " + slot);
                Assert.AreEqual(slot.ToString(), skin.GetSprite(slot).name, "the sprite in " + slot + " is another file");
            }

            Assert.IsTrue(skin.Font, path + " has no font");
        }

        [TestCaseSource(nameof(Paths))]
        public void Skin_HasPositiveMotion_AndOpaqueColours(string path)
        {
            UiSkin skin = Load(path);
            Assert.Greater(skin.OpenSeconds, 0f);
            Assert.Greater(skin.CloseSeconds, 0f);
            Assert.Greater(skin.Rise, 0f);
            Assert.Greater(skin.PressedSeconds, 0f);
            Assert.Greater(skin.ToastSeconds, 0f);
            foreach (Color colour in new[] { skin.Text, skin.TextDim, skin.Title, skin.Background })
            {
                Assert.AreEqual(1f, colour.a, "a skin colour is not opaque");
            }
        }

        [Test]
        public void Skins_AgreeOnEverySpriteSize_AndBorder()
        {
            UiSkin hill = Load(HoldTheHillPath);
            UiSkin plain = Load(PlainPath);
            foreach (UiSkinSlot slot in Enum.GetValues(typeof(UiSkinSlot)))
            {
                Sprite a = hill.GetSprite(slot);
                Sprite b = plain.GetSprite(slot);
                Assert.AreEqual(a.rect.size, b.rect.size, slot + " size");
                Assert.AreEqual(a.border, b.border, slot + " border");
                Assert.AreEqual(a.pixelsPerUnit, b.pixelsPerUnit, slot + " pixels per unit");
                Assert.AreEqual(a.pivot, b.pivot, slot + " pivot");
            }
        }

        [Test]
        public void Skins_AgreeOnMotion_SoSwappingChangesNoTiming()
        {
            UiSkin hill = Load(HoldTheHillPath);
            UiSkin plain = Load(PlainPath);
            Assert.AreEqual(hill.OpenSeconds, plain.OpenSeconds);
            Assert.AreEqual(hill.CloseSeconds, plain.CloseSeconds);
            Assert.AreEqual(hill.Rise, plain.Rise);
            Assert.AreEqual(hill.PressedSeconds, plain.PressedSeconds);
            Assert.AreEqual(hill.ToastSeconds, plain.ToastSeconds);
        }

        [Test]
        public void DefaultMotion_IsThePlansNumbers()
        {
            UiSkin skin = Load(HoldTheHillPath);
            Assert.AreEqual(0.15f, skin.OpenSeconds);
            Assert.AreEqual(0.1f, skin.CloseSeconds);
            Assert.AreEqual(8f, skin.Rise);
            Assert.AreEqual(0.1f, skin.PressedSeconds);
            Assert.AreEqual(2.5f, skin.ToastSeconds);
        }
    }
}
