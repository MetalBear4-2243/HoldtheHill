using System;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine.UIElements;

namespace Nilly.GameUiKit
{
    /// <summary>
    /// The live settings a screen shows and edits. Keeps every value in range and says when one changes.
    /// </summary>
    /// <remarks>
    /// Two ways to listen: <see cref="Changed"/> fires once per edit (or once for a whole
    /// <see cref="Load"/> or <see cref="ResetToDefaults"/>); <see cref="propertyChanged"/> names each
    /// property, which is what UI Toolkit data binding listens to.
    /// </remarks>
    public sealed class SettingsModel : INotifyBindablePropertyChanged
    {
        private readonly SettingsData _data = new SettingsData();
        private int _loading;
        private bool _changedWhileLoading;

        /// <summary>Raised after one or more values changed.</summary>
        public event Action Changed;

        /// <summary>Raised for each property whose value changed.</summary>
        public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

        [CreateProperty]
        public float MasterVolume
        {
            get => _data.masterVolume;
            set => Set(ref _data.masterVolume, Clamp01(value), nameof(MasterVolume));
        }

        [CreateProperty]
        public float MusicVolume
        {
            get => _data.musicVolume;
            set => Set(ref _data.musicVolume, Clamp01(value), nameof(MusicVolume));
        }

        [CreateProperty]
        public float SfxVolume
        {
            get => _data.sfxVolume;
            set => Set(ref _data.sfxVolume, Clamp01(value), nameof(SfxVolume));
        }

        [CreateProperty]
        public bool Muted
        {
            get => _data.muted;
            set => Set(ref _data.muted, value, nameof(Muted));
        }

        [CreateProperty]
        public bool Fullscreen
        {
            get => _data.fullscreen;
            set => Set(ref _data.fullscreen, value, nameof(Fullscreen));
        }

        [CreateProperty]
        public bool VSync
        {
            get => _data.vsync;
            set => Set(ref _data.vsync, value, nameof(VSync));
        }

        /// <summary>The UI size: -1 smaller, 0 normal, +1 larger.</summary>
        [CreateProperty]
        public int UiScaleOffset
        {
            get => _data.uiScaleOffset;
            set => Set(ref _data.uiScaleOffset, Math.Clamp(value, -1, 1), nameof(UiScaleOffset));
        }

        [CreateProperty]
        public bool AutoStartWaves
        {
            get => _data.autoStartWaves;
            set => Set(ref _data.autoStartWaves, value, nameof(AutoStartWaves));
        }

        [CreateProperty]
        public bool ShowDamageNumbers
        {
            get => _data.showDamageNumbers;
            set => Set(ref _data.showDamageNumbers, value, nameof(ShowDamageNumbers));
        }

        [CreateProperty]
        public bool ReducedMotion
        {
            get => _data.reducedMotion;
            set => Set(ref _data.reducedMotion, value, nameof(ReducedMotion));
        }

        [CreateProperty]
        public bool PauseOnFocusLoss
        {
            get => _data.pauseOnFocusLoss;
            set => Set(ref _data.pauseOnFocusLoss, value, nameof(PauseOnFocusLoss));
        }

        /// <summary>Puts every setting back to its default.</summary>
        public void ResetToDefaults() => Load(new SettingsData());

        /// <summary>Takes every value from <paramref name="data"/>, keeping each in range.</summary>
        public void Load(SettingsData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            _loading++;
            try
            {
                MasterVolume = data.masterVolume;
                MusicVolume = data.musicVolume;
                SfxVolume = data.sfxVolume;
                Muted = data.muted;
                Fullscreen = data.fullscreen;
                VSync = data.vsync;
                UiScaleOffset = data.uiScaleOffset;
                AutoStartWaves = data.autoStartWaves;
                ShowDamageNumbers = data.showDamageNumbers;
                ReducedMotion = data.reducedMotion;
                PauseOnFocusLoss = data.pauseOnFocusLoss;
            }
            finally
            {
                _loading--;
            }

            if (_loading == 0 && _changedWhileLoading)
            {
                _changedWhileLoading = false;
                Changed?.Invoke();
            }
        }

        /// <summary>A copy of the current values, for writing to the settings file.</summary>
        public SettingsData ToData() => new SettingsData
        {
            masterVolume = _data.masterVolume,
            musicVolume = _data.musicVolume,
            sfxVolume = _data.sfxVolume,
            muted = _data.muted,
            fullscreen = _data.fullscreen,
            vsync = _data.vsync,
            uiScaleOffset = _data.uiScaleOffset,
            autoStartWaves = _data.autoStartWaves,
            showDamageNumbers = _data.showDamageNumbers,
            reducedMotion = _data.reducedMotion,
            pauseOnFocusLoss = _data.pauseOnFocusLoss,
        };

        private static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);

        private void Set<T>(ref T field, T value, string propertyName)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;

            field = value;
            propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(propertyName));

            if (_loading > 0)
            {
                _changedWhileLoading = true;
            }
            else
            {
                Changed?.Invoke();
            }
        }
    }
}
