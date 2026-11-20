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
    /// can still be null at Start. Until it appears, and whenever it changes (Bootstrap reloaded), this links
    /// again from Update: a comparison per frame, no allocation.
    /// </remarks>
    public class NestSettingsLink : MonoBehaviour
    {
        [SerializeField] private UiScreenHost _screenHost;
        [SerializeField] private SettingsScreen _settingsScreen;
        [SerializeField] private UiPixelCanvasScaler _scaler;

        private GameSettingsBridge _linkedBridge;
        private SettingsModel _model;

        /// <summary>True while linked to the Bootstrap settings.</summary>
        public bool IsLinked => _model != null;

        private void Start()
        {
            Relink();
        }

        private void Update()
        {
            // Unity's == : a destroyed bridge equals null, so a gone Bootstrap also leads to Relink.
            if (_model != null && _linkedBridge != null && _linkedBridge == GameSettingsBridge.Current)
            {
                return;
            }
            Relink();
        }

        // Disabled: stop listening. Enabled again: Update links again on the next frame.
        private void OnDisable()
        {
            Unlink();
        }

        private void Relink()
        {
            Unlink();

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

            _linkedBridge = bridge;
            _model = host.Model;
            _model.Changed += ApplyUiSize;
            ApplyUiSize();
        }

        private void Unlink()
        {
            if (_model != null)
            {
                _model.Changed -= ApplyUiSize;
                _model = null;
            }
            _linkedBridge = null;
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
