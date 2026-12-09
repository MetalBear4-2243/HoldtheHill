using System;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.WorldMap;
using UnityEngine;
using UnityEngine.Events;

namespace HoldTheHill.Features.Progression
{
    /// <summary>
    /// Writes a won level into the save file: completed, and the most hill health ever left.
    /// Nothing reads it to lock levels yet. The tutorial's win opens the starter kingdoms
    /// (<see cref="ColonyGrowth.Refresh"/>); every other kingdom is opened by the world map, not by a
    /// level win. A campaign fight on the shared battlefield scene is not a level: it only pays its
    /// amber (<see cref="SettleMapFight"/>), with "first win" meaning the first win of that wedge.
    /// Hooks itself up when the game starts, so no scene holds it.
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

            // A generated campaign fight has no level record of its own (every one plays on L10_Field).
            bool mapFight = MapBattle.Active && !MapBattle.IsTutorial;
            // A siege has no waves: its "waves cleared" are the quarters of the enemy hill broken off
            // (DESIGN 9.5), so a failed siege still pays for what it did.
            int waves = s_wavesCleared;
            if (mapFight && MapBattle.IsSiege)
            {
                Queen hill = s_run.Queen;
                waves = hill != null ? Siege.SiegeAmber.QuartersBroken(hill.CurrentHealth, hill.MaxHealth) : 0;
            }

            bool changed;
            AmberBreakdown payout = mapFight
                ? SettleMapFight(data, won, waves, won && MapBattle.IsBoss, won && MapBattle.TakeFirstWin(), out changed)
                : Settle(data, levelId, won, s_wavesCleared, won && LevelCatalogue.IsBossLevel(levelId),
                    hillLeft, out _, out changed);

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

            // Kingdoms no longer open in a random order from wins: the world map frees each one by
            // name (ColonyGrowth.Unlock). The tutorial's win still opens the starters.
            if (!mapFight && TutorialPhase.IsTutorialLevel(levelId))
            {
                ColonyGrowth.Refresh();
            }
        }

        /// <summary>
        /// Pays a campaign fight's amber into <paramref name="data"/> (DESIGN 9.5): the same rule as a
        /// level, where "first win" is the first win of that wedge and "boss" is a boss fight (so a
        /// fight won again after a Restart pays its waves only, like a replayed level). No
        /// level is recorded. The caller saves when <paramref name="changed"/> is true.
        /// </summary>
        public static AmberBreakdown SettleMapFight(SaveData data, bool won, int wavesCleared, bool bossFight,
            bool firstWin, out bool changed)
        {
            changed = false;
            if (data == null)
            {
                return default;
            }

            AmberBreakdown payout = AmberPayout.For(wavesCleared, won, won && firstWin, won && bossFight);
            if (payout.Total > 0)
            {
                data.amber += payout.Total;
                changed = true;
            }

            return payout;
        }

        /// <summary>
        /// Writes a finished run into <paramref name="data"/> and returns what it paid; the caller saves.
        /// A win records the level (first-win is read from the save before the win is recorded, so it
        /// survives a restart and an old save that already won the level is not paid the win bonuses
        /// again); every run pays amber for its waves, win or lose. A win with no level id records and
        /// pays nothing; a loss with none still pays its waves.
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
