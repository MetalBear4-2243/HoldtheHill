using System.Globalization;
using System.Text;
using HoldTheHill.Features.GameFlow;

namespace HoldTheHill.Features.Almanac
{
    /// <summary>The almanac's words and the plain rules behind the panel, kept apart so they can be tested.</summary>
    public static class AlmanacText
    {
        public const string ButtonLabel = "Almanac";
        public const string TowersHeader = "Towers";
        public const string EnemiesHeader = "Enemies";
        public const string HazardsHeader = "Hazards";
        public const string PowerUpsHeader = "Power-ups";
        public const string BossTag = "BOSS";
        public const string PreviousPage = "< Back";
        public const string NextPage = "Next >";
        public const string PageFormat = "Page {0} of {1}";

        private const string BossColor = "#E8655A";
        private const string StatsColor = "#C8C8C8";

        /// <summary>The button and window show only while a run is being played and not paused, like the rest of the HUD.</summary>
        public static bool Shows(RunOutcome outcome, bool paused)
        {
            return outcome == RunOutcome.Playing && !paused;
        }

        public static string TowerStats(int cost)
        {
            return string.Format(CultureInfo.InvariantCulture, "Cost {0} Honeydew", cost);
        }

        public static string EnemyStats(double health, int damage, float speed)
        {
            return string.Format(CultureInfo.InvariantCulture, "Health {0:0.#} / Damage {1} / Speed {2:0.0#}", health, damage, speed);
        }

        /// <summary>
        /// One entry as TMP rich text: the name (and a boss tag), the numbers, what it does, and the
        /// personality in italics. Empty parts are left out.
        /// </summary>
        public static string EntryText(string name, bool isBoss, string stats, string description, string personality)
        {
            var text = new StringBuilder();
            text.Append("<b>").Append(name).Append("</b>");
            if (isBoss)
            {
                text.Append("  <color=").Append(BossColor).Append("><b>").Append(BossTag).Append("</b></color>");
            }

            if (!string.IsNullOrWhiteSpace(stats))
            {
                text.Append("\n<size=85%><color=").Append(StatsColor).Append('>').Append(stats).Append("</color></size>");
            }

            if (!string.IsNullOrWhiteSpace(description))
            {
                text.Append('\n').Append(description.Trim());
            }

            if (!string.IsNullOrWhiteSpace(personality))
            {
                text.Append("\n\n<i>").Append(personality.Trim()).Append("</i>");
            }

            return text.ToString();
        }
    }
}
