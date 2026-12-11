using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The left rail's hazard forecast: the next hazard's icon, its name and the seconds until it
    /// starts, or "Clear skies". A hazard announced through <see cref="RailFeed.AnnounceHazard"/> wins;
    /// without one it reads what the level's <see cref="HazardScheduler"/> will spawn this run
    /// (<see cref="HazardScheduler.ActiveEntries"/>: a battlefield's own list, else the level's asset;
    /// the hazards due this wave count down, a later wave's hazard is named with its wave).
    /// <para>
    /// It is also the bridge from <see cref="HazardAnnouncer"/> to the rail: every hazard's own warning
    /// is passed to <see cref="RailFeed.AnnounceHazard"/> with the hazard's own name, and while this
    /// block is on screen the hazards' stand-in banner on the map is switched off
    /// (<see cref="HazardAnnouncer.ShowOwnBanner"/>). The one-line answer the banner carried ("Press B
    /// to burrow ...") is raised as <see cref="AnswerRequested"/>; the Queen's speech line says it.
    /// </para>
    /// </summary>
    public class RailHazardForecast : LevelRunListener
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _line;

        [Tooltip("How long an announced hazard stays on the plate after it starts, in game seconds.")]
        [SerializeField, Min(0f)] private float _lingerSeconds = 3f;

        [Tooltip("The same hazard's answer line is not said again within this many game seconds (wasp stingers come in volleys).")]
        [SerializeField, Min(0f)] private float _answerRepeatSeconds = 8f;

        /// <summary>
        /// A hazard was announced and this is its one-line answer ("Press B to burrow ..."). The lesson
        /// director says it through the Queen. Static, cleared on every Play.
        /// </summary>
        public static event System.Action<string> AnswerRequested;

        private EnemySpawner _spawner;
        private HazardScheduler _scheduler;
        private Sprite _spawnedIcon;
        private int _spawnedFrame = -1;
        private HazardKind _lastAnswerKind;
        private float _lastAnswerAt = float.NegativeInfinity;
        private int _wave;
        private float _waveStartedAt;
        private int _secondsShown = int.MinValue;
        private string _nameShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AnswerRequested = null;
        }

        protected override void OnEnable()
        {
            HazardAnnouncer.HazardWarning += HandleWarning;
            HazardScheduler.HazardSpawned += HandleSpawned;
            // The rail shows the warning now, so the hazards' own banner on the map stays away.
            HazardAnnouncer.ShowOwnBanner = false;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            HazardAnnouncer.HazardWarning -= HandleWarning;
            HazardScheduler.HazardSpawned -= HandleSpawned;
            HazardAnnouncer.ShowOwnBanner = true;
        }

        // A scheduled hazard was just made; its own warning follows in the same frame (from its Start).
        private void HandleSpawned(GameObject hazard, LevelHazardSchedule.Entry entry)
        {
            _spawnedIcon = IconOf(hazard, out _);
            _spawnedFrame = Time.frameCount;
        }

        private void HandleWarning(HazardNotice notice)
        {
            if (Run == null)
            {
                return;
            }

            // The picture is the scheduled hazard's own sprite when it was made this frame or the last;
            // a hazard nobody scheduled (a stinger, the Antlion's pit, rotten Honeydew) shows its name alone.
            Sprite icon = Time.frameCount - _spawnedFrame <= 1 ? _spawnedIcon : null;
            // A hazard no schedule made (a wasp's stinger, rotten Honeydew, the Antlion's pit) has its icon by key.
            if (icon == null && RailFeed.IconByKey != null)
            {
                icon = RailFeed.IconByKey(notice.IconKey);
            }
            RailFeed.AnnounceHazard(notice.Name, icon, notice.SecondsUntilHit);

            bool repeat = notice.Kind == _lastAnswerKind && Time.time - _lastAnswerAt < _answerRepeatSeconds;
            if (!repeat && !string.IsNullOrEmpty(notice.Answer))
            {
                _lastAnswerKind = notice.Kind;
                _lastAnswerAt = Time.time;
                AnswerRequested?.Invoke(notice.Name + ": " + notice.Answer);
            }
        }

        protected override void Bind(LevelRun run)
        {
            _spawner = run.Spawner;
            // The scheduler sits in the level scene; found once per run, not per frame. Its entries are
            // read each time: a battlefield sets its own list after the run has started.
            _scheduler = FindAnyObjectByType<HazardScheduler>();
            _lastAnswerAt = float.NegativeInfinity;
            _wave = 0;
            if (_spawner != null)
            {
                _spawner.onWaveStarted.AddListener(HandleWaveStarted);
            }

            Show(null, null, Color.white, FrameStrings.HazardClear);
        }

        protected override void Unbind(LevelRun run)
        {
            if (_spawner != null)
            {
                _spawner.onWaveStarted.RemoveListener(HandleWaveStarted);
                _spawner = null;
            }

            _scheduler = null;
            RailFeed.ClearRunScoped();
            Show(null, null, Color.white, FrameStrings.HazardClear);
        }

        private void HandleWaveStarted(int wave, int total)
        {
            _wave = wave;
            _waveStartedAt = Time.time;
        }

        // The countdown is redrawn when its shown second changes, not every frame.
        private void Update()
        {
            if (Run == null)
            {
                return;
            }

            if (RailFeed.HazardAnnounced)
            {
                float left = RailFeed.HazardStartsAt - Time.time;
                if (left < -_lingerSeconds)
                {
                    RailFeed.ClearHazard();
                    return;
                }

                ShowCountdown(RailFeed.HazardName, RailFeed.HazardIcon, Color.white, left);
                return;
            }

            if (!FromSchedule())
            {
                if (_nameShown != null)
                {
                    Show(null, null, Color.white, FrameStrings.HazardClear);
                }
            }
        }

        // The soonest hazard still to start on this wave, else the first one on a later wave.
        private bool FromSchedule()
        {
            if (_scheduler == null)
            {
                return false;
            }

            System.Collections.Generic.IReadOnlyList<LevelHazardSchedule.Entry> entries = _scheduler.ActiveEntries;
            float sinceWave = Time.time - _waveStartedAt;
            int soonest = -1;
            int later = -1;
            for (int i = 0; i < entries.Count; i++)
            {
                LevelHazardSchedule.Entry entry = entries[i];
                if (entry.Hazard == null)
                {
                    continue;
                }

                if (entry.Wave == _wave && _wave > 0 && entry.Delay - sinceWave > -_lingerSeconds)
                {
                    if (soonest < 0 || entry.Delay < entries[soonest].Delay)
                    {
                        soonest = i;
                    }
                }
                else if (entry.Wave > _wave && (later < 0 || entry.Wave < entries[later].Wave))
                {
                    later = i;
                }
            }

            if (soonest >= 0)
            {
                LevelHazardSchedule.Entry entry = entries[soonest];
                Sprite icon = IconOf(entry.Hazard, out Color tint);
                ShowCountdown(FrameStrings.HazardName(entry.Hazard.name), icon, tint, entry.Delay - sinceWave);
                return true;
            }

            if (later >= 0)
            {
                LevelHazardSchedule.Entry entry = entries[later];
                string name = FrameStrings.HazardName(entry.Hazard.name);
                if (_nameShown != name || _secondsShown != -entry.Wave - 1000)
                {
                    Sprite icon = IconOf(entry.Hazard, out Color tint);
                    Show(name, icon, tint, string.Format(FrameStrings.HazardWaveFormat, name, entry.Wave));
                    _secondsShown = -entry.Wave - 1000;
                }

                return true;
            }

            return false;
        }

        private void ShowCountdown(string name, Sprite icon, Color tint, float secondsLeft)
        {
            int seconds = secondsLeft > 0f ? Mathf.CeilToInt(secondsLeft) : 0;
            if (name == _nameShown && seconds == _secondsShown)
            {
                return;
            }

            Show(name, icon, tint, seconds > 0
                ? string.Format(FrameStrings.HazardSecondsFormat, name, seconds)
                : string.Format(FrameStrings.HazardNow, name));
            _secondsShown = seconds;
        }

        private void Show(string name, Sprite icon, Color tint, string line)
        {
            _nameShown = name;
            _secondsShown = int.MinValue;
            if (_icon != null)
            {
                _icon.enabled = icon != null;
                _icon.sprite = icon;
                _icon.color = tint;
            }

            if (_line != null)
            {
                _line.text = line;
            }
        }

        private static Sprite IconOf(GameObject hazard, out Color tint)
        {
            tint = Color.white;
            // The art wiring's 64 px forecast icon for this prefab, when there is one.
            Sprite fed = hazard != null && RailFeed.EnemyIcon != null ? RailFeed.EnemyIcon(hazard) : null;
            if (fed != null)
            {
                return fed;
            }

            SpriteRenderer body = hazard != null ? hazard.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (body == null)
            {
                return null;
            }

            tint = new Color(body.color.r, body.color.g, body.color.b, 1f);
            return body.sprite;
        }
    }
}
