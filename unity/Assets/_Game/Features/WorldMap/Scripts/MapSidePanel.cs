using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>How far along one fight of the selected hex is.</summary>
    public enum FightRowState { Locked, Next, Won, Tried }

    /// <summary>One row of the side panel's fight list.</summary>
    public struct FightRow
    {
        /// <summary>"3. Swarm".</summary>
        public string Title;

        /// <summary>Enemies to expect and the hazards, or the lesson's name.</summary>
        public string Detail;
        public FightRowState State;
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
    /// with what to expect in each, and one action button for the next fight. Everything fits the
    /// panel; nothing scrolls.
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

        [SerializeField] TMP_Text _note;
        [SerializeField] TMP_Text _threads;
        [SerializeField] Button _actionButton;
        [SerializeField] TMP_Text _actionLabel;
        [SerializeField] TMP_Text _colony;
        [SerializeField] Button _secondaryButton;
        [SerializeField] TMP_Text _secondaryLabel;

        [Header("Row colours (the state is also written out, never colour alone)")]
        [SerializeField] Color _rowNext = new Color(1f, 1f, 1f, 0.16f);
        [SerializeField] Color _rowWon = new Color(1f, 0.85f, 0.29f, 0.10f);
        [SerializeField] Color _rowLocked = new Color(0f, 0f, 0f, 0.18f);
        [SerializeField] Color _textNormal = Color.white;
        [SerializeField] Color _textLocked = new Color(1f, 1f, 1f, 0.55f);

        public event Action ActionPressed;
        public event Action SecondaryPressed;

        const float DisabledLabelAlpha = 0.5f;
        Color _labelColour = Color.black;

        /// <summary>The action button's rectangle, for the coach mark.</summary>
        public RectTransform ActionRect => _actionButton != null ? (RectTransform)_actionButton.transform : null;

        /// <summary>The action label as shown. For tests.</summary>
        public string ActionText => _actionLabel != null ? _actionLabel.text : "";

        public bool ActionShown => _actionButton != null && _actionButton.gameObject.activeSelf;

        public bool ActionEnabled => ActionShown && _actionButton.interactable;

        void Awake()
        {
            if (_actionButton != null) _actionButton.onClick.AddListener(() => ActionPressed?.Invoke());
            if (_secondaryButton != null) _secondaryButton.onClick.AddListener(() => SecondaryPressed?.Invoke());
            if (_actionLabel != null) _labelColour = _actionLabel.color;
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

                FightRow row = view.Rows[i];
                bool locked = row.State == FightRowState.Locked;
                if (i < _rowTitles.Length) SetColoured(_rowTitles[i], row.Title, locked);
                if (i < _rowDetails.Length) SetColoured(_rowDetails[i], row.Detail, locked);
                if (i < _rowStates.Length) SetColoured(_rowStates[i], StateText(row.State), locked);
                if (i < _rowBacks.Length && _rowBacks[i] != null)
                {
                    _rowBacks[i].color = row.State == FightRowState.Won ? _rowWon
                        : locked ? _rowLocked : _rowNext;
                }
            }

            Set(_note, view.Note);
            Set(_threads, view.Threads);
            Set(_actionLabel, view.ActionLabel);
            SetAction(true, view.ActionEnabled);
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

        /// <summary>The colony total line (null-safe: the scene wires it later).</summary>
        public void ShowColony(string line) => Set(_colony, line ?? "");

        /// <summary>Shows or hides the second button (for example "Change start").</summary>
        public void ShowSecondary(string label, bool visible)
        {
            Set(_secondaryLabel, label ?? "");
            if (_secondaryButton != null) _secondaryButton.gameObject.SetActive(visible);
        }

        /// <summary>Shows a plain message with no hex and no action (for example the choose-a-start hint).</summary>
        public void ShowHint(string text, string threads = "")
        {
            Set(_title, text);
            Set(_region, "");
            Set(_reward, "");
            if (_emblem != null) _emblem.enabled = false;
            foreach (GameObject row in _rows)
                if (row != null) row.SetActive(false);
            Set(_note, "");
            Set(_threads, threads);
            Set(_actionLabel, "");
            SetAction(false, false);
        }

        // A disabled action reads as disabled: the button's own disabled tint, and the label at half alpha.
        // With no hex to act on, the button is hidden and only the hint shows.
        void SetAction(bool shown, bool enabled)
        {
            if (_actionButton != null)
            {
                _actionButton.gameObject.SetActive(shown);
                _actionButton.interactable = enabled;
            }
            if (_actionLabel != null)
            {
                Color c = _labelColour;
                if (!enabled) c.a *= DisabledLabelAlpha;
                _actionLabel.color = c;
            }
        }

        void SetColoured(TMP_Text t, string s, bool locked)
        {
            if (t == null) return;
            t.text = s ?? "";
            t.color = locked ? _textLocked : _textNormal;
        }

        static void Set(TMP_Text t, string s)
        {
            if (t != null) t.text = s ?? "";
        }
    }
}
