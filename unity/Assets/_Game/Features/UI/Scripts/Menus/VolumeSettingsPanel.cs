using System;
using HoldTheHill.Core.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The Settings panel: Master, Music and Sound effects sliders over the <see cref="AudioManager"/>
    /// volume settings, each with its percentage, and Back. Moving a slider changes the mix at once
    /// and AudioManager saves it. The home screen opens it as a page and the pause menu opens it
    /// over the paused level; both listen to <see cref="Closed"/>.
    /// </summary>
    public class VolumeSettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider _master;
        [SerializeField] private Slider _music;
        [SerializeField] private Slider _sfx;

        [Tooltip("Shows the Master slider's value as a percentage.")]
        [SerializeField] private TMP_Text _masterValue;

        [Tooltip("Shows the Music slider's value as a percentage.")]
        [SerializeField] private TMP_Text _musicValue;

        [Tooltip("Shows the Sound effects slider's value as a percentage.")]
        [SerializeField] private TMP_Text _sfxValue;

        [SerializeField] private Button _back;

        private AudioManager _audio;

        /// <summary>Raised when Back closes the panel.</summary>
        public event Action Closed;

        /// <summary>Shows the panel and puts the keyboard focus on the first slider.</summary>
        public void Open()
        {
            gameObject.SetActive(true);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_master.gameObject);
            }
        }

        /// <summary>Hides the panel and tells whoever opened it.</summary>
        public void Close()
        {
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private void OnEnable()
        {
            _master.onValueChanged.AddListener(SetMaster);
            _music.onValueChanged.AddListener(SetMusic);
            _sfx.onValueChanged.AddListener(SetSfx);
            _back.onClick.AddListener(Close);

            // Bootstrap's AudioManager lives for the whole game; read it each time the panel opens.
            _audio = AudioManager.Current;
            if (_audio != null)
            {
                _audio.VolumesChanged += Refresh;
            }

            Refresh();
        }

        private void OnDisable()
        {
            _master.onValueChanged.RemoveListener(SetMaster);
            _music.onValueChanged.RemoveListener(SetMusic);
            _sfx.onValueChanged.RemoveListener(SetSfx);
            _back.onClick.RemoveListener(Close);

            if (_audio != null)
            {
                _audio.VolumesChanged -= Refresh;
                _audio = null;
            }
        }

        // Without an AudioManager (a scene played on its own) the sliders show full and do nothing.
        private void Refresh()
        {
            bool live = _audio != null;
            _master.interactable = live;
            _music.interactable = live;
            _sfx.interactable = live;

            Show(_master, _masterValue, live ? _audio.GetMasterVolume() : 1f);
            Show(_music, _musicValue, live ? _audio.GetMusicVolume() : 1f);
            Show(_sfx, _sfxValue, live ? _audio.GetSfxVolume() : 1f);
        }

        private void SetMaster(float value)
        {
            if (_audio != null)
            {
                _audio.SetMasterVolume(value);
            }
        }

        private void SetMusic(float value)
        {
            if (_audio != null)
            {
                _audio.SetMusicVolume(value);
            }
        }

        private void SetSfx(float value)
        {
            if (_audio != null)
            {
                _audio.SetSfxVolume(value);
            }
        }

        private static void Show(Slider slider, TMP_Text label, float value)
        {
            // Without notify, so showing the saved value doesn't write it straight back.
            slider.SetValueWithoutNotify(value);
            label.text = VolumePercent(value);
        }

        /// <summary>A 0..1 volume as the label shows it, e.g. "80%".</summary>
        public static string VolumePercent(float value)
        {
            return $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";
        }
    }
}
