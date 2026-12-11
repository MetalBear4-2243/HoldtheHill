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

        // ---- FX4 (12-10) ----

        [Test]
        public void TheCardsHoverBox_GrowsToItsText_AndNeverShrinks()
        {
            Assert.That(TowerCardUI.TooltipHeight(150f, 96.6f, 52f), Is.EqualTo(150f), "A short text keeps the box's own height.");
            Assert.That(TowerCardUI.TooltipHeight(150f, 148.9f, 52f), Is.EqualTo(201f), "A long text: its height and the space around it, rounded up.");
        }

        [Test]
        public void ABoxBesideAButton_OpensToItsLeft_AndCoversNothingInItsColumn()
        {
            var screen = new Rect(-960f, -540f, 1920f, 1080f);
            var box = new Vector2(400f, 60f);
            // The tower panel's Upgrade button, in the right rail.
            Vector2 low = new Vector2(780f, 200f), high = new Vector2(940f, 240f);
            Vector2 at = HoverTipBox.PlaceBeside(low, high, box, screen, 8f);
            Assert.That(at.x + 200f, Is.EqualTo(low.x - 8f), "Its right edge stops a gap short of the button.");
            Assert.That(at.y, Is.EqualTo(220f), "Level with the button.");
            // No room on the left: it opens on the right.
            Vector2 leftRail = HoverTipBox.PlaceBeside(new Vector2(-950f, 0f), new Vector2(-800f, 40f), box, screen, 8f);
            Assert.That(leftRail.x - 200f, Is.EqualTo(-800f + 8f));
            // A button at the very top: the box stays on the screen.
            Vector2 top = HoverTipBox.PlaceBeside(new Vector2(780f, 520f), new Vector2(940f, 540f), box, screen, 8f);
            Assert.That(top.y + 30f, Is.LessThanOrEqualTo(540f - 4f));
        }

        [Test]
        public void TheWaveBanner_SitsUnderTheBoxesItWouldCover()
        {
            // The Queen's line (top 368, bottom 284) and the objective (270, 192); the banner's own top is 340, 48 tall.
            float[] tops = { 368f, 270f };
            float[] bottoms = { 284f, 192f };
            Assert.That(HoldTheHill.Features.GameFeel.WaveBanner.ClearTop(340f, 48f, 8f, tops, bottoms, 0), Is.EqualTo(340f), "No box showing: it stays home.");
            Assert.That(HoldTheHill.Features.GameFeel.WaveBanner.ClearTop(340f, 48f, 8f, tops, bottoms, 1), Is.EqualTo(276f), "Under the Queen's line.");
            Assert.That(HoldTheHill.Features.GameFeel.WaveBanner.ClearTop(340f, 48f, 8f, tops, bottoms, 2), Is.EqualTo(184f), "Pushed on under the objective too.");
            Assert.That(HoldTheHill.Features.GameFeel.WaveBanner.ClearTop(100f, 48f, 8f, tops, bottoms, 2), Is.EqualTo(100f), "Already clear: not moved.");
        }

        [Test]
        public void ACardAndThePanel_ShowOnlyTheKingdomsTowerName()
        {
            var roster = UnityEditor.AssetDatabase.LoadAssetAtPath<HoldTheHill.Features.Kingdoms.KingdomRoster>("Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset");
            Assert.That(roster, Is.Not.Null);
            foreach (HoldTheHill.Features.Kingdoms.KingdomData kingdom in roster.Kingdoms)
            {
                if (kingdom == null) continue;
                foreach (HoldTheHill.Features.Kingdoms.KingdomData.TowerRow row in kingdom.TowerRoster)
                {
                    Assert.That(row.DisplayName, Does.Not.Contain("("), row.Data.name);
                    Assert.That(TowerCardUI.TooltipFor(row.DisplayName, row.Data.towerDescription), Does.Not.Contain("("), row.Data.name);
                }
            }
        }

        [Test]
        public void ABarricadesPicture_FollowsTheBugsItHolds()
        {
            Assert.That(Barricade.StateFor(0, 4), Is.EqualTo(0));
            Assert.That(Barricade.StateFor(2, 4), Is.EqualTo(2));
            Assert.That(Barricade.StateFor(9, 4), Is.EqualTo(3), "More bugs than pictures: the last one.");
            Assert.That(Barricade.StateFor(1, 0), Is.EqualTo(-1), "No pictures: the plain timbers.");
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<Barricade>("Assets/_Game/Features/Towers/Prefabs/Barricade_Oak.prefab");
            var pictures = new UnityEditor.SerializedObject(prefab).FindProperty("_stateSprites");
            Assert.That(pictures.arraySize, Is.EqualTo(prefab.Holds + 1), "One picture for each number of bugs held, none to all.");
            for (int i = 0; i < pictures.arraySize; i++)
            {
                Assert.That(pictures.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null, $"picture {i}");
            }
        }

        [Test]
        public void TheMarchingSoldier_SwapsFeetEveryStep()
        {
            Assert.That(MarchingSoldier.StepIsLeft(0.05f, 0.16f), Is.False);
            Assert.That(MarchingSoldier.StepIsLeft(0.2f, 0.16f), Is.True);
            Assert.That(MarchingSoldier.StepIsLeft(0.35f, 0.16f), Is.False);
            Assert.That(MarchingSoldier.StepIsLeft(1f, 0f), Is.False, "No step time: it never flips.");
        }
    }
}
