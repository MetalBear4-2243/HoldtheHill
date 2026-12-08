#if UNITY_EDITOR
using System.Collections;
using HoldTheHill.Core.Audio;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Set-up shared by the PlayMode audio tests. Removes an <see cref="AudioManager"/> that an earlier test's scene
    /// left behind (Bootstrap has one; a second manager destroys itself in Awake), and puts the player's volume prefs
    /// aside so the volumes read 1, then back afterwards (the pattern of the EditMode AudioManagerTests).
    /// </summary>
    internal sealed class AudioPlayModeTestKit
    {
        private static readonly string[] VolumePrefKeys =
        {
            AudioManager.MasterVolumePrefKey,
            AudioManager.SfxVolumePrefKey,
            AudioManager.MusicVolumePrefKey,
        };

        private readonly bool[] _hadPrefKeys = new bool[VolumePrefKeys.Length];
        private readonly float[] _savedPrefValues = new float[VolumePrefKeys.Length];

        public IEnumerator SetUp()
        {
            // First, so a leftover manager saving its own volume changes cannot write over the prefs put aside below.
            if (AudioManager.Current != null)
            {
                Object.Destroy(AudioManager.Current);
                yield return null;
            }
            Assert.IsNull(AudioManager.Current, "An AudioManager from an earlier test is still current.");

            for (int i = 0; i < VolumePrefKeys.Length; i++)
            {
                string key = VolumePrefKeys[i];
                _hadPrefKeys[i] = PlayerPrefs.HasKey(key);
                if (_hadPrefKeys[i])
                {
                    _savedPrefValues[i] = PlayerPrefs.GetFloat(key);
                    PlayerPrefs.DeleteKey(key);
                }
            }
        }

        public void TearDown()
        {
            SoundEffectSO.PlaybackHandler = null;

            for (int i = 0; i < VolumePrefKeys.Length; i++)
            {
                string key = VolumePrefKeys[i];
                if (_hadPrefKeys[i])
                {
                    PlayerPrefs.SetFloat(key, _savedPrefValues[i]);
                }
                else
                {
                    PlayerPrefs.DeleteKey(key);
                }
            }
            PlayerPrefs.Save();
        }
    }
}
#endif
