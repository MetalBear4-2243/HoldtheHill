using System.Collections.Generic;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Applies the owned-hex buffs to a map battle when its run starts: tower damage and fire rate
    /// factors, cheaper building and more wave pay (stat book source <see cref="StatSource"/>), the map
    /// fight's own starting Honeydew plus the buff, extra Queen health, a starting power-up.
    /// Outside a map battle (or in a Boot Camp fight) it resets them. Bind runs once per level load,
    /// so a Restart re-applies to fresh objects without stacking.
    /// </summary>
    public class MapBattleBuffs : LevelRunListener
    {
        /// <summary>The stat book source of the map's build-cost and wave-pay buffs.</summary>
        public const string StatSource = "map";

        /// <summary>Adds the Honeydew and Queen health bonuses. Null parts and zero bonuses are skipped.</summary>
        public static void ApplyTo(HoneydewWallet wallet, Queen queen, BuffTotals t)
        {
            if (wallet != null && wallet.Honeydew != null && t.Honeydew != 0)
            {
                wallet.Honeydew.Earn(t.Honeydew);
            }

            if (queen != null && t.QueenHealth != 0)
            {
                queen.SetMaxHealth(queen.MaxHealth + t.QueenHealth, true);
            }
        }

        /// <summary>Puts the campaign damage and fire-rate factors back to 1 and takes the map's stat modifiers out.</summary>
        public static void ResetFactors()
        {
            Tower.DamageFactor = 1f;
            TowerTempo.CampaignFactor = 1f;
            Stats.Remove(StatSource);
        }

        /// <summary>The stat book modifiers of the map's buffs: build cost down by a percent, wave pay up by an amount.</summary>
        public static List<StatModifier> StatModifiers(BuffTotals t)
        {
            var mods = new List<StatModifier>();
            if (t.BuildCostPercent != 0) mods.Add(new StatModifier(StatId.TowerBuildCost, ModOp.Percent, -t.BuildCostPercent));
            if (t.WaveReward != 0) mods.Add(new StatModifier(StatId.WaveReward, ModOp.Add, t.WaveReward));
            return mods;
        }

        /// <summary>What Bind does for a run's wallet and queen: apply the carried buffs in a map battle, otherwise reset the factors.</summary>
        public static void ApplyForBattle(HoneydewWallet wallet, Queen queen)
        {
            if (MapBattle.Active && MapBattle.IsSiege)
            {
                // Roles reversed: the towers and the hill are the enemy's, so none of the tower or
                // Queen buffs apply. The swarm keeps its Honeydew: the siege's own start plus the buff.
                ResetFactors();
                if (wallet != null && wallet.Honeydew != null)
                {
                    wallet.Honeydew.Set(MapBattle.StartingHoneydew + MapBattle.Buffs.Honeydew);
                }
            }
            else if (MapBattle.Active && !MapBattle.IsTutorial)
            {
                BuffTotals t = MapBattle.Buffs;
                Tower.DamageFactor = t.DamageFactor;
                TowerTempo.CampaignFactor = t.SpeedFactor;

                List<StatModifier> mods = StatModifiers(t);
                if (mods.Count > 0) Stats.Set(StatSource, mods);
                else Stats.Remove(StatSource);

                // A generated fight brings its own starting Honeydew (150); the level's own number is
                // for the scene played alone. Skill tree effects on the stat still apply.
                if (MapBattle.StartingHoneydew > 0 && wallet != null && wallet.Honeydew != null)
                {
                    wallet.Honeydew.Set(Stats.GetInt(StatId.StartingHoneydew, MapBattle.StartingHoneydew));
                }

                ApplyTo(wallet, queen, t);
            }
            else
            {
                ResetFactors();
            }
        }

        protected override void Bind(LevelRun run)
        {
            ApplyForBattle(run.Wallet, run.Queen);
            if (!MapBattle.Active || MapBattle.IsTutorial || MapBattle.IsSiege)
            {
                return;
            }

            // "Start with a power-up": one slot, so one grant however many such hexes are owned.
            if (MapBattle.Buffs.StartPowerUps > 0 && run.PowerUps != null)
            {
                run.PowerUps.GrantRandom();
            }
        }

        protected override void Unbind(LevelRun run) => ResetFactors();
    }
}
