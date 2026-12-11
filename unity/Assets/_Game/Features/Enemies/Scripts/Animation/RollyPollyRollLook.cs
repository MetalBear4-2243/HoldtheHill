using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// Shows the Rolly Polly's drawn curl: the Roll row once when it curls, then the Rolled loop
    /// until it uncurls. Sits beside <see cref="RollyPollyEnemy"/>, which keeps the curl rule.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RollyPollyEnemy))]
    public class RollyPollyRollLook : MonoBehaviour
    {
        public const string RollState = "Roll";
        public const string RolledState = "Rolled";

        private RollyPollyEnemy _enemy;
        private EnemySpriteStates _states;
        private bool _curled;

        private void Awake()
        {
            _enemy = GetComponent<RollyPollyEnemy>();
            _states = GetComponent<EnemySpriteStates>();
        }

        private void Update()
        {
            if (_states == null || _enemy.Curl == null || _enemy.IsDead)
            {
                return;
            }

            bool curled = _enemy.Curl.IsCurled;
            if (curled != _curled)
            {
                _curled = curled;
                if (curled)
                {
                    _states.Replay(RollState);
                }
                else
                {
                    _states.Play(EnemySpriteStates.Walk);
                }
            }
            else if (curled && _states.Current == EnemySpriteStates.Walk)
            {
                // The Roll row has played once: the ball keeps spinning.
                _states.Play(RolledState);
            }
        }
    }
}
