using HoldTheHill.Features.Home;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    public class NestNavigationTests
    {
        [TestCase(NestRoom.MapRoom, 1, 0, NestRoom.Workshop)]
        [TestCase(NestRoom.MapRoom, 0, 1, NestRoom.Surface)]
        [TestCase(NestRoom.MapRoom, 0, -1, NestRoom.QueensChamber)]
        [TestCase(NestRoom.MapRoom, -1, 0, NestRoom.MapRoom)]
        [TestCase(NestRoom.Workshop, -1, 0, NestRoom.MapRoom)]
        [TestCase(NestRoom.Workshop, 0, 1, NestRoom.Surface)]
        [TestCase(NestRoom.Workshop, 0, -1, NestRoom.QueensChamber)]
        [TestCase(NestRoom.Workshop, 1, 0, NestRoom.Workshop)]
        [TestCase(NestRoom.Surface, 0, -1, NestRoom.QueensChamber)]
        [TestCase(NestRoom.Surface, -1, 0, NestRoom.MapRoom)]
        [TestCase(NestRoom.Surface, 1, 0, NestRoom.Workshop)]
        [TestCase(NestRoom.Surface, 0, 1, NestRoom.Surface)]
        [TestCase(NestRoom.QueensChamber, 0, 1, NestRoom.Surface)]
        [TestCase(NestRoom.QueensChamber, -1, 0, NestRoom.MapRoom)]
        [TestCase(NestRoom.QueensChamber, 1, 0, NestRoom.Workshop)]
        [TestCase(NestRoom.QueensChamber, 0, -1, NestRoom.QueensChamber)]
        public void Move_FollowsTheNestLayout(NestRoom from, int dx, int dy, NestRoom expected)
        {
            Assert.AreEqual(expected, NestNavigation.Move(from, new Vector2Int(dx, dy)));
        }

        [TestCase(NestRoom.Surface, 1, 1)]
        [TestCase(NestRoom.MapRoom, 2, 0)]
        [TestCase(NestRoom.Workshop, 0, 0)]
        [TestCase(NestRoom.QueensChamber, -1, -1)]
        public void Move_NotOneOfTheFourDirections_ReturnsFrom(NestRoom from, int dx, int dy)
        {
            Assert.AreEqual(from, NestNavigation.Move(from, new Vector2Int(dx, dy)));
        }
    }
}
