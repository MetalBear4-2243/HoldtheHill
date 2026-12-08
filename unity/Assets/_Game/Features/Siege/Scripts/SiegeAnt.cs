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
        public KingdomTowerArt.Entry Shown { get; private set; }

        private void Awake()
        {
            Shown = KingdomTowerLook.ForPlayer(_roster, _class);
            if (Shown != null && _walk != null)
            {
                // A walking ant steps faster than a standing tower breathes.
                _walk.SetFrames(Shown.Idle, Mathf.Min(Shown.IdleFrameSeconds, 0.1f));
            }
        }
    }
}
