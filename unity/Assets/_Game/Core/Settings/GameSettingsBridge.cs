using HoldTheHill.Core.Audio;
using Nilly.GameUiKit;
using Nilly.GameUiKit.UGui;
using UnityEngine;

namespace HoldTheHill.Core.Settings
{
    /// <summary>
    /// Lives in the Bootstrap scene beside the kit's <see cref="SettingsHost"/>. The host loads the saved
    /// settings in its Awake; this puts the volumes into the mixer at start and after every change, so a
    /// level opened directly still plays at the saved volume. Other scenes reach it through <see cref="Current"/>.
    /// </summary>
    public class GameSettingsBridge : MonoBehaviour
    {
        /// <summary>Settings rows Hold the Hill has no use for yet; the Settings screen hides them.</summary>
        public const SettingsRows HiddenRows =
            SettingsRows.AutoStartWaves | SettingsRows.DamageNumbers | SettingsRows.PauseOnFocusLoss;

        [SerializeField] private SettingsHost _host;
        [SerializeField] private AudioManager _audio;

        private static GameSettingsBridge s_current;
        private SettingsModel _subscribedTo;

        /// <summary>The bridge in the Bootstrap scene, or null before Bootstrap has loaded.</summary>
        public static GameSettingsBridge Current => s_current;

        /// <summary>The settings host the Settings screen should edit.</summary>
        public SettingsHost Host => _host;

        private void OnEnable()
        {
            s_current = this;
            if (_host != null)
            {
                _subscribedTo = _host.Model;
                _subscribedTo.Changed += Apply;
            }
        }

        private void OnDisable()
        {
            if (s_current == this)
            {
                s_current = null;
            }
            if (_subscribedTo != null)
            {
                _subscribedTo.Changed -= Apply;
                _subscribedTo = null;
            }
        }

        private void Start()
        {
            Apply();
        }

        // TODO(audio track): master, SFX and mute reach nothing until Indev has an AudioMixer wired into AudioManager.
        private void Apply()
        {
            if (_host == null || _audio == null)
            {
                return;
            }

            SettingsModel model = _host.Model;
            AudioLevels levels = SettingsAudio.From(model.MasterVolume, model.MusicVolume, model.SfxVolume, model.Muted);
            _audio.SetMasterVolume(levels.Master);
            _audio.SetMusicVolume(levels.Music);
            _audio.SetSfxVolume(levels.Sfx);
        }

        // Domain reload is on, but clearing keeps Play mode safe if that ever changes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_current = null;
        }
    }
}
