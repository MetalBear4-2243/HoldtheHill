using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>The info panel beside the board: region details and one action button.</summary>
    public class MapSidePanel : MonoBehaviour
    {
        [SerializeField] TMP_Text _title;
        [SerializeField] TMP_Text _enemies;
        [SerializeField] TMP_Text _boss;
        [SerializeField] TMP_Text _distance;
        [SerializeField] TMP_Text _note;
        [SerializeField] Button _actionButton;
        [SerializeField] TMP_Text _actionLabel;
        [SerializeField] TMP_Text _buff;
        [SerializeField] TMP_Text _colony;
        [SerializeField] Button _secondaryButton;
        [SerializeField] TMP_Text _secondaryLabel;

        public event Action ActionPressed;
        public event Action SecondaryPressed;

        const float DisabledLabelAlpha = 0.5f;
        Color _labelColour = Color.black;

        void Awake()
        {
            if (_actionButton != null) _actionButton.onClick.AddListener(() => ActionPressed?.Invoke());
            if (_secondaryButton != null) _secondaryButton.onClick.AddListener(() => SecondaryPressed?.Invoke());
            if (_actionLabel != null) _labelColour = _actionLabel.color;
        }

        public void ShowRegion(RegionData r, HexKind kind, int distanceToMoon, string actionLabel, bool actionEnabled, string note, string buffLine = "")
        {
            bool moon = kind == HexKind.Moon || r == null;
            Set(_title, moon ? WorldMapStrings.MoonName : r.DisplayName);
            Set(_enemies, moon ? "" : string.Format(WorldMapStrings.EnemiesFormat, r.EnemiesText));
            Set(_boss, moon || string.IsNullOrEmpty(r.BossName) ? "" : string.Format(WorldMapStrings.BossFormat, r.BossName));
            Set(_distance, string.Format(WorldMapStrings.DistanceFormat,
                distanceToMoon < 0 ? WorldMapStrings.UnknownDistance : distanceToMoon.ToString()));
            Set(_note, note ?? "");
            Set(_buff, moon ? "" : buffLine ?? "");
            Set(_actionLabel, actionLabel);
            SetAction(true, actionEnabled);
        }

        /// <summary>The colony total line (null-safe: the scene wires it later).</summary>
        public void ShowColony(string line) => Set(_colony, line ?? "");

        /// <summary>Shows or hides the second button (for example "Change start").</summary>
        public void ShowSecondary(string label, bool visible)
        {
            Set(_secondaryLabel, label ?? "");
            if (_secondaryButton != null) _secondaryButton.gameObject.SetActive(visible);
        }

        /// <summary>Shows a plain message with no action (for example the choose-a-start hint).</summary>
        public void ShowHint(string text)
        {
            Set(_title, text);
            Set(_enemies, "");
            Set(_boss, "");
            Set(_distance, "");
            Set(_note, "");
            Set(_buff, "");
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

        static void Set(TMP_Text t, string s)
        {
            if (t != null) t.text = s;
        }
    }
}
