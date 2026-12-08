using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// A small picture on a child of an enemy that shows only while the enemy is in one of the
    /// named sprite states (the dizzy stars over a winded Stag Beetle).
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyStateOverlay : MonoBehaviour
    {
        [Tooltip("The enemy's sprite states.")]
        [SerializeField] private EnemySpriteStates _states;

        [Tooltip("The picture to show and hide.")]
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("The states the picture shows in.")]
        [SerializeField] private string[] _showIn = new string[0];

        private BasicEnemy _enemy;

        private void Awake()
        {
            _enemy = GetComponentInParent<BasicEnemy>();
            if (_renderer != null)
            {
                _renderer.enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (_renderer == null || _states == null)
            {
                return;
            }

            bool show = false;
            if (_enemy == null || !_enemy.IsDead)
            {
                string current = _states.Current;
                for (int i = 0; i < _showIn.Length; i++)
                {
                    if (_showIn[i] == current)
                    {
                        show = true;
                        break;
                    }
                }
            }

            if (_renderer.enabled != show)
            {
                _renderer.enabled = show;
            }
        }
    }
}
