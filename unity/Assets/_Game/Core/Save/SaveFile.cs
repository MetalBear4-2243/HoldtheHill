using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace HoldTheHill.Core.Save
{
    /// <summary>
    /// Reads and writes one save file as JSON so that a bad file never costs the player their progress:
    /// <list type="bullet">
    /// <item>Writes go to a temporary file, flushed to disk, that then replaces the old one; the old one is kept as <c>.bak</c>.</item>
    /// <item>A missing file starts fresh, unless a backup (or a whole temporary file left by a save that was cut short) can be recovered.</item>
    /// <item>An unreadable file (empty, cut short, not JSON, unreadable version) is moved aside as
    /// <c>save.corrupt-&lt;time&gt;.json</c>, never overwritten, and the backup is loaded instead. With no usable backup, play starts fresh.</item>
    /// <item>A file from a newer build is not used and never overwritten: play goes on read-only.</item>
    /// </list>
    /// </summary>
    public class SaveFile
    {
        /// <summary>Where the data in memory came from on the last <see cref="Load"/>.</summary>
        public enum Source
        {
            /// <summary>Nothing usable on disk: fresh data.</summary>
            New,
            /// <summary>The save file itself.</summary>
            File,
            /// <summary>A whole temporary file left by a save that was cut short.</summary>
            Temp,
            /// <summary>The backup kept by the save before last.</summary>
            Backup,
        }

        private enum Parsed { Ok, Corrupt, Newer }

        private readonly string _path;

        /// <param name="path">Full path of the save file, e.g. persistentDataPath/save.json.</param>
        public SaveFile(string path)
        {
            _path = path;
            Data = SaveData.CreateNew();
        }

        /// <summary>Where the file lives.</summary>
        public string Path => _path;

        /// <summary>The data in memory. Change it, then call <see cref="Save"/>.</summary>
        public SaveData Data { get; private set; }

        /// <summary>
        /// True when the file on disk came from a newer build, or could not be read or moved aside:
        /// <see cref="Save"/> does nothing, so playing this build can't wipe what is there.
        /// </summary>
        public bool ReadOnly { get; private set; }

        /// <summary>Where the data in memory came from on the last <see cref="Load"/>.</summary>
        public Source LoadedFrom { get; private set; }

        /// <summary>Where the last <see cref="Load"/> moved an unreadable save file to; null when it found none.</summary>
        public string CorruptPath { get; private set; }

        /// <summary>Where the previous good file is kept after each save.</summary>
        public string BackupPath => _path + ".bak";

        /// <summary>Where a save is written before it replaces the file.</summary>
        public string TempPath => _path + ".tmp";

        /// <summary>Reads the file. Never throws: every failure falls back to the backup or fresh data and logs why.</summary>
        public void Load()
        {
            ReadOnly = false;
            Data = SaveData.CreateNew();
            LoadedFrom = Source.New;
            CorruptPath = null;

            bool hadFile = File.Exists(_path);
            if (hadFile)
            {
                if (!TryRead(_path, out string json))
                {
                    // Can't even read it (locked, no permission): don't overwrite what we couldn't see.
                    ReadOnly = true;
                    return;
                }

                switch (Parse(json, out SaveData loaded))
                {
                    case Parsed.Ok:
                        Data = loaded;
                        LoadedFrom = Source.File;
                        return;
                    case Parsed.Newer:
                        ReadOnly = true;
                        Debug.LogWarning($"Save file {_path} is version {loaded.version}, newer than this build reads ({SaveMigrations.CurrentVersion}). Playing without saving so it isn't overwritten.");
                        return;
                }

                if (!SetAsideCorrupt())
                {
                    ReadOnly = true;
                    return;
                }
            }

            if (TryRecover(TempPath, Source.Temp, hadFile) || TryRecover(BackupPath, Source.Backup, hadFile))
            {
                return;
            }

            if (hadFile)
            {
                Debug.LogWarning($"Save file {_path} had no usable backup; starting fresh.");
            }
        }

        /// <summary>Writes <see cref="Data"/> to disk. Returns false if it was not written.</summary>
        public bool Save()
        {
            if (ReadOnly)
            {
                return false;
            }

            try
            {
                string folder = System.IO.Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                WriteFlushed(TempPath, JsonUtility.ToJson(Data, prettyPrint: true));
                if (File.Exists(_path))
                {
                    ReplaceWithTemp();
                }
                else
                {
                    File.Move(TempPath, _path);
                }

                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Save file {_path} could not be written: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// Throws away all progress, on disk too (the dev console's reset; the old file is kept as the
        /// backup). The fresh save counts the old campaign.json as already imported, so a reset campaign
        /// does not come back from it. A read-only file (a newer build's, or one that could not be read)
        /// is never overwritten: nothing changes and it returns false.
        /// </summary>
        public bool ResetToNew()
        {
            if (ReadOnly)
            {
                Debug.LogWarning($"Save file {_path} is read-only this session (from a newer build, or unreadable), so it was not reset.");
                return false;
            }

            Data = SaveData.CreateNew();
            Data.campaignImported = true;
            return Save();
        }

        /// <summary>
        /// Keeps <paramref name="text"/> beside the save as <c>save.&lt;label&gt;.corrupt-&lt;time&gt;.json</c>, for a part of the
        /// save that could not be understood (e.g. the campaign) before it is replaced. Never overwrites an
        /// earlier one. Returns the path written, or null if it could not be written.
        /// </summary>
        public string SetAsideText(string label, string text)
        {
            try
            {
                string target = UniqueCorruptPath(string.IsNullOrEmpty(label) ? "" : "." + label);
                File.WriteAllText(target, text ?? "");
                Debug.LogWarning($"Part of save file {_path} could not be understood. It is kept at {target}.");
                return target;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Part of save file {_path} could not be understood or kept aside: {e.Message}");
                return null;
            }
        }

        // ---- Reading ----

        private bool TryRead(string path, out string json)
        {
            try
            {
                json = File.ReadAllText(path);
                return true;
            }
            catch (Exception e)
            {
                json = null;
                Debug.LogWarning($"Save file {path} could not be read, so progress won't be saved this session: {e.Message}");
                return false;
            }
        }

        private bool TryRecover(string path, Source source, bool hadFile)
        {
            if (!File.Exists(path))
            {
                return false;
            }

            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch (Exception)
            {
                return false;
            }

            switch (Parse(json, out SaveData loaded))
            {
                case Parsed.Ok:
                    Data = loaded;
                    LoadedFrom = source;
                    Debug.LogWarning($"Save file {_path} was {(hadFile ? "unreadable" : "missing")}; progress recovered from {path}.");
                    return true;
                case Parsed.Newer:
                    // A newer build's backup: use nothing, overwrite nothing.
                    ReadOnly = true;
                    Debug.LogWarning($"Save file {_path} was {(hadFile ? "unreadable" : "missing")} and its backup {path} is from a newer build. Playing without saving.");
                    return true;
                default:
                    return false;
            }
        }

        // The top-level "version" key and its raw value. Nested keys are inside campaignJson's escaped
        // text (\"Version\"), so they never match.
        private static readonly Regex VersionKey = new Regex("\"version\"\\s*:\\s*([^,}\\s]*)", RegexOptions.CultureInvariant);

        private static Parsed Parse(string json, out SaveData data)
        {
            data = null;
            if (!IsWholeObject(json))
            {
                return Parsed.Corrupt;
            }

            // A version that is there but not a whole number (a hand edit, a wrong type) can't be
            // upgraded safely: JsonUtility would read it as 0, and upgrading from 0 pays old amber a
            // second time. A number in quotes is fine: JsonUtility reads "5" as 5.
            int? written = null;
            Match version = VersionKey.Match(json);
            if (version.Success)
            {
                if (!int.TryParse(version.Groups[1].Value.Trim('"'), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number))
                {
                    return Parsed.Corrupt;
                }

                written = number;
            }

            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception)
            {
                data = null;
            }

            if (data == null || data.version < 0 || (written.HasValue && written.Value != data.version))
            {
                return Parsed.Corrupt;
            }

            return SaveMigrations.Upgrade(data) ? Parsed.Ok : Parsed.Newer;
        }

        /// <summary>
        /// True when <paramref name="json"/> is one JSON object, every bracket closed and nothing after it:
        /// catches a file cut short at any point (JsonUtility alone may read what came before the cut).
        /// </summary>
        public static bool IsWholeObject(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            int depth = 0;
            bool inString = false;
            bool escaped = false;
            bool started = false;
            bool closed = false;
            foreach (char c in json)
            {
                if (closed)
                {
                    if (!char.IsWhiteSpace(c))
                    {
                        return false;
                    }

                    continue;
                }

                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (c == '\\')
                    {
                        escaped = true;
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }

                    continue;
                }

                if (!started)
                {
                    if (char.IsWhiteSpace(c))
                    {
                        continue;
                    }

                    if (c != '{')
                    {
                        return false;
                    }

                    started = true;
                    depth = 1;
                    continue;
                }

                switch (c)
                {
                    case '"':
                        inString = true;
                        break;
                    case '{':
                    case '[':
                        depth++;
                        break;
                    case '}':
                    case ']':
                        depth--;
                        if (depth < 0)
                        {
                            return false;
                        }

                        closed = depth == 0;
                        break;
                    case '\0':
                        return false;
                }
            }

            return closed;
        }

        // ---- Writing ----

        // Flushed to the disk itself, not only the OS cache, so a power cut after the swap can't leave
        // a file of zeros where the save was.
        private static void WriteFlushed(string path, string text)
        {
            byte[] bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
            }
        }

        private void ReplaceWithTemp()
        {
            try
            {
                File.Replace(TempPath, _path, BackupPath);
            }
            catch (Exception e) when (e is IOException || e is PlatformNotSupportedException)
            {
                // Some file systems can't swap in one step: keep the old file as the backup, then copy
                // the new one over it. If this is cut short, Load recovers from the temp file or backup.
                if (File.Exists(_path))
                {
                    File.Copy(_path, BackupPath, overwrite: true);
                }

                File.Copy(TempPath, _path, overwrite: true);
                File.Delete(TempPath);
            }
        }

        private bool SetAsideCorrupt()
        {
            try
            {
                string target = UniqueCorruptPath("");
                File.Move(_path, target);
                CorruptPath = target;
                Debug.LogWarning($"Save file {_path} could not be understood. It is kept at {target}.");
                return true;
            }
            catch (Exception e)
            {
                // Keep the bad file where it is rather than overwrite it.
                Debug.LogWarning($"Save file {_path} could not be understood or moved aside ({e.Message}). Playing without saving.");
                return false;
            }
        }

        // save.corrupt-20261208-110512.json, then -2, -3 ... so an earlier one is never overwritten.
        private string UniqueCorruptPath(string label)
        {
            string folder = System.IO.Path.GetDirectoryName(_path) ?? "";
            string name = System.IO.Path.GetFileNameWithoutExtension(_path) + label + ".corrupt-"
                + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string candidate = System.IO.Path.Combine(folder, name + ".json");
            for (int n = 2; File.Exists(candidate); n++)
            {
                candidate = System.IO.Path.Combine(folder, name + "-" + n + ".json");
            }

            return candidate;
        }
    }
}
