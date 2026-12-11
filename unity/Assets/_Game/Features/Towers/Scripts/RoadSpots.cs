using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// Road geometry for towers that work on the road itself (barricades, the marching soldier): the
    /// spots of a road inside a tower's range, the road point nearest a tower, and a walk back along
    /// the road toward where the bugs come from. Plain C# (vectors only), so EditMode tests cover it.
    /// </summary>
    public static class RoadSpots
    {
        /// <summary>
        /// Fills <paramref name="into"/> with points every <paramref name="spacing"/> along the road
        /// <paramref name="points"/> that lie within <paramref name="range"/> of <paramref name="centre"/>.
        /// </summary>
        public static void Collect(IReadOnlyList<Vector3> points, Vector3 centre, float range, float spacing, List<Vector3> into)
        {
            into.Clear();
            if (points == null)
            {
                return;
            }

            float rangeSqr = range * range;
            spacing = Mathf.Max(0.05f, spacing);
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[i + 1];
                int steps = Mathf.Max(1, Mathf.FloorToInt(Vector2.Distance(a, b) / spacing));
                for (int s = 0; s <= steps; s++)
                {
                    Vector3 spot = Vector3.Lerp(a, b, (float)s / steps);
                    spot.z = 0f;
                    if (((Vector2)(spot - centre)).sqrMagnitude <= rangeSqr)
                    {
                        into.Add(spot);
                    }
                }
            }
        }

        /// <summary>
        /// The road point nearest <paramref name="from"/>. <paramref name="nextIndex"/> is the waypoint
        /// after it on the way to the hill; <paramref name="distance"/> is how far the point is.
        /// False for a road of fewer than two points.
        /// </summary>
        public static bool Nearest(IReadOnlyList<Vector3> points, Vector3 from, out Vector3 point, out int nextIndex, out float distance)
        {
            point = from;
            nextIndex = 0;
            distance = float.MaxValue;
            if (points == null || points.Count < 2)
            {
                return false;
            }

            var p = new Vector2(from.x, from.y);
            float best = float.MaxValue;
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[i + 1];
                Vector2 ab = b - a;
                float lengthSqr = ab.sqrMagnitude;
                float t = lengthSqr > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSqr) : 0f;
                Vector2 on = a + ab * t;
                float d = (p - on).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    point = new Vector3(on.x, on.y, 0f);
                    nextIndex = i + 1;
                }
            }

            distance = Mathf.Sqrt(best);
            return true;
        }

        /// <summary>
        /// One step of a walk back along the road, toward its start: from <paramref name="position"/>, which
        /// lies before waypoint <paramref name="nextIndex"/>, <paramref name="distance"/> units back.
        /// <paramref name="nextIndex"/> follows the walk; <paramref name="atStart"/> is true once the walk
        /// has reached the road's first point.
        /// </summary>
        public static Vector3 StepBack(IReadOnlyList<Vector3> points, Vector3 position, ref int nextIndex, float distance, out bool atStart)
        {
            atStart = false;
            if (points == null || points.Count == 0)
            {
                atStart = true;
                return position;
            }

            nextIndex = Mathf.Clamp(nextIndex, 1, points.Count);
            float left = Mathf.Max(0f, distance);
            while (true)
            {
                Vector3 previous = points[nextIndex - 1];
                previous.z = position.z;
                float toPrevious = Vector2.Distance(position, previous);
                if (left < toPrevious)
                {
                    return Vector3.MoveTowards(position, previous, left);
                }

                left -= toPrevious;
                position = previous;
                if (nextIndex <= 1)
                {
                    atStart = true;
                    return position;
                }

                nextIndex--;
            }
        }

        /// <summary>Which way the road runs (toward the hill) on the stretch that ends at waypoint <paramref name="nextIndex"/>.</summary>
        public static Vector3 Direction(IReadOnlyList<Vector3> points, int nextIndex)
        {
            if (points == null || points.Count < 2)
            {
                return Vector3.right;
            }

            nextIndex = Mathf.Clamp(nextIndex, 1, points.Count - 1);
            Vector3 d = points[nextIndex] - points[nextIndex - 1];
            d.z = 0f;
            return d.sqrMagnitude > 0f ? d.normalized : Vector3.right;
        }
    }
}
