using System.Collections.Generic;
using HoldTheHill.Features.GameFlow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The left rail's wave tracker: one pip per wave (a cleared wave is filled, a wave on the map shows a
    /// small dot and pulses, a wave to come is hollow: three shapes, not colours) and under it what the next wave brings: up to four enemy
    /// kinds, each with its icon and how many, read from <see cref="EnemySpawner.GetWave"/>.
    /// </summary>
    public class RailWaveTracker : LevelRunListener
    {
        public enum Pip
        {
            ToCome,
            OnTheMap,
            Cleared,
        }

        /// <summary>One enemy kind in a wave and how many of it.</summary>
        public struct Kind
        {
            public GameObject Prefab;
            public int Count;
        }

        [Tooltip("The pips, in wave order. Waves beyond the last pip are not drawn.")]
        [SerializeField] private Image[] _pips = new Image[0];

        [Tooltip("Each pip's fill, the same length as the pips: off for a wave to come.")]
        [SerializeField] private Image[] _pipFills = new Image[0];

        [Tooltip("The 'Next:' heading; reads 'Last wave is out' when nothing is left to send.")]
        [SerializeField] private TMP_Text _nextTitle;

        [Tooltip("Icons for the next wave's enemy kinds, most numerous first.")]
        [SerializeField] private Image[] _nextIcons = new Image[0];

        [Tooltip("The count under each icon.")]
        [SerializeField] private TMP_Text[] _nextCounts = new TMP_Text[0];

        [Tooltip("Shown when the next wave has more kinds than icons: '+2 more'.")]
        [SerializeField] private TMP_Text _more;

        [Tooltip("How far a pulsing pip grows, as a share of its size.")]
        [SerializeField, Range(0f, 0.6f)] private float _pulse = 0.3f;

        [Tooltip("The fill's inset from the pip's edge for a cleared wave (a full square).")]
        [SerializeField, Min(0f)] private float _clearedInset = 3f;

        [Tooltip("The fill's inset for the wave on the map (a small dot in the middle).")]
        [SerializeField, Min(0f)] private float _onTheMapInset = 7f;

        private readonly List<Kind> _kinds = new List<Kind>();
        private EnemySpawner _spawner;
        private int _total = -1;
        private int _started;
        private int _cleared;

        protected override void OnEnable()
        {
            RailFeed.Changed += ShowNext;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            RailFeed.Changed -= ShowNext;
        }

        protected override void Bind(LevelRun run)
        {
            _spawner = run.Spawner;
            if (_spawner == null)
            {
                Redraw();
                return;
            }

            _spawner.onWaveStarted.AddListener(HandleStarted);
            _spawner.onWaveCleared.AddListener(HandleCleared);
            ReadSpawner();
        }

        protected override void Unbind(LevelRun run)
        {
            if (_spawner != null)
            {
                _spawner.onWaveStarted.RemoveListener(HandleStarted);
                _spawner.onWaveCleared.RemoveListener(HandleCleared);
                _spawner = null;
            }

            _total = -1;
            Redraw();
        }

        private void HandleStarted(int wave, int total)
        {
            _started = Mathf.Max(_started, wave);
            _total = total;
            Redraw();
        }

        private void HandleCleared(int wave)
        {
            _cleared = Mathf.Max(_cleared, wave);
            Redraw();
        }

        // Catches a run joined part way and a map battle's waves arriving after the run started.
        private void ReadSpawner()
        {
            bool spawning = _spawner.IsSpawning;
            _total = _spawner.TotalWaves;
            _started = Mathf.Min(_total, spawning ? _spawner.CurrentWaveIndex + 1 : _spawner.CurrentWaveIndex);
            _cleared = !spawning && _spawner.LivingEnemyCount == 0 ? _started : Mathf.Max(0, _started - 1);
            Redraw();
        }

        private void Update()
        {
            if (_spawner == null)
            {
                return;
            }

            if (_spawner.TotalWaves != _total)
            {
                ReadSpawner();
            }

            // Unscaled, so the pips keep breathing while the game is paused.
            // Slow and small (play-test 1): the shared swell, a third of the old size change.
            float size = 1f + _pulse / 3f * HoldTheHill.Core.Animation.Glimmer.Wave();
            for (int i = _cleared; i < _started && i < _pips.Length; i++)
            {
                _pips[i].rectTransform.localScale = new Vector3(size, size, 1f);
            }
        }

        private void Redraw()
        {
            int shown = Mathf.Max(0, _spawner != null ? _total : 0);
            for (int i = 0; i < _pips.Length; i++)
            {
                bool used = i < shown;
                _pips[i].gameObject.SetActive(used);
                if (!used)
                {
                    continue;
                }

                Pip state = StateOf(i, _started, _cleared);
                _pips[i].rectTransform.localScale = Vector3.one;
                if (i < _pipFills.Length && _pipFills[i] != null)
                {
                    // Done, now and to come differ in shape (AX, 12-08): a full square, a dot, an empty box.
                    Image fill = _pipFills[i];
                    fill.enabled = state != Pip.ToCome;
                    float inset = FillInset(state, _clearedInset, _onTheMapInset);
                    fill.rectTransform.offsetMin = new Vector2(inset, inset);
                    fill.rectTransform.offsetMax = new Vector2(-inset, -inset);
                }
            }

            ShowNext();
        }

        private void ShowNext()
        {
            Wave next = _spawner != null ? _spawner.GetWave(_started) : null;
            CountKinds(next, _kinds);
            if (_nextTitle != null)
            {
                _nextTitle.text = next != null || _spawner == null ? FrameStrings.NextTitle : FrameStrings.NextNone;
            }

            for (int i = 0; i < _nextIcons.Length; i++)
            {
                bool used = i < _kinds.Count;
                _nextIcons[i].gameObject.SetActive(used);
                if (i < _nextCounts.Length && _nextCounts[i] != null)
                {
                    _nextCounts[i].gameObject.SetActive(used);
                    if (used)
                    {
                        _nextCounts[i].text = string.Format(FrameStrings.EnemyCountFormat, _kinds[i].Count);
                    }
                }

                if (used)
                {
                    Sprite icon = IconFor(_kinds[i].Prefab, out Color tint);
                    _nextIcons[i].sprite = icon;
                    _nextIcons[i].color = tint;
                    _nextIcons[i].enabled = icon != null;
                }
            }

            if (_more != null)
            {
                int hidden = _kinds.Count - _nextIcons.Length;
                _more.gameObject.SetActive(hidden > 0);
                if (hidden > 0)
                {
                    _more.text = string.Format(FrameStrings.MoreKindsFormat, hidden);
                }
            }
        }

        private static Sprite IconFor(GameObject prefab, out Color tint)
        {
            tint = Color.white;
            Sprite fed = RailFeed.EnemyIcon != null ? RailFeed.EnemyIcon(prefab) : null;
            if (fed != null)
            {
                return fed;
            }

            SpriteRenderer body = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (body == null)
            {
                return null;
            }

            tint = new Color(body.color.r, body.color.g, body.color.b, 1f);
            return body.sprite;
        }

        /// <summary>How far a pip's fill sits in from its edge: full for a cleared wave, a dot for the wave on the map.</summary>
        public static float FillInset(Pip state, float clearedInset, float onTheMapInset)
        {
            return state == Pip.OnTheMap ? onTheMapInset : clearedInset;
        }

        /// <summary>What pip <paramref name="index"/> (from 0) shows when <paramref name="started"/> waves were sent and <paramref name="cleared"/> of them are cleared.</summary>
        public static Pip StateOf(int index, int started, int cleared)
        {
            if (index < cleared)
            {
                return Pip.Cleared;
            }

            return index < started ? Pip.OnTheMap : Pip.ToCome;
        }

        /// <summary>
        /// The enemy kinds of <paramref name="wave"/> with their counts, most numerous first (ties keep
        /// the order they come out in). Empty for a null wave.
        /// </summary>
        public static void CountKinds(Wave wave, List<Kind> into)
        {
            into.Clear();
            if (wave == null || wave.enemies == null)
            {
                return;
            }

            for (int i = 0; i < wave.enemies.Count; i++)
            {
                EnemySpawnEntry entry = wave.enemies[i];
                if (entry == null || entry.enemyPrefab == null)
                {
                    continue;
                }

                int at = -1;
                for (int k = 0; k < into.Count; k++)
                {
                    if (into[k].Prefab == entry.enemyPrefab)
                    {
                        at = k;
                        break;
                    }
                }

                if (at < 0)
                {
                    into.Add(new Kind { Prefab = entry.enemyPrefab, Count = 1 });
                }
                else
                {
                    Kind kind = into[at];
                    kind.Count++;
                    into[at] = kind;
                }
            }

            // Insertion sort: stable, and a wave has a handful of kinds.
            for (int i = 1; i < into.Count; i++)
            {
                Kind moving = into[i];
                int j = i - 1;
                while (j >= 0 && into[j].Count < moving.Count)
                {
                    into[j + 1] = into[j];
                    j--;
                }

                into[j + 1] = moving;
            }
        }
    }
}
