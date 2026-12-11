using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// A barricade the Oak Doorkeeper lays across the road. It waits; from the moment the first ground
    /// bug walks into it, it holds the first few bugs to reach it where they stand, then breaks, and the
    /// splinters hurt the bugs it held. Bosses walk through it, flyers pass over it, and a bug that
    /// cannot be slowed slips by.
    /// </summary>
    [DisallowMultipleComponent]
    public class Barricade : MonoBehaviour
    {
        public const string EffectName = "Barricade";

        [Tooltip("A ground bug this close to the barricade runs into it, in world units.")]
        [SerializeField, Min(0.05f)] private float _catchRadius = 0.4f;

        [Tooltip("How many bugs one barricade holds. Later ones walk past.")]
        [SerializeField, Min(1)] private int _holds = 3;

        [Tooltip("Seconds it stands from the first bug's arrival; then it breaks and lets them go.")]
        [SerializeField, Min(0.1f)] private float _holdSeconds = 2.5f;

        [Header("Look")]
        [Tooltip("How far the barricade reaches across the road, in world units.")]
        [SerializeField, Min(0.2f)] private float _span = 0.86f;

        [Tooltip("The colour of its timber.")]
        [SerializeField] private Color _wood = new Color(0.47f, 0.3f, 0.14f, 1f);

        [Tooltip("The barricade's picture by how many bugs it holds: 0, 1, 2 ... (three stakes across the road, one goes dark for each bug). Empty: it is drawn from plain timbers.")]
        [SerializeField] private Sprite[] _stateSprites = System.Array.Empty<Sprite>();

        [Tooltip("Played once where the barricade breaks.")]
        [SerializeField] private Sprite[] _breakFrames = System.Array.Empty<Sprite>();

        [Tooltip("Seconds each break frame shows.")]
        [SerializeField, Min(0.01f)] private float _breakFrameSeconds = 0.07f;

        private readonly List<BasicEnemy> _held = new List<BasicEnemy>();
        private readonly HashSet<BasicEnemy> _met = new HashSet<BasicEnemy>();
        private double _splinterDamage;
        private Tower _source;
        private float _left;
        private bool _started;
        private bool _broken;
        private SpriteRenderer _own;
        private int _shownState = -1;

        /// <summary>Raised when the barricade breaks. The layer uses it to count its barricades.</summary>
        public event System.Action<Barricade> Broken;

        public int Holds => _holds;
        public float HoldSeconds => _holdSeconds;

        /// <summary>How many bugs it is holding now.</summary>
        public int HeldCount => _held.Count;

        /// <summary>True from the first bug's arrival until it breaks.</summary>
        public bool Holding => _started && !_broken;

        /// <summary>
        /// The rule for which bugs a barricade stops: alive, on the ground, not a boss, and only while
        /// it has a place left.
        /// </summary>
        public static bool Stops(bool alive, bool flying, bool boss, int held, int holds)
        {
            return alive && !flying && !boss && held < holds;
        }

        // The barricade is drawn from plain timbers: a beam across the road, two braces and a post at each end.
        // Local x runs along the road, local y across it.
        private void Awake()
        {
            SpriteRenderer own = GetComponent<SpriteRenderer>();
            if (own != null && _stateSprites.Length > 0)
            {
                _own = own;
                ShowState();
                return;
            }

            int order = own != null ? own.sortingOrder : 4;
            Color dark = new Color(_wood.r * 0.6f, _wood.g * 0.6f, _wood.b * 0.6f, 1f);
            Color light = new Color(Mathf.Min(1f, _wood.r * 1.4f), Mathf.Min(1f, _wood.g * 1.45f), Mathf.Min(1f, _wood.b * 1.6f), 1f);
            Timber("Brace A", new Vector2(0f, _span * 0.24f), new Vector2(0.4f, 0.06f), 32f, dark, order, own);
            Timber("Brace B", new Vector2(0f, -_span * 0.24f), new Vector2(0.4f, 0.06f), -32f, dark, order, own);
            Timber("Beam", Vector2.zero, new Vector2(0.14f, _span), 0f, _wood, order + 1, own);
            Timber("Beam Edge", new Vector2(-0.04f, 0f), new Vector2(0.04f, _span), 0f, light, order + 2, own);
            Timber("Post A", new Vector2(0f, _span * 0.5f), new Vector2(0.2f, 0.16f), 0f, dark, order + 2, own);
            Timber("Post B", new Vector2(0f, -_span * 0.5f), new Vector2(0.2f, 0.16f), 0f, dark, order + 2, own);
        }

        private void Timber(string name, Vector2 at, Vector2 size, float degrees, Color colour, int order, SpriteRenderer like)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteUtil.Square;
            renderer.color = colour;
            renderer.sortingOrder = order;
            if (like != null)
            {
                renderer.sharedMaterial = like.sharedMaterial;
                renderer.sortingLayerID = like.sortingLayerID;
            }
        }

        /// <summary>Which picture shows for a number of held bugs: one per bug, the last one from then on.</summary>
        public static int StateFor(int held, int pictures)
        {
            return pictures <= 0 ? -1 : Mathf.Clamp(held, 0, pictures - 1);
        }

        private void ShowState()
        {
            int state = StateFor(_held.Count, _stateSprites.Length);
            if (_own != null && state >= 0 && state != _shownState)
            {
                _shownState = state;
                _own.sprite = _stateSprites[state];
            }
        }

        /// <summary>The hold: speed 0 for <paramref name="seconds"/>, no damage.</summary>
        public static StatusEffectData HoldEffect(float seconds)
        {
            return new StatusEffectData { EffectName = EffectName, Duration = seconds, SlowMultiplier = 0f };
        }

        /// <summary>
        /// Sets the barricade up: the damage its splinters do to each held bug when it breaks, the tower
        /// that laid it (told of each bug hurt), and which way the road runs under it.
        /// </summary>
        public void Arm(double splinterDamage, Tower source, Vector3 roadDirection)
        {
            _splinterDamage = splinterDamage;
            _source = source;
            roadDirection.z = 0f;
            if (roadDirection.sqrMagnitude > 0f)
            {
                // Local x along the road, so the beam lies across it.
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(roadDirection.y, roadDirection.x) * Mathf.Rad2Deg);
            }
        }

        private void Update()
        {
            if (_broken)
            {
                return;
            }

            Vector3 here = transform.position;
            float radiusSqr = _catchRadius * _catchRadius;
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count && _held.Count < _holds; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (enemy == null || ((Vector2)(enemy.transform.position - here)).sqrMagnitude > radiusSqr || _met.Contains(enemy))
                {
                    continue;
                }

                // A flyer is asked again each frame (it may land); everything else is met once.
                bool flying = enemy is IFlyingEnemy flyer && flyer.IsFlying;
                if (flying)
                {
                    continue;
                }

                _met.Add(enemy);
                if (!Stops(enemy.IsActive, false, BossBars.IsBoss(enemy), _held.Count, _holds))
                {
                    continue;
                }

                float seconds = _started ? _left : _holdSeconds;
                enemy.ApplyStatusEffect(HoldEffect(seconds));
                if (enemy.SpeedMultiplier > 0.001f)
                {
                    // It shrugged the hold off (the Pond Skater): it slips by and takes no place.
                    continue;
                }

                if (!_started)
                {
                    _started = true;
                    _left = _holdSeconds;
                }

                _held.Add(enemy);
                ShowState();
            }

            if (!_started)
            {
                return;
            }

            _left -= Time.deltaTime;
            if (_left <= 0f)
            {
                Break();
            }
        }

        private void Break()
        {
            _broken = true;
            for (int i = 0; i < _held.Count; i++)
            {
                BasicEnemy enemy = _held[i];
                if (enemy == null || !enemy.IsActive || _splinterDamage <= 0.0)
                {
                    continue;
                }

                enemy.TakeDamage(_splinterDamage);
                if (_source != null)
                {
                    _source.RaiseHitAny(enemy);
                }
            }

            _held.Clear();
            SpriteOneShot shot = SpriteOneShot.Spawn(_breakFrames, _breakFrameSeconds, transform.position, 21, null, "Barricade Break");
            if (shot != null)
            {
                shot.transform.rotation = transform.rotation;
                shot.transform.localScale = new Vector3(2f, 2f, 1f);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(shot.gameObject, gameObject.scene);
            }

            Broken?.Invoke(this);
            Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.8f, 0.6f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, _catchRadius);
        }
    }
}
