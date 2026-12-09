using System;
using System.Reflection;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// <see cref="BasicEnemy.UpdateStatusEffects"/> deals poison damage while it walks the enemy's
    /// effects. Whatever a listener of that damage does to the same enemy's effects (a perk that adds
    /// one, a pool that switches the enemy off), the tick must finish without an error.
    /// </summary>
    public class StatusEffectTickTests
    {
        private GameObject _object;
        private BasicEnemy _enemy;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("Poisoned enemy");
            _enemy = _object.AddComponent<BasicEnemy>();
            _enemy.SetMaxHealth(100.0, resetCurrentHealth: true);
        }

        [TearDown]
        public void TearDown()
        {
            if (_object != null) UnityEngine.Object.DestroyImmediate(_object);
        }

        private static StatusEffectData Poison(string name, float perTick = 5f) => new StatusEffectData
        {
            EffectName = name, DamagePerTick = perTick, TickInterval = 1f, Duration = 10f, SlowMultiplier = 1f,
        };

        private static StatusEffectData Slow(string name) => new StatusEffectData
        {
            EffectName = name, DamagePerTick = 0f, TickInterval = 1f, Duration = 10f, SlowMultiplier = 0.5f,
        };

        [Test]
        public void ListenerAddsAnEffect_DuringAPoisonTick_TheTickFinishes()
        {
            // What a "poison spreads a chill" perk would do: react to the poison damage with a new effect.
            _enemy.ApplyStatusEffect(Poison("Poison"));
            _enemy.ApplyStatusEffect(Poison("Burn"));
            int ticks = 0;
            _enemy.OnDamaged += (enemy, hit, applied) =>
            {
                ticks++;
                enemy.ApplyStatusEffect(Slow("Chill " + ticks));
            };

            Assert.DoesNotThrow(() => _enemy.UpdateStatusEffects(1f));

            Assert.AreEqual(2, ticks, "Both poisons ticked once.");
            Assert.AreEqual(90.0, _enemy.CurrentHealth, 0.0001);
            Assert.AreEqual(0.5f, _enemy.SpeedMultiplier, 0.0001f, "The effect added mid-tick is on the enemy.");
        }

        [Test]
        public void EnemySwitchedOff_DuringAPoisonTick_TheTickStops()
        {
            // What a pool would do: a listener returns the enemy, and OnDisable clears its effects.
            _enemy.ApplyStatusEffect(Poison("Poison"));
            _enemy.ApplyStatusEffect(Poison("Burn"));
            MethodInfo onDisable = typeof(BasicEnemy).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
            int ticks = 0;
            _enemy.OnDamaged += (enemy, hit, applied) =>
            {
                ticks++;
                onDisable.Invoke(enemy, null);
            };

            Assert.DoesNotThrow(() => _enemy.UpdateStatusEffects(1f));

            Assert.AreEqual(1, ticks, "The second poison was cleared before its turn: it does not tick.");
            Assert.AreEqual(95.0, _enemy.CurrentHealth, 0.0001);
            Assert.DoesNotThrow(() => _enemy.UpdateStatusEffects(1f), "Nothing is left to tick.");
            Assert.AreEqual(95.0, _enemy.CurrentHealth, 0.0001);
        }

        [Test]
        public void PoisonKill_WithADeathListenerThatAppliesEffects_IsSafe()
        {
            _enemy.SetMaxHealth(4.0, resetCurrentHealth: true);
            _enemy.ApplyStatusEffect(Poison("Poison"));
            _enemy.ApplyStatusEffect(Poison("Burn"));
            bool died = false;
            _enemy.OnDied += enemy =>
            {
                died = true;
                enemy.ApplyStatusEffect(Slow("On-death chill")); // refused: it is dead
            };

            Assert.DoesNotThrow(() => _enemy.UpdateStatusEffects(1f));
            Assert.IsTrue(died);
        }

        [Test]
        public void AnExpiredEffect_ReappliedByAListenerInTheSameTick_IsKept()
        {
            // The poison's last tick: a listener refreshes a second, expiring effect under the same name.
            _enemy.ApplyStatusEffect(new StatusEffectData
            {
                EffectName = "Poison", DamagePerTick = 5f, TickInterval = 1f, Duration = 1f, SlowMultiplier = 1f,
            });
            _enemy.OnDamaged += (enemy, hit, applied) => enemy.ApplyStatusEffect(Slow("Chill"));

            _enemy.UpdateStatusEffects(1f);

            Assert.AreEqual(0.5f, _enemy.SpeedMultiplier, 0.0001f, "The poison ran out; the chill it left stays.");
            _enemy.UpdateStatusEffects(1f);
            Assert.AreEqual(95.0, _enemy.CurrentHealth, 0.0001, "The expired poison does not tick again.");
        }
    }
}
