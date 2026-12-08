using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Hazards
{
    /// <summary>Plays the wasp's Sting row each time it lets a stinger go.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(WaspStingerDropper))]
    public class WaspStingLook : MonoBehaviour
    {
        public const string StingState = "Sting";

        /// <summary>F5 (12-08): the tail curls, pumps and drops the stinger; played on a drop in place of Sting when drawn.</summary>
        public const string AttackState = "Attack";

        /// <summary>F5 (12-08): wings unfold and it takes off; played once when the wasp comes on.</summary>
        public const string SpawnState = "Spawn";

        private WaspStingerDropper _dropper;
        private EnemySpriteStates _states;

        private void Awake()
        {
            _dropper = GetComponent<WaspStingerDropper>();
            _states = GetComponent<EnemySpriteStates>();
        }

        private void OnEnable()
        {
            _dropper.Dropped += HandleDropped;
            if (_states != null && _states.Has(SpawnState))
            {
                _states.Replay(SpawnState);
            }
        }

        private void OnDisable()
        {
            _dropper.Dropped -= HandleDropped;
        }

        private void HandleDropped()
        {
            if (_states != null)
            {
                _states.Replay(_states.Has(AttackState) ? AttackState : StingState);
            }
        }
    }
}
