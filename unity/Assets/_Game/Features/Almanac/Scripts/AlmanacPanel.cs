using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.Almanac
{
    /// <summary>
    /// The Almanac button at the bottom left of the HUD and the thin scrolling window it opens,
    /// listing every tower and enemy in <see cref="AlmanacCatalogue"/> order. Behaves like the rest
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

        private bool _open;
        private bool _built;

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
                LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
                _scroll.verticalNormalizedPosition = 1f;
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

            TextMeshProUGUI header = MakeText(_content, title, title, _headerFontSize);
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

                LayoutElement size = iconObject.AddComponent<LayoutElement>();
                size.minHeight = _iconHeight;
                size.preferredHeight = _iconHeight;
            }

            string text = AlmanacText.EntryText(entry.DisplayName, entry.IsBoss, entry.StatsLine, entry.Description, entry.Personality);
            MakeText(row.transform, "Text", text, _fontSize);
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
