using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// Base for the small component that makes one kingdom's tower its own: it sits on the tower's prefab
    /// variant beside <see cref="Tower"/>, holds the tower, and hears every hit the tower lands
    /// (<see cref="Tower.HitAny"/>: melee, a shot, a splash, a pool). A new tower is a data asset, a
    /// prefab variant and one of these (<see cref="IgniteOnHit"/>, <see cref="PackTempo"/>).
    /// </summary>
    [RequireComponent(typeof(Tower))]
    public abstract class TowerTrait : MonoBehaviour
    {
        /// <summary>The tower this trait belongs to.</summary>
        protected Tower Tower { get; private set; }

        protected virtual void Awake()
        {
            Tower = GetComponent<Tower>();
        }

        protected virtual void OnEnable()
        {
            Tower.HitAny += OnHit;
        }

        protected virtual void OnDisable()
        {
            Tower.HitAny -= OnHit;
        }

        /// <summary>The tower hit <paramref name="enemy"/> with real damage; it may already be dead.</summary>
        protected virtual void OnHit(BasicEnemy enemy)
        {
        }
    }
}
