using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>The small rules behind the three-kingdom looks fixes (INT3, 12-10).</summary>
    public class ThreeKingdomsLooksTests
    {
        [Test]
        public void AHexEmblem_TwiceTheSize_IsDrawnAtTheSameSizeAsTheOthers()
        {
            Assert.That(HexTile.EmblemScale(0.5f), Is.EqualTo(1f), "A 64 px emblem at 128 pixels per unit is left alone.");
            Assert.That(HexTile.EmblemScale(1f), Is.EqualTo(0.5f).Within(1e-4f), "The tower lands' mound (64 px at 64 per unit) is halved.");
            Assert.That(HexTile.EmblemScale(0f), Is.EqualTo(1f));
        }

        [Test]
        public void TheThreeHelpPips_HaveThreeShapes_AndAreBiggerThanTheOldDot()
        {
            Assert.That(TowerBadge.Size, Is.GreaterThanOrEqualTo(0.24f), "The old pip was 0.14.");
            Assert.That(TowerBadge.BarsOf(TowerBadge.Shape.Cross).Length, Is.EqualTo(2));
            Vector2 plank = TowerBadge.BarsOf(TowerBadge.Shape.Plank)[0];
            Assert.That(plank.x, Is.GreaterThan(plank.y * 2f - 1e-4f), "A plank is wide and flat.");
            Vector2 diamond = TowerBadge.BarsOf(TowerBadge.Shape.Diamond)[0];
            Assert.That(diamond.x, Is.EqualTo(diamond.y));
        }

        [Test]
        public void TheHoverBox_SitsAboveALowPiece_BelowAHighOne_AndStaysOnTheScreen()
        {
            var screen = new Rect(-960f, -540f, 1920f, 1080f);
            var box = new Vector2(300f, 80f);
            Vector2 low = HoverTipBox.Place(new Vector2(800f, -520f), new Vector2(940f, -400f), box, screen, 8f);
            Assert.That(low.y, Is.EqualTo(-400f + 8f + 40f), "Above the last tower card.");
            Assert.That(low.x + 150f, Is.LessThanOrEqualTo(960f), "Not off the right edge.");
            Vector2 high = HoverTipBox.Place(new Vector2(-100f, 440f), new Vector2(100f, 520f), box, screen, 8f);
            Assert.That(high.y, Is.EqualTo(440f - 8f - 40f), "Below a piece of the top bar.");
        }

        [Test]
        public void TheLastCardsHoverBox_IsPushedBackOntoTheScreen()
        {
            Assert.That(TowerCardUI.TooltipShift(700f, 1010f, -960f, 960f), Is.EqualTo(-54f), "54 units over the right edge and its margin.");
            Assert.That(TowerCardUI.TooltipShift(-100f, 200f, -960f, 960f), Is.EqualTo(0f));
            Assert.That(TowerCardUI.TooltipShift(-970f, -700f, -960f, 960f), Is.EqualTo(14f));
        }
    }
}
