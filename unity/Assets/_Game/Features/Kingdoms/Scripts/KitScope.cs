using System;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Shows its own kit to every <see cref="KitElement"/> below it instead of the game's current kit. The kingdom
    /// page's detail panel uses one to preview the kingdom the player is looking at. A null kit means the team's
    /// own art.
    /// </summary>
    public class KitScope : MonoBehaviour
    {
        public event Action Changed;

        public KingdomUiKit Kit { get; private set; }

        public void Show(KingdomUiKit kit)
        {
            if (kit == Kit)
            {
                return;
            }

            Kit = kit;
            Changed?.Invoke();
        }
    }
}
