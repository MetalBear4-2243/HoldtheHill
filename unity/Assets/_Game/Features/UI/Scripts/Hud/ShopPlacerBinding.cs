using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Towers;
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
    /// </remarks>
    [DisallowMultipleComponent]
    public class ShopPlacerBinding : LevelRunListener
    {
        private TowerPlacer _placer;
        private bool _pending;

        protected override void Bind(LevelRun run)
        {
            _placer = run.Placer;
            GiveCards(_placer);
            _pending = true;
        }

        protected override void Unbind(LevelRun run)
        {
            _placer = null;
            GiveCards(null);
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
            }
        }
    }
}
