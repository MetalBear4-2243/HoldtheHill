using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// One of the player's ants in a siege. It is an enemy object to the towers (so they shoot it),
    /// but it wears the player's own kingdom art: the 64 px idle loop of its tower class, which faces
    /// east like every creature sheet, so <see cref="FaceTravel"/> turns it along the road.
    /// With no kingdom chosen it wears the plain brown set.
    /// </summary>
    [DisallowMultipleComponent]
    public class SiegeAnt : MonoBehaviour
    {
        [Tooltip("Every kingdom's data, to find the player's art.")]
        [SerializeField] private KingdomRoster _roster;

        [Tooltip("The tower class this ant comes from.")]
        [SerializeField] private TowerData _class;

        [Tooltip("The walk loop on the body; it gets the kingdom's frames.")]
        [SerializeField] private SpriteFlipbook _walk;

        /// <summary>The art the ant wears, or null for the prefab's own frames.</summary>
        [Header("Marching look")]
        [Tooltip("The drawn walker's body frames, in sheet order. Set: the ant marches in these and the kingdom shows as tinted bands. Empty: it wears its tower's idle loop.")]
        [SerializeField] private Sprite[] _walkerFrames = new Sprite[0];

        [Tooltip("The band overlay's frames, one for each body frame (an empty frame shows nothing).")]
        [SerializeField] private Sprite[] _tintFrames = new Sprite[0];

        [Tooltip("The body the walker frames are shown on.")]
        [SerializeField] private SpriteRenderer _body;

        [Tooltip("The overlay drawn over the body in the player's kingdom colour.")]
        [SerializeField] private SpriteRenderer _tint;

        private System.Collections.Generic.Dictionary<Sprite, Sprite> _tintByBody;

        public KingdomTowerArt.Entry Shown { get; private set; }

        /// <summary>True when the ant marches in the drawn walker frames.</summary>
        public bool UsesWalker => _walkerFrames.Length > 0;

        /// <summary>The colour of the bands: the player's kingdom, or the plain tan.</summary>
        public Color BandColour { get; private set; } = KingdomColours.Plain;

        private void Awake()
        {
            Shown = KingdomTowerLook.ForPlayer(_roster, _class);
            if (UsesWalker)
            {
                BandColour = KingdomColours.For(ColonyGrowth.HasChosen ? ColonyGrowth.Chosen : string.Empty);
                if (_tint != null)
                {
                    _tint.color = BandColour;
                    _tintByBody = new System.Collections.Generic.Dictionary<Sprite, Sprite>(_walkerFrames.Length);
                    for (int i = 0; i < _walkerFrames.Length && i < _tintFrames.Length; i++)
                    {
                        if (_walkerFrames[i] != null)
                        {
                            _tintByBody[_walkerFrames[i]] = _tintFrames[i];
                        }
                    }
                }

                return;
            }

            if (Shown != null && _walk != null)
            {
                // A walking ant steps faster than a standing tower breathes.
                _walk.SetFrames(Shown.Idle, Mathf.Min(Shown.IdleFrameSeconds, 0.1f));
            }
        }

        // The bands follow the body frame for frame, through the walk, the hurt flash (no band) and the death.
        private void LateUpdate()
        {
            if (_tintByBody == null || _body == null || _tint == null)
            {
                return;
            }

            Sprite shown = _body.sprite;
            Sprite band = null;
            if (shown != null)
            {
                _tintByBody.TryGetValue(shown, out band);
            }

            if (_tint.sprite != band)
            {
                _tint.sprite = band;
            }

            _tint.enabled = band != null && _body.enabled;
        }
    }
}
