using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>How far along one fight of the selected hex is.</summary>
    public enum FightRowState { Locked, Next, Won, Tried }

    /// <summary>One enemy or hazard picture in a fight row.</summary>
    public struct RowIcon
    {
        public Sprite Sprite;

        /// <summary>The fight's champion or boss: drawn on a gold plate.</summary>
        public bool Champion;
    }

    /// <summary>One row of the side panel's fight list.</summary>
    public struct FightRow
    {
        /// <summary>"3. Swarm".</summary>
        public string Title;

        /// <summary>Enemies to expect and the hazards in words, or the lesson's name. Shown when the row has no pictures.</summary>
        public string Detail;
        public FightRowState State;

        /// <summary>The enemies as pictures, in the order they first appear. Null or empty: <see cref="Detail"/> is shown.</summary>
        public List<RowIcon> Enemies;

        /// <summary>The hazards as pictures.</summary>
        public List<RowIcon> Hazards;
    }

    /// <summary>One bonus the colony has: its picture and its total ("+25").</summary>
    public struct ColonyChip
    {
        public Sprite Icon;
        public string Text;
    }

    /// <summary>Everything the side panel shows for one hex.</summary>
    public class HexPanelView
    {
        public string Title;
        public string RegionLine;
        public Sprite Emblem;
        public string Reward;
        public List<FightRow> Rows = new List<FightRow>();
        public string Note;
        public string Threads;
        public string ActionLabel;
        public bool ActionEnabled;
    }

    /// <summary>
    /// The info panel beside the board: the selected hex's reward, its six fights (seven with a siege)
    /// with what to expect in each, and one action button for the next fight. The next fight's row is
    /// the bright one. Everything fits the panel; nothing scrolls.
    /// </summary>
    public class MapSidePanel : MonoBehaviour
    {
        [SerializeField] TMP_Text _title;
        [SerializeField] TMP_Text _region;
        [SerializeField] Image _emblem;
        [SerializeField] TMP_Text _reward;

        [Header("Fight rows (seven: six wedges and the siege)")]
        [SerializeField] GameObject[] _rows = new GameObject[0];
        [SerializeField] Image[] _rowBacks = new Image[0];
        [SerializeField] TMP_Text[] _rowTitles = new TMP_Text[0];
        [SerializeField] TMP_Text[] _rowDetails = new TMP_Text[0];
        [SerializeField] TMP_Text[] _rowStates = new TMP_Text[0];

        [Tooltip("Enemy pictures, EnemySlots per row, row 1 first. Each is the picture; its parent is the plate behind it.")]
        [SerializeField] Image[] _rowEnemyIcons = new Image[0];
        [Tooltip("Hazard pictures, HazardSlots per row, row 1 first.")]
        [SerializeField] Image[] _rowHazardIcons = new Image[0];
        [Tooltip("\"+2\" after the last enemy picture when a row has more kinds than slots, one per row.")]
        [SerializeField] TMP_Text[] _rowMore = new TMP_Text[0];

        [SerializeField] TMP_Text _note;
        [SerializeField] TMP_Text _threads;
        [SerializeField] Button _actionButton;
        [SerializeField] TMP_Text _actionLabel;
        [SerializeField] TMP_Text _colony;
        [SerializeField] GameObject _colonyRow;
        [SerializeField] Image[] _colonyIcons = new Image[0];
        [SerializeField] TMP_Text[] _colonyTexts = new TMP_Text[0];
        [SerializeField] Button _secondaryButton;
        [SerializeField] TMP_Text _secondaryLabel;

        [Header("Row colours (the state is also written out, never colour alone)")]
        [SerializeField] Color _rowNext = new Color(0.93f, 0.95f, 0.93f, 1f);
        [SerializeField] Color _rowWon = new Color(0.13f, 0.27f, 0.15f, 0.95f);
        [SerializeField] Color _rowLocked = new Color(0f, 0f, 0f, 0.45f);
        [SerializeField] Color _textNormal = new Color(0.93f, 0.95f, 0.93f, 1f);
        [SerializeField] Color _textOnNext = new Color(0f, 0f, 0f, 1f);   // black on the light Next row (AX 11: 4.5:1 or better)
        [SerializeField] Color _textLocked = new Color(0.93f, 0.95f, 0.93f, 0.62f);
        [SerializeField] Color _plate = new Color(0f, 0f, 0f, 0.35f);
        [SerializeField] Color _championPlate = new Color(0.95f, 0.72f, 0.2f, 1f);

        public const int EnemySlots = 8;
        public const int HazardSlots = 2;

        public event Action ActionPressed;
        public event Action SecondaryPressed;

        const float DisabledLabelAlpha = 0.5f;
        const float LockedIconAlpha = 0.6f;

        /// <summary>The action button's rectangle, for the coach mark.</summary>
        public RectTransform ActionRect => _actionButton != null ? (RectTransform)_actionButton.transform : null;

        /// <summary>The action label as shown. For tests.</summary>
        public string ActionText => _actionLabel != null ? _actionLabel.text : "";

        public bool ActionShown => _actionButton != null && _actionButton.gameObject.activeSelf;

        public bool ActionEnabled => ActionShown && _actionButton.interactable;

        /// <summary>The action button itself, so the screen can give it keyboard focus.</summary>
        public Button ActionButton => _actionButton;

        // The note's own place (under the fight rows). A hint has no rows, so its note moves up under the title.
        Vector2 _notePosition;
        bool _notePlaced;

        void Awake()
        {
            if (_actionButton != null) _actionButton.onClick.AddListener(() => ActionPressed?.Invoke());
            if (_secondaryButton != null) _secondaryButton.onClick.AddListener(() => SecondaryPressed?.Invoke());
        }

        public void Show(HexPanelView view)
        {
            Set(_title, view.Title);
            Set(_region, view.RegionLine);
            Set(_reward, view.Reward);
            if (_emblem != null)
            {
                _emblem.sprite = view.Emblem;
                _emblem.enabled = view.Emblem != null;
            }

            for (int i = 0; i < _rows.Length; i++)
            {
                bool used = i < view.Rows.Count;
                if (_rows[i] != null) _rows[i].SetActive(used);
                if (!used) continue;
                ShowRow(i, view.Rows[i]);
            }

            PlaceNote(false);
            Set(_note, view.Note);
            Set(_threads, view.Threads);
            Set(_actionLabel, view.ActionLabel);
            SetAction(true, view.ActionEnabled);
        }

        void ShowRow(int i, FightRow row)
        {
            bool locked = row.State == FightRowState.Locked;
            bool next = row.State == FightRowState.Next || row.State == FightRowState.Tried;
            Color text = locked ? _textLocked : next ? _textOnNext : _textNormal;
            bool pictures = row.Enemies != null && row.Enemies.Count > 0;

            if (i < _rowTitles.Length) SetColoured(_rowTitles[i], row.Title, text);
            if (i < _rowStates.Length) SetColoured(_rowStates[i], StateText(row.State), text);
            if (i < _rowDetails.Length)
            {
                SetColoured(_rowDetails[i], pictures ? "" : row.Detail, text);
                if (_rowDetails[i] != null) _rowDetails[i].gameObject.SetActive(!pictures);
            }

            if (i < _rowBacks.Length && _rowBacks[i] != null)
            {
                _rowBacks[i].color = row.State == FightRowState.Won ? _rowWon : locked ? _rowLocked : _rowNext;
            }

            float alpha = locked ? LockedIconAlpha : 1f;
            int enemies = pictures ? row.Enemies.Count : 0;
            for (int slot = 0; slot < EnemySlots; slot++)
            {
                int index = i * EnemySlots + slot;
                if (index >= _rowEnemyIcons.Length) break;
                ShowIcon(_rowEnemyIcons[index], slot < enemies ? row.Enemies[slot] : default, slot < enemies, alpha);
            }

            if (i < _rowMore.Length && _rowMore[i] != null)
            {
                int extra = enemies - EnemySlots;
                _rowMore[i].gameObject.SetActive(extra > 0);
                if (extra > 0) SetColoured(_rowMore[i], "+" + extra, text);
            }

            int hazards = pictures && row.Hazards != null ? row.Hazards.Count : 0;
            for (int slot = 0; slot < HazardSlots; slot++)
            {
                int index = i * HazardSlots + slot;
                if (index >= _rowHazardIcons.Length) break;
                ShowIcon(_rowHazardIcons[index], slot < hazards ? row.Hazards[slot] : default, slot < hazards, alpha);
            }
        }

        // The picture sits on a plate (its parent): dark, or gold for the champion.
        void ShowIcon(Image icon, RowIcon data, bool shown, float alpha)
        {
            if (icon == null) return;
            Transform plate = icon.transform.parent;
            GameObject holder = plate != null && plate.GetComponent<Image>() != null && plate.gameObject != gameObject
                ? plate.gameObject : icon.gameObject;
            holder.SetActive(shown);
            if (!shown) return;
            icon.sprite = data.Sprite;
            icon.enabled = data.Sprite != null;
            icon.color = new Color(1f, 1f, 1f, alpha);
            if (holder != icon.gameObject)
            {
                Color back = data.Champion ? _championPlate : _plate;
                back.a *= alpha;
                holder.GetComponent<Image>().color = back;
            }
        }

        public static string StateText(FightRowState state)
        {
            switch (state)
            {
                case FightRowState.Won: return CampaignStrings.RowWon;
                case FightRowState.Next: return CampaignStrings.RowNext;
                case FightRowState.Tried: return CampaignStrings.RowTried;
                default: return CampaignStrings.RowLocked;
            }
        }

        /// <summary>The colony total line in words (null-safe: the scene wires it later).</summary>
        public void ShowColony(string line) => Set(_colony, line ?? "");

        /// <summary>The colony's bonuses as pictures with their totals. With none, the words line shows "no buffs yet".</summary>
        public void ShowColony(IReadOnlyList<ColonyChip> chips, string emptyLine)
        {
            int count = chips != null ? chips.Count : 0;
            if (_colonyRow != null) _colonyRow.SetActive(count > 0);
            Set(_colony, count > 0 && _colonyRow != null ? WorldMapStrings.ColonyHeading : emptyLine ?? "");
            for (int i = 0; i < _colonyIcons.Length; i++)
            {
                bool used = i < count;
                if (_colonyIcons[i] != null)
                {
                    _colonyIcons[i].gameObject.SetActive(used);
                    if (used) _colonyIcons[i].sprite = chips[i].Icon;
                }

                if (i < _colonyTexts.Length && _colonyTexts[i] != null)
                {
                    _colonyTexts[i].gameObject.SetActive(used);
                    if (used) _colonyTexts[i].text = chips[i].Text;
                }
            }
        }

        /// <summary>Shows or hides the second button (for example "Change start"). It takes the colony line's place.</summary>
        public void ShowSecondary(string label, bool visible)
        {
            Set(_secondaryLabel, label ?? "");
            if (_secondaryButton != null) _secondaryButton.gameObject.SetActive(visible);
            if (_colony != null) _colony.gameObject.SetActive(!visible);
            if (_colonyRow != null && visible) _colonyRow.SetActive(false);
        }

        /// <summary>Shows a plain message with no hex and no action (for example the choose-a-start hint).</summary>
        public void ShowHint(string text, string threads = "", string note = "")
        {
            Set(_title, text);
            Set(_region, "");
            Set(_reward, "");
            if (_emblem != null) _emblem.enabled = false;
            foreach (GameObject row in _rows)
                if (row != null) row.SetActive(false);
            PlaceNote(!string.IsNullOrEmpty(note));
            Set(_note, note);
            Set(_threads, threads);
            Set(_actionLabel, "");
            SetAction(false, false);
        }

        void PlaceNote(bool underTitle)
        {
            if (_note == null) return;
            RectTransform rect = _note.rectTransform;
            if (!_notePlaced)
            {
                _notePosition = rect.anchoredPosition;
                _notePlaced = true;
            }

            Vector2 at = _notePosition;
            if (underTitle && _rows.Length > 0 && _rows[0] != null)
            {
                at.y = ((RectTransform)_rows[0].transform).anchoredPosition.y;
            }

            rect.anchoredPosition = at;
        }

        // A disabled action reads as disabled: the button's own disabled look, and the label at half alpha.
        // With no hex to act on, the button is hidden and only the hint shows.
        void SetAction(bool shown, bool enabled)
        {
            if (_actionButton != null)
            {
                _actionButton.gameObject.SetActive(shown);
                _actionButton.interactable = enabled;
            }
            // Alpha only: the label's colour may be the kit's.
            if (_actionLabel != null) _actionLabel.alpha = enabled ? 1f : DisabledLabelAlpha;
        }

        static void SetColoured(TMP_Text t, string s, Color colour)
        {
            if (t == null) return;
            t.text = s ?? "";
            t.color = colour;
        }

        static void Set(TMP_Text t, string s)
        {
            if (t != null) t.text = s ?? "";
        }
    }
}
