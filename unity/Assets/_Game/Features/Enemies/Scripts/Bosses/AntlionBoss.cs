using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The Antlion, the Dunes' boss: a <see cref="RhinoBeetleEnemy"/> (so it has the regrowing
    /// shield) that stops every few seconds to dig (<see cref="AntlionDig"/>). While it digs it
    /// stands still with its shield down, the player's opening, and the dig leaves a sand pit that
    /// stuns the towers around it. The tell: the pit fades in under it as it digs, the
    /// <see cref="DigState"/> sprite state plays, and the boss bar reads "Digging: shield down".
    /// </summary>
    public class AntlionBoss : RhinoBeetleEnemy, IBossBarSource
    {
        public const string DigState = "Dig";

        [Header("Dig")]
        [Tooltip("Seconds it walks between digs.")]
        [SerializeField, Min(0.1f)] private float _walkSeconds = 10f;

        [Tooltip("Seconds it stands and digs, shield down.")]
        [SerializeField, Min(0f)] private float _digSeconds = 2.5f;

        [Tooltip("The sand pit left where it digs (Hazard_SandPit). It is put down as the dig starts and settles while the Antlion digs.")]
        [SerializeField] private GameObject _sandPitPrefab;

        private AntlionDig _dig;
        private EnemySpriteStates _states;
        private bool _entered;

        /// <summary>The dig rule, for tests and the look.</summary>
        public AntlionDig Dig
        {
            get
            {
                if (_dig == null)
                {
                    _dig = new AntlionDig(_walkSeconds, _digSeconds);
                }
                return _dig;
            }
        }

        /// <summary>It started a dig; the object is the sand pit it put down (null without a pit prefab).</summary>
        public event Action<GameObject> DigStarted;

        /// <summary>It finished digging and walks on.</summary>
        public event Action DigEnded;

        /// <inheritdoc />
        public string BossName => BossStrings.Antlion;

        /// <inheritdoc />
        public string PhaseText => Dig.IsDigging ? BossStrings.AntlionDigging : BossStrings.AntlionWalking;

        /// <inheritdoc />
        public float HealthFraction => MaxHealth > 0.0 ? (float)(CurrentHealth / MaxHealth) : 0f;

        protected override void Awake()
        {
            base.Awake();
            _states = GetComponent<EnemySpriteStates>();
        }

        protected override void Start()
        {
            base.Start();
            _entered = true;
            BossBars.Add(this);
        }

        protected override void OnDisable()
        {
            if (_entered)
            {
                _entered = false;
                BossBars.Remove(this);
            }
            base.OnDisable();
        }

        protected override void Update()
        {
            if (IsActive && Dig.Tick(Time.deltaTime))
            {
                if (Dig.IsDigging)
                {
                    StartDig();
                }
                else
                {
                    EndDig();
                }
            }

            // The base regrows the shield first; while it digs the shield is knocked flat again.
            base.Update();
            if (IsActive && Dig.IsDigging)
            {
                AntlionDig.HoldDown(Shield);
            }
        }

        // It stands still while it digs.
        protected override void TraversePath()
        {
            if (Dig.IsDigging)
            {
                return;
            }
            base.TraversePath();
        }

        private void StartDig()
        {
            AntlionDig.HoldDown(Shield);
            if (_states != null)
            {
                _states.Play(DigState);
            }

            GameObject pit = null;
            if (_sandPitPrefab != null)
            {
                Transform parent = transform.parent;
                pit = Instantiate(_sandPitPrefab, transform.position, Quaternion.identity, parent);
                if (parent == null)
                {
                    SceneManager.MoveGameObjectToScene(pit, gameObject.scene);
                }
            }
            DigStarted?.Invoke(pit);
        }

        private void EndDig()
        {
            if (_states != null)
            {
                _states.Play(EnemySpriteStates.Walk);
            }
            DigEnded?.Invoke();
        }
    }
}
