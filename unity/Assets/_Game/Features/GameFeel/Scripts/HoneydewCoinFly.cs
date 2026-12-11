using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.GameFeel
{
    /// <summary>
    /// A Honeydew coin that flies from a killed bug up to the Honeydew counter, so the bounty is seen
    /// arriving. Lives on the HUD canvas (the map camera only draws inside the window, so a world
    /// sprite could never reach the top bar). A small fixed set of coins is reused.
    /// </summary>
    [DisallowMultipleComponent]
    public class HoneydewCoinFly : MonoBehaviour
    {
        [Tooltip("The coins, made by the builder. Each is an Image under this object.")]
        [SerializeField] private Image[] _coins = new Image[0];

        [Tooltip("Where the coins fly to: the Honeydew counter.")]
        [SerializeField] private RectTransform _target;

        [SerializeField] private Sprite[] _frames = System.Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float _frameSeconds = 0.08f;

        [Tooltip("Seconds a coin takes to reach the counter.")]
        [SerializeField, Min(0.1f)] private float _flySeconds = 0.55f;

        [Tooltip("How high the coin's path bows on its way, in canvas units.")]
        [SerializeField] private float _arc = 60f;

        private Vector3[] _from;
        private float[] _age;
        private Camera _camera;

        /// <summary>Coins in the air now.</summary>
        public int Flying { get; private set; }

        private void Awake()
        {
            _from = new Vector3[_coins.Length];
            _age = new float[_coins.Length];
            for (int i = 0; i < _coins.Length; i++)
            {
                _age[i] = -1f;
                if (_coins[i] != null)
                {
                    _coins[i].enabled = false;
                }
            }
        }

        private void OnEnable()
        {
            BasicEnemy.OnAnyDied += HandleDied;
        }

        private void OnDisable()
        {
            BasicEnemy.OnAnyDied -= HandleDied;
        }

        private void HandleDied(BasicEnemy enemy)
        {
            if (enemy == null || _target == null || !enemy.TryGetComponent(out Bounty bounty) || bounty.Amount <= 0)
            {
                return;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera == null)
            {
                return;
            }

            for (int i = 0; i < _coins.Length; i++)
            {
                if (_age[i] < 0f && _coins[i] != null)
                {
                    // Screen point of the bug, then into this canvas's world space (an overlay canvas: screen pixels).
                    Vector3 screen = _camera.WorldToScreenPoint(enemy.transform.position);
                    screen.z = 0f;
                    _from[i] = screen;
                    _age[i] = 0f;
                    _coins[i].transform.position = screen;
                    _coins[i].enabled = true;
                    Flying++;
                    return;
                }
            }
        }

        private void Update()
        {
            if (Flying == 0)
            {
                return;
            }

            for (int i = 0; i < _coins.Length; i++)
            {
                if (_age[i] < 0f)
                {
                    continue;
                }

                _age[i] += Time.unscaledDeltaTime;
                float t = _age[i] / _flySeconds;
                if (t >= 1f)
                {
                    _age[i] = -1f;
                    _coins[i].enabled = false;
                    Flying--;
                    continue;
                }

                // Ease in: slow off the bug, fast into the counter.
                float eased = t * t;
                Vector3 position = Vector3.Lerp(_from[i], _target.position, eased);
                position.y += Mathf.Sin(t * Mathf.PI) * _arc * transform.lossyScale.y;
                _coins[i].transform.position = position;
                if (_frames.Length > 0)
                {
                    Sprite frame = _frames[(int)(_age[i] / _frameSeconds) % _frames.Length];
                    if (frame != null)
                    {
                        _coins[i].sprite = frame;
                    }
                }
            }
        }
    }
}
