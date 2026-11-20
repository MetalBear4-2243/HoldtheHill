using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// A question over the current screen with its text given by code: a message, a safe button and an
    /// optional confirm button ("Leave the colony?" Stay / Leave). Focus starts on the safe button and Back
    /// answers safe, so a stray press never confirms something destructive. Replaces the kit's
    /// UiConfirmDialog.
    /// </summary>
    /// <remarks>
    /// <para>
    /// One popup prefab serves every message: keep one instance under the <see cref="UiScreenHost"/>,
    /// inactive, and call <see cref="Show(string, string, string, Action{PopupAnswer})"/> on it. One popup
    /// shows at a time, first asked first shown. Asked while it is busy (showing, closing or waiting), it
    /// puts the question on another instance of itself that waits its turn; those instances stay under the
    /// same parent, inactive, and are reused, so there are only ever as many as were waiting at once.
    /// </para>
    /// <para>
    /// The answer is given once, when the popup starts to close, so a popup shown from the answer waits
    /// behind it. A popup taken away by anything else (deactivated or destroyed by hand, its scene
    /// unloaded, or dropped from the queue with <see cref="UiScreen.Close"/>) gives no answer.
    /// The message is one line (about 40 characters at the default size); the buttons are 72 units wide.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(UiScreen))]
    [AddComponentMenu("Game UI Kit/uGUI/Popup")]
    public class UiPopup : MonoBehaviour
    {
        [SerializeField] private UiCentredText _message;

        [Tooltip("Focused when the popup opens. Back does what it does.")]
        [SerializeField] private UiButton _safe;

        [Tooltip("Hidden when a popup is shown with no confirm label.")]
        [SerializeField] private UiButton _confirm;

        private readonly List<UiPopup> _copies = new List<UiPopup>();
        private UiScreen _screen;
        private Action<PopupAnswer> _answered;
        private bool _confirmed;
        private bool _hooked;
        private bool _homeKnown;
        private Vector2 _safeHome;

        /// <summary>The screen this popup is on.</summary>
        public UiScreen Screen => _screen != null ? _screen : _screen = GetComponent<UiScreen>();

        /// <summary>Showing, closing, or waiting its turn.</summary>
        public bool IsBusy
        {
            get
            {
                UiScreenHost host = Screen.Host;
                return host != null && (host.IsOpen(Screen) || host.IsClosing(Screen) || host.IsQueued(Screen));
            }
        }

        /// <summary>
        /// Shows <paramref name="message"/> with a safe and a confirm button, or queues it behind the popup on
        /// screen. <paramref name="answered"/> is called once with the answer. With no confirm label only the
        /// safe button shows, centred. Returns the instance that shows it: this one if it was free.
        /// </summary>
        public UiPopup Show(string message, string safeLabel, string confirmLabel, Action<PopupAnswer> answered)
        {
            UiPopup popup = Free();
            popup.Fill(message, safeLabel, confirmLabel, answered);
            popup.Screen.Open(); // a copy made from an active popup has queued itself already: nothing changes
            return popup;
        }

        /// <summary>Shows <paramref name="message"/> with one button, which answers <see cref="PopupAnswer.Safe"/>.</summary>
        public UiPopup Show(string message, string buttonLabel, Action<PopupAnswer> answered = null) =>
            Show(message, buttonLabel, null, answered);

        // This popup if it is free, else a free copy of it, else a new copy.
        private UiPopup Free()
        {
            if (!IsBusy) return this;

            for (int i = 0; i < _copies.Count; i++)
            {
                UiPopup copy = _copies[i];
                if (copy != null && !copy.IsBusy) return copy;
            }

            _copies.RemoveAll(c => c == null);
            UiPopup made = Instantiate(this, transform.parent);
            made.name = name;
            if (_homeKnown)
            {
                // Copied while it shows one button: the copy's safe button may be off its place.
                made._homeKnown = true;
                made._safeHome = _safeHome;
            }

            _copies.Add(made);
            return made;
        }

        private void Fill(string message, string safeLabel, string confirmLabel, Action<PopupAnswer> answered)
        {
            Hook();
            var safeRect = (RectTransform)_safe.transform;
            if (!_homeKnown)
            {
                _homeKnown = true;
                _safeHome = safeRect.anchoredPosition;
            }

            bool two = !string.IsNullOrEmpty(confirmLabel);
            _message.Text = message;
            _safe.Text = safeLabel;
            _confirm.gameObject.SetActive(two);
            if (two) _confirm.Text = confirmLabel;

            // Alone, the safe button sits in the middle of its row, on a whole unit.
            Vector2 position = _safeHome;
            if (!two)
            {
                float row = ((RectTransform)safeRect.parent).rect.width;
                position.x = Mathf.Floor((row - safeRect.rect.width) / 2f);
            }

            safeRect.anchoredPosition = position;

            Screen.FirstSelected = _safe.Button;
            _answered = answered;
            _confirmed = false;
        }

        private void Hook()
        {
            if (_hooked) return;

            _hooked = true;
            _confirm.Clicked.AddListener(Confirm);
            _safe.Clicked.AddListener(Screen.Back);
        }

        private void OnEnable() => Screen.Closing += OnClosing;

        private void OnDisable() => Screen.Closing -= OnClosing;

        // The confirm button: it closes the popup, and the answer goes out as it starts to close.
        private void Confirm()
        {
            UiFeedback.Raise(UiCue.Press);
            _confirmed = true;
            Screen.Close();
        }

        // Any real close: the confirm button, the safe button, Back, Esc, East.
        private void OnClosing()
        {
            PopupAnswer answer = _confirmed ? PopupAnswer.Confirm : PopupAnswer.Safe;
            Action<PopupAnswer> answered = _answered;
            _answered = null;
            _confirmed = false;
            answered?.Invoke(answer);
        }
    }
}
