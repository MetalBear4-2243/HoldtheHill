using NUnit.Framework;
using UnityEngine;

namespace Nilly.GameUiKit.Tests
{
    public class SettingsApplierTests
    {
        private int _vSyncCount;
        private bool _runInBackground;

        [SetUp]
        public void RememberThePlayerSettings()
        {
            _vSyncCount = QualitySettings.vSyncCount;
            _runInBackground = Application.runInBackground;
        }

        [TearDown]
        public void PutThePlayerSettingsBack()
        {
            QualitySettings.vSyncCount = _vSyncCount;
            Application.runInBackground = _runInBackground;
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void Apply_SetsVSyncFromTheModel(bool vsync, int expectedCount)
        {
            QualitySettings.vSyncCount = vsync ? 0 : 1;

            SettingsApplier.Apply(new SettingsModel { VSync = vsync });

            Assert.AreEqual(expectedCount, QualitySettings.vSyncCount);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void Apply_KeepsRunningInTheBackground_OnlyWhenPauseOnFocusLossIsOff(bool pauseOnFocusLoss, bool expectedRunInBackground)
        {
            Application.runInBackground = !expectedRunInBackground;

            SettingsApplier.Apply(new SettingsModel { PauseOnFocusLoss = pauseOnFocusLoss });

            Assert.AreEqual(expectedRunInBackground, Application.runInBackground);
        }
    }
}
