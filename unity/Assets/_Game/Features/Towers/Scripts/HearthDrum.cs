using System;
using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Hearth Drummer: it attacks nothing. Every <see cref="Tower.FireInterval"/> its drum sounds, and
    /// until the next beat every tower of its kingdom in range sets a burn with each hit it lands
    /// (<see cref="Burn"/>). The burn is a share of the hitting tower's own damage; the share is the
    /// drummer's <see cref="Tower.Damage"/> read as a percent (30 = 30% a second), so its levels raise it.
    /// A hotter burn already on a bug is never put out by this one.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class HearthDrum : MonoBehaviour, ITowerSupport
    {
        public const string BadgeKind = "Hearth";

        [Tooltip("The towers of the drummer's kingdom: only these are kindled.")]
        [SerializeField] private TowerData[] _kin = Array.Empty<TowerData>();

        [Tooltip("Seconds a burn set by a kindled tower lasts.")]
        [SerializeField, Min(0.1f)] private float _burnSeconds = 2.5f;

        [Header("Look")]
        [Tooltip("Worn by a bug set burning (FxStatusOverlay Burn).")]
        [SerializeField] private Sprite[] _overlayFrames = Array.Empty<Sprite>();

        [Tooltip("Seconds each overlay frame shows.")]
        [SerializeField, Min(0.01f)] private float _overlayFrameSeconds = 0.12f;

        [Tooltip("Colour of the pip a kindled tower shows.")]
        [SerializeField] private Color _badgeColour = new Color(1f, 0.45f, 0.1f, 1f);

        private readonly Dictionary<Tower, Action<BasicEnemy>> _kindled = new Dictionary<Tower, Action<BasicEnemy>>();
        private readonly List<Tower> _scratch = new List<Tower>();
        private readonly HashSet<Tower> _inRange = new HashSet<Tower>();
        private Tower _tower;
        private float _untilNextBeat;

        public IReadOnlyList<TowerData> Kin => _kin;

        public float BurnSeconds => _burnSeconds;

        /// <summary>How many towers the drum kindles now.</summary>
        public int KindledCount => _kindled.Count;

        /// <summary>The burn a kindled tower's hit sets, as a share of that hit per second.</summary>
        public float Share => ShareFor(_tower != null ? _tower.SupportStrength : 0f);

        /// <summary>The rule: a strength of 30 burns for 30% of the hit each second.</summary>
        public static float ShareFor(float strengthPercent)
        {
            return Mathf.Max(0f, strengthPercent) / 100f;
        }

        private void Awake()
        {
            _tower = GetComponent<Tower>();
        }

        private void OnDisable()
        {
            LetGoOfAll();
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
                LetGoOfAll();
            }
        }

        private void Beat()
        {
            Vector3 here = transform.position;
            float rangeSqr = _tower.Range * _tower.Range;
            IReadOnlyList<Tower> towers = TowerRegistry.All;
            _inRange.Clear();
            for (int i = 0; i < towers.Count; i++)
            {
                Tower other = towers[i];
                if (other == null || other == _tower || !TowerKin.Contains(_kin, other.ShopData)
                    || (other.transform.position - here).sqrMagnitude > rangeSqr)
                {
                    continue;
                }

                _inRange.Add(other);
                if (!_kindled.ContainsKey(other))
                {
                    Tower kindled = other;
                    Action<BasicEnemy> onHit = enemy => Kindle(kindled, enemy);
                    other.HitAny += onHit;
                    _kindled.Add(other, onHit);
                }

                TowerBadge.Show(other, BadgeKind, _badgeColour, new Vector2(-0.38f, 0.42f), _tower.FireInterval * 1.25f, TowerBadge.Shape.Diamond);
            }

            // Towers that left the ring (sold, taken by a hazard) are let go.
            _scratch.Clear();
            foreach (KeyValuePair<Tower, Action<BasicEnemy>> pair in _kindled)
            {
                if (!_inRange.Contains(pair.Key))
                {
                    _scratch.Add(pair.Key);
                }
            }

            for (int i = 0; i < _scratch.Count; i++)
            {
                LetGo(_scratch[i]);
            }

            if (_inRange.Count > 0)
            {
                _tower.ReportAbilityUsed();
            }
        }

        private void Kindle(Tower hitter, BasicEnemy enemy)
        {
            if (hitter == null)
            {
                return;
            }

            Burn.Ignite(enemy, hitter.Damage * Share, _burnSeconds, _overlayFrames, _overlayFrameSeconds);
        }

        private void LetGo(Tower other)
        {
            if (_kindled.TryGetValue(other, out Action<BasicEnemy> onHit))
            {
                if (other != null)
                {
                    other.HitAny -= onHit;
                }

                _kindled.Remove(other);
            }
        }

        private void LetGoOfAll()
        {
            foreach (KeyValuePair<Tower, Action<BasicEnemy>> pair in _kindled)
            {
                if (pair.Key != null)
                {
                    pair.Key.HitAny -= pair.Value;
                }
            }

            _kindled.Clear();
        }
    }
}
