using System;
using HoldTheHill.Features.Kingdoms;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HoldTheHill.Tests
{
    /// <summary>Kingdom UI kits: every kit is complete, and kit parts swap in and give the team's look back.</summary>
    public class KingdomUiKitTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";

        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            KingdomTheme.Set(null);
            if (_go != null)
            {
                Object.DestroyImmediate(_go);
            }
        }

        [Test]
        public void EveryKingdom_AndThePlainKit_HaveEveryPieceAndBothFonts()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.IsNotNull(roster, "No roster; run Tools > Hold the Hill > Kingdoms > Build Kingdom Select.");
            Assert.IsNotNull(roster.PlainKit, "The roster has no plain kit; run Build UI Kits.");
            AssertComplete(roster.PlainKit, "plain");

            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                Assert.IsNotNull(kingdom.UiKit, $"{kingdom.Id} has no UI kit; run Build UI Kits.");
                Assert.AreEqual(kingdom.Id, kingdom.UiKit.Id, $"{kingdom.Id} points at another kingdom's kit.");
                AssertComplete(kingdom.UiKit, kingdom.Id);
            }
        }

        private static void AssertComplete(KingdomUiKit kit, string id)
        {
            foreach (KitSlot slot in Enum.GetValues(typeof(KitSlot)))
            {
                KitPiece piece = kit.Piece(slot);
                Assert.IsNotNull(piece, $"{id} has no {slot}.");
                Assert.IsTrue(piece.HasFrames, $"{id} {slot} has no frames.");
                foreach (Sprite frame in piece.Frames)
                {
                    Assert.IsNotNull(frame, $"{id} {slot} has a missing frame.");
                }

                if (piece.Sliced)
                {
                    Assert.AreNotEqual(Vector4.zero, piece.Frames[0].border, $"{id} {slot} slices but has no border.");
                }
            }

            Assert.IsNotNull(kit.TitleFont, $"{id} has no title font.");
            Assert.IsNotNull(kit.BodyFont, $"{id} has no body font.");
            Assert.IsTrue(kit.BodyFont.HasCharacters("Honeydew 0123456789", out _), $"{id}'s body font is missing glyphs.");
        }

        // Nilly's rule: no pale yellow text. A kit source may still say #fff19b; the builder makes it white.
        [Test]
        public void NoKitTextColour_IsPaleYellow()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.IsNotNull(roster);
            var kits = new System.Collections.Generic.List<KingdomUiKit> { roster.PlainKit };
            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                kits.Add(kingdom.UiKit);
            }

            foreach (KingdomUiKit kit in kits)
            {
                Assert.IsNotNull(kit);
                foreach (KitSlot slot in Enum.GetValues(typeof(KitSlot)))
                {
                    KitPiece piece = kit.Piece(slot);
                    if (piece != null && piece.HasText)
                    {
                        Assert.IsFalse(KingdomUiKit.IsPaleYellow(piece.Text),
                            $"{kit.Id} {slot} text is pale yellow (#{ColorUtility.ToHtmlStringRGB(piece.Text)}); rerun Build UI Kits.");
                    }
                }
            }
        }

        [TestCase("#fff19b", true)]
        [TestCase("#ffe9a0", true)]
        [TestCase("#ffffff", false)]
        [TestCase("#bebebe", false)]
        [TestCase("#ffaf78", false)]
        [TestCase("#ace9ff", false)]
        [TestCase("#d5a6ff", false)]
        [TestCase("#ffd400", false)]
        public void IsPaleYellow_PicksOutWashedOutYellowsOnly(string hex, bool expected)
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out Color colour));
            Assert.AreEqual(expected, KingdomUiKit.IsPaleYellow(colour), hex);
        }

        [Test]
        public void KitImage_ShowsThePiece_AndGivesTheOriginalBackWithNoKit()
        {
            KingdomUiKit kit = FireKit();
            _go = new GameObject("Button", typeof(RectTransform), typeof(Image));
            var image = _go.GetComponent<Image>();
            var original = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            image.sprite = original;
            image.type = Image.Type.Simple;
            image.color = Color.red;
            var part = _go.AddComponent<KitImage>();
            part.SetForBuilder(KitSlot.ButtonNormal, animate: true);

            KingdomTheme.Set(kit);
            part.Apply();
            Assert.AreEqual(kit.Piece(KitSlot.ButtonNormal).Frames[0], image.sprite);
            Assert.AreEqual(Image.Type.Tiled, image.type, "F6: a 9-slice kit piece is drawn Tiled so its edge motif repeats.");
            Assert.AreEqual(Color.white, image.color);

            KingdomTheme.Set(null);
            part.Apply();
            Assert.AreEqual(original, image.sprite);
            Assert.AreEqual(Image.Type.Simple, image.type);
            Assert.AreEqual(Color.red, image.color);
            Object.DestroyImmediate(original);
        }

        [Test]
        public void KitText_UsesTheKitFontAtWholePixelSizes_AndGivesTheOriginalBack()
        {
            KingdomUiKit kit = FireKit();
            _go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var text = _go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset originalFont = text.font;
            text.fontSize = 36f;
            text.fontStyle = FontStyles.Bold;
            text.color = Color.green;
            var part = _go.AddComponent<KitText>();
            part.SetForBuilder(KitText.Role.Body, useKitColour: true, KitSlot.ButtonNormal);

            KingdomTheme.Set(kit);
            part.Apply();
            Assert.AreEqual(kit.BodyFont, text.font);
            Assert.AreEqual(40f, text.fontSize);
            Assert.AreEqual(FontStyles.Normal, text.fontStyle);
            Assert.AreEqual(kit.Piece(KitSlot.ButtonNormal).Text, text.color);

            KingdomTheme.Set(null);
            part.Apply();
            Assert.AreEqual(originalFont, text.font);
            Assert.AreEqual(36f, text.fontSize);
            Assert.AreEqual(FontStyles.Bold, text.fontStyle);
            Assert.AreEqual(Color.green, text.color);
        }

        // SM (12-09): Army's body font is one font pixel thick and its label colour is already black on mid green
        // (4.7:1), so a label that asks for the heavy font gets Army's title font. Every other kit has no heavy
        // font, and such a label keeps the body font there.
        [Test]
        public void HeavyLabel_TakesArmysTitleFont_AndTheBodyFontInEveryOtherKit()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.IsNotNull(roster);
            Assert.AreEqual(roster.PlainKit.BodyFont, roster.PlainKit.HeavyLabelFont, "plain");
            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                KingdomUiKit kit = kingdom.UiKit;
                TMP_FontAsset expected = kingdom.Id == "army" ? kit.TitleFont : kit.BodyFont;
                Assert.AreEqual(expected, kit.HeavyLabelFont, kingdom.Id);
            }

            KingdomUiKit army = roster.Find("army").UiKit;
            Assert.AreNotEqual(army.BodyFont, army.HeavyLabelFont);
            _go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var text = _go.GetComponent<TextMeshProUGUI>();
            text.fontSize = 28f;
            var part = _go.AddComponent<KitText>();
            part.SetForBuilder(KitText.Role.Body, useKitColour: true, KitSlot.ButtonNormal);

            KingdomTheme.Set(army);
            part.Apply();
            Assert.AreEqual(army.BodyFont, text.font, "a plain Body label keeps the body font");

            part.SetHeavyLabelForBuilder(true);
            part.Apply();
            Assert.AreEqual(army.TitleFont, text.font);
            Assert.AreEqual(30f, text.fontSize);
            Assert.AreEqual(army.Piece(KitSlot.ButtonNormal).Text, text.color);

            KingdomTheme.Set(FireKit());
            part.Apply();
            Assert.AreEqual(FireKit().BodyFont, text.font);
        }

        [TestCase(36f, 40f)]
        [TestCase(24f, 20f)]
        [TestCase(64f, 60f)]
        [TestCase(8f, 20f)]
        public void PixelSize_RoundsToWholeFontPixels(float size, float expected)
        {
            Assert.AreEqual(expected, KitText.PixelSize(size));
        }

        private static KingdomUiKit FireKit()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.IsNotNull(roster);
            KingdomUiKit kit = roster.Find("fire")?.UiKit;
            Assert.IsNotNull(kit, "Fire has no UI kit; run Build UI Kits.");
            return kit;
        }
    }
}
