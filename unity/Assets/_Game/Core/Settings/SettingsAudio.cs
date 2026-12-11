using UnityEngine;

namespace HoldTheHill.Core.Settings
{
    /// <summary>The three mixer levels the game sets, each linear 0..1.</summary>
    public readonly struct AudioLevels
    {
        public readonly float Master;
        public readonly float Music;
        public readonly float Sfx;

        public AudioLevels(float master, float music, float sfx)
        {
            Master = master;
            Music = music;
            Sfx = sfx;
        }
    }

    /// <summary>Turns the saved volumes and the mute switch into mixer levels. Plain C#, no scene needed.</summary>
    public static class SettingsAudio
    {
        /// <summary>Mute silences the master bus only; music and sfx keep their sliders. Values are clamped to 0..1.</summary>
        public static AudioLevels From(float master, float music, float sfx, bool muted)
        {
            return new AudioLevels(
                muted ? 0f : Mathf.Clamp01(master),
                Mathf.Clamp01(music),
                Mathf.Clamp01(sfx));
        }
    }
}
