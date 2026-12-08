using HoldTheHill.Features.Almanac;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>The Almanac splits its rows into pages that fit the window; the HUD never scrolls.</summary>
    public class AlmanacPagesTests
    {
        [Test]
        public void Rows_FillAPage_ThenStartTheNext()
        {
            // Room 300: 100 + 8 + 100 + 8 + 100 = 316 does not fit, so the third row opens page 2.
            var starts = AlmanacPages.Starts(new[] { 100f, 100f, 100f, 100f }, new[] { false, false, false, false }, 8f, 300f);
            CollectionAssert.AreEqual(new[] { 0, 2 }, starts);
        }

        [Test]
        public void AHeading_NeverEndsAPage()
        {
            // Row, row, heading, row: the heading would fit after two rows (100 + 8 + 100 + 8 + 30 = 246), but its
            // first row would not, so the heading moves to the next page with it.
            var starts = AlmanacPages.Starts(new[] { 100f, 100f, 30f, 100f }, new[] { false, false, true, false }, 8f, 300f);
            CollectionAssert.AreEqual(new[] { 0, 2 }, starts);
        }

        [Test]
        public void ARowTallerThanTheWindow_GetsAPageToItself()
        {
            var starts = AlmanacPages.Starts(new[] { 50f, 500f, 50f }, new[] { false, false, false }, 8f, 300f);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, starts);
        }

        [Test]
        public void NoRows_NoPages()
        {
            Assert.IsEmpty(AlmanacPages.Starts(new float[0], new bool[0], 8f, 300f));
        }
    }
}
