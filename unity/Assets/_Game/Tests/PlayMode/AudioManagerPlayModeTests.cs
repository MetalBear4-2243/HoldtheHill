#if UNITY_EDITOR
using System.Collections;
using HoldTheHill.Core.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// <see cref="AudioManager"/> tests that need its Awake, OnEnable and OnDisable, which Unity calls in Play mode
    /// only. Moved from the EditMode AudioManagerTests, where Current stayed null, the playback handler was never
    /// registered (so a sound fell back to PlayClipAtPoint) and the unregister test passed without anything to undo.
    /// </summary>
    public class AudioManagerPlayModeTests
    {
        private readonly AudioPlayModeTestKit _kit = new AudioPlayModeTestKit();
        private GameObject _managerObj;
        private AudioManager _audioManager;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return _kit.SetUp();
            _managerObj = new GameObject("TestAudioManager");
            _audioManager = _managerObj.AddComponent<AudioManager>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_managerObj != null)
            {
                Object.Destroy(_managerObj);
            }
            yield return null;
            _kit.TearDown();
        }

        [UnityTest]
        public IEnumerator Awake_EstablishesCurrentInstance()
        {
            Assert.AreSame(_audioManager, AudioManager.Current);
            Assert.AreSame(_audioManager, AudioManager.Instance);
            yield break;
        }

        [UnityTest]
        public IEnumerator OnEnable_RegistersPlaybackHandler()
        {
            Assert.IsNotNull(SoundEffectSO.PlaybackHandler);
            Assert.AreSame(_audioManager, SoundEffectSO.PlaybackHandler.Target, "The handler should be this manager's.");
            yield break;
        }

        [UnityTest]
        public IEnumerator OnDisable_UnregistersPlaybackHandler()
        {
            Assert.IsNotNull(SoundEffectSO.PlaybackHandler, "OnEnable should have registered the handler.");
            _audioManager.enabled = false;
            Assert.IsNull(SoundEffectSO.PlaybackHandler);
            yield break;
        }

        [UnityTest]
        public IEnumerator PlayOneShot_SoundEffectSO_RoutesThroughPlaybackHandler()
        {
            var sfx = ScriptableObject.CreateInstance<SoundEffectSO>();
            AudioClip clip = AudioClip.Create("SfxClip", 44100, 1, 44100, false);
            sfx.Clips = new[] { clip };
            sfx.Volume = 0.9f;
            sfx.PitchRange = new Vector2(1f, 1f);
            sfx.SpatialBlend = 0.2f;

            try
            {
                sfx.Play(new Vector3(10f, 0f, 0f));

                // Verify a voice in the pool is configured with the sfx's parameters
                Assert.GreaterOrEqual(_audioManager.PoolSize, 4);
                AudioSource voice = null;
                foreach (AudioSource source in _managerObj.GetComponentsInChildren<AudioSource>())
                {
                    if (source.clip == clip)
                    {
                        voice = source;
                    }
                }
                Assert.IsNotNull(voice, "No pooled voice got the sound's clip: it did not go through the AudioManager.");
                Assert.AreEqual("SFX_VoicePool", voice.transform.parent.name);
                // No mixer, and the volume prefs are put aside (1): the sound's own volume.
                Assert.AreEqual(0.9f, voice.volume, 0.001f);
                Assert.AreEqual(1f, voice.pitch, 0.001f);
                Assert.AreEqual(0.2f, voice.spatialBlend, 0.001f);
                Assert.AreEqual(new Vector3(10f, 0f, 0f), voice.transform.position);
            }
            finally
            {
                Object.Destroy(clip);
                Object.Destroy(sfx);
            }
            yield break;
        }
    }
}
#endif
