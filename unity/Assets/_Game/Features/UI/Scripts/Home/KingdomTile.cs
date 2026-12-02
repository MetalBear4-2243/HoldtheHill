using System;
using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// One kingdom on the kingdom page: its crest and name, or, while locked, a dark silhouette of the
    /// crest with a padlock and the word "Locked" (shape and words, not only colour). Clicking it
    /// shows the kingdom in the page's detail panel, locked or not.
    /// </summary>
    public class KingdomTile : MonoBehaviour
    {
        // The crest multiplies by this while locked, so only its outline shows.
        private static readonly Color SilhouetteTint = new Color(0f, 0f, 0f, 0.85f);
        private static readonly Color LockedNameColor = new Color(0.62f, 0.62f, 0.66f);

        [SerializeField] private KingdomData _kingdom;
        [SerializeField] private Button _button;
        [SerializeField] private Image _crest;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private GameObject _lock;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private GameObject _newTag;

        [Tooltip("Shown around the tile while the detail panel shows this kingdom.")]
        [SerializeField] private GameObject _selectedFrame;

        [Tooltip("Shown while this is the player's chosen kingdom.")]
        [SerializeField] private GameObject _chosenMark;

        /// <summary>Raised when the tile is clicked, with its kingdom.</summary>
        public event Action<KingdomData> Clicked;

        public KingdomData Kingdom => _kingdom;

        private void OnEnable()
        {
            _button.onClick.AddListener(HandleClick);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(HandleClick);
        }

        /// <summary>Redraws the tile for the save's state.</summary>
        public void Show(bool unlocked, bool isNew, bool selected, bool chosen)
        {
            if (_kingdom == null)
            {
                return;
            }

            _crest.sprite = _kingdom.Crest;
            _crest.color = unlocked ? Color.white : SilhouetteTint;
            _name.text = _kingdom.DisplayName;
            _name.color = unlocked ? Color.white : LockedNameColor;
            _lock.SetActive(!unlocked);
            _status.gameObject.SetActive(!unlocked || chosen);
            _status.text = !unlocked ? UiStrings.Locked : UiStrings.Chosen;
            _newTag.SetActive(unlocked && isNew);
            _selectedFrame.SetActive(selected);
            _chosenMark.SetActive(chosen);
        }

        private void HandleClick()
        {
            Clicked?.Invoke(_kingdom);
        }
    }
}
