using System.IO;
using UnityEngine;

namespace HoldTheHill.Core.Save
{
    /// <summary>
    /// The game's one save file, <c>persistentDataPath/save.json</c>, loaded the first time
    /// anything asks for it. Settings and progress code read <see cref="Data"/>, change it, and
    /// call <see cref="Save"/>. Static because the file is one per player, like PlayerPrefs; the
    /// reading and writing itself is in <see cref="SaveFile"/>, which the tests use directly.
    /// </summary>
    public static class SaveStore
    {
        public const string FileName = "save.json";

        private static SaveFile s_file;
        private static string s_testFolder;

        /// <summary>The folder the save file lives in: persistentDataPath, or the tests' own folder.</summary>
        public static string Folder => string.IsNullOrEmpty(s_testFolder) ? Application.persistentDataPath : s_testFolder;

        /// <summary>The save file, loaded on first use.</summary>
        public static SaveFile File
        {
            get
            {
                if (s_file == null)
                {
                    s_file = new SaveFile(Path.Combine(Folder, FileName));
                    s_file.Load();
                }

                return s_file;
            }
        }

        /// <summary>The data in memory.</summary>
        public static SaveData Data => File.Data;

        /// <summary>Writes the data to disk.</summary>
        public static bool Save() => File.Save();

        /// <summary>
        /// Tests only: keeps the save file in <paramref name="folder"/> instead of persistentDataPath, so a
        /// test run never reads or writes the player's real save. Null goes back to persistentDataPath.
        /// Either way the file is read again on next use.
        /// </summary>
        public static void UseFolderForTests(string folder)
        {
            s_testFolder = folder;
            s_file = null;
        }

        // Domain reload is on, but clearing keeps Play mode safe if that ever changes, and makes
        // each Play read the file again. The tests' folder is kept: the test run sets it and puts it back.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_file = null;
        }
    }
}
