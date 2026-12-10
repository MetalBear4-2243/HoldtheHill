using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Ember Guard's bite: every hit the tower lands sets a burn (<see cref="Burn"/>). The burn's
    /// strength is a share of the tower's hit damage, so it grows with the tower's levels.
    /// </summary>
    [DisallowMultipleComponent]
    public class IgniteOnHit : TowerTrait
    {
        [Tooltip("Burn damage per second, as a share of the tower's hit damage (0.45 = 45%).")]
        [SerializeField, Min(0f)] private float _burnShare = 0.45f;

        [Tooltip("Seconds the burn lasts. A new bite starts it again.")]
        [SerializeField, Min(0.1f)] private float _seconds = 3f;

        [Header("Look")]
        [Tooltip("Worn by a burning enemy (FxStatusOverlay Burn).")]
        [SerializeField] private Sprite[] _overlayFrames = System.Array.Empty<Sprite>();

        [Tooltip("Seconds each overlay frame shows.")]
        [SerializeField, Min(0.01f)] private float _overlayFrameSeconds = 0.12f;

        public float BurnShare => _burnShare;

        public float Seconds => _seconds;

        /// <summary>Burn damage per second now: the tower's damage times the share.</summary>
        public float BurnPerSecond => PerSecondFor(Tower != null ? Tower.Damage : 0f, _burnShare);

        /// <summary>The rule: a hit of <paramref name="hitDamage"/> burns for that times <paramref name="share"/> each second.</summary>
        public static float PerSecondFor(float hitDamage, float share)
        {
            return Mathf.Max(0f, hitDamage) * Mathf.Max(0f, share);
        }

        protected override void OnHit(BasicEnemy enemy)
        {
            Burn.Ignite(enemy, BurnPerSecond, _seconds, _overlayFrames, _overlayFrameSeconds);
        }
    }
}
