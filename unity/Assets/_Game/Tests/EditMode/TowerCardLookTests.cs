using System.Collections.Generic;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The shop cards and HUD text after Nilly's 12-06 readability pass: cards show the tower and its cost only,
    /// the hover box names the tower, small text keeps the team font, and no kit text is the old pale yellow.
    /// </summary>
    public class TowerCardLookTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";
        private const string CardPath = "Assets/_Game/Features/UI/TowerCardAssets/TowerCardBase.prefab";
        private static readonly Color PaleYellow = new Color32(0xff, 0xf1, 0x9b, 0xff);

        [Test]
        public void Card_HidesTheName_AndShowsTheIconAndCost()
        {
            var card = AssetDatabase.LoadAssetAtPath<GameObject>(CardPath);
            Assert.That(card, Is.Not.Null);
            Assert.That(card.transform.Find("towerName").gameObject.activeSelf, Is.False, "The card still shows the name.");
            Assert.That(card.transform.Find("TowerIconSprite").gameObject.activeSelf, Is.True);
            Assert.That(card.transform.Find("realcost").gameObject.activeSelf, Is.True);
        }

        [Test]
        public void Tooltip_NamesTheTower_ThenDescribesIt()
        {
            var data = ScriptableObject.CreateInstance<TowerData>();
            try
            {
                data.towerName = "Carpenter Ant";
                data.towerDescription = "Builds walls.";
                string text = TowerCardUI.TooltipFor(data);
                Assert.That(text.IndexOf("Carpenter Ant"), Is.GreaterThanOrEqualTo(0));
                Assert.That(text.IndexOf("Carpenter Ant"), Is.LessThan(text.IndexOf("Builds walls.")));

                data.towerDescription = "";
                Assert.That(TowerCardUI.TooltipFor(data), Does.Contain("Carpenter Ant").And.Not.Contain("\n"));
                Assert.That(TowerCardUI.TooltipFor(null), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(data);
            }
        }

        [Test]
        public void NoKitText_IsThePaleYellow()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.That(roster, Is.Not.Null);
            var kits = new List<KingdomUiKit> { roster.PlainKit };
            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                kits.Add(kingdom.UiKit);
            }

            var misses = new List<string>();
            foreach (KingdomUiKit kit in kits)
            {
                if (kit == null)
                {
                    continue;
                }

                foreach (KitSlot slot in System.Enum.GetValues(typeof(KitSlot)))
                {
                    KitPiece piece = kit.Piece(slot);
                    if (piece != null && piece.HasText && ((Color32)piece.Text).Equals((Color32)PaleYellow))
                    {
                        misses.Add($"{kit.name} {slot}");
                    }
                }
            }

            Assert.That(misses, Is.Empty, string.Join(", ", misses));
        }

        [Test]
        public void SmallText_KeepsItsOwnFont_AndTakesTheKitColour()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            KingdomUiKit kit = null;
            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                if (kingdom.UiKit != null && kingdom.UiKit.BodyFont != null && kingdom.UiKit.Piece(KitSlot.Tooltip) is KitPiece p && p.HasText)
                {
                    kit = kingdom.UiKit;
                    break;
                }
            }

            Assert.That(kit, Is.Not.Null, "No kit with a body font and tooltip text colour.");
            var go = new GameObject("SmallText", typeof(RectTransform));
            try
            {
                var text = go.AddComponent<TextMeshProUGUI>();
                text.fontSize = 22f;
                TMP_FontAsset ownFont = text.font;
                var kitText = go.AddComponent<KitText>();
                kitText.SetForBuilder(KitText.Role.Small, true, KitSlot.Tooltip);

                KingdomTheme.Set(kit);
                kitText.Apply();
                Assert.That(text.font, Is.SameAs(ownFont));
                Assert.That(text.fontSize, Is.EqualTo(22f));
                Assert.That((Color32)text.color, Is.EqualTo((Color32)kit.Piece(KitSlot.Tooltip).Text));
            }
            finally
            {
                KingdomTheme.Set(null);
                Object.DestroyImmediate(go);
            }
        }
    }
}
