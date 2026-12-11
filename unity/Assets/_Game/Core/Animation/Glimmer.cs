using HoldTheHill.Core.Settings;
using UnityEngine;

namespace HoldTheHill.Core.Animation
{
    /// <summary>
    /// The one slow highlight every "look here" effect shares: a soft swell that takes <see cref="Period"/>
    /// seconds, eased at both ends, never an on/off blink. The kit's borders, the World Map's next wedge, the
    /// tutorial ring and the HUD's small markers all read <see cref="Wave()"/>, so they move together and one
    /// number slows or calms them all. With Reduce Motion on it holds still at full strength.
    /// </summary>
    /// <remarks>
    /// Play-test 1 (2026-12-10): the borders flashed (frames swapped every 0.16 s, pulses at 1 to 1.6 a second).
    /// Unscaled time: menus and a paused battle keep the glimmer.
    /// </remarks>
    public static class Glimmer
    {
        /// <summary>Seconds for one swell, dim to full and back.</summary>
        public const float Period = 2.8f;

        /// <summary>How far a glimmering picture dims at the low point of the swell, as a share of its brightness.</summary>
        public const float Dip = 0.12f;

        /// <summary>Tests set this to force stillness or motion; null follows the Reduce Motion setting.</summary>
        public static bool? ForcedStill;

        /// <summary>True while everything holds still (Reduce Motion).</summary>
        public static bool Still => ForcedStill ?? GameSettingsBridge.ReducedMotion;

        /// <summary>The swell at <paramref name="seconds"/>: 1 at the start of each period, 0 half way, eased (a cosine).</summary>
        public static float WaveAt(float seconds)
        {
            return 0.5f + 0.5f * Mathf.Cos(seconds * (2f * Mathf.PI / Period));
        }

        /// <summary>The swell now, 0 to 1; 1 (full strength) while <see cref="Still"/>.</summary>
        public static float Wave()
        {
            return Still ? 1f : WaveAt(Time.unscaledTime);
        }

        /// <summary>The brightness of a glimmering picture for a swell value: 1 at full, 1 - <see cref="Dip"/> at the low point.</summary>
        public static float Brightness(float wave)
        {
            return 1f - Dip * (1f - Mathf.Clamp01(wave));
        }
    }
}
