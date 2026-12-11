using System;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>What the Stag Beetle is doing.</summary>
    public enum StagBeetlePhase
    {
        /// <summary>Walking at its own speed, taking full damage.</summary>
        Walking,
        /// <summary>Standing still with its antlers down. The warning: the charge comes next.</summary>
        WindUp,
        /// <summary>Running the road at several times its speed, taking only a share of each hit.</summary>
        Charging,
        /// <summary>Standing still, out of breath, taking full damage. The player's opening.</summary>
        Winded
    }

    /// <summary>
    /// The Stag Beetle's charge, as plain C# so EditMode tests can cover it. It walks for
    /// <see cref="WalkSeconds"/>, winds up for <see cref="WindUpSeconds"/>, charges
    /// <see cref="ChargeDistance"/> of road, stands winded for <see cref="WindedSeconds"/>, and
    /// starts again.
    /// </summary>
    public sealed class StagBeetleCharge
    {
        public StagBeetleCharge(float walkSeconds, float windUpSeconds, float chargeDistance,
            float chargeSpeedFactor, double chargeDamageShare, float windedSeconds)
        {
            WalkSeconds = Math.Max(0.1f, walkSeconds);
            WindUpSeconds = Math.Max(0f, windUpSeconds);
            ChargeDistance = Math.Max(0f, chargeDistance);
            ChargeSpeedFactor = Math.Max(1f, chargeSpeedFactor);
            ChargeDamageShare = Math.Min(1.0, Math.Max(0.0, chargeDamageShare));
            WindedSeconds = Math.Max(0f, windedSeconds);
            Phase = StagBeetlePhase.Walking;
            TimeLeft = WalkSeconds;
        }

        public float WalkSeconds { get; }
        public float WindUpSeconds { get; }
        public float ChargeDistance { get; }
        public float ChargeSpeedFactor { get; }
        public double ChargeDamageShare { get; }
        public float WindedSeconds { get; }

        public StagBeetlePhase Phase { get; private set; }

        /// <summary>Seconds left in a timed phase (walking, wind-up, winded); zero while charging.</summary>
        public float TimeLeft { get; private set; }

        /// <summary>Road still to cover in this charge; zero outside a charge.</summary>
        public float DistanceLeft { get; private set; }

        /// <summary>What its walking speed is multiplied by right now: 0 standing, 1 walking, the charge factor charging.</summary>
        public float SpeedFactor
        {
            get
            {
                switch (Phase)
                {
                    case StagBeetlePhase.Walking: return 1f;
                    case StagBeetlePhase.Charging: return ChargeSpeedFactor;
                    default: return 0f;
                }
            }
        }

        /// <summary>The part of a hit that lands: a share while charging, all of it otherwise.</summary>
        public double Hit(double damage)
        {
            if (damage <= 0.0)
            {
                return 0.0;
            }

            return Phase == StagBeetlePhase.Charging ? damage * ChargeDamageShare : damage;
        }

        /// <summary>Lets time pass. Returns true on the tick the phase changes.</summary>
        public bool Tick(float deltaTime)
        {
            if (deltaTime <= 0f || Phase == StagBeetlePhase.Charging)
            {
                return false;
            }

            TimeLeft -= deltaTime;
            if (TimeLeft > 0f)
            {
                return false;
            }

            switch (Phase)
            {
                case StagBeetlePhase.Walking:
                    Enter(StagBeetlePhase.WindUp, WindUpSeconds);
                    break;
                case StagBeetlePhase.WindUp:
                    Phase = StagBeetlePhase.Charging;
                    TimeLeft = 0f;
                    DistanceLeft = ChargeDistance;
                    break;
                default:
                    Enter(StagBeetlePhase.Walking, WalkSeconds);
                    break;
            }
            return true;
        }

        /// <summary>Records road covered while charging. Returns true on the call that ends the charge.</summary>
        public bool Advance(float distance)
        {
            if (Phase != StagBeetlePhase.Charging || distance <= 0f)
            {
                return false;
            }

            DistanceLeft -= distance;
            if (DistanceLeft > 0f)
            {
                return false;
            }

            DistanceLeft = 0f;
            Enter(StagBeetlePhase.Winded, WindedSeconds);
            return true;
        }

        /// <summary>Ends a charge early (the road ran out, or something held it still): it is winded at once.</summary>
        public bool StopCharge()
        {
            return Advance(float.MaxValue);
        }

        /// <summary>
        /// Ends the charge when something holds the beetle still: <paramref name="speedMultiplier"/>
        /// is what its status effects leave of its speed, 0 under a stun (Trap Jaw) or a freeze. A
        /// slow does not stop it. Returns true on the call that ends the charge.
        /// </summary>
        public bool Hold(float speedMultiplier)
        {
            return Phase == StagBeetlePhase.Charging && speedMultiplier <= 0f && StopCharge();
        }

        private void Enter(StagBeetlePhase phase, float seconds)
        {
            Phase = phase;
            TimeLeft = seconds;
            DistanceLeft = 0f;
        }
    }
}
