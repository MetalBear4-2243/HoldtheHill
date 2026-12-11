using System;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Puts the Beta sound pack in the game, in three idempotent steps:
    /// 1. gives every clip in <see cref="ClipFolder"/> the team's SFX import settings (Decompress On Load,
    ///    Vorbis at full quality, sample rate kept), plus Preload Audio Data so no first play is silent;
    /// 2. makes <see cref="CatalogPath"/> if it is missing and adds a row for every <see cref="SfxEvent"/>
    ///    that has none, from the import table in the pack's report; rows already there keep their tuning
    ///    (an empty row only gets its takes), and the catalog gets MainMixer's SFX group if it has none;
    /// 3. adds an "SFX Director" holding the catalog to Bootstrap.unity if it has no <see cref="SfxDirector"/>.
    /// Pack: <c>B:\Projects\GameDev\Source\Audio\hold-the-hill-beta-build-sfx</c> (numpy synthesis, seed 4240,
    /// 2026-12-08; placeholders until heard). Import table: <c>B:\Scratch\Inbox\hth-beta-build\reports\SFX.md</c>.
    /// </summary>
    internal static class BetaSfxBuilder
    {
        internal const string ClipFolder = "Assets/_Game/Shared/Audio/SFX/BetaBuild";
        internal const string CatalogPath = "Assets/_Game/Features/Audio/Data/SfxCatalog.asset";
        private const string BootstrapScenePath = "Assets/_Game/Scenes/Bootstrap.unity";
        private const string DirectorObjectName = "SFX Director";
        private const string SfxGroupName = "SFX";

        /// <summary>One line of the import table: volume, pitch range and cooldown to start from; tune by ear.</summary>
        internal readonly struct Row
        {
            public readonly SfxEvent Event;
            public readonly string When;
            public readonly float Volume;
            public readonly float PitchMin;
            public readonly float PitchMax;
            public readonly float Cooldown;

            public Row(SfxEvent sfxEvent, string when, float volume, float pitchMin, float pitchMax, float cooldown)
            {
                Event = sfxEvent;
                When = when;
                Volume = volume;
                PitchMin = pitchMin;
                PitchMax = pitchMax;
                Cooldown = cooldown;
            }

            /// <summary>The clip file name without takes or extension, the same as the event's name.</summary>
            public string FileBase => Event.ToString();
        }

        /// <summary>The import table of SFX.md (2026-12-08), one row per sound.</summary>
        internal static readonly Row[] Rows =
        {
            // Enemies
            new Row(SfxEvent.EnemyTickClink, "Tick's armour caps a big hit", 0.51f, 0.97f, 1.03f, 0.12f),
            new Row(SfxEvent.EnemyWolfSpiderBurst, "Wolf Spider dies into four Spiderlings", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.EnemySpiderlingPop, "a Spiderling dies", 0.46f, 0.94f, 1.06f, 0.04f),
            new Row(SfxEvent.EnemyPondSkaterSkid, "Pond Skater shrugs off a slow", 0.56f, 0.97f, 1.03f, 0.25f),
            new Row(SfxEvent.EnemyBombardierSwell, "Bombardier swells (under 40% health)", 0.79f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.EnemyBombardierBurst, "Bombardier bursts and stuns towers near it", 0.73f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.EnemyMedicMiteHeal, "Medic Mite heals bugs near it (every 1 s)", 0.56f, 0.97f, 1.03f, 0.8f),
            new Row(SfxEvent.EnemyMoonAntCrumble, "a Moon Ant dies", 0.56f, 0.95f, 1.05f, 0.05f),

            // Bosses
            new Row(SfxEvent.BossArrive, "any boss appears (Mantis, Centipede, the four Beta bosses)", 0.71f, 1.0f, 1.0f, 1.0f),
            new Row(SfxEvent.BossStagWindup, "Stag Beetle winds up (1.2 s)", 0.79f, 1.0f, 1.0f, 0.05f),
            new Row(SfxEvent.BossStagCharge, "Stag Beetle charges four tiles", 0.71f, 0.98f, 1.02f, 0.05f),
            new Row(SfxEvent.BossStagWinded, "Stag Beetle is winded (2.5 s)", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.BossToadMark, "Marsh Toad marks a tower (1.5 s before the swallow)", 0.79f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.BossToadSwallow, "Marsh Toad swallows the marked tower (stun 6 s)", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.BossToadMiss, "Marsh Toad's tongue misses", 0.56f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.BossAntlionDig, "Antlion digs in (2.5 s, shield down, leaves a sand pit)", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.BossAntlionEmerge, "Antlion comes back up (shield back)", 0.79f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.BossMoonQueenFullMoon, "Moon Queen: Full Moon (shield up, haste aura)", 0.71f, 1.0f, 1.0f, 0.05f),
            new Row(SfxEvent.BossMoonQueenNewMoon, "Moon Queen: New Moon (shield down, veil, summons)", 0.71f, 1.0f, 1.0f, 0.05f),
            new Row(SfxEvent.BossMoonQueenSummon, "Moon Queen calls four Moon Ants", 0.7f, 0.97f, 1.03f, 0.05f),

            // Hazards
            new Row(SfxEvent.HazardWindGustWarn, "Wind Gust warning (2 s)", 0.79f, 1.0f, 1.0f, 0.05f),
            new Row(SfxEvent.HazardWindGust, "Wind Gust lands (towers in the band miss 5 s)", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.HazardSapDripWarn, "Sap Drip warning (2 s)", 0.88f, 1.0f, 1.0f, 0.05f),
            new Row(SfxEvent.HazardSapDrip, "Sap Drip lands (gums towers 3 s, leaves a puddle)", 0.75f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.HazardSunbeamWarn, "Sunbeam warning (2 s)", 0.88f, 1.0f, 1.0f, 0.05f),
            new Row(SfxEvent.HazardSunbeam, "Sunbeam lands (burns, drifts, stuns towers in it)", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.HazardEclipseWarn, "Eclipse warning (3 s)", 0.79f, 1.0f, 1.0f, 0.05f),
            new Row(SfxEvent.HazardEclipse, "Eclipse lands (all tower range x0.75 for 8 s)", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.HazardSandPit, "Sand Pit opens (stuns towers 8 s; no warning time)", 0.84f, 0.97f, 1.03f, 0.05f),

            // Power-ups
            new Row(SfxEvent.PowerUpDrop, "a power-up drops from a bug", 0.63f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.PowerUpCollect, "a power-up is collected (all six kinds)", 1.0f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.PowerUpUseSwarmFrenzy, "Swarm Frenzy used (towers x2 speed 10 s)", 0.71f, 1.0f, 1.0f, 0.05f),
            new Row(SfxEvent.PowerUpUseRoyalGift, "Royal Gift used on a tower (free upgrade)", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.PowerUpUseRoyalJelly, "Royal Jelly used (Queen +20)", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.PowerUpUseStickyFlood, "Sticky Flood used (all bugs x0.5 speed 6 s)", 0.68f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.PowerUpUseAcidRain, "Acid Rain used (30 damage to every bug)", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.PowerUpUseHardShell, "Hard Shell used (no stun, miss or snatch 10 s)", 0.71f, 0.97f, 1.03f, 0.05f),

            // Siege
            new Row(SfxEvent.SiegeMusterClick, "a muster card is bought (ant joins the queue)", 0.8f, 0.97f, 1.03f, 0.03f),
            new Row(SfxEvent.SiegeMusterUndo, "a queued card is sent back for a refund", 0.71f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.SiegeChargeHorn, "Charge pressed (the muster marches)", 0.71f, 1.0f, 1.0f, 0.5f),
            new Row(SfxEvent.SiegeHillHit, "an ant hits the enemy hill", 0.64f, 0.94f, 1.06f, 0.06f),
            new Row(SfxEvent.SiegeHillBreak, "the enemy hill breaks (siege won)", 0.71f, 1.0f, 1.0f, 1.0f),
            new Row(SfxEvent.SiegeThreadFray, "the thread starts to fray (hill under half)", 0.63f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.SiegeThreadSnap, "the moon thread is cut (siege won)", 0.71f, 1.0f, 1.0f, 1.0f),
            new Row(SfxEvent.SiegeDigIn, "a defender digs in (one upgrade every 30 s)", 0.56f, 0.97f, 1.03f, 0.05f),

            // Game feel
            new Row(SfxEvent.FeelEnemyHit, "a bug takes damage", 0.36f, 0.92f, 1.08f, 0.03f),
            new Row(SfxEvent.FeelDeathPuff, "a bug dies (the death puff)", 0.45f, 0.94f, 1.06f, 0.04f),
            new Row(SfxEvent.FeelHoneydewCoin, "Honeydew coins fly to the counter", 0.45f, 0.95f, 1.05f, 0.04f),
            new Row(SfxEvent.FeelQueenHit, "a bug reaches the Queen's hill", 0.71f, 0.97f, 1.03f, 0.15f),
            new Row(SfxEvent.FeelWaveBanner, "the wave banner slides in", 0.63f, 1.0f, 1.0f, 0.05f),

            // Refusal
            new Row(SfxEvent.UiRefuse, "not enough Honeydew (also slot full, gift refused, queue full)", 0.79f, 1.0f, 1.0f, 0.2f),

            // World map
            new Row(SfxEvent.MapHexSelect, "a hex is selected on the world map", 0.8f, 0.97f, 1.03f, 0.05f),
            new Row(SfxEvent.MapWedgeWon, "a wedge fills (back on the map after a won fight)", 0.75f, 1.0f, 1.0f, 0.05f),
            new Row(SfxEvent.MapHexClaimed, "a hex becomes yours", 0.97f, 1.0f, 1.0f, 0.05f),
            new Row(SfxEvent.MapKingdomFreed, "a kingdom is freed (its thread cut)", 0.71f, 1.0f, 1.0f, 0.05f),
        };

        [MenuItem("Tools/Hold the Hill/Audio/Build Beta SFX")]
        public static void Build()
        {
            if (!BuilderFreeze.Allow(nameof(BetaSfxBuilder)))
            {
                return;
            }

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            int reimported = ApplyImportSettings();
            int added = BuildCatalog();
            bool wired = WireBootstrap();
            Debug.Log($"Beta SFX built: {reimported} clip(s) given the SFX import settings, {added} catalog row(s) added, "
                      + (wired ? "SFX Director added to Bootstrap." : "Bootstrap already had its SFX Director."));
        }

        /// <summary>Entry point for a batch run: <c>-executeMethod HoldTheHill.EditorTools.BetaSfxBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(BetaSfxBuilder)))
            {
                return;
            }

            Build();
        }

        /// <summary>The import settings every clip of the pack gets (what the team's SFX use, plus preload).</summary>
        internal static bool HasPackSettings(AudioImporter importer)
        {
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            return s.loadType == AudioClipLoadType.DecompressOnLoad
                   && s.compressionFormat == AudioCompressionFormat.Vorbis
                   && Mathf.Approximately(s.quality, 1f)
                   && s.sampleRateSetting == AudioSampleRateSetting.PreserveSampleRate
                   && s.preloadAudioData
                   && !importer.forceToMono
                   && !importer.loadInBackground;
        }

        // ---------- 1. import settings ----------

        private static int ApplyImportSettings()
        {
            int changed = 0;
            foreach (string path in ClipPaths())
            {
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer) || HasPackSettings(importer))
                {
                    continue;
                }

                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 1f;
                s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                s.preloadAudioData = true;
                importer.defaultSampleSettings = s;

                // The files are mono already. Force To Mono would also normalise them and undo their levelling.
                importer.forceToMono = false;
                importer.loadInBackground = false;
                importer.SaveAndReimport();
                changed++;
            }

            return changed;
        }

        private static IEnumerable<string> ClipPaths()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { ClipFolder }))
            {
                yield return AssetDatabase.GUIDToAssetPath(guid);
            }
        }

        /// <summary>The takes of <paramref name="row"/> in the clip folder: "Base.wav", or "Base01.wav", "Base02.wav", ... in order.</summary>
        internal static AudioClip[] TakesFor(Row row)
        {
            var takes = new List<AudioClip>();
            var single = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ClipFolder}/{row.FileBase}.wav");
            if (single != null)
            {
                takes.Add(single);
            }

            for (int n = 1; n <= 99; n++)
            {
                var take = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ClipFolder}/{row.FileBase}{n:00}.wav");
                if (take == null)
                {
                    break;
                }

                takes.Add(take);
            }

            return takes.ToArray();
        }

        // ---------- 2. catalog ----------

        private static int BuildCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SfxCatalog>(CatalogPath);
            if (catalog == null)
            {
                EnsureFolder(Path.GetDirectoryName(CatalogPath).Replace('\\', '/'));
                catalog = ScriptableObject.CreateInstance<SfxCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            if (catalog.MixerGroup == null)
            {
                catalog.MixerGroup = FindSfxGroup();
            }

            int added = 0;
            foreach (Row row in Rows)
            {
                AudioClip[] takes = TakesFor(row);
                if (takes.Length == 0)
                {
                    Debug.LogError($"No clip for {row.Event} in {ClipFolder} (expected {row.FileBase}.wav or {row.FileBase}01.wav).");
                }

                SfxCue cue = catalog.Find(row.Event);
                if (cue == null)
                {
                    catalog.Add(new SfxCue(row.Event, row.When, takes, row.Volume, new Vector2(row.PitchMin, row.PitchMax), row.Cooldown));
                    added++;
                }
                else if (cue.Clips == null || cue.Clips.Length == 0)
                {
                    cue.FillClips(takes);
                }
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return added;
        }

        private static AudioMixerGroup FindSfxGroup()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AlphaAudioSetupBuilder.MainMixerPath);
            if (mixer == null)
            {
                Debug.LogError($"No mixer at {AlphaAudioSetupBuilder.MainMixerPath}; the catalog plays through the AudioManager's default SFX group.");
                return null;
            }

            foreach (AudioMixerGroup group in mixer.FindMatchingGroups(SfxGroupName))
            {
                if (group != null && string.Equals(group.name, SfxGroupName, StringComparison.Ordinal))
                {
                    return group;
                }
            }

            return null;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        // ---------- 3. Bootstrap ----------

        // True when the director was added; a Bootstrap that has one is left as it is.
        private static bool WireBootstrap()
        {
            Scene bootstrap = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);

            // OpenScene unloads loose ScriptableObjects, so the catalog is loaded only now.
            var catalog = AssetDatabase.LoadAssetAtPath<SfxCatalog>(CatalogPath);

            SfxDirector director = AlphaRunFrameBuilder.FindInScene<SfxDirector>(bootstrap);
            bool added = false;
            if (director == null)
            {
                var go = new GameObject(DirectorObjectName);
                SceneManager.MoveGameObjectToScene(go, bootstrap);
                director = go.AddComponent<SfxDirector>();
                added = true;
            }

            var so = new SerializedObject(director);
            SerializedProperty catalogProp = so.FindProperty("_catalog");
            if (catalogProp.objectReferenceValue != null && !added)
            {
                return false;
            }

            catalogProp.objectReferenceValue = catalog;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(bootstrap);
            EditorSceneManager.SaveScene(bootstrap);
            return added;
        }
    }
}
