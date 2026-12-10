using HoldTheHill.Core.Save;
using HoldTheHill.Features.Tutorial;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// "Wins unlock your own towers" (owner, 12-09): roster towers 1 and 2, plus one more per Boot Camp lesson
    /// won, in roster order, capped at the roster's length. Read from the save's level records.
    /// </summary>
    public class TowerBankingTests
    {
        [TestCase(6, 0, 2)]
        [TestCase(6, 1, 3)]
        [TestCase(6, 2, 4)]
        [TestCase(6, 3, 5)]
        [TestCase(6, 4, 6)]
        [TestCase(6, 9, 6)]
        [TestCase(4, 0, 2)]
        [TestCase(4, 1, 3)]
        [TestCase(4, 2, 4)]
        [TestCase(4, 4, 4, Description = "today's rosters hold four: the rule caps at the roster's length")]
        [TestCase(1, 0, 1)]
        [TestCase(0, 3, 0)]
        [TestCase(6, -2, 2)]
        public void OpenCount_IsTwoPlusOnePerWin_CappedAtTheRoster(int roster, int wins, int expected)
        {
            Assert.AreEqual(expected, TowerBanking.OpenCount(roster, wins));
        }

        [Test]
        public void IsOpen_FollowsRosterOrder()
        {
            Assert.IsTrue(TowerBanking.IsOpen(0, 0));
            Assert.IsTrue(TowerBanking.IsOpen(1, 0));
            Assert.IsFalse(TowerBanking.IsOpen(2, 0));
            Assert.IsTrue(TowerBanking.IsOpen(2, 1));
            Assert.IsFalse(TowerBanking.IsOpen(5, 3));
            Assert.IsTrue(TowerBanking.IsOpen(5, 4));
        }

        [Test]
        public void LessonToWin_WithNothingWon_IsOneLessonPerLockedTower()
        {
            bool[] none = new bool[4];
            Assert.AreEqual(0, TowerBanking.LessonToWin(0, none));
            Assert.AreEqual(0, TowerBanking.LessonToWin(1, none));
            Assert.AreEqual(1, TowerBanking.LessonToWin(2, none));
            Assert.AreEqual(2, TowerBanking.LessonToWin(3, none));
            Assert.AreEqual(3, TowerBanking.LessonToWin(4, none));
            Assert.AreEqual(4, TowerBanking.LessonToWin(5, none));
        }

        [Test]
        public void LessonToWin_SkipsLessonsAlreadyWon()
        {
            bool[] firstTwo = { true, true, false, false };
            Assert.AreEqual(0, TowerBanking.LessonToWin(3, firstTwo), "two wins open four towers");
            Assert.AreEqual(3, TowerBanking.LessonToWin(4, firstTwo));
            Assert.AreEqual(4, TowerBanking.LessonToWin(5, firstTwo));

            // Won out of order (a lesson replayed from the Map Room): the count is what banks.
            bool[] firstAndThird = { true, false, true, false };
            Assert.AreEqual(2, TowerBanking.LessonToWin(4, firstAndThird));
            Assert.AreEqual(4, TowerBanking.LessonToWin(5, firstAndThird));
        }

        [Test]
        public void LessonToWin_IsZero_WhenNoLessonIsLeftToOpenTheTower()
        {
            bool[] all = { true, true, true, true };
            Assert.AreEqual(0, TowerBanking.LessonToWin(5, all));
            Assert.AreEqual(0, TowerBanking.LessonToWin(6, all), "a seventh tower would have no lesson to bank it");
            Assert.AreEqual(0, TowerBanking.LessonToWin(6, new bool[4]));
            Assert.AreEqual(0, TowerBanking.LessonToWin(2, null));
        }

        [Test]
        public void Wins_CountsTheFourLessonsWonInTheSave_AndNothingElse()
        {
            SaveData data = SaveData.CreateNew();
            Assert.AreEqual(0, TowerBanking.Wins(data));
            Assert.AreEqual(0, TowerBanking.Wins(null));

            data.RecordWin(BootCampPlan.B1, 1f);
            data.RecordWin("L01_Meadow", 1f);
            Assert.AreEqual(1, TowerBanking.Wins(data), "the Meadow banks nothing");

            data.RecordWin(BootCampPlan.B3, 0.5f);
            Assert.AreEqual(2, TowerBanking.Wins(data));
            CollectionAssert.AreEqual(new[] { true, false, true, false }, TowerBanking.WonLessons(data));

            data.RecordWin(BootCampPlan.B2, 0.5f);
            data.RecordWin(BootCampPlan.B4, 0.5f);
            data.RecordWin(BootCampPlan.B4, 0.9f);
            Assert.AreEqual(4, TowerBanking.Wins(data), "a lesson won twice banks once");
        }

        [Test]
        public void ALevelRecordThatIsNotAWin_BanksNothing()
        {
            SaveData data = SaveData.CreateNew();
            data.levels.Add(new LevelRecord { id = BootCampPlan.B1, completed = false });
            Assert.AreEqual(0, TowerBanking.Wins(data));
        }

        [Test]
        public void TheLockedLine_NamesTheLesson()
        {
            Assert.AreEqual("Win Boot Camp lesson 2 to unlock", TowerBanking.LockedLine(2));
            Assert.AreEqual("Win Boot Camp lessons to unlock", TowerBanking.LockedLine(0));
        }

        [Test]
        public void FourWins_OpenAllSix()
        {
            SaveData data = SaveData.CreateNew();
            foreach (string lesson in TowerBanking.Lessons)
            {
                data.RecordWin(lesson, 1f);
            }

            Assert.AreEqual(6, TowerBanking.OpenCount(6, TowerBanking.Wins(data)));
        }
    }
}
