using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Tests
{
    public class VolumeSettingsPanelTests
    {
        private const string PrefabPath = "Assets/_Game/Features/UI/Prefabs/VolumeSettingsPanel.prefab";

        [Test]
        public void VolumePercent_RoundsAndClamps()
        {
            Assert.AreEqual("0%", VolumeSettingsPanel.VolumePercent(0f));
            Assert.AreEqual("80%", VolumeSettingsPanel.VolumePercent(0.8f));
            Assert.AreEqual("33%", VolumeSettingsPanel.VolumePercent(0.333f));
            Assert.AreEqual("100%", VolumeSettingsPanel.VolumePercent(1.5f));
            Assert.AreEqual("0%", VolumeSettingsPanel.VolumePercent(-1f));
        }

        [Test]
        public void Prefab_HasEveryReference_AndZeroToOneSliders()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "Run Tools > Hold the Hill > Alpha > Add Settings Menu (Volume Sliders).");
            var panel = prefab.GetComponent<VolumeSettingsPanel>();
            Assert.IsNotNull(panel);

            var so = new SerializedObject(panel);
            foreach (string field in new[] { "_master", "_music", "_sfx", "_masterValue", "_musicValue", "_sfxValue", "_back" })
            {
                Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field + " is empty");
            }

            foreach (string field in new[] { "_master", "_music", "_sfx" })
            {
                var slider = (Slider)so.FindProperty(field).objectReferenceValue;
                Assert.AreEqual(0f, slider.minValue, field);
                Assert.AreEqual(1f, slider.maxValue, field);
                Assert.IsFalse(slider.wholeNumbers, field);
            }
        }
    }
}
