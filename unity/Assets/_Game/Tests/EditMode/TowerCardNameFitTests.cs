using System.Collections.Generic;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Every tower's name fits its shop card in every kingdom's card font: no word is wider than the
    /// card, and the name fits the name box in at most two lines. Before 12-06 "Carpenter Ant" and
    /// "Trap-Jaw Ant" lost their second word.
    /// </summary>
    public class TowerCardNameFitTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";
        private const string CardPath = "Assets/_Game/Features/UI/TowerCardAssets/TowerCardBase.prefab";
        private const string ListPath = "Assets/_Game/Features/UI/TowerListPrefab/TowerList.prefab";

        // HudLayoutBuilder: 1920 canvas units (Expand keeps them at every aspect) less the queen corner (524)
        // and the right column (324), shared by eight cards with 2 units between them.
        private const float CardWidth = (1920f - 524f - 324f - 7f * 2f) / 8f;

        // The kit fonts' floor (KitText.PixelSize of the card's 16 px minimum); the team font shrinks to 16.
        private const float KitFontSize = 20f;
        private const float TeamFontSize = 16f;

        [Test]
        public void EveryTowerName_FitsItsCard_InEveryKingdomsFont()
        {
            var card = AssetDatabase.LoadAssetAtPath<GameObject>(CardPath);
            var list = AssetDatabase.LoadAssetAtPath<GameObject>(ListPath);
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.That(card, Is.Not.Null);
            Assert.That(list, Is.Not.Null);
            Assert.That(roster, Is.Not.Null);

            var nameBox = (RectTransform)card.transform.Find("towerName");
            Assert.That(nameBox, Is.Not.Null, "The card has no towerName.");
            var cardText = nameBox.GetComponent<TMP_Text>();
            float width = CardWidth - nameBox.offsetMin.x + nameBox.offsetMax.x;
            float height = nameBox.offsetMax.y - nameBox.offsetMin.y;

            var fonts = new List<(string Label, TMP_FontAsset Font, float Size)> { ("team font", cardText.font, TeamFontSize) };
            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                if (kingdom.UiKit != null && kingdom.UiKit.BodyFont != null)
                {
                    fonts.Add((kingdom.name, kingdom.UiKit.BodyFont, KitFontSize));
                }
            }

            var probe = new GameObject("NameProbe", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            try
            {
                probe.textWrappingMode = TextWrappingModes.Normal;
                probe.lineSpacing = cardText.lineSpacing;
                var misses = new List<string>();
                foreach (TowerData tower in list.GetComponent<TowerShopManager>().availableTowers)
                {
                    foreach ((string label, TMP_FontAsset font, float size) in fonts)
                    {
                        probe.font = font;
                        probe.fontSize = size;
                        foreach (string word in tower.towerName.Split(' '))
                        {
                            float wordWidth = probe.GetPreferredValues(word).x;
                            if (wordWidth > width)
                            {
                                misses.Add($"{label}: \"{word}\" is {wordWidth:0} wide, the card {width:0}");
                            }
                        }

                        float textHeight = probe.GetPreferredValues(tower.towerName, width, 0f).y;
                        if (textHeight > height)
                        {
                            misses.Add($"{label}: \"{tower.towerName}\" is {textHeight:0} tall, the box {height:0}");
                        }
                    }
                }

                Assert.That(misses, Is.Empty, string.Join("\n", misses));
            }
            finally
            {
                Object.DestroyImmediate(probe.gameObject);
            }
        }
    }
}
