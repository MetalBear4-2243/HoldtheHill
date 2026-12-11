using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.UI;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Reads the campaign fight in play: which hex and which of its fights is being played, and which
    /// waves to play. The fight itself is one immutable <see cref="FightRequest"/>. In the game it
    /// rides on the scene load (<see cref="Load"/>): the loader keeps it for the open level, a restart
    /// replays it, and leaving for Home, the map or another level drops it. The spawner takes the
    /// waves once per load (<see cref="TryConsume(out FightRequest)"/>); everything else stays
    /// readable until the level is left, so the result listener can read it.
    /// </summary>
    public static class MapBattle
    {
        // A fight started without a scene load (Begin: unit tests and tools). The game's fights are on the loader.
        static FightRequest s_loose;
        // The fight whose waves the spawner has taken, and at which level load.
        static FightRequest s_taken;
        static int s_takenAtLoad;
        // The fight whose first win was paid.
        static FightRequest s_firstWinOf;

        /// <summary>The fight in play, or null: a level started from the nest, a level button or with Play in its scene has none.</summary>
        public static FightRequest Fight
        {
            get
            {
                SceneLoader loader = SceneLoader.Current;
                if (loader != null && loader.LevelHandOff is FightRequest carried) return carried;
                return s_loose;
            }
        }

        /// <summary>True while the waves wait to be taken (from the fight's start, and again after a restart, until TryConsume).</summary>
        public static bool HasPending
        {
            get
            {
                FightRequest fight = Fight;
                return fight != null && fight.Waves != null && !(s_taken == fight && s_takenAtLoad == LoadOf(fight));
            }
        }

        /// <summary>True from the fight's start until it is left, including after the spawner took the waves: a map battle is under way or just ended.</summary>
        public static bool Active => Fight != null;
        /// <summary>True for a Boot Camp fight on the start hex: the level plays its own waves and no buffs apply.</summary>
        public static bool IsTutorial => Fight != null && Fight.IsTutorial;
        /// <summary>Owned-hex bonuses carried into this battle; <see cref="BuffTotals.None"/> for the tutorial and when idle.</summary>
        public static BuffTotals Buffs => Fight != null ? Fight.Buffs : BuffTotals.None;
        public static HexCoord Target => Fight != null ? Fight.Target : default;
        /// <summary>True when winning this fight beats a boss: wedge 6 of a boss hex or of the Moon.</summary>
        public static bool IsBoss => Fight != null && Fight.IsBoss;
        public static string RegionId => Fight?.RegionId;
        /// <summary>Enemy health multiplier for this battle.</summary>
        public static float HealthFactor => Fight != null ? Fight.HealthFactor : 1f;
        /// <summary>Extra health multiplier for the last enemy of the last wave when it is a champion or boss; 1 otherwise.</summary>
        public static float BossHealthFactor => Fight != null ? Fight.BossHealthFactor : 1f;
        public static IReadOnlyList<Wave> Waves => HasPending ? Fight.Waves : null;

        // ---- Six fights per hex ----

        /// <summary>The fight being played: 1 to 6 for a wedge, 7 for the siege, 0 when idle.</summary>
        public static int Wedge => Fight != null ? Fight.Wedge : 0;
        /// <summary>
        /// True for fight 7 of a kingdom tile or the Moon: the siege, where the roles are reversed.
        /// The Siege feature's director reads this flag in the level.
        /// </summary>
        public static bool IsSiege => Fight != null && Fight.IsSiege;
        /// <summary>The hex's distance from the start hex in steps; the siege's hill and defence grow with it.</summary>
        public static int Step => Fight != null ? Fight.Step : 0;
        /// <summary>A siege's hill health against the step's own; 1 outside a weakened Moon Hill.</summary>
        public static float HillStrength => Fight != null ? Fight.HillStrength : 1f;
        /// <summary>The fight's seed; the same hex always gets the same siege defence.</summary>
        public static int Seed => Fight != null ? Fight.Seed : 0;
        /// <summary>The kingdom this hex frees, or empty. Set for every fight on a kingdom tile.</summary>
        public static string KingdomId => Fight != null ? Fight.KingdomId : "";
        public static bool IsMoon => Fight != null && Fight.IsMoon;
        /// <summary>The hex has a siege after its six wedges.</summary>
        public static bool HasSiege => Fight != null && Fight.HasSiege;
        /// <summary>Amber paid once when this fight claims the hex (an amber cache tile), else 0.</summary>
        public static int ClaimAmber => Fight != null ? Fight.ClaimAmber : 0;
        /// <summary>What the claimed hex gives, as text for the map's notice; empty for none.</summary>
        public static string ClaimText => Fight != null ? Fight.ClaimText : "";
        /// <summary>Honeydew the fight starts with before hex buffs; 0 leaves the level's own amount.</summary>
        public static int StartingHoneydew => Fight != null ? Fight.StartingHoneydew : 0;
        /// <summary>True when the last enemy of the last wave is the fight's champion (or boss).</summary>
        public static bool LastEnemyIsChampion => Fight != null && Fight.LastEnemyIsChampion;
        /// <summary>The champion's size against its prefab's (1.4 for a brute).</summary>
        public static float ChampionScale => Fight != null ? Fight.ChampionScale : 1f;
        public static string TypeName => Fight != null ? Fight.TypeName : "";
        /// <summary>The battlefield in play (the Levels feature's choice), or null.</summary>
        public static BattlefieldData Field => BattlefieldChoice.Field;
        /// <summary>The fight after this one on the same hex once this one is won: 2 to 7, or 0 for none.</summary>
        public static int NextFight
        {
            get
            {
                if (!Active || Wedge < 1) return 0;
                if (Wedge < FightTuning.WedgesPerHex) return Wedge + 1;
                return Wedge == FightTuning.WedgesPerHex && HasSiege ? FightTuning.SiegeFight : 0;
            }
        }

        /// <summary>What the result listener records on a win.</summary>
        public static FightContext Context => new FightContext
        {
            Target = Target, Fight = Wedge, HasSiege = HasSiege, KingdomId = KingdomId,
            IsMoon = IsMoon, BossHex = Fight != null && Fight.IsBossHex, RegionId = RegionId,
        };

        /// <summary>
        /// Starts <paramref name="fight"/> in <paramref name="levelId"/>, the way the game does: the
        /// fight rides on the scene load. Power-up drops are limited to what its wedge allows until
        /// <see cref="Clear"/>; a Boot Camp fight has no such limit.
        /// </summary>
        public static void Load(SceneLoader loader, string levelId, FightRequest fight)
        {
            Forget();
            GatePowerUps(fight);
            loader.LoadLevel(levelId, fight);
        }

        /// <summary>
        /// Starts <paramref name="fight"/> with no scene load, for unit tests and tools: it is in play
        /// until <see cref="Clear"/>. The game uses <see cref="Load"/>.
        /// </summary>
        public static void Begin(FightRequest fight)
        {
            Forget();
            if (SceneLoader.Current != null) SceneLoader.Current.DropLevelHandOff();
            s_loose = fight;
            GatePowerUps(fight);
        }

        /// <summary>The pre-campaign hand-off (one fight per hex, the region's hand-made waves). Kept for old tools and tests.</summary>
        public static void Begin(HexCoord target, RegionData region, bool isBoss, int step, BuffTotals buffs)
        {
            Forget();
            if (SceneLoader.Current != null) SceneLoader.Current.DropLevelHandOff();
            s_loose = FightRequest.ForRegion(target, region, isBoss, step, buffs);
        }

        /// <summary>
        /// Starts a generated fight: <paramref name="plan"/> as spawnable <paramref name="waves"/>, on
        /// <paramref name="context"/>'s hex. Power-up drops are limited to what the wedge allows until
        /// <see cref="Clear"/>.
        /// </summary>
        public static void Begin(FightContext context, FightPlan plan, IReadOnlyList<Wave> waves, BuffTotals buffs,
            int claimAmber = 0, string claimText = "")
        {
            Begin(FightRequest.ForPlan(context, plan, waves, buffs, claimAmber, claimText));
        }

        /// <summary>
        /// Starts Boot Camp fight <paramref name="wedge"/> (1 to 4) of the start hex: active, but no waves
        /// are handed over (the level plays its own) and no buffs apply.
        /// </summary>
        public static void BeginTutorial(HexCoord start, int wedge = 1)
        {
            Clear();
            s_loose = FightRequest.ForTutorial(start, wedge);
        }

        static void GatePowerUps(FightRequest fight)
        {
            if (fight == null || fight.IsTutorial) return;
            int wedge = Mathf.Clamp(fight.Wedge, 1, FightTuning.WedgesPerHex);
            PowerUpTeaching.FightAllows = kind => PowerUpTeaching.AllowedInWedge(kind, wedge);
        }

        /// <summary>Hands out the fight once per level load. A later call gets false, and so does a level with no fight (a normal Meadow launch) or a Boot Camp fight.</summary>
        public static bool TryConsume(out FightRequest fight)
        {
            fight = HasPending ? Fight : null;
            if (fight == null) return false;
            s_taken = fight;
            s_takenAtLoad = LoadOf(fight);
            return true;
        }

        /// <summary>Hands out the waves once. A later call (e.g. a normal Meadow launch) gets false.</summary>
        public static bool TryConsume(out IReadOnlyList<Wave> waves, out float healthFactor)
        {
            healthFactor = HealthFactor;
            bool taken = TryConsume(out FightRequest fight);
            waves = taken ? fight.Waves : null;
            return taken;
        }

        /// <summary>
        /// True once per fight: the amber rule's "first win of this wedge". A wedge can only be fought
        /// while it is not won, so the first win after the fight's start is its first; a Restart from the
        /// result panel and a second win is not.
        /// </summary>
        public static bool TakeFirstWin()
        {
            FightRequest fight = Fight;
            if (fight == null || s_firstWinOf == fight) return false;
            s_firstWinOf = fight;
            return true;
        }

        /// <summary>Makes <see cref="TryConsume(out FightRequest)"/> succeed once more with the same fight. A restart through the scene loader does this by itself. Does nothing without an active battle.</summary>
        public static void Rearm()
        {
            s_taken = null;
        }

        /// <summary>Every in-battle Restart button calls this before restarting, so the reloaded level replays the same waves. No-op outside a map battle.</summary>
        public static void OnRestart() => Rearm();

        /// <summary>Every in-battle Home / exit button calls this before leaving, so no hand-off outlives the battle. No-op outside a map battle.</summary>
        public static void OnLeave() => Clear();

        /// <summary>Ends the fight: the fight's power-up gate, battlefield choice, triangle badge and buff rows go with it.</summary>
        public static void Clear()
        {
            bool wasActive = Active;
            Forget();
            if (SceneLoader.Current != null) SceneLoader.Current.DropLevelHandOff();
            if (wasActive)
            {
                PowerUpTeaching.FightAllows = null;
                BattlefieldChoice.Clear();
                RailFeed.HideTriangles();
                if (RailFeed.ExtraBuffs.Count > 0) RailFeed.SetExtraBuffs(null);
            }
        }

        // Which level load a fight's waves belong to: the loader's count for a fight it carries (so a
        // restart hands them out again), 0 for a loose one (taken once, until Rearm).
        static int LoadOf(FightRequest fight)
        {
            SceneLoader loader = SceneLoader.Current;
            return loader != null && ReferenceEquals(loader.LevelHandOff, fight) ? loader.LevelLoads : 0;
        }

        static void Forget()
        {
            s_loose = null;
            s_taken = null;
            s_takenAtLoad = 0;
            s_firstWinOf = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Forget();
    }
}
