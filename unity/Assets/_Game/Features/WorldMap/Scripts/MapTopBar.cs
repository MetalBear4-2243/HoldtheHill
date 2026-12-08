using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// The World Map's top bar: the amber the player holds, the threads cut so far, and the chosen
    /// kingdom's crest and name (hidden while no kingdom is chosen). The buttons on the bar belong to
    /// the <see cref="WorldMapScreen"/>.
    /// </summary>
    public class MapTopBar : MonoBehaviour
    {
        [SerializeField] TMP_Text _amber;
        [SerializeField] TMP_Text _threads;
        [SerializeField] KingdomRoster _roster;
        [SerializeField] GameObject _badge;
        [SerializeField] Image _crest;
        [SerializeField] TMP_Text _kingdom;

        /// <summary>The amber counter's rectangle, for the coach mark.</summary>
        public RectTransform AmberRect => _amber != null ? _amber.rectTransform : null;

        public string AmberText => _amber != null ? _amber.text : "";

        public string ThreadsText => _threads != null ? _threads.text : "";

        public void Show(int amber, string threads, string kingdomId)
        {
            if (_amber != null) _amber.text = string.Format(WorldMapStrings.AmberFormat, amber);
            if (_threads != null) _threads.text = threads ?? "";

            KingdomData kingdom = !string.IsNullOrEmpty(kingdomId) && _roster != null ? _roster.Find(kingdomId) : null;
            if (_badge != null) _badge.SetActive(kingdom != null);
            if (kingdom == null) return;
            if (_crest != null) _crest.sprite = kingdom.CrestSmall != null ? kingdom.CrestSmall : kingdom.Crest;
            if (_kingdom != null) _kingdom.text = kingdom.DisplayName;
        }
    }
}
