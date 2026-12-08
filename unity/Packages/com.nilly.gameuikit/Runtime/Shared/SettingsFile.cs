using System;
using System.IO;
using UnityEngine;

namespace Nilly.GameUiKit
{
    /// <summary>
    /// Reads and writes one settings file.
    /// </summary>
    /// <remarks>
    /// Writes go to a temporary file that then replaces the real one, keeping the previous file as
    /// <c>.bak</c>. A crash mid-write leaves the old file intact, and a file that will not parse
    /// falls back to the backup and is kept as <c>.corrupt</c>. Carried from the earlier kit's
    /// <c>SaveStore</c>, as an object; the only static state is the folder tests may redirect the
    /// game's settings file to (<see cref="UseFolderForTests"/>).
    /// </remarks>
    public sealed class SettingsFile
    {
        public const int CurrentVersion = 1;
        public const string FileName = "settings.json";

        private static string s_testFolder;

        private readonly string _path;

        /// <summary>The folder the game's settings file lives in: persistentDataPath, or the tests' own folder.</summary>
        public static string Folder => string.IsNullOrEmpty(s_testFolder) ? Application.persistentDataPath : s_testFolder;

        /// <summary>The game's settings file: <see cref="Folder"/>/settings.json.</summary>
        public static string DefaultPath => Path.Combine(Folder, FileName);

        /// <summary>
        /// Tests only: keeps the game's settings file in <paramref name="folder"/> instead of persistentDataPath,
        /// so concurrent test runs never read or write the player's real settings. Null goes back to
        /// persistentDataPath. Hosts opened after this call use it.
        /// </summary>
        public static void UseFolderForTests(string folder) => s_testFolder = folder;

        public SettingsFile(string path)
        {
            _path = path ?? throw new ArgumentNullException(nameof(path));
        }

        public string FilePath => _path;

        /// <summary>The saved settings, or the defaults when there is no readable file. Never null.</summary>
        public SettingsData Load()
        {
            Contents contents = Read(_path) ?? Read(_path + ".bak");
            return contents?.settings ?? new SettingsData();
        }

        /// <summary>Writes the settings now. Returns false when the write failed.</summary>
        public bool Save(SettingsData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            try
            {
                string directory = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                string temp = _path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(new Contents { settings = data }, true));

                if (File.Exists(_path))
                {
                    File.Replace(temp, _path, _path + ".bak");
                }
                else
                {
                    File.Move(temp, _path);
                }

                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[SettingsFile] Could not write '{_path}': {e.Message}");
                return false;
            }
        }

        private static Contents Read(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                var contents = JsonUtility.FromJson<Contents>(File.ReadAllText(path));
                if (contents == null)
                {
                    throw new ArgumentException("file is empty");
                }

                if (contents.version > CurrentVersion)
                {
                    // Written by a newer build. Saving from this one would drop what it does not
                    // know about, so keep a copy first.
                    File.Copy(path, path + $".v{contents.version}", true);
                    Debug.LogWarning($"[SettingsFile] '{path}' is version {contents.version}, newer than this build ({CurrentVersion}). A copy was kept.");
                }

                // Version 1 is the first, so there are no migration steps yet; add
                // "if (contents.version < 2) { ... }" blocks here in order.
                return contents;
            }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[SettingsFile] '{path}' could not be read ({e.Message}). Kept as '.corrupt'.");
                try
                {
                    File.Copy(path, path + ".corrupt", true);
                }
                catch (IOException)
                {
                    // Best effort: the unreadable file is still where it was.
                }

                return null;
            }
        }

        [Serializable]
        private sealed class Contents
        {
            public int version = CurrentVersion;
            public SettingsData settings = new SettingsData();
        }
    }
}
