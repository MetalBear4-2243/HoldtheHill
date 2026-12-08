using HoldTheHill.Core.Settings;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class SettingsAudioTests
    {
        [Test]
        public void From_PassesVolumesThrough_WhenNotMuted()
        {
            AudioLevels levels = SettingsAudio.From(0.5f, 0.8f, 0.6f, false);

            Assert.AreEqual(0.5f, levels.Master, 0.0001f);
            Assert.AreEqual(0.8f, levels.Music, 0.0001f);
            Assert.AreEqual(0.6f, levels.Sfx, 0.0001f);
        }

        [Test]
        public void From_MutedZeroesOnlyMaster()
        {
            AudioLevels levels = SettingsAudio.From(0.5f, 0.8f, 0.6f, true);

            Assert.AreEqual(0f, levels.Master, 0.0001f);
            Assert.AreEqual(0.8f, levels.Music, 0.0001f);
            Assert.AreEqual(0.6f, levels.Sfx, 0.0001f);
        }

        [Test]
        public void From_ClampsToZeroOne()
        {
            AudioLevels levels = SettingsAudio.From(1.4f, -0.2f, 0.6f, false);

            Assert.AreEqual(1f, levels.Master, 0.0001f);
            Assert.AreEqual(0f, levels.Music, 0.0001f);
            Assert.AreEqual(0.6f, levels.Sfx, 0.0001f);
        }
    }
}
