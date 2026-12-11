using HoldTheHill.Core.Settings;

namespace HoldTheHill.Features.GameFeel
{
    /// <summary>
    /// The player's Reduce Motion choice, for the battle's feel effects (Queen-hit shake and vignette,
    /// the shop card's refusal shake). A thin wrapper over <see cref="GameSettingsBridge.ReducedMotion"/>,
    /// the one reader every scene uses (nest camera, World Map hexes), plus a test override. Read only:
    /// the Settings screen owns the value and saves it. Off while Bootstrap (and so the settings) is not loaded.
    /// </summary>
    public static class MotionSetting
    {
        /// <summary>Tests set this to force an answer; null reads the saved settings.</summary>
        public static bool? Forced;

        /// <summary>True when the player asked for less motion.</summary>
        public static bool Reduced => Forced ?? GameSettingsBridge.ReducedMotion;
    }
}
