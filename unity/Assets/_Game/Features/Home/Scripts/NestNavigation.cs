using UnityEngine;

namespace HoldTheHill.Features.Home
{
    // Layout: Surface on top, Map Room left, Workshop right, Queen's Chamber below.
    public static class NestNavigation
    {
        public static NestRoom Move(NestRoom from, Vector2Int direction)
        {
            switch (from)
            {
                case NestRoom.Surface:
                    if (direction == Vector2Int.down) return NestRoom.QueensChamber;
                    if (direction == Vector2Int.left) return NestRoom.MapRoom;
                    if (direction == Vector2Int.right) return NestRoom.Workshop;
                    return from;

                case NestRoom.MapRoom:
                    if (direction == Vector2Int.right) return NestRoom.Workshop;
                    if (direction == Vector2Int.up) return NestRoom.Surface;
                    if (direction == Vector2Int.down) return NestRoom.QueensChamber;
                    return from;

                case NestRoom.Workshop:
                    if (direction == Vector2Int.left) return NestRoom.MapRoom;
                    if (direction == Vector2Int.up) return NestRoom.Surface;
                    if (direction == Vector2Int.down) return NestRoom.QueensChamber;
                    return from;

                case NestRoom.QueensChamber:
                    if (direction == Vector2Int.up) return NestRoom.Surface;
                    if (direction == Vector2Int.left) return NestRoom.MapRoom;
                    if (direction == Vector2Int.right) return NestRoom.Workshop;
                    return from;

                default:
                    return from;
            }
        }
    }
}
