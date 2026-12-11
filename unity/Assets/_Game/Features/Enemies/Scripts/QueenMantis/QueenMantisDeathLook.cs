using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// Plays the Queen Mantis's drawn death where she falls, in the shade she died in. Her walk
    /// and pray frames stay with <see cref="QueenMantisLook"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(QueenMantisBoss))]
    public class QueenMantisDeathLook : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private Sprite[] _whiteDeath = new Sprite[0];
        [SerializeField] private Sprite[] _blackDeath = new Sprite[0];
        [SerializeField, Min(0.01f)] private float _frameSeconds = 0.11f;
        [SerializeField, Min(0f)] private float _fadeSeconds = 0.5f;

        private QueenMantisBoss _boss;

        private void Awake()
        {
            _boss = GetComponent<QueenMantisBoss>();
        }

        private void OnEnable()
        {
            _boss.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            _boss.OnDied -= HandleDied;
        }

        private void HandleDied(BasicEnemy enemy)
        {
            Sprite[] frames = _boss.Shade == QueenMantisShade.Black ? _blackDeath : _whiteDeath;
            if (_body != null && frames.Length > 0)
            {
                EnemyDeathEffect.Spawn(_body, frames, _frameSeconds, _fadeSeconds, gameObject.scene);
            }
        }
    }
}
