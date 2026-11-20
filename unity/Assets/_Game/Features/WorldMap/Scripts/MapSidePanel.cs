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

        public event Action ActionPressed;

        void Awake()
        {
            if (_actionButton != null) _actionButton.onClick.AddListener(() => ActionPressed?.Invoke());
        }

        public void ShowRegion(RegionData r, HexKind kind, int distanceToMoon, string actionLabel, bool actionEnabled, string note)
        {
            bool moon = kind == HexKind.Moon || r == null;
            Set(_title, moon ? WorldMapStrings.MoonName : r.DisplayName);
            Set(_enemies, moon ? "" : string.Format(WorldMapStrings.EnemiesFormat, r.EnemiesText));
            Set(_boss, moon || string.IsNullOrEmpty(r.BossName) ? "" : string.Format(WorldMapStrings.BossFormat, r.BossName));
            Set(_distance, string.Format(WorldMapStrings.DistanceFormat,
                distanceToMoon < 0 ? WorldMapStrings.UnknownDistance : distanceToMoon.ToString()));
            Set(_note, note ?? "");
            Set(_actionLabel, actionLabel);
            if (_actionButton != null) _actionButton.interactable = actionEnabled;
        }

        /// <summary>Shows a plain message with no action (for example the choose-a-start hint).</summary>
        public void ShowHint(string text)
        {
            Set(_title, text);
            Set(_enemies, "");
            Set(_boss, "");
            Set(_distance, "");
            Set(_note, "");
            Set(_actionLabel, "");
            if (_actionButton != null) _actionButton.interactable = false;
        }

        static void Set(TMP_Text t, string s)
        {
            if (t != null) t.text = s;
        }
    }
}
