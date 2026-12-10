using System;
using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The kingdom page on the home screen. Every playable kingdom has a tile in the top row (all three are
    /// open from the end of Boot Camp); the detail panel shows the clicked one: its wordmark, crest and trait
    /// line with Choose. Under them the <see cref="LockedKingdomShelf"/> shows the kingdoms that are not in
    /// this build as small locked icons with a "coming soon" box. Opens after the tutorial phase
    /// (see <see cref="ColonyGrowth"/>); <see cref="HomeScreen"/> shows and hides it.
    /// </summary>
    public class KingdomSelectPage : MonoBehaviour
    {
        [SerializeField] private List<KingdomTile> _tiles = new List<KingdomTile>();

        [Header("Detail panel")]
        [SerializeField] private Image _wordmark;
        [SerializeField] private Image _crest;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _trait;
        [SerializeField] private GameObject _lock;
        [SerializeField] private Button _choose;
        [SerializeField] private TMP_Text _chooseLabel;
        [SerializeField] private Button _back;

        [Header("Amber")]
        [Tooltip("Optional: a small amber counter that opens Amber Sky.")]
        [SerializeField] private Button _amberButton;
        [SerializeField] private TMP_Text _amberLabel;
        [Tooltip("Dresses the detail panel in the selected kingdom's UI kit (the plain kit while it is locked).")]
        [SerializeField] private KitScope _detailKit;

        [SerializeField] private KingdomRoster _roster;

        [Header("Rows")]
        [Tooltip("The lower heading: shown while a kingdom waits in the lower row or the coming-soon shelf has icons.")]
        [SerializeField] private GameObject _lockedHeading;
        [Tooltip("The coming-soon icons under the playable kingdoms. Optional.")]
        [SerializeField] private LockedKingdomShelf _shelf;
        [Tooltip("Where the two rows of tiles sit: the centre x, the open row's y, the locked row's y, and the step between tiles.")]
        [SerializeField] private float _rowCentreX = -330f;
        [SerializeField] private float _openRowY = 205f;
        [SerializeField] private float _lockedRowY = -95f;
        [SerializeField] private float _tileStep = 236f;

        private static readonly Color SilhouetteTint = new Color(0f, 0f, 0f, 0.85f);

        private KingdomData _selected;

        /// <summary>The player chose a kingdom, with its id.</summary>
        public event Action<string> Chosen;

        /// <summary>The player pressed Back.</summary>
        public event Action BackPressed;

        /// <summary>The player pressed the amber counter (opens Amber Sky).</summary>
        public event Action AmberPressed;

        private void OnEnable()
        {
            foreach (KingdomTile tile in _tiles)
            {
                tile.Clicked += Select;
            }

            _choose.onClick.AddListener(ChooseSelected);
            _back.onClick.AddListener(HandleBack);
            if (_amberButton != null)
            {
                _amberButton.onClick.AddListener(HandleAmber);
            }

            if (_amberLabel != null)
            {
                _amberLabel.text = string.Format(UiStrings.AmberCountFormat, SaveStore.Data != null ? SaveStore.Data.amber : 0);
            }

            ColonyGrowth.Refresh();
            KingdomData start = FindTile(ColonyGrowth.Chosen)?.Kingdom ?? FirstUnlocked();
            Select(start);
        }

        private void OnDisable()
        {
            foreach (KingdomTile tile in _tiles)
            {
                tile.Clicked -= Select;
            }

            _choose.onClick.RemoveListener(ChooseSelected);
            _back.onClick.RemoveListener(HandleBack);
            if (_amberButton != null)
            {
                _amberButton.onClick.RemoveListener(HandleAmber);
            }

            // The "New" tags have been seen once the page closes.
            ColonyGrowth.MarkAllSeen();
        }

        private void Select(KingdomData kingdom)
        {
            _selected = kingdom;
            Redraw();

            if (EventSystem.current != null && _choose.interactable)
            {
                EventSystem.current.SetSelectedGameObject(_choose.gameObject);
            }
        }

        /// <summary>The x of tile number <paramref name="index"/> in a row of <paramref name="count"/>, centred on <paramref name="centre"/>.</summary>
        public static float SlotX(int index, int count, float centre, float step)
        {
            return centre + (index - (count - 1) / 2f) * step;
        }

        /// <summary>
        /// Puts every open kingdom's tile in the "Ready to lead" row and every locked one in the lower row, in
        /// the roster's order. The lower heading hides when nothing is locked and the coming-soon shelf is empty.
        /// </summary>
        public void Arrange()
        {
            int open = 0;
            int locked = 0;
            foreach (KingdomTile tile in _tiles)
            {
                if (tile == null || tile.Kingdom == null) continue;
                if (ColonyGrowth.IsUnlocked(tile.Kingdom.Id)) open++; else locked++;
            }

            int openAt = 0;
            int lockedAt = 0;
            foreach (KingdomTile tile in _tiles)
            {
                if (tile == null || tile.Kingdom == null) continue;
                bool isOpen = ColonyGrowth.IsUnlocked(tile.Kingdom.Id);
                var rect = (RectTransform)tile.transform;
                rect.anchoredPosition = isOpen
                    ? new Vector2(SlotX(openAt++, open, _rowCentreX, _tileStep), _openRowY)
                    : new Vector2(SlotX(lockedAt++, locked, _rowCentreX, _tileStep), _lockedRowY);
            }

            if (_lockedHeading != null)
            {
                bool shelf = _shelf != null && _shelf.Data != null && _shelf.Data.Kingdoms.Count > 0;
                _lockedHeading.SetActive(locked > 0 || shelf);
            }
        }

        private void Redraw()
        {
            Arrange();
            string chosen = ColonyGrowth.Chosen;
            foreach (KingdomTile tile in _tiles)
            {
                if (tile.Kingdom == null)
                {
                    continue;
                }

                string id = tile.Kingdom.Id;
                tile.Show(ColonyGrowth.IsUnlocked(id), ColonyGrowth.IsNew(id), tile.Kingdom == _selected, id == chosen);
            }

            if (_selected == null)
            {
                return;
            }

            bool unlocked = ColonyGrowth.IsUnlocked(_selected.Id);
            bool isChosen = _selected.Id == chosen;
            _wordmark.sprite = _selected.Wordmark;
            _wordmark.gameObject.SetActive(unlocked && _selected.Wordmark != null);
            _crest.sprite = _selected.Crest;
            _crest.color = unlocked ? Color.white : SilhouetteTint;
            _name.text = _selected.DisplayName;
            _trait.text = unlocked ? _selected.Trait : UiStrings.LockedHint;
            _lock.SetActive(!unlocked);
            _choose.interactable = unlocked;
            _chooseLabel.text = !unlocked ? UiStrings.Locked : isChosen ? UiStrings.Chosen : UiStrings.Choose;

            // A preview of the battle UI the kingdom brings; a locked one keeps its look a surprise.
            if (_detailKit != null)
            {
                _detailKit.Show(unlocked ? _selected.UiKit : _roster != null ? _roster.PlainKit : null);
            }
        }

        private void ChooseSelected()
        {
            if (_selected == null || !ColonyGrowth.Choose(_selected.Id))
            {
                return;
            }

            Redraw();
            Chosen?.Invoke(_selected.Id);
        }

        private void HandleBack()
        {
            BackPressed?.Invoke();
        }

        private void HandleAmber()
        {
            AmberPressed?.Invoke();
        }

        private KingdomTile FindTile(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            foreach (KingdomTile tile in _tiles)
            {
                if (tile.Kingdom != null && tile.Kingdom.Id == id)
                {
                    return tile;
                }
            }

            return null;
        }

        private KingdomData FirstUnlocked()
        {
            foreach (KingdomTile tile in _tiles)
            {
                if (tile.Kingdom != null && ColonyGrowth.IsUnlocked(tile.Kingdom.Id))
                {
                    return tile.Kingdom;
                }
            }

            return _tiles.Count > 0 ? _tiles[0].Kingdom : null;
        }
    }
}
