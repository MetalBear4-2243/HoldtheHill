using System.Collections.Generic;
using HoldTheHill.Features.Levels;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// One campaign fight, as the World Map hands it to the battle: which hex and which of its fights,
    /// the waves to play and how strong they are. Made once and never changed. It rides on the scene
    /// load (<c>SceneLoader.LoadLevel(levelId, fight)</c>), so a restart replays the same fight and
    /// leaving the level drops it. <see cref="MapBattle"/> reads the one in play.
    /// </summary>
    public sealed class FightRequest
    {
        private FightRequest()
        {
        }

        /// <summary>The waves the spawner plays, or null for a Boot Camp fight (the level plays its own). Empty for a siege.</summary>
        public IReadOnlyList<Wave> Waves { get; private set; }
        /// <summary>True for a Boot Camp fight on the start hex: the level plays its own waves and no buffs apply.</summary>
        public bool IsTutorial { get; private set; }
        /// <summary>Owned-hex bonuses carried into this battle; <see cref="BuffTotals.None"/> for the tutorial.</summary>
        public BuffTotals Buffs { get; private set; } = BuffTotals.None;
        public HexCoord Target { get; private set; }
        /// <summary>True when winning this fight beats a boss: wedge 6 of a boss hex or of the Moon.</summary>
        public bool IsBoss { get; private set; }
        /// <summary>The hex is a boss hex (the pre-campaign hand-off: its one fight is the boss).</summary>
        public bool IsBossHex { get; private set; }
        public string RegionId { get; private set; }
        /// <summary>Enemy health multiplier for this battle.</summary>
        public float HealthFactor { get; private set; } = 1f;
        /// <summary>Extra health multiplier for the last enemy of the last wave when it is a champion or boss; 1 otherwise.</summary>
        public float BossHealthFactor { get; private set; } = 1f;
        /// <summary>The fight being played: 1 to 6 for a wedge, 7 for the siege, 0 for the pre-campaign one fight per hex.</summary>
        public int Wedge { get; private set; }
        /// <summary>True for fight 7 of a kingdom tile or the Moon: the siege, where the roles are reversed.</summary>
        public bool IsSiege { get; private set; }
        /// <summary>The hex's distance from the start hex in steps; the siege's hill and defence grow with it.</summary>
        public int Step { get; private set; }
        /// <summary>A siege's hill health against the step's own (1, or less on the Moon for threads cut past the ones that open it).</summary>
        public float HillStrength { get; private set; } = 1f;
        /// <summary>The fight's seed; the same hex always gets the same siege defence.</summary>
        public int Seed { get; private set; }
        /// <summary>The kingdom this hex frees, or empty. Set for every fight on a kingdom tile.</summary>
        public string KingdomId { get; private set; } = "";
        public bool IsMoon { get; private set; }
        /// <summary>The hex has a siege after its six wedges.</summary>
        public bool HasSiege { get; private set; }
        /// <summary>Amber paid once when this fight claims the hex (an amber cache tile), else 0.</summary>
        public int ClaimAmber { get; private set; }
        /// <summary>What the claimed hex gives, as text for the map's notice; empty for none.</summary>
        public string ClaimText { get; private set; } = "";
        /// <summary>Honeydew the fight starts with before hex buffs; 0 leaves the level's own amount.</summary>
        public int StartingHoneydew { get; private set; }
        /// <summary>True when the last enemy of the last wave is the fight's champion (or boss).</summary>
        public bool LastEnemyIsChampion { get; private set; }
        /// <summary>The champion's size against its prefab's (1.4 for a brute).</summary>
        public float ChampionScale { get; private set; } = 1f;
        public string TypeName { get; private set; } = "";

        /// <summary>The pre-campaign fight: one per hex, the region's hand-made waves scaled by distance. Kept for old tools and tests.</summary>
        public static FightRequest ForRegion(HexCoord target, RegionData region, bool isBoss, int step, BuffTotals buffs)
        {
            MapWaveDataSO source = isBoss ? region.BossWaves : region.NormalWaves;
            return new FightRequest
            {
                Buffs = buffs,
                Target = target,
                IsBoss = isBoss,
                IsBossHex = isBoss,
                LastEnemyIsChampion = isBoss,
                Wedge = 0, // no wedge: the result listener claims the whole hex, as before the six fights
                RegionId = region.Id,
                HealthFactor = WaveScaler.HealthFactor(step, region.HealthPerStep),
                BossHealthFactor = isBoss ? region.BossHealthFactor : 1f,
                Waves = WaveScaler.Scale(source.waves, step, region.ExtraEnemiesPerStep, isBoss),
            };
        }

        /// <summary>A generated fight: <paramref name="plan"/> as spawnable <paramref name="waves"/>, on <paramref name="context"/>'s hex.</summary>
        public static FightRequest ForPlan(FightContext context, FightPlan plan, IReadOnlyList<Wave> waves, BuffTotals buffs,
            int claimAmber = 0, string claimText = "")
        {
            return new FightRequest
            {
                Buffs = buffs,
                Target = context.Target,
                RegionId = context.RegionId,
                Wedge = context.Fight,
                HasSiege = context.HasSiege,
                KingdomId = context.KingdomId ?? "",
                IsMoon = context.IsMoon,
                IsBossHex = context.BossHex,
                IsSiege = plan.IsSiege,
                Step = plan.Step,
                HillStrength = plan.HillStrength,
                Seed = plan.Seed,
                IsBoss = !plan.IsSiege && context.Fight == FightTuning.WedgesPerHex && (context.BossHex || context.IsMoon),
                ClaimAmber = claimAmber,
                ClaimText = claimText ?? "",
                StartingHoneydew = plan.StartingHoneydew,
                TypeName = plan.TypeName ?? "",
                HealthFactor = plan.HealthFactor,
                LastEnemyIsChampion = plan.Champion != null,
                BossHealthFactor = plan.Champion != null ? plan.ChampionOverFightHealth : 1f,
                ChampionScale = plan.Champion != null ? plan.ChampionScale : 1f,
                Waves = waves,
            };
        }

        /// <summary>Boot Camp fight <paramref name="wedge"/> (1 to 4) of the start hex: no waves are handed over and no buffs apply.</summary>
        public static FightRequest ForTutorial(HexCoord start, int wedge = 1)
        {
            return new FightRequest
            {
                IsTutorial = true,
                Target = start,
                Wedge = Mathf.Clamp(wedge, 1, FightTuning.WedgesPerHex),
            };
        }
    }
}
