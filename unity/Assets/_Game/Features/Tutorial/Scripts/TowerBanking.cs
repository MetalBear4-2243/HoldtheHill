using System.Collections.Generic;
using HoldTheHill.Core.Save;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>
    /// "Wins unlock your own towers" (owner, 12-09): each Boot Camp lesson won banks one tower for the kingdom
    /// the player goes on to lead. A kingdom sells roster towers 1 and 2 from the start and one more, in roster
    /// order, for every lesson won, up to the roster's length. Read from the level records already in the save,
    /// so there is no save field for it. Plain C#.
    /// </summary>
    public static class TowerBanking
    {
        /// <summary>Roster towers every kingdom sells before any lesson is won.</summary>
        public const int StartTowers = 2;

        public const string LockedLineFormat = "Win Boot Camp lesson {0} to unlock";
        public const string LockedLinePlain = "Win Boot Camp lessons to unlock";

        /// <summary>The Boot Camp lessons, in order (level ids).</summary>
        public static readonly string[] Lessons = { BootCampPlan.B1, BootCampPlan.B2, BootCampPlan.B3, BootCampPlan.B4 };

        /// <summary>How many of a roster's towers are for sale after <paramref name="lessonsWon"/> Boot Camp wins.</summary>
        public static int OpenCount(int rosterCount, int lessonsWon)
        {
            int open = StartTowers + (lessonsWon > 0 ? lessonsWon : 0);
            return rosterCount < 0 ? 0 : open < rosterCount ? open : rosterCount;
        }

        /// <summary>True when roster tower <paramref name="slotIndex"/> (from 0) is for sale.</summary>
        public static bool IsOpen(int slotIndex, int lessonsWon)
        {
            return slotIndex < StartTowers + (lessonsWon > 0 ? lessonsWon : 0);
        }

        /// <summary>
        /// The lesson (1 to 4) whose win opens roster tower <paramref name="slotIndex"/> (from 0), given which
        /// lessons are won, in lesson order. 0 when the tower is open already or no lesson is left to open it.
        /// </summary>
        public static int LessonToWin(int slotIndex, IReadOnlyList<bool> won)
        {
            if (won == null)
            {
                return 0;
            }

            int wins = 0;
            for (int i = 0; i < won.Count; i++)
            {
                wins += won[i] ? 1 : 0;
            }

            // The count is what banks, so the tower opens with the n-th lesson still to win, whichever those are.
            int stillToWin = slotIndex - (StartTowers + wins) + 1;
            if (stillToWin <= 0)
            {
                return 0;
            }

            for (int i = 0; i < won.Count; i++)
            {
                if (!won[i] && --stillToWin == 0)
                {
                    return i + 1;
                }
            }

            return 0;
        }

        /// <summary>Which Boot Camp lessons the save has won, in lesson order.</summary>
        public static bool[] WonLessons(SaveData data)
        {
            var won = new bool[Lessons.Length];
            if (data != null)
            {
                for (int i = 0; i < Lessons.Length; i++)
                {
                    LevelRecord record = data.FindLevel(Lessons[i]);
                    won[i] = record != null && record.completed;
                }
            }

            return won;
        }

        /// <summary>How many Boot Camp lessons the save has won.</summary>
        public static int Wins(SaveData data)
        {
            int wins = 0;
            foreach (bool won in WonLessons(data))
            {
                wins += won ? 1 : 0;
            }

            return wins;
        }

        /// <summary>The locked card's hover line: "Win Boot Camp lesson 2 to unlock".</summary>
        public static string LockedLine(int lesson)
        {
            return lesson > 0 ? string.Format(LockedLineFormat, lesson) : LockedLinePlain;
        }
    }
}
