using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// A menu screen or popup under a <see cref="UiScreenHost"/>. The host decides what is open, what is on
    /// top and what Back closes; the screen holds focus while it is on top, remembers the control that had
    /// it, works out rows and neighbours for the d-pad, and plays its <see cref="UiTransition"/> (if it has
    /// one) when the host says. Carried from the earlier kit's UiScreen, which kept the stack itself.
    /// </summary>
    /// <remarks>
    /// A screen is in its host's stack exactly while its GameObject is active (or playing its close motion):
    /// <see cref="Open"/> activates it, and the host deactivates it once it has closed. Activating it by hand
    /// opens it, and a screen left active in a scene opens itself; deactivating or destroying it by hand
    /// takes it out of the stack at once, even half-way through its close.
    /// Keeping something focused matters for keyboard and gamepad: a click on empty space deselects
    /// everything in stock uGUI, after which the arrow keys do nothing.
    /// </remarks>
    [RequireComponent(typeof(CanvasGroup))]
    [AddComponentMenu("Game UI Kit/uGUI/Screen")]
    public class UiScreen : MonoBehaviour
    {
        [Tooltip("Focused when the screen opens. The first control found if left empty.")]
        [SerializeField] private Selectable _firstSelected;

        [Tooltip("A screen hides the screens under it; a popup does not, and only one popup shows at a time.")]
        [SerializeField] private ScreenKind _kind = ScreenKind.Screen;

        private readonly List<Selectable> _found = new List<Selectable>();
        private readonly List<List<Selectable>> _rows = new List<List<Selectable>>();
        private readonly List<UiFocusable> _focusables = new List<UiFocusable>();
        private readonly List<UiStepperArrow> _arrows = new List<UiStepperArrow>();
        private readonly List<Selectable> _scan = new List<Selectable>(); // FirstUsable's, reused every frame

        private UiScreenHost _host;
        private CanvasGroup _group;
        private UiTransition _transition;
        private UiTabBar _tabBar;
        private bool _cached;
        private GameObject _lastSelected;
        private bool _selectPending;
        private bool _navigationStale;

        public Selectable FirstSelected
        {
            get => _firstSelected;
            set => _firstSelected = value;
        }

        public ScreenKind Kind => _kind;

        /// <summary>The host this screen sits under (the nearest one up the hierarchy), or null.</summary>
        public UiScreenHost Host => _host != null ? _host : _host = GetComponentInParent<UiScreenHost>(true);

        /// <summary>The screen is the one taking input.</summary>
        public bool IsTop { get; private set; }

        /// <summary>The screen is open and has not been told to close.</summary>
        public bool IsOpen => Host != null && Host.IsOpen(this);

        /// <summary>Raised when the screen is put on the stack, before its open motion plays.</summary>
        public event Action Opening;

        /// <summary>Raised when the screen starts its close motion (Back or <see cref="Close"/>), not when it is deactivated by hand.</summary>
        public event Action Closing;

        /// <summary>Opens the screen on its host (or turns it round if it is closing).</summary>
        public void Open() => Host.Open(this);

        /// <summary>Closes the screen with its close motion.</summary>
        public void Close() => Host.Close(this);

        /// <summary>Does what pressing Back does (for a Back or Cancel button on the screen).</summary>
        public void Back() => Host.Back();

        /// <summary>Call when the controls that can take focus changed (a tab's page swapped in).</summary>
        public void InvalidateNavigation() => _navigationStale = true;

        // ---------- told by the host ----------

        // Deactivated or destroyed by hand: the host takes it off the stack with no motion and leaves it be.
        internal bool Leaving { get; private set; }

        internal UiTabBar TabBar
        {
            get
            {
                Cache();
                return _tabBar;
            }
        }

        // Waiting in the popup queue while active: not drawn, not hit.
        internal void HostHide()
        {
            Cache();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        // Put on the stack: start on the first control, play the open motion.
        internal void HostOpened(bool immediate)
        {
            Cache();
            if (_transition == null) _group.alpha = 1f; // a transition sets it itself
            _lastSelected = null;
            _selectPending = true;
            _navigationStale = true;
            Opening?.Invoke();
            if (_transition != null) _transition.Open(immediate);
        }

        // It was closing and is open again: the open motion from where it is, focus where it was.
        internal void HostTurnedRound(bool immediate)
        {
            Cache();
            _selectPending = true;
            if (_transition != null) _transition.Open(immediate);
        }

        // Starts closing. Calls finished when the close motion ends (at once with no motion).
        internal void HostClosing(bool immediate, Action finished)
        {
            Cache();
            Closing?.Invoke();
            if (_transition != null) _transition.Close(immediate, finished);
            else finished();
        }

        // Only the top screen takes the pointer. The ones under it ignore it, and the keyboard and gamepad
        // cannot reach them because focus is held inside the top screen. They are not marked
        // non-interactable: that would redraw every control in its disabled state.
        internal void HostSetTop(bool top)
        {
            Cache();
            IsTop = top;
            _group.blocksRaycasts = top;
            if (top) _selectPending = true; // back to whatever it had focused
            else ForgetPointers();
        }

        private void Cache()
        {
            if (_cached) return;

            _cached = true;
            _group = GetComponent<CanvasGroup>();
            _transition = GetComponent<UiTransition>();
            if (_transition != null && !_transition.Usable) _transition = null; // logged: open and close at once
            _tabBar = GetComponentInChildren<UiTabBar>(true);
        }

        private void OnEnable()
        {
            Leaving = false;
            if (Host != null) Host.Open(this); // activated by hand, or active in the scene: open it
        }

        private void OnDisable()
        {
            Leaving = true;
            IsTop = false;
            if (Host != null) Host.Forget(this); // deactivated by hand or destroyed, even mid-close
        }

        // A queued popup is inactive, so it gets no OnDisable when destroyed.
        private void OnDestroy()
        {
            Leaving = true;
            if (Host != null) Host.Forget(this);
        }

        private void Update()
        {
            if (!IsTop) return;

            if (_navigationStale) RefreshNavigation();
            KeepFocus();
        }

        private void KeepFocus()
        {
            EventSystem events = EventSystem.current;
            if (events == null) return;

            GameObject selected = events.currentSelectedGameObject;
            bool mine = selected != null && selected.activeInHierarchy && selected.transform.IsChildOf(transform);

            if (mine && !_selectPending)
            {
                _lastSelected = selected;
                return;
            }

            _selectPending = false;
            Selectable target = Usable(_lastSelected);
            if (target == null && _firstSelected != null) target = Usable(_firstSelected.gameObject);
            if (target == null) target = FirstUsable();
            if (target == null) return;

            // Code is moving focus here, not the player, so no focus sound.
            using (UiFeedback.Mute())
            {
                events.SetSelectedGameObject(target.gameObject);
            }

            _lastSelected = target.gameObject;
        }

        private Selectable Usable(GameObject candidate)
        {
            if (candidate == null || !candidate.activeInHierarchy || !candidate.transform.IsChildOf(transform)) return null;

            var selectable = candidate.GetComponent<Selectable>();
            return selectable != null && selectable.IsInteractable() ? selectable : null;
        }

        private Selectable FirstUsable()
        {
            // Runs every frame while the top screen has nothing usable: a reused list, so nothing is allocated.
            GetComponentsInChildren(false, _scan);
            Selectable found = null;
            for (int i = 0; i < _scan.Count; i++)
            {
                if (_scan[i].IsInteractable())
                {
                    found = _scan[i];
                    break;
                }
            }

            _scan.Clear();
            return found;
        }

        // ---------- navigation ----------

        // Links the screen's controls for keyboard and gamepad: up and down walk the rows in
        // hierarchy order, left and right move within a side-by-side row (tabs, a button row).
        //
        // Unity's automatic navigation picks the nearest control in the pressed direction, which
        // in a settings list skips rows: a slider's hit area is only the track on the right, so
        // "down" from a tab on the left jumps past it to the next full-width row.
        private void RefreshNavigation()
        {
            _navigationStale = false;
            GetComponentsInChildren(false, _found);

            _rows.Clear();
            Transform rowParent = null;
            foreach (Selectable selectable in _found)
            {
                if (!selectable.isActiveAndEnabled || !selectable.IsInteractable()) continue;

                Transform parent = selectable.transform.parent;
                bool sideBySide = parent != null && parent.GetComponent<UiRowGroup>() != null;
                if (sideBySide && parent == rowParent)
                {
                    _rows[_rows.Count - 1].Add(selectable);
                }
                else
                {
                    _rows.Add(new List<Selectable> { selectable });
                    rowParent = sideBySide ? parent : null;
                }
            }

            for (int r = 0; r < _rows.Count; r++)
            {
                List<Selectable> row = _rows[r];
                for (int i = 0; i < row.Count; i++)
                {
                    row[i].navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit,
                        // A lone control keeps left/right for itself (slider, stepper).
                        selectOnLeft = i > 0 ? row[i - 1] : null,
                        selectOnRight = i < row.Count - 1 ? row[i + 1] : null,
                        selectOnUp = r > 0 ? Pick(_rows[r - 1]) : null,
                        selectOnDown = r < _rows.Count - 1 ? Pick(_rows[r + 1]) : null,
                    };
                }
            }
        }

        // Which control of a row to land on when arriving from another row: in a tab bar the tab whose
        // page is showing, otherwise the first.
        private static Selectable Pick(List<Selectable> row)
        {
            if (row.Count == 1) return row[0];

            var tabs = row[0].transform.parent.GetComponent<UiTabBar>();
            if (tabs != null && tabs.SelectedButton != null && row.Contains(tabs.SelectedButton)) return tabs.SelectedButton;

            return row[0];
        }

        // A covered screen gets no pointer-exit event, so a control the mouse was resting on would keep
        // its hover sprite under the dialog.
        private void ForgetPointers()
        {
            GetComponentsInChildren(true, _focusables);
            foreach (UiFocusable focusable in _focusables) focusable.ForgetPointer();
            GetComponentsInChildren(true, _arrows);
            foreach (UiStepperArrow arrow in _arrows) arrow.ForgetPointer();
        }
    }
}
