using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using UnityEngine;

namespace HoldTheHill.Features.SkillTree
{
    /// <summary>
    /// Applies the skill tree's run perks when a level starts and takes them off when it ends:
    /// Founding Swarm (a free Ant build token), Second Chance (the Queen survives one lethal hit),
    /// Wildfire and Deep Frost (on-hit effects of every tower) and Chain Reaction (mines set off their
    /// neighbours). With no perk owned it subscribes to nothing. Lives in the persistent UI scene like
    /// the HUD pieces (added by the skill tree builder).
    /// </summary>
    [DisallowMultipleComponent]
    public class RunPerks : LevelRunListener
    {
        private readonly List<Tower> _hooked = new List<Tower>();
        private readonly HashSet<RunPerk> _active = new HashSet<RunPerk>();
        private TowerPlacer _placer;
        private Queen _queen;
        private int _built;

        /// <summary>Towers built in this run while Marching Orders counts them.</summary>
        public int TowersBuilt => _built;

        /// <summary>The perks applied to the current run.</summary>
        public IReadOnlyCollection<RunPerk> Active => _active;

        /// <summary>How many towers carry this component's on-hit hook right now.</summary>
        public int HookedTowers => _hooked.Count;

        /// <summary>The perks the owned, active nodes give. With no save or no catalogue there are none.</summary>
        public static HashSet<RunPerk> Resolve(SaveData data, SkillTreeCatalogue catalogue, string kingdomId)
        {
            var perks = new HashSet<RunPerk>();
            if (data == null || catalogue == null)
            {
                return perks;
            }

            foreach (RunPerk perk in SkillTreeRule.ActivePerks(data, catalogue, kingdomId))
            {
                perks.Add(perk);
            }

            return perks;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            // Whatever the run did, a static Mine.AnyExploded delegate must not outlive this object.
            Deactivate();
        }

        protected override void Bind(LevelRun run)
        {
            if (run != null && run.IsSiege)
            {
                // Roles reversed: the towers and the hill are the enemy's, so no perk helps them.
                Deactivate();
                return;
            }

            SaveData data = SaveStore.Data;
            Activate(Resolve(data, SkillTreeCatalogue.Current, SkillTreeStats.ActiveKingdom(data)), run.Placer, run.Queen);
        }

        protected override void Unbind(LevelRun run)
        {
            Deactivate();
        }

        /// <summary>Applies <paramref name="perks"/> to a run's placer and Queen (either may be null).</summary>
        public void Activate(IEnumerable<RunPerk> perks, TowerPlacer placer, Queen queen)
        {
            Deactivate();
            _active.UnionWith(perks);
            if (_active.Count == 0)
            {
                return;
            }

            _placer = placer;
            _queen = queen;

            if (_active.Contains(RunPerk.FoundingSwarm) && _placer != null)
            {
                _placer.FreeBuildTokens = 1;
            }

            if (_active.Contains(RunPerk.SecondChance) && _queen != null)
            {
                _queen.SecondChanceArmed = true;
            }

            if (_active.Contains(RunPerk.Wildfire) || _active.Contains(RunPerk.DeepFrost))
            {
                // Towers already standing (placed in the scene), then every tower the player builds.
                IReadOnlyList<Tower> standing = TowerRegistry.All;
                for (int i = 0; i < standing.Count; i++)
                {
                    Hook(standing[i]);
                }

                if (_placer != null)
                {
                    _placer.TowerPlaced += Hook;
                }
            }

            if (_active.Contains(RunPerk.ChainReaction))
            {
                Mine.AnyExploded += HandleMineExploded;
            }

            if (_active.Contains(RunPerk.MarchingOrders) && _placer != null)
            {
                _built = 0;
                _placer.NextBuildFree = MarchingOrders.NextIsFree(_built);
                _placer.TowerPlaced += CountBuild;
            }
        }

        // Marching Orders: every fifth tower built in the run is free.
        private void CountBuild(Tower tower)
        {
            _built++;
            if (_placer != null)
            {
                _placer.NextBuildFree = MarchingOrders.NextIsFree(_built);
            }
        }

        /// <summary>Takes every perk off: tokens, Second Chance, tower hooks and the mine hook.</summary>
        public void Deactivate()
        {
            if (_placer != null)
            {
                _placer.TowerPlaced -= Hook;
                _placer.TowerPlaced -= CountBuild;
                if (_active.Contains(RunPerk.MarchingOrders))
                {
                    _placer.NextBuildFree = false;
                }
                if (_active.Contains(RunPerk.FoundingSwarm))
                {
                    _placer.FreeBuildTokens = 0;
                }
            }

            if (_queen != null && _active.Contains(RunPerk.SecondChance))
            {
                _queen.SecondChanceArmed = false;
            }

            Mine.AnyExploded -= HandleMineExploded;

            // A tower already destroyed has dropped its own subscribers; only living ones need the unhook.
            for (int i = 0; i < _hooked.Count; i++)
            {
                Tower tower = _hooked[i];
                if (tower != null)
                {
                    tower.HitAny -= HandleHit;
                    tower.Removed -= Unhook;
                }
            }

            _hooked.Clear();
            _active.Clear();
            _placer = null;
            _queen = null;
        }

        private void Hook(Tower tower)
        {
            if (tower == null || _hooked.Contains(tower))
            {
                return;
            }

            tower.HitAny += HandleHit;
            tower.Removed += Unhook;
            _hooked.Add(tower);
        }

        // A sold tower or one a hazard took raises Removed just before it is destroyed.
        private void Unhook(Tower tower)
        {
            tower.HitAny -= HandleHit;
            tower.Removed -= Unhook;
            _hooked.Remove(tower);
        }

        private void HandleHit(BasicEnemy enemy)
        {
            if (enemy == null || !enemy.IsActive)
            {
                return;
            }

            if (_active.Contains(RunPerk.Wildfire) && BurnOnHit.Rolls(Random.value))
            {
                BurnOnHit.Ignite(enemy);
            }

            if (_active.Contains(RunPerk.DeepFrost))
            {
                ChillStacks.AddStack(enemy);
            }
        }

        private void HandleMineExploded(Mine origin)
        {
            float cell = _placer != null ? _placer.CellSize : 1f;
            MineChain.Spread(origin, Mine.Live, cell);
        }
    }
}
