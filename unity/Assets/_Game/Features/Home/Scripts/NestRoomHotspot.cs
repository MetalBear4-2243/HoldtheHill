using UnityEngine;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// One room of the cut-open nest: its click shape (a <see cref="PolygonCollider2D"/> on this object, from
    /// <c>rooms.json</c>), the glow drawn when it is highlighted and the spot its name label hangs from.
    /// The Home builder makes one per <see cref="NestRoom"/> under "Nest World".
    /// </summary>
    [RequireComponent(typeof(PolygonCollider2D))]
    public class NestRoomHotspot : MonoBehaviour
    {
        [Tooltip("Which room this shape opens.")]
        [SerializeField] private NestRoom _room;

        [Tooltip("The room's outline glow, drawn over the nest picture. Off until the room is highlighted.")]
        [SerializeField] private SpriteRenderer _glow;

        [Tooltip("Where the room's name label sits: just above the room, centred.")]
        [SerializeField] private Transform _labelAnchor;

        /// <summary>Which room this shape opens.</summary>
        public NestRoom Room => _room;

        /// <summary>The room's outline glow; off at load.</summary>
        public SpriteRenderer Glow => _glow;

        /// <summary>Where the room's name label sits.</summary>
        public Transform LabelAnchor => _labelAnchor;

        private void Awake()
        {
            if (_glow != null)
            {
                _glow.enabled = false;
            }
        }
    }
}
