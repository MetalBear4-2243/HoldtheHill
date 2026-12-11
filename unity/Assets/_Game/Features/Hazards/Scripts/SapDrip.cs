using System.Collections.Generic;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Hazards
{
    /// <summary>
    /// A fat drop of tree sap falling on one spot. A round shadow grows there for a warning spell,
    /// then the drop lands: it leaves a sap puddle (the Sap Ant's puddle, bigger and longer-lived)
    /// that slows enemies, and it gums every tower close by that is not burrowed, which is stunned
    /// for a moment. On the road it is a gift; on a tower it is a nuisance.
    /// </summary>
    [DisallowMultipleComponent]
    public class SapDrip : MonoBehaviour
    {
        [Tooltip("Seconds the shadow grows before the drop lands. Time enough to burrow.")]
        [SerializeField, Min(0f)] private float _warningSeconds = 2f;

        [Tooltip("Unburrowed towers this close to the landing spot are gummed, in world units.")]
        [SerializeField, Min(0.1f)] private float _towerRadius = 0.8f;

        [Tooltip("Seconds a gummed tower is stunned.")]
        [SerializeField, Min(0.1f)] private float _gumSeconds = 3f;

        [Tooltip("The puddle left where the drop lands (a variant of the Sap Ant's puddle).")]
        [SerializeField] private GameObject _puddlePrefab;

        [Tooltip("The growing shadow (art: hazard_sap_shadow). Scaled from small to the gum radius over the warning.")]
        [SerializeField] private SpriteRenderer _shadow;

        private float _age;
        private Vector3 _shadowFullScale = Vector3.one;

        /// <summary>The puddle this drop left, once it has landed.</summary>
        public GameObject Puddle { get; private set; }

        private void Start()
        {
            if (_shadow != null)
            {
                // The shadow's sprite is drawn one unit across; full size covers the gum radius.
                _shadowFullScale = Vector3.one * (_towerRadius * 2f);
                _shadow.transform.localScale = _shadowFullScale * 0.2f;
            }

            HazardAnnouncer.Warn(HazardKind.SapDrip, _warningSeconds, transform.position);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age < _warningSeconds)
            {
                if (_shadow != null)
                {
                    _shadow.transform.localScale = _shadowFullScale * Mathf.Lerp(0.2f, 1f, _age / _warningSeconds);
                }

                return;
            }

            Land();
            HazardAnnouncer.Start(HazardKind.SapDrip, transform.position);
            Destroy(gameObject);
        }

        private void Land()
        {
            Vector3 here = transform.position;
            if (_puddlePrefab != null)
            {
                Puddle = Instantiate(_puddlePrefab, here, Quaternion.identity, transform.parent);
            }

            float radiusSqr = _towerRadius * _towerRadius;
            IReadOnlyList<Tower> towers = TowerRegistry.All;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower tower = towers[i];
                if (tower != null && !tower.Burrowed && (tower.transform.position - here).sqrMagnitude <= radiusSqr)
                {
                    tower.Stun(_gumSeconds);
                }
            }
        }
    }
}
