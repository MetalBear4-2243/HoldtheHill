using UnityEngine;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// The uGUI Settings screen's content. Its hierarchy is made by the editor builder
    /// (<c>Editor\UGuiSettingsBuilder.cs</c> in this package); this script puts the settings on the controls,
    /// writes every change back at once, and saves when the screen starts to close. Opening, closing,
    /// Back and the motion belong to its <see cref="UiScreen"/> and the <see cref="UiScreenHost"/>.
    /// Carried from the earlier kit's SettingsScreen and rewritten around <see cref="SettingsModel"/>.
    /// </summary>
    [RequireComponent(typeof(UiScreen))]
    [AddComponentMenu("Game UI Kit/uGUI/Settings Screen")]
    public class SettingsScreen : MonoBehaviour
    {
        [SerializeField] private SettingsHost _host;
        [SerializeField] private UiPixelCanvasScaler _scaler;
        [SerializeField] private UiTabBar _tabs;

        [Header("Audio")]
        [SerializeField] private UiSliderField _master;
        [SerializeField] private UiSliderField _music;
        [SerializeField] private UiSliderField _sfx;
        [SerializeField] private UiToggleField _mute;

        [Header("Display")]
        [SerializeField] private UiToggleField _fullscreen;
        [SerializeField] private UiToggleField _vsync;
        [SerializeField] private UiStepper _uiSize;

        [Header("Gameplay")]
        [SerializeField] private UiToggleField _autoStart;
        [SerializeField] private UiToggleField _damageNumbers;

        [Header("Accessibility")]
        [SerializeField] private UiToggleField _reducedMotion;
        [SerializeField] private UiToggleField _pauseOnFocusLoss;

        [SerializeField] private UiButton _reset;
        [SerializeField] private UiButton _back;
        [SerializeField] private UiPopup _resetPopup;

        [Tooltip("Rows a game has no use for. They are inactive and a tab left with no rows is removed; their values still load, save and reset.")]
        [SerializeField] private SettingsRows _hiddenRows = SettingsRows.None;

        private UiScreen _screen;
        private bool _hooked;
        private Vector2[][] _slots;

        private SettingsModel Model => _host.Model;

        /// <summary>
        /// The settings this screen shows and writes. Set it from code when the <see cref="SettingsHost"/> lives
        /// in another scene, where a serialized reference cannot reach (set it before the screen first opens).
        /// Set while the screen is enabled, it moves to the new host's model and shows it at once; null while
        /// enabled is refused with an error, since the screen has nothing to show without a host.
        /// </summary>
        public SettingsHost Host
        {
            get => _host;
            set
            {
                if (_host == value) return;

                if (!isActiveAndEnabled)
                {
                    _host = value;
                    return;
                }

                if (value == null)
                {
                    Debug.LogError("SettingsScreen.Host cannot be set to null while the screen is enabled; set it before the screen opens.", this);
                    return;
                }

                if (_host != null) _host.Model.Changed -= Show;
                _host = value;
                _host.Model.Changed += Show;
                Show();
            }
        }

        /// <summary>The screen this content is on: open, close and ask it whether it is open.</summary>
        public UiScreen Screen => _screen != null ? _screen : _screen = GetComponent<UiScreen>();

        /// <summary>The rows that are not shown. Changing it takes effect at once, open or not.</summary>
        public SettingsRows HiddenRows
        {
            get => _hiddenRows;
            set
            {
                if (_hiddenRows == value) return;

                _hiddenRows = value;
                ApplyHiddenRows();
            }
        }

        /// <summary>Opens the screen on the first visible tab with focus on its first row.</summary>
        public void Open() => Open(0);

        /// <summary>
        /// Opens the screen on a tab, counted among the visible tabs, with focus on its first row. An index out
        /// of range opens the first tab.
        /// </summary>
        public void Open(int tabIndex)
        {
            ApplyHiddenRows();
            using (UiFeedback.Mute())
            {
                _tabs.SelectVisible(tabIndex);
            }

            Screen.FirstSelected = _tabs.FirstOnPage;
            Screen.Open();
        }

        // One array per tab, in the order the tabs and rows sit on the screen.
        private (SettingsRows flag, MonoBehaviour row)[][] Pages() => new[]
        {
            new (SettingsRows, MonoBehaviour)[]
            {
                (SettingsRows.MasterVolume, _master), (SettingsRows.MusicVolume, _music),
                (SettingsRows.SfxVolume, _sfx), (SettingsRows.Mute, _mute),
            },
            new (SettingsRows, MonoBehaviour)[]
            {
                (SettingsRows.Fullscreen, _fullscreen), (SettingsRows.VSync, _vsync), (SettingsRows.UiSize, _uiSize),
            },
            new (SettingsRows, MonoBehaviour)[]
            {
                (SettingsRows.AutoStartWaves, _autoStart), (SettingsRows.DamageNumbers, _damageNumbers),
            },
            new (SettingsRows, MonoBehaviour)[]
            {
                (SettingsRows.ReducedMotion, _reducedMotion), (SettingsRows.PauseOnFocusLoss, _pauseOnFocusLoss),
            },
        };

        // Hides the chosen rows, closes the gaps they leave, removes a tab with no row left, and has the
        // screen rebuild its up/down links.
        private void ApplyHiddenRows()
        {
            if (_tabs == null) return;

            var pages = Pages();
            if (_slots == null)
            {
                // The positions the builder gave, kept before anything moves.
                _slots = new Vector2[pages.Length][];
                for (int p = 0; p < pages.Length; p++)
                {
                    _slots[p] = new Vector2[pages[p].Length];
                    for (int r = 0; r < pages[p].Length; r++)
                    {
                        _slots[p][r] = ((RectTransform)pages[p][r].row.transform).anchoredPosition;
                    }
                }
            }

            for (int p = 0; p < pages.Length; p++)
            {
                int visible = 0;
                for (int r = 0; r < pages[p].Length; r++)
                {
                    (SettingsRows flag, MonoBehaviour row) = pages[p][r];
                    bool shown = (_hiddenRows & flag) == 0;
                    row.gameObject.SetActive(shown);
                    if (shown) ((RectTransform)row.transform).anchoredPosition = _slots[p][visible++];
                }

                _tabs.SetTabHidden(p, visible == 0);
            }

            Screen.InvalidateNavigation();
        }

        private void OnEnable()
        {
            Hook();
            ApplyHiddenRows();
            Model.Changed += Show;
            Screen.Closing += Save;
            Show();
        }

        private void OnDisable()
        {
            Model.Changed -= Show;
            Screen.Closing -= Save;
        }

        private void Save() => _host.Save();

        // Puts the settings on the controls. Runs when the screen opens and whenever a setting changes,
        // whoever changed it.
        private void Show()
        {
            SettingsModel m = Model;
            _master.Value = m.MasterVolume;
            _music.Value = m.MusicVolume;
            _sfx.Value = m.SfxVolume;
            _mute.IsOn = m.Muted;

            _fullscreen.IsOn = m.Fullscreen;
            _vsync.IsOn = m.VSync;
            _uiSize.Index = m.UiScaleOffset + 1;
            _scaler.ScaleOffset = m.UiScaleOffset;

            _autoStart.IsOn = m.AutoStartWaves;
            _damageNumbers.IsOn = m.ShowDamageNumbers;

            _reducedMotion.IsOn = m.ReducedMotion;
            _pauseOnFocusLoss.IsOn = m.PauseOnFocusLoss;
        }

        private void Hook()
        {
            if (_hooked) return;
            _hooked = true;

            _master.ValueChanged.AddListener(v => Model.MasterVolume = v);
            _music.ValueChanged.AddListener(v => Model.MusicVolume = v);
            _sfx.ValueChanged.AddListener(v => Model.SfxVolume = v);
            _mute.ValueChanged.AddListener(v => Model.Muted = v);

            _fullscreen.ValueChanged.AddListener(v => Model.Fullscreen = v);
            _vsync.ValueChanged.AddListener(v => Model.VSync = v);
            _uiSize.IndexChanged.AddListener(i => Model.UiScaleOffset = i - 1);

            _autoStart.ValueChanged.AddListener(v => Model.AutoStartWaves = v);
            _damageNumbers.ValueChanged.AddListener(v => Model.ShowDamageNumbers = v);

            _reducedMotion.ValueChanged.AddListener(v => Model.ReducedMotion = v);
            _pauseOnFocusLoss.ValueChanged.AddListener(v => Model.PauseOnFocusLoss = v);

            _reset.Clicked.AddListener(OnReset);
            _back.Clicked.AddListener(Screen.Back);
        }

        private void OnReset()
        {
            UiFeedback.Raise(UiCue.Press);
            _resetPopup.Show("Reset all settings to their defaults?", "Cancel", "Reset", OnResetAnswered);
        }

        private void OnResetAnswered(PopupAnswer answer)
        {
            if (answer == PopupAnswer.Confirm) Model.ResetToDefaults();
        }
    }
}
