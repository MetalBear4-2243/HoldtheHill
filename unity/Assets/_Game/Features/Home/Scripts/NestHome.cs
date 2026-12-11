using System;
using HoldTheHill.Core;
using HoldTheHill.Features.WorldMap;
using Nilly.GameUiKit.UGui;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// The nest, the bottom screen of Home: which room is highlighted, entering a room (camera glide, then the
    /// room's screen), coming back out, and Back on the nest itself ("Leave the colony?", focus on Stay).
    /// </summary>
    /// <remarks>
    /// <para>
    /// One highlight at most, by the kit's last-used-device rule (<see cref="UiInputMode"/>): with keys or a
    /// gamepad the highlighted room glows and shows its name, and the arrows or d-pad move it
    /// (<see cref="NestNavigation.Move"/>); with the mouse only the room under the pointer does; after a touch
    /// none does. Nothing shows while the camera glides or while any screen is above the nest.
    /// </para>
    /// <para>
    /// Entering: <see cref="Enter"/> is ignored while the camera glides or while anything is above the nest, so
    /// a double click or a key held through the glide opens one room. When the glide arrives the room's screen
    /// opens (the kit fades it in over the moved nest). When the room has fully closed the camera glides home.
    /// Back during the glide in turns the camera round, and nothing opens.
    /// </para>
    /// <para>
    /// Coming back from a level (<see cref="SceneLoader.LastLevelId"/> set): the Map Room opens at once, with no
    /// glide, on the hill just played; Back from it glides to the nest view. Play pressed in Home has no loader
    /// yet (ruling K5) and lands on the nest with the Map Room highlighted.
    /// </para>
    /// <para>
    /// Input comes through the kit's input actions (Navigate, Submit, RightClick), never a device directly.
    /// Right-click is Back for the whole of Home. Runs after the EventSystem in a frame, so a Submit that enters a
    /// room has already been handled by the UI module before the room's controls exist. Nothing allocates per
    /// frame.
    /// </para>
    /// </remarks>
    [DefaultExecutionOrder(100)]
    public class NestHome : MonoBehaviour
    {
        /// <summary>How long a room takes to fade in when Reduced motion stills the glide.</summary>
        public const float ReducedMotionFadeSeconds = 0.15f;

        [Tooltip("The kit's screen host on the Home canvas.")]
        [SerializeField] private UiScreenHost _host;

        [Tooltip("The nest's own screen, the bottom of the host's stack.")]
        [SerializeField] private UiScreen _nest;

        [Tooltip("The four room close-ups.")]
        [SerializeField] private NestRoomScreens _rooms;

        [Tooltip("The Home camera's glide.")]
        [SerializeField] private NestCamera _camera;

        [Tooltip("The four room shapes on the nest picture.")]
        [SerializeField] private NestRoomHotspot[] _hotspots = new NestRoomHotspot[0];

        [Tooltip("The Surface, whose \"Leave the colony?\" question Back on the nest asks.")]
        [SerializeField] private Surface _surface;

        [Tooltip("The kit's input mode on the Home canvas: which highlight shows.")]
        [SerializeField] private UiInputMode _inputMode;

        [Tooltip("Arrows, d-pad, left stick (kit UI/Navigate).")]
        [SerializeField] private InputActionReference _navigate;

        [Tooltip("Enter, Space, gamepad South (kit UI/Submit).")]
        [SerializeField] private InputActionReference _submit;

        [Tooltip("The mouse's right button (kit UI/RightClick): Back.")]
        [SerializeField] private InputActionReference _rightClick;

        [Tooltip("Under the nest's names: shows the room painting fading out after a room closes with Reduced motion on.")]
        [SerializeField] private Image _roomFade;

        private enum State
        {
            AtNest,
            GlidingIn,
            InRoom,
            GlidingOut,
        }

        private State _state = State.AtNest;
        private NestRoom _room;               // the room being entered, open, or left
        private NestRoom _keysRoom = NestRoom.MapRoom;
        private bool _hovering;
        private NestRoom _hoverRoom;
        private NestRoomHotspot _shown;
        private Vector2Int _lastDirection;

        private CanvasGroup _fading;
        private UiScreen _fadingScreen;
        private float _fadeTime;
        private float _fadeOutTime = -1f;   // >= 0 while the room painting fades out (Reduced motion)
        private int _topChangedFrame = -1;

        private Canvas _canvas;
        private Camera _view;
        private int _labelWidth;
        private int _labelHeight;
        private float _labelScale;

        private Action _arrivedIn;
        private Action _arrivedHome;
        private Action _refresh;
        private Action<UiScreen> _onTopChanged;
        private Action<UiScreen> _onBackAtRoot;

        /// <summary>The room the keys highlight (moved by the arrows, set by a hover or a click).</summary>
        public NestRoom Highlighted => _keysRoom;

        /// <summary>The room glowing and showing its name now, or null when none does.</summary>
        public NestRoomHotspot Shown => _shown;

        /// <summary>The camera is gliding in or out.</summary>
        public bool IsGliding => _state == State.GlidingIn || _state == State.GlidingOut || (_camera != null && _camera.IsGliding);

        /// <summary>The room's painting is fading out over the nest (leaving a room with Reduced motion on).</summary>
        public bool IsFadingOut => _fadeOutTime >= 0f;

        /// <summary>On the nest view, still, with nothing above the nest: hovers, keys and clicks count.</summary>
        public bool TakesInput => _state == State.AtNest && !IsGliding && _host != null && _host.Top == _nest && _nest != null;

        private void Awake()
        {
            _arrivedIn = OnArrivedIn;
            _arrivedHome = OnArrivedHome;
            _refresh = Refresh;
            _onTopChanged = OnTopChanged;
            _onBackAtRoot = OnBackAtRoot;
        }

        private void OnEnable()
        {
            if (_host != null)
            {
                _host.TopChanged += _onTopChanged;
                _host.BackAtRoot += _onBackAtRoot;
            }
            if (_inputMode != null)
            {
                _inputMode.Changed += _refresh;
            }
        }

        private void OnDisable()
        {
            if (_host != null)
            {
                _host.TopChanged -= _onTopChanged;
                _host.BackAtRoot -= _onBackAtRoot;
            }
            if (_inputMode != null)
            {
                _inputMode.Changed -= _refresh;
            }
        }

        // After every OnEnable of the scene, so the nest screen is already the bottom of the stack.
        private void Start()
        {
            SceneLoader loader = SceneLoader.Current;
            string last = loader != null ? loader.LastLevelId : null;
            bool kingdomAsked = CampaignSession.TakeKingdomAsked(); // the World Map sent the player here to choose

            // A returning player lands where they left off: straight back to the World Map when it was the last
            // screen before the restart and the campaign goes on (CampaignResume). Asked once per launch.
            if (!kingdomAsked && CampaignResume.TakeLaunchResume() && last == null && loader != null)
            {
                loader.OpenWorldMap();
                return;
            }

            CampaignResume.MarkNest();
            NestRoomScreen map = _rooms != null ? _rooms.Get(NestRoom.MapRoom) : null;
            NestRoomScreen chamber = _rooms != null ? _rooms.Get(NestRoom.QueensChamber) : null;

            // First run, step 2: back from Boot Camp, won, with no kingdom chosen yet: straight to the throne.
            QueensChamber throne = chamber != null ? chamber.GetComponent<QueensChamber>() : null;
            bool choiceDue = FirstRun.KingdomChoiceDue;
            if ((last != null || kingdomAsked) && choiceDue && throne != null && _host != null)
            {
                OpenAtOnce(NestRoom.QueensChamber, chamber);
                throne.OpenKingdoms();
                Refresh();
                return;
            }

            // Back from a level: the Map Room, on the hill just played.
            if (last != null && map != null && _host != null)
            {
                OpenAtOnce(NestRoom.MapRoom, map);
                MapRoom mapRoom = map.GetComponent<MapRoom>();
                // A campaign fight (L10_Field) has no pin: the room keeps its own pick, quietly.
                if (mapRoom != null && mapRoom.HasPin(last)) mapRoom.Select(last);
            }
            // Opening the game: the nest, with the Map Room highlighted; the Map Room says the first-run
            // objective when it opens (MapRoom), so no toast here queues in front of a room's own.
            Refresh();
        }

        // Opens a room with no glide, as if the camera were already there; Back glides to the nest view.
        private void OpenAtOnce(NestRoom room, NestRoomScreen screen)
        {
            _room = room;
            _keysRoom = room;
            _state = State.InRoom;
            if (_camera != null) _camera.JumpTo(room);
            _host.Open(screen.Screen);
        }

        /// <summary>
        /// Enters a room: the camera glides to it, then its screen opens. Ignored while the camera glides or while
        /// any screen is above the nest.
        /// </summary>
        public void Enter(NestRoom room)
        {
            if (!TakesInput || _rooms == null || _rooms.Get(room) == null)
            {
                return;
            }

            _room = room;
            _keysRoom = room;
            _state = State.GlidingIn;
            Refresh();
            if (_camera != null)
            {
                _camera.GlideTo(room, _arrivedIn);
            }
            else
            {
                OnArrivedIn();
            }
        }

        // ---- from the hotspots ----

        internal void PointerEntered(NestRoomHotspot hotspot)
        {
            _hovering = true;
            _hoverRoom = hotspot.Room;
            if (TakesInput)
            {
                _keysRoom = hotspot.Room; // the arrows go on from the room last pointed at
            }
            Refresh();
        }

        internal void PointerExited(NestRoomHotspot hotspot)
        {
            if (_hovering && _hoverRoom == hotspot.Room)
            {
                _hovering = false;
                Refresh();
            }
        }

        internal void Clicked(NestRoomHotspot hotspot)
        {
            Enter(hotspot.Room);
        }

        // ---- per frame ----

        private void Update()
        {
            if (_rightClick != null && _rightClick.action != null && _rightClick.action.WasPressedThisFrame() && _host != null)
            {
                _host.Back();
            }

            ReadKeys();

            if (_state == State.InRoom)
            {
                NestRoomScreen screen = _rooms != null ? _rooms.Get(_room) : null;
                if (screen == null || (!_host.IsOpen(screen.Screen) && !_host.IsClosing(screen.Screen)))
                {
                    // The room has fully closed (its fade-out is over): back to the nest view. With Reduced motion
                    // the kit closed it at once, so its painting fades out over the nest first.
                    _state = State.GlidingOut;
                    if (screen != null && _roomFade != null && NestCamera.ReducedMotion)
                    {
                        StartFadeOut(screen);
                    }
                    else
                    {
                        GlideHome();
                    }
                }
            }

            if (_fadeOutTime >= 0f)
            {
                FadeOut();
            }

            if (_fading != null)
            {
                Fade();
            }
        }

        private void LateUpdate()
        {
            if (_shown != null)
            {
                PlaceLabel(_shown, false);
            }
        }

        // Keys count only from the frame after the nest came back on top: the press that closed what was above it
        // (Enter or South on the popup's Stay) is still "pressed this frame", and must not also enter a room.
        private void ReadKeys()
        {
            bool settled = Time.frameCount != _topChangedFrame;
            Vector2 value = _navigate != null && _navigate.action != null ? _navigate.action.ReadValue<Vector2>() : Vector2.zero;
            Vector2Int direction = Dominant(value);
            if (direction != _lastDirection)
            {
                _lastDirection = direction;
                if (direction != Vector2Int.zero && settled && TakesInput)
                {
                    _keysRoom = NestNavigation.Move(_keysRoom, direction);
                    Refresh();
                }
            }

            if (settled && TakesInput && _submit != null && _submit.action != null && _submit.action.WasPressedThisFrame())
            {
                Enter(_keysRoom);
            }
        }

        // The one direction a push means: the stronger axis, once it is past half way.
        private static Vector2Int Dominant(Vector2 value)
        {
            if (value.sqrMagnitude < 0.25f)
            {
                return Vector2Int.zero;
            }
            if (Mathf.Abs(value.x) >= Mathf.Abs(value.y))
            {
                return value.x > 0f ? Vector2Int.right : Vector2Int.left;
            }
            return value.y > 0f ? Vector2Int.up : Vector2Int.down;
        }

        // ---- glide and screens ----

        private void OnArrivedIn()
        {
            if (_state != State.GlidingIn)
            {
                return;
            }

            _state = State.InRoom;
            NestRoomScreen screen = _rooms.Get(_room);
            _host.Open(screen.Screen);
            if (NestCamera.ReducedMotion)
            {
                // The kit opens at once with Reduced motion; the nest still cross-fades to the room, briefly.
                _fading = screen.GetComponent<CanvasGroup>();
                _fadingScreen = screen.Screen;
                _fadeTime = 0f;
                if (_fading != null) _fading.alpha = 0f;
            }
            Refresh();
        }

        private void OnArrivedHome()
        {
            if (_state != State.GlidingOut)
            {
                return;
            }
            _state = State.AtNest;
            Refresh();
        }

        private void Fade()
        {
            if (_fadingScreen == null || !_host.IsOpen(_fadingScreen))
            {
                _fading = null; // closed meanwhile: the kit has set it
                _fadingScreen = null;
                return;
            }

            _fadeTime += Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(_fadeTime / ReducedMotionFadeSeconds);
            _fading.alpha = alpha;
            if (alpha >= 1f)
            {
                _fading = null;
                _fadingScreen = null;
            }
        }

        private void OnBackAtRoot(UiScreen root)
        {
            if (root != _nest)
            {
                return;
            }

            switch (_state)
            {
                case State.AtNest:
                    if (_surface != null)
                    {
                        _surface.AskToLeave();
                    }
                    break;

                case State.GlidingIn:
                    // Back before the room opened: turn round, open nothing.
                    _state = State.GlidingOut;
                    if (_camera != null) _camera.GlideHome(_arrivedHome);
                    else OnArrivedHome();
                    break;

                // Gliding home already, or the room is still closing: nothing more to undo.
            }
            Refresh();
        }

        private void OnTopChanged(UiScreen top)
        {
            _topChangedFrame = Time.frameCount;
            Refresh();
        }

        private void GlideHome()
        {
            if (_camera != null) _camera.GlideHome(_arrivedHome);
            else OnArrivedHome();
        }

        // The closed room's painting, placed where the room screen drew it (the same 640x360 holder), fades from
        // whole to gone over the nest, the way it faded in. Its buttons and panels are already gone.
        private void StartFadeOut(NestRoomScreen screen)
        {
            Image painting = screen.Painting;
            var area = painting != null ? painting.transform.parent as RectTransform : null;
            if (area == null)
            {
                GlideHome();
                return;
            }

            RectTransform fade = _roomFade.rectTransform;
            fade.anchorMin = area.anchorMin;
            fade.anchorMax = area.anchorMax;
            fade.pivot = area.pivot;
            fade.sizeDelta = area.sizeDelta;
            fade.localScale = area.localScale;
            fade.anchoredPosition = area.anchoredPosition;
            _roomFade.sprite = painting.sprite;
            _roomFade.color = Color.white;
            _roomFade.gameObject.SetActive(true);
            _fadeOutTime = 0f;
        }

        private void FadeOut()
        {
            _fadeOutTime += Time.unscaledDeltaTime;
            float alpha = 1f - Mathf.Clamp01(_fadeOutTime / ReducedMotionFadeSeconds);
            _roomFade.color = new Color(1f, 1f, 1f, alpha);
            if (alpha <= 0f)
            {
                _fadeOutTime = -1f;
                _roomFade.gameObject.SetActive(false);
                GlideHome();
            }
        }

        // ---- the one highlight ----

        private void Refresh()
        {
            NestRoomHotspot want = null;
            if (TakesInput)
            {
                UiInputKind kind = _inputMode != null ? _inputMode.Kind : UiInputKind.Keys;
                if (kind == UiInputKind.Keys)
                {
                    want = HotspotOf(_keysRoom);
                }
                else if (kind == UiInputKind.Mouse && _hovering)
                {
                    want = HotspotOf(_hoverRoom);
                }
            }

            if (want == _shown)
            {
                return;
            }
            if (_shown != null)
            {
                _shown.SetHighlighted(false);
            }
            _shown = want;
            if (_shown != null)
            {
                PlaceLabel(_shown, true);
                _shown.SetHighlighted(true);
            }
        }

        private NestRoomHotspot HotspotOf(NestRoom room)
        {
            for (int i = 0; i < _hotspots.Length; i++)
            {
                if (_hotspots[i] != null && _hotspots[i].Room == room)
                {
                    return _hotspots[i];
                }
            }
            return null;
        }

        // The name label's bottom centre on the room's label anchor, on whole canvas units (so whole screen pixels).
        // Done when shown and again only when the window or the canvas scale changes.
        private void PlaceLabel(NestRoomHotspot hotspot, bool force)
        {
            RectTransform label = hotspot.Label;
            if (label == null || hotspot.LabelAnchor == null || _camera == null)
            {
                return;
            }
            if (_canvas == null)
            {
                _canvas = label.GetComponentInParent<Canvas>(true);
                if (_canvas == null)
                {
                    return;
                }
            }

            float scale = _canvas.rootCanvas.scaleFactor;
            int width = UnityEngine.Screen.width;
            int height = UnityEngine.Screen.height;
            if (!force && width == _labelWidth && height == _labelHeight && Mathf.Approximately(scale, _labelScale))
            {
                return;
            }
            _labelWidth = width;
            _labelHeight = height;
            _labelScale = scale;
            if (scale <= 0f)
            {
                return;
            }

            if (_view == null)
            {
                _view = _camera.GetComponent<Camera>();
                if (_view == null)
                {
                    return;
                }
            }

            // The anchor as it shows on the nest view (the camera is home whenever a label shows).
            Vector3 anchor = hotspot.LabelAnchor.position + (_camera.HomePosition - _camera.transform.position);
            anchor.z = hotspot.LabelAnchor.position.z;
            Vector3 screenPoint = _view.WorldToScreenPoint(anchor);
            float x = Mathf.Round(screenPoint.x / scale - label.sizeDelta.x / 2f);
            float y = Mathf.Round(screenPoint.y / scale);
            label.anchoredPosition = new Vector2(x, y);
        }
    }
}
