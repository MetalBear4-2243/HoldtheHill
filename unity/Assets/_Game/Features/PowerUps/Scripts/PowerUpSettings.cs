using System;
using System.Collections.Generic;
using HoldTheHill.Core.Audio;
using UnityEngine;

namespace HoldTheHill.Features.PowerUps
{
    /// <summary>
    /// The numbers behind power-ups: how often they drop, how long a drop waits on the map, and what
    /// each one does. One asset per game; data, not code (UNITY_RULES 32).
    /// </summary>
    [CreateAssetMenu(fileName = "PowerUpSettings", menuName = "Hold the Hill/Power-up Settings")]
    public class PowerUpSettings : ScriptableObject
    {
        /// <summary>How one power-up looks: its HUD icon, its drop on the map and its use effect.</summary>
        [Serializable]
        public class Look
        {
            public PowerUpKind Kind;

            [Tooltip("64 px icon for the HUD slot and the Almanac. Art file: icon_powerup_<name>.")]
            public Sprite HudIcon;

            [Tooltip("The drop lying on the map. Art file: pickup_<name>. Falls back to the HUD icon.")]
            public Sprite PickupSprite;

            [Tooltip("Drawn on the towers, bugs or Queen when the power-up is used. Art file: fx_<name>. Falls back to the HUD icon.")]
            public Sprite FxSprite;

            [Tooltip("Optional shimmer loop for the drop (the pickup sheet's frames). Empty: the drop shows Pickup Sprite still.")]
            public Sprite[] PickupFrames = Array.Empty<Sprite>();

            [Tooltip("Optional frames for the use effect, played once for a burst and looped for a lasting effect. Empty: Fx Sprite grows and fades.")]
            public Sprite[] FxFrames = Array.Empty<Sprite>();

            [Tooltip("Seconds per frame of the effect art. 0 uses the pickup's frame time.")]
            [Min(0f)] public float FxFrameSeconds;

            [Tooltip("Seconds each pickup and effect frame shows.")]
            [Min(0.01f)] public float FrameSeconds = 0.12f;

            [Tooltip("Tint for the stand-in sprites and the use effect. White once real art is in.")]
            public Color Tint = Color.white;
        }

        [Header("Drops")]
        [Tooltip("Chance, 0 to 1, that a killed enemy leaves a power-up behind. Which one is decided by the weights.")]
        [Range(0f, 1f)] public float DropChance = 0.06f;

        [Tooltip("Seconds a drop waits on the map before it fades away.")]
        [Min(1f)] public float DropLifetime = 15f;

        [Tooltip("How likely each kind is against the others, one per kind in this order: Swarm Frenzy, Royal Gift, Royal Jelly, Sticky Flood, Acid Rain, Hard Shell. 0 never drops.")]
        public float[] Weights = { 1f, 1f, 1f, 1f, 0.8f, 0.8f };

        [Header("Swarm Frenzy")]
        [Tooltip("Seconds every tower fires faster after the slot is used.")]
        [Min(1f)] public float FrenzyDuration = 10f;

        [Tooltip("How many times faster towers fire during a frenzy. 2 halves the time between attacks.")]
        [Min(1f)] public float FrenzyFireRateFactor = 2f;

        [Header("Royal Jelly")]
        [Tooltip("Health the Queen gets back.")]
        [Min(0f)] public float JellyHeal = 20f;

        [Header("Sticky Flood")]
        [Tooltip("Speed every enemy keeps while flooded. 0.5 is half speed.")]
        [Range(0.05f, 1f)] public float FloodSlow = 0.5f;

        [Tooltip("Seconds the flood slows every enemy that was on the map when it was used.")]
        [Min(0.1f)] public float FloodDuration = 6f;

        [Header("Acid Rain")]
        [Tooltip("Damage dealt once to every enemy on the map, flyers and bosses included.")]
        [Min(0f)] public float RainDamage = 30f;

        [Header("Hard Shell")]
        [Tooltip("Seconds no tower can be stunned, made to miss or snatched.")]
        [Min(0.1f)] public float ShellDuration = 10f;

        [Header("Looks")]
        [Tooltip("One entry per power-up. A kind with no entry falls back to the two old icon fields below.")]
        public List<Look> Looks = new List<Look>();

        [Tooltip("Old field, kept as the fallback: sprite for a Swarm Frenzy drop and its HUD slot.")]
        public Sprite FrenzyIcon;

        [Tooltip("Old field, kept as the fallback: sprite for a Royal Gift drop and its HUD slot.")]
        public Sprite GiftIcon;

        public Color FrenzyColor = new Color(1f, 0.75f, 0.2f);
        public Color GiftColor = new Color(0.75f, 0.45f, 1f);

        [Header("Sounds (optional)")]
        [Tooltip("Played when a drop is collected. Leave empty for silence.")]
        public SoundEffectSO CollectSound;

        [Tooltip("Played when a power-up is used. Leave empty for silence.")]
        public SoundEffectSO UseSound;

        /// <summary>The look entry for <paramref name="kind"/>, or null.</summary>
        public Look LookFor(PowerUpKind kind)
        {
            for (int i = 0; i < Looks.Count; i++)
            {
                if (Looks[i] != null && Looks[i].Kind == kind)
                {
                    return Looks[i];
                }
            }

            return null;
        }

        /// <summary>The HUD icon for <paramref name="kind"/>.</summary>
        public Sprite IconFor(PowerUpKind kind)
        {
            Look look = LookFor(kind);
            if (look != null && look.HudIcon != null)
            {
                return look.HudIcon;
            }

            return kind == PowerUpKind.SwarmFrenzy ? FrenzyIcon : kind == PowerUpKind.RoyalGift ? GiftIcon : null;
        }

        /// <summary>The sprite of a drop of <paramref name="kind"/> lying on the map.</summary>
        public Sprite PickupFor(PowerUpKind kind)
        {
            Look look = LookFor(kind);
            return look != null && look.PickupSprite != null ? look.PickupSprite : IconFor(kind);
        }

        /// <summary>The sprite of the use effect of <paramref name="kind"/>.</summary>
        public Sprite FxFor(PowerUpKind kind)
        {
            Look look = LookFor(kind);
            return look != null && look.FxSprite != null ? look.FxSprite : IconFor(kind);
        }

        /// <summary>The colour for <paramref name="kind"/>.</summary>
        public Color ColorFor(PowerUpKind kind)
        {
            Look look = LookFor(kind);
            if (look != null)
            {
                return look.Tint;
            }

            return kind == PowerUpKind.SwarmFrenzy ? FrenzyColor : kind == PowerUpKind.RoyalGift ? GiftColor : Color.white;
        }
    }
}
