using UnityEngine;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// The moon thread on the enemy hill: a silver collar with a thread rising from it. It loops
    /// "intact", frays when the hill is badly hurt, and snaps once when the hill falls. Runs on
    /// unscaled time, so the snap plays under the result panel while the run is frozen.
    /// </summary>
    [DisallowMultipleComponent]
    public class SiegeThreadView : MonoBehaviour
    {
        public enum ThreadState
        {
            Hidden,
            Intact,
            Fraying,
            Cutting,
            Cut,
        }

        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Sprite[] _intact = System.Array.Empty<Sprite>();
        [SerializeField] private Sprite[] _fraying = System.Array.Empty<Sprite>();
        [SerializeField] private Sprite[] _cut = System.Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float _intactFrameSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float _frayingFrameSeconds = 0.14f;
        [SerializeField, Min(0.01f)] private float _cutFrameSeconds = 0.09f;

        /// <summary>One kingdom's collar, fitted to that kingdom's hill (F5, 12-08): same tags as the default.</summary>
        [System.Serializable]
        public class Collar
        {
            public string KingdomId;
            public Sprite[] Intact = System.Array.Empty<Sprite>();
            public Sprite[] Fraying = System.Array.Empty<Sprite>();
            public Sprite[] Cut = System.Array.Empty<Sprite>();
        }

        [Tooltip("Per-kingdom collars; a kingdom not listed wears the default frames above.")]
        [SerializeField] private Collar[] _collars = System.Array.Empty<Collar>();

        private float _clock;
        private int _shown = -1;
        private Sprite[] _defaultIntact;
        private Sprite[] _defaultFraying;
        private Sprite[] _defaultCut;

        /// <summary>
        /// Wears <paramref name="kingdomId"/>'s collar when one is drawn, else the default (Moon) collar.
        /// Call before <see cref="Show"/>.
        /// </summary>
        public void UseKingdom(string kingdomId)
        {
            if (_defaultIntact == null)
            {
                _defaultIntact = _intact;
                _defaultFraying = _fraying;
                _defaultCut = _cut;
            }

            _intact = _defaultIntact;
            _fraying = _defaultFraying;
            _cut = _defaultCut;
            if (string.IsNullOrEmpty(kingdomId) || _collars == null)
            {
                return;
            }

            foreach (Collar collar in _collars)
            {
                if (collar != null && string.Equals(collar.KingdomId, kingdomId, System.StringComparison.OrdinalIgnoreCase)
                    && collar.Intact != null && collar.Intact.Length > 0)
                {
                    _intact = collar.Intact;
                    _fraying = collar.Fraying;
                    _cut = collar.Cut;
                    return;
                }
            }
        }

        public ThreadState State { get; private set; } = ThreadState.Hidden;

        private void Awake()
        {
            if (_renderer != null && State == ThreadState.Hidden)
            {
                _renderer.enabled = false;
            }
        }

        /// <summary>Shows the thread in <paramref name="state"/> from its first frame. Cutting ends in Cut by itself.</summary>
        public void Show(ThreadState state)
        {
            if (state == State)
            {
                return;
            }

            State = state;
            _clock = 0f;
            _shown = -1;
            if (_renderer != null)
            {
                _renderer.enabled = state != ThreadState.Hidden;
            }

            Draw();
        }

        private void Update()
        {
            if (State == ThreadState.Hidden || State == ThreadState.Cut)
            {
                return;
            }

            _clock += Time.unscaledDeltaTime;
            Draw();
        }

        private void Draw()
        {
            if (_renderer == null)
            {
                return;
            }

            Sprite[] frames;
            float seconds;
            switch (State)
            {
                case ThreadState.Intact: frames = _intact; seconds = _intactFrameSeconds; break;
                case ThreadState.Fraying: frames = _fraying; seconds = _frayingFrameSeconds; break;
                case ThreadState.Cutting:
                case ThreadState.Cut: frames = _cut; seconds = _cutFrameSeconds; break;
                default: return;
            }

            if (frames == null || frames.Length == 0)
            {
                return;
            }

            int index = (int)(_clock / seconds);
            if (State == ThreadState.Cutting && index >= frames.Length)
            {
                // The last frame of the snap is the loose stub: it stays.
                State = ThreadState.Cut;
                index = frames.Length - 1;
            }
            else if (State == ThreadState.Cut)
            {
                index = frames.Length - 1;
            }
            else if (State != ThreadState.Cutting)
            {
                index %= frames.Length;
            }

            if (index != _shown && frames[index] != null)
            {
                _shown = index;
                _renderer.sprite = frames[index];
            }
        }
    }
}
