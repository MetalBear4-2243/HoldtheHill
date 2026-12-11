using System;
using System.Collections.Generic;

namespace Nilly.GameUiKit
{
    /// <summary>What a stack entry is: a screen hides what is under it, a popup does not.</summary>
    public enum ScreenKind
    {
        Screen,
        Popup,
    }

    /// <summary>What <see cref="ScreenStack.Open"/> did.</summary>
    public enum OpenResult
    {
        /// <summary>It was put on top (<see cref="ScreenStack.Opened"/> was raised).</summary>
        Opened,

        /// <summary>It was closing and is open again where it was (<see cref="ScreenStack.TurnedRound"/>).</summary>
        TurnedRound,

        /// <summary>A popup is showing, so this one waits its turn. Nothing was raised.</summary>
        Queued,

        /// <summary>It is already open or already waiting. Nothing changed.</summary>
        AlreadyOpen,
    }

    /// <summary>What <see cref="ScreenStack.Back"/> decided.</summary>
    public enum BackResult
    {
        /// <summary>The top entry started to close; its key is in the <c>out</c> argument.</summary>
        Closed,

        /// <summary>The top is the only open screen: nothing was closed. The host decides (for example "Quit?").</summary>
        AtRoot,

        /// <summary>Nothing to close, or something is still playing its close motion: the press is dropped.</summary>
        Ignored,
    }

    /// <summary>
    /// The order of the screens and popups that are open, and the rules for them. It is plain C# with no
    /// Unity types and knows no clock: the host (<c>UiScreenHost</c>) owns one, calls it, and plays the
    /// motion for what it reports.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Entries are told apart by a key the host chooses (the screen object, a name). Keys are compared with
    /// <see cref="object.Equals(object, object)"/>.
    /// </para>
    /// <para>
    /// <b>Closing.</b> <see cref="Close"/> marks an entry closing at once: it no longer counts as open, is
    /// never <see cref="Top"/> and shows the entry under it again, but it stays in the order so the host can
    /// play its close motion. The host calls <see cref="Finish"/> when that motion ends, which removes it.
    /// <see cref="Open"/> on a closing entry turns it round (it is open again, same place).
    /// </para>
    /// <para>
    /// <b>Hidden.</b> A screen hides every entry under it; a popup hides nothing. A closing entry is never
    /// hidden (it is still on screen, moving), and a closing screen hides nothing.
    /// </para>
    /// <para>
    /// <b>Popups.</b> One popup shows at a time. Another one asked for meanwhile waits in a queue and shows
    /// when the current one has been <see cref="Finish"/>ed (not when it starts to close).
    /// </para>
    /// <para>
    /// <b>Events.</b> Each call settles the whole state first (order, closing, hidden, top, the popup
    /// queue) and only then raises its events, in this order: Opened / TurnedRound / Closing / Closed,
    /// then HiddenChanged for each entry whose hidden state changed, then TopChanged if the top changed.
    /// So inside any handler every read (<see cref="IsHidden"/>, <see cref="Top"/>, ...) already shows
    /// what that call did. Events are delivered one at a time, in the order they happened: a handler may
    /// call the stack again, and that call changes the state at once, but its own events are delivered
    /// after the ones already waiting (a Closed handler that opens a popup waits behind a queued one).
    /// Nothing allocates once the lists have grown, apart from a new entry on <see cref="Open"/>.
    /// </para>
    /// </remarks>
    public sealed class ScreenStack
    {
        private sealed class Entry
        {
            public object Key;
            public ScreenKind Kind;
            public bool Closing;
            public bool Hidden;
            public bool HiddenReported;
        }

        private enum EventKind
        {
            Opened,
            TurnedRound,
            Closing,
            Closed,
            Hidden,
            Shown,
            TopChanged,
        }

        private struct Pending
        {
            public EventKind Kind;
            public object Key;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly List<object> _queue = new List<object>();
        private readonly List<Pending> _pending = new List<Pending>();
        private object _reportedTop;
        private bool _dispatching;

        /// <summary>Raised when an entry is put on the stack (also when a queued popup gets its turn).</summary>
        public event Action<object> Opened;

        /// <summary>Raised when an entry that was closing is open again.</summary>
        public event Action<object> TurnedRound;

        /// <summary>Raised when an entry starts to close. Play its close motion, then call <see cref="Finish"/>.</summary>
        public event Action<object> Closing;

        /// <summary>Raised when <see cref="Finish"/> removed an entry. Deactivate it.</summary>
        public event Action<object> Closed;

        /// <summary>Raised when the entry taking input changed. The argument is the new <see cref="Top"/>, or null.</summary>
        public event Action<object> TopChanged;

        /// <summary>Raised when an entry becomes covered by a screen (true) or uncovered (false).</summary>
        public event Action<object, bool> HiddenChanged;

        /// <summary>Entries in the order, closing ones included. Queued popups are not in it.</summary>
        public int Count => _entries.Count;

        /// <summary>Popups waiting for the one on screen to finish.</summary>
        public int QueuedCount => _queue.Count;

        /// <summary>The entry taking input: the last one that is not closing, or null.</summary>
        public object Top
        {
            get
            {
                for (int i = _entries.Count - 1; i >= 0; i--)
                {
                    if (!_entries[i].Closing) return _entries[i].Key;
                }
                return null;
            }
        }

        /// <summary>The key at <paramref name="index"/> in the order, 0 being the bottom.</summary>
        public object KeyAt(int index) => _entries[index].Key;

        /// <summary>True while the entry is in the order, open or closing (not while it is only queued).</summary>
        public bool Contains(object key) => Find(key) >= 0;

        /// <summary>True if the entry is in the order and not closing.</summary>
        public bool IsOpen(object key)
        {
            int i = Find(key);
            return i >= 0 && !_entries[i].Closing;
        }

        public bool IsClosing(object key)
        {
            int i = Find(key);
            return i >= 0 && _entries[i].Closing;
        }

        /// <summary>True if an open screen is above the entry. False for closing entries and unknown keys.</summary>
        public bool IsHidden(object key)
        {
            int i = Find(key);
            return i >= 0 && _entries[i].Hidden;
        }

        /// <summary>True if the popup is waiting for its turn.</summary>
        public bool IsQueued(object key) => FindQueued(key) >= 0;

        /// <summary>
        /// Puts <paramref name="key"/> on top. A screen opened while a popup shows goes above that popup.
        /// An entry that is closing is turned round instead; one that is open or queued is left alone;
        /// a popup asked for while another is in the stack (closing too) waits in the queue.
        /// <paramref name="kind"/> is only read when the entry is new.
        /// </summary>
        public OpenResult Open(object key, ScreenKind kind)
        {
            int i = Find(key);
            if (i >= 0)
            {
                Entry existing = _entries[i];
                if (!existing.Closing) return OpenResult.AlreadyOpen;

                existing.Closing = false;
                Raise(EventKind.TurnedRound, key);
                Refresh();
                Dispatch();
                return OpenResult.TurnedRound;
            }

            if (FindQueued(key) >= 0) return OpenResult.AlreadyOpen;

            if (kind == ScreenKind.Popup && HasPopup())
            {
                _queue.Add(key);
                return OpenResult.Queued;
            }

            Push(key, kind);
            Refresh();
            Dispatch();
            return OpenResult.Opened;
        }

        /// <summary>
        /// Starts closing the entry, or drops it from the popup queue. False if it is unknown or already closing.
        /// </summary>
        public bool Close(object key)
        {
            int i = Find(key);
            if (i < 0)
            {
                int q = FindQueued(key);
                if (q < 0) return false;
                _queue.RemoveAt(q);
                return true;
            }

            Entry entry = _entries[i];
            if (entry.Closing) return false;

            entry.Closing = true;
            Raise(EventKind.Closing, key);
            Refresh();
            Dispatch();
            return true;
        }

        /// <summary>
        /// The host calls this when the close motion ended: removes the entry (which must be closing) and,
        /// if it was the popup on screen, shows the next waiting popup. False if the entry is not closing
        /// (for example it was turned round), so a late call is harmless.
        /// </summary>
        public bool Finish(object key)
        {
            int i = Find(key);
            if (i < 0 || !_entries[i].Closing) return false;

            _entries.RemoveAt(i);
            Raise(EventKind.Closed, key);

            if (_queue.Count > 0 && !HasPopup())
            {
                object next = _queue[0];
                _queue.RemoveAt(0);
                Push(next, ScreenKind.Popup);
            }

            Refresh();
            Dispatch();
            return true;
        }

        /// <summary>
        /// What one Back press does. Closes the top entry (<see cref="BackResult.Closed"/>) unless it is the
        /// only open screen (<see cref="BackResult.AtRoot"/>, nothing changes) or the last entry in the order
        /// is still closing (<see cref="BackResult.Ignored"/>), so a quick second press never closes two things.
        /// </summary>
        public BackResult Back(out object key)
        {
            key = null;
            if (_entries.Count == 0 || _entries[_entries.Count - 1].Closing) return BackResult.Ignored;

            object top = Top;
            if (top == null) return BackResult.Ignored;

            if (_entries[Find(top)].Kind == ScreenKind.Screen && OpenCount() == 1)
            {
                key = top;
                return BackResult.AtRoot;
            }

            Close(top);
            key = top;
            return BackResult.Closed;
        }

        /// <summary>
        /// Forgets everything without raising events (the host is being torn down or reset), events not yet
        /// delivered included.
        /// </summary>
        public void Clear()
        {
            _entries.Clear();
            _queue.Clear();
            _pending.Clear();
            _reportedTop = null;
        }

        private void Push(object key, ScreenKind kind)
        {
            _entries.Add(new Entry { Key = key, Kind = kind });
            Raise(EventKind.Opened, key);
        }

        private void Raise(EventKind kind, object key) => _pending.Add(new Pending { Kind = kind, Key = key });

        // Delivers the waiting events in order. A call made from a handler adds its events to the end and
        // returns; the outermost call delivers them. If a handler throws, the events after it stay waiting
        // and go out with the next call.
        private void Dispatch()
        {
            if (_dispatching) return;

            _dispatching = true;
            try
            {
                while (_pending.Count > 0)
                {
                    Pending next = _pending[0];
                    _pending.RemoveAt(0);
                    switch (next.Kind)
                    {
                        case EventKind.Opened: Opened?.Invoke(next.Key); break;
                        case EventKind.TurnedRound: TurnedRound?.Invoke(next.Key); break;
                        case EventKind.Closing: Closing?.Invoke(next.Key); break;
                        case EventKind.Closed: Closed?.Invoke(next.Key); break;
                        case EventKind.Hidden: HiddenChanged?.Invoke(next.Key, true); break;
                        case EventKind.Shown: HiddenChanged?.Invoke(next.Key, false); break;
                        case EventKind.TopChanged: TopChanged?.Invoke(next.Key); break;
                    }
                }
            }
            finally
            {
                _dispatching = false;
            }
        }

        // Works out hidden and top from the order, then queues a report of what differs from what was last reported.
        private void Refresh()
        {
            bool screenAbove = false;
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                Entry entry = _entries[i];
                entry.Hidden = !entry.Closing && screenAbove;
                if (!entry.Closing && entry.Kind == ScreenKind.Screen) screenAbove = true;
            }

            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (entry.Hidden == entry.HiddenReported) continue;
                entry.HiddenReported = entry.Hidden;
                Raise(entry.Hidden ? EventKind.Hidden : EventKind.Shown, entry.Key);
            }

            object top = Top;
            if (!Equals(top, _reportedTop))
            {
                _reportedTop = top;
                Raise(EventKind.TopChanged, top);
            }
        }

        private int Find(object key)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (Equals(_entries[i].Key, key)) return i;
            }
            return -1;
        }

        private int FindQueued(object key)
        {
            for (int i = 0; i < _queue.Count; i++)
            {
                if (Equals(_queue[i], key)) return i;
            }
            return -1;
        }

        private bool HasPopup()
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Kind == ScreenKind.Popup) return true;
            }
            return false;
        }

        private int OpenCount()
        {
            int n = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (!_entries[i].Closing) n++;
            }
            return n;
        }
    }
}
