using System.Collections.Generic;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.UI;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Hand-off from the World Map to a battle: which hex and which of its fights is being played, and
    /// which waves to play. The spawner takes the waves once (<see cref="TryConsume"/>); everything
    /// else stays until <see cref="Clear"/> so the result listener can read it.
    /// </summary>
    public static class MapBattle
    {
        static IReadOnlyList<Wave> s_waves;
        static bool s_active;
        static IReadOnlyList<Wave> s_source; // kept after TryConsume so Rearm can replay the battle
        static bool s_firstWinTaken;

        /// <summary>True while the waves wait to be taken (from Begin until TryConsume).</summary>
        public static bool HasPending => s_waves != null;
        /// <summary>True from Begin until Clear, including after the spawner took the waves: a map battle is under way or just ended.</summary>
        public static bool Active => s_active;
        /// <summary>True for a Boot Camp fight on the start hex: the level plays its own waves and no buffs apply.</summary>
        public static bool IsTutorial { get; private set; }
        /// <summary>Owned-hex bonuses carried into this battle; <see cref="BuffTotals.None"/> for the tutorial and when idle.</summary>
        public static BuffTotals Buffs { get; private set; }
        public static HexCoord Target { get; private set; }
        /// <summary>True when winning this fight beats a boss: wedge 6 of a boss hex or of the Moon.</summary>
        public static bool IsBoss { get; private set; }
        public static string RegionId { get; private set; }
        /// <summary>Enemy health multiplier for this battle.</summary>
        public static float HealthFactor { get; private set; } = 1f;
        /// <summary>Extra health multiplier for the last enemy of the last wave when it is a champion or boss; 1 otherwise.</summary>
        public static float BossHealthFactor { get; private set; } = 1f;
        public static IReadOnlyList<Wave> Waves => s_waves;

        // ---- Six fights per hex ----

        /// <summary>The fight being played: 1 to 6 for a wedge, 7 for the siege, 0 when idle.</summary>
        public static int Wedge { get; private set; }
        /// <summary>
        /// True for fight 7 of a kingdom tile or the Moon: the siege, where the roles are reversed.
        /// The Siege feature's director reads this flag in the level.
        /// </summary>
        public static bool IsSiege { get; private set; }
        /// <summary>The hex's distance from the start hex in steps; the siege's hill and defence grow with it.</summary>
        public static int Step { get; private set; }
        /// <summary>The fight's seed; the same hex always gets the same siege defence.</summary>
        public static int Seed { get; private set; }
        /// <summary>The kingdom this hex frees, or empty. Set for every fight on a kingdom tile.</summary>
        public static string KingdomId { get; private set; } = "";
        public static bool IsMoon { get; private set; }
        /// <summary>The hex has a siege after its six wedges.</summary>
        public static bool HasSiege { get; private set; }
        /// <summary>Amber paid once when this fight claims the hex (an amber cache tile), else 0.</summary>
        public static int ClaimAmber { get; private set; }
        /// <summary>What the claimed hex gives, as text for the map's notice; empty for none.</summary>
        public static string ClaimText { get; private set; } = "";
        /// <summary>Honeydew the fight starts with before hex buffs; 0 leaves the level's own amount.</summary>
        public static int StartingHoneydew { get; private set; }
        /// <summary>True when the last enemy of the last wave is the fight's champion (or boss).</summary>
        public static bool LastEnemyIsChampion { get; private set; }
        /// <summary>The champion's size against its prefab's (1.4 for a brute).</summary>
        public static float ChampionScale { get; private set; } = 1f;
        public static string TypeName { get; private set; } = "";
        /// <summary>The battlefield in play (the Levels feature's choice), or null.</summary>
        public static BattlefieldData Field => BattlefieldChoice.Field;
        /// <summary>The fight after this one on the same hex once this one is won: 2 to 7, or 0 for none.</summary>
        public static int NextFight
        {
            get
            {
                if (!s_active || Wedge < 1) return 0;
                if (Wedge < FightTuning.WedgesPerHex) return Wedge + 1;
                return Wedge == FightTuning.WedgesPerHex && HasSiege ? FightTuning.SiegeFight : 0;
            }
        }

        /// <summary>What the result listener records on a win.</summary>
        public static FightContext Context => new FightContext
        {
            Target = Target, Fight = Wedge, HasSiege = HasSiege, KingdomId = KingdomId,
            IsMoon = IsMoon, BossHex = IsBossHex, RegionId = RegionId,
        };

        static bool IsBossHex { get; set; }

        /// <summary>The pre-campaign hand-off (one fight per hex, the region's hand-made waves). Kept for old tools and tests.</summary>
        public static void Begin(HexCoord target, RegionData region, bool isBoss, int step, BuffTotals buffs)
        {
            ClearCore();
            s_active = true;
            IsTutorial = false;
            Buffs = buffs;
            Target = target;
            IsBoss = isBoss;
            IsBossHex = isBoss;
            LastEnemyIsChampion = isBoss;
            Wedge = 0; // no wedge: the result listener claims the whole hex, as before the six fights
            RegionId = region.Id;
            HealthFactor = WaveScaler.HealthFactor(step, region.HealthPerStep);
            BossHealthFactor = isBoss ? region.BossHealthFactor : 1f;
            MapWaveDataSO source = isBoss ? region.BossWaves : region.NormalWaves;
            s_waves = WaveScaler.Scale(source.waves, step, region.ExtraEnemiesPerStep, isBoss);
            s_source = s_waves;
        }

        /// <summary>
        /// Starts a generated fight: <paramref name="plan"/> as spawnable <paramref name="waves"/>, on
        /// <paramref name="context"/>'s hex. Power-up drops are limited to what the wedge allows until
        /// <see cref="Clear"/>.
        /// </summary>
        public static void Begin(FightContext context, FightPlan plan, IReadOnlyList<Wave> waves, BuffTotals buffs,
            int claimAmber = 0, string claimText = "")
        {
            ClearCore();
            s_active = true;
            Buffs = buffs;
            Target = context.Target;
            RegionId = context.RegionId;
            Wedge = context.Fight;
            HasSiege = context.HasSiege;
            KingdomId = context.KingdomId ?? "";
            IsMoon = context.IsMoon;
            IsBossHex = context.BossHex;
            IsSiege = plan.IsSiege;
            Step = plan.Step;
            Seed = plan.Seed;
            IsBoss = !plan.IsSiege && context.Fight == FightTuning.WedgesPerHex && (context.BossHex || context.IsMoon);
            ClaimAmber = claimAmber;
            ClaimText = claimText ?? "";
            StartingHoneydew = plan.StartingHoneydew;
            TypeName = plan.TypeName ?? "";
            HealthFactor = plan.HealthFactor;
            LastEnemyIsChampion = plan.Champion != null;
            BossHealthFactor = plan.Champion != null ? plan.ChampionOverFightHealth : 1f;
            ChampionScale = plan.Champion != null ? plan.ChampionScale : 1f;
            s_waves = waves;
            s_source = waves;

            int wedge = Mathf.Clamp(context.Fight, 1, FightTuning.WedgesPerHex);
            PowerUpTeaching.FightAllows = kind => PowerUpTeaching.AllowedInWedge(kind, wedge);
        }

        /// <summary>
        /// Starts Boot Camp fight <paramref name="wedge"/> (1 to 4) of the start hex: active, but no waves
        /// are handed over (the level plays its own) and no buffs apply.
        /// </summary>
        public static void BeginTutorial(HexCoord start, int wedge = 1)
        {
            Clear();
            s_active = true;
            IsTutorial = true;
            Target = start;
            Wedge = Mathf.Clamp(wedge, 1, FightTuning.WedgesPerHex);
        }

        /// <summary>Hands out the waves once. A later call (e.g. a normal Meadow launch) gets false.</summary>
        public static bool TryConsume(out IReadOnlyList<Wave> waves, out float healthFactor)
        {
            waves = s_waves;
            healthFactor = HealthFactor;
            if (s_waves == null) return false;
            s_waves = null;
            return true;
        }

        /// <summary>
        /// True once per fight: the amber rule's "first win of this wedge". A wedge can only be fought
        /// while it is not won, so the first win after Begin is its first; a Restart from the result
        /// panel and a second win is not.
        /// </summary>
        public static bool TakeFirstWin()
        {
            if (!s_active || s_firstWinTaken) return false;
            s_firstWinTaken = true;
            return true;
        }

        /// <summary>Makes <see cref="TryConsume"/> succeed once more with the same waves and factors (Restart during a map battle). Does nothing without an active battle.</summary>
        public static void Rearm()
        {
            s_waves = s_source;
        }

        /// <summary>Every in-battle Restart button calls this before restarting, so the reloaded level replays the same waves. No-op outside a map battle.</summary>
        public static void OnRestart() => Rearm();

        /// <summary>Every in-battle Home / exit button calls this before leaving, so no hand-off outlives the battle. No-op outside a map battle.</summary>
        public static void OnLeave() => Clear();

        /// <summary>Ends the hand-off: the fight's power-up gate, battlefield choice, triangle badge and buff rows go with it.</summary>
        public static void Clear()
        {
            bool wasActive = s_active;
            ClearCore();
            if (wasActive)
            {
                PowerUpTeaching.FightAllows = null;
                BattlefieldChoice.Clear();
                RailFeed.HideTriangles();
                if (RailFeed.ExtraBuffs.Count > 0) RailFeed.SetExtraBuffs(null);
            }
        }

        static void ClearCore()
        {
            s_waves = null;
            s_source = null;
            s_active = false;
            s_firstWinTaken = false;
            IsTutorial = false;
            Buffs = BuffTotals.None;
            Target = default;
            IsBoss = false;
            IsBossHex = false;
            RegionId = null;
            HealthFactor = 1f;
            BossHealthFactor = 1f;
            Wedge = 0;
            IsSiege = false;
            Step = 0;
            Seed = 0;
            KingdomId = "";
            IsMoon = false;
            HasSiege = false;
            ClaimAmber = 0;
            ClaimText = "";
            StartingHoneydew = 0;
            LastEnemyIsChampion = false;
            ChampionScale = 1f;
            TypeName = "";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ClearCore();
    }
}
