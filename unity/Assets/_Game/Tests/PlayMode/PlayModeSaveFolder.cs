using System.IO;
using HoldTheHill.Core.Diagnostics;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.WorldMap;
using Nilly.GameUiKit;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Runs once around every PlayMode test in this assembly: the game's save file (<see cref="SaveStore"/>)
    /// lives in a temp folder for the whole run, so tests never read or write the player's real save. The
    /// settings file (<see cref="SettingsFile"/>) and the session logs (<see cref="LogFile"/>) go there too, so
    /// test runs in other worktrees never race on the player's settings.json. The return-to-map mark
    /// (<see cref="CampaignResume"/>) uses the run's own PlayerPrefs key, deleted at the end, for the same reason:
    /// the Editor's PlayerPrefs are shared by every worktree.
    /// </summary>
    [SetUpFixture]
    public class PlayModeSaveFolder
    {
        private string _folder;
        private string _resumeKey;

        [OneTimeSetUp]
        public void UseTempFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "hth-playmode-save-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            SaveStore.UseFolderForTests(_folder);
            SettingsFile.UseFolderForTests(_folder);
            LogFile.UseFolderForTests(_folder);
            _resumeKey = CampaignResume.PrefsKey + ".Test." + System.Guid.NewGuid().ToString("N");
            CampaignResume.UseKeyForTests(_resumeKey);
        }

        [OneTimeTearDown]
        public void PutBack()
        {
            SaveStore.UseFolderForTests(null);
            SettingsFile.UseFolderForTests(null);
            LogFile.UseFolderForTests(null);
            CampaignResume.UseKeyForTests(null);
            PlayerPrefs.DeleteKey(_resumeKey);
            PlayerPrefs.Save();
            try
            {
                Directory.Delete(_folder, recursive: true);
            }
            catch (System.Exception)
            {
                // A temp folder left behind is harmless.
            }
        }
    }
}
