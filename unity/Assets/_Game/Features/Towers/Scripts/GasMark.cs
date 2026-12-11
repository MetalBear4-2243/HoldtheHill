using System;
using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Gas Sapper: it attacks nothing. Every <see cref="Tower.FireInterval"/> it marks the toughest
    /// bug in its range (the most health left; it keeps a bug it has marked while that bug lives and stays
    /// in range). The marked bug takes more from every hit (<see cref="BasicEnemy.Mark"/>), and every
    /// tower of the sapper's kingdom in its range turns on that bug whenever it can reach it
    /// (<see cref="Tower.Focus"/>). How much more is the sapper's <see cref="Tower.Damage"/> read as a
    /// percent (25 = a quarter more), so its levels raise it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class GasMark : MonoBehaviour, ITowerSupport
    {
        public const string OverlayKind = "Mark";
        public const string BadgeKind = "Mark";

        [Tooltip("The towers of the sapper's kingdom: only these turn on the marked bug.")]
        [SerializeField] private TowerData[] _kin = Array.Empty<TowerData>();

        [Tooltip("How much longer than one beat a mark lasts, so it never drops between two beats.")]
        [SerializeField, Min(1f)] private float _overlap = 1.5f;

        [Header("Look")]
        [Tooltip("Worn by the marked bug (the sapper's gas cloud).")]
        [SerializeField] private Sprite[] _markFrames = Array.Empty<Sprite>();

        [Tooltip("Seconds each mark frame shows.")]
        [SerializeField, Min(0.01f)] private float _markFrameSeconds = 0.14f;

        [Tooltip("Colour of the pip a tower shows while it follows the mark.")]
        [SerializeField] private Color _badgeColour = new Color(0.55f, 0.85f, 0.2f, 1f);

        private readonly List<double> _healths = new List<double>();
        private readonly List<BasicEnemy> _candidates = new List<BasicEnemy>();
        private Tower _tower;
        private float _untilNextBeat;

        public IReadOnlyList<TowerData> Kin => _kin;

        /// <summary>The bug the sapper has marked, or null.</summary>
        public BasicEnemy Marked { get; private set; }

        /// <summary>How much more a hit on the marked bug does now: 1 + Damage / 100.</summary>
        public float Factor => FactorFor(_tower != null ? _tower.SupportStrength : 0f);

        /// <summary>The rule: a strength of 25 makes hits on the marked bug do 1.25 times as much. Never below 1.</summary>
        public static float FactorFor(float strengthPercent)
        {
            return 1f + Mathf.Max(0f, strengthPercent) / 100f;
        }

        /// <summary>
        /// The rule for which bug is marked: the one already marked, when it is among the candidates
        /// (<paramref name="keepIndex"/>); otherwise the one with the most health left, the earlier on a tie.
        /// -1 for no candidates.
        /// </summary>
        public static int Toughest(IReadOnlyList<double> health, int keepIndex)
        {
            if (health == null || health.Count == 0)
            {
                return -1;
            }

            if (keepIndex >= 0 && keepIndex < health.Count)
            {
                return keepIndex;
            }

            int best = 0;
            for (int i = 1; i < health.Count; i++)
            {
                if (health[i] > health[best])
                {
                    best = i;
                }
            }

            return best;
        }

        private void Awake()
        {
            _tower = GetComponent<Tower>();
        }

        private void Update()
        {
            _untilNextBeat -= Time.deltaTime;
            if (_untilNextBeat > 0f)
            {
                return;
            }

            _untilNextBeat = _tower.FireInterval;
            if (_tower.CanAct && !_tower.IsMissing)
            {
                Beat();
            }
            else
            {
                Marked = null;
            }
        }

        private void Beat()
        {
            Vector3 here = transform.position;
            float rangeSqr = _tower.Range * _tower.Range;
            _candidates.Clear();
            _healths.Clear();
            int keep = -1;
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (enemy == null || !enemy.IsActive || ((Vector2)(enemy.transform.position - here)).sqrMagnitude > rangeSqr)
                {
                    continue;
                }

                if (enemy == Marked)
                {
                    keep = _candidates.Count;
                }

                _candidates.Add(enemy);
                _healths.Add(enemy.CurrentHealth);
            }

            int pick = Toughest(_healths, keep);
            Marked = pick >= 0 ? _candidates[pick] : null;
            _candidates.Clear();
            if (Marked == null)
            {
                return;
            }

            float seconds = _tower.FireInterval * _overlap;
            Marked.Mark(Factor, seconds);
            StatusOverlay.Show(Marked, OverlayKind, _markFrames, _markFrameSeconds, seconds);

            IReadOnlyList<Tower> towers = TowerRegistry.All;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower other = towers[i];
                if (other == null || other == _tower || !TowerKin.Contains(_kin, other.ShopData)
                    || (other.transform.position - here).sqrMagnitude > rangeSqr)
                {
                    continue;
                }

                other.Focus(Marked, seconds);
                TowerBadge.Show(other, BadgeKind, _badgeColour, new Vector2(0f, -0.56f), seconds, TowerBadge.Shape.Cross);
            }

            _tower.ReportAbilityUsed();
        }
    }
}
