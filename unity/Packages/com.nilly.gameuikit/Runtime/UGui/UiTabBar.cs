using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// A row of tabs, each showing one page. Click a tab, move focus along the bar, or use the
    /// shoulder buttons or Q and E from anywhere on the screen: the <see cref="UiScreenHost"/> reads those
    /// two actions and steps the tab bar of the screen on top. Carried from the earlier kit's UiTabBar.
    /// </summary>
    [AddComponentMenu("Game UI Kit/uGUI/Tab Bar")]
    public class UiTabBar : MonoBehaviour
    {
        [Serializable]
        public class Tab
        {
            public UiButton Button;
            public GameObject Page;

            /// <summary>Removed from the bar by <see cref="SetTabHidden"/>; not saved.</summary>
            [NonSerialized] public bool Hidden;
        }

        [SerializeField] private List<Tab> _tabs = new List<Tab>();
        [SerializeField] private int _selectedIndex;
        [SerializeField] private Sprite _activeSprite;
        [SerializeField] private Sprite _inactiveSprite;
        [SerializeField] private Color _activeColour = Color.white;
        [SerializeField] private Color _inactiveColour = Color.grey;
        [SerializeField] private UnityEvent<int> _tabChanged = new UnityEvent<int>();

        private UiScreen _screen;
        private Vector2[] _slots;

        public UnityEvent<int> TabChanged => _tabChanged;
        public int SelectedIndex => _selectedIndex;

        /// <summary>The button of the tab whose page is showing, or null with no tabs.</summary>
        public Selectable SelectedButton => _tabs.Count > 0 && _tabs[_selectedIndex].Button != null ? _tabs[_selectedIndex].Button.Button : null;

        /// <summary>The first control on the page that is showing, or null.</summary>
        public Selectable FirstOnPage => _tabs.Count > 0 && _tabs[_selectedIndex].Page != null
            ? FirstActiveSelectable(_tabs[_selectedIndex].Page)
            : null;

        // The first control that is switched on itself, whether or not the page sits under an inactive screen.
        private static Selectable FirstActiveSelectable(GameObject page)
        {
            foreach (Selectable candidate in page.GetComponentsInChildren<Selectable>(true))
            {
                bool on = true;
                for (Transform t = candidate.transform; on && t != null; t = t.parent)
                {
                    on = t.gameObject.activeSelf;
                    if (t == page.transform) break;
                }

                if (on) return candidate;
            }

            return null;
        }

        /// <summary>How many tabs are on the bar.</summary>
        public int VisibleCount
        {
            get
            {
                int count = 0;
                foreach (Tab tab in _tabs)
                {
                    if (!tab.Hidden) count++;
                }

                return count;
            }
        }

        /// <summary>Removes a tab from the bar (its page is never shown) or puts it back. The others close up.</summary>
        public void SetTabHidden(int index, bool hidden)
        {
            if (index < 0 || index >= _tabs.Count || _tabs[index].Hidden == hidden) return;

            _tabs[index].Hidden = hidden;
            if (hidden && index == _selectedIndex)
            {
                int next = NextVisible(index, 1);
                if (next >= 0) _selectedIndex = next;
            }

            Apply();
        }

        /// <summary>Shows the tab at this place among the tabs on the bar; out of range shows the first one.</summary>
        public void SelectVisible(int visibleIndex)
        {
            int found = -1;
            int seen = 0;
            for (int i = 0; i < _tabs.Count && found < 0; i++)
            {
                if (_tabs[i].Hidden) continue;
                if (seen++ == visibleIndex) found = i;
            }

            if (found < 0) found = NextVisible(-1, 1);
            if (found >= 0) Select(found);
        }

        // The next tab from this one, stepping by 1 or -1 and wrapping, that is on the bar; -1 when none is.
        private int NextVisible(int from, int step)
        {
            for (int n = 1; n <= _tabs.Count; n++)
            {
                int i = (((from + n * step) % _tabs.Count) + _tabs.Count) % _tabs.Count;
                if (!_tabs[i].Hidden) return i;
            }

            return -1;
        }

        public void AddTab(UiButton button, GameObject page)
        {
            _tabs.Add(new Tab { Button = button, Page = page });
            Apply();
        }

        /// <summary>Shows a tab's page. Out-of-range indexes wrap, so +1 and -1 stepping is safe.</summary>
        public void Select(int index)
        {
            if (_tabs.Count == 0) return;

            index = ((index % _tabs.Count) + _tabs.Count) % _tabs.Count;
            if (index == _selectedIndex || _tabs[index].Hidden) return;

            _selectedIndex = index;
            Apply();
            UiFeedback.Raise(UiCue.Press);
            _tabChanged.Invoke(_selectedIndex);
        }

        private void Awake()
        {
            _screen = GetComponentInParent<UiScreen>(true);
            for (int i = 0; i < _tabs.Count; i++)
            {
                int index = i;
                if (_tabs[i].Button == null) continue;

                _tabs[i].Button.Clicked.AddListener(() => Select(index));

                // Moving focus along the bar shows each tab at once.
                _tabs[i].Button.GetComponent<UiFocusable>().Navigated.AddListener(() => Select(index));
            }

            Apply();
        }

        /// <summary>
        /// Shows the neighbouring tab (-1 or +1, wrapping) with focus on its first row: the shoulder buttons.
        /// The host calls it for the screen on top only.
        /// </summary>
        public void Step(int step)
        {
            int next = NextVisible(_selectedIndex, step < 0 ? -1 : 1);
            if (next >= 0) Select(next);
            Selectable first = FirstOnPage;
            if (EventSystem.current == null || first == null) return;

            using (UiFeedback.Mute())
            {
                EventSystem.current.SetSelectedGameObject(first.gameObject);
            }
        }

        private void Apply()
        {
            if (_slots == null || _slots.Length != _tabs.Count)
            {
                // Where the builder put the buttons, kept before any moves up to fill a gap.
                _slots = new Vector2[_tabs.Count];
                for (int i = 0; i < _tabs.Count; i++)
                {
                    if (_tabs[i].Button != null) _slots[i] = ((RectTransform)_tabs[i].Button.transform).anchoredPosition;
                }
            }

            int shown = 0;
            for (int i = 0; i < _tabs.Count; i++)
            {
                Tab tab = _tabs[i];
                bool active = i == _selectedIndex && !tab.Hidden;
                if (tab.Page != null) tab.Page.SetActive(active);
                if (tab.Button == null) continue;

                tab.Button.gameObject.SetActive(!tab.Hidden);
                if (tab.Hidden) continue;

                ((RectTransform)tab.Button.transform).anchoredPosition = _slots[shown++];

                var image = tab.Button.GetComponent<Image>();
                Sprite sprite = active ? _activeSprite : _inactiveSprite;
                if (image != null && sprite != null) image.sprite = sprite;
                tab.Button.LabelColour = active ? _activeColour : _inactiveColour;

                // The tab that is showing keeps its open bottom edge under the mouse.
                tab.Button.GetComponent<UiFocusable>().HoverEnabled = !active;
            }

            if (_screen == null) _screen = GetComponentInParent<UiScreen>(true);
            if (_screen != null) _screen.InvalidateNavigation();
        }
    }
}
