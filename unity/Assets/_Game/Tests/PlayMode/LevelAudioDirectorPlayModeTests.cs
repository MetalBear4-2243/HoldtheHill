#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using HoldTheHill.Core.Audio;
using HoldTheHill.Features.GameFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// <see cref="LevelAudioDirector"/> music tests. The director plays music through <see cref="AudioManager.Current"/>,
    /// which only the manager's Awake and OnEnable set, so these need Play mode. Moved from the EditMode
    /// LevelAudioDirectorTests, where Current stayed null and no music was ever asked for.
    /// </summary>
    public class LevelAudioDirectorPlayModeTests
    {
        private readonly AudioPlayModeTestKit _kit = new AudioPlayModeTestKit();
        private readonly List<Object> _made = new List<Object>();
        private LevelAudioDirector _director;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return _kit.SetUp();
            var directorObj = new GameObject("TestLevelAudioDirector");
            _made.Add(directorObj);
            _director = directorObj.AddComponent<LevelAudioDirector>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (Object obj in _made)
            {
                if (obj != null)
                {
                    Object.Destroy(obj);
                }
            }
            _made.Clear();
            yield return null;
            _kit.TearDown();
        }

        private AudioManager MakeAudioManager()
        {
            var audioMgrObj = new GameObject("TestAudioManager");
            _made.Add(audioMgrObj);
            var audioMgr = audioMgrObj.AddComponent<AudioManager>();
            Assert.AreSame(audioMgr, AudioManager.Current, "The test's AudioManager should be the current one.");
            return audioMgr;
        }

        // The run stays switched off: the director only reads what it binds to, and a live LevelRun would announce
        // itself (LevelRun.Started) to every director in the scene and judge its own outcome each frame.
        private LevelRun MakeRun()
        {
            var runObj = new GameObject("TestRun");
            runObj.SetActive(false);
            _made.Add(runObj);
            return runObj.AddComponent<LevelRun>();
        }

        private AudioClip MakeClip(string name)
        {
            AudioClip clip = AudioClip.Create(name, 44100, 1, 44100, false);
            _made.Add(clip);
            return clip;
        }

        [UnityTest]
        public IEnumerator BindToRun_PlaysMusic_WhenAudioManagerPresent()
        {
            AudioManager audioMgr = MakeAudioManager();
            LevelRun run = MakeRun();

            AudioClip musicClip = MakeClip("TestLevelMusic");
            _director.LevelMusic = musicClip;
            _director.MusicFadeDuration = 0f;

            _director.BindToRun(run);

            Assert.IsNotNull(audioMgr.CurrentMusicSource);
            Assert.AreSame(musicClip, audioMgr.CurrentMusicSource.clip);
            Assert.IsTrue(audioMgr.CurrentMusicSource.isPlaying);
            Assert.IsTrue(audioMgr.CurrentMusicSource.loop);

            _director.UnbindFromRun(run);

            Assert.IsFalse(audioMgr.CurrentMusicSource.isPlaying);
            yield break;
        }

        [UnityTest]
        public IEnumerator BindToRun_FallsBackToDefaultMusic_WhenLevelMusicUnset()
        {
            AudioManager audioMgr = MakeAudioManager();
            AudioClip defaultClip = MakeClip("DefaultMusic");
            audioMgr.DefaultMusic = defaultClip;

            LevelRun run = MakeRun();
            _director.LevelMusic = null;
            _director.MusicFadeDuration = 0f;

            try
            {
                _director.BindToRun(run);

                Assert.IsNotNull(audioMgr.CurrentMusicSource);
                Assert.AreSame(defaultClip, audioMgr.CurrentMusicSource.clip);
                Assert.IsTrue(audioMgr.CurrentMusicSource.isPlaying);
            }
            finally
            {
                _director.UnbindFromRun(run);
            }
            yield break;
        }
    }
}
#endif
