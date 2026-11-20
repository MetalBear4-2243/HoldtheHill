using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// The kit root's one owner of screens and popups: it keeps a <see cref="ScreenStack"/>, plays each
    /// screen's motion for what the stack reports, gives input to the screen on top only, and is the only
    /// reader of Back (Cancel) and of the two tab actions. One reader is what makes "one Back closes one
    /// thing" hold, whatever screens a game puts under it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Screens (<see cref="UiScreen"/>) sit anywhere under the host. Open one with
    /// <see cref="UiScreen.Open"/> or <see cref="Open"/>, or by activating it; a screen left active in a
    /// scene opens itself. The host activates a screen when it is put on the stack and deactivates it when
    /// its close motion has ended. A screen deactivated or destroyed by anything else leaves the stack at
    /// once, even half-way through its close, so Back is never stuck waiting for a motion that cannot end.
    /// </para>
    /// <para>
    /// Back closes the top entry. On the only open screen it closes that screen when
    /// "Back closes the root" is ticked (a Settings screen on its own); otherwise it raises
    /// <see cref="BackAtRoot"/> and the game decides (a Title asks "Quit the game?").
    /// Motion honours Reduced motion from the settings.
    /// </para>
    /// </remarks>
    [DisallowMultipleComponent]
    [AddComponentMenu("Game UI Kit/uGUI/Screen Host")]
    public class UiScreenHost : MonoBehaviour
    {
        [Tooltip("Back: Esc and the gamepad's East button.")]
        [SerializeField] private InputActionReference _cancel;

        [Tooltip("The previous tab of the screen on top: Q and the left shoulder.")]
        [SerializeField] private InputActionReference _previousTab;

        [Tooltip("The next tab of the screen on top: E and the right shoulder.")]
        [SerializeField] private InputActionReference _nextTab;

        [Tooltip("Where Reduced motion is read from. With none, screens always move.")]
        [SerializeField] private SettingsHost _settings;

        [Tooltip("Where toasts are shown. With none, Toast does nothing.")]
        [SerializeField] private UiToasts _toasts;

        [Tooltip("Back on the only open screen closes it. Untick it to get BackAtRoot instead and decide in the game.")]
        [SerializeField] private bool _backClosesRoot = true;

        private readonly ScreenStack _stack = new ScreenStack();
        private bool _hooked;
        private bool _shutDown;
        private UiScreen _top;
        private UiScreen _parking;
        private readonly List<UiScreen> _toPark = new List<UiScreen>();

        // Screens opened since the last LateUpdate, to be moved to the end of their parent there (ruling 111).
        // Not moved at once: Unity refuses to reorder children while a parent is being (de)activated, and a
        // screen often opens from its own OnEnable.
        private readonly List<UiScreen> _toRaise = new List<UiScreen>();

        // The input actions this host switched on itself, and so switches off again (ruling 112). An action
        // someone else enabled first (the EventSystem's UI module running the same asset) is left to them.
        private bool _ownsCancel;
        private bool _ownsPreviousTab;
        private bool _ownsNextTab;

        // Enabled hosts, to warn when two read Back at once (ruling 113).
        private static readonly List<UiScreenHost> Enabled = new List<UiScreenHost>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Enabled.Clear(); // domain reload is off by default

        /// <summary>Back was pressed on the only open screen and "Back closes the root" is off.</summary>
        public event Action<UiScreen> BackAtRoot;

        /// <summary>
        /// A screen became covered by a screen opened above it (true) or uncovered (false). A popup covers
        /// nothing. Raised after the call that caused it has settled, so <see cref="IsHidden"/> agrees.
        /// </summary>
        public event Action<UiScreen, bool> HiddenChanged;

        /// <summary>The screen taking input changed. The argument is the new <see cref="Top"/>, or null.</summary>
        public event Action<UiScreen> TopChanged;

        /// <summary>The screen taking input, or null.</summary>
        public UiScreen Top => _stack.Top as UiScreen;

        /// <summary>The screen is on the stack and not closing.</summary>
        public bool IsOpen(UiScreen screen) => _stack.IsOpen(screen);

        /// <summary>The screen is playing its close motion.</summary>
        public bool IsClosing(UiScreen screen) => _stack.IsClosing(screen);

        /// <summary>The popup is waiting for the one on screen to close.</summary>
        public bool IsQueued(UiScreen screen) => _stack.IsQueued(screen);

        /// <summary>
        /// An open screen is above this one (it is covered, though still drawn: the host does not hide covered
        /// screens). False for a popup's covering, for closing screens and for screens not on the stack.
        /// </summary>
        public bool IsHidden(UiScreen screen) => _stack.IsHidden(screen);

        /// <summary>
        /// Puts the screen on top and plays its open motion, turns it round if it is closing, or queues it if
        /// it is a popup and another popup shows.
        /// </summary>
        public OpenResult Open(UiScreen screen)
        {
            if (screen == null) throw new ArgumentNullException(nameof(screen));

            Hook();
            OpenResult result = _stack.Open(screen, screen.Kind);
            if (result == OpenResult.Queued && screen.gameObject.activeSelf)
            {
                // Activated by hand while another popup shows: it waits for its turn unseen and untouchable at
                // once, and inactive from the host's next Update. Not deactivated here: this call usually comes
                // from the screen's own OnEnable, while Unity is still activating it.
                screen.HostHide();
                _toPark.Add(screen);
            }

            return result;
        }

        /// <summary>Starts the screen's close motion, or drops a queued popup. False if it was not open.</summary>
        public bool Close(UiScreen screen)
        {
            Hook();
            return _stack.Close(screen);
        }

        /// <summary>
        /// Shows a short line at the top of the window for a few seconds. It never takes focus and never blocks
        /// a click, and it draws above every screen and popup. One shows at a time, first asked first shown.
        /// </summary>
        public void Toast(string text)
        {
            if (_toasts == null)
            {
                Debug.LogWarning("UiScreenHost.Toast(\"" + text + "\"): this host has no UiToasts.", this);
                return;
            }

            _toasts.Show(text);
        }

        /// <summary>What one Back press does. Returns what happened.</summary>
        public BackResult Back()
        {
            Hook();
            BackResult result = _stack.Back(out object key);
            if (result == BackResult.Ignored) return result;

            UiFeedback.Raise(UiCue.Back);
            if (result == BackResult.AtRoot)
            {
                var root = (UiScreen)key;
                if (!_backClosesRoot)
                {
                    BackAtRoot?.Invoke(root);
                    return result;
                }

                _stack.Close(root);
                return BackResult.Closed;
            }

            return result;
        }

        // A screen was deactivated or destroyed by something other than this host: take it off the stack now,
        // without motion, so nothing waits for a close that can no longer end.
        internal void Forget(UiScreen screen)
        {
            if (_shutDown || screen == _parking) return;

            if (_stack.IsQueued(screen))
            {
                _stack.Close(screen);
                return;
            }

            if (!_stack.Contains(screen)) return;

            _stack.Close(screen);
            _stack.Finish(screen);
        }

        /// <summary>
        /// Where Reduced motion is read from. Set it from code when the <see cref="SettingsHost"/> lives in
        /// another scene, where a serialized reference cannot reach; it is read each time a screen opens or closes.
        /// </summary>
        public SettingsHost Settings
        {
            get => _settings;
            set => _settings = value;
        }

        internal bool ReducedMotion => _settings != null && _settings.Model.ReducedMotion;

        // Hooked on first use rather than in Awake: a screen active in the scene can open before the host wakes.
        private void Hook()
        {
            if (_hooked) return;

            _hooked = true;
            _stack.Opened += OnOpened;
            _stack.TurnedRound += OnTurnedRound;
            _stack.Closing += OnClosing;
            _stack.Closed += OnClosed;
            _stack.TopChanged += OnTopChanged;
            _stack.HiddenChanged += OnHiddenChanged;
        }

        private void OnEnable()
        {
            _shutDown = false;
            Hook();

            // This host reads Back and the two tab actions itself, so it switches them on unless something else
            // already did. The EventSystem's UI module may run the same Cancel action or one from another asset.
            _ownsCancel = EnableIfOff(_cancel);
            _ownsPreviousTab = EnableIfOff(_previousTab);
            _ownsNextTab = EnableIfOff(_nextTab);

            for (int i = 0; i < Enabled.Count; i++)
            {
                if (Enabled[i] == null || Enabled[i] == this) continue;

                Debug.LogWarning("Two UiScreenHosts are enabled, '" + name + "' and '" + Enabled[i].name +
                                 "': each reads Back, so one press closes a screen under each. Keep one per scene.", this);
                break;
            }

            if (!Enabled.Contains(this)) Enabled.Add(this);
        }

        private void OnDisable()
        {
            Enabled.Remove(this);
            DisableIfOwned(_cancel, ref _ownsCancel);
            DisableIfOwned(_previousTab, ref _ownsPreviousTab);
            DisableIfOwned(_nextTab, ref _ownsNextTab);

            // Torn down (a scene unloading) or switched off: forget everything without motion. Screens still
            // active open themselves again when the host comes back.
            _shutDown = true;
            _stack.Clear();
            _toPark.Clear();
            _toRaise.Clear();
            _top = null;
        }

        private void OnDestroy()
        {
            if (!_hooked) return;

            _stack.Opened -= OnOpened;
            _stack.TurnedRound -= OnTurnedRound;
            _stack.Closing -= OnClosing;
            _stack.Closed -= OnClosed;
            _stack.TopChanged -= OnTopChanged;
            _stack.HiddenChanged -= OnHiddenChanged;
        }

        // Switches the action on if it is off. True when this call did it.
        private static bool EnableIfOff(InputActionReference reference)
        {
            if (reference == null || reference.action == null || reference.action.enabled) return false;

            reference.action.Enable();
            return true;
        }

        private static void DisableIfOwned(InputActionReference reference, ref bool owned)
        {
            if (owned && reference != null && reference.action != null) reference.action.Disable();
            owned = false;
        }

        private void Update()
        {
            if (_toPark.Count > 0) Park();
            if (Pressed(_cancel)) Back();
            if (Pressed(_previousTab)) StepTab(-1);
            if (Pressed(_nextTab)) StepTab(1);
        }

        // Before anything is drawn this frame: each screen opened since the last one goes to the end of its
        // parent, in the order they opened, so uGUI draws it above the screens open before it.
        private void LateUpdate()
        {
            if (_toRaise.Count == 0) return;

            for (int i = 0; i < _toRaise.Count; i++)
            {
                UiScreen screen = _toRaise[i];
                if (screen != null && _stack.Contains(screen)) screen.transform.SetAsLastSibling();
            }

            _toRaise.Clear();
        }

        // Deactivates the popups activated by hand that still wait their turn.
        private void Park()
        {
            for (int i = 0; i < _toPark.Count; i++)
            {
                UiScreen screen = _toPark[i];
                if (screen == null || !screen.gameObject.activeSelf || !_stack.IsQueued(screen)) continue;

                _parking = screen;
                screen.gameObject.SetActive(false);
                _parking = null;
            }

            _toPark.Clear();
        }

        private static bool Pressed(InputActionReference reference) =>
            reference != null && reference.action != null && reference.action.WasPerformedThisFrame();

        private void StepTab(int step)
        {
            UiScreen top = Top;
            if (top == null) return;

            UiTabBar tabs = top.TabBar;
            if (tabs != null) tabs.Step(step);
        }

        // ---------- what the stack reports ----------

        private void OnOpened(object key)
        {
            var screen = key as UiScreen;
            if (screen == null)
            {
                // Destroyed while it waited in the popup queue.
                _stack.Close(key);
                _stack.Finish(key);
                return;
            }

            if (!screen.gameObject.activeSelf) screen.gameObject.SetActive(true); // its OnEnable finds it open
            _toRaise.Add(screen); // drawn above the screens open before it, from LateUpdate (ruling 111)
            screen.HostOpened(ReducedMotion);
            UiFeedback.Raise(UiCue.Open);
        }

        private void OnTurnedRound(object key)
        {
            var screen = key as UiScreen;
            if (screen == null || screen.Leaving) return;

            screen.HostTurnedRound(ReducedMotion);
            UiFeedback.Raise(UiCue.Open);
        }

        private void OnClosing(object key)
        {
            var screen = key as UiScreen;
            if (screen == null || screen.Leaving) return; // taken out by hand: Forget finishes it

            UiFeedback.Raise(UiCue.Close);
            screen.HostClosing(ReducedMotion, () => _stack.Finish(screen));
        }

        private void OnClosed(object key)
        {
            var screen = key as UiScreen;
            if (screen == null || screen.Leaving) return;

            screen.gameObject.SetActive(false); // its OnDisable finds it gone
        }

        private void OnTopChanged(object key)
        {
            if (_top != null) _top.HostSetTop(false);

            _top = key as UiScreen;
            if (_top != null)
            {
                _top.HostSetTop(true);
            }
            else if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            TopChanged?.Invoke(_top);
        }

        private void OnHiddenChanged(object key, bool hidden)
        {
            var screen = key as UiScreen;
            if (screen == null) return; // destroyed

            HiddenChanged?.Invoke(screen, hidden);
        }
    }
}
