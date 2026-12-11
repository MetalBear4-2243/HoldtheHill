using System.IO;
using HoldTheHill.Core.Save;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Persistence for <see cref="CampaignState"/>. The campaign lives in the game's one save file
    /// (<see cref="SaveData.campaignJson"/>, save version 4; the campaign carries its own version inside): <see cref="LoadCurrent"/>,
    /// <see cref="SaveCurrent"/> and <see cref="ClearCurrent"/> are what the game uses. Before version 4 it
    /// was its own file, campaign.json; the first load copies that in once. The path-based
    /// <see cref="Load"/> and <see cref="Save"/> read and write that old file format (the import and the tests).
    /// </summary>
    public static class CampaignSave
    {
        /// <summary>Where the campaign was kept before save version 4. Read once, never written by the game now.</summary>
        public static string LegacyPath => Path.Combine(SaveStore.Folder, "campaign.json");

        /// <summary>The campaign from the game's save file. Never throws.</summary>
        public static CampaignState LoadCurrent() => LoadFrom(SaveStore.File, LegacyPath);

        /// <summary>Writes the campaign into the game's save file. Returns false if it was not written.</summary>
        public static bool SaveCurrent(CampaignState s) => SaveTo(SaveStore.File, s);

        /// <summary>Forgets the campaign in the game's save file. Returns false if it was not written.</summary>
        public static bool ClearCurrent() => ClearIn(SaveStore.File);

        /// <summary>
        /// The campaign kept in <paramref name="file"/>. The first time, an old campaign.json at
        /// <paramref name="legacyPath"/> that holds a started campaign is copied into the file and saved.
        /// </summary>
        public static CampaignState LoadFrom(SaveFile file, string legacyPath)
        {
            SaveData data = file.Data;
            if (!data.campaignImported)
            {
                data.campaignImported = true;
                if (string.IsNullOrEmpty(data.campaignJson) && !string.IsNullOrEmpty(legacyPath) && File.Exists(legacyPath))
                {
                    CampaignState old = Load(legacyPath);
                    if (old.HasStart)
                    {
                        data.campaignJson = JsonUtility.ToJson(old);
                    }
                }

                file.Save();
            }

            if (string.IsNullOrEmpty(data.campaignJson))
            {
                return Upgraded(new CampaignState());
            }

            try
            {
                CampaignState loaded = JsonUtility.FromJson<CampaignState>(data.campaignJson);
                if (loaded != null) return Upgraded(loaded);
            }
            catch (System.Exception)
            {
                // Kept aside below.
            }

            // Unreadable campaign text: keep a copy beside the save (once per text) before a fresh
            // campaign is shown and later saved over it.
            if (s_keptAside != data.campaignJson)
            {
                file.SetAsideText("campaign", data.campaignJson);
                s_keptAside = data.campaignJson;
            }

            return Upgraded(new CampaignState());
        }

        static string s_keptAside;

        // Every load brings the campaign to the current shape: a hex claimed before the six-fights
        // campaign counts as six wedges won (see CampaignState.Upgrade).
        private static CampaignState Upgraded(CampaignState state)
        {
            state.Upgrade();
            return state;
        }

        /// <summary>Puts the campaign into <paramref name="file"/> and saves it. Returns false if it was not written.</summary>
        public static bool SaveTo(SaveFile file, CampaignState s)
        {
            file.Data.campaignImported = true;
            file.Data.campaignJson = JsonUtility.ToJson(s);
            return file.Save();
        }

        /// <summary>Removes the campaign from <paramref name="file"/> and saves it. Returns false if it was not written.</summary>
        public static bool ClearIn(SaveFile file)
        {
            file.Data.campaignImported = true;
            file.Data.campaignJson = "";
            return file.Save();
        }

        public static CampaignState Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return Upgraded(new CampaignState());
                CampaignState state = JsonUtility.FromJson<CampaignState>(File.ReadAllText(path));
                return Upgraded(state ?? new CampaignState());
            }
            catch (System.Exception)
            {
                return Upgraded(new CampaignState());
            }
        }

        public static void Save(CampaignState s, string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            // Write a temp file first and swap it in, so a failed write never leaves a half-written save.
            string temp = path + ".tmp";
            try
            {
                File.WriteAllText(temp, JsonUtility.ToJson(s));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            catch
            {
                try
                {
                    if (File.Exists(temp)) File.Delete(temp);
                }
                catch (System.Exception)
                {
                    // Best effort: the original error below is the one that matters.
                }
                throw;
            }
        }

        public static void Delete(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
