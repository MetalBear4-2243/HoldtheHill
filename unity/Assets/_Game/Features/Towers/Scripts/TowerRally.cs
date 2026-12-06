namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// One tower's rally from a Matabele Ant's ring: a fire-rate factor that lasts a while. Rallies
    /// do not stack: while one is on, a stronger one replaces it and any one tops up the time. Plain C#
    /// so EditMode tests reach the rule; <see cref="Tower"/> holds one.
    /// </summary>
    public class TowerRally
    {
        private float _factor = 1f;
        private float _secondsLeft;

        /// <summary>The fire-rate factor now: 1 when no rally is on, never below 1.</summary>
        public float Factor => _secondsLeft > 0f ? _factor : 1f;

        /// <summary>True while a rally is on.</summary>
        public bool Active => _secondsLeft > 0f;

        /// <summary>A ring reaches the tower: fire <paramref name="factor"/> times as fast for <paramref name="seconds"/>.</summary>
        public void Apply(float factor, float seconds)
        {
            if (factor <= 1f || seconds <= 0f)
            {
                return;
            }

            if (_secondsLeft <= 0f || factor > _factor)
            {
                _factor = factor;
            }

            if (seconds > _secondsLeft)
            {
                _secondsLeft = seconds;
            }
        }

        /// <summary>Time passes. True on the tick the rally runs out.</summary>
        public bool Tick(float deltaTime)
        {
            if (_secondsLeft <= 0f)
            {
                return false;
            }

            _secondsLeft -= deltaTime;
            if (_secondsLeft > 0f)
            {
                return false;
            }

            _secondsLeft = 0f;
            _factor = 1f;
            return true;
        }
    }
}
