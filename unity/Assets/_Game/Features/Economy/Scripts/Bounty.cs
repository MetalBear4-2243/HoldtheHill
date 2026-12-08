using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Economy
{
    /// <summary>
    /// Honeydew paid to the player when this enemy dies. Sits on the enemy prefab next to
    /// <see cref="BasicEnemy"/> and listens to its death; the enemy class itself is untouched.
    /// Bosses carry a bigger bounty.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BasicEnemy))]
    public class Bounty : MonoBehaviour
    {
        [Tooltip("Honeydew paid when this enemy is killed. Nothing is paid for reaching the Queen.")]
        [SerializeField, Min(0)] private int _honeydew = 5;

        private BasicEnemy _enemy;
        private HoneydewWallet _wallet;

        /// <summary>Honeydew paid on death.</summary>
        public int Amount => Stats.GetInt(StatId.Bounty, _honeydew);

        private void Awake()
        {
            _enemy = GetComponent<BasicEnemy>();
        }

        // Enemies are spawned from prefabs, so the wallet can't be a serialized reference.
        private void Start()
        {
            FindWallet();
        }

        private void OnEnable()
        {
            _enemy.OnDied += Pay;
        }

        private void OnDisable()
        {
            _enemy.OnDied -= Pay;
        }

        private void Pay(BasicEnemy enemy)
        {
            // A centipede half killed in the frame it split off dies before its Start runs:
            // look the wallet up now, or that kill pays nothing.
            FindWallet();
            if (_wallet != null)
            {
                _wallet.Honeydew.Earn(Amount);
            }
        }

        // One scene search shared by every enemy, not one per enemy (about 0.35 ms a spawn, worst
        // in a big burst). A wallet that went with its level reads null and is looked up again.
        private void FindWallet()
        {
            if (_wallet == null)
            {
                if (s_wallet == null)
                {
                    s_wallet = FindAnyObjectByType<HoneydewWallet>();
                }
                _wallet = s_wallet;
            }
        }

        private static HoneydewWallet s_wallet;

        // Domain reload is on, but clearing keeps Play mode safe if that ever changes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_wallet = null;
        }
    }
}
