using HoldTheHill.Features.GameFeel;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using UnityEngine;

namespace HoldTheHill.Features.Levels
{
    /// <summary>
    /// Draws the player's hill at the end of the road: the chosen kingdom's hill (the plain one when
    /// none is chosen), built up once as the level starts, then looping idle, damaged or critical as
    /// the Queen loses health, and the ruin when she is lost. It only shows; the Queen keeps the health.
    /// </summary>
    [DisallowMultipleComponent]
    public class FriendlyHillView : MonoBehaviour
    {
        /// <summary>What the hill shows.</summary>
        public enum HillState
        {
            Build,
            Idle,
            Damaged,
            Critical,
            Ruined,
        }

        [Tooltip("The Queen whose health picks the hill's state.")]
        [SerializeField] private Queen _queen;

        [Tooltip("The renderer the hill is drawn on.")]
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("Every hill's frames.")]
        [SerializeField] private HillArt _art;

        [Tooltip("Play the build row once when the level starts (kingdom hills only; about 2 s).")]
        [SerializeField] private bool _playBuild = true;

        [Tooltip("Below this share of the Queen's health the hill looks damaged.")]
        [SerializeField, Range(0f, 1f)] private float _damagedBelow = 0.66f;

        [Tooltip("Below this share of the Queen's health the hill looks critical.")]
        [SerializeField, Range(0f, 1f)] private float _criticalBelow = 0.33f;

        private HillArt.Hill _hill;
        private Sprite[] _frames;
        private float _frameSeconds = 0.2f;
        private float _clock;
        private int _shown = -1;
        private bool _fixed;

        // A one-shot played over the loop (the hit flash, the fall), then the loop or the ruin again.
        private Sprite[] _oneShot;
        private float _oneShotSeconds = 0.1f;
        private float _oneShotClock;
        private bool _oneShotUnscaled;
        private double _lastHealth = -1.0;

        /// <summary>The state on show.</summary>
        public HillState State { get; private set; } = HillState.Idle;

        /// <summary>True while a hit or the fall plays over the loop.</summary>
        public bool PlayingOneShot => _oneShot != null;

        /// <summary>The kingdom whose hill is on show; empty for the plain hill.</summary>
        public string KingdomId => _hill != null ? _hill.KingdomId : string.Empty;

        /// <summary>The hill's state for a share of health left (1 = full): the rule the view follows.</summary>
        public static HillState StateFor(float healthShare, bool lost, float damagedBelow, float criticalBelow)
        {
            if (lost || healthShare <= 0f)
            {
                return HillState.Ruined;
            }

            if (healthShare < criticalBelow)
            {
                return HillState.Critical;
            }

            return healthShare < damagedBelow ? HillState.Damaged : HillState.Idle;
        }

        private void OnEnable()
        {
            ColonyGrowth.KingdomChosen += HandleKingdomChosen;
            if (_queen != null)
            {
                _queen.OnHealthChanged += HandleHealthChanged;
            }
        }

        private void OnDisable()
        {
            ColonyGrowth.KingdomChosen -= HandleKingdomChosen;
            if (_queen != null)
            {
                _queen.OnHealthChanged -= HandleHealthChanged;
            }
        }

        private void Start()
        {
            if (_fixed)
            {
                return;
            }

            ShowKingdom(ColonyGrowth.HasChosen ? ColonyGrowth.Chosen : string.Empty, _playBuild);
        }

        /// <summary>Shows the hill of <paramref name="kingdomId"/> (empty = plain), optionally building it up first.</summary>
        public void ShowKingdom(string kingdomId, bool build)
        {
            if (_art == null || _renderer == null)
            {
                return;
            }

            _hill = _art.For(kingdomId);
            _lastHealth = _queen != null ? _queen.CurrentHealth : -1.0;
            bool canBuild = build && _hill.Build != null && _hill.Build.Length > 0;
            Enter(canBuild ? HillState.Build : StateFromQueen(), force: true);
        }

        /// <summary>
        /// Shows <paramref name="kingdomId"/>'s hill and keeps it, whatever kingdom the player has
        /// chosen: in a siege this hill is the spellbound kingdom's, not the player's.
        /// </summary>
        public void ShowFixed(string kingdomId)
        {
            _fixed = true;
            ShowKingdom(kingdomId, build: false);
        }

        private void HandleKingdomChosen(string id)
        {
            if (_fixed)
            {
                return;
            }

            ShowKingdom(id, build: false);
        }

        private void HandleHealthChanged(double current, double max)
        {
            bool hit = _lastHealth >= 0.0 && current < _lastHealth;
            _lastHealth = current;
            if (_hill == null || State == HillState.Build)
            {
                return;
            }

            HillState before = State;
            Enter(StateFromQueen(), force: false);
            if (State == HillState.Ruined)
            {
                // The fall runs on the real clock: the lost run stops time in this frame or the next,
                // and on game time the fall would freeze on its first frame. Reduce Motion skips it:
                // Enter has already put the ruin on show.
                if (before != HillState.Ruined && !MotionSetting.Reduced)
                {
                    PlayOnce(_hill.Fallen, _hill.FallenFrameSeconds, unscaled: true);
                }
            }
            else if (hit)
            {
                // The hit row of the loop on show: a flash and a jolt, then the loop again.
                PlayOnce(_hill.HurtFor(State == HillState.Damaged, State == HillState.Critical), _hill.HurtFrameSeconds);
            }
        }

        private void PlayOnce(Sprite[] frames, float seconds, bool unscaled = false)
        {
            if (frames == null || frames.Length == 0 || frames[0] == null)
            {
                return;
            }

            _oneShot = frames;
            _oneShotSeconds = Mathf.Max(0.01f, seconds);
            _oneShotClock = 0f;
            _oneShotUnscaled = unscaled;
            _renderer.sprite = frames[0];
        }

        // Advances the one-shot; true while it is still on show.
        private bool StepOneShot()
        {
            if (_oneShot == null)
            {
                return false;
            }

            _oneShotClock += _oneShotUnscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            int index = (int)(_oneShotClock / _oneShotSeconds);
            if (index < _oneShot.Length)
            {
                if (_oneShot[index] != null)
                {
                    _renderer.sprite = _oneShot[index];
                }
                return true;
            }

            _oneShot = null;
            _shown = -1;
            if (State == HillState.Ruined && _hill != null && _hill.Ruined != null)
            {
                _renderer.sprite = _hill.Ruined;
            }
            return false;
        }

        private HillState StateFromQueen()
        {
            if (_queen == null || _queen.MaxHealth <= 0.0)
            {
                return HillState.Idle;
            }

            float share = (float)(_queen.CurrentHealth / _queen.MaxHealth);
            return StateFor(share, _queen.IsGameOver, _damagedBelow, _criticalBelow);
        }

        private void Enter(HillState state, bool force)
        {
            if (!force && state == State)
            {
                return;
            }

            State = state;
            _clock = 0f;
            _shown = -1;
            _oneShot = null;
            _frameSeconds = state == HillState.Build ? _hill.BuildFrameSeconds : _hill.FrameSeconds;
            switch (state)
            {
                case HillState.Build: _frames = _hill.Build; break;
                case HillState.Damaged: _frames = Or(_hill.Damaged, _hill.Idle); break;
                case HillState.Critical: _frames = Or(_hill.Critical, Or(_hill.Damaged, _hill.Idle)); break;
                case HillState.Ruined: _frames = null; break;
                default: _frames = _hill.Idle; break;
            }

            if (state == HillState.Ruined && _hill.Ruined != null)
            {
                _renderer.sprite = _hill.Ruined;
            }
            else
            {
                ShowFrame(0);
            }
        }

        private static Sprite[] Or(Sprite[] first, Sprite[] second)
        {
            return first != null && first.Length > 0 ? first : second;
        }

        private void Update()
        {
            if (StepOneShot() || _frames == null || _frames.Length == 0)
            {
                return;
            }

            _clock += Time.deltaTime;
            int index = (int)(_clock / _frameSeconds);
            if (State == HillState.Build && index >= _frames.Length)
            {
                Enter(StateFromQueen(), force: true);
                return;
            }

            ShowFrame(index % _frames.Length);
        }

        private void ShowFrame(int index)
        {
            if (_frames == null || index >= _frames.Length || index == _shown || _frames[index] == null)
            {
                return;
            }

            _shown = index;
            _renderer.sprite = _frames[index];
        }
    }
}
