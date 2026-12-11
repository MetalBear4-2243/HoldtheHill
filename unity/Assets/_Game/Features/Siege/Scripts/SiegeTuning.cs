using System;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// The numbers of a siege fight (DESIGN 5 and 9.4), in one place so the balance pass changes
    /// them here. Plain C#: the director holds one, and the tests and the strategy runs read the same.
    /// </summary>
    [Serializable]
    public class SiegeTuning
    {
        /// <summary>Honeydew that drips in each second once the siege clock runs.</summary>
        public float DripPerSecond = 10f;

        /// <summary>Ants the player may send in one siege, before Brood tiles.</summary>
        public int Brood = 50;

        /// <summary>Seconds to break the hill.</summary>
        public float TimerSeconds = 180f;

        /// <summary>Seconds between two "dig in" upgrades of the defence.</summary>
        public float DigInSeconds = 30f;

        /// <summary>Seconds of warning before a dig-in.</summary>
        public float DigInWarningSeconds = 3f;

        /// <summary>Cards the muster queue holds. A full queue refuses more cards; it never charges by itself.</summary>
        public int QueueCap = 12;

        /// <summary>Seconds between two ants leaving the camp.</summary>
        public float ReleaseGap = 0.4f;

        /// <summary>Seconds of "the hill wakes" before the clock and the drip start: the defence goes up.</summary>
        public float WakeSeconds = 3f;

        /// <summary>
        /// After the wake the clock waits for the player's first Charge, this long at most (play-test round 3,
        /// 12-11, owner: "the siege mode needs to be easier"). The Honeydew drips while it waits; the time does
        /// not run and the defenders do not dig in. A person reads the cards before the first click; the
        /// scripted players never did, so their tables hid it. 0: the clock starts with the wake, as before.
        /// </summary>
        public float FirstChargeGraceSeconds = 20f;

        /// <summary>
        /// The enemy hill's health at distance 0, and what each step of distance adds: 170 at step 1, 196 at
        /// step 3, 222 at step 5. 157 + 13 a step since KC part 2 (12-08, owner: "tighten the far siege"); it
        /// was 164 + 6 (170, 182, 194), and the Balanced bot broke the far hill with 33 s to spare. The lever is
        /// coarse: every hill from 206 to 224 leaves it 23 to 33 s, and 225 and more leave 12 s or less.
        /// 161 + 11 a step since FX4 (12-10): 172, 194, 216. At 222 the far hill sat on that edge: the Balanced bot
        /// broke it with its fifth charge or needed a sixth (14 s more), by where one defender happened to stand.
        /// 140 + 13 a step since play-test round 3 (12-11, owner: "the siege mode needs to be easier"): 153, 179, 205.
        /// The near and middle hills came down the most, so a sloppy cheap army breaks them too (it fell 4 to 13
        /// short of the 194 middle hill); the far hill came down 5%.
        /// </summary>
        public int HillHealthBase = 140;
        public int HillHealthPerStep = 13;

        /// <summary>
        /// The Moon Hill has this many times a kingdom hill's health. The Moon is fought at step 6 (KC, 12-08),
        /// where a kingdom hill has 227 (235 before FX4); 1.0573 (was 1.0213) keeps the Moon Hill at 240, as it was at 1.20 before the far hills grew
        /// (all three threads must be cut to reach it; nothing weakens it since 12-10). It was 1.10 at step 9 on the 8 x 6 board (SG).
        /// 1.0459 since play-test round 3 (12-11): the step 6 hill is 218 and the Moon Hill 228 (it was 240).
        /// </summary>
        public float MoonHillFactor = 1.0459f;

        /// <summary>
        /// The defence is counted in towers and levels, never in Honeydew, so a change to the shop's
        /// prices does not move a siege (SG, 12-08). Towers at distance 0, and one more every
        /// <see cref="StepsPerExtraDefender"/> steps (0: never). Every 3 steps since KC (12-08, owner):
        /// the 6 x 4 board ends at step 7, and at every 4 its far sieges would never see a fifth tower.
        /// </summary>
        public int DefendersBase = 3;
        public int StepsPerExtraDefender = 3;

        /// <summary>Upgrade levels the defenders start with, nearest the hill first, and one more every <see cref="StepsPerExtraStartLevel"/> steps (0: never).</summary>
        public int StartLevelsBase = 2;
        public int StepsPerExtraStartLevel = 3;

        /// <summary>
        /// How hard the spellbound towers hit, against their own numbers. They are towers built to
        /// stop a whole wave of bugs; a swarm bought with dripping Honeydew needs them weaker.
        /// 0.65 since INT3 (12-10, was 0.75 since SG 12-08): the six-tower rosters put stronger defenders on a far hill. Before that: BAL2 made the Fire, Sap and Matabele Ants stronger for defence fights,
        /// and at full strength no strategy broke a far hill.
        /// </summary>
        public float DefenderDamageFactor = 0.65f;

        /// <summary>
        /// Scales every ant's health when it leaves the camp, over the unit table's numbers. The towers
        /// are built to stop a wave of bugs; the balance runs put a swarm's ants at ten times the table.
        /// </summary>
        public float AntHealthFactor = 10f;

        /// <summary>The hill's health below which its moon thread frays.</summary>
        public float ThreadFraysBelow = 0.5f;

        public int HillHealth(int step, bool moon)
        {
            int health = HillHealthBase + HillHealthPerStep * Math.Max(0, step);
            return moon ? (int)Math.Round(health * MoonHillFactor) : health;
        }

        /// <summary>
        /// The hill's health at <paramref name="strength"/> of the step's own before the fight (the Moon Hill
        /// loses a share for every thread cut past the ones that open it). 0 or less reads as the whole hill.
        /// </summary>
        public int HillHealth(int step, bool moon, float strength)
        {
            int health = HillHealth(step, moon);
            return strength > 0f && strength < 1f ? Math.Max(1, (int)Math.Round(health * strength)) : health;
        }

        /// <summary>How many towers defend a hill <paramref name="step"/> steps from home.</summary>
        public int Defenders(int step) => Math.Max(0, DefendersBase + Every(step, StepsPerExtraDefender));

        /// <summary>How many upgrade levels those towers start with.</summary>
        public int StartLevels(int step) => Math.Max(0, StartLevelsBase + Every(step, StepsPerExtraStartLevel));

        private static int Every(int step, int steps) => steps > 0 ? Math.Max(0, step) / steps : 0;

        /// <summary>The brood for a siege with <paramref name="broodBonus"/> ants from Brood tiles.</summary>
        public int BroodFor(int broodBonus) => Math.Max(0, Brood + broodBonus);

        /// <summary>"2:41" for the rails; never below 0:00.</summary>
        public static string Clock(float seconds)
        {
            int whole = (int)Math.Ceiling(Math.Max(0f, seconds));
            return (whole / 60) + ":" + (whole % 60).ToString("00");
        }
    }
}
