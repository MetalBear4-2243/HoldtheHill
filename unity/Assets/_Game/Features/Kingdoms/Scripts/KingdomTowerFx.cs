using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// The kingdom attack effect of a tower (or the plain set's before a kingdom is chosen): its shots
    /// wear the effect's travel loop, and every hit plays the impact where it lands. A tower that works
    /// through an ability (the Matabele rally) plays the impact on itself when it uses it.
    /// Set up by Tools > Hold the Hill > Kingdoms > Build Tower Art.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class KingdomTowerFx : MonoBehaviour
    {
        [Tooltip("Every kingdom's data, to find the chosen kingdom's art.")]
        [SerializeField] private KingdomRoster _roster;

        [Tooltip("This tower's shop data: the key the kingdom art is listed under.")]
        [SerializeField] private TowerData _tower;

        [Tooltip("Draw order of the impact above the tower's own sprite.")]
        [SerializeField] private int _impactOrderAbove = 20;

        private Tower _owner;
        private SpriteRenderer _towerRenderer;

        private void Awake()
        {
            _owner = GetComponent<Tower>();
            _towerRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            _owner.Fired += HandleFired;
            _owner.HitAny += HandleHit;
            _owner.AbilityUsed += HandleAbilityUsed;
        }

        private void OnDisable()
        {
            _owner.Fired -= HandleFired;
            _owner.HitAny -= HandleHit;
            _owner.AbilityUsed -= HandleAbilityUsed;
        }

        private void HandleFired(Projectile shot)
        {
            KingdomTowerArt.Entry entry = KingdomTowerLook.ForChosen(_roster, _tower);
            if (shot == null || entry == null || entry.Travel == null || entry.Travel.Length == 0
                || !shot.TryGetComponent(out SpriteRenderer renderer))
            {
                return;
            }

            if (!shot.TryGetComponent(out KingdomFxPlayer player))
            {
                player = shot.gameObject.AddComponent<KingdomFxPlayer>();
            }

            player.Play(entry.Travel, entry.TravelFrameSeconds, loop: true);
        }

        private void HandleHit(BasicEnemy enemy)
        {
            if (enemy != null)
            {
                PlayImpact(enemy.transform.position);
            }
        }

        private void HandleAbilityUsed()
        {
            PlayImpact(transform.position);
        }

        private void PlayImpact(Vector3 where)
        {
            KingdomTowerArt.Entry entry = KingdomTowerLook.ForChosen(_roster, _tower);
            if (entry == null || entry.Impact == null || entry.Impact.Length == 0)
            {
                return;
            }

            var impact = new GameObject("Impact", typeof(SpriteRenderer));
            impact.transform.position = where;
            var renderer = impact.GetComponent<SpriteRenderer>();
            if (_towerRenderer != null)
            {
                renderer.sortingLayerID = _towerRenderer.sortingLayerID;
                renderer.sortingOrder = _towerRenderer.sortingOrder + _impactOrderAbove;
            }

            impact.AddComponent<KingdomFxPlayer>().Play(entry.Impact, entry.ImpactFrameSeconds, loop: false);
        }
    }
}
