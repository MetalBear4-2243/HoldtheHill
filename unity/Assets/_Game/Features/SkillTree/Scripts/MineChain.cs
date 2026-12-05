using System.Collections.Generic;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>
    /// Chain Reaction (the Carpenter crown's capstone): a mine that goes off sets off every other mine
    /// within one cell, after a short delay. Each mine goes off once (<see cref="Mine"/> guards that), so
    /// a ring or a row of mines ends. A mine destroyed before its delayed blast fires never explodes
    /// from the chain, and so never passes it on.
    /// </summary>
    public static class MineChain
    {
        public const float Delay = 0.15f;

        /// <summary>The mines within one cell of <paramref name="origin"/> (Chebyshev distance up to the cell size, with 1% slack), not the origin itself.</summary>
        public static IEnumerable<Mine> Neighbours(Mine origin, IEnumerable<Mine> all, float cellSize)
        {
            if (origin == null || all == null)
            {
                yield break;
            }

            float reach = cellSize * 1.01f;
            Vector3 here = origin.transform.position;
            foreach (Mine mine in all)
            {
                if (mine == null || mine == origin)
                {
                    continue;
                }

                Vector3 offset = mine.transform.position - here;
                if (Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) <= reach)
                {
                    yield return mine;
                }
            }
        }

        /// <summary>Sets off the neighbours of a mine that just exploded, after <see cref="Delay"/>.</summary>
        public static void Spread(Mine origin, IReadOnlyList<Mine> live, float cellSize)
        {
            foreach (Mine neighbour in Neighbours(origin, live, cellSize))
            {
                neighbour.Detonate(Delay);
            }
        }
    }
}
