using System;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>The Moon Queen's two phases.</summary>
    public enum MoonPhase
    {
        /// <summary>Shield up, walking, and the bugs near her move faster.</summary>
        FullMoon,
        /// <summary>Shield gone, standing still, calling Moon Ants. The player's opening.</summary>
        NewMoon
    }

    /// <summary>
    /// The Moon Queen's clock, as plain C# so EditMode tests can cover it: Full Moon for
    /// <see cref="FullSeconds"/>, New Moon for <see cref="NewSeconds"/>, and round again.
    /// </summary>
    public sealed class MoonPhaseCycle
    {
        public MoonPhaseCycle(float fullSeconds, float newSeconds)
        {
            FullSeconds = Math.Max(0.1f, fullSeconds);
            NewSeconds = Math.Max(0.1f, newSeconds);
            Phase = MoonPhase.FullMoon;
            TimeLeft = FullSeconds;
        }

        public float FullSeconds { get; }
        public float NewSeconds { get; }

        public MoonPhase Phase { get; private set; }

        /// <summary>Seconds left of this phase.</summary>
        public float TimeLeft { get; private set; }

        /// <summary>How many New Moons have begun.</summary>
        public int NewMoons { get; private set; }

        /// <summary>How far through this phase she is, 0 to 1: her crown fills and empties with it.</summary>
        public float Progress
        {
            get
            {
                float length = Phase == MoonPhase.FullMoon ? FullSeconds : NewSeconds;
                float done = 1f - TimeLeft / length;
                return done < 0f ? 0f : done > 1f ? 1f : done;
            }
        }

        /// <summary>Lets time pass. Returns true on the tick the phase changes.</summary>
        public bool Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return false;
            }

            TimeLeft -= deltaTime;
            if (TimeLeft > 0f)
            {
                return false;
            }

            if (Phase == MoonPhase.FullMoon)
            {
                Phase = MoonPhase.NewMoon;
                TimeLeft = NewSeconds;
                NewMoons++;
            }
            else
            {
                Phase = MoonPhase.FullMoon;
                TimeLeft = FullSeconds;
            }
            return true;
        }

        /// <summary>
        /// True for a living bug <paramref name="dx"/>, <paramref name="dy"/> from her that her Full
        /// Moon speeds up: within <paramref name="radius"/> (the edge counts), and never herself.
        /// </summary>
        public static bool Hastens(bool isHer, bool isActive, float dx, float dy, float radius)
        {
            return !isHer && isActive && dx * dx + dy * dy <= radius * radius;
        }
    }
}
