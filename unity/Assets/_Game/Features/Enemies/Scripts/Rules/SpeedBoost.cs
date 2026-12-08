using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The temporary speed-ups written onto an enemy's <see cref="BasicEnemy.MoveSpeed"/> (the Moon
    /// Queen's Full Moon haste), kept on the enemy so anything that copies its speed (a centipede's
    /// split, an escort keeping pace) reads the speed underneath with <see cref="BaseSpeed"/> and the
    /// copy does not keep the boost for good. Added on the first boost; a copy made with
    /// <c>Instantiate</c> starts with no boost of its own.
    /// </summary>
    [DisallowMultipleComponent]
    public class SpeedBoost : MonoBehaviour
    {
        /// <summary>All the boosts on the enemy now, multiplied together; 1 for none.</summary>
        public float Factor { get; private set; } = 1f;

        /// <summary>Speeds <paramref name="enemy"/> up by <paramref name="factor"/> until <see cref="Remove"/> takes it off.</summary>
        public static void Apply(BasicEnemy enemy, float factor)
        {
            if (enemy == null || factor <= 0f)
            {
                return;
            }

            SpeedBoost boost = enemy.GetComponent<SpeedBoost>();
            if (boost == null)
            {
                boost = enemy.gameObject.AddComponent<SpeedBoost>();
            }

            enemy.MoveSpeed *= factor;
            boost.Factor *= factor;
        }

        /// <summary>Takes off a boost <see cref="Apply"/> put on.</summary>
        public static void Remove(BasicEnemy enemy, float factor)
        {
            if (enemy == null || factor <= 0f)
            {
                return;
            }

            enemy.MoveSpeed /= factor;
            SpeedBoost boost = enemy.GetComponent<SpeedBoost>();
            if (boost != null)
            {
                boost.Factor /= factor;
            }
        }

        /// <summary><paramref name="enemy"/>'s speed without the boosts on it now: what a copy of it should walk at.</summary>
        public static float BaseSpeed(BasicEnemy enemy)
        {
            if (enemy == null)
            {
                return 0f;
            }

            SpeedBoost boost = enemy.GetComponent<SpeedBoost>();
            return boost != null && boost.Factor > 0f ? enemy.MoveSpeed / boost.Factor : enemy.MoveSpeed;
        }
    }
}
