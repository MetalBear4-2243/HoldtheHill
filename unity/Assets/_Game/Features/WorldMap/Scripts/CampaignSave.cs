using System.IO;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>JSON persistence for <see cref="CampaignState"/>. Load never throws; Save swaps the file in whole or throws.</summary>
    public static class CampaignSave
    {
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "campaign.json");

        public static CampaignState Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return new CampaignState();
                CampaignState state = JsonUtility.FromJson<CampaignState>(File.ReadAllText(path));
                return state ?? new CampaignState();
            }
            catch (System.Exception)
            {
                return new CampaignState();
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
