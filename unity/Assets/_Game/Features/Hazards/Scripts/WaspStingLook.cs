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
        }

        private void OnDisable()
        {
            _dropper.Dropped -= HandleDropped;
        }

        private void HandleDropped()
        {
            if (_states != null)
            {
                _states.Replay(StingState);
            }
        }
    }
}
