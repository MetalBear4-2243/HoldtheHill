using System.Collections.Generic;
using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// One shot from a ranged tower. A straight shot flies at its target and deals the tower's
    /// damage on arrival; if the target dies or reaches the Queen first it carries on and expires.
    /// A lobbed shot is drawn along an arc and follows its target while the target lives, so it
    /// lands on a moving enemy; if the target dies or leaves the map first, it lands where the
    /// target was last seen. Where it lands it damages every enemy still in the
    /// <see cref="EnemyRegistry"/> within its splash radius.
    /// Two options for a straight shot (the kingdoms' own towers, 12-09): a burst, which also damages
    /// everything near the target it hits, flyers included (the Flare Stinger); and pierce, where the
    /// shot does not home but flies on along its line through every enemy on it (the Nail Lancer).
    /// Any shot can also dazzle (a short stop) and set a burn on what it damages.
    /// </summary>
    [DisallowMultipleComponent]
    public class Projectile : MonoBehaviour
    {
        [Tooltip("Travel speed in world units per second.")]
        [SerializeField, Min(0.01f)] private float _speed = 10f;

        [Tooltip("How close the shot must get to the target's centre to count as a hit.")]
        [SerializeField, Min(0.01f)] private float _hitRadius = 0.2f;

        [Tooltip("Seconds before a shot that missed gives up.")]
        [SerializeField, Min(0.1f)] private float _lifetime = 3f;

        [Header("Lobbed")]
        [Tooltip("If on, the shot arcs onto its target and splashes there instead of flying straight at it.")]
        [SerializeField] private bool _lobbed;

        [Tooltip("Lobbed only: how high the arc is drawn above the straight line, in world units.")]
        [SerializeField, Min(0f)] private float _arcHeight = 1.5f;

        [Tooltip("Lobbed only: every enemy within this distance of the landing point takes the damage.")]
        [SerializeField, Min(0f)] private float _splashRadius = 1f;

        [Header("Burst (straight shots)")]
        [Tooltip("Above 0, a straight shot bursts where it hits: every other enemy this close to the target, flying or not, takes a share of the damage.")]
        [SerializeField, Min(0f)] private float _burstRadius;

        [Tooltip("Burst only: the share of the shot's damage the enemies around the target take (0.5 = half).")]
        [SerializeField, Range(0f, 1f)] private float _burstDamageShare = 0.5f;

        [Header("Pierce (straight shots)")]
        [Tooltip("If on, the shot does not follow its target: it flies on along its first line and hits every enemy on it once, flying or not.")]
        [SerializeField] private bool _pierce;

        [Tooltip("Pierce only: how far the shot flies before it is spent, in world units.")]
        [SerializeField, Min(0.1f)] private float _pierceLength = 4f;

        [Header("On hit")]
        [Tooltip("Seconds every enemy the shot damages stands still (a dazzle). 0 for none.")]
        [SerializeField, Min(0f)] private float _dazzleSeconds;

        [Tooltip("Burn set on every enemy the shot damages: damage per second as a share of the shot's damage. 0 for none.")]
        [SerializeField, Min(0f)] private float _burnShare;

        [Tooltip("Seconds that burn lasts.")]
        [SerializeField, Min(0f)] private float _burnSeconds = 2f;

        [Tooltip("Worn by an enemy the shot set burning (FxStatusOverlay Burn).")]
        [SerializeField] private Sprite[] _burnOverlayFrames = System.Array.Empty<Sprite>();

        [Tooltip("Seconds each burn overlay frame shows.")]
        [SerializeField, Min(0.01f)] private float _burnOverlayFrameSeconds = 0.12f;

        [Header("Look")]
        [Tooltip("Optional: what the shot leaves where it hits or lands (a splash, a blast, the Sap Ant's puddle). It removes itself.")]
        [SerializeField] private GameObject _hitEffect;

        private static readonly List<BasicEnemy> s_splashBuffer = new List<BasicEnemy>();

        // Pierce: the enemies this shot has already gone through, and how far it has flown.
        private readonly HashSet<BasicEnemy> _pierced = new HashSet<BasicEnemy>();
        private float _flown;

        private BasicEnemy _target;
        private double _damage;
        private Tower _source;
        private float _pierceReach;
        private Vector3 _direction;
        private float _age;

        // Lobbed flight: the shot's true position moves in a straight line; the arc is only drawn.
        // The landing point follows the target, and the flight time is fixed at launch.
        private Vector3 _origin;
        private Vector3 _landing;
        private float _flightTime;

        /// <summary>True for a shot that lands and splashes rather than chasing its target.</summary>
        public bool IsLobbed => _lobbed;

        /// <summary>True for a shot that flies on through every enemy in its line.</summary>
        public bool Pierces => _pierce && !_lobbed;

        /// <summary>How far around the target a straight shot's burst reaches; 0 for none.</summary>
        public float BurstRadius => _lobbed ? 0f : _burstRadius;

        public float BurstDamageShare => _burstDamageShare;
        public float PierceLength => _pierceLength;

        /// <summary>
        /// How far a piercing shot flies: its own length, or past the edge of its tower's reach when that is
        /// further (a Mallet Drummer's scaffold, the skill tree), so a bug the tower aims at is never out of
        /// the nail's way.
        /// </summary>
        public static float PierceReach(float pierceLength, float towerRange, float hitRadius)
        {
            return Mathf.Max(pierceLength, towerRange + hitRadius);
        }
        public float DazzleSeconds => _dazzleSeconds;
        public float BurnShare => _burnShare;
        public float BurnSeconds => _burnSeconds;

        /// <summary>Aims the shot. Called by the tower right after it is spawned.</summary>
        public void Launch(BasicEnemy target, double damage)
        {
            Launch(target, damage, null);
        }

        /// <summary>
        /// Aims the shot and remembers the tower that fired it: each enemy the shot damages is then
        /// reported to <paramref name="source"/> through <see cref="Tower.RaiseHitAny"/>.
        /// </summary>
        public void Launch(BasicEnemy target, double damage, Tower source)
        {
            _source = source;
            _pierceReach = PierceReach(_pierceLength, source != null ? source.Range : 0f, _hitRadius);
            _target = target;
            _damage = damage;
            _age = 0f;
            _origin = transform.position;
            _direction = Vector3.right;
            if (_target != null)
            {
                _landing = LobLanding(_target.transform.position, _origin.z);
                _direction = Direction(_landing);
                _flightTime = Vector2.Distance(_origin, _landing) / _speed;

                // Look the right way from the frame it appears: the dart is on screen for only a few frames.
                FaceTravel facing = GetComponent<FaceTravel>();
                if (facing != null)
                {
                    facing.Face(_lobbed ? LobLaunchHeading(_origin, _landing, _arcHeight) : _direction);
                }
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age > _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (_lobbed)
            {
                Lob();
                return;
            }

            float step = _speed * Time.deltaTime;
            if (_pierce)
            {
                Pierce(step);
                return;
            }

            // A target that died or reached the Queen has left the registry: drop it, and the shot
            // keeps its last heading and expires. A hit on the frame it arrived would pay a bounty.
            if (_target != null && !EnemyRegistry.Contains(_target))
            {
                _target = null;
            }

            if (_target != null && !_target.IsDead)
            {
                Vector3 targetPosition = _target.transform.position;
                float distance = Vector2.Distance(transform.position, targetPosition);
                if (distance <= _hitRadius + step)
                {
                    BasicEnemy hit = _target;
                    Hit(hit, _damage);
                    if (_burstRadius > 0f)
                    {
                        Burst(targetPosition, hit);
                    }

                    // A fast shot counts its hit up to a step early; show it on the target, not in the air short of it.
                    LeaveHitEffect(HitPoint(transform.position, targetPosition, _hitRadius));
                    Destroy(gameObject);
                    return;
                }

                _direction = Direction(targetPosition);
            }

            transform.position += _direction * step;
        }

        private void Lob()
        {
            // Follow a living target, so the shot lands on it instead of on the spot it has left
            // (a Scarab is gone from there by the time the shot comes down).
            if (_target != null && !_target.IsDead && EnemyRegistry.Contains(_target))
            {
                _landing = LobLanding(_target.transform.position, _origin.z);
            }

            float t = _flightTime > 0f ? Mathf.Clamp01(_age / _flightTime) : 1f;
            Vector3 along = Vector3.Lerp(_origin, _landing, t);
            transform.position = along + Vector3.up * (_arcHeight * Mathf.Sin(t * Mathf.PI));

            if (t < 1f)
            {
                return;
            }

            Splash(_landing);
            LeaveHitEffect(_landing);
            Destroy(gameObject);
        }

        // Not a child of the shot, which goes now; kept in the shot's scene, so it goes with the level.
        private void LeaveHitEffect(Vector3 at)
        {
            if (_hitEffect == null)
            {
                return;
            }

            GameObject effect = Instantiate(_hitEffect, at, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(effect, gameObject.scene);

            // The Sap Ant's puddle counts its enemies as hits for the tower that fired the glob.
            if (effect.TryGetComponent(out SapPuddle puddle))
            {
                puddle.SetSource(_source);
            }
        }

        // Damages every living enemy on the ground near the point; a splash on the ground misses
        // anything flying (the wasp rule). The target itself counts only if it is still there.
        private void Splash(Vector3 centre)
        {
            float radiusSqr = _splashRadius * _splashRadius;
            s_splashBuffer.Clear();

            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (enemy == null || enemy.IsDead || (enemy.transform.position - centre).sqrMagnitude > radiusSqr)
                {
                    continue;
                }

                if (enemy is IFlyingEnemy flyer && flyer.IsFlying)
                {
                    continue;
                }

                s_splashBuffer.Add(enemy);
            }

            // Damage after collecting: a death removes the enemy from the registry while it is read.
            for (int i = 0; i < s_splashBuffer.Count; i++)
            {
                Hit(s_splashBuffer[i], _damage);
            }
        }

        // A straight shot's burst: everything else near the target, in the air or not, takes a share.
        private void Burst(Vector3 centre, BasicEnemy alreadyHit)
        {
            float radiusSqr = _burstRadius * _burstRadius;
            s_splashBuffer.Clear();
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (enemy == null || enemy == alreadyHit || enemy.IsDead)
                {
                    continue;
                }

                Vector3 offset = enemy.transform.position - centre;
                offset.z = 0f;
                if (offset.sqrMagnitude <= radiusSqr)
                {
                    s_splashBuffer.Add(enemy);
                }
            }

            double share = BurstDamage(_damage, _burstDamageShare);
            for (int i = 0; i < s_splashBuffer.Count; i++)
            {
                Hit(s_splashBuffer[i], share);
            }
        }

        // A piercing shot keeps its first heading and hits every enemy its step passes through, once each.
        private void Pierce(float step)
        {
            float reach = Mathf.Max(_pierceReach, _pierceLength); // never shorter than authored, even if not launched
            step = Mathf.Min(step, reach - _flown);
            Vector3 from = transform.position;
            Vector3 to = from + _direction * step;
            float reachSqr = _hitRadius * _hitRadius;

            s_splashBuffer.Clear();
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (enemy == null || enemy.IsDead || _pierced.Contains(enemy))
                {
                    continue;
                }

                if (SqrDistanceToSegment(from, to, enemy.transform.position) <= reachSqr)
                {
                    s_splashBuffer.Add(enemy);
                }
            }

            for (int i = 0; i < s_splashBuffer.Count; i++)
            {
                BasicEnemy enemy = s_splashBuffer[i];
                _pierced.Add(enemy);
                Vector3 at = enemy.transform.position;
                Hit(enemy, _damage);
                LeaveHitEffect(at);
            }

            transform.position = to;
            _flown += step;
            if (_flown >= reach - 0.0001f)
            {
                Destroy(gameObject);
            }
        }

        // One enemy takes the shot: the damage, the report to the tower, then the dazzle and the burn.
        private void Hit(BasicEnemy enemy, double damage)
        {
            enemy.TakeDamage(damage);
            if (_source != null && damage > 0.0)
            {
                _source.RaiseHitAny(enemy);
            }

            if (damage <= 0.0 || enemy.IsDead)
            {
                return;
            }

            if (_dazzleSeconds > 0f)
            {
                enemy.ApplyStatusEffect(DazzleEffect(_dazzleSeconds));
            }

            if (_burnShare > 0f)
            {
                Burn.Ignite(enemy, (float)_damage * _burnShare, _burnSeconds, _burnOverlayFrames, _burnOverlayFrameSeconds);
            }
        }

        /// <summary>The dazzle: speed 0 for <paramref name="seconds"/>, no damage. Its own effect, so it never cuts a Trap-Jaw stun short.</summary>
        public static StatusEffectData DazzleEffect(float seconds)
        {
            return new StatusEffectData { EffectName = "Dazzle", Duration = seconds, SlowMultiplier = 0f };
        }

        /// <summary>What an enemy beside the target takes from a burst: the shot's damage times the share.</summary>
        public static double BurstDamage(double damage, float share)
        {
            return damage * Mathf.Clamp01(share);
        }

        /// <summary>
        /// Squared distance on the map's plane from <paramref name="point"/> to the segment
        /// <paramref name="from"/>-<paramref name="to"/>: the pierce rule asks whether an enemy lies on
        /// the stretch a shot flew this frame.
        /// </summary>
        public static float SqrDistanceToSegment(Vector3 from, Vector3 to, Vector3 point)
        {
            var a = new Vector2(from.x, from.y);
            var b = new Vector2(to.x, to.y);
            var p = new Vector2(point.x, point.y);
            Vector2 ab = b - a;
            float lengthSqr = ab.sqrMagnitude;
            float t = lengthSqr > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSqr) : 0f;
            return (p - (a + ab * t)).sqrMagnitude;
        }

        /// <summary>
        /// Where a straight shot's hit shows: on the target's edge that faces the shot,
        /// <paramref name="hitRadius"/> from its centre (or where the shot is, if that is nearer), in the shot's plane.
        /// </summary>
        public static Vector3 HitPoint(Vector3 shot, Vector3 target, float hitRadius)
        {
            target.z = shot.z;
            return Vector3.MoveTowards(target, shot, hitRadius);
        }

        /// <summary>Which way a lob leaves: along the start of its arc, climbing toward <paramref name="landing"/>.</summary>
        public static Vector3 LobLaunchHeading(Vector3 origin, Vector3 landing, float arcHeight)
        {
            Vector3 heading = landing - origin + Vector3.up * (arcHeight * Mathf.PI);
            heading.z = 0f;
            return heading;
        }

        /// <summary>Where a lob comes down for a target at <paramref name="target"/>: on it, in the shot's own plane.</summary>
        public static Vector3 LobLanding(Vector3 target, float z)
        {
            target.z = z;
            return target;
        }

        private Vector3 Direction(Vector3 towards)
        {
            Vector3 delta = towards - transform.position;
            delta.z = 0f;
            return delta.sqrMagnitude > 0f ? delta.normalized : _direction;
        }
    }
}
