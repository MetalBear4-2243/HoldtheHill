using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Pointy-top axial hex math: neighbours, distance and conversion to and from world space.
    /// <c>size</c> is the corner radius (centre to corner). Positive r maps to positive world y.
    /// </summary>
    public static class HexGrid
    {
        static readonly float Sqrt3 = Mathf.Sqrt(3f);

        static readonly HexCoord[] NeighbourOffsets =
        {
            new HexCoord(1, 0), new HexCoord(1, -1), new HexCoord(0, -1),
            new HexCoord(-1, 0), new HexCoord(-1, 1), new HexCoord(0, 1),
        };

        public static IReadOnlyList<HexCoord> Neighbours(HexCoord c)
        {
            var result = new HexCoord[NeighbourOffsets.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = new HexCoord(c.Q + NeighbourOffsets[i].Q, c.R + NeighbourOffsets[i].R);
            return result;
        }

        public static int Distance(HexCoord a, HexCoord b)
        {
            int dq = a.Q - b.Q;
            int dr = a.R - b.R;
            return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(dq + dr)) / 2;
        }

        public static Vector2 ToWorld(HexCoord c, float size)
        {
            float x = size * Sqrt3 * (c.Q + c.R / 2f);
            float y = size * 1.5f * c.R;
            return new Vector2(x, y);
        }

        public static HexCoord FromWorld(Vector2 p, float size)
        {
            float q = (Sqrt3 / 3f * p.x - p.y / 3f) / size;
            float r = (2f / 3f * p.y) / size;
            return RoundCube(q, r);
        }

        static HexCoord RoundCube(float q, float r)
        {
            float s = -q - r;
            int rq = Mathf.RoundToInt(q);
            int rr = Mathf.RoundToInt(r);
            int rs = Mathf.RoundToInt(s);
            float dq = Mathf.Abs(rq - q);
            float dr = Mathf.Abs(rr - r);
            float ds = Mathf.Abs(rs - s);
            if (dq > dr && dq > ds) rq = -rr - rs;
            else if (dr > ds) rr = -rq - rs;
            return new HexCoord(rq, rr);
        }
    }
}
