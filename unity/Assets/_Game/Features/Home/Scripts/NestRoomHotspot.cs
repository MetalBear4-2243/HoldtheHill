using UnityEngine;
using UnityEngine.EventSystems;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// One room of the cut-open nest: its click shape (a <see cref="PolygonCollider2D"/> on this object, from
    /// <c>rooms.json</c>), the glow drawn when it is highlighted, its name label on the kit canvas, and where the
    /// camera goes to look into it. The Home builder makes one per <see cref="NestRoom"/> under "Nest World".
    /// </summary>
    /// <remarks>
    /// Pointer events come through the EventSystem and the Home camera's <c>Physics2DRaycaster</c>, never
    /// <c>OnMouse*</c> (which fires through UI on 6000.4+). A room screen or popup open above the nest has a
    /// full-window HitArea, which wins the raycast, so a covered hotspot gets no click. What a hover or click
    /// means is <see cref="NestHome"/>'s call: this only passes them on, and shows what it is told to show.
    /// </remarks>
    [RequireComponent(typeof(PolygonCollider2D))]
    public class NestRoomHotspot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Tooltip("Which room this shape opens.")]
        [SerializeField] private NestRoom _room;

        [Tooltip("The room's outline glow, drawn over the nest picture. Off until the room is highlighted.")]
        [SerializeField] private SpriteRenderer _glow;

        [Tooltip("Where the room's name label sits: just above the room, centred.")]
        [SerializeField] private Transform _labelAnchor;

        [Tooltip("The room's name on the kit canvas (under the Nest screen). Off until the room is highlighted.")]
        [SerializeField] private RectTransform _label;

        [Tooltip("Where the camera looks to frame this room, in nest pixels from the nest view's centre (x right, y up).")]
        [SerializeField] private Vector2Int _framing;

        [Tooltip("The nest that decides what a hover or click does.")]
        [SerializeField] private NestHome _home;

        /// <summary>Which room this shape opens.</summary>
        public NestRoom Room => _room;

        /// <summary>The room's outline glow; off at load.</summary>
        public SpriteRenderer Glow => _glow;

        /// <summary>Where the room's name label sits.</summary>
        public Transform LabelAnchor => _labelAnchor;

        /// <summary>The room's name label on the kit canvas.</summary>
        public RectTransform Label => _label;

        /// <summary>The camera offset that frames this room, in nest pixels.</summary>
        public Vector2Int Framing => _framing;

        /// <summary>The glow and the name show.</summary>
        public bool Highlighted => _glow != null && _glow.enabled;

        private void Awake()
        {
            SetHighlighted(false);
        }

        /// <summary>Shows or hides the glow and the name label together.</summary>
        public void SetHighlighted(bool on)
        {
            if (_glow != null && _glow.enabled != on)
            {
                _glow.enabled = on;
            }
            if (_label != null && _label.gameObject.activeSelf != on)
            {
                _label.gameObject.SetActive(on);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_home != null) _home.PointerEntered(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_home != null) _home.PointerExited(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // Right-click is Back (NestHome reads it for the whole of Home), not a pick.
            if (eventData.button == PointerEventData.InputButton.Left && _home != null)
            {
                _home.Clicked(this);
            }
        }
    }
}
