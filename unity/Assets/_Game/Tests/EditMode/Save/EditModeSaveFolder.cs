using System.IO;
using HoldTheHill.Core.Save;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Runs once around every EditMode test in this assembly: the game's save file (<see cref="SaveStore"/>)
    /// lives in a temp folder for the whole run, so tests never read or write the player's real save.
    /// </summary>
    [SetUpFixture]
    public class EditModeSaveFolder
    {
        private string _folder;

        [OneTimeSetUp]
        public void UseTempFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "hth-editmode-save-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            SaveStore.UseFolderForTests(_folder);
        }

        [OneTimeTearDown]
        public void PutBack()
        {
            SaveStore.UseFolderForTests(null);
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
