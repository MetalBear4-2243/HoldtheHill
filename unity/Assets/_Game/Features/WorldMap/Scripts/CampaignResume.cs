using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Where a returning player lands after a restart: the World Map when it was the last screen and a campaign
    /// is still going (started, the Moon Queen not beaten), else the nest. The map marks itself when it opens,
    /// the nest when it shows; a battle in between keeps the map's mark, so quitting mid-fight also comes back
    /// to the map. Kept in PlayerPrefs (a convenience, not progress), so the save file is untouched.
    /// </summary>
    public static class CampaignResume
    {
        public const string PrefsKey = "HoldTheHill.LastScreen";
        private const string MapValue = "map";
        private const string NestValue = "nest";

        private static bool s_launchChecked;
        private static string s_keyForTests;

        // The PlayerPrefs key in use: the real one, or a test run's own.
        private static string Key => s_keyForTests ?? PrefsKey;

        /// <summary>
        /// Keeps the mark under another PlayerPrefs key (null: the real one), so a test run neither writes the real
        /// key nor races other worktrees' runs on it (they share the Editor's PlayerPrefs). For tests.
        /// </summary>
        public static void UseKeyForTests(string key) => s_keyForTests = string.IsNullOrEmpty(key) ? null : key;

        /// <summary>
        /// Off by default in the Editor: entering Play there is not a restart, and the shared PlayerPrefs would
        /// send every worker's Home test to the map. Tests that walk the resume switch it on.
        /// </summary>
        public static bool EnabledInEditor;

        /// <summary>The World Map opened.</summary>
        public static void MarkMap() => Mark(MapValue);

        /// <summary>The nest home showed (and did not hand over to the map).</summary>
        public static void MarkNest() => Mark(NestValue);

        /// <summary>Lets the next <see cref="TakeLaunchResume"/> answer again, as after a restart. For tests.</summary>
        public static void ForgetLaunchForTests() => s_launchChecked = false;

        /// <summary>The map was the last screen. For tests.</summary>
        public static bool LastWasMap => PlayerPrefs.GetString(Key, NestValue) == MapValue;

        /// <summary>
        /// True once per launch, on the first ask, when the player should go straight back to the map. Every
        /// later ask that session is false (going Home from the map must stay home).
        /// </summary>
        public static bool TakeLaunchResume()
        {
            if (s_launchChecked)
            {
                return false;
            }

            s_launchChecked = true;
            if ((Application.isEditor && !EnabledInEditor) || !LastWasMap)
            {
                return false;
            }

            CampaignState state = CampaignSave.LoadCurrent();
            return state != null && state.HasStart && !state.MoonQueenBeaten;
        }

        private static void Mark(string value)
        {
            if (PlayerPrefs.GetString(Key, "") == value)
            {
                return;
            }

            PlayerPrefs.SetString(Key, value);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_launchChecked = false;
            EnabledInEditor = false;
        }
    }
}
