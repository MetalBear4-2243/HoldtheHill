using HoldTheHill.Core.Stats;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// How fast every tower fires right now, as one factor: 1 is normal, 2 is twice as fast.
    /// <see cref="Tower"/> divides its cooldown by it in one place; the Swarm Frenzy power-up sets
    /// it for a while. A static, like the registries, so no tower needs a reference to anything.
    /// </summary>
    public static class TowerTempo
    {
        private static float s_campaignFactor = 1f;
        private static float s_frenzyFactor = 1f;

        /// <summary>Fire-rate bonus from the world map's owned hexes for the whole battle. Never below 1.</summary>
        public static float CampaignFactor
        {
            get => s_campaignFactor;
            set
            {
                s_campaignFactor = Mathf.Max(1f, value);
                Stats.SetFactor(Stats.SourceCampaignFireRate, StatId.TowerFireRate, s_campaignFactor);
            }
        }

        /// <summary>Fire-rate bonus from the Swarm Frenzy power-up while it lasts. Never below 1.</summary>
        public static float FrenzyFactor
        {
            get => s_frenzyFactor;
            set
            {
                s_frenzyFactor = Mathf.Max(1f, value);
                Stats.SetFactor(Stats.SourceFrenzy, StatId.TowerFireRate, s_frenzyFactor);
            }
        }

        /// <summary>
        /// Multiplier on every tower's fire rate, read from the stat book: the campaign bonus, Frenzy
        /// and the skill tree together. Never below 1. The setter writes <see cref="FrenzyFactor"/>
        /// (the old single-factor callers); the campaign base is untouched.
        /// </summary>
        public static float FireRateFactor
        {
            get => Mathf.Max(1f, Stats.Get(StatId.TowerFireRate, 1f));
            set => FrenzyFactor = value;
        }

        /// <summary>
        /// The cooldown after a shot. A shot fired part-way through a frame keeps the part of the
        /// frame it was late by, so a tower fires at its stated rate at any frame rate; a tower that
        /// sat idle gets no credit for the wait (<paramref name="cooldown"/> never counts more than
        /// one frame late).
        /// </summary>
        /// <param name="cooldown">What was left of the cooldown when the shot fired: zero or below.</param>
        /// <param name="interval">Seconds between shots at normal tempo.</param>
        /// <param name="deltaTime">This frame's length.</param>
        /// <param name="fireRateFactor">The tempo; 2 halves the interval.</param>
        public static float NextCooldown(float cooldown, float interval, float deltaTime, float fireRateFactor)
        {
            float late = Mathf.Clamp(-cooldown, 0f, Mathf.Max(0f, deltaTime));
            return interval / Mathf.Max(1f, fireRateFactor) - late;
        }

        // The stat book is rebuilt on every Play (Stats.ResetStatics); the mirrors here follow it.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_campaignFactor = 1f;
            s_frenzyFactor = 1f;
        }
    }
}
