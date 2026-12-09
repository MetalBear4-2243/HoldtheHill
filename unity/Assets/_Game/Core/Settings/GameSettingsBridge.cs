using HoldTheHill.Core.Audio;
using HoldTheHill.Core.Save;
using Nilly.GameUiKit;
using Nilly.GameUiKit.UGui;
using UnityEngine;

namespace HoldTheHill.Core.Settings
{
    /// <summary>
    /// Lives in the Bootstrap scene beside the kit's <see cref="SettingsHost"/>, and keeps the kit's Settings
    /// screen and the <see cref="AudioManager"/> showing the same volumes. Other scenes reach it through
    /// <see cref="Current"/>.
    /// </summary>
    /// <remarks>
    /// The volumes have one home: the AudioManager's PlayerPrefs (the team's audio mixer work), which it loads
    /// and applies to the mixer itself, also in a level opened directly. At start this copies them into the
    /// kit's settings, so the kit's own saved copy never overrides them. After that a change on either side
    /// (the Workshop's Settings screen, the pause menu's volume sliders) is passed to the other. Mute silences
    /// the master bus on the mixer only and is never written to the saved master volume.
    /// </remarks>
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

        /// <summary>
        /// The player's Reduce Motion setting, for any scene (nest, map, battle): false while Bootstrap's settings
        /// are not loaded yet. Read it each time it matters; it follows the Settings screen at once.
        /// </summary>
        public static bool ReducedMotion =>
            s_current != null && s_current._host != null && s_current._host.Model != null && s_current._host.Model.ReducedMotion;

        /// <summary>The settings host the Settings screen should edit.</summary>
        public SettingsHost Host => _host;

        private bool _syncing;

        // FX3 (12-08): the SettingsHost (execution order -200) has opened SettingsFile.DefaultPath by now. In an Editor
        // batch run with no tests' folder set (every PlayMode run loads Bootstrap before its tests set one) that is the
        // player's own settings.json, and the volumes copied in at Start marked it changed, so it was written back when
        // the scene went away. Such a run opens a throwaway file instead (BatchRunFolder); a Play session and the
        // player keep the real one.
        private void Awake()
        {
            if (_host != null && BatchRunFolder.Active && SettingsFile.Folder == Application.persistentDataPath)
            {
                _host.Open(System.IO.Path.Combine(BatchRunFolder.Path, SettingsFile.FileName));
            }
        }

        private void OnEnable()
        {
            s_current = this;
            if (_host != null)
            {
                _subscribedTo = _host.Model;
                _subscribedTo.Changed += Apply;
            }
            if (_audio != null)
            {
                _audio.VolumesChanged += PullFromAudio;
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
            if (_audio != null)
            {
                _audio.VolumesChanged -= PullFromAudio;
            }
        }

        // After every Awake: the AudioManager has loaded its saved volumes by now. Mute is applied once more a
        // frame later: the AudioManager's own Start writes every saved volume to the mixer (it cannot earlier), and
        // when it runs after this one it would undo Mute while the toggle still showed Muted (R2 #7).
        private System.Collections.IEnumerator Start()
        {
            PullFromAudio();
            yield return null;
            if (_host != null && _audio != null && _host.Model.Muted)
            {
                ApplyMute(_host.Model);
            }
        }

        // The AudioManager's volumes into the kit's settings (start-up, and the pause menu's sliders).
        private void PullFromAudio()
        {
            if (_host == null || _audio == null || _syncing)
            {
                return;
            }

            _syncing = true;
            try
            {
                SettingsModel model = _host.Model;
                model.MasterVolume = _audio.GetMasterVolume();
                model.MusicVolume = _audio.GetMusicVolume();
                model.SfxVolume = _audio.GetSfxVolume();
                ApplyMute(model);
            }
            finally
            {
                _syncing = false;
            }
        }

        // The kit's settings into the AudioManager, which saves them (the Settings screen changed something).
        private void Apply()
        {
            if (_host == null || _audio == null || _syncing)
            {
                return;
            }

            _syncing = true;
            try
            {
                SettingsModel model = _host.Model;
                AudioLevels levels = SettingsAudio.From(model.MasterVolume, model.MusicVolume, model.SfxVolume, false);
                if (!Mathf.Approximately(_audio.GetMasterVolume(), levels.Master)) _audio.SetMasterVolume(levels.Master);
                if (!Mathf.Approximately(_audio.GetMusicVolume(), levels.Music)) _audio.SetMusicVolume(levels.Music);
                if (!Mathf.Approximately(_audio.GetSfxVolume(), levels.Sfx)) _audio.SetSfxVolume(levels.Sfx);
                ApplyMute(model);
            }
            finally
            {
                _syncing = false;
            }
        }

        // Mute is the kit's switch: the master bus goes silent on the mixer, the saved master volume stays.
        private void ApplyMute(SettingsModel model)
        {
            _audio.SetVolume(AudioManager.MasterVolumeParam, model.Muted ? 0f : _audio.GetMasterVolume());
        }

        // Domain reload is on, but clearing keeps Play mode safe if that ever changes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_current = null;
        }
    }
}
