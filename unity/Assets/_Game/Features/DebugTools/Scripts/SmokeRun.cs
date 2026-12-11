using System;
using System.Collections;
using HoldTheHill.Core;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.Towers;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.DebugTools
{
    /// <summary>
    /// A scripted smoke run for a headless development player: start the exe with
    /// <c>-batchmode -nographics -logFile &lt;file&gt; -hthSmoke</c>. It waits for the nest, plays First Dig
    /// for 20 seconds at 4x speed (one of each tower built free beside the road, each wave sent as soon as
    /// it may, the Queen healed whenever she drops below half), then the shared battle scene (L10_Field,
    /// on its default battlefield Garden_A) the same way; then 5 seconds of each other listed level
    /// (B2 to B4, Meadow), a look at the World Map, back to the nest, and quits.
    /// Each step logs one line starting <c>HTH-SMOKE</c>; the exit code is 0 when no error or exception
    /// was logged, 3 when one was, 4 when a step never finished. Off in the Editor, in release builds
    /// and without the flag.
    /// </summary>
    public class SmokeRun : MonoBehaviour
    {
        public const string Flag = "-hthSmoke";

        private const string FirstDigId = "L00_TutorialHill";
        private const string HomeScene = "Home";
        private const string WorldMapScene = "WorldMap";
        private const float SecondsPerLevel = 20f;
        private const float SecondsPerOtherLevel = 5f;
        private const float Speed = 4f;
        private const float StepTimeout = 60f;
        private const float WholeRunTimeout = 240f;

        private int _errors;
        private int _exceptions;
        private bool _stuck;
        private bool _quitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfAsked()
        {
            if (Application.isEditor || !Debug.isDebugBuild || Array.IndexOf(Environment.GetCommandLineArgs(), Flag) < 0)
            {
                return;
            }

            // The host lives in Bootstrap, which the SceneLoader never unloads (no DontDestroyOnLoad, UNITY_RULES 13).
            // Bootstrap is the build's first scene, so it is loaded by now; without it the run cannot be trusted.
            Scene bootstrap = SceneManager.GetSceneByName(SceneLoader.BootstrapSceneName);
            if (!bootstrap.isLoaded)
            {
                Say("no Bootstrap scene to run in, exit code 4");
                Application.Quit(4);
                return;
            }

            var host = new GameObject(nameof(SmokeRun));
            SceneManager.MoveGameObjectToScene(host, bootstrap);
            host.AddComponent<SmokeRun>();
        }

        private void OnEnable()
        {
            Application.logMessageReceived += Count;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= Count;
        }

        private void Count(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Exception)
            {
                _exceptions++;
            }
            else if (type == LogType.Error || type == LogType.Assert)
            {
                _errors++;
            }
        }

        private void Update()
        {
            if (!_quitting && Time.realtimeSinceStartup > WholeRunTimeout)
            {
                Say($"whole run passed {WholeRunTimeout:0} s");
                _stuck = true;
                Quit();
            }
        }

        private IEnumerator Start()
        {
            // A headless player has no vsync; keep the frame rate near a real one.
            Application.targetFrameRate = 60;
            Say("start");

            float waited = 0f;
            while (!ScreenOpen(HomeScene))
            {
                if (waited > StepTimeout)
                {
                    Say($"the nest did not open within {StepTimeout:0} s");
                    _stuck = true;
                    Quit();
                    yield break;
                }

                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Say($"nest open after {Time.realtimeSinceStartup:0.0} s");
            yield return new WaitForSecondsRealtime(2f);

            yield return Play(FirstDigId, SecondsPerLevel);
            yield return Play(LevelCatalogue.FieldLevelId, SecondsPerLevel);

            // Every other scene in the build gets a short visit, so none ships unopened.
            foreach (LevelInfo level in LevelCatalogue.All)
            {
                if (level.Id != FirstDigId)
                {
                    yield return Play(level.Id, SecondsPerOtherLevel);
                }
            }

            SceneLoader.Current.OpenWorldMap();
            yield return WaitForScreen(WorldMapScene, "world map");
            yield return new WaitForSecondsRealtime(3f);

            SceneLoader.Current.GoHome();
            yield return WaitForScreen(HomeScene, "nest");
            yield return new WaitForSecondsRealtime(2f);
            Quit();
        }

        private IEnumerator WaitForScreen(string sceneName, string label)
        {
            float waited = 0f;
            yield return null;
            while (!ScreenOpen(sceneName) && waited < StepTimeout)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            bool open = ScreenOpen(sceneName);
            _stuck |= !open;
            Say(open ? $"{label} open after {waited:0.0} s" : $"{label} did not open within {StepTimeout:0} s");
        }

        private IEnumerator Play(string levelId, float seconds)
        {
            SceneLoader loader = SceneLoader.Current;
            if (loader == null)
            {
                Say($"{levelId}: no SceneLoader");
                _stuck = true;
                yield break;
            }

            loader.LoadLevel(levelId);
            float waited = 0f;
            yield return null;
            while ((loader.Busy || LevelRun.Current == null) && waited < StepTimeout)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            LevelRun run = LevelRun.Current;
            if (run == null)
            {
                Say($"{levelId}: no run started within {StepTimeout:0} s");
                _stuck = true;
                yield break;
            }

            BattlefieldLoader field = FindAnyObjectByType<BattlefieldLoader>();
            string fieldId = field != null && field.Current != null ? field.Current.Id : "none";
            int waves = run.Spawner != null ? run.Spawner.TotalWaves : 0;
            Say($"{levelId} open after {waited:0.0} s, battlefield {fieldId}, {waves} waves");

            int towers = PlaceTowers(run.Placer);
            float played = 0f;
            int sent = 0;
            int heals = 0;
            while (played < seconds && run != null && run.Outcome == RunOutcome.Playing)
            {
                Time.timeScale = Speed;
                if (run.CanSendNextWave)
                {
                    run.StartNextWave();
                    sent++;
                }

                // Keep the Queen up so the whole time is spent fighting, not on the result panel.
                Queen queen = run.Queen;
                if (queen != null && !queen.IsGameOver && queen.CurrentHealth < queen.MaxHealth * 0.5)
                {
                    queen.Heal(queen.MaxHealth);
                    heals++;
                }

                played += Time.unscaledDeltaTime;
                yield return null;
                run = LevelRun.Current;
            }

            string outcome = run != null ? run.Outcome.ToString() : "run gone";
            int wave = run != null && run.Spawner != null ? run.Spawner.CurrentWaveNumber : 0;
            Say($"{levelId}: {played:0.0} s at {Speed:0}x, {towers} towers placed, {sent} waves sent, on wave {wave}, queen healed {heals} times, outcome {outcome}, {_errors} errors and {_exceptions} exceptions so far");
            Time.timeScale = 1f;
        }

        // One of each tower on offer, each on the first free cell beside the road, for nothing.
        private static int PlaceTowers(TowerPlacer placer)
        {
            if (placer == null)
            {
                return 0;
            }

            int placed = 0;
            RectInt area = placer.BuildArea;
            for (int offer = 0; offer < placer.OfferList.Count; offer++)
            {
                bool done = false;
                for (int x = area.xMin; x < area.xMax && !done; x++)
                {
                    for (int y = area.yMin; y < area.yMax && !done; y++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (placer.IsFree(cell) && BesideRoad(placer, cell) && placer.PlaceFree(offer, cell) != null)
                        {
                            placed++;
                            done = true;
                        }
                    }
                }
            }

            return placed;
        }

        // A neighbouring cell inside the build area that is neither free nor holding a tower is road.
        private static bool BesideRoad(TowerPlacer placer, Vector2Int cell)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    var next = new Vector2Int(cell.x + dx, cell.y + dy);
                    if ((dx != 0 || dy != 0) && placer.BuildArea.Contains(next) && !placer.IsFree(next) && !placer.Towers.ContainsKey(next))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool ScreenOpen(string sceneName)
        {
            SceneLoader loader = SceneLoader.Current;
            return loader != null && !loader.Busy && SceneManager.GetSceneByName(sceneName).isLoaded;
        }

        private void Quit()
        {
            if (_quitting)
            {
                return;
            }

            _quitting = true;
            int code = _stuck ? 4 : _errors + _exceptions > 0 ? 3 : 0;
            Say($"done: {_errors} errors, {_exceptions} exceptions, exit code {code}");
            Application.Quit(code);
        }

        private static void Say(string line)
        {
            Debug.Log($"HTH-SMOKE {line}");
        }
    }
}
