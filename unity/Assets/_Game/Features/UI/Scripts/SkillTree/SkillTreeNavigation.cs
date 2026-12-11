using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Picks where an arrow key or stick push goes from one sky node: the nearest candidate that lies
    /// roughly that way. The page first tries the nodes joined to it by a line, then every node.
    /// </summary>
    public static class SkillTreeNavigation
    {
        /// <summary>
        /// The index (into <paramref name="points"/>) of the best candidate from <paramref name="from"/>
        /// towards <paramref name="direction"/>, or -1. A candidate counts when the cosine between the
        /// direction and the way to it is at least <paramref name="minDot"/>; nearer and straighter wins.
        /// </summary>
        public static int Pick(IReadOnlyList<Vector2> points, int from, IEnumerable<int> candidates, Vector2 direction, float minDot)
        {
            Vector2 origin = points[from];
            Vector2 dir = direction.normalized;
            int best = -1;
            float bestScore = float.MaxValue;
            foreach (int i in candidates)
            {
                if (i == from)
                {
                    continue;
                }

                Vector2 offset = points[i] - origin;
                float distance = offset.magnitude;
                if (distance < 0.001f)
                {
                    continue;
                }

                float dot = Vector2.Dot(offset / distance, dir);
                if (dot < minDot)
                {
                    continue;
                }

                // Straight ahead costs the plain distance; off to the side costs up to twice as much.
                float score = distance * (2f - dot);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            return best;
        }
    }
}
