using System;
using System.Collections.Generic;

namespace Nilly.GameUiKit
{
    /// <summary>Where the toast on show is in its life.</summary>
    public enum ToastPhase
    {
        /// <summary>Nothing shows.</summary>
        Idle,

        /// <summary>Fading in.</summary>
        Entering,

        /// <summary>Fully shown.</summary>
        Holding,

        /// <summary>Fading out.</summary>
        Leaving,
    }

    /// <summary>
    /// The toasts waiting and the one on show, as plain C# with no clock: the caller passes the time that
    /// passed to <see cref="Tick"/> (unscaled, so a paused game still ends its toasts). One toast shows at a
    /// time, first asked first shown. A toast lives <c>holdSeconds</c> from the moment it starts, the fade in
    /// included, then fades out. <see cref="Immediate"/> (Reduced motion) makes both fades jump.
    /// </summary>
    /// <remarks>
    /// Asking for the text that is on show (and not yet leaving) restarts its hold instead of queueing it, and
    /// asking for the text last in the queue is dropped, so a button pressed ten times shows one toast, not
    /// ten in a row. After the first allocation of the queue's storage it allocates nothing.
    /// </remarks>
    public sealed class ToastQueue
    {
        private readonly float _hold;
        private readonly float _open;
        private readonly float _close;
        private readonly UiTween _tween = new UiTween();
        private readonly Queue<string> _waiting = new Queue<string>();
        private string _last; // the text last in the queue, for the duplicate check
        private float _elapsed;

        public ToastQueue(float holdSeconds, float openSeconds, float closeSeconds)
        {
            _hold = holdSeconds;
            _open = openSeconds;
            _close = closeSeconds;
        }

        /// <summary>Reduced motion: toasts start fully shown and end at once, after the same hold.</summary>
        public bool Immediate { get; set; }

        /// <summary>The text on show, or null.</summary>
        public string Current { get; private set; }

        public ToastPhase Phase { get; private set; }

        /// <summary>How many are waiting behind the one on show.</summary>
        public int Waiting => _waiting.Count;

        /// <summary>Counts the toasts started, so a caller can tell a new toast from the same one asked again.</summary>
        public int Serial { get; private set; }

        /// <summary>How shown the toast is, 0 to 1, through the kit's easing.</summary>
        public float Shown => _tween.Eased;

        /// <summary>Shows <paramref name="text"/> now, or after the toasts ahead of it. Nothing or empty is ignored.</summary>
        public void Add(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            if (Phase == ToastPhase.Idle)
            {
                Start(text);
                return;
            }

            if (_waiting.Count == 0 && text == Current && Phase != ToastPhase.Leaving)
            {
                _elapsed = 0f;
                return;
            }

            if (_waiting.Count > 0 && text == _last) return;

            _waiting.Enqueue(text);
            _last = text;
        }

        /// <summary>Moves on by <paramref name="deltaSeconds"/>.</summary>
        public void Tick(float deltaSeconds)
        {
            if (Phase == ToastPhase.Idle) return;

            _elapsed += deltaSeconds;
            if (_tween.Tick(deltaSeconds) && Phase == ToastPhase.Entering) Phase = ToastPhase.Holding;

            if (Phase != ToastPhase.Leaving && _elapsed >= _hold)
            {
                Phase = ToastPhase.Leaving;
                _tween.MoveTo(0f, _close, Immediate);
                _tween.Tick(Math.Min(deltaSeconds, _elapsed - _hold)); // the part of this frame past the hold
            }

            if (Phase == ToastPhase.Leaving && !_tween.Running) Finish();
        }

        /// <summary>Drops the toast on show and every one waiting, without a fade.</summary>
        public void Clear()
        {
            _waiting.Clear();
            _last = null;
            Current = null;
            Phase = ToastPhase.Idle;
            _tween.MoveTo(0f, 0f, true);
        }

        private void Start(string text)
        {
            Current = text;
            Serial++;
            _elapsed = 0f;
            _tween.MoveTo(0f, 0f, true); // from nothing
            _tween.MoveTo(1f, _open, Immediate);
            Phase = _tween.Running ? ToastPhase.Entering : ToastPhase.Holding;
        }

        private void Finish()
        {
            Current = null;
            Phase = ToastPhase.Idle;
            if (_waiting.Count > 0) Start(_waiting.Dequeue());
            else _last = null;
        }
    }
}
