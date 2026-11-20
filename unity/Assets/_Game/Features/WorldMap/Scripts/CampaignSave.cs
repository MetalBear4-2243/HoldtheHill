using System.IO;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>JSON persistence for <see cref="CampaignState"/>. Load never throws.</summary>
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
            File.WriteAllText(path, JsonUtility.ToJson(s));
        }

        public static void Delete(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
