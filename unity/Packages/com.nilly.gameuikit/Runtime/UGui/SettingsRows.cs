using System;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// The rows of the Settings screen, one flag each, for <see cref="SettingsScreen.HiddenRows"/>. A game that
    /// has no use for a setting hides its row; the value still loads, saves and resets.
    /// </summary>
    [Flags]
    public enum SettingsRows
    {
        None = 0,
        MasterVolume = 1,
        MusicVolume = 2,
        SfxVolume = 4,
        Mute = 8,
        Fullscreen = 16,
        VSync = 32,
        UiSize = 64,
        AutoStartWaves = 128,
        DamageNumbers = 256,
        ReducedMotion = 512,
        PauseOnFocusLoss = 1024,
    }
}
