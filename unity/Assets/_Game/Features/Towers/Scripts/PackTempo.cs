using System.Collections.Generic;
using HoldTheHill.Core;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Bivouac's pack: it bites faster for each other tower of its own kind standing beside it, up
    /// to a cap (<see cref="Tower.TraitTempo"/>, which multiplies with a rally). A neighbour that is
    /// still building, burrowed or stunned does not count. One pip over the tower per neighbour counted.
    /// </summary>
    [DisallowMultipleComponent]
    public class PackTempo : TowerTrait
    {
        [Tooltip("How near another tower of the same kind must stand to count, in world units (1.5 takes the eight cells around).")]
        [SerializeField, Min(0.1f)] private float _reach = 1.5f;

        [Tooltip("Fire rate gained per neighbour (0.12 = 12% faster).")]
        [SerializeField, Min(0f)] private float _perNeighbour = 0.12f;

        [Tooltip("Most neighbours that count.")]
        [SerializeField, Min(1)] private int _maxNeighbours = 3;

        [Tooltip("Seconds between counts.")]
        [SerializeField, Min(0.05f)] private float _checkSeconds = 0.25f;

        [Header("Look")]
        [Tooltip("Colour of the pips over the tower, one per neighbour counted.")]
        [SerializeField] private Color _pipColour = new Color(1f, 0.78f, 0.25f, 1f);

        private readonly List<SpriteRenderer> _pips = new List<SpriteRenderer>();
        private float _untilNextCheck;

        /// <summary>Neighbours counted at the last check, capped.</summary>
        public int Neighbours { get; private set; }

        /// <summary>The fire-rate factor the pack gives now.</summary>
        public float Factor => FactorFor(Neighbours, _perNeighbour, _maxNeighbours);

        /// <summary>The rule: 1 + per neighbour, for at most <paramref name="maxNeighbours"/> of them. Never below 1.</summary>
        public static float FactorFor(int neighbours, float perNeighbour, int maxNeighbours)
        {
            int counted = Mathf.Clamp(neighbours, 0, Mathf.Max(0, maxNeighbours));
            return 1f + counted * Mathf.Max(0f, perNeighbour);
        }

        /// <summary>True when a tower <paramref name="sqrDistance"/> away (squared) is beside this one.</summary>
        public static bool IsBeside(float sqrDistance, float reach)
        {
            return sqrDistance <= reach * reach;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Tower.TraitTempo = 1f;
        }

        private void Update()
        {
            _untilNextCheck -= Time.deltaTime;
            if (_untilNextCheck > 0f)
            {
                return;
            }

            _untilNextCheck = _checkSeconds;
            Neighbours = Mathf.Min(CountNeighbours(), _maxNeighbours);
            Tower.TraitTempo = Factor;
            ShowPips(Neighbours);
        }

        private int CountNeighbours()
        {
            TowerData kind = Tower.ShopData;
            if (kind == null || !Tower.CanAct)
            {
                return 0;
            }

            int count = 0;
            Vector3 here = transform.position;
            IReadOnlyList<Tower> towers = TowerRegistry.All;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower other = towers[i];
                if (other == null || other == Tower || other.ShopData != kind || !other.CanAct)
                {
                    continue;
                }

                if (IsBeside((other.transform.position - here).sqrMagnitude, _reach))
                {
                    count++;
                }
            }

            return count;
        }

        // Small squares in a row over the tower; made the first time a neighbour counts.
        private void ShowPips(int count)
        {
            while (_pips.Count < count)
            {
                var pip = new GameObject("Pack Pip").AddComponent<SpriteRenderer>();
                pip.transform.SetParent(transform, false);
                pip.sprite = SpriteUtil.Square;
                pip.color = _pipColour;
                pip.sortingOrder = 30;
                pip.transform.localScale = Vector3.one * 0.12f;
                _pips.Add(pip);
            }

            for (int i = 0; i < _pips.Count; i++)
            {
                bool on = i < count;
                _pips[i].enabled = on;
                if (on)
                {
                    _pips[i].transform.localPosition = new Vector3((i - (count - 1) * 0.5f) * 0.18f, 0.62f, 0f);
                }
            }
        }
    }
}
