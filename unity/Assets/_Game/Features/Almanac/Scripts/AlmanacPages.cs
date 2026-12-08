using System.Collections.Generic;

namespace HoldTheHill.Features.Almanac
{
    /// <summary>
    /// How the Almanac's rows split into pages that fit the window (the HUD never scrolls). A section heading
    /// never ends a page: it moves to the next one with its first row. A row taller than the window gets a page
    /// to itself.
    /// </summary>
    public static class AlmanacPages
    {
        /// <summary>The index of the first row of each page. Empty when there are no rows.</summary>
        public static List<int> Starts(IReadOnlyList<float> heights, IReadOnlyList<bool> headings, float spacing, float room)
        {
            var starts = new List<int>();
            if (heights == null || heights.Count == 0)
            {
                return starts;
            }

            starts.Add(0);
            float used = 0f;
            for (int i = 0; i < heights.Count; i++)
            {
                float height = heights[i];
                float withNext = height;
                if (headings != null && i < headings.Count && headings[i] && i + 1 < heights.Count)
                {
                    withNext += spacing + heights[i + 1];
                }

                if (used > 0f && used + spacing + withNext > room)
                {
                    starts.Add(i);
                    used = 0f;
                }

                used += (used > 0f ? spacing : 0f) + height;
            }

            return starts;
        }
    }
}
