using System;
using System.Collections.Generic;
using HoldTheHill.Core.Animation;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// Named looks for an enemy's special moments (a Tick's Clink, a boss's Charge), with no Animator.
    /// The enemy's code calls <see cref="Play"/> with a state name; this shows that state's frames on
    /// the Body, or only its tint while the state has no frames yet. The state names are the tags of
    /// the creature sheets, so wiring the art is filling each state's frames.
    /// </summary>
    /// <remarks>
    /// Walk, Hurt and Death are not states here: the walk loop is the Body's <see cref="SpriteFlipbook"/>
    /// and <see cref="EnemyHurtAndDeath"/> plays the other two. <see cref="Walk"/> is the name for
    /// "no special state", and a hurt flash shows over any state.
    /// </remarks>
    [DisallowMultipleComponent]
    public class EnemySpriteStates : MonoBehaviour
    {
        /// <summary>The name of the plain walking look: no special state.</summary>
        public const string Walk = "Walk";

        /// <summary>One named look.</summary>
        [Serializable]
        public class State
        {
            [Tooltip("The state's name: the sheet's tag, as the enemy's code plays it (Clink, Charge, Dig).")]
            public string Name;

            [Tooltip("Optional: the state whose frames are shown while this one has none (a boss sheet with one Special row).")]
            public string Fallback;

            [Tooltip("The state's frames, in order. Empty shows only the tint.")]
            public Sprite[] Frames = Array.Empty<Sprite>();

            [Tooltip("Seconds each frame shows.")]
            [Min(0.01f)] public float FrameSeconds = 0.1f;

            [Tooltip("On: the frames loop until another state is played. Off: they play once, then the walk returns.")]
            public bool Loop = true;

            [Tooltip("Seconds a one-shot state with no frames lasts.")]
            [Min(0.01f)] public float BareSeconds = 0.25f;

            [Tooltip("On: the Body takes Tint while this state shows (the stand-in look until the art has frames for it).")]
            public bool UseTint;

            [Tooltip("The Body's colour while this state shows, when Use Tint is on.")]
            public Color Tint = Color.white;
        }

        [Tooltip("The renderer the enemy is drawn with (its Body).")]
        [SerializeField] private SpriteRenderer _body;

        [Tooltip("The walk loop, held while a state with frames shows.")]
        [SerializeField] private SpriteFlipbook _walk;

        [Tooltip("The special looks this enemy has. Walk, Hurt and Death are not listed here.")]
        [SerializeField] private List<State> _states = new List<State>();

        private EnemyHurtAndDeath _hurt;
        private Color _baseColor = Color.white;
        private bool _hasBaseColor;
        private State _playing;
        private Sprite[] _frames;
        private float _frameSeconds;
        private float _clock;
        private int _shown = -1;

        /// <summary>The state showing now; <see cref="Walk"/> when none is.</summary>
        public string Current { get; private set; } = Walk;

        /// <summary>The state changed; the name is the new state (<see cref="Walk"/> when it ended).</summary>
        public event Action<string> Changed;

        /// <summary>The special looks, for the art wiring and tests.</summary>
        public IReadOnlyList<State> States => _states;

        /// <summary>The renderer the states are shown on.</summary>
        public SpriteRenderer Body => _body;

        private void Awake()
        {
            if (_body == null)
            {
                _body = GetComponentInChildren<SpriteRenderer>();
            }

            if (_walk == null && _body != null)
            {
                _walk = _body.GetComponent<SpriteFlipbook>();
            }

            _hurt = GetComponent<EnemyHurtAndDeath>();
            RememberBaseColor();
        }

        private void OnDisable()
        {
            ReleaseWalk();
        }

        /// <summary>True when this enemy lists a state called <paramref name="name"/>.</summary>
        public bool Has(string name)
        {
            return Find(name) != null;
        }

        /// <summary>
        /// Shows the state called <paramref name="name"/>; <see cref="Walk"/> goes back to walking.
        /// Playing the state that already shows does nothing, so it is safe to call every frame.
        /// A name this enemy does not list counts as <see cref="Walk"/>.
        /// </summary>
        public void Play(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                name = Walk;
            }

            if (!string.Equals(name, Current, StringComparison.OrdinalIgnoreCase))
            {
                Show(name);
            }
        }

        /// <summary>Starts a one-shot state again from its first frame even if it already shows (a second Clink).</summary>
        public void Replay(string name)
        {
            Show(string.IsNullOrEmpty(name) ? Walk : name);
        }

        private void Show(string name)
        {
            RememberBaseColor();
            State state = Find(name);
            string next = state != null ? state.Name : Walk;
            bool changed = !string.Equals(next, Current, StringComparison.OrdinalIgnoreCase);

            Current = next;
            _playing = state;
            _frames = FramesOf(state, out _frameSeconds);
            _clock = 0f;
            _shown = -1;

            if (_body != null)
            {
                _body.color = state != null && state.UseTint ? state.Tint : _baseColor;
            }

            if (_frames != null)
            {
                ShowFrame(0);
            }
            else
            {
                ReleaseWalk();
            }

            if (changed)
            {
                Changed?.Invoke(Current);
            }
        }

        private void Update()
        {
            if (_playing == null)
            {
                return;
            }

            _clock += Time.deltaTime;
            if (_frames == null)
            {
                if (!_playing.Loop && _clock >= _playing.BareSeconds)
                {
                    Show(Walk);
                }
                return;
            }

            int index = SpriteRow.FrameAt(_clock, _frameSeconds, _frames.Length);
            if (index < 0)
            {
                if (!_playing.Loop)
                {
                    Show(Walk);
                    return;
                }

                _clock %= SpriteRow.Length(_frameSeconds, _frames.Length);
                index = SpriteRow.FrameAt(_clock, _frameSeconds, _frames.Length);
                if (index < 0)
                {
                    index = 0;
                }
            }

            ShowFrame(index);
        }

        // The hurt flash has the Body while it plays; this state's frame comes back when it is over.
        private void ShowFrame(int index)
        {
            if (_body == null)
            {
                return;
            }

            if (_walk != null && !_walk.Held)
            {
                _walk.Held = true;
                _shown = -1;
            }

            if (_hurt != null && _hurt.Hurting)
            {
                _shown = -1;
                return;
            }

            if (index != _shown && _frames[index] != null)
            {
                _shown = index;
                _body.sprite = _frames[index];
            }
        }

        private void ReleaseWalk()
        {
            if (_walk != null && _walk.Held && (_hurt == null || !_hurt.Hurting))
            {
                _walk.Held = false;
            }
        }

        private void RememberBaseColor()
        {
            if (!_hasBaseColor && _body != null)
            {
                _baseColor = _body.color;
                _hasBaseColor = true;
            }
        }

        private State Find(string name)
        {
            for (int i = 0; i < _states.Count; i++)
            {
                if (string.Equals(_states[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return _states[i];
                }
            }
            return null;
        }

        // The state's own frames, or its fallback's (one step, so a wrong name cannot loop).
        private Sprite[] FramesOf(State state, out float frameSeconds)
        {
            frameSeconds = 0.1f;
            if (state == null)
            {
                return null;
            }

            State source = state.Frames != null && state.Frames.Length > 0 ? state : Find(state.Fallback);
            if (source == null || source.Frames == null || source.Frames.Length == 0)
            {
                return null;
            }

            frameSeconds = Mathf.Max(0.01f, source.FrameSeconds);
            return source.Frames;
        }
    }
}
