using HoldTheHill.Features.Economy;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Applies the owned-hex buffs to a map battle when its run starts: tower damage and fire rate
    /// factors, extra starting Honeydew, extra Queen health. Outside a map battle (or in the tutorial)
    /// it resets the factors. Bind runs once per level load, so a Restart re-applies to fresh objects without stacking.
    /// </summary>
    public class MapBattleBuffs : LevelRunListener
    {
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

        /// <summary>Puts the campaign damage and fire-rate factors back to 1.</summary>
        public static void ResetFactors()
        {
            Tower.DamageFactor = 1f;
            TowerTempo.CampaignFactor = 1f;
        }

        /// <summary>What Bind does for a run's wallet and queen: apply the carried buffs in a map battle, otherwise reset the factors.</summary>
        public static void ApplyForBattle(HoneydewWallet wallet, Queen queen)
        {
            if (MapBattle.Active && !MapBattle.IsTutorial)
            {
                BuffTotals t = MapBattle.Buffs;
                Tower.DamageFactor = t.DamageFactor;
                TowerTempo.CampaignFactor = t.SpeedFactor;
                ApplyTo(wallet, queen, t);
            }
            else
            {
                ResetFactors();
            }
        }

        protected override void Bind(LevelRun run) => ApplyForBattle(run.Wallet, run.Queen);

        protected override void Unbind(LevelRun run) => ResetFactors();
    }
}
