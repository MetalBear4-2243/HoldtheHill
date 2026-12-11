using System;
using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.SkillTree;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using HoldTheHill.Features.WorldMap;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// Runs a siege (DESIGN 5): the fight where the roles are reversed. The player's ants are spawned
    /// as enemy objects at the road's start and walk to the far end, where the run's Queen object is
    /// the spellbound kingdom's hill. That kingdom's towers are ordinary towers, placed here from a
    /// <see cref="SiegeDefencePlan"/> and upgraded on a timer. The player spends Honeydew that drips
    /// in on unit cards (<see cref="SiegeMuster"/>), then sends the muster down the road with Charge.
    /// Sits in the shared battle scene and does nothing unless the fight is a siege.
    /// </summary>
    // After the battlefield is laid out (-100), before the spawner, the hills and the run (0, 100).
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public class SiegeDirector : MonoBehaviour, ISiegeRun
    {
        /// <summary>What a siege is fought over. The campaign gives it through <see cref="MapBattle"/>.</summary>
        public struct Request
        {
            /// <summary>The kingdom whose hill is besieged ("moon" for the Moon Hill).</summary>
            public string KingdomId;
            public bool Moon;
            public int Step;
            public int Seed;
            public int BroodBonus;
            /// <summary>The hill's health against the step's own; 0 (not set) and 1 are the whole hill.</summary>
            public float HillStrength;
            /// <summary>Other numbers than the scene's, or null. For the balance runs.</summary>
            public SiegeTuning Tuning;
        }

        [Header("Scene")]
        [SerializeField] private LevelRun _run;
        [Tooltip("The run's Queen object: in a siege it is the enemy hill.")]
        [SerializeField] private Queen _hill;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private EnemyPath _path;
        [SerializeField] private TowerPlacer _placer;
        [SerializeField] private HoneydewWallet _wallet;
        [Tooltip("The hill picture on the Queen object.")]
        [SerializeField] private FriendlyHillView _hillView;
        [Tooltip("The picture at the road's start: the player's camp in a siege.")]
        [SerializeField] private SpriteRenderer _camp;
        [SerializeField] private EnemyHillView _campView;
        [Tooltip("The moon thread drawn over the enemy hill.")]
        [SerializeField] private SiegeThreadView _thread;
        [Tooltip("Scene pieces that have no part in a siege: hazards, power-ups, Honeydew drops.")]
        [SerializeField] private Behaviour[] _offInSiege = Array.Empty<Behaviour>();

        [Header("Data")]
        [SerializeField] private SiegeRoster _roster;
        [SerializeField] private KingdomRoster _kingdoms;
        [SerializeField] private HillArt _hillArt;
        [SerializeField] private SiegeTuning _tuning = new SiegeTuning();

        [Tooltip("Half the battle map's width in world units, so the hill labels stay inside it.")]
        [SerializeField, Min(1f)] private float _mapHalfWidth = 10f;

        [Header("Look")]
        [Tooltip("Sorting order of the two labels under the hills.")]
        [SerializeField] private int _labelSortingOrder = 40;

        /// <summary>The stat book source of the siege's own tower damage factor.</summary>
        public const string StatSource = "siege";

        private readonly List<BasicEnemy> _ants = new List<BasicEnemy>();
        private readonly List<Tower> _defenders = new List<Tower>();
        private readonly List<float> _defenderDistance = new List<float>();
        private readonly List<int> _defenderLevels = new List<int>();
        private readonly List<int> _defenderMaxLevels = new List<int>();
        private readonly List<int> _released = new List<int>();
        private readonly List<int> _marching = new List<int>(); // unit index per body still to walk out

        private Request _request;
        private bool _isSiege;
        private float _elapsed;
        private float _fightTime;
        private bool _clockRuns;
        private float _drip;
        private float _releaseIn;
        private float _nextDigIn;
        private bool _digInWarned;
        private bool _lastMinuteSaid;
        private bool _wakeOver;
        private bool _charged;
        private int _clockShown = -1;
        private int _living;

        /// <summary>
        /// Set before the battle scene loads to play it as a siege without the campaign (tests, the
        /// balance runs, the render harness). Taken once by the next director to wake.
        /// </summary>
        public static Request? Forced { get; set; }

        /// <summary>The siege being fought, or null.</summary>
        public static SiegeDirector Active { get; private set; }

        /// <summary>Raised when a siege's director is ready (its Start has run).</summary>
        public static event Action<SiegeDirector> Began;

        /// <summary>Raised when the muster, the brood or the marching column changes.</summary>
        public event Action Changed;

        /// <summary>Raised once per second with the whole seconds left.</summary>
        public event Action<int> Ticked;

        /// <summary>Raised when a defender is upgraded by the dig-in timer.</summary>
        public event Action<Tower> DugIn;

        /// <summary>Raised after each muster try with its verdict (Ready, or why not). The click and refusal sounds listen.</summary>
        public event Action<SiegeMuster.Verdict> MusterTried;

        /// <summary>Raised when a card went back out of the muster for its refund.</summary>
        public event Action Unmustered;

        /// <summary>Raised when the muster was sent down the road.</summary>
        public event Action Charged;

        public bool IsSiege => _isSiege;
        public Request Fight => _request;
        public SiegeTuning Tuning => _tuning;
        public SiegeRoster Roster => _roster;
        public SiegeMuster Muster { get; private set; }
        public Queen Hill => _hill;
        public IReadOnlyList<Tower> Defenders => _defenders;
        public SiegeThreadView Thread => _thread;

        /// <summary>The besieged kingdom's display name, or "" when it has none (the Moon, an unknown id).</summary>
        public string KingdomName
        {
            get
            {
                KingdomData kingdom = _kingdoms != null && !_request.Moon ? _kingdoms.Find(_request.KingdomId) : null;
                return kingdom != null ? kingdom.DisplayName : string.Empty;
            }
        }

        /// <summary>The hill's health left, 0 to 1.</summary>
        public float HillShare => _hill != null && _hill.MaxHealth > 0.0 ? (float)(_hill.CurrentHealth / _hill.MaxHealth) : 0f;

        // ---- ISiegeRun ----

        public bool CanCharge => _isSiege && Muster != null && Muster.Queue.Count > 0;
        public float SecondsLeft => _tuning.TimerSeconds - _fightTime;

        /// <summary>
        /// False while the clock waits for the first charge (<see cref="SiegeTuning.FirstChargeGraceSeconds"/>): the
        /// Honeydew drips, but the time does not run and the defenders do not dig in.
        /// </summary>
        public bool ClockRuns => _clockRuns;
        public int BroodLeft => Muster != null ? Muster.BroodLeft : 0;
        public int LivingAnts => _living + _marching.Count;
        public int Mustered => Muster != null ? Muster.Queue.Count : 0;

        public void Charge()
        {
            if (!CanCharge)
            {
                return;
            }

            _released.Clear();
            Muster.Charge(_released);
            for (int i = 0; i < _released.Count; i++)
            {
                SiegeUnitData unit = UnitAt(_released[i]);
                int bodies = unit != null ? Mathf.Max(1, unit.Ants) : 0;
                for (int b = 0; b < bodies; b++)
                {
                    _marching.Add(_released[i]);
                }
            }

            if (!_charged)
            {
                _charged = true;
                Lessons.ShowOnce("siege-2");
            }

            Lessons.RaiseFlag("charged");
            Changed?.Invoke();
            Charged?.Invoke();
        }

        // ---- Mustering (the cards call these) ----

        /// <summary>Whether card <paramref name="card"/> can be mustered now.</summary>
        public SiegeMuster.Verdict Check(int card)
        {
            if (Muster == null || !Playing)
            {
                return SiegeMuster.Verdict.NoSuchCard;
            }

            return Muster.Check(card, _wallet.Honeydew.Amount);
        }

        /// <summary>Pays for card <paramref name="card"/> and puts it in the muster.</summary>
        public SiegeMuster.Verdict TryMuster(int card)
        {
            if (Muster == null || !Playing)
            {
                return SiegeMuster.Verdict.NoSuchCard;
            }

            Honeydew honeydew = _wallet.Honeydew;
            int left = honeydew.Amount;
            SiegeMuster.Verdict verdict = Muster.Add(card, ref left);
            if (verdict == SiegeMuster.Verdict.Ready)
            {
                honeydew.TrySpend(honeydew.Amount - left);
                Changed?.Invoke();
            }

            MusterTried?.Invoke(verdict);
            return verdict;
        }

        /// <summary>Takes a card back out of the muster for a full refund.</summary>
        public bool Unmuster(int queueIndex)
        {
            if (Muster == null || !Playing)
            {
                return false;
            }

            Honeydew honeydew = _wallet.Honeydew;
            int after = honeydew.Amount;
            if (!Muster.Remove(queueIndex, ref after))
            {
                return false;
            }

            honeydew.Earn(after - honeydew.Amount);
            Changed?.Invoke();
            Unmustered?.Invoke();
            return true;
        }

        private bool Playing => _isSiege && _run != null && _run.Outcome == RunOutcome.Playing && !_run.Clock.Paused;

        private SiegeUnitData UnitAt(int index)
        {
            return _roster != null && index >= 0 && index < _roster.Units.Count ? _roster.Units[index] : null;
        }

        // ---- Life cycle ----

        private void Awake()
        {
            bool fromMap = false;
            if (Forced.HasValue)
            {
                _request = Forced.Value;
                Forced = null;
                _isSiege = true;
                if (_request.Tuning != null)
                {
                    _tuning = _request.Tuning;
                }
            }
            else if (MapBattle.Active && MapBattle.IsSiege)
            {
                _request = new Request
                {
                    KingdomId = MapBattle.IsMoon ? "moon" : MapBattle.KingdomId,
                    Moon = MapBattle.IsMoon,
                    Step = MapBattle.Step,
                    Seed = MapBattle.Seed,
                    BroodBonus = MapBattle.Buffs.SiegeBrood,
                    HillStrength = MapBattle.HillStrength,
                };
                _isSiege = true;
                fromMap = true;
            }

            if (!_isSiege || _run == null || _hill == null || _spawner == null || _placer == null || _wallet == null || _roster == null)
            {
                if (_isSiege)
                {
                    Debug.LogError("SiegeDirector is missing a scene reference, so the siege cannot start.", this);
                }

                _isSiege = false;
                enabled = false;
                return;
            }

            // The siege has no waves; nothing else may take the empty hand-off for its own. Taken only
            // once the references are checked, so a broken scene leaves the hand-off for the map to see.
            if (fromMap)
            {
                MapBattle.TryConsume(out _, out _);
            }

            Active = this;
            _run.EnterSiege(this);

            // Roles reversed: no waves come, and nothing that helps a defender is on.
            _spawner.enabled = false;
            foreach (Behaviour piece in _offInSiege)
            {
                if (piece != null)
                {
                    piece.enabled = false;
                }
            }

            if (_campView != null)
            {
                _campView.enabled = false;
            }

            // The defenders wear the besieged kingdom's art, and the player's tree does not train them.
            KingdomTowerLook.DefenderOverrideId = string.IsNullOrEmpty(_request.KingdomId) ? "moon" : _request.KingdomId;
            Stats.Remove(Stats.SourceTree);
            if (!Mathf.Approximately(_tuning.DefenderDamageFactor, 1f))
            {
                Stats.Set(StatSource, new[] { new StatModifier(StatId.TowerDamage, ModOp.Multiply, Mathf.Max(0.01f, _tuning.DefenderDamageFactor)) });
            }

            Muster = new SiegeMuster(_roster.Cards(), _tuning.BroodFor(_request.BroodBonus), _tuning.QueueCap);
        }

        private void OnEnable()
        {
            if (_isSiege)
            {
                _run.Finished += HandleFinished;
                BasicEnemy.OnAnyDied += HandleAntGone;
                BasicEnemy.OnAnyDestinationReached += HandleAntGone;
            }
        }

        private void OnDisable()
        {
            if (!_isSiege)
            {
                return;
            }

            _run.Finished -= HandleFinished;
            BasicEnemy.OnAnyDied -= HandleAntGone;
            BasicEnemy.OnAnyDestinationReached -= HandleAntGone;
            KingdomTowerLook.DefenderOverrideId = string.Empty;
            Stats.Remove(StatSource);
            SkillTreeStats.Refresh();
            if (Active == this)
            {
                Active = null;
            }
        }

        /// <summary>The rival flag on the besieged hill (null before Start, or with no hill view).</summary>
        public SpriteRenderer RivalFlag { get; private set; }

        private void Start()
        {
            _hill.SecondChanceArmed = false;
            _hill.SetMaxHealth(_tuning.HillHealth(_request.Step, _request.Moon, _request.HillStrength), true);

            Vector3 hillAt = _hill.transform.position;
            Vector3 campAt = _camp != null ? _camp.transform.position : hillAt;

            if (_hillView != null)
            {
                _hillView.ShowFixed(_request.KingdomId);
                // Every besieged hill is marked as the rival's: darker, with the rival flag on it.
                RivalFlag = RivalHillMark.Mark(_hillView.GetComponentInChildren<SpriteRenderer>());
            }

            if (_camp != null && _hillArt != null)
            {
                // The road's start is the player's camp: their own kingdom's hill, not a breach.
                HillArt.Hill own = _hillArt.For(ColonyGrowth.HasChosen ? ColonyGrowth.Chosen : string.Empty);
                if (own != null && own.Idle != null && own.Idle.Length > 0)
                {
                    _camp.sprite = own.Idle[0];
                    _camp.color = Color.white;
                }

                // A hill is drawn with its gate on its left, for the road's end. The camp is at the road's
                // start, so it is mirrored when the road leaves it to the right: the gate faces the road.
                _camp.flipX = HillArt.GateNeedsMirror(RoadFrom(campAt, fromStart: true));
            }

            if (_hillView != null)
            {
                SpriteRenderer hill = _hillView.GetComponentInChildren<SpriteRenderer>();
                if (hill != null && HillArt.GateNeedsMirror(RoadFrom(hillAt, fromStart: false)))
                {
                    // No battlefield has a road that reaches the hill from the right today. If one ever does,
                    // the hill turns its gate to it; its thread collar and flag are not mirrored with it.
                    hill.flipX = true;
                }
            }

            if (_thread != null)
            {
                _thread.transform.position = hillAt;
                // F5 (12-08): the collar fitted to this kingdom's own hill, not the Moon's on every hill.
                _thread.UseKingdom(_request.Moon ? "moon" : _request.KingdomId);
                _thread.Show(SiegeThreadView.ThreadState.Intact);
            }

            bool ownKingdom = !_request.Moon && !string.IsNullOrEmpty(_request.KingdomId)
                && _request.KingdomId == ColonyGrowth.Chosen;
            string hillName = SiegeStrings.HillName(KingdomName, _request.Moon, ownKingdom);
            MakeLabel(hillName, hillAt + new Vector3(0f, -1.25f, 0f), new Color(1f, 0.82f, 0.78f));
            MakeLabel(SiegeStrings.YourCamp, campAt + new Vector3(0f, -1.25f, 0f), new Color(0.8f, 1f, 0.82f));

            BuildDefence(hillAt, campAt);

            _nextDigIn = _tuning.DigInSeconds;
            RailFeed.SetObjective(string.Format(_tuning.FirstChargeGraceSeconds > 0f ? SiegeStrings.ObjectiveWaitingFormat : SiegeStrings.ObjectiveFormat, SiegeTuning.Clock(_tuning.TimerSeconds)));
            Lessons.RaiseFlag("siege");
            if (!Lessons.ShowOnce("siege-1"))
            {
                Lessons.Say(SiegeStrings.Wake);
            }

            Began?.Invoke(this);
            Changed?.Invoke();
        }

        /// <summary>The picture at the road's start: the player's camp in a siege.</summary>
        public SpriteRenderer Camp => _camp;

        // The way the road runs from a hill at one of its ends: from its first point to the next one, or from
        // its last point back to the one before. Zero when there is no road.
        private Vector2 RoadFrom(Vector3 hill, bool fromStart)
        {
            IReadOnlyList<Vector3> points = _path != null ? _path.Waypoints : null;
            if (points == null || points.Count < 2)
            {
                return Vector2.zero;
            }

            // The first stretch can be shorter than a pixel on a hand-drawn road: take the first point that is
            // clear of the hill.
            for (int step = 1; step < points.Count; step++)
            {
                Vector3 next = fromStart ? points[step] : points[points.Count - 1 - step];
                Vector2 toward = next - hill;
                if (toward.sqrMagnitude > 0.25f)
                {
                    return toward;
                }
            }

            return Vector2.zero;
        }

        private void MakeLabel(string text, Vector3 at, Color colour)
        {
            // Both hills sit at the ends of the road, by the map's edge: the label stays inside the map.
            float reach = Mathf.Max(0f, _mapHalfWidth - 1.75f);
            at.x = Mathf.Clamp(at.x, -reach, reach);
            TextMeshPro label = WorldLabel.Make(text, at, new Vector2(3.2f, 0.5f), 3.2f, _labelSortingOrder, boxed: true);
            label.text = text;
            label.color = colour;
            label.transform.SetParent(transform, true);
        }

        private void BuildDefence(Vector3 hillAt, Vector3 campAt)
        {
            // The besieged kingdom defends with its own roster, not the level's list (rosters, 12-09).
            // The Moon, and a kingdom with no roster, keep the level's list.
            KingdomData rival = _kingdoms != null && !_request.Moon ? _kingdoms.Find(_request.KingdomId) : null;
            if (rival != null && rival.TowerRoster.Count > 0)
            {
                _placer.SetOffers(rival.RosterOffers());
            }

            IReadOnlyList<TowerPlacer.Offer> offers = _placer.OfferList;
            var specs = new List<SiegeDefencePlan.TowerSpec>();
            for (int i = 0; i < offers.Count; i++)
            {
                TowerPlacer.Offer offer = offers[i];
                if (offer.Data == null || offer.Prefab == null)
                {
                    specs.Add(new SiegeDefencePlan.TowerSpec { Id = string.Empty, Cost = int.MaxValue });
                    continue;
                }

                var upgrades = new int[Mathf.Max(0, offer.Prefab.MaxLevel - 1)];
                for (int u = 0; u < upgrades.Length; u++)
                {
                    upgrades[u] = offer.Prefab.BaseUpgradeCost(u);
                }

                specs.Add(new SiegeDefencePlan.TowerSpec
                {
                    Id = offer.Data.name,
                    Cost = offer.Data.honeydewCost,
                    Range = offer.Prefab.BaseRange,
                    UpgradeCosts = upgrades,
                    // A tower that only helps others (a drummer, a bugler, a sapper) stands where it has neighbours.
                    NeedsNeighbours = offer.Prefab.BaseRange <= 0f || offer.Prefab.GetComponent<ITowerSupport>() != null,
                });
            }

            Vector2 hill = hillAt;
            Vector2 camp = campAt;
            List<SiegeDefencePlan.Placement> plan = SiegeDefencePlan.Build(
                _request.Seed,
                _path != null ? _path.Waypoints : null,
                _placer.BuildArea,
                cell =>
                {
                    Vector2 centre = SiegeDefencePlan.Centre(cell);
                    // Clear of both hills' pictures, so no tower hides behind one.
                    return _placer.IsFree(cell) && (centre - hill).sqrMagnitude > 2.4f * 2.4f && (centre - camp).sqrMagnitude > 2f * 2f;
                },
                specs,
                _tuning.Defenders(_request.Step),
                _tuning.StartLevels(_request.Step));

            foreach (SiegeDefencePlan.Placement placement in plan)
            {
                Tower tower = _placer.PlaceFree(placement.Tower, placement.Cell);
                if (tower == null)
                {
                    continue;
                }

                for (int level = 1; level < placement.Level; level++)
                {
                    tower.Upgrade();
                }

                _defenders.Add(tower);
                _defenderDistance.Add(placement.DistanceToHill);
                _defenderLevels.Add(tower.Level);
                _defenderMaxLevels.Add(tower.MaxLevel);
            }
        }

        private void Update()
        {
            if (!_isSiege || _run.Outcome != RunOutcome.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _elapsed += dt;
            March(dt);
            CountLiving();

            if (_elapsed < _tuning.WakeSeconds)
            {
                return;
            }

            if (!_wakeOver)
            {
                _wakeOver = true;
                Lessons.ShowOnce("siege-3");
            }

            // The clock waits for the player's first charge, or for the grace to run out (play-test round 3):
            // a person reads eight cards before the first click; the scripted player never did.
            if (!_clockRuns && (_charged || _elapsed - _tuning.WakeSeconds >= _tuning.FirstChargeGraceSeconds))
            {
                _clockRuns = true;
                _clockShown = -1; // the objective line changes its words
            }

            if (_clockRuns)
            {
                _fightTime += dt;
            }

            // Honeydew drips in whole drops.
            _drip += dt * _tuning.DripPerSecond;
            if (_drip >= 1f)
            {
                int whole = (int)_drip;
                _drip -= whole;
                _wallet.Honeydew.Earn(whole);
            }

            DigIn();

            float left = SecondsLeft;
            int shown = Mathf.Max(0, Mathf.CeilToInt(left));
            if (shown != _clockShown)
            {
                _clockShown = shown;
                RailFeed.SetObjective(string.Format(_clockRuns ? SiegeStrings.ObjectiveFormat : SiegeStrings.ObjectiveWaitingFormat, SiegeTuning.Clock(shown)));
                Ticked?.Invoke(shown);
                if (!_lastMinuteSaid && shown == 60)
                {
                    _lastMinuteSaid = true;
                    Lessons.Say(SiegeStrings.LastMinute);
                }
            }

            if (_thread != null && _thread.State == SiegeThreadView.ThreadState.Intact && HillShare < _tuning.ThreadFraysBelow)
            {
                _thread.Show(SiegeThreadView.ThreadState.Fraying);
            }
        }

        // Sends the charged column out of the camp, one body at a time.
        private void March(float dt)
        {
            if (_marching.Count == 0)
            {
                _releaseIn = 0f;
                return;
            }

            _releaseIn -= dt;
            while (_marching.Count > 0 && _releaseIn <= 0f)
            {
                int unitIndex = _marching[0];
                _marching.RemoveAt(0);
                SiegeUnitData unit = UnitAt(unitIndex);
                if (unit != null && unit.Prefab != null)
                {
                    GameObject made = _spawner.SpawnEnemy(unit.Prefab.gameObject);
                    if (made != null && made.TryGetComponent(out BasicEnemy ant))
                    {
                        if (_path != null)
                        {
                            ant.SetPath(_path, teleportToStart: true);
                        }

                        if (!Mathf.Approximately(_tuning.AntHealthFactor, 1f))
                        {
                            ant.ScaleMaxHealth(_tuning.AntHealthFactor);
                        }

                        _ants.Add(ant);
                    }
                }

                // The bodies of one card (a Crazy Swarm) come out close together; cards a gap apart.
                bool sameCard = _marching.Count > 0 && _marching[0] == unitIndex && unit != null && unit.Ants > 1;
                _releaseIn += sameCard ? _tuning.ReleaseGap * 0.4f : _tuning.ReleaseGap;
                Changed?.Invoke();
            }
        }

        private void CountLiving()
        {
            int living = 0;
            for (int i = _ants.Count - 1; i >= 0; i--)
            {
                BasicEnemy ant = _ants[i];
                if (ant == null || !ant.IsActive)
                {
                    _ants.RemoveAt(i);
                }
                else
                {
                    living++;
                }
            }

            _living = living;
        }

        private void HandleAntGone(BasicEnemy ant)
        {
            // The count is refreshed here too, so the lose rule sees the last ant's death the frame it happens.
            CountLiving();
        }

        private void DigIn()
        {
            float fightTime = _fightTime;
            if (!_digInWarned && fightTime >= _nextDigIn - _tuning.DigInWarningSeconds)
            {
                _digInWarned = true;
                if (NextDefender() >= 0)
                {
                    Lessons.Say(SiegeStrings.DigInWarning);
                }
            }

            if (fightTime < _nextDigIn)
            {
                return;
            }

            _nextDigIn += _tuning.DigInSeconds;
            _digInWarned = false;
            int pick = NextDefender();
            if (pick >= 0 && _defenders[pick].Upgrade())
            {
                _defenderLevels[pick] = _defenders[pick].Level;
                DugIn?.Invoke(_defenders[pick]);
            }
        }

        private int NextDefender()
        {
            for (int i = 0; i < _defenders.Count; i++)
            {
                // A defender that is gone can dig no deeper.
                if (_defenders[i] == null)
                {
                    _defenderLevels[i] = _defenderMaxLevels[i];
                }
            }

            return SiegeDefencePlan.NextToDigIn(_defenderDistance, _defenderLevels, _defenderMaxLevels);
        }

        private void HandleFinished(RunOutcome outcome)
        {
            if (outcome == RunOutcome.Won && _thread != null)
            {
                _thread.Show(SiegeThreadView.ThreadState.Cutting);
            }
        }

        public string ResultTitle(RunOutcome outcome)
        {
            return outcome == RunOutcome.Won ? SiegeStrings.ResultWon : SiegeStrings.ResultLost;
        }

        /// <summary>Why a lost siege was lost, for the banner: time, or the brood.</summary>
        public bool LostToTime => SecondsLeft <= 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Forced = null;
            Active = null;
            Began = null;
        }
    }
}
