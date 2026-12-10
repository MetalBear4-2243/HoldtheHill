using System;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// The campaign's numbers (DESIGN 3.3, 3.4, 9.3, 9.5), kept on the <see cref="MapLayout"/> asset so
    /// the balance pass tunes them in the Inspector. All are starting values; none has been played.
    /// </summary>
    [Serializable]
    public class FightTuning
    {
        public const int WedgesPerHex = 6;

        /// <summary>The fight number of the siege on a kingdom tile (and of the Moon Hill siege).</summary>
        public const int SiegeFight = 7;

        /// <summary>Fight type names by wedge, 1 to 6.</summary>
        public string[] TypeNames = { "Scouts", "Raid", "Swarm", "Storm", "Elite", "Champion" };

        /// <summary>Waves per fight by wedge.</summary>
        public int[] Waves = { 3, 3, 4, 4, 5, 5 };

        /// <summary>Budget factor T by wedge.</summary>
        public float[] BudgetFactor = { 1.00f, 1.20f, 1.45f, 1.70f, 2.00f, 2.40f };

        /// <summary>Budget of wave 1 at wedge 1, step 0.</summary>
        public float BaseBudget = 6f;

        /// <summary>Each later wave adds this share of the base (0.40 = +40% per wave).</summary>
        public float BudgetPerWave = 0.40f;

        /// <summary>Each step from the start adds this share (0.15 = +15% per step).</summary>
        public float BudgetPerStep = 0.15f;

        public float HealthPerStep = 0.08f;
        public float HealthPerWedge = 0.04f;

        /// <summary>
        /// Far fights: each step past <see cref="FarFromStep"/> multiplies every enemy's health, bosses
        /// included, by this much more (0.10 = +10% per step). 0 keeps DESIGN 9.3 as written; the campaign
        /// asset sets the balance pass's value, because hex buffs and the skill tree make the player
        /// stronger faster than the budget grows.
        /// </summary>
        public float FarHealthPerStep = 0f;

        /// <summary>The step after which <see cref="FarHealthPerStep"/> starts to count (0 = from the start hex).</summary>
        public int FarFromStep = 0;

        /// <summary>
        /// Late growth (KC, 12-08, owner: "raise both"). The 6 x 4 board ends at step 7; the 8 x 6 board's far
        /// hexes were at step 8 and more, so its last hexes were much harder. Past <see cref="LateFromStep"/>
        /// every step adds this much more to the wave budget and to enemy health, on top of the per-step
        /// shares above. Steps up to LateFromStep are untouched, so near fights do not move. Bosses' own
        /// health (<see cref="FarFactor"/>) and the Moon's fights (<see cref="WithoutLateGrowth"/>) are left
        /// out: the balance model lost both to the expected player when they grew too.
        /// 0 in code (DESIGN 9.3 as written); the campaign asset sets 0.10 and 0.06 from step 2, which makes
        /// step 6 what step 8 to 9 was (budget x2.30, health x2.75) and step 7 budget x2.55, health x3.16.
        /// </summary>
        public int LateFromStep = 2;
        public float LateBudgetPerStep = 0f;
        public float LateHealthPerStep = 0f;

        /// <summary>Share of a Swarm wave's budget that must go on cheap enemies.</summary>
        public float SwarmCheapShare = 0.70f;
        public float SwarmCheapCost = 1.0f;

        /// <summary>Share of an Elite wave's budget that must go on heavy enemies.</summary>
        public float EliteHeavyShare = 0.50f;
        public float EliteHeavyCost = 2.5f;

        public int GroupMin = 3;
        public int GroupMax = 8;

        /// <summary>Seconds between two enemies of one group; cheap ones (cost under 1) come faster.</summary>
        public float GapInGroup = 0.9f;
        public float GapInCheapGroup = 0.45f;
        public float GapBetweenGroups = 2.5f;
        public float GapBeforeChampion = 3f;

        /// <summary>Honeydew a map fight starts with, before hex buffs (DESIGN 9.1).</summary>
        public int StartingHoneydew = 150;

        /// <summary>First hazard: this wave, this many seconds in. Second hazard likewise.</summary>
        public int FirstHazardWave = 2;
        public float FirstHazardDelay = 4f;
        public int SecondHazardWave = 4;
        public float SecondHazardDelay = 6f;

        /// <summary>
        /// Threads that must be cut before the Moon hex can be attacked. All 3 of the Beta's 3 since the
        /// three-kingdom cut (12-09, owner): every rival hill must fall. It was 3 of 5, and 6 of 16.
        /// </summary>
        public int ThreadsToReachMoon = 3;

        /// <summary>
        /// Each thread cut beyond those takes this share off the Moon Queen's health and off the Moon
        /// Hill's (the siege), up to the cap. 0.15 since KC (12-08, owner): with five threads only two
        /// are extra, and at 0.05 each they were not worth a siege. It was 0.05. With three kingdoms
        /// (12-09) no thread is extra, so this never counts: the Moon Queen and her hill are always at
        /// full strength, the tested 3-thread fight. The rule stays for a board with more threads.
        /// </summary>
        public float MoonQueenWeakenPerThread = 0.15f;
        public float MoonQueenWeakenCap = 0.50f;

        /// <summary>
        /// The Moon's fights and its siege are never easier than a hex this many steps from the start.
        /// On the 6 x 4 board the Moon is 3, 5 or 6 steps from the three starts; this keeps the finale as
        /// hard from the Dunes as from the Garden (KC, 12-08). 0 switches it off.
        /// </summary>
        public int MoonMinStep = 6;

        /// <summary>Amber paid once for ending the campaign.</summary>
        public int EndingAmber = 25;

        public int WavesFor(int wedge) => Waves[Index(wedge, Waves.Length)];

        public float FactorFor(int wedge) => BudgetFactor[Index(wedge, BudgetFactor.Length)];

        public string TypeNameFor(int wedge) => TypeNames[Index(wedge, TypeNames.Length)];

        /// <summary>Budget of wave <paramref name="wave"/> (from 1): base x wave growth x T[wedge] x step growth.</summary>
        public float WaveBudget(int wave, int wedge, int step)
        {
            return BaseBudget * (1f + BudgetPerWave * (wave - 1)) * FactorFor(wedge) * StepBudgetFactor(step);
        }

        /// <summary>The wave budget's growth with distance: 1 + <see cref="BudgetPerStep"/> per step + <see cref="LateBudgetPerStep"/> per step past <see cref="LateFromStep"/>.</summary>
        public float StepBudgetFactor(int step)
        {
            return 1f + BudgetPerStep * Math.Max(0, step) + LateBudgetPerStep * LateSteps(step);
        }

        /// <summary>Enemy health multiplier: (1 + 0.08 per step + 0.04 per wedge after the first) x <see cref="FarFactor"/>.</summary>
        public float HealthFactor(int wedge, int step)
        {
            return (1f + HealthPerStep * Math.Max(0, step) + LateHealthPerStep * LateSteps(step) + HealthPerWedge * (Clamp(wedge) - 1)) * FarFactor(step);
        }

        /// <summary>The far-fight multiplier: 1 + <see cref="FarHealthPerStep"/> per step past <see cref="FarFromStep"/>. Bosses get it too.</summary>
        public float FarFactor(int step)
        {
            return 1f + FarHealthPerStep * Math.Max(0, step - FarFromStep);
        }

        /// <summary>A copy of these numbers with no late growth. The Moon's fights use it: they are planned at a fixed far step already.</summary>
        public FightTuning WithoutLateGrowth()
        {
            var copy = (FightTuning)MemberwiseClone();
            copy.LateBudgetPerStep = 0f;
            copy.LateHealthPerStep = 0f;
            return copy;
        }

        private int LateSteps(int step) => Math.Max(0, step - Math.Max(0, LateFromStep));

        /// <summary>The step the Moon's fights are planned at: its distance from the start, or <see cref="MoonMinStep"/> when that is more.</summary>
        public int MoonStep(int step) => Math.Max(step, MoonMinStep);

        /// <summary>What is left of the Moon Queen's health, and of the Moon Hill's, with <paramref name="threadsCut"/> threads cut (1 down to 0.5).</summary>
        public float MoonQueenHealthShare(int threadsCut)
        {
            int extra = Math.Max(0, threadsCut - ThreadsToReachMoon);
            return 1f - Math.Min(MoonQueenWeakenCap, MoonQueenWeakenPerThread * extra);
        }

        private static int Clamp(int wedge) => Math.Max(1, Math.Min(WedgesPerHex, wedge));

        private static int Index(int wedge, int length) => Math.Max(0, Math.Min(length - 1, wedge - 1));
    }
}
