using System.Collections.Generic;
using NUnit.Framework;

namespace Nilly.GameUiKit.Tests
{
    public class SettingsModelTests
    {
        [Test]
        public void ANewModel_HasTheDefaultsInTheSpec()
        {
            var model = new SettingsModel();

            Assert.AreEqual(1f, model.MasterVolume);
            Assert.AreEqual(0.8f, model.MusicVolume);
            Assert.AreEqual(0.8f, model.SfxVolume);
            Assert.IsFalse(model.Muted);
            Assert.IsTrue(model.Fullscreen);
            Assert.IsTrue(model.VSync);
            Assert.AreEqual(0, model.UiScaleOffset);
            Assert.IsFalse(model.AutoStartWaves);
            Assert.IsTrue(model.ShowDamageNumbers);
            Assert.IsFalse(model.ReducedMotion);
            Assert.IsTrue(model.PauseOnFocusLoss);
        }

        [TestCase(-0.5f, 0f)]
        [TestCase(0.35f, 0.35f)]
        [TestCase(1.5f, 1f)]
        public void AVolume_IsKeptBetweenZeroAndOne(float set, float expected)
        {
            var model = new SettingsModel { MusicVolume = set };

            Assert.AreEqual(expected, model.MusicVolume);
        }

        [TestCase(-3, -1)]
        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(2, 1)]
        public void UiScaleOffset_IsKeptBetweenMinusOneAndOne(int set, int expected)
        {
            var model = new SettingsModel { UiScaleOffset = set };

            Assert.AreEqual(expected, model.UiScaleOffset);
        }

        [Test]
        public void ChangingAValue_RaisesChangedOnce()
        {
            var model = new SettingsModel();
            int raised = 0;
            model.Changed += () => raised++;

            model.Muted = true;

            Assert.AreEqual(1, raised);
        }

        [Test]
        public void SettingTheValueItAlreadyHas_RaisesNothing()
        {
            var model = new SettingsModel();
            int raised = 0;
            model.Changed += () => raised++;
            model.propertyChanged += (_, _) => raised++;

            model.MasterVolume = 1f;
            model.Fullscreen = true;

            Assert.AreEqual(0, raised);
        }

        [Test]
        public void ChangingAValue_NamesThePropertyForBindings()
        {
            var model = new SettingsModel();
            var names = new List<string>();
            model.propertyChanged += (_, e) => names.Add(e.propertyName);

            model.ReducedMotion = true;
            model.SfxVolume = 0.25f;

            CollectionAssert.AreEqual(new[] { nameof(SettingsModel.ReducedMotion), nameof(SettingsModel.SfxVolume) }, names);
        }

        [Test]
        public void ResetToDefaults_RestoresEveryDefault_AndRaisesChangedOnce()
        {
            var model = new SettingsModel
            {
                MasterVolume = 0.1f, MusicVolume = 0.2f, SfxVolume = 0.3f, Muted = true,
                Fullscreen = false, VSync = false, UiScaleOffset = 1,
                AutoStartWaves = true, ShowDamageNumbers = false,
                ReducedMotion = true, PauseOnFocusLoss = false,
            };
            int raised = 0;
            model.Changed += () => raised++;

            model.ResetToDefaults();

            Assert.AreEqual(1, raised);
            Assert.AreEqual(1f, model.MasterVolume);
            Assert.AreEqual(0.8f, model.MusicVolume);
            Assert.AreEqual(0.8f, model.SfxVolume);
            Assert.IsFalse(model.Muted);
            Assert.IsTrue(model.Fullscreen);
            Assert.IsTrue(model.VSync);
            Assert.AreEqual(0, model.UiScaleOffset);
            Assert.IsFalse(model.AutoStartWaves);
            Assert.IsTrue(model.ShowDamageNumbers);
            Assert.IsFalse(model.ReducedMotion);
            Assert.IsTrue(model.PauseOnFocusLoss);
        }

        [Test]
        public void ResetToDefaults_NamesEachPropertyThatChanged()
        {
            var model = new SettingsModel { Muted = true, UiScaleOffset = -1 };
            var names = new List<string>();
            model.propertyChanged += (_, e) => names.Add(e.propertyName);

            model.ResetToDefaults();

            CollectionAssert.AreEquivalent(new[] { nameof(SettingsModel.Muted), nameof(SettingsModel.UiScaleOffset) }, names);
        }

        [Test]
        public void Load_TakesTheValuesFromData_KeepingThemInRange()
        {
            var model = new SettingsModel();
            var data = new SettingsData { masterVolume = 5f, sfxVolume = 0.4f, uiScaleOffset = -9, reducedMotion = true };

            model.Load(data);

            Assert.AreEqual(1f, model.MasterVolume);
            Assert.AreEqual(0.4f, model.SfxVolume);
            Assert.AreEqual(-1, model.UiScaleOffset);
            Assert.IsTrue(model.ReducedMotion);
        }

        [Test]
        public void ToData_HoldsTheCurrentValues()
        {
            var model = new SettingsModel { MusicVolume = 0.55f, VSync = false, UiScaleOffset = 1, AutoStartWaves = true };

            SettingsData data = model.ToData();

            Assert.AreEqual(0.55f, data.musicVolume);
            Assert.IsFalse(data.vsync);
            Assert.AreEqual(1, data.uiScaleOffset);
            Assert.IsTrue(data.autoStartWaves);
        }

        [Test]
        public void ToData_IsACopy_SoLaterChangesDoNotReachIt()
        {
            var model = new SettingsModel();
            SettingsData data = model.ToData();

            model.Muted = true;

            Assert.IsFalse(data.muted);
        }
    }
}
