using UnityEngine;

namespace HoldTheHill.Core.Save
{
    /// <summary>
    /// Where an Editor batch run (builders, offscreen renders, test runs from the command line) keeps the game's
    /// settings file and session logs: a throwaway folder under the system temp folder, never the player's own
    /// persistentDataPath. A Play session in a windowed Editor and the player itself are unchanged.
    /// </summary>
    /// <remarks>
    /// FX3 (12-08): every PlayMode run loads Bootstrap when it enters Play mode (SceneLoader), before the tests set
    /// their own folder, so Bootstrap's SettingsHost opened the player's settings.json, the volumes copied in from
    /// the AudioManager marked it changed, and it was written back (with a new .bak) when the scene went away. The
    /// session log opened there too and rotated out the player's oldest one. Tests still point both at their own
    /// folder for the run (SettingsFile.UseFolderForTests, LogFile.UseFolderForTests).
    /// </remarks>
    public static class BatchRunFolder
    {
        /// <summary>True in an Editor started with -batchmode.</summary>
        public static bool Active => Application.isEditor && Application.isBatchMode;

        /// <summary>The throwaway folder: the same for every batch run on this computer.</summary>
        public static string Path => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hth-editor-batch-run");
    }
}
