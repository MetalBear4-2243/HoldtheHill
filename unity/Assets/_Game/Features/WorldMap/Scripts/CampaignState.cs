using System;
using System.Collections.Generic;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>One hex's fights: how many of its six wedges are won, in order, and whether its siege is won.</summary>
    [Serializable]
    public class HexProgress
    {
        public HexCoord Coord;

        /// <summary>Wedges won, 0 to 6. Wedges are played in order, so wedge <c>Wins + 1</c> is the next.</summary>
        public int Wins;

        /// <summary>The siege (fight 7) is won. Only read on kingdom tiles and the Moon.</summary>
        public bool SiegeWon;

        /// <summary>The next fight was lost at least once (the map shows a crack until it is won).</summary>
        public bool Tried;
    }

    /// <summary>
    /// The player's campaign progress: chosen start, fights won per hex, claimed hexes, beaten region
    /// bosses, cut moon threads. Version 2 added the per-wedge progress; <see cref="Upgrade"/> brings a
    /// version 1 state (claimed hexes only) up to date.
    /// </summary>
    [Serializable]
    public class CampaignState : ICampaignView
    {
        public const int CurrentVersion = 2;

        // No initialiser on purpose: JsonUtility keeps an initialiser's value for a field the file
        // lacks, so a version 1 file must read as 0 here.
        public int Version;
        public string LayoutId;
        public bool HasStart;
        public HexCoord Start;

        /// <summary>Claimed hexes: all six fights won (and the siege, where there is one). The source for reach, borders and buffs.</summary>
        public List<HexCoord> Owned = new List<HexCoord>();
        public List<string> BeatenBosses = new List<string>();
        public List<HexProgress> Progress = new List<HexProgress>();

        /// <summary>Kingdom ids whose moon thread is cut.</summary>
        public List<string> SeveredLinks = new List<string>();
        public bool MoonQueenBeaten;

        HexCoord ICampaignView.Start => Start;
        bool ICampaignView.HasStart => HasStart;
        bool ICampaignView.MoonQueenBeaten => MoonQueenBeaten;

        public int ThreadsCut => SeveredLinks != null ? SeveredLinks.Count : 0;

        public bool Owns(HexCoord c) => Owned.Contains(c);

        public bool BossBeaten(string regionId) => BeatenBosses.Contains(regionId);

        public int WinsOn(HexCoord c)
        {
            HexProgress p = ProgressOf(c);
            return p != null ? p.Wins : 0;
        }

        public bool SiegeWonOn(HexCoord c)
        {
            HexProgress p = ProgressOf(c);
            return p != null && p.SiegeWon;
        }

        public bool TriedOn(HexCoord c)
        {
            HexProgress p = ProgressOf(c);
            return p != null && p.Tried;
        }

        /// <summary>The hex's progress, or null when no fight on it was ever played.</summary>
        public HexProgress ProgressOf(HexCoord c)
        {
            if (Progress == null) return null;
            for (int i = 0; i < Progress.Count; i++)
                if (Progress[i].Coord == c) return Progress[i];
            return null;
        }

        HexProgress Touch(HexCoord c)
        {
            Progress ??= new List<HexProgress>();
            HexProgress p = ProgressOf(c);
            if (p == null)
            {
                p = new HexProgress { Coord = c };
                Progress.Add(p);
            }
            return p;
        }

        public void ChooseStart(HexCoord c)
        {
            Start = c;
            HasStart = true;
        }

        /// <summary>The start hex is claimed (its six fights, Boot Camp among them, are won).</summary>
        public bool TutorialWon => HasStart && Owns(Start);

        /// <summary>Forgets the chosen start and everything won, so the player can pick again.</summary>
        public void ClearStart()
        {
            HasStart = false;
            Start = default;
            Owned.Clear();
            BeatenBosses.Clear();
            Progress?.Clear();
            SeveredLinks?.Clear();
            MoonQueenBeaten = false;
        }

        public void Claim(HexCoord c)
        {
            if (!Owned.Contains(c)) Owned.Add(c);
        }

        /// <summary>Marks wedge <paramref name="wedge"/> (1 to 6) won. Never lowers a count. Returns true when it changed.</summary>
        public bool RecordWedge(HexCoord c, int wedge)
        {
            wedge = Math.Max(0, Math.Min(FightTuning.WedgesPerHex, wedge));
            HexProgress p = Touch(c);
            if (wedge <= p.Wins) return false;
            p.Wins = wedge;
            p.Tried = false;
            return true;
        }

        public void RecordSiege(HexCoord c)
        {
            HexProgress p = Touch(c);
            p.Wins = FightTuning.WedgesPerHex;
            p.SiegeWon = true;
            p.Tried = false;
        }

        /// <summary>A fight on this hex was lost. Returns true when it changed.</summary>
        public bool MarkTried(HexCoord c)
        {
            HexProgress p = Touch(c);
            if (p.Tried) return false;
            p.Tried = true;
            return true;
        }

        public void MarkBossBeaten(string regionId)
        {
            if (!string.IsNullOrEmpty(regionId) && !BeatenBosses.Contains(regionId)) BeatenBosses.Add(regionId);
        }

        /// <summary>Notes a cut thread. Returns true when it is new.</summary>
        public bool Sever(string kingdomId)
        {
            SeveredLinks ??= new List<string>();
            if (string.IsNullOrEmpty(kingdomId) || SeveredLinks.Contains(kingdomId)) return false;
            SeveredLinks.Add(kingdomId);
            return true;
        }

        /// <summary>
        /// Brings an older state up to <see cref="CurrentVersion"/>. Version 1 knew only claimed hexes:
        /// each becomes six wedges won with its siege won, so an old campaign keeps its land. (The
        /// kingdoms on owned kingdom tiles are freed by <see cref="CampaignRules.FreeOwnedKingdoms"/>,
        /// which needs the map.) Returns true when anything changed.
        /// </summary>
        public bool Upgrade()
        {
            Owned ??= new List<HexCoord>();
            BeatenBosses ??= new List<string>();
            Progress ??= new List<HexProgress>();
            SeveredLinks ??= new List<string>();

            // A damaged or hand-edited file: wins outside 0..6 would index past the fight lists
            // (CampaignRules.SyncBootCamp reads BootCampLevels[wins]).
            bool changed = Progress.RemoveAll(entry => entry == null) > 0;
            foreach (HexProgress p in Progress)
            {
                int wins = Math.Max(0, Math.Min(FightTuning.WedgesPerHex, p.Wins));
                changed |= wins != p.Wins;
                p.Wins = wins;
            }

            if (Version >= CurrentVersion) return changed;

            foreach (HexCoord c in Owned)
            {
                HexProgress p = Touch(c);
                p.Wins = FightTuning.WedgesPerHex;
                p.SiegeWon = true;
            }

            Version = CurrentVersion;
            return true;
        }
    }
}
