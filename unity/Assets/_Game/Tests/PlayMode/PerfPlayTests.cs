#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.Siege;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.WorldMap;
using HoldTheHill.Core;
using NUnit.Framework;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Stress runs for frame time and garbage, not pass/fail checks: a heavy defence wave on the shared
    /// battle scene (Garden_A: 150 mixed enemies kept on the road, Wolf Spiders and Medic Mites among
    /// them, every tower type placed, two hazards kept going, the rail showing the next hazard) and a
    /// siege with its defenders firing at a stream of ants. Both at 4x speed with a fixed step, so every
    /// frame simulates the same game time whatever the machine does. Each run records the main thread
    /// time and the garbage of every frame for a measured stretch (profiler off), then profiles a
    /// shorter stretch and sums the time and garbage of every marker (script Updates included).
    /// </summary>
    /// <remarks>
    /// Explicit, so the normal PlayMode run skips it; run it by full name. Results are written to the
    /// folder in the HTH_PERF_OUT environment variable (else the temp folder), named after
    /// HTH_PERF_LABEL ("base", "after"), never to the log. The player's settings and save are set aside
    /// and put back, as in the siege tests.
    /// </remarks>
    [Explicit("Perf runs: slow, assert nothing about speed. Run by full name; results go to HTH_PERF_OUT.")]
    [Category("Perf")]
    public class PerfPlayTests
    {
        private const string SetPath = "Assets/_Game/Features/Levels/Data/BattlefieldSet.asset";
        private const string EnemyFolder = "Assets/_Game/Features/Enemies/Prefabs/";
        private const string HazardFolder = "Assets/_Game/Features/Hazards/Prefabs/";
        private const int FrameCap = 1200;

        // 4x speed at a fixed 60 steps a second: every frame moves the game on by a fifteenth of a second.
        private const float Step = 1f / 60f;
        private const float Speed = 4f;

        private const int WarmFrames = 120;
        private const int MeasureFrames = 1500;
        private const int ProfileFrames = 150;

        private const int EnemiesAlive = 150;
        private const int SpawnsPerFrame = 5;
        private const int TowersPerType = 4;

        // The classic road bugs, cycled to fill the wave around the 10 Wolf Spiders and 5 Medic Mites.
        private static readonly string[] Filler =
        {
            "Enemy_Basic", "Enemy_Tick", "Enemy_Wasp", "Enemy_Scarab", "Enemy_Silverfish", "Enemy_Spiderling",
            "Enemy_MoonAnt", "Enemy_PondSkater", "Enemy_RollyPolly", "Enemy_RhinoBeetle", "Enemy_Bombardier",
        };

        // Markers read every frame of the measured stretch (summed over the frame), when they exist.
        private static readonly string[] Markers =
        {
            "PlayerLoop",
            "Update.ScriptRunBehaviourUpdate",
            "PreLateUpdate.ScriptRunBehaviourLateUpdate",
            "Update.ScriptRunDelayedDynamicFrameRate",
            "FixedUpdate.ScriptRunBehaviourFixedUpdate",
            "PostLateUpdate.PlayerUpdateCanvases",
            "PostLateUpdate.UpdateAllRenderers",
            "GC.Collect",
        };

        private sealed class EverythingSeen : ILessonStore
        {
            public bool HasLesson(string key) => true;
            public bool HasCard(string key) => true;
            public void AddLesson(string key) { }
            public void AddCard(string key) { }
        }

        private sealed class FrameSample
        {
            public double MainMs;
            public double WallMs;
            public double GcBytes;
            public double GcCount;
            public int Enemies;
            public double[] MarkerMs;
        }

        private sealed class MarkerTotals
        {
            public double TotalMs;
            public double SelfMs;
            public double Calls;
            public double GcSelfBytes;
        }

        private byte[] _savedSave;
        private byte[] _savedSaveBackup;
        private readonly List<string> _errors = new List<string>();

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            SaveFile save = SaveStore.File;
            _savedSave = File.Exists(save.Path) ? File.ReadAllBytes(save.Path) : null;
            _savedSaveBackup = File.Exists(save.BackupPath) ? File.ReadAllBytes(save.BackupPath) : null;
            save.ResetToNew();
            save.Save();

            Lessons.Store = new EverythingSeen();
            MapBattle.Clear();
            BattlefieldChoice.Clear();
            _errors.Clear();
            Application.logMessageReceived += NoteLog;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= NoteLog;
            Profiler.enabled = false;
            ProfilerDriver.enabled = false;
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            SiegeDirector.Forced = null;
            MapBattle.Clear();
            BattlefieldChoice.Clear();
            Lessons.Store = null;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("PerfPlayTests_Clean");
            SaveFile save = SaveStore.File;
            PutBack(save.Path, _savedSave);
            PutBack(save.BackupPath, _savedSaveBackup);
            save.Load();
        }

        private static void PutBack(string path, byte[] bytes)
        {
            if (bytes != null)
            {
                File.WriteAllBytes(path, bytes);
            }
            else if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private void NoteLog(string text, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors.Add(text);
            }
        }

        // ---- Defence: Garden_A, a heavy mixed wave, every tower type, two hazards ------------------

        [UnityTest]
        public IEnumerator Perf_Defence_GardenA_Stress()
        {
            var set = AssetDatabase.LoadAssetAtPath<BattlefieldSet>(SetPath);
            Assert.IsNotNull(set, SetPath + " is missing.");
            BattlefieldData field = set.Find("Garden_A");
            Assert.IsNotNull(field, "No Garden_A battlefield.");
            Assert.GreaterOrEqual(field.HazardSpots.Count, 1, "Garden_A has no hazard spots.");

            GameObject dust = LoadPrefab(HazardFolder + "Hazard_DiatomaceousEarth.prefab");
            GameObject gust = LoadPrefab(HazardFolder + "Hazard_WindGust.prefab");
            Vector2 dustAt = field.HazardSpots[0];
            Vector2 gustAt = field.HazardSpots[field.HazardSpots.Count > 1 ? 1 : 0];

            // Later waves' hazards, never reached (no wave is started): the rail forecasts them every frame, as in a fight.
            var schedule = new List<HoldTheHill.Features.Hazards.LevelHazardSchedule.Entry>
            {
                new HoldTheHill.Features.Hazards.LevelHazardSchedule.Entry { Wave = 2, Delay = 4f, Hazard = dust, Position = dustAt },
                new HoldTheHill.Features.Hazards.LevelHazardSchedule.Entry { Wave = 3, Delay = 4f, Hazard = gust, Position = gustAt },
            };
            BattlefieldChoice.Set(field, schedule);

            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null, FrameCap, "The battle never started");
            yield return null;
            yield return null;

            LevelRun run = LevelRun.Current;
            run.Queen.SetMaxHealth(1e9, resetCurrentHealth: true);
            var path = Object.FindAnyObjectByType<EnemyPath>();
            var scheduler = Object.FindAnyObjectByType<HoldTheHill.Features.Hazards.HazardScheduler>();
            Assert.IsNotNull(path);
            Assert.IsNotNull(scheduler);

            int placed = PlaceTowers(run.Placer, path, TowersPerType);
            Assert.Greater(placed, 8, "Too few towers were placed.");

            Time.timeScale = Speed;
            Time.captureDeltaTime = Step;
            // Let the mounds finish building.
            for (int i = 0; i < 300 && AnyBuilding(); i++)
            {
                yield return null;
            }

            List<GameObject> picks = EnemyPicks();
            int next = 0;
            var hazards = new GameObject[2];
            Random.InitState(20261209);

            Action tick = () =>
            {
                Time.timeScale = Speed;
                for (int s = 0; s < SpawnsPerFrame && EnemyRegistry.All.Count < EnemiesAlive; s++)
                {
                    run.Spawner.SpawnEnemy(picks[next++ % picks.Count]);
                }

                if (hazards[0] == null)
                {
                    hazards[0] = Object.Instantiate(dust, new Vector3(dustAt.x, dustAt.y, 0f), Quaternion.identity, scheduler.transform);
                }

                if (hazards[1] == null)
                {
                    hazards[1] = Object.Instantiate(gust, new Vector3(gustAt.x, gustAt.y, 0f), Quaternion.identity, scheduler.transform);
                }
            };

            string context = $"field=Garden_A towers={TowerRegistry.All.Count} targetEnemies={EnemiesAlive} speed={Speed}x step={Step:0.0000}s";
            yield return Measure("defence", context, tick, () => run.Outcome == RunOutcome.Playing);
            Assert.AreEqual(RunOutcome.Playing, run.Outcome, "The run ended during the measurement.");
        }

        // ---- Siege: the far army hill, many defenders, a stream of ants ------------------------------

        [UnityTest]
        public IEnumerator Perf_Siege_Army8_Stress()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            // A bigger defence than the scene's (18 defenders instead of 5, as the old 3000 Honeydew budget
            // bought) and a brood that lasts the run.
            SiegeDirector.Forced = new SiegeDirector.Request
            {
                KingdomId = "army", Step = 8, Seed = 11, BroodBonus = 2000,
                Tuning = new SiegeTuning { DefendersBase = 18, StepsPerExtraDefender = 0, StartLevelsBase = 10, StepsPerExtraStartLevel = 0 },
            };
            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null && SiegeDirector.Active != null, FrameCap, "The siege never started");
            yield return null;

            LevelRun run = LevelRun.Current;
            SiegeDirector siege = SiegeDirector.Active;
            run.Queen.SetMaxHealth(1e9, resetCurrentHealth: true);
            run.Wallet.Honeydew.Set(100000);

            Time.timeScale = Speed;
            Time.captureDeltaTime = Step;
            float wakeUntil = Time.time + siege.Tuning.WakeSeconds + 0.5f;
            while (Time.time < wakeUntil)
            {
                yield return null;
            }

            Random.InitState(20261209);
            var bot = new SiegeBot(SiegeBot.Strategy.SpamCheapest);
            Action tick = () =>
            {
                Time.timeScale = Speed;
                if (run.Wallet.Honeydew.Amount < 2000)
                {
                    run.Wallet.Honeydew.Set(100000);
                }

                bot.Tick(run, siege);
            };

            string context = $"siege=army step=8 seed=11 defenders={siege.Defenders.Count} towers={TowerRegistry.All.Count} speed={Speed}x step={Step:0.0000}s";
            yield return Measure("siege", context, tick, () => run.Outcome == RunOutcome.Playing);
            Debug.Log($"[Perf] siege: charges={bot.Charges} livingAnts={siege.LivingAnts} outcome={run.Outcome}");
        }

        // ---- The measuring ---------------------------------------------------------------------------

        private IEnumerator Measure(string name, string context, Action tick, Func<bool> stillPlaying)
        {
            for (int i = 0; i < WarmFrames && stillPlaying(); i++)
            {
                tick();
                yield return null;
            }

            // Phase 1: profiler off; recorders only.
            ProfilerRecorder main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 4);
            ProfilerRecorder gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 4);
            ProfilerRecorder gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count", 4);
            ProfilerRecorder[] markers = StartMarkerRecorders(out string[] markerNames);

            var samples = new List<FrameSample>(MeasureFrames);
            // Two frames before the first sample: the recorders' own start-up allocates.
            tick();
            yield return null;
            tick();
            yield return null;
            var watch = Stopwatch.StartNew();
            double last = watch.Elapsed.TotalMilliseconds;
            tick();
            yield return null;
            for (int i = 0; i < MeasureFrames && stillPlaying(); i++)
            {
                double now = watch.Elapsed.TotalMilliseconds;
                var sample = new FrameSample
                {
                    MainMs = main.Valid ? main.LastValue / 1e6 : -1,
                    WallMs = now - last,
                    GcBytes = gc.Valid ? gc.LastValue : -1,
                    GcCount = gcCount.Valid ? gcCount.LastValue : -1,
                    Enemies = EnemyRegistry.All.Count,
                    MarkerMs = new double[markers.Length],
                };
                for (int m = 0; m < markers.Length; m++)
                {
                    sample.MarkerMs[m] = markers[m].Valid ? markers[m].LastValue / 1e6 : -1;
                }

                samples.Add(sample);
                last = now;
                tick();
                yield return null;
            }

            main.Dispose();
            gc.Dispose();
            gcCount.Dispose();
            foreach (ProfilerRecorder recorder in markers)
            {
                recorder.Dispose();
            }

            // Phase 2: the profiler on, for where the time and garbage go.
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.profileEditor = false;
            ProfilerDriver.enabled = true;
            Profiler.enabled = true;
            int profiled = 0;
            for (int i = 0; i < ProfileFrames && stillPlaying(); i++)
            {
                tick();
                yield return null;
                profiled++;
            }

            Profiler.enabled = false;
            ProfilerDriver.enabled = false;
            Dictionary<string, MarkerTotals> totals = SumProfiledFrames(out int framesRead);

            Write(name, context, samples, markerNames, totals, framesRead);
        }

        private static ProfilerRecorder[] StartMarkerRecorders(out string[] names)
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var found = new List<ProfilerRecorder>();
            var foundNames = new List<string>();
            foreach (string wanted in Markers)
            {
                foreach (ProfilerRecorderHandle handle in handles)
                {
                    ProfilerRecorderDescription description = ProfilerRecorderHandle.GetDescription(handle);
                    if (description.Name == wanted)
                    {
                        found.Add(ProfilerRecorder.StartNew(description.Category, description.Name, 4));
                        foundNames.Add(wanted);
                        break;
                    }
                }
            }

            names = foundNames.ToArray();
            return found.ToArray();
        }

        // Sums every marker's total and self time, calls, and the garbage of the GC.Alloc samples directly under it.
        private static Dictionary<string, MarkerTotals> SumProfiledFrames(out int framesRead)
        {
            var totals = new Dictionary<string, MarkerTotals>();
            framesRead = 0;
            int first = ProfilerDriver.firstFrameIndex;
            int last = ProfilerDriver.lastFrameIndex;
            if (first < 0 || last < 0)
            {
                return totals;
            }

            // Skip the first frames (the switch) and the last (may still be filling).
            for (int frame = first + 2; frame < last; frame++)
            {
                using (HierarchyFrameDataView view = ProfilerDriver.GetHierarchyFrameDataView(frame, 0,
                           HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false))
                {
                    if (view == null || !view.valid)
                    {
                        continue;
                    }

                    framesRead++;
                    Walk(view, view.GetRootItemID(), "(root)", totals, 0);
                }
            }

            return totals;
        }

        private static void Walk(HierarchyFrameDataView view, int id, string parentName, Dictionary<string, MarkerTotals> totals, int depth)
        {
            if (depth > 64)
            {
                return;
            }

            var children = new List<int>();
            view.GetItemChildren(id, children);
            foreach (int child in children)
            {
                string name = view.GetItemName(child);
                if (name == "GC.Alloc")
                {
                    Get(totals, parentName).GcSelfBytes += view.GetItemColumnDataAsDouble(child, HierarchyFrameDataView.columnGcMemory);
                    continue;
                }

                MarkerTotals entry = Get(totals, name);
                entry.TotalMs += view.GetItemColumnDataAsDouble(child, HierarchyFrameDataView.columnTotalTime);
                entry.SelfMs += view.GetItemColumnDataAsDouble(child, HierarchyFrameDataView.columnSelfTime);
                entry.Calls += view.GetItemColumnDataAsDouble(child, HierarchyFrameDataView.columnCalls);
                Walk(view, child, name, totals, depth + 1);
            }
        }

        private static MarkerTotals Get(Dictionary<string, MarkerTotals> totals, string name)
        {
            if (!totals.TryGetValue(name, out MarkerTotals entry))
            {
                entry = new MarkerTotals();
                totals[name] = entry;
            }

            return entry;
        }

        private void Write(string name, string context, List<FrameSample> samples, string[] markerNames,
            Dictionary<string, MarkerTotals> totals, int framesRead)
        {
            string folder = Environment.GetEnvironmentVariable("HTH_PERF_OUT");
            if (string.IsNullOrEmpty(folder))
            {
                folder = Path.Combine(Path.GetTempPath(), "hth-perf");
            }

            string label = Environment.GetEnvironmentVariable("HTH_PERF_LABEL");
            if (string.IsNullOrEmpty(label))
            {
                label = "run";
            }

            Directory.CreateDirectory(folder);
            CultureInfo inv = CultureInfo.InvariantCulture;
            var text = new StringBuilder();
            text.AppendLine($"# {label} {name}  {DateTime.Now:yyyy-MM-dd HH:mm}");
            text.AppendLine(context);
            text.AppendLine($"frames measured={samples.Count} profiled frames read={framesRead} errors logged={_errors.Count}");
            text.AppendLine();
            text.AppendLine("metric | median | p95 | mean | max");
            AppendStat(text, "main thread ms", samples.ConvertAll(s => s.MainMs));
            AppendStat(text, "frame wall ms", samples.ConvertAll(s => s.WallMs));
            AppendStat(text, "GC KB/frame", samples.ConvertAll(s => s.GcBytes / 1024.0));
            AppendStat(text, "GC allocs/frame", samples.ConvertAll(s => s.GcCount));
            AppendStat(text, "enemies alive", samples.ConvertAll(s => (double)s.Enemies));
            for (int m = 0; m < markerNames.Length; m++)
            {
                int index = m;
                AppendStat(text, markerNames[m] + " ms", samples.ConvertAll(s => s.MarkerMs[index]));
            }

            var rows = new List<KeyValuePair<string, MarkerTotals>>(totals);
            double perFrame = Math.Max(1, framesRead);

            text.AppendLine();
            text.AppendLine("## Scripts (profiled, per frame): total ms | self ms | calls | GC KB (direct)");
            rows.Sort((a, b) => b.Value.TotalMs.CompareTo(a.Value.TotalMs));
            int shown = 0;
            foreach (KeyValuePair<string, MarkerTotals> row in rows)
            {
                if (!row.Key.Contains("[Invoke]") && !row.Key.Contains("[Coroutine"))
                {
                    continue;
                }

                AppendRow(text, row, perFrame, inv);
                if (++shown >= 40)
                {
                    break;
                }
            }

            text.AppendLine();
            text.AppendLine("## Top self time (profiled, per frame): total ms | self ms | calls | GC KB (direct)");
            rows.Sort((a, b) => b.Value.SelfMs.CompareTo(a.Value.SelfMs));
            for (int i = 0; i < rows.Count && i < 40; i++)
            {
                AppendRow(text, rows[i], perFrame, inv);
            }

            text.AppendLine();
            text.AppendLine("## Garbage by marker (profiled, per frame): total ms | self ms | calls | GC KB (direct)");
            rows.Sort((a, b) => b.Value.GcSelfBytes.CompareTo(a.Value.GcSelfBytes));
            for (int i = 0; i < rows.Count && i < 30 && rows[i].Value.GcSelfBytes > 0; i++)
            {
                AppendRow(text, rows[i], perFrame, inv);
            }

            text.AppendLine();
            text.AppendLine("## Errors logged");
            for (int i = 0; i < _errors.Count && i < 20; i++)
            {
                string line = _errors[i];
                text.AppendLine("- " + (line.Length > 200 ? line.Substring(0, 200) : line));
            }

            File.WriteAllText(Path.Combine(folder, $"{label}-{name}.txt"), text.ToString());

            var csv = new StringBuilder();
            csv.Append("frame,main_ms,wall_ms,gc_bytes,gc_count,enemies");
            foreach (string marker in markerNames)
            {
                csv.Append(',').Append(marker);
            }

            csv.AppendLine();
            for (int i = 0; i < samples.Count; i++)
            {
                FrameSample s = samples[i];
                csv.Append(i).Append(',').Append(s.MainMs.ToString("0.000", inv)).Append(',').Append(s.WallMs.ToString("0.000", inv))
                    .Append(',').Append(s.GcBytes.ToString("0", inv)).Append(',').Append(s.GcCount.ToString("0", inv)).Append(',').Append(s.Enemies);
                foreach (double value in s.MarkerMs)
                {
                    csv.Append(',').Append(value.ToString("0.000", inv));
                }

                csv.AppendLine();
            }

            File.WriteAllText(Path.Combine(folder, $"{label}-{name}.csv"), csv.ToString());
            Debug.Log($"[Perf] {label} {name}: wrote {samples.Count} frames to {folder}");
        }

        private static void AppendRow(StringBuilder text, KeyValuePair<string, MarkerTotals> row, double perFrame, CultureInfo inv)
        {
            text.AppendLine(string.Format(inv, "{0} | {1:0.000} | {2:0.000} | {3:0.0} | {4:0.00}", row.Key,
                row.Value.TotalMs / perFrame, row.Value.SelfMs / perFrame, row.Value.Calls / perFrame, row.Value.GcSelfBytes / 1024.0 / perFrame));
        }

        private static void AppendStat(StringBuilder text, string label, List<double> values)
        {
            var sorted = new List<double>(values);
            sorted.RemoveAll(v => v < 0);
            if (sorted.Count == 0)
            {
                text.AppendLine($"{label} | n/a");
                return;
            }

            sorted.Sort();
            double sum = 0;
            foreach (double v in sorted)
            {
                sum += v;
            }

            text.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} | {1:0.000} | {2:0.000} | {3:0.000} | {4:0.000}",
                label, Percentile(sorted, 0.5), Percentile(sorted, 0.95), sum / sorted.Count, sorted[sorted.Count - 1]));
        }

        private static double Percentile(List<double> sorted, double p)
        {
            double rank = p * (sorted.Count - 1);
            int low = (int)Math.Floor(rank);
            int high = Math.Min(sorted.Count - 1, low + 1);
            return sorted[low] + (sorted[high] - sorted[low]) * (rank - low);
        }

        // ---- Setup helpers ---------------------------------------------------------------------------

        private static GameObject LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path + " is missing.");
            return prefab;
        }

        // 10 Wolf Spiders, 5 Medic Mites and the classic bugs, in a fixed shuffled order.
        private static List<GameObject> EnemyPicks()
        {
            var picks = new List<GameObject>();
            GameObject wolf = LoadPrefab(EnemyFolder + "Enemy_WolfSpider.prefab");
            GameObject medic = LoadPrefab(EnemyFolder + "Enemy_MedicMite.prefab");
            for (int i = 0; i < 10; i++)
            {
                picks.Add(wolf);
            }

            for (int i = 0; i < 5; i++)
            {
                picks.Add(medic);
            }

            var filler = new List<GameObject>();
            foreach (string name in Filler)
            {
                filler.Add(LoadPrefab(EnemyFolder + name + ".prefab"));
            }

            for (int i = 0; picks.Count < EnemiesAlive; i++)
            {
                picks.Add(filler[i % filler.Count]);
            }

            var shuffle = new System.Random(7);
            for (int i = picks.Count - 1; i > 0; i--)
            {
                int j = shuffle.Next(i + 1);
                (picks[i], picks[j]) = (picks[j], picks[i]);
            }

            return picks;
        }

        // Every offer the placer sells, round robin, on free cells one to two tiles off the road, spread along it.
        private static int PlaceTowers(TowerPlacer placer, EnemyPath path, int perType)
        {
            int offers = placer.OfferList.Count;
            var candidates = new List<KeyValuePair<float, Vector2Int>>();
            RectInt area = placer.BuildArea;
            for (int x = area.xMin; x < area.xMax; x++)
            {
                for (int y = area.yMin; y < area.yMax; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!placer.IsFree(cell))
                    {
                        continue;
                    }

                    float along = RoadPosition(path.Waypoints, placer.CellCenter(cell), out float distance);
                    if (distance >= 0.9f && distance <= 2.2f)
                    {
                        candidates.Add(new KeyValuePair<float, Vector2Int>(along, cell));
                    }
                }
            }

            candidates.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Value.x != b.Value.x ? a.Value.x.CompareTo(b.Value.x) : a.Value.y.CompareTo(b.Value.y));
            int wanted = Math.Min(candidates.Count, offers * perType);
            int placed = 0;
            for (int i = 0; i < wanted; i++)
            {
                Vector2Int cell = candidates[i * candidates.Count / wanted].Value;
                if (placer.PlaceFree(i % offers, cell) != null)
                {
                    placed++;
                }
            }

            Debug.Log($"[Perf] placed {placed} towers of {offers} kinds from {candidates.Count} free cells near the road");
            return placed;
        }

        private static bool AnyBuilding()
        {
            foreach (Tower tower in TowerRegistry.All)
            {
                if (tower != null && tower.IsBuilding)
                {
                    return true;
                }
            }

            return false;
        }

        // Distance walked along the road to the point on it nearest to the given point, and how far off the road it is.
        private static float RoadPosition(IReadOnlyList<Vector3> road, Vector3 point, out float distance)
        {
            distance = float.PositiveInfinity;
            float bestAlong = 0f;
            float walked = 0f;
            for (int i = 0; i < road.Count - 1; i++)
            {
                Vector2 a = road[i];
                Vector2 ab = (Vector2)road[i + 1] - a;
                float length = ab.magnitude;
                float t = length > 0f ? Mathf.Clamp01(Vector2.Dot((Vector2)point - a, ab) / (length * length)) : 0f;
                float d = Vector2.Distance(point, a + ab * t);
                if (d < distance)
                {
                    distance = d;
                    bestAlong = walked + length * t;
                }

                walked += length;
            }

            return bestAlong;
        }
    }
}
#endif
