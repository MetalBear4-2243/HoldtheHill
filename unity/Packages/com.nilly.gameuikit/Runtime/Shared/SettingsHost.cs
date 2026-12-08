using System.IO;
using UnityEngine;

namespace Nilly.GameUiKit
{
    /// <summary>
    /// Owns the settings for a scene: loads them from the settings file, applies each change to the
    /// player at once, and writes the file when asked or when the game pauses or closes.
    /// Screens get it by serialized reference and edit <see cref="Model"/>.
    /// </summary>
    /// <remarks>
    /// Runs before everything else so other scripts can read saved values in their own Awake.
    /// </remarks>
    [DefaultExecutionOrder(-200)]
    [AddComponentMenu("Game UI Kit/Settings Host")]
    public class SettingsHost : MonoBehaviour
    {
        private readonly SettingsModel _model = new SettingsModel();
        private SettingsFile _file;
        private bool _listening;
        private bool _dirty;

        /// <summary>The live settings. Never null.</summary>
        public SettingsModel Model => _model;

        /// <summary>
        /// Loads the settings from <paramref name="path"/> and applies them. Awake opens the player's own
        /// file unless this was called first (tests pass a temp file).
        /// </summary>
        public void Open(string path)
        {
            if (!_listening)
            {
                _model.Changed += OnChanged;
                _listening = true;
            }

            _file = new SettingsFile(path);
            _model.Load(_file.Load());
            _dirty = false;
            SettingsApplier.Apply(_model);
        }

        /// <summary>Writes the file if anything changed since the last write. Returns true when it wrote.</summary>
        public bool Save()
        {
            if (!_dirty || _file == null) return false;
            if (!_file.Save(_model.ToData())) return false;

            _dirty = false;
            return true;
        }

        private void Awake()
        {
            if (_file == null)
            {
                Open(Path.Combine(Application.persistentDataPath, SettingsFile.FileName));
            }
        }

        private void OnChanged()
        {
            _dirty = true;
            SettingsApplier.Apply(_model);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnApplicationQuit() => Save();

        private void OnDestroy()
        {
            Save();
            if (_listening)
            {
                _model.Changed -= OnChanged;
                _listening = false;
            }
        }
    }
}
