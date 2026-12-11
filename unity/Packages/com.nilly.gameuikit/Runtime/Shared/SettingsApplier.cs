using UnityEngine;

namespace Nilly.GameUiKit
{
    /// <summary>
    /// Puts the settings that belong to the player itself into effect: VSync, fullscreen and whether
    /// the game keeps running without focus. UI size and reduced motion are read by the screens;
    /// volumes and gameplay toggles are only stored (no audio and no game in version 1).
    /// </summary>
    public static class SettingsApplier
    {
        public static void Apply(SettingsModel model)
        {
            QualitySettings.vSyncCount = model.VSync ? 1 : 0;
            Application.runInBackground = !model.PauseOnFocusLoss;

            if (Screen.fullScreen != model.Fullscreen)
            {
                Screen.fullScreen = model.Fullscreen;
            }
        }
    }
}
