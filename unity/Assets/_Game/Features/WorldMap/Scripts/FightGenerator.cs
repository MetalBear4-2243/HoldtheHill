using System;
using System.Collections.Generic;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Makes a campaign fight from a region, the hex's distance from the start, the wedge and a seed
    /// (DESIGN 3.3, 3.4). Pure: no Unity calls, no prefabs, the same inputs give the same plan.
    /// <list type="bullet">
    /// <item>Wave budget = base x (1 + 0.40 per later wave) x T[wedge] x (1 + 0.15 per step).</item>
    /// <item>The budget is spent on the region's roster in groups of one kind, obeying the wedge's twist:
    /// Scouts use the two commonest kinds, a Swarm spends 70% on cheap kinds, an Elite spends half on
    /// heavy kinds and brings one guest, a Champion ends with the hex's champion.</item>
    /// <item>Hazards: none in wedge 1, the region's first from wedge 2, both from wedge 4.</item>
    /// </list>
    /// </summary>
    public static class FightGenerator
    {
        /// <summary>A seed that is the same on every machine and every run for one fight of one hex.</summary>
        public static int SeedFor(string layoutId, HexCoord coord, int wedge)
        {
            unchecked
            {
                // FNV-1a over the text: string.GetHashCode is not promised to be stable.
                uint hash = 2166136261;
                string text = (layoutId ?? "") + "|" + coord.Q + "|" + coord.R + "|" + wedge;
                foreach (char c in text)
                {
                    hash ^= c;
                    hash *= 16777619;
                }

                return (int)(hash & 0x7fffffff);
            }
        }

        /// <summary>The plan for one defence fight.</summary>
        /// <param name="wedge">The fight's place on the hex, 1 to 6.</param>
        /// <param name="bossHex">True on a region's boss hex and on the Moon: wedge 6 ends with the boss.</param>
        /// <param name="difficultyWedge">The wedge whose numbers to use; 0 means the same as <paramref name="wedge"/>.</param>
        public static FightPlan Build(FightSpec spec, FightTuning tuning, int step, int wedge, bool bossHex, int seed,
            int difficultyWedge = 0)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            tuning ??= new FightTuning();
            wedge = Math.Max(1, Math.Min(FightTuning.WedgesPerHex, wedge));
            int level = difficultyWedge > 0 ? Math.Min(FightTuning.WedgesPerHex, difficultyWedge) : wedge;
            step = Math.Max(0, step);
            var random = new Random(seed);

            var plan = new FightPlan
            {
                RegionId = spec.RegionId,
                TypeName = tuning.TypeNameFor(level),
                Wedge = wedge,
                DifficultyWedge = level,
                Step = step,
                Seed = seed,
                HealthFactor = tuning.HealthFactor(level, step),
                StartingHoneydew = tuning.StartingHoneydew,
                FieldIndex = spec.FieldCount > 0 ? (wedge - 1) % spec.FieldCount : 0,
            };

            List<RosterLine> pool = Pool(spec, level);
            RosterLine guest = level == 5 ? PickGuest(spec, random) : null;
            int waves = tuning.WavesFor(level);
            for (int w = 1; w <= waves; w++)
            {
                var wave = new PlannedWave { Budget = tuning.WaveBudget(w, level, step) };
                plan.TotalBudget += wave.Budget;
                FillWave(wave, pool, w == waves ? guest : null, level, tuning, random);
                plan.Waves.Add(wave);
            }

            AddChampion(plan, spec, tuning, level, bossHex);
            AddHazards(plan, spec, tuning, level, random);
            Finish(plan);
            return plan;
        }

        /// <summary>
        /// Fight 7 of a kingdom tile or the Moon: the siege (DESIGN 5). It has no waves, champion or
        /// hazards: the player's ants attack and the siege package builds the defence from
        /// <see cref="FightPlan.Step"/> and <see cref="FightPlan.Seed"/>. The battlefield is the one
        /// wedge 6 was fought on.
        /// </summary>
        public static FightPlan BuildSiege(FightSpec spec, FightTuning tuning, int step, int seed)
        {
            tuning = tuning ?? new FightTuning();
            return new FightPlan
            {
                Wedge = FightTuning.SiegeFight,
                Step = step,
                Seed = seed,
                IsSiege = true,
                TypeName = CampaignStrings.SiegeTypeName,
                StartingHoneydew = tuning.StartingHoneydew,
                FieldIndex = spec != null && spec.FieldCount > 0 ? (FightTuning.WedgesPerHex - 1) % spec.FieldCount : 0,
            };
        }

        /// <summary>
        /// Takes the cut threads' share off a Moon Queen champion (DESIGN 3.7), or off the Moon Hill when
        /// the plan is its siege. No-op for any other plan.
        /// </summary>
        public static void WeakenMoonQueen(FightPlan plan, FightTuning tuning, int threadsCut)
        {
            if (plan != null && plan.IsSiege)
            {
                plan.HillStrength *= (tuning ?? new FightTuning()).MoonQueenHealthShare(threadsCut);
                return;
            }

            if (plan != null && plan.ChampionIsBoss && plan.Champion != null)
            {
                plan.ChampionHealthFactor *= (tuning ?? new FightTuning()).MoonQueenHealthShare(threadsCut);
            }
        }

        // ---- Roster --------------------------------------------------------------------------

        // Wedge 1 fields the two commonest kinds open at wedge 1; later wedges field everything open by then.
        private static List<RosterLine> Pool(FightSpec spec, int wedge)
        {
            var pool = new List<RosterLine>();
            foreach (RosterLine line in spec.Roster)
            {
                if (line != null && !line.Guest && line.Cost > 0f && line.MinWedge <= wedge)
                {
                    pool.Add(line);
                }
            }

            if (wedge == 1 && pool.Count > 2)
            {
                // Stable: List.Sort is not, and equal weights must keep the roster's order.
                var ranked = new List<RosterLine>(pool);
                for (int i = 1; i < ranked.Count; i++)
                {
                    RosterLine item = ranked[i];
                    int j = i - 1;
                    while (j >= 0 && ranked[j].Weight < item.Weight)
                    {
                        ranked[j + 1] = ranked[j];
                        j--;
                    }

                    ranked[j + 1] = item;
                }

                pool = ranked.GetRange(0, 2);
            }

            return pool;
        }

        private static RosterLine PickGuest(FightSpec spec, Random random)
        {
            var guests = new List<RosterLine>();
            foreach (RosterLine line in spec.Roster)
            {
                if (line != null && line.Guest && line.Cost > 0f)
                {
                    guests.Add(line);
                }
            }

            return guests.Count > 0 ? guests[random.Next(guests.Count)] : null;
        }

        // ---- Waves ---------------------------------------------------------------------------

        private static void FillWave(PlannedWave wave, List<RosterLine> pool, RosterLine guest, int wedge,
            FightTuning tuning, Random random)
        {
            float left = wave.Budget;

            if (wedge == 3)
            {
                float share = wave.Budget * tuning.SwarmCheapShare;
                left -= share - Spend(wave, Subset(pool, l => l.Cost <= tuning.SwarmCheapCost), share, tuning, random);
            }
            else if (wedge == 5)
            {
                float share = wave.Budget * tuning.EliteHeavyShare;
                if (guest != null && guest.Cost <= share)
                {
                    int count = Math.Max(1, Math.Min(tuning.GroupMin, (int)(share / guest.Cost)));
                    AddGroup(wave, guest, count, tuning);
                    share -= count * guest.Cost;
                    left -= count * guest.Cost;
                }

                left -= share - Spend(wave, Subset(pool, l => l.Cost >= tuning.EliteHeavyCost), share, tuning, random);
            }

            left = Spend(wave, pool, left, tuning, random);

            // A wave is never empty: the smallest budget (6) buys any kind, but a roster of only dear
            // kinds must still field one.
            if (wave.Groups.Count == 0 && pool.Count > 0)
            {
                RosterLine cheapest = pool[0];
                foreach (RosterLine line in pool)
                {
                    if (line.Cost < cheapest.Cost) cheapest = line;
                }

                AddGroup(wave, cheapest, 1, tuning);
                left -= cheapest.Cost;
            }

            wave.Spent = wave.Budget - left;
        }

        // Spends up to `amount` on `kinds`, one group at a time. Returns what could not be spent.
        private static float Spend(PlannedWave wave, List<RosterLine> kinds, float amount, FightTuning tuning, Random random)
        {
            const float epsilon = 0.0001f;
            while (true)
            {
                var affordable = new List<RosterLine>();
                float weight = 0f;
                foreach (RosterLine line in kinds)
                {
                    if (line.Cost <= amount + epsilon)
                    {
                        affordable.Add(line);
                        weight += Math.Max(0.01f, line.Weight);
                    }
                }

                if (affordable.Count == 0)
                {
                    return amount;
                }

                double roll = random.NextDouble() * weight;
                RosterLine pick = affordable[affordable.Count - 1];
                foreach (RosterLine line in affordable)
                {
                    roll -= Math.Max(0.01f, line.Weight);
                    if (roll <= 0)
                    {
                        pick = line;
                        break;
                    }
                }

                int max = Math.Max(1, Math.Min(tuning.GroupMax, (int)((amount + epsilon) / pick.Cost)));
                int min = Math.Min(tuning.GroupMin, max);
                int count = random.Next(min, max + 1);
                AddGroup(wave, pick, count, tuning);
                amount -= count * pick.Cost;
            }
        }

        private static List<RosterLine> Subset(List<RosterLine> pool, Func<RosterLine, bool> keep)
        {
            var result = new List<RosterLine>();
            foreach (RosterLine line in pool)
            {
                if (keep(line)) result.Add(line);
            }

            return result;
        }

        private static void AddGroup(PlannedWave wave, RosterLine line, int count, FightTuning tuning)
        {
            // Two runs of one kind in a row read as one group.
            if (wave.Groups.Count > 0 && wave.Groups[wave.Groups.Count - 1].Enemy == line.Enemy)
            {
                wave.Groups[wave.Groups.Count - 1].Count += count;
                return;
            }

            wave.Groups.Add(new PlannedGroup
            {
                Enemy = line.Enemy,
                DisplayName = string.IsNullOrEmpty(line.DisplayName) ? line.Enemy : line.DisplayName,
                Count = count,
                Cost = line.Cost,
                Gap = line.Cost < 1f ? tuning.GapInCheapGroup : tuning.GapInGroup,
                GapAfter = tuning.GapBetweenGroups,
            });
        }

        // ---- Champion and hazards ------------------------------------------------------------

        private static void AddChampion(FightPlan plan, FightSpec spec, FightTuning tuning, int wedge, bool bossHex)
        {
            string enemy = null;
            string name = null;
            bool boss = false;
            float health = 1f;
            float scale = 1f;

            if (wedge == FightTuning.WedgesPerHex)
            {
                if (bossHex && !string.IsNullOrEmpty(spec.Boss))
                {
                    enemy = spec.Boss;
                    name = spec.BossName;
                    boss = true;
                    health = tuning.FarFactor(plan.Step);
                }
                else if (!string.IsNullOrEmpty(spec.Champion))
                {
                    enemy = spec.Champion;
                    name = spec.ChampionName;
                    health = spec.ChampionHealthFactor;
                    scale = spec.ChampionScale;
                }
            }
            else if (wedge == spec.MidChampionWedge && !string.IsNullOrEmpty(spec.MidChampion))
            {
                enemy = spec.MidChampion;
                name = spec.MidChampionName;
                boss = true;
                health = tuning.FarFactor(plan.Step);
            }

            if (enemy == null || plan.Waves.Count == 0)
            {
                return;
            }

            PlannedWave last = plan.Waves[plan.Waves.Count - 1];
            if (last.Groups.Count > 0)
            {
                last.Groups[last.Groups.Count - 1].GapAfter = tuning.GapBeforeChampion;
            }

            last.Groups.Add(new PlannedGroup
            {
                Enemy = enemy,
                DisplayName = string.IsNullOrEmpty(name) ? enemy : name,
                Count = 1,
                IsChampion = true,
            });
            plan.Champion = enemy;
            plan.ChampionName = string.IsNullOrEmpty(name) ? enemy : name;
            plan.ChampionIsBoss = boss;
            plan.ChampionHealthFactor = health;
            plan.ChampionScale = scale;
        }

        private static void AddHazards(FightPlan plan, FightSpec spec, FightTuning tuning, int wedge, Random random)
        {
            int spots = Math.Max(1, spec.HazardSpotCount);
            int firstSpot = random.Next(spots);
            int secondSpot = spots > 1 ? (firstSpot + 1 + random.Next(spots - 1)) % spots : firstSpot;

            if (wedge >= 2 && !string.IsNullOrEmpty(spec.FirstHazard) && plan.Waves.Count >= tuning.FirstHazardWave)
            {
                plan.Hazards.Add(new PlannedHazard
                {
                    Slot = 0, Hazard = spec.FirstHazard, DisplayName = spec.FirstHazardName,
                    Wave = tuning.FirstHazardWave, Delay = tuning.FirstHazardDelay, Spot = firstSpot,
                });
            }

            if (wedge >= 4 && !string.IsNullOrEmpty(spec.SecondHazard) && plan.Waves.Count >= tuning.SecondHazardWave)
            {
                plan.Hazards.Add(new PlannedHazard
                {
                    Slot = 1, Hazard = spec.SecondHazard, DisplayName = spec.SecondHazardName,
                    Wave = tuning.SecondHazardWave, Delay = tuning.SecondHazardDelay, Spot = secondSpot,
                });
            }
        }

        // ---- Text ----------------------------------------------------------------------------

        private static void Finish(FightPlan plan)
        {
            foreach (PlannedWave wave in plan.Waves)
            {
                var line = new System.Text.StringBuilder();
                foreach (PlannedGroup group in wave.Groups)
                {
                    if (line.Length > 0)
                    {
                        line.Append(group.IsChampion ? CampaignStrings.WaveChampionJoin : CampaignStrings.WaveGroupJoin);
                    }

                    line.Append(group.IsChampion
                        ? string.Format(CampaignStrings.WaveChampionFormat, group.DisplayName)
                        : string.Format(CampaignStrings.WaveGroupFormat, group.DisplayName, group.Count));
                    if (!plan.EnemyNames.Contains(group.DisplayName))
                    {
                        plan.EnemyNames.Add(group.DisplayName);
                    }
                }

                wave.Description = line.ToString();
            }
        }
    }
}
