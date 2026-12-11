using System;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The Antlion's dig, as plain C# so EditMode tests can cover it. It walks for
    /// <see cref="WalkSeconds"/>, then stops and digs for <see cref="DigSeconds"/>. While it digs its
    /// shield is down, and the dig leaves a sand pit.
    /// </summary>
    public sealed class AntlionDig
    {
        public AntlionDig(float walkSeconds, float digSeconds)
        {
            WalkSeconds = Math.Max(0.1f, walkSeconds);
            DigSeconds = Math.Max(0f, digSeconds);
            TimeLeft = WalkSeconds;
        }

        public float WalkSeconds { get; }
        public float DigSeconds { get; }

        /// <summary>True while it stands still and digs.</summary>
        public bool IsDigging { get; private set; }

        /// <summary>Seconds left of the walk or the dig.</summary>
        public float TimeLeft { get; private set; }

        /// <summary>How many digs it has started.</summary>
        public int Digs { get; private set; }

        /// <summary>Lets time pass. Returns true on the tick it starts or stops digging.</summary>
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

            IsDigging = !IsDigging;
            TimeLeft = IsDigging ? DigSeconds : WalkSeconds;
            if (IsDigging)
            {
                Digs++;
            }
            return true;
        }

        /// <summary>
        /// Knocks <paramref name="shield"/> flat and restarts its regrow wait. Called every frame of
        /// a dig (and of the Moon Queen's New Moon), so the shield stays down until the frame after.
        /// </summary>
        public static void HoldDown(EnemyShield shield)
        {
            if (shield != null)
            {
                shield.Soak(shield.Current + 1.0);
            }
        }
    }
}
