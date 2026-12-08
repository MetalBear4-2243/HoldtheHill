using UnityEngine;

namespace HoldTheHill.Features.HoneydewDrops
{
    /// <summary>
    /// A honeydew cluster lying on the map where an enemy died. Bobs so it is seen, fades away after
    /// its lifetime, and says whether a click lands on it. <see cref="LevelHoneydewDrops"/> makes and
    /// collects them. Works like the power-up drop, without a kind; a rotten one is the same object
    /// with <see cref="IsRotten"/> set and a dark tint.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class HoneydewCluster : MonoBehaviour
    {
        [Tooltip("A click within this distance of the centre, in world units, collects the cluster.")]
        [SerializeField, Min(0.05f)] private float _pickRadius = 0.4f;

        [Tooltip("How far the cluster bobs up and down, in world units.")]
        [SerializeField, Min(0f)] private float _bobHeight = 0.08f;

        [Tooltip("Bobs per second.")]
        [SerializeField, Min(0f)] private float _bobRate = 1.2f;

        private SpriteRenderer _sprite;
        private Vector3 _restPosition;
        private float _lifetime;
        private float _age;
        private float _bobOffset;

        /// <summary>Where the cluster rests, under its bob.</summary>
        public Vector3 RestPosition => _restPosition;

        /// <summary>True for rotten honeydew: same sprite under a dark tint, and a click may poison the supply.</summary>
        public bool IsRotten { get; private set; }

        private void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            _restPosition = transform.position;
        }

        /// <summary>
        /// Starts the cluster's life. Called right after it is spawned. A rotten one is drawn with
        /// <paramref name="tint"/> multiplied over the sprite; a good one keeps white.
        /// </summary>
        public void Init(float lifetime, bool rotten, Color tint)
        {
            _lifetime = lifetime;
            _age = 0f;
            _restPosition = transform.position;
            IsRotten = rotten;
            _sprite.color = rotten ? tint : Color.white;
            // Clusters dropped together do not bob in step.
            _bobOffset = Random.value;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_lifetime > 0f && _age >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            float bob = Mathf.Sin((_age * _bobRate + _bobOffset) * Mathf.PI * 2f) * _bobHeight;
            transform.position = _restPosition + Vector3.up * bob;

            // The last quarter of its life it fades, as a warning that it is about to go.
            if (_lifetime > 0f)
            {
                float left = _lifetime - _age;
                float fade = Mathf.Clamp01(left / (_lifetime * 0.25f));
                Color color = _sprite.color;
                color.a = Mathf.Lerp(0.2f, 1f, fade);
                _sprite.color = color;
            }
        }

        /// <summary>True if a click at <paramref name="world"/> lands on this cluster.</summary>
        public bool Covers(Vector3 world)
        {
            Vector3 centre = _restPosition;
            centre.z = world.z;
            return (centre - world).sqrMagnitude <= _pickRadius * _pickRadius;
        }
    }
}
