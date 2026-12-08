using System;

namespace Nilly.GameUiKit
{
    /// <summary>
    /// A progress value that moves between 0 and 1 over a number of seconds. It is plain C# and knows no
    /// clock: the caller passes the time that passed to <see cref="Tick"/>, and passes unscaled time so UI
    /// motion plays the same while the game is paused. Reduced motion is the caller's to honour by passing
    /// <c>immediate: true</c> to <see cref="MoveTo"/>; the tween then jumps and never runs.
    /// </summary>
    /// <remarks>
    /// Screens, popups and toasts each own one and read <see cref="Eased"/> to place what they move.
    /// It allocates nothing after it is made.
    /// </remarks>
    public sealed class UiTween
    {
        private float _seconds;

        /// <summary>Where the tween is, 0 to 1, moving in a straight line.</summary>
        public float Value { get; private set; }

        /// <summary>Where it is heading, 0 or 1 (or anything between).</summary>
        public float Target { get; private set; }

        /// <summary>True while it has not yet reached its target.</summary>
        public bool Running => Value != Target;

        /// <summary><see cref="Value"/> through the kit's easing: quick at first, then settling.</summary>
        public float Eased => EaseOut(Value);

        /// <summary>
        /// Heads for <paramref name="target"/> from wherever it is now, taking <paramref name="seconds"/>
        /// for the whole 0 to 1 distance. With <paramref name="immediate"/> (Reduced motion) or no seconds
        /// it jumps there at once.
        /// </summary>
        public void MoveTo(float target, float seconds, bool immediate = false)
        {
            Target = Math.Min(1f, Math.Max(0f, target));
            _seconds = seconds;
            if (immediate || seconds <= 0f) Value = Target;
        }

        /// <summary>Moves on by <paramref name="deltaSeconds"/>; true on the call that arrives.</summary>
        public bool Tick(float deltaSeconds)
        {
            if (!Running) return false;

            float step = deltaSeconds / _seconds;
            if (Value < Target) Value = Math.Min(Target, Value + step);
            else Value = Math.Max(Target, Value - step);
            return !Running;
        }

        /// <summary>Cubic ease-out of a 0 to 1 value; outside that range it is clamped.</summary>
        public static float EaseOut(float t)
        {
            t = Math.Min(1f, Math.Max(0f, t));
            float rest = 1f - t;
            return 1f - rest * rest * rest;
        }
    }
}
