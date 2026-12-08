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
    /// without one it reads the level's own <see cref="LevelHazardSchedule"/> (the hazards due this
    /// wave count down, a later wave's hazard is named with its wave).
    /// </summary>
    public class RailHazardForecast : LevelRunListener
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _line;

        [Tooltip("How long an announced hazard stays on the plate after it starts, in game seconds.")]
        [SerializeField, Min(0f)] private float _lingerSeconds = 3f;

        private EnemySpawner _spawner;
        private LevelHazardSchedule _schedule;
        private int _wave;
        private float _waveStartedAt;
        private int _secondsShown = int.MinValue;
        private string _nameShown;

        protected override void Bind(LevelRun run)
        {
            _spawner = run.Spawner;
            // The scheduler sits in the level scene; found once per run, not per frame.
            HazardScheduler scheduler = FindAnyObjectByType<HazardScheduler>();
            _schedule = scheduler != null ? scheduler.Schedule : null;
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

            _schedule = null;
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
            if (_schedule == null)
            {
                return false;
            }

            float sinceWave = Time.time - _waveStartedAt;
            int soonest = -1;
            int later = -1;
            for (int i = 0; i < _schedule.Entries.Count; i++)
            {
                LevelHazardSchedule.Entry entry = _schedule.Entries[i];
                if (entry.Hazard == null)
                {
                    continue;
                }

                if (entry.Wave == _wave && _wave > 0 && entry.Delay - sinceWave > -_lingerSeconds)
                {
                    if (soonest < 0 || entry.Delay < _schedule.Entries[soonest].Delay)
                    {
                        soonest = i;
                    }
                }
                else if (entry.Wave > _wave && (later < 0 || entry.Wave < _schedule.Entries[later].Wave))
                {
                    later = i;
                }
            }

            if (soonest >= 0)
            {
                LevelHazardSchedule.Entry entry = _schedule.Entries[soonest];
                Sprite icon = IconOf(entry.Hazard, out Color tint);
                ShowCountdown(FrameStrings.HazardName(entry.Hazard.name), icon, tint, entry.Delay - sinceWave);
                return true;
            }

            if (later >= 0)
            {
                LevelHazardSchedule.Entry entry = _schedule.Entries[later];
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
