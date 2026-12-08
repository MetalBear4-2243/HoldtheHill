using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.HoneydewDrops;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Tutorial;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Runs the "teach it once" side of every level from the persistent UI scene: it starts a
    /// <see cref="RunWatch"/> for each run (first enemy of a kind, first hazard, first power-up), sends
    /// the Queen's one-off lines to her speech line, shows the objective when a level starts and a hint
    /// after a loss, and holds the run while a name card is open in a level that has no tutorial runner.
    /// </summary>
    [DisallowMultipleComponent]
    public class LessonDirector : LevelRunListener
    {
        [Tooltip("The Queen's speech line (Jason's wave description label); one-off lesson lines are said through it.")]
        [SerializeField] private WaveDescriptionLabel _speech;

        [Tooltip("How long a one-off line stays, in real seconds.")]
        [SerializeField, Min(1f)] private float _lineSeconds = 6f;

        [Header("Objective")]
        [Tooltip("The banner shown when a level starts; hidden otherwise.")]
        [SerializeField] private GameObject _objectiveBox;

        [SerializeField] private TMP_Text _objectiveText;

        [Tooltip("The smaller line under it: how many waves to hold.")]
        [SerializeField] private TMP_Text _objectiveWaves;

        [SerializeField, Min(1f)] private float _objectiveSeconds = 5f;

        [Header("Loss hint")]
        [Tooltip("The box shown after a loss with one thing to try; hidden otherwise.")]
        [SerializeField] private GameObject _hintBox;

        [SerializeField] private TMP_Text _hintText;

        private readonly Dictionary<string, int> _leaks = new Dictionary<string, int>();
        private static readonly List<GameObject> s_roots = new List<GameObject>();
        private RunWatch _watch;
        private float _objectiveUntil;
        private bool _holding;

        /// <summary>The hint on screen after a loss, or null. For tests.</summary>
        public string ShownHint { get; private set; }

        private void Awake()
        {
            SetActive(_objectiveBox, false);
            SetActive(_hintBox, false);
        }

        protected override void OnEnable()
        {
            Lessons.LineRequested += HandleLine;
            BasicEnemy.OnAnyDestinationReached += HandleLeak;
            RailHazardForecast.AnswerRequested += HandleLine;
            HazardAnnouncer.HazardStarted += HandleHazardStarted;
            // Drops are limited to what the player has been taught (PowerUpTeaching, DESIGN 7.3).
            PowerUpTeaching.IsTaught = IsTaught;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Lessons.LineRequested -= HandleLine;
            BasicEnemy.OnAnyDestinationReached -= HandleLeak;
            RailHazardForecast.AnswerRequested -= HandleLine;
            HazardAnnouncer.HazardStarted -= HandleHazardStarted;
            if (PowerUpTeaching.IsTaught == IsTaught)
            {
                PowerUpTeaching.IsTaught = null;
            }
        }

        /// <summary>
        /// The "taught" rule the drop roll reads. Swarm Frenzy and Royal Gift always drop (they did in
        /// the Alpha, and Royal Decree teaches them with its own promised drops). The four newer kinds
        /// drop once the player has been taught the slot (the "powerup" lesson of Royal Decree) or has
        /// already seen that kind's own card.
        /// </summary>
        public static bool IsTaught(PowerUpKind kind)
        {
            if (kind == PowerUpKind.SwarmFrenzy || kind == PowerUpKind.RoyalGift)
            {
                return true;
            }

            return Lessons.IsSeen(SlotLessonKey) || Lessons.IsSeen(LessonStrings.KeyFor(kind.ToString()));
        }

        /// <summary>The lesson that teaches collecting a drop and the slot.</summary>
        public const string SlotLessonKey = "powerup";

        /// <summary>
        /// The prefab name whose name card teaches <paramref name="kind"/>, or null (rotten Honeydew
        /// is taught by the "cluster" line, not a card).
        /// </summary>
        public static string HazardCardName(HazardKind kind)
        {
            switch (kind)
            {
                case HazardKind.Dust: return "Hazard_DiatomaceousEarth";
                case HazardKind.Pesticide: return "Hazard_PesticideHuman";
                case HazardKind.Bird: return "Hazard_BirdShadow";
                case HazardKind.Stinger: return "Hazard_WaspStinger";
                case HazardKind.RottenHoneydew: return null;
                default: return "Hazard_" + kind;
            }
        }

        // The run watch sees the hazards the scheduler makes. A hazard made by something else (a wasp's
        // stinger, the Antlion's pit) gets its card here, when it lands. Seen cards are not shown again.
        private void HandleHazardStarted(HazardNotice notice)
        {
            if (Run == null || Run.Outcome != RunOutcome.Playing)
            {
                return;
            }

            string card = HazardCardName(notice.Kind);
            if (card != null)
            {
                Lessons.ShowOnceFor(card);
            }
        }

        protected override void Bind(LevelRun run)
        {
            Lessons.BeginRun();
            _leaks.Clear();
            ShownHint = null;
            SetActive(_hintBox, false);
            _holding = false;

            // Once per level, not per frame, and only among the run's own scene: the run has no
            // reference to its hazards or its Honeydew clusters to hand over.
            _watch = new RunWatch(run, InRunScene<HazardScheduler>(run), InRunScene<LevelHoneydewDrops>(run));
            run.Finished += HandleFinished;

            int waves = run.Spawner != null ? run.Spawner.TotalWaves : 0;
            if (_objectiveText != null)
            {
                _objectiveText.text = LessonStrings.Objective;
            }

            if (_objectiveWaves != null)
            {
                _objectiveWaves.text = waves > 0 ? LessonStrings.ObjectiveWaves(waves) : string.Empty;
            }

            _objectiveUntil = Time.unscaledTime + _objectiveSeconds;
            // A siege turns the roles round and has its own banner; "hold the hill" would be wrong there.
            SetActive(_objectiveBox, !run.IsSiege);
            if (!run.IsSiege)
            {
                Lessons.ShowOnce("objective");
            }
        }

        protected override void Unbind(LevelRun run)
        {
            if (run != null)
            {
                run.Finished -= HandleFinished;
                if (_holding && run.Clock != null)
                {
                    run.Clock.SetHeld(false);
                }
            }

            _holding = false;
            if (_watch != null)
            {
                _watch.Release();
                _watch = null;
            }

            SetActive(_objectiveBox, false);
            SetActive(_hintBox, false);
            ShownHint = null;

            // The UI scene outlives the level: a name card left open at Pause > Home would stay
            // over the nest until clicked.
            Lessons.DropCards();
        }

        private void Update()
        {
            LevelRun run = Run;
            if (run == null || _watch == null)
            {
                return;
            }

            if (run.Outcome == RunOutcome.Playing)
            {
                _watch.Tick();
            }

            if (_objectiveBox != null && _objectiveBox.activeSelf && Time.unscaledTime >= _objectiveUntil)
            {
                _objectiveBox.SetActive(false);
            }

            // A Boot Camp level's runner holds the clock itself (its own steps and cards together).
            if (TutorialRunner.Current != null)
            {
                _holding = false;
                return;
            }

            bool hold = Lessons.CardOpen && run.Outcome == RunOutcome.Playing;
            if (hold != _holding && run.Clock != null)
            {
                _holding = hold;
                run.Clock.SetHeld(hold);
            }
        }

        private void HandleLine(string line)
        {
            if (_speech != null)
            {
                _speech.Say(line, _lineSeconds);
            }
        }

        private void HandleLeak(BasicEnemy enemy)
        {
            if (enemy == null || Run == null)
            {
                return;
            }

            string kind = LessonStrings.CleanName(enemy.name);
            _leaks.TryGetValue(kind, out int count);
            _leaks[kind] = count + 1;
        }

        private void HandleFinished(RunOutcome outcome)
        {
            SetActive(_objectiveBox, false);
            if (outcome != RunOutcome.Lost)
            {
                return;
            }

            string worst = null;
            int most = 0;
            foreach (KeyValuePair<string, int> pair in _leaks)
            {
                if (pair.Value > most)
                {
                    most = pair.Value;
                    worst = pair.Key;
                }
            }

            ShownHint = LessonStrings.LossHint(worst);
            if (_hintText != null)
            {
                _hintText.text = ShownHint;
            }

            SetActive(_hintBox, true);
        }

        private static T InRunScene<T>(LevelRun run) where T : Component
        {
            s_roots.Clear();
            run.gameObject.scene.GetRootGameObjects(s_roots);
            for (int i = 0; i < s_roots.Count; i++)
            {
                T found = s_roots[i].GetComponentInChildren<T>(true);
                if (found != null)
                {
                    s_roots.Clear();
                    return found;
                }
            }

            s_roots.Clear();
            return null;
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }
    }
}
