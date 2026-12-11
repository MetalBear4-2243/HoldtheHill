using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HoldTheHill.Features.HoneydewDrops
{
    /// <summary>
    /// The run's honeydew clusters, in the level's gameplay scene. Rolls a cluster on every enemy
    /// death that the power-ups roll on (<see cref="EnemyRegistry.EnemyDied"/>), apart from the
    /// power-up roll, so one kill can leave both. Some clusters are rotten (a second roll). A click
    /// on a cluster adds its honeydew to the wallet at once and shows a "+25 Honeydew" popup; a
    /// rotten one may instead poison the supply and take up to 100, shown as "Poisoned! -100 Honeydew". Clicks count only while the run is played
    /// and not paused; paused, the clusters also stop ageing, since they run on game time.
    /// A click it acts on claims <see cref="MapClick"/>, so the placer does not also build or select.
    /// </summary>
    // After the silverfish reader (-10) and the power-ups (-5), before the placer (0): one map click does one thing.
    [DefaultExecutionOrder(-4)]
    [DisallowMultipleComponent]
    public class LevelHoneydewDrops : MonoBehaviour
    {
        [Tooltip("Drop chance, amount, lifetime and the popup's look.")]
        [SerializeField] private HoneydewDropSettings _settings;

        [Tooltip("The cluster that appears where an enemy died.")]
        [SerializeField] private HoneydewCluster _clusterPrefab;

        [Tooltip("The level's wallet; a collected cluster pays into it.")]
        [SerializeField] private HoneydewWallet _wallet;

        [Tooltip("The game's actions asset. Uses its Gameplay map: Point, Place.")]
        [SerializeField] private InputActionAsset _actions;

        private readonly List<HoneydewCluster> _clusters = new List<HoneydewCluster>();
        private System.Random _random;
        private Camera _camera;
        private InputActionMap _gameplay;
        private InputAction _point;
        private InputAction _place;

        private void Awake()
        {
            _random = new System.Random();
            _camera = Camera.main;

            if (_actions == null)
            {
                Debug.LogError("Honeydew drops have no actions asset, so clusters cannot be collected.", this);
                return;
            }

            _gameplay = _actions.FindActionMap("Gameplay", throwIfNotFound: true);
            _point = _gameplay.FindAction("Point", throwIfNotFound: true);
            _place = _gameplay.FindAction("Place", throwIfNotFound: true);
        }

        private void OnEnable()
        {
            EnemyRegistry.EnemyDied += HandleEnemyDied;
            if (_gameplay != null)
            {
                _gameplay.Enable();
            }
        }

        private void OnDisable()
        {
            EnemyRegistry.EnemyDied -= HandleEnemyDied;
        }

        private void HandleEnemyDied(BasicEnemy enemy)
        {
            if (enemy == null || _settings == null || _clusterPrefab == null)
            {
                return;
            }

            if (!HoneydewDropRule.Drops(_random.NextDouble(), _settings.DropChance))
            {
                return;
            }

            bool rotten = HoneydewDropRule.IsRotten(_random.NextDouble(), _settings.RottenChance);
            Vector2 scatter = Random.insideUnitCircle * _settings.Scatter;
            Drop(enemy.transform.position + (Vector3)scatter, rotten);
        }

        /// <summary>Puts a cluster on the map at <paramref name="where"/>; a rotten one when <paramref name="rotten"/>.</summary>
        public HoneydewCluster Drop(Vector3 where, bool rotten = false)
        {
            where.z = 0f;
            HoneydewCluster cluster = Instantiate(_clusterPrefab, where, Quaternion.identity, transform);
            cluster.Init(_settings.Lifetime, rotten, _settings.RottenTint);
            _clusters.Add(cluster);
            if (rotten)
            {
                // The one hazard with no object of its own to say so (12-08): the rail and the Queen name it.
                HoldTheHill.Features.Hazards.HazardAnnouncer.Warn(HoldTheHill.Features.Hazards.HazardKind.RottenHoneydew, 0f, where);
            }

            return cluster;
        }

        private void Update()
        {
            if (_gameplay == null || _camera == null || !AcceptsClicks())
            {
                return;
            }

            // A click on the HUD is not a click on the map, and a click another system took
            // (a squashed silverfish, a collected power-up) must not also collect a cluster.
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!_place.WasPressedThisFrame() || overUi || MapClick.TakenThisFrame)
            {
                return;
            }

            Vector3 world = _camera.ScreenToWorldPoint(_point.ReadValue<Vector2>());
            world.z = 0f;
            ClickAt(world);
        }

        /// <summary>
        /// A left click on the map at <paramref name="world"/>. Collects the cluster under it and claims
        /// <see cref="MapClick"/>. A good cluster pays the wallet; a rotten one may instead poison the
        /// supply, taking up to <see cref="HoneydewDropSettings.PoisonLoss"/> but never below zero, and
        /// otherwise pays like a good one. True if a cluster was collected.
        /// </summary>
        public bool ClickAt(Vector3 world)
        {
            HoneydewCluster cluster = ClusterAt(world);
            if (cluster == null)
            {
                return false;
            }

            MapClick.Claim();
            _clusters.Remove(cluster);

            if (_wallet == null)
            {
                Debug.LogWarning("Honeydew drops have no wallet; the cluster did nothing.", this);
            }
            else if (cluster.IsRotten && HoneydewDropRule.Poisons(_random.NextDouble(), _settings.PoisonChance))
            {
                Honeydew supply = _wallet.Honeydew;
                int loss = HoneydewDropRule.PoisonLoss(supply.Amount, _settings.PoisonLoss);
                supply.TrySpend(loss);
                HoneydewPopup.Spawn(transform, cluster.RestPosition, HoneydewDropRule.PoisonText(loss), _settings.PoisonPopupColor, _settings);
            }
            else
            {
                int amount = _settings.Amount;
                _wallet.Honeydew.Earn(amount);
                HoneydewPopup.Spawn(transform, cluster.RestPosition, HoneydewDropRule.PopupText(amount), _settings.PopupColor, _settings);
            }

            Destroy(cluster.gameObject);
            return true;
        }

        /// <summary>The first living cluster a click at <paramref name="world"/> lands on, or null.</summary>
        public HoneydewCluster ClusterAt(Vector3 world)
        {
            // Expired clusters destroy themselves; drop their dead entries as they are met.
            for (int i = _clusters.Count - 1; i >= 0; i--)
            {
                if (_clusters[i] == null)
                {
                    _clusters.RemoveAt(i);
                }
                else if (_clusters[i].Covers(world))
                {
                    return _clusters[i];
                }
            }

            return null;
        }

        private static bool AcceptsClicks()
        {
            LevelRun run = LevelRun.Current;
            return run != null && HoneydewDropRule.AcceptsClicks(run.Outcome, run.Clock.Paused);
        }
    }
}
