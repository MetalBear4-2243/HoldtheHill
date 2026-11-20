using HoldTheHill.Core.Settings;
using Nilly.GameUiKit;
using Nilly.GameUiKit.UGui;
using UnityEngine;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// Links the Home scene's kit UI to the settings in Bootstrap, which a serialized reference cannot reach:
    /// gives the Settings screen and the screen host the Bootstrap <see cref="SettingsHost"/>, and keeps the
    /// saved UI size on the Home canvas scaler, at load and after every change.
    /// </summary>
    /// <remarks>
    /// Pressing Play in Home runs Home before Bootstrap has loaded, so <see cref="GameSettingsBridge.Current"/>
    /// can still be null here. Until it appears this looks again each frame (a null check, no allocation).
    /// </remarks>
    public class NestSettingsLink : MonoBehaviour
    {
        [SerializeField] private UiScreenHost _screenHost;
        [SerializeField] private SettingsScreen _settingsScreen;
        [SerializeField] private UiPixelCanvasScaler _scaler;

        private SettingsModel _model;

        /// <summary>True once the Bootstrap settings are linked.</summary>
        public bool IsLinked => _model != null;

        private void Start()
        {
            TryLink();
        }

        private void OnEnable()
        {
            // Back from being disabled: link again (Start runs only once).
            TryLink();
        }

        private void Update()
        {
            if (_model == null)
            {
                TryLink();
            }
        }

        private void OnDisable()
        {
            if (_model != null)
            {
                _model.Changed -= ApplyUiSize;
                _model = null;
            }
        }

        private void TryLink()
        {
            if (_model != null)
            {
                return;
            }

            GameSettingsBridge bridge = GameSettingsBridge.Current;
            if (bridge == null || bridge.Host == null)
            {
                return;
            }

            SettingsHost host = bridge.Host;
            if (_settingsScreen != null)
            {
                _settingsScreen.Host = host;
            }
            if (_screenHost != null)
            {
                _screenHost.Settings = host;
            }

            _model = host.Model;
            _model.Changed += ApplyUiSize;
            ApplyUiSize();
        }

        private void ApplyUiSize()
        {
            if (_scaler != null && _model != null)
            {
                _scaler.ScaleOffset = _model.UiScaleOffset;
            }
        }
    }
}
