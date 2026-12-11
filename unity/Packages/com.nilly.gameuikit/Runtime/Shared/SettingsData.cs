using System;

namespace Nilly.GameUiKit
{
    /// <summary>
    /// The settings as they are written to the settings file. The values here are the defaults.
    /// </summary>
    /// <remarks>
    /// Fields, not properties: JsonUtility only writes fields. Adding a field is safe (old files
    /// load with its default). Renaming or removing one needs a bump of
    /// <see cref="SettingsFile.CurrentVersion"/> and a migration step in <see cref="SettingsFile"/>.
    /// </remarks>
    [Serializable]
    public class SettingsData
    {
        // Audio
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float sfxVolume = 0.8f;
        public bool muted;

        // Display
        public bool fullscreen = true;
        public bool vsync = true;

        /// <summary>Added to the automatic whole-number UI scale: -1 smaller, +1 larger.</summary>
        public int uiScaleOffset;

        // Gameplay
        public bool autoStartWaves;
        public bool showDamageNumbers = true;

        // Accessibility
        public bool reducedMotion;
        public bool pauseOnFocusLoss = true;
    }
}
