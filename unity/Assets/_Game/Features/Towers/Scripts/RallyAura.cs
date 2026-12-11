using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Matabele Ant: it attacks nothing; every <see cref="Tower.FireInterval"/> its ring pulses and
    /// every other tower in its range fires faster for a while. How much faster is the tower's
    /// <see cref="Tower.Damage"/> read as a percent (20 = 20% faster), so its upgrade levels and the
    /// skill tree's per-tower damage effects raise it. Rallies do not stack (<see cref="TowerRally"/>).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class RallyAura : MonoBehaviour, ITowerSupport
    {
        [Tooltip("How much longer than one pulse a rally lasts, so it never flickers off between two pulses.")]
        [SerializeField, Min(1f)] private float _overlap = 1.25f;

        private Tower _tower;
        private float _untilNextPulse;

        /// <summary>The fire-rate factor a pulse gives now: 1 + Damage / 100.</summary>
        public float Factor => FactorFor(_tower != null ? _tower.SupportStrength : 0f);

        /// <summary>The rule: a strength of 20 makes towers fire 1.2 times as fast. Never below 1.</summary>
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
            _untilNextPulse -= Time.deltaTime;
            if (_untilNextPulse > 0f)
            {
                return;
            }

            _untilNextPulse = _tower.FireInterval;
            // A burrowed, stunned or missing Matabele rallies nobody; rallies already given run out on their own.
            if (_tower.CanAct && !_tower.IsMissing)
            {
                Pulse();
            }
        }

        private void Pulse()
        {
            float factor = Factor;
            float seconds = _tower.FireInterval * _overlap;
            Vector3 here = transform.position;
            float rangeSqr = _tower.Range * _tower.Range;
            IReadOnlyList<Tower> towers = TowerRegistry.All;

            bool ralliedAny = false;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower other = towers[i];
                if (other == null || other == _tower || (other.transform.position - here).sqrMagnitude > rangeSqr)
                {
                    continue;
                }

                other.Rally(factor, seconds);
                ralliedAny = true;
            }

            // The ring animation plays once per pulse that reached someone.
            if (ralliedAny)
            {
                _tower.ReportAbilityUsed();
            }
        }
    }
}
