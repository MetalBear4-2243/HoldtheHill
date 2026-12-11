using UnityEngine;

namespace HoldTheHill.Features.Levels
{
    /// <summary>
    /// Draws the enemy ant hill at the start of the road: an idle loop, a pulse of its mouth each time
    /// an enemy comes out, and the destroyed and captured pictures for whoever ends the fight that way.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHillView : MonoBehaviour
    {
        /// <summary>What the enemy hill shows.</summary>
        public enum HillState
        {
            Alive,
            Destroyed,
            Captured,
        }

        [Tooltip("The renderer the hill is drawn on.")]
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("The hill frames.")]
        [SerializeField] private HillArt _art;

        [Tooltip("The spawner whose enemies come out of this hill.")]
        [SerializeField] private EnemySpawner _spawner;

        private float _clock;
        private bool _pulsing;
        private int _shown = -1;

        /// <summary>The state on show.</summary>
        public HillState State { get; private set; } = HillState.Alive;

        /// <summary>True while the spawn pulse plays.</summary>
        public bool Pulsing => _pulsing;

        private void OnEnable()
        {
            if (_spawner != null)
            {
                _spawner.onEnemySpawned.AddListener(HandleSpawned);
            }

            Show();
        }

        private void OnDisable()
        {
            if (_spawner != null)
            {
                _spawner.onEnemySpawned.RemoveListener(HandleSpawned);
            }
        }

        /// <summary>Switches the hill to alive, destroyed or captured.</summary>
        public void SetState(HillState state)
        {
            State = state;
            _pulsing = false;
            _clock = 0f;
            _shown = -1;
            Show();
        }

        /// <summary>Plays the spawn pulse once from its first frame.</summary>
        public void Pulse()
        {
            if (State != HillState.Alive || _art == null || _art.EnemySpawn == null || _art.EnemySpawn.Length == 0)
            {
                return;
            }

            // A pulse already running carries on: a stream of enemies must not freeze it on frame 0.
            if (!_pulsing)
            {
                _pulsing = true;
                _clock = 0f;
                _shown = -1;
            }
        }

        private void HandleSpawned(GameObject enemy)
        {
            Pulse();
        }

        private void Update()
        {
            if (State != HillState.Alive)
            {
                return;
            }

            _clock += Time.deltaTime;
            Show();
        }

        private void Show()
        {
            if (_renderer == null || _art == null)
            {
                return;
            }

            if (State == HillState.Destroyed || State == HillState.Captured)
            {
                Sprite still = State == HillState.Destroyed ? _art.EnemyDestroyed : _art.EnemyCaptured;
                if (still != null)
                {
                    _renderer.sprite = still;
                }
                return;
            }

            Sprite[] frames = _pulsing ? _art.EnemySpawn : _art.EnemyIdle;
            float seconds = _pulsing ? _art.EnemySpawnFrameSeconds : _art.EnemyIdleFrameSeconds;
            if (frames == null || frames.Length == 0)
            {
                return;
            }

            int index = (int)(_clock / seconds);
            if (_pulsing && index >= frames.Length)
            {
                _pulsing = false;
                _clock = 0f;
                _shown = -1;
                Show();
                return;
            }

            index %= frames.Length;
            if (index != _shown && frames[index] != null)
            {
                _shown = index;
                _renderer.sprite = frames[index];
            }
        }
    }
}
