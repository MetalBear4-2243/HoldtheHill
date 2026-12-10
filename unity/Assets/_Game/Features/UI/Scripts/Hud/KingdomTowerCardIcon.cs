using HoldTheHill.Features.Kingdoms;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Shows the chosen kingdom's 64 px picture of the tower (the first idle frame) on Adam's shop card
    /// (<see cref="TowerCardUI"/>), so the card matches the tower on the map, and gives the hover box the
    /// kingdom's name for the tower with its own after it (12-06, 12-08). With no kingdom chosen the card shows the plain set's picture
    /// and the tower's own name.
    /// Sits on the card prefab beside TowerCardUI (set up by Build Tower Art).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TowerCardUI))]
    public class KingdomTowerCardIcon : MonoBehaviour
    {
        [Tooltip("Every kingdom's data, to find the chosen kingdom's art.")]
        [SerializeField] private KingdomRoster _roster;

        private TowerCardUI _card;
        private Image _crest;

        private void Awake()
        {
            _card = GetComponent<TowerCardUI>();
        }

        private void OnEnable()
        {
            ColonyGrowth.KingdomChosen += HandleKingdomChosen;
            KingdomTowerLook.LookChanged += Refresh;
        }

        private void OnDisable()
        {
            ColonyGrowth.KingdomChosen -= HandleKingdomChosen;
            KingdomTowerLook.LookChanged -= Refresh;
        }

        // After the shop's SetupCard, which runs as the card is made.
        private void Start()
        {
            Refresh();
        }

        private void HandleKingdomChosen(string id)
        {
            Refresh();
        }

        /// <summary>Shows the chosen kingdom's picture, or the tower's own icon.</summary>
        public void Refresh()
        {
            if (_card == null || _card.iconDisplay == null || _card.towerData == null)
            {
                return;
            }

            KingdomTowerArt.Entry entry = KingdomTowerLook.ForChosen(_roster, _card.towerData);
            Image icon = _card.iconDisplay;
            icon.sprite = entry != null && entry.Card != null ? entry.Card : _card.towerData.towerIcon;
            _card.SetShownName(KingdomTowerLook.CardNameFor(entry, _card.towerData));
            ShowCrest(KingdomTowerLook.TeaserOn ? KingdomTowerLook.OwnerOf(_roster, _card.towerData) : null);
        }

        // Boot Camp's teaser towers come from three kingdoms: each card carries its kingdom's small crest.
        private void ShowCrest(KingdomData owner)
        {
            Sprite crest = owner != null ? (owner.CrestSmall != null ? owner.CrestSmall : owner.Crest) : null;
            if (crest == null)
            {
                if (_crest != null)
                {
                    _crest.gameObject.SetActive(false);
                }

                return;
            }

            if (_crest == null)
            {
                var made = new GameObject("Kingdom Crest", typeof(RectTransform));
                var rect = (RectTransform)made.transform;
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(2f, -2f);
                rect.sizeDelta = new Vector2(CrestSize, CrestSize);
                _crest = made.AddComponent<Image>();
                _crest.raycastTarget = false;
                _crest.preserveAspect = true;
            }

            _crest.sprite = crest;
            _crest.gameObject.SetActive(true);
            _crest.transform.SetAsLastSibling();
        }

        // 44 units is about 29 px at 1280 x 720 (32 was 21 px: too small to tell the three crests apart).
        private const float CrestSize = 44f;
    }
}
