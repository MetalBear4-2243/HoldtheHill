using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The stretch of road in front of an enemy, as corner points: the Stag Beetle draws its charge
    /// along it during the wind-up. Only arithmetic on positions, so EditMode tests can cover it.
    /// </summary>
    public static class PathAhead
    {
        /// <summary>
        /// Fills <paramref name="into"/> with the points of the next <paramref name="distance"/> of
        /// <paramref name="path"/>, starting at <paramref name="from"/> and walking on to waypoint
        /// <paramref name="waypointIndex"/>. The first point is <paramref name="from"/>; the last is
        /// where the distance runs out, or the end of the road if that comes first. Returns the
        /// length covered.
        /// </summary>
        public static float Points(IReadOnlyList<Vector3> path, Vector3 from, int waypointIndex, float distance, List<Vector3> into)
        {
            into.Clear();
            into.Add(from);
            if (path == null || distance <= 0f)
            {
                return 0f;
            }

            float left = distance;
            Vector3 at = from;
            for (int i = Mathf.Max(0, waypointIndex); i < path.Count && left > 0.0001f; i++)
            {
                Vector3 next = path[i];
                next.z = from.z;
                float step = Vector3.Distance(at, next);
                if (step <= 0.0001f)
                {
                    continue;
                }

                if (step >= left)
                {
                    into.Add(at + (next - at) / step * left);
                    return distance;
                }

                into.Add(next);
                left -= step;
                at = next;
            }

            return distance - left;
        }
    }
}
