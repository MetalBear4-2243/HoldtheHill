using System;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>What <see cref="MarshToadTongue.Tick"/> asks the toad to do this tick.</summary>
    public enum MarshToadTongueStep
    {
        /// <summary>Nothing new.</summary>
        None,
        /// <summary>The wait is over: pick the nearest tower in reach and mark it.</summary>
        Mark,
        /// <summary>The mark has run out: swallow the marked tower, unless it burrowed.</summary>
        Swallow
    }

    /// <summary>
    /// The Marsh Toad's tongue, as plain C# so EditMode tests can cover it. Every
    /// <see cref="Interval"/> seconds it marks a tower for <see cref="MarkSeconds"/> (the warning),
    /// then swallows it. With no tower in reach it looks again after <see cref="RetrySeconds"/>.
    /// </summary>
    public sealed class MarshToadTongue
    {
        public MarshToadTongue(float interval, float markSeconds, float retrySeconds = 1f)
        {
            Interval = Math.Max(0.1f, interval);
            MarkSeconds = Math.Max(0f, markSeconds);
            RetrySeconds = Math.Max(0.1f, retrySeconds);
            TimeLeft = Interval;
        }

        public float Interval { get; }
        public float MarkSeconds { get; }
        public float RetrySeconds { get; }

        /// <summary>True while a tower is marked and the tongue is on its way.</summary>
        public bool IsMarking { get; private set; }

        /// <summary>Seconds until the next step.</summary>
        public float TimeLeft { get; private set; }

        /// <summary>How far through the mark it is, 0 to 1; 0 when not marking.</summary>
        public float MarkProgress => IsMarking && MarkSeconds > 0f ? 1f - Math.Max(0f, TimeLeft) / MarkSeconds : 0f;

        /// <summary>Lets time pass and says what to do. After <see cref="MarshToadTongueStep.Mark"/>, call <see cref="Marked"/>.</summary>
        public MarshToadTongueStep Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return MarshToadTongueStep.None;
            }

            TimeLeft -= deltaTime;
            if (TimeLeft > 0f)
            {
                return MarshToadTongueStep.None;
            }

            if (IsMarking)
            {
                IsMarking = false;
                TimeLeft = Interval;
                return MarshToadTongueStep.Swallow;
            }

            // Until Marked() answers, it will ask again on the next tick.
            TimeLeft = 0f;
            return MarshToadTongueStep.Mark;
        }

        /// <summary>The answer to a Mark step: a tower was found (the mark starts) or not (look again soon).</summary>
        public void Marked(bool foundTower)
        {
            if (foundTower)
            {
                IsMarking = true;
                TimeLeft = MarkSeconds;
            }
            else
            {
                IsMarking = false;
                TimeLeft = RetrySeconds;
            }
        }

        /// <summary>The marked tower is gone (sold, taken by a bird): drop the mark and wait a full interval.</summary>
        public void LoseMark()
        {
            IsMarking = false;
            TimeLeft = Interval;
        }

        /// <summary>True for a tower the tongue may mark: within <paramref name="reach"/> (the edge counts) and not burrowed.</summary>
        public static bool CanMark(bool burrowed, float dx, float dy, float reach)
        {
            return !burrowed && dx * dx + dy * dy <= reach * reach;
        }

        /// <summary>True when the swallow lands: the tower is still there and did not burrow during the mark.</summary>
        public static bool SwallowLands(bool towerGone, bool burrowed)
        {
            return !towerGone && !burrowed;
        }
    }
}
