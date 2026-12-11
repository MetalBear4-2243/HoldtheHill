using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Mallet Drummer: it attacks nothing; every <see cref="Tower.FireInterval"/> it knocks up
    /// scaffolds, and every other tower in its range reaches further for a while. How much further is
    /// the tower's <see cref="Tower.Damage"/> read as a percent (15 = 15% more range), so its levels
    /// raise it. Scaffolds do not stack, and one drummer does not lengthen another's reach.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class ScaffoldAura : MonoBehaviour, ITowerSupport
    {
        public const string BadgeKind = "Scaffold";

        [Tooltip("How much longer than one beat a scaffold lasts, so it never drops between two beats.")]
        [SerializeField, Min(1f)] private float _overlap = 1.25f;

        [Tooltip("Colour of the pip a scaffolded tower shows.")]
        [SerializeField] private Color _badgeColour = new Color(0.85f, 0.65f, 0.35f, 1f);

        [Tooltip("The picture a scaffolded tower wears (a small timber frame). Empty: a plain plank pip in the colour above.")]
        [SerializeField] private Sprite _badgeSprite;

        private Tower _tower;
        private float _untilNextBeat;

        /// <summary>The range factor a beat gives now: 1 + Damage / 100.</summary>
        public float Factor => FactorFor(_tower != null ? _tower.SupportStrength : 0f);

        /// <summary>The rule: a strength of 15 makes towers reach 1.15 times as far. Never below 1.</summary>
        public static float FactorFor(float strengthPercent)
        {
            return 1f + Mathf.Max(0f, strengthPercent) / 100f;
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
        }

        private void Beat()
        {
            float factor = Factor;
            float seconds = _tower.FireInterval * _overlap;
            Vector3 here = transform.position;
            // The drummer's own reach is never scaffolded, so the ring it helps in does not creep outward.
            float rangeSqr = _tower.Range * _tower.Range;
            IReadOnlyList<Tower> towers = TowerRegistry.All;

            bool reachedAny = false;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower other = towers[i];
                if (other == null || other == _tower || (other.transform.position - here).sqrMagnitude > rangeSqr
                    || other.TryGetComponent(out ScaffoldAura _))
                {
                    continue;
                }

                other.Scaffold(factor, seconds);
                if (_badgeSprite != null)
                {
                    TowerBadge.Show(other, BadgeKind, _badgeSprite, new Vector2(0.4f, 0.4f), seconds);
                }
                else
                {
                    TowerBadge.Show(other, BadgeKind, _badgeColour, new Vector2(0.38f, 0.42f), seconds, TowerBadge.Shape.Plank);
                }
                reachedAny = true;
            }

            if (reachedAny)
            {
                _tower.ReportAbilityUsed();
            }
        }
    }
}
