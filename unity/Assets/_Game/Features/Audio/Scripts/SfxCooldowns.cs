namespace HoldTheHill.Features.Audio
{
    /// <summary>
    /// The rule that keeps a sound from nagging: each sound may start again only when its cooldown
    /// has passed since it last started. One clock per sound, so a crowd of hits never blocks a
    /// hazard warning. Plain C# (the caller passes the time), so EditMode tests reach it.
    /// </summary>
    public sealed class SfxCooldowns
    {
        private readonly float[] _lastStart;

        /// <param name="count">How many sounds (indices 0 to count - 1).</param>
        public SfxCooldowns(int count)
        {
            _lastStart = new float[count < 0 ? 0 : count];
            Reset();
        }

        /// <summary>
        /// True, and the clock of <paramref name="index"/> restarts at <paramref name="now"/>, when at
        /// least <paramref name="cooldown"/> seconds have passed since it last started (or it never has).
        /// False, changing nothing, inside the window. An index out of range is never allowed.
        /// </summary>
        public bool TryStart(int index, float now, float cooldown)
        {
            if (index < 0 || index >= _lastStart.Length)
            {
                return false;
            }

            if (now - _lastStart[index] < cooldown)
            {
                return false;
            }

            _lastStart[index] = now;
            return true;
        }

        /// <summary>Forgets every start, so each sound may play at once.</summary>
        public void Reset()
        {
            for (int i = 0; i < _lastStart.Length; i++)
            {
                _lastStart[i] = float.NegativeInfinity;
            }
        }
    }
}
