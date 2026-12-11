using HoldTheHill.Core.Settings;
using Nilly.GameUiKit.UGui;
using UnityEngine;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// The Workshop (Settings): the music box opens the kit's Settings screen on Audio, the easel on Display and
    /// the desk lantern on Accessibility. Tabs are counted among the visible ones, and the game hides the rows it
    /// has no use for (<see cref="GameSettingsBridge.HiddenRows"/>), which removes the Gameplay tab, so the
    /// lantern's tab 2 is Accessibility.
    /// </summary>
    /// <remarks>
    /// Settings opens over the Workshop. Back closes it and the kit gives focus back to the Workshop's last
    /// focused control, which is the object that opened it (a click or Enter focuses the object first).
    /// </remarks>
    [RequireComponent(typeof(NestRoomScreen))]
    public class Workshop : MonoBehaviour
    {
        public const int AudioTab = 0;
        public const int DisplayTab = 1;
        public const int AccessibilityTab = 2;

        [SerializeField] private UiButton _musicBox;
        [SerializeField] private UiButton _easel;
        [SerializeField] private UiButton _lantern;

        [Tooltip("The kit Settings screen under the same canvas.")]
        [SerializeField] private SettingsScreen _settings;

        /// <summary>Opens Settings on Audio.</summary>
        public UiButton MusicBox => _musicBox;

        /// <summary>Opens Settings on Display.</summary>
        public UiButton Easel => _easel;

        /// <summary>Opens Settings on Accessibility.</summary>
        public UiButton Lantern => _lantern;

        private void Awake()
        {
            if (_musicBox != null) _musicBox.Clicked.AddListener(() => OpenSettings(AudioTab));
            if (_easel != null) _easel.Clicked.AddListener(() => OpenSettings(DisplayTab));
            if (_lantern != null) _lantern.Clicked.AddListener(() => OpenSettings(AccessibilityTab));
        }

        /// <summary>Opens Settings on a tab, counted among the visible tabs.</summary>
        public void OpenSettings(int visibleTab)
        {
            if (_settings == null)
            {
                Debug.LogWarning("The Workshop has no Settings screen; rerun Tools > Hold the Hill > Build Nest Home.", this);
                return;
            }
            // The SettingsHost lives in Bootstrap; NestSettingsLink sets it once Bootstrap is loaded.
            if (_settings.Host == null)
            {
                Debug.LogWarning("Settings are not linked to Bootstrap yet, so the Settings screen cannot open.", this);
                return;
            }

            _settings.HiddenRows = GameSettingsBridge.HiddenRows;
            _settings.Open(visibleTab);
        }
    }
}
