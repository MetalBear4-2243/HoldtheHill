using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    /// <summary>
    /// The World Map reads Navigate (keys, stick, d-pad) as one board step (RV L2): the stronger axis wins,
    /// up is a row up the board, and a small push does nothing.
    /// </summary>
    public class WorldMapInputTests
    {
        [TestCase(-1f, 0f, -1, 0)]
        [TestCase(1f, 0f, 1, 0)]
        [TestCase(0f, 1f, 0, -1)]
        [TestCase(0f, -1f, 0, 1)]
        [TestCase(0.8f, 0.3f, 1, 0)]
        [TestCase(-0.3f, -0.8f, 0, 1)]
        [TestCase(0.2f, 0.2f, 0, 0)]
        [TestCase(0f, 0f, 0, 0)]
        public void NavigateStep_IsOneTileOnTheStrongerAxis(float x, float y, int dx, int dy)
        {
            Assert.AreEqual(new Vector2Int(dx, dy), WorldMapScreen.NavigateStep(new Vector2(x, y)));
        }
    }
}
