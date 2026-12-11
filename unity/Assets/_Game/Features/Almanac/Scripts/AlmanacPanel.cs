using System.Collections.Generic;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.Almanac
{
    /// <summary>
    /// The Almanac button at the bottom left of the HUD and the window it opens, listing every tower and
    /// enemy in <see cref="AlmanacCatalogue"/> order, a page at a time (Back / Next under the list; the HUD
    /// never scrolls). The pages are worked out from the rows' heights each time the window opens. Behaves like the rest
    /// of the HUD: shown only while a run is played, hidden while paused or once the run is over.
    /// Opening it does not pause the game. The rows are made from the catalogue when the panel
    /// first comes on, so an entry's text is changed in its asset, not in the scene.
    /// Sits on the Almanac object under the HUD, above the button and window it toggles.
    /// </summary>
    [DisallowMultipleComponent]
    public class AlmanacPanel : LevelRunListener
    {
        [SerializeField] private AlmanacCatalogue _catalogue;

        [Tooltip("Opens and closes the window.")]
        [SerializeField] private Button _button;

        [Tooltip("The scrolling window. Inactive when the game starts.")]
        [SerializeField] private GameObject _window;

        [SerializeField] private ScrollRect _scroll;

        [Tooltip("The scroll content the rows are made under.")]
        [SerializeField] private RectTransform _content;

        [Header("Look")]
        [SerializeField] private Color _rowColor = new Color(1f, 1f, 1f, 0.07f);
        [SerializeField] private Color _headerColor = new Color(1f, 0.84f, 0.4f, 1f);
        [SerializeField] private float _headerFontSize = 26f;
        [SerializeField] private float _fontSize = 18f;
        [SerializeField] private float _iconHeight = 72f;

        // 25 keeps the 85% stats line at 21 px at 1080p, the floor for any text (AX 5), whatever the scene holds.
        private const float MinFontSize = 25f;
        private const float MinHeaderFontSize = 30f;
        private const float PageBarHeight = 60f;
        private const float PortraitHeight = 96f;
        private const float PageBarGap = 8f;
        private static readonly Color PageButtonColor = new Color(0.36f, 0.4f, 0.36f, 1f);

        private bool _open;
        private bool _built;

        private readonly List<int> _pageStarts = new List<int>();
        private int _page;
        private RectTransform _viewport;
        private Button _previous;
        private Button _next;
        private TMP_Text _pageLabel;

        protected override void OnEnable()
        {
            BuildRowsOnce();
            _button.onClick.AddListener(Toggle);
            _open = false;
            SetShown(false);
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _button.onClick.RemoveListener(Toggle);
        }

        protected override void Bind(LevelRun run)
        {
            run.Clock.Changed += Refresh;
            run.Finished += HandleFinished;
            _open = false;
            Refresh();
        }

        protected override void Unbind(LevelRun run)
        {
            run.Clock.Changed -= Refresh;
            run.Finished -= HandleFinished;
            _open = false;
            SetShown(false);
        }

        private void HandleFinished(RunOutcome outcome)
        {
            Refresh();
        }

        private void Refresh()
        {
            SetShown(Run != null && AlmanacText.Shows(Run.Outcome, Run.Clock.Paused));
        }

        private void SetShown(bool shown)
        {
            _button.gameObject.SetActive(shown);
            _window.SetActive(shown && _open);
        }

        private void Toggle()
        {
            _open = !_open;
            Refresh();

            if (_open && _window.activeSelf)
            {
                ShowPage(_page);
            }

            // Let go of the button, so Space and Enter keep their run meanings instead of toggling the almanac.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void BuildRowsOnce()
        {
            if (_built || _content == null)
            {
                return;
            }

            _built = true;
            if (_catalogue == null)
            {
                Debug.LogWarning("AlmanacPanel has no catalogue; run Build Almanac.", this);
                return;
            }

            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                Destroy(_content.GetChild(i).gameObject);
            }

            AddSection(AlmanacText.TowersHeader, AlmanacCategory.Tower);
            AddSection(AlmanacText.EnemiesHeader, AlmanacCategory.Enemy);
            AddSection(AlmanacText.HazardsHeader, AlmanacCategory.Hazard);
            AddSection(AlmanacText.PowerUpsHeader, AlmanacCategory.PowerUp);
            MakePageBar();
        }

        // ---- Pages ----------------------------------------------------------------------------

        // The scroll view stays as built, held still: the scroll bar goes, its strip and a bar for Back / Next
        // are taken from the list's room.
        private void MakePageBar()
        {
            _viewport = _content.parent as RectTransform;
            if (_scroll != null)
            {
                _scroll.enabled = false;
                if (_scroll.verticalScrollbar != null)
                {
                    _scroll.verticalScrollbar.gameObject.SetActive(false);
                }
            }

            if (_viewport != null)
            {
                _viewport.offsetMin = new Vector2(_viewport.offsetMin.x, _viewport.offsetMin.y + PageBarHeight + PageBarGap);
                _viewport.offsetMax = new Vector2(-_viewport.offsetMin.x, _viewport.offsetMax.y);
            }
            _content.anchoredPosition = Vector2.zero;

            var bar = new GameObject("Page Bar", typeof(RectTransform));
            bar.layer = gameObject.layer;
            var barRect = (RectTransform)bar.transform;
            barRect.SetParent(_window.transform, worldPositionStays: false);
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.offsetMin = new Vector2(PageBarGap, PageBarGap);
            barRect.offsetMax = new Vector2(-PageBarGap, PageBarGap + PageBarHeight);

            _previous = MakePageButton(barRect, "Previous Page", AlmanacText.PreviousPage, 0f);
            _next = MakePageButton(barRect, "Next Page", AlmanacText.NextPage, 1f);
            _previous.onClick.AddListener(() => StepPage(-1));
            _next.onClick.AddListener(() => StepPage(1));

            _pageLabel = MakeText(barRect, "Page", string.Empty, MinFontSize);
            _pageLabel.alignment = TextAlignmentOptions.Center;
            _pageLabel.textWrappingMode = TextWrappingModes.NoWrap;
            var labelRect = _pageLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(180f, 0f);
            labelRect.offsetMax = new Vector2(-180f, 0f);
        }

        // A flat plate (never Unity's default button), lighter under the pointer, pinned to one end of the bar.
        private Button MakePageButton(RectTransform bar, string objectName, string label, float side)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.layer = gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(bar, worldPositionStays: false);
            rect.anchorMin = new Vector2(side, 0f);
            rect.anchorMax = new Vector2(side, 1f);
            rect.pivot = new Vector2(side, 0.5f);
            rect.sizeDelta = new Vector2(170f, 0f);
            rect.anchoredPosition = Vector2.zero;

            Image plate = go.AddComponent<Image>();
            plate.color = PageButtonColor;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = plate;
            ColorBlock colours = button.colors;
            colours.normalColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colours.highlightedColor = Color.white;
            colours.selectedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colours.pressedColor = new Color(0.55f, 0.55f, 0.55f, 1f);
            colours.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.4f);
            colours.colorMultiplier = 1f;
            button.colors = colours;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            TextMeshProUGUI text = MakeText(rect, "Text", label, MinFontSize);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        private void StepPage(int step)
        {
            ShowPage(_page + step);

            // Let go of the button, so Space and Enter keep their run meanings.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        /// <summary>The number of pages, as last worked out (when the window opened).</summary>
        public int PageCount => _pageStarts.Count;

        /// <summary>The page shown, from 0.</summary>
        public int Page => _page;

        // Packs the rows into pages that fit the list's height (AlmanacPages).
        private void Paginate()
        {
            _pageStarts.Clear();
            int count = _content.childCount;
            if (count == 0 || _viewport == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                _content.GetChild(i).gameObject.SetActive(true);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);

            var layout = _content.GetComponent<VerticalLayoutGroup>();
            var heights = new List<float>(count);
            var headings = new List<bool>(count);
            for (int i = 0; i < count; i++)
            {
                Transform child = _content.GetChild(i);
                heights.Add(((RectTransform)child).rect.height);
                headings.Add(child.GetComponent<Image>() == null);   // a heading is a bare text; a row has a plate
            }

            float spacing = layout != null ? layout.spacing : 0f;
            float room = _viewport.rect.height - (layout != null ? layout.padding.vertical : 0);
            _pageStarts.AddRange(AlmanacPages.Starts(heights, headings, spacing, room));
        }

        // Shows one page (clamped) and sets Back / Next and the page line. Works the pages out again first, so
        // a new window size or UI size is always right.
        private void ShowPage(int page)
        {
            if (_content == null)
            {
                return;
            }

            Paginate();
            if (_pageStarts.Count == 0)
            {
                return;
            }

            _page = Mathf.Clamp(page, 0, _pageStarts.Count - 1);
            int start = _pageStarts[_page];
            int end = _page + 1 < _pageStarts.Count ? _pageStarts[_page + 1] : _content.childCount;
            for (int i = 0; i < _content.childCount; i++)
            {
                _content.GetChild(i).gameObject.SetActive(i >= start && i < end);
            }
            _content.anchoredPosition = Vector2.zero;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);

            if (_previous != null)
            {
                _previous.interactable = _page > 0;
                _next.interactable = _page < _pageStarts.Count - 1;
                _pageLabel.text = string.Format(AlmanacText.PageFormat, _page + 1, _pageStarts.Count);
            }
        }

        private void AddSection(string title, AlmanacCategory category)
        {
            // A section with nothing in it (no hazard or power-up entries built yet) shows no header.
            bool any = false;
            foreach (AlmanacEntry entry in _catalogue.Entries)
            {
                any |= entry != null && entry.Category == category;
            }

            if (!any)
            {
                return;
            }

            TextMeshProUGUI header = MakeText(_content, title, title, Mathf.Max(_headerFontSize, MinHeaderFontSize));
            header.fontStyle = FontStyles.Bold;
            header.color = _headerColor;

            foreach (AlmanacEntry entry in _catalogue.Entries)
            {
                if (entry != null && entry.Category == category)
                {
                    AddRow(entry);
                }
            }
        }

        private void AddRow(AlmanacEntry entry)
        {
            var row = new GameObject(entry.DisplayName, typeof(RectTransform));
            row.layer = gameObject.layer;
            row.transform.SetParent(_content, worldPositionStays: false);

            Image back = row.AddComponent<Image>();
            back.color = _rowColor;

            VerticalLayoutGroup layout = row.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 10);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Sprite sprite = entry.Icon;
            if (sprite != null)
            {
                var iconObject = new GameObject("Icon", typeof(RectTransform));
                iconObject.layer = row.layer;
                iconObject.transform.SetParent(row.transform, worldPositionStays: false);

                Image icon = iconObject.AddComponent<Image>();
                icon.sprite = sprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                // A framed portrait (96 px) shows at 1x, never shrunk to the body-sprite height.
                float height = Mathf.Max(_iconHeight, Mathf.Min(sprite.rect.height, PortraitHeight));
                LayoutElement size = iconObject.AddComponent<LayoutElement>();
                size.minHeight = height;
                size.preferredHeight = height;
            }

            string text = AlmanacText.EntryText(entry.DisplayName, entry.IsBoss, entry.StatsLine, entry.Description, entry.Personality);
            MakeText(row.transform, "Text", text, Mathf.Max(_fontSize, MinFontSize));
        }

        private TextMeshProUGUI MakeText(Transform parent, string objectName, string content, float size)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(parent, worldPositionStays: false);

            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.TopLeft;
            // Wrap inside the row: text made from code does not get the wrapping a menu-made one does.
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
