using System.Collections.Generic;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Towers;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Keeps Adam's shop cards pointed at the running level's <see cref="TowerPlacer"/>. A card
    /// finds the placer once, in its Start, so after Restart or the next level it would still hold
    /// the old, destroyed one. Sits on the TowerList root and hands each run's placer to every
    /// <see cref="TowerCardUI"/> under it; between levels the cards hold none.
    /// </summary>
    /// <remarks>
    /// Cards the shop makes after a Bind (its first Start) find the placer themselves. It also hides
    /// the cards of towers the level does not sell, so Boot Camp can open the shop a few at a time;
    /// that is applied again at the end of the frame, after the shop has made its cards.
    /// AX 8 (12-08): it also writes each card's key (1-8) on the card's key tag, from the card's place in the
    /// placer's offers, which is what the number keys pick; a card with no key hides its tag.
    /// Rosters (12-09): the cards are also put in offer order, and follow <see cref="TowerPlacer.OffersChanged"/>.
    /// </remarks>
    [DisallowMultipleComponent]
    public class ShopPlacerBinding : LevelRunListener
    {
        /// <summary>The key tag the battle layout builder puts in a shop card's corner.</summary>
        public const string KeyTagName = "Key Tag";

        /// <summary>The number keys pick the first eight offers.</summary>
        public const int NumberKeys = 8;

        private TowerPlacer _placer;
        private bool _pending;

        protected override void Bind(LevelRun run)
        {
            _placer = run.Placer;
            if (_placer != null)
            {
                _placer.OffersChanged += HandleOffersChanged;
            }

            GiveCards(_placer);
            _pending = true;
        }

        protected override void Unbind(LevelRun run)
        {
            // The run's scene objects may already be destroyed.
            if (_placer != null)
            {
                _placer.OffersChanged -= HandleOffersChanged;
            }

            _placer = null;
            GiveCards(null);
        }

        // The leading kingdom's roster replaced the level's list: other cards show, in another order.
        private void HandleOffersChanged()
        {
            GiveCards(_placer);
        }

        // The shop makes its cards in its own Start, which may come after Bind when a level is
        // played straight from its scene; one more pass after that catches them.
        private void LateUpdate()
        {
            if (_pending)
            {
                _pending = false;
                GiveCards(_placer);
            }
        }

        private void GiveCards(TowerPlacer placer)
        {
            // Inactive cards too: the list may be scrolled or hidden when a run starts.
            foreach (TowerCardUI card in GetComponentsInChildren<TowerCardUI>(true))
            {
                card.towerPlacer = placer;
                // Between levels every card shows; in a level, only the towers it sells.
                card.gameObject.SetActive(placer == null || placer.Offers(card.towerData));
                ShowKey(card, placer);
            }

            if (placer != null)
            {
                SortByOffer(placer.OfferList);
            }
        }

        // The cards stand in the order the number keys pick them: offer 1 first. Cards the level does not
        // sell are hidden and keep their place after them.
        private void SortByOffer(IReadOnlyList<TowerPlacer.Offer> offers)
        {
            for (int i = 0; i < offers.Count; i++)
            {
                foreach (TowerCardUI card in GetComponentsInChildren<TowerCardUI>(true))
                {
                    if (card.towerData != null && card.towerData == offers[i].Data)
                    {
                        card.transform.SetSiblingIndex(Mathf.Min(i, card.transform.parent.childCount - 1));
                        break;
                    }
                }
            }
        }

        private static void ShowKey(TowerCardUI card, TowerPlacer placer)
        {
            Transform tag = card.transform.Find(KeyTagName);
            if (tag == null)
            {
                return;
            }

            int key = placer != null ? KeyFor(placer.OfferList, card.towerData) : 0;
            tag.gameObject.SetActive(key > 0);
            TMP_Text text = tag.GetComponentInChildren<TMP_Text>(true);
            if (key > 0 && text != null)
            {
                text.text = key.ToString();
            }
        }

        /// <summary>The number key (1-8) that picks <paramref name="data"/> from these offers; 0 when none does.</summary>
        public static int KeyFor(IReadOnlyList<TowerPlacer.Offer> offers, TowerData data)
        {
            if (offers == null || data == null)
            {
                return 0;
            }

            for (int i = 0; i < offers.Count && i < NumberKeys; i++)
            {
                if (offers[i].Data == data)
                {
                    return i + 1;
                }
            }

            return 0;
        }
    }
}
