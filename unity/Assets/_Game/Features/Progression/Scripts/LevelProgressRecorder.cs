using System;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using UnityEngine;
using UnityEngine.Events;

namespace HoldTheHill.Features.Progression
{
    /// <summary>
    /// Writes a won level into the save file: completed, and the most hill health ever left.
    /// Nothing reads it to lock levels yet. A win also moves the ant kingdoms on: the tutorial's
    /// win opens the starter kingdoms, and a first win of any other level after it grows the colony
    /// by one step (<see cref="ColonyGrowth"/>). Hooks itself up when the game starts, so no scene
    /// holds it.
    /// </summary>
    public static class LevelProgressRecorder
    {
        private static LevelRun s_run;
        private static EnemySpawner s_spawner;
        private static int s_wavesCleared;

        /// <summary>What the last finished run paid in amber (all zero before any run ends).</summary>
        public static AmberBreakdown LastPayout { get; private set; }

        /// <summary>Raised after a run's amber is added to the save, with what it paid.</summary>
        public static event Action<AmberBreakdown> PayoutRecorded;

        // After LevelRun clears its events (SubsystemRegistration), before any scene wakes up.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            s_run = null;
            s_spawner = null;
            s_wavesCleared = 0;
            LastPayout = default;
            PayoutRecorded = null;
            LevelRun.Started -= HandleRunStarted;
            LevelRun.Ended -= HandleRunEnded;
            LevelRun.Started += HandleRunStarted;
            LevelRun.Ended += HandleRunEnded;
        }

        private static void HandleRunStarted(LevelRun run)
        {
            HandleRunEnded(s_run);
            s_run = run;
            s_wavesCleared = 0;
            LastPayout = default;
            run.Finished += HandleRunFinished;
            s_spawner = run.Spawner;
            if (s_spawner != null)
            {
                s_spawner.onWaveCleared ??= new UnityEvent<int>();
                s_spawner.onWaveCleared.AddListener(HandleWaveCleared);
            }
        }

        private static void HandleWaveCleared(int wave)
        {
            s_wavesCleared++;
        }

        private static void HandleRunEnded(LevelRun run)
        {
            if (run != null && run == s_run)
            {
                run.Finished -= HandleRunFinished;
                if (s_spawner != null && s_spawner.onWaveCleared != null)
                {
                    s_spawner.onWaveCleared.RemoveListener(HandleWaveCleared);
                }

                s_spawner = null;
                s_run = null;
            }
        }

        private static void HandleRunFinished(RunOutcome outcome)
        {
            if (s_run == null || (outcome != RunOutcome.Won && outcome != RunOutcome.Lost))
            {
                return;
            }

            bool won = outcome == RunOutcome.Won;
            string levelId = SceneLoader.Current != null ? SceneLoader.Current.OpenLevelId : null;
            if (won && string.IsNullOrEmpty(levelId))
            {
                Debug.LogWarning("A level was won, but no SceneLoader knows which one, so it was not saved.");
                return;
            }

            SaveData data = SaveStore.Data;
            float hillLeft = 0f;
            if (won)
            {
                Queen queen = s_run.Queen;
                hillLeft = queen != null && queen.MaxHealth > 0 ? (float)(queen.CurrentHealth / queen.MaxHealth) : 0f;
            }

            AmberBreakdown payout = Settle(data, levelId, won, s_wavesCleared, won && LevelCatalogue.IsBossLevel(levelId),
                hillLeft, out bool firstWin, out bool changed);

            if (changed)
            {
                SaveStore.Save();
            }

            LastPayout = payout;
            PayoutRecorded?.Invoke(payout);

            if (!won)
            {
                return;
            }

            if (TutorialPhase.IsTutorialLevel(levelId))
            {
                ColonyGrowth.Refresh();
            }
            else if (firstWin)
            {
                ColonyGrowth.Grow();
            }
        }

        /// <summary>
        /// Writes a finished run into <paramref name="data"/> and returns what it paid; the caller saves.
        /// A win records the level (first-win is read before the win is recorded); every run pays amber,
        /// win or lose. A win with no level id records and pays nothing; a loss with none still pays its waves.
        /// </summary>
        /// <param name="firstWin">True when this win is the level's first.</param>
        /// <param name="changed">True when <paramref name="data"/> changed and needs saving.</param>
        public static AmberBreakdown Settle(SaveData data, string levelId, bool won, int wavesCleared, bool bossLevel,
            float hillLeft, out bool firstWin, out bool changed)
        {
            firstWin = false;
            changed = false;
            if (data == null || (won && string.IsNullOrEmpty(levelId)))
            {
                return default;
            }

            if (won)
            {
                LevelRecord before = data.FindLevel(levelId);
                firstWin = before == null || !before.completed;
                changed = data.RecordWin(levelId, hillLeft);
            }

            // Every run pays, win or lose.
            AmberBreakdown payout = AmberPayout.For(wavesCleared, won, firstWin, bossLevel);
            if (payout.Total > 0)
            {
                data.amber += payout.Total;
                changed = true;
            }

            return payout;
        }
    }
}
