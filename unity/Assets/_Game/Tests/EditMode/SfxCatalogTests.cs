using System;
using System.Collections.Generic;
using HoldTheHill.Features.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Checks the Beta sound pack: every moment has a row with at least one take, every imported take
    /// is in the catalog, the takes keep the pack's import settings, and Bootstrap holds the director.
    /// Fix a failure with <c>Tools &gt; Hold the Hill &gt; Audio &gt; Build Beta SFX</c>.
    /// </summary>
    public class SfxCatalogTests
    {
        private const string CatalogPath = "Assets/_Game/Features/Audio/Data/SfxCatalog.asset";
        private const string ClipFolder = "Assets/_Game/Shared/Audio/SFX/BetaBuild";
        private const string MainMixerPath = "Assets/_Game/Shared/Audio/MainMixer.mixer";
        private const string BootstrapScenePath = "Assets/_Game/Scenes/Bootstrap.unity";
        private const string BuildHint = " Run Tools > Hold the Hill > Audio > Build Beta SFX.";

        [Test]
        public void EveryEvent_HasExactlyOneRow()
        {
            SfxCatalog catalog = LoadCatalog();
            var counts = new Dictionary<SfxEvent, int>();
            foreach (SfxCue cue in catalog.Cues)
            {
                Assert.That(cue, Is.Not.Null, "The catalog has an empty row.");
                counts.TryGetValue(cue.Event, out int count);
                counts[cue.Event] = count + 1;
            }

            foreach (SfxEvent sfxEvent in (SfxEvent[])Enum.GetValues(typeof(SfxEvent)))
            {
                counts.TryGetValue(sfxEvent, out int count);
                Assert.That(count, Is.EqualTo(1), $"{sfxEvent} should have exactly one catalog row." + BuildHint);
            }
        }

        [Test]
        public void EveryRow_HasTakesNamedForItsEvent_AndSaneTuning()
        {
            SfxCatalog catalog = LoadCatalog();
            foreach (SfxCue cue in catalog.Cues)
            {
                Assert.That(cue.Clips, Is.Not.Null.And.Not.Empty, $"{cue.Event} has no takes." + BuildHint);
                foreach (AudioClip clip in cue.Clips)
                {
                    Assert.That(clip != null, Is.True, $"{cue.Event} has a missing take." + BuildHint);
                    Assert.That(clip.name.StartsWith(cue.Event.ToString(), StringComparison.Ordinal), Is.True,
                        $"{cue.Event} plays '{clip.name}', which is another sound's take.");
                }

                Assert.That(cue.Volume, Is.GreaterThan(0f).And.AtMost(1f), $"{cue.Event} volume.");
                Assert.That(cue.PitchRange.x, Is.GreaterThan(0f), $"{cue.Event} pitch range.");
                Assert.That(cue.PitchRange.x, Is.AtMost(cue.PitchRange.y), $"{cue.Event} pitch range runs backwards.");
                Assert.That(cue.Cooldown, Is.AtLeast(0f), $"{cue.Event} cooldown.");
            }
        }

        [Test]
        public void EveryImportedTake_IsInTheCatalog()
        {
            SfxCatalog catalog = LoadCatalog();
            var used = new HashSet<AudioClip>();
            foreach (SfxCue cue in catalog.Cues)
            {
                foreach (AudioClip clip in cue.Clips)
                {
                    if (clip != null)
                    {
                        used.Add(clip);
                    }
                }
            }

            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { ClipFolder });
            Assert.That(guids, Is.Not.Empty, $"Expected the Beta takes in {ClipFolder}.");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Assert.That(used.Contains(clip), Is.True, $"{path} is imported but no catalog row plays it." + BuildHint);
            }

            Assert.That(used.Count, Is.EqualTo(guids.Length), "The catalog plays takes from outside the Beta folder.");
        }

        [Test]
        public void Catalog_PlaysThroughTheSfxGroup()
        {
            SfxCatalog catalog = LoadCatalog();
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MainMixerPath);
            Assert.That(mixer, Is.Not.Null, $"Expected MainMixer at {MainMixerPath}.");
            Assert.That(catalog.MixerGroup, Is.Not.Null, "The catalog has no mixer group." + BuildHint);
            Assert.That(catalog.MixerGroup.name, Is.EqualTo("SFX"), "The catalog should play through MainMixer > SFX.");
            Assert.That(catalog.MixerGroup.audioMixer, Is.SameAs(mixer), "The catalog's SFX group is not MainMixer's.");
        }

        [Test]
        public void EveryTake_IsMono_WithThePackImportSettings()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { ClipFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                Assert.That(importer, Is.Not.Null, $"{path} has no audio importer.");

                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                Assert.That(s.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), $"{path} load type." + BuildHint);
                Assert.That(s.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis), $"{path} compression." + BuildHint);
                Assert.That(s.preloadAudioData, Is.True, $"{path} should preload, so its first play is not silent." + BuildHint);
                Assert.That(importer.forceToMono, Is.False, $"{path}: Force To Mono would normalise the file and undo its levelling.");

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Assert.That(clip.channels, Is.EqualTo(1), $"{path} should be a mono file.");
            }
        }

        [Test]
        public void Find_ReturnsTheFirstRowForAnEvent_AndNullForNone()
        {
            var catalog = ScriptableObject.CreateInstance<SfxCatalog>();
            try
            {
                var first = new SfxCue(SfxEvent.UiRefuse, "first", Array.Empty<AudioClip>(), 1f, Vector2.one, 0.1f);
                var second = new SfxCue(SfxEvent.UiRefuse, "second", Array.Empty<AudioClip>(), 1f, Vector2.one, 0.1f);
                catalog.Add(first);
                catalog.Add(second);

                Assert.That(catalog.Find(SfxEvent.UiRefuse), Is.SameAs(first));
                Assert.That(catalog.Find(SfxEvent.BossArrive), Is.Null);
                Assert.That(catalog.Find((SfxEvent)(-1)), Is.Null);
                Assert.That(catalog.Find((SfxEvent)SfxCatalog.EventCount), Is.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void PitchAt_StaysInsideTheRange()
        {
            var cue = new SfxCue(SfxEvent.FeelEnemyHit, string.Empty, Array.Empty<AudioClip>(), 1f, new Vector2(0.9f, 1.1f), 0f);
            Assert.That(cue.PitchAt(0f), Is.EqualTo(0.9f).Within(1e-5f));
            Assert.That(cue.PitchAt(1f), Is.EqualTo(1.1f).Within(1e-5f));
            Assert.That(cue.PitchAt(5f), Is.EqualTo(1.1f).Within(1e-5f));

            var flat = new SfxCue(SfxEvent.FeelEnemyHit, string.Empty, Array.Empty<AudioClip>(), 1f, Vector2.one, 0f);
            Assert.That(flat.PitchAt(0.5f), Is.EqualTo(1f));
        }

        [Test]
        public void BootstrapScene_HoldsOneDirector_WithTheCatalog()
        {
            Scene bootstrap = SceneManager.GetSceneByPath(BootstrapScenePath);
            bool openedByTest = false;
            if (!bootstrap.isLoaded)
            {
                bootstrap = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Additive);
                openedByTest = true;
            }

            try
            {
                // Load the catalog after opening the scene: opening a scene can unload loose assets.
                SfxCatalog catalog = LoadCatalog();
                var directors = new List<SfxDirector>();
                foreach (GameObject root in bootstrap.GetRootGameObjects())
                {
                    directors.AddRange(root.GetComponentsInChildren<SfxDirector>(true));
                }

                Assert.That(directors.Count, Is.EqualTo(1), "Bootstrap should hold exactly one SfxDirector." + BuildHint);
                Assert.That(directors[0].Catalog, Is.SameAs(catalog), "Bootstrap's SfxDirector should use SfxCatalog.asset." + BuildHint);
            }
            finally
            {
                if (openedByTest && bootstrap.isLoaded)
                {
                    EditorSceneManager.CloseScene(bootstrap, removeScene: true);
                }
            }
        }

        private static SfxCatalog LoadCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SfxCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, $"Expected the SFX catalog at {CatalogPath}." + BuildHint);
            return catalog;
        }
    }
}
