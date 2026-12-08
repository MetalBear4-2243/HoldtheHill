using System.Collections.Generic;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>
    /// Plays a list of <see cref="TutorialStep"/>s in order against <see cref="TutorialCounters"/>.
    /// Plain C# so EditMode tests can drive it. Each <see cref="Tick"/> shows the next step once
    /// its trigger holds, and ends the shown step once its done condition or its timer is met.
    /// </summary>
    public sealed class TutorialSequence
    {
        private readonly IReadOnlyList<TutorialStep> _steps;
        private readonly bool _gatesOn;

        private int _index;
        private bool _showing;
        private float _shownAt;
        private TutorialCounters _atShow;

        /// <param name="steps">The lessons, in order. Null counts as none.</param>
        /// <param name="gatesOn">False after the level has been won once: lines still show, but nothing holds the game.</param>
        public TutorialSequence(IReadOnlyList<TutorialStep> steps, bool gatesOn)
        {
            _steps = steps ?? new List<TutorialStep>();
            _gatesOn = gatesOn;
        }

        /// <summary>The step on screen, or null between steps and after the last one.</summary>
        public TutorialStep Current => _showing ? _steps[_index] : null;

        /// <summary>The index of the step on screen or waiting to show; equals the step count when all are done.</summary>
        public int Index => _index;

        /// <summary>True once every step is done.</summary>
        public bool Finished => _index >= _steps.Count;

        /// <summary>True while the shown step should hold the game still.</summary>
        public bool Holding => _showing && _gatesOn && _steps[_index] != null && _steps[_index].Gate;

        /// <summary>
        /// Moves the sequence on. Returns true when the shown step changed (a step showed or ended),
        /// so the caller knows to redraw. At most one step ends and one shows per call.
        /// </summary>
        /// <param name="now">Unscaled time in seconds, so held time still counts toward give-up timers.</param>
        public bool Tick(in TutorialCounters counters, float now)
        {
            bool changed = false;

            if (_showing && IsDone(_steps[_index], counters, now))
            {
                _showing = false;
                _index++;
                changed = true;
            }

            // Skip missing entries so a hole in the list can't stall the level.
            while (!Finished && _steps[_index] == null)
            {
                _index++;
            }

            if (!_showing && !Finished && HasTriggered(_steps[_index], counters))
            {
                _showing = true;
                _shownAt = now;
                _atShow = counters;
                changed = true;
            }

            return changed;
        }

        /// <summary>True when <paramref name="step"/>'s trigger holds for <paramref name="c"/>.</summary>
        public static bool HasTriggered(TutorialStep step, in TutorialCounters c)
        {
            switch (step.Trigger)
            {
                case TutorialTrigger.Immediately: return true;
                case TutorialTrigger.WaveStarted: return c.WavesStarted >= step.Wave;
                case TutorialTrigger.WaveCleared: return c.WavesCleared >= step.Wave;
                case TutorialTrigger.FirstKill: return c.Kills > 0;
                case TutorialTrigger.QueenHurt: return c.QueenHurt || (step.Wave > 0 && c.WavesCleared >= step.Wave);
                case TutorialTrigger.HoneydewAtLeast: return c.Honeydew >= step.Amount;
                case TutorialTrigger.PlacementStarted: return c.PlacementsStarted > 0;
                case TutorialTrigger.TowersBuilt: return c.TowersBuilt >= step.Amount;
                default: return false;
            }
        }

        private bool IsDone(TutorialStep step, in TutorialCounters c, float now)
        {
            bool timedOut = step.Seconds > 0f && now - _shownAt >= step.Seconds;
            switch (step.Done)
            {
                case TutorialDone.Timer: return timedOut || step.Seconds <= 0f;
                case TutorialDone.PlacementStarted: return timedOut || c.PlacementsStarted > _atShow.PlacementsStarted;
                case TutorialDone.TowerBuilt: return timedOut || c.TowersBuilt > _atShow.TowersBuilt;
                case TutorialDone.WaveSent: return timedOut || c.WavesStarted > _atShow.WavesStarted;
                case TutorialDone.TowerUpgraded: return timedOut || c.Upgrades > _atShow.Upgrades;
                case TutorialDone.TowerSold: return timedOut || c.Sells > _atShow.Sells;
                case TutorialDone.SpeedToggled: return timedOut || c.SpeedToggles > _atShow.SpeedToggles;
                default: return true;
            }
        }
    }
}
