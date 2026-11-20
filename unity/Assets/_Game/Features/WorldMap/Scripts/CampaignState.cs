using System;
using System.Collections.Generic;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>The player's campaign progress: chosen start, owned hexes, beaten region bosses.</summary>
    [Serializable]
    public class CampaignState : ICampaignView
    {
        public string LayoutId;
        public bool HasStart;
        public HexCoord Start;
        public List<HexCoord> Owned = new List<HexCoord>();
        public List<string> BeatenBosses = new List<string>();

        HexCoord ICampaignView.Start => Start;

        public bool Owns(HexCoord c) => Owned.Contains(c);

        public bool BossBeaten(string regionId) => BeatenBosses.Contains(regionId);

        public void ChooseStart(HexCoord c)
        {
            Start = c;
            HasStart = true;
        }

        /// <summary>The tutorial on the start square is won once the start is owned.</summary>
        public bool TutorialWon => HasStart && Owns(Start);

        /// <summary>Forgets the chosen start and everything owned, so the player can pick again.</summary>
        public void ClearStart()
        {
            HasStart = false;
            Start = default;
            Owned.Clear();
            BeatenBosses.Clear();
        }

        public void Claim(HexCoord c)
        {
            if (!Owned.Contains(c)) Owned.Add(c);
        }

        public void MarkBossBeaten(string regionId)
        {
            if (!BeatenBosses.Contains(regionId)) BeatenBosses.Add(regionId);
        }
    }
}
