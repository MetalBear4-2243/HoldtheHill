using System;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using UnityEngine;

namespace HoldTheHill.Features.Audio
{
    /// <summary>
    /// The bug sounds of <see cref="SfxDirector"/>: hits, deaths (a species sound or the death puff),
    /// coins, the Queen being reached, the wave banner, the Wolf Spider's burst, and each special bug's
    /// own moment (Tick, Pond Skater, Bombardier, Medic Mite), hooked on each bug as the spawner makes it.
    /// Listens only; Jason's enemy classes are not changed.
    /// </summary>
    internal sealed class EnemySfxListener
    {
        private const string WolfSpiderPrefab = "Enemy_WolfSpider";
        private const string SpiderlingPrefab = "Enemy_Spiderling";
        private const string MoonAntPrefab = "Enemy_MoonAnt";

        private readonly Action<SfxEvent> _play;
        private EnemySpawner _spawner;

        public EnemySfxListener(Action<SfxEvent> play)
        {
            _play = play;
        }

        public void Enable()
        {
            BasicEnemy.OnAnyDamaged += HandleDamaged;
            BasicEnemy.OnAnyDied += HandleDied;
            BasicEnemy.OnAnyDestinationReached += HandleReached;
            CentipedeEnemy.OnAnyCentipedeSplit += HandleSplit;
        }

        public void Disable()
        {
            BasicEnemy.OnAnyDamaged -= HandleDamaged;
            BasicEnemy.OnAnyDied -= HandleDied;
            BasicEnemy.OnAnyDestinationReached -= HandleReached;
            CentipedeEnemy.OnAnyCentipedeSplit -= HandleSplit;
        }

        public void Bind(LevelRun run)
        {
            _spawner = run.Spawner;
            if (_spawner == null)
            {
                return;
            }

            // The spawner's events are public fields; a scene can leave them empty.
            if (_spawner.onEnemySpawned == null) _spawner.onEnemySpawned = new UnityEngine.Events.UnityEvent<GameObject>();
            if (_spawner.onWaveStarted == null) _spawner.onWaveStarted = new UnityEngine.Events.UnityEvent<int, int>();
            _spawner.onEnemySpawned.AddListener(HandleSpawned);
            _spawner.onWaveStarted.AddListener(HandleWaveStarted);
        }

        public void Unbind()
        {
            // The level's objects may already be gone.
            if (_spawner != null)
            {
                _spawner.onEnemySpawned?.RemoveListener(HandleSpawned);
                _spawner.onWaveStarted?.RemoveListener(HandleWaveStarted);
            }

            _spawner = null;
        }

        private void HandleWaveStarted(int wave, int total)
        {
            _play(SfxEvent.FeelWaveBanner);
        }

        private void HandleDamaged(BasicEnemy enemy, DamageInfo hit, float applied)
        {
            if (enemy != null && applied > 0f)
            {
                _play(SfxEvent.FeelEnemyHit);
            }
        }

        private void HandleDied(BasicEnemy enemy)
        {
            if (enemy == null)
            {
                return;
            }

            Unhook(enemy);

            // One death voice per bug: its species sound, or the puff. A bug that splits has the burst.
            if (enemy is CentipedeEnemy centipede)
            {
                if (centipede.CanSplit())
                {
                    // The split sound plays from HandleSplit.
                }
                else
                {
                    _play(IsPrefab(enemy, SpiderlingPrefab) ? SfxEvent.EnemySpiderlingPop : SfxEvent.FeelDeathPuff);
                }
            }
            else
            {
                _play(enemy.GetType() == typeof(BasicEnemy) && IsPrefab(enemy, MoonAntPrefab)
                    ? SfxEvent.EnemyMoonAntCrumble
                    : SfxEvent.FeelDeathPuff);
            }

            // The coins fly only for a bug that pays (as HoneydewCoinFly decides).
            if (enemy.TryGetComponent(out Bounty bounty) && bounty.Amount > 0)
            {
                _play(SfxEvent.FeelHoneydewCoin);
            }
        }

        private void HandleReached(BasicEnemy enemy)
        {
            if (enemy != null)
            {
                Unhook(enemy);
            }

            // In a siege the bug is the player's ant and the hill is the enemy's: SiegeSfxListener has that.
            LevelRun run = LevelRun.Current;
            if (run == null || !run.IsSiege)
            {
                _play(SfxEvent.FeelQueenHit);
            }
        }

        private void HandleSplit(CentipedeEnemy parent, System.Collections.Generic.List<CentipedeEnemy> children)
        {
            // The Centipede's own split sound is Jason's (LevelAudioDirector); this is the Wolf Spider's.
            if (parent != null && IsPrefab(parent, WolfSpiderPrefab))
            {
                _play(SfxEvent.EnemyWolfSpiderBurst);
            }
        }

        // A bug the spawner just made: hook the specials. Unhooked when it dies or reaches the Queen.
        private void HandleSpawned(GameObject made)
        {
            if (made == null || !made.TryGetComponent(out BasicEnemy enemy))
            {
                return;
            }

            // -= first, so a bug hooked twice still plays once.
            if (enemy is TickEnemy tick)
            {
                tick.HitCapped -= HandleTickCapped;
                tick.HitCapped += HandleTickCapped;
            }
            else if (enemy is PondSkaterEnemy skater)
            {
                skater.SlowShrugged -= HandleSlowShrugged;
                skater.SlowShrugged += HandleSlowShrugged;
            }
            else if (enemy is BombardierEnemy bombardier)
            {
                bombardier.Burst -= HandleBombardierBurst;
                bombardier.Burst += HandleBombardierBurst;
                if (bombardier.TryGetComponent(out EnemySpriteStates states))
                {
                    states.Changed -= HandleBombardierState;
                    states.Changed += HandleBombardierState;
                }
            }

            if (made.TryGetComponent(out EnemyHealAura aura))
            {
                aura.Healed -= HandleHealed;
                aura.Healed += HandleHealed;
            }
        }

        private void Unhook(BasicEnemy enemy)
        {
            if (enemy is TickEnemy tick)
            {
                tick.HitCapped -= HandleTickCapped;
            }
            else if (enemy is PondSkaterEnemy skater)
            {
                skater.SlowShrugged -= HandleSlowShrugged;
            }
            else if (enemy is BombardierEnemy bombardier)
            {
                bombardier.Burst -= HandleBombardierBurst;
                if (bombardier.TryGetComponent(out EnemySpriteStates states))
                {
                    states.Changed -= HandleBombardierState;
                }
            }

            if (enemy.TryGetComponent(out EnemyHealAura aura))
            {
                aura.Healed -= HandleHealed;
            }
        }

        private void HandleTickCapped(double damage, double landed)
        {
            _play(SfxEvent.EnemyTickClink);
        }

        private void HandleSlowShrugged(int shrugged)
        {
            _play(SfxEvent.EnemyPondSkaterSkid);
        }

        private void HandleBombardierBurst(int stunned)
        {
            _play(SfxEvent.EnemyBombardierBurst);
        }

        private void HandleBombardierState(string state)
        {
            if (string.Equals(state, BombardierEnemy.SwellState, StringComparison.OrdinalIgnoreCase))
            {
                _play(SfxEvent.EnemyBombardierSwell);
            }
        }

        // The heal ring pulses every second even with nobody hurt; the sound only for a real heal, so it does not nag.
        private void HandleHealed(int healed)
        {
            if (healed > 0)
            {
                _play(SfxEvent.EnemyMedicMiteHeal);
            }
        }

        // Prefab instances are named "<prefab>(Clone)"; read only on a death or a split, never per frame.
        private static bool IsPrefab(Component enemy, string prefab)
        {
            return enemy.gameObject.name.StartsWith(prefab, StringComparison.Ordinal);
        }
    }
}
