using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>
    /// Deep Frost (the Winter crown's capstone): chill stacks on one enemy, added to it on its first
    /// stack. Each hit adds a stack worth a 2% slow, up to 5. At 5 stacks the enemy freezes for a
    /// second and the stacks clear. Bosses (<see cref="QueenMantisBoss"/>) never freeze but keep the
    /// slow: they stay at 5 stacks.
    /// </summary>
    /// <remarks>
    /// Both the chill and the freeze are ordinary status effects ("Chill", "Freeze"), so the enemy's
    /// speed is always the strongest slow among its effects, the Sap Ant's aura included. A freeze is
    /// a slow of 0 for one second; when it runs out the enemy's own bookkeeping puts its speed back to
    /// whatever the other effects say, and nothing here ever writes the enemy's speed.
    /// </remarks>
    [DisallowMultipleComponent]
    public class ChillStacks : MonoBehaviour
    {
        public const float SlowPerStack = 0.02f;
        public const int MaxStacks = 5;
        public const float ChillSeconds = 3f;
        public const float FreezeSeconds = 1f;

        private const string ChillName = "Chill";
        private const string FreezeName = "Freeze";

        private float _chillLeft;
        private float _frozenLeft;

        /// <summary>How many chill stacks the enemy carries now.</summary>
        public int Stacks { get; private set; }

        /// <summary>True while the enemy is frozen.</summary>
        public bool IsFrozen => _frozenLeft > 0f;

        /// <summary>True when a hit that brought the stacks to <paramref name="stacksAfterHit"/> freezes the enemy.</summary>
        public static bool ShouldFreeze(int stacksAfterHit)
        {
            return stacksAfterHit >= MaxStacks;
        }

        /// <summary>The speed multiplier <paramref name="stacks"/> chill stacks give: 1 less 2% each.</summary>
        public static float SlowFor(int stacks)
        {
            return Mathf.Clamp01(1f - SlowPerStack * Mathf.Clamp(stacks, 0, MaxStacks));
        }

        /// <summary>Adds one chill stack to <paramref name="enemy"/>; the fifth freezes it (unless it is a boss). A dead enemy is left alone.</summary>
        public static void AddStack(BasicEnemy enemy)
        {
            if (enemy == null || !enemy.IsActive)
            {
                return;
            }

            ChillStacks chill = enemy.GetComponent<ChillStacks>();
            if (chill == null)
            {
                chill = enemy.gameObject.AddComponent<ChillStacks>();
            }

            chill.Hit(enemy);
        }

        private void Hit(BasicEnemy enemy)
        {
            // A frozen enemy takes no more stacks, so quick towers cannot keep it frozen for good.
            if (IsFrozen)
            {
                return;
            }

            Stacks = Mathf.Min(MaxStacks, (_chillLeft > 0f ? Stacks : 0) + 1);

            if (ShouldFreeze(Stacks) && !IsBoss(enemy))
            {
                // The stacks clear; the chill slow is refreshed for just the freeze, so it ends with it.
                Stacks = 0;
                _chillLeft = 0f;
                _frozenLeft = FreezeSeconds;
                Apply(enemy, ChillName, SlowFor(MaxStacks), FreezeSeconds);
                Apply(enemy, FreezeName, 0f, FreezeSeconds);
                return;
            }

            _chillLeft = ChillSeconds;
            Apply(enemy, ChillName, SlowFor(Stacks), ChillSeconds);
        }

        private static bool IsBoss(BasicEnemy enemy)
        {
            return enemy.GetComponent<QueenMantisBoss>() != null;
        }

        private static void Apply(BasicEnemy enemy, string name, float slow, float seconds)
        {
            enemy.ApplyStatusEffect(new StatusEffectData
            {
                EffectName = name,
                Duration = seconds,
                SlowMultiplier = slow,
            });
        }

        private void Update()
        {
            if (_frozenLeft > 0f)
            {
                _frozenLeft -= Time.deltaTime;
            }

            if (_chillLeft > 0f)
            {
                _chillLeft -= Time.deltaTime;
                if (_chillLeft <= 0f)
                {
                    Stacks = 0;
                }
            }
        }
    }
}
