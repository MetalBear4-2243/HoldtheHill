using System;
using System.Collections.Generic;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>
    /// Plays a list of <see cref="TutorialStep"/>s against <see cref="TutorialCounters"/>.
    /// Plain C# so EditMode tests can drive it. Each <see cref="Tick"/> shows the next step once
    /// its trigger holds, and ends the shown step once its done condition or its timer is met.
    /// Ordered steps run one after another; <see cref="TutorialStep.Floating"/> ones show whenever
    /// their trigger holds and nothing else is up.
    /// </summary>
    /// <remarks>
    /// A step holds the game only the first time its lesson is ever shown. A lesson the save file
    /// already knows, one whose action was already done, and one that can't be done right now all
    /// stay up for <see cref="ReadSeconds"/> with nothing held, then move on.
    /// </remarks>
    public sealed class TutorialSequence
    {
        private readonly IReadOnlyList<TutorialStep> _steps;
        private readonly bool _gatesOn;
        private readonly Func<string, bool> _isSeen;
        private readonly bool[] _floatShown;

        // Built once, so asking each frame makes no strings.
        private readonly string[] _triggerFlags;
        private readonly string[][] _doneFlags;

        private int _index;
        private int _shown = -1;
        private float _shownAt;
        private TutorialCounters _atShow;
        private bool _doneFlagAtShow;
        private float _readUntil = -1f;
        private float _now;

        /// <summary>
        /// How long a lesson stays up to be read when its action was already done (or can't be done),
        /// or when the player has seen it before: the tip is still given, then it moves on by itself.
        /// </summary>
        public const float ReadSeconds = 4f;

        /// <param name="steps">The lessons. Null counts as none.</param>
        /// <param name="gatesOn">False: lines still show, but nothing ever holds the game.</param>
        /// <param name="isSeen">Says whether a lesson id is already in the save file. Null: none is.</param>
        public TutorialSequence(IReadOnlyList<TutorialStep> steps, bool gatesOn, Func<string, bool> isSeen = null)
        {
            _steps = steps ?? new List<TutorialStep>();
            _gatesOn = gatesOn;
            _isSeen = isSeen;
            _floatShown = new bool[_steps.Count];
            _triggerFlags = new string[_steps.Count];
            _doneFlags = new string[_steps.Count][];
            for (int i = 0; i < _steps.Count; i++)
            {
                if (_steps[i] != null)
                {
                    _triggerFlags[i] = TriggerFlag(_steps[i]);
                    _doneFlags[i] = DoneFlags(_steps[i]);
                }
            }

            SkipToOrdered();
        }

        /// <summary>Raised when a step leaves the screen, so its lesson can be remembered.</summary>
        public event Action<TutorialStep> StepEnded;

        /// <summary>The step on screen, or null between steps and after the last one.</summary>
        public TutorialStep Current => _shown >= 0 ? _steps[_shown] : null;

        /// <summary>The index of the ordered step on screen or waiting to show; equals the step count when all are done.</summary>
        public int Index => _index;

        /// <summary>True once every ordered step is done.</summary>
        public bool Finished => _index >= _steps.Count;

        /// <summary>True while the shown step should hold the game still. A step counting down to read never holds.</summary>
        public bool Holding => _shown >= 0 && !Reading && _gatesOn && _steps[_shown].Gate;

        /// <summary>True while the shown step is up only to be read, counting down <see cref="ReadSeconds"/>.</summary>
        public bool Reading => _shown >= 0 && _readUntil >= 0f;

        /// <summary>The share of the read time left, 1 to 0, as of the last tick; 0 when not reading.</summary>
        public float ReadLeft => Reading ? UnityEngine.Mathf.Clamp01((_readUntil - _now) / ReadSeconds) : 0f;

        /// <summary>
        /// Moves the sequence on. Returns true when the shown step changed (a step showed or ended),
        /// so the caller knows to redraw. At most one step ends and one shows per call.
        /// </summary>
        /// <param name="now">
        /// The lessons' clock in seconds: real time, so held time still counts toward give-up timers,
        /// stopped under the pause menu (<see cref="TutorialRunner.AdvanceLessonTime"/>).
        /// </param>
        public bool Tick(in TutorialCounters counters, float now)
        {
            bool changed = false;
            _now = now;

            // Done comes first: doing the action while the lesson is up ends it at once. A lesson
            // with nothing left to do closes even while it counts down to be read.
            bool ends = _shown >= 0 && (Reading ? now >= _readUntil || Moot(_steps[_shown], counters) : IsDone(_shown, counters, now));
            if (_shown >= 0 && !ends && !Reading && AlreadySatisfied(_shown, counters))
            {
                _readUntil = now + ReadSeconds;
                changed = true;
            }

            if (ends)
            {
                TutorialStep ended = _steps[_shown];
                if (_shown == _index)
                {
                    _index++;
                }

                _shown = -1;
                _readUntil = -1f;
                SkipToOrdered();
                changed = true;
                StepEnded?.Invoke(ended);
            }

            // An ordered step whose moment has passed must not block the ones behind it, and one
            // whose moment came with nothing to do is passed over without showing.
            while (_shown < 0 && !Finished
                   && ((_steps[_index].SkipAtWave > 0 && counters.WavesStarted >= _steps[_index].SkipAtWave && !Triggered(_index, counters))
                       || (Triggered(_index, counters) && Moot(_steps[_index], counters))))
            {
                _index++;
                SkipToOrdered();
            }

            // A name card is the only thing on screen while it is open.
            if (_shown < 0 && !counters.CardOpen)
            {
                int next = NextToShow(counters);
                if (next >= 0)
                {
                    Show(next, counters, now);
                    changed = true;
                }
            }

            return changed;
        }

        private int NextToShow(in TutorialCounters counters)
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                TutorialStep step = _steps[i];
                if (step != null && step.Floating && !_floatShown[i] && Triggered(i, counters) && !Moot(step, counters))
                {
                    return i;
                }
            }

            return !Finished && Triggered(_index, counters) ? _index : -1;
        }

        // A lesson about something that is not there to do: "come back up" with nothing burrowed
        // (the poison cloud raises burrowed towers by itself when it lands). It is passed over
        // unseen, or closed if it is already up; pressing B for it would burrow everything again.
        private static bool Moot(TutorialStep step, in TutorialCounters c)
        {
            return step.Done == TutorialDone.Unburrowed && c.TowersBurrowed == 0;
        }

        private void Show(int index, in TutorialCounters counters, float now)
        {
            TutorialStep step = _steps[index];
            _shown = index;
            _floatShown[index] = true;
            _shownAt = now;
            _atShow = counters;
            _doneFlagAtShow = DoneFlagRaised(index, counters);

            bool seen = _isSeen != null && !string.IsNullOrEmpty(step.LessonId) && _isSeen(step.LessonId);
            _readUntil = seen ? now + ReadSeconds : -1f;
        }

        // Moves the ordered index past holes and floating steps, so neither can stall the level.
        private void SkipToOrdered()
        {
            while (_index < _steps.Count && (_steps[_index] == null || _steps[_index].Floating))
            {
                _index++;
            }
        }

        /// <summary>True when <paramref name="step"/>'s trigger holds for <paramref name="c"/>.</summary>
        public static bool HasTriggered(TutorialStep step, in TutorialCounters c)
        {
            return HasTriggered(step, c, TriggerFlag(step));
        }

        private bool Triggered(int index, in TutorialCounters c)
        {
            return HasTriggered(_steps[index], c, _triggerFlags[index]);
        }

        private static bool HasTriggered(TutorialStep step, in TutorialCounters c, string flag)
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
                case TutorialTrigger.PowerUpDropped: return c.PowerUpsDropped > 0;
                default: return flag != null && c.Has(flag);
            }
        }

        /// <summary>The run flag a trigger waits for, or null when it reads a count instead.</summary>
        public static string TriggerFlag(TutorialStep step)
        {
            bool any = string.IsNullOrEmpty(step.Key);
            switch (step.Trigger)
            {
                case TutorialTrigger.HazardWarning: return any ? "hazard" : "hazard:" + step.Key;
                case TutorialTrigger.HazardEnded: return "hazard-ended:" + step.Key;
                case TutorialTrigger.EnemyFirstSeen: return any ? "enemy" : "enemy:" + step.Key;
                case TutorialTrigger.PowerUpHeld: return any ? "held" : "held:" + step.Key;
                case TutorialTrigger.BossPhase: return "boss:" + step.Key;
                case TutorialTrigger.SiegeStarted: return "siege";
                default: return null;
            }
        }

        private static string[] DoneFlags(TutorialStep step)
        {
            if (step.Done != TutorialDone.TowerBuilt || string.IsNullOrEmpty(step.DoneKey))
            {
                return null;
            }

            string[] kinds = step.DoneKey.Split('|');
            for (int i = 0; i < kinds.Length; i++)
            {
                kinds[i] = "built:" + kinds[i];
            }

            return kinds;
        }

        private bool IsDone(int index, in TutorialCounters c, float now)
        {
            TutorialStep step = _steps[index];
            bool timedOut = step.Seconds > 0f && now - _shownAt >= step.Seconds;
            switch (step.Done)
            {
                case TutorialDone.Timer: return timedOut || step.Seconds <= 0f;
                case TutorialDone.PlacementStarted: return timedOut || c.PlacementsStarted > _atShow.PlacementsStarted;
                case TutorialDone.TowerBuilt:
                    return timedOut || (string.IsNullOrEmpty(step.DoneKey)
                        ? c.TowersBuilt > _atShow.TowersBuilt
                        : !_doneFlagAtShow && DoneFlagRaised(index, c));
                case TutorialDone.WaveSent: return timedOut || c.WavesStarted > _atShow.WavesStarted;
                case TutorialDone.TowerUpgraded: return timedOut || c.Upgrades > _atShow.Upgrades;
                case TutorialDone.TowerSold: return timedOut || c.Sells > _atShow.Sells;
                case TutorialDone.SpeedToggled: return timedOut || c.SpeedToggles > _atShow.SpeedToggles;
                case TutorialDone.Burrowed: return timedOut || c.Burrows > _atShow.Burrows;
                case TutorialDone.Unburrowed: return timedOut || c.Unburrows > _atShow.Unburrows || c.TowersBurrowed == 0;
                case TutorialDone.TargetOrderChanged: return timedOut || c.OrderChanges > _atShow.OrderChanges;
                case TutorialDone.PowerUpCollected: return timedOut || c.PowerUpsCollected > _atShow.PowerUpsCollected;
                case TutorialDone.PowerUpUsed: return timedOut || c.PowerUpsUsed > _atShow.PowerUpsUsed;
                case TutorialDone.EnemySquashed: return timedOut || c.Squashes > _atShow.Squashes;
                case TutorialDone.CardClosed: return timedOut || !c.CardOpen;
                case TutorialDone.Charged: return timedOut || c.Has("charged");
                default: return true;
            }
        }

        // The player did this before the lesson showed (maybe by accident), or it can't be done
        // right now (top level, too little Honeydew while time is held, nothing to burrow). Either
        // way the lesson must not freeze the level: it lets go of the game and counts down so the
        // tip can be read.
        private bool AlreadySatisfied(int index, in TutorialCounters c)
        {
            TutorialStep step = _steps[index];
            switch (step.Done)
            {
                case TutorialDone.TowerBuilt:
                    // Only a lesson about one kind of tower: "build any tower" is how the first lesson is done.
                    if (string.IsNullOrEmpty(step.DoneKey))
                    {
                        return false;
                    }

                    return _doneFlagAtShow || (step.Tower != null && c.Honeydew < step.Tower.honeydewCost);
                // A wave already out when "send the next wave" shows: the next one may wait for this
                // one's enemies to be cleared, and they stand frozen while the lesson holds the clock.
                case TutorialDone.WaveSent: return _atShow.WavesStarted > 0;
                case TutorialDone.TowerUpgraded: return _atShow.Upgrades > 0 || c.UpgradeBlocked;
                case TutorialDone.TowerSold: return _atShow.Sells > 0;
                case TutorialDone.SpeedToggled: return _atShow.SpeedToggles > 0;
                case TutorialDone.Burrowed: return _atShow.Burrows > 0 || c.TowersStanding == 0;
                case TutorialDone.TargetOrderChanged: return _atShow.OrderChanges > 0 || !c.CanChangeOrder;
                case TutorialDone.PowerUpCollected:
                    return _atShow.PowerUpsCollected > 0 || c.DropsOnMap == 0 || (c.SlotFull && c.PowerUpsCollected == _atShow.PowerUpsCollected);
                case TutorialDone.PowerUpUsed:
                    return _atShow.PowerUpsUsed > 0 || !c.SlotFull || (step.Key == "RoyalGift" && c.AllTowersAtTop);
                case TutorialDone.EnemySquashed: return _atShow.Squashes > 0 || c.SilverfishAlive == 0;
                default: return false;
            }
        }

        // For a TowerBuilt end that names its tower: has one of the named kinds been built?
        private bool DoneFlagRaised(int index, in TutorialCounters c)
        {
            string[] flags = _doneFlags[index];
            if (flags == null)
            {
                return false;
            }

            for (int i = 0; i < flags.Length; i++)
            {
                if (c.Has(flags[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
