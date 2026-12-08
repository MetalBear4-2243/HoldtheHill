using HoldTheHill.Core.Save;
using HoldTheHill.Features.Home;
using HoldTheHill.Features.Progression;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The kingdoms and the campaign open after Boot Camp's last lesson, B4 (coordinator's call on R2 #2,
    /// 2026-12-08), and a save that opened them under the old First Dig rule keeps them.
    /// </summary>
    public class TutorialPhaseUnlockTests
    {
        [Test]
        public void FirstDig_B2_B3_Won_DoNotOpenTheKingdoms()
        {
            SaveData data = SaveData.CreateNew();
            data.RecordWin(TutorialPhase.FirstLevelId, 1f);
            data.RecordWin("B2_KnowYourAnts", 1f);
            data.RecordWin("B3_WeatherTheHill", 1f);

            Assert.IsFalse(TutorialPhase.IsComplete(data));
        }

        [Test]
        public void B4Won_OpensTheKingdoms()
        {
            SaveData data = SaveData.CreateNew();
            data.RecordWin("B4_RoyalDecree", 0.5f);

            Assert.AreEqual("B4_RoyalDecree", TutorialPhase.LastLevelId);
            Assert.IsTrue(TutorialPhase.IsComplete(data));
        }

        [Test]
        public void OldSave_FirstDigWon_WithStartersUnlocked_StaysOpen()
        {
            SaveData data = SaveData.CreateNew();
            data.RecordWin(TutorialPhase.FirstLevelId, 1f);
            data.unlockedKingdoms.Add("fire");

            Assert.IsTrue(TutorialPhase.IsComplete(data), "kingdoms opened under the First Dig rule are never taken away");
        }

        [Test]
        public void OldSave_WithAChosenKingdom_StaysOpen()
        {
            SaveData data = SaveData.CreateNew();
            data.chosenKingdom = "winter";

            Assert.IsTrue(TutorialPhase.IsComplete(data));
        }

        [Test]
        public void OnlyB4_IsTheTutorialLevel_AndFirstRunPointsAtIt()
        {
            Assert.IsTrue(TutorialPhase.IsTutorialLevel("B4_RoyalDecree"));
            Assert.IsFalse(TutorialPhase.IsTutorialLevel(TutorialPhase.FirstLevelId));
            Assert.AreEqual(TutorialPhase.LastLevelId, FirstRun.KingdomLevelId);
            Assert.AreEqual("L00_TutorialHill", FirstRun.FirstLevelId);
        }
    }
}
