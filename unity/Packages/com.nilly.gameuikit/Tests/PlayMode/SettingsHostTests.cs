using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    public class SettingsHostTests
    {
        private string _folder;
        private string _path;
        private int _vSyncCount;
        private bool _runInBackground;

        [SetUp]
        public void MakeAnEmptyFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _path = Path.Combine(_folder, SettingsFile.FileName);
            _vSyncCount = QualitySettings.vSyncCount;
            _runInBackground = Application.runInBackground;
        }

        [TearDown]
        public void CleanUp()
        {
            foreach (SettingsHost host in Object.FindObjectsByType<SettingsHost>(FindObjectsInactive.Include))
            {
                Object.Destroy(host.gameObject);
            }

            QualitySettings.vSyncCount = _vSyncCount;
            Application.runInBackground = _runInBackground;
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        private SettingsHost NewHost()
        {
            // Inactive first, so Awake does not open the player's real settings file.
            var go = new GameObject("Settings Host");
            go.SetActive(false);
            var host = go.AddComponent<SettingsHost>();
            host.Open(_path);
            go.SetActive(true);
            return host;
        }

        [UnityTest]
        public IEnumerator AChange_ThenSave_IsThereForTheNextHost()
        {
            SettingsHost first = NewHost();
            first.Model.MusicVolume = 0.35f;
            first.Model.ReducedMotion = true;

            Assert.IsTrue(first.Save());
            Object.Destroy(first.gameObject);
            yield return null;
            SettingsHost second = NewHost();

            Assert.AreEqual(0.35f, second.Model.MusicVolume);
            Assert.IsTrue(second.Model.ReducedMotion);
        }

        [UnityTest]
        public IEnumerator Save_WithNothingChanged_WritesNothing()
        {
            SettingsHost host = NewHost();
            yield return null;

            Assert.IsFalse(host.Save());
            Assert.IsFalse(File.Exists(_path));
        }

        [UnityTest]
        public IEnumerator AChange_IsWrittenWhenTheHostIsDestroyed()
        {
            SettingsHost host = NewHost();
            host.Model.Muted = true;

            Object.Destroy(host.gameObject);
            yield return null;

            Assert.IsTrue(new SettingsFile(_path).Load().muted);
        }

        [UnityTest]
        public IEnumerator AChange_IsAppliedToThePlayerAtOnce()
        {
            SettingsHost host = NewHost();
            QualitySettings.vSyncCount = 1;
            yield return null;

            host.Model.VSync = false;

            Assert.AreEqual(0, QualitySettings.vSyncCount);
        }

        [UnityTest]
        public IEnumerator Open_AppliesTheSavedSettingsToThePlayer()
        {
            new SettingsFile(_path).Save(new SettingsData { vsync = false });
            QualitySettings.vSyncCount = 1;

            NewHost();
            yield return null;

            Assert.AreEqual(0, QualitySettings.vSyncCount);
        }
    }
}
