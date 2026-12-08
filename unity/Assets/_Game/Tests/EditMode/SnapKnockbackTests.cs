using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The Trap-Jaw snap after the BAL2 balance pass: a short push and a short stun, and no push at all
    /// on a boss (anything with a boss bar), which still takes the stun.
    /// </summary>
    public class SnapKnockbackTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void Clean()
        {
            foreach (GameObject go in _made)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }

            _made.Clear();
        }

        // The five boss classes, and the Centipede, a boss through its CentipedeBossBar.
        private static readonly System.Type[] BossTypes =
        {
            typeof(StagBeetleBoss), typeof(MarshToadBoss), typeof(AntlionBoss), typeof(MoonQueenBoss),
            typeof(QueenMantisBoss), typeof(CentipedeBossBar),
        };

        // An enemy halfway along a 10-unit straight road, heading for its second waypoint.
        private BasicEnemy OnRoad(System.Type type)
        {
            var go = new GameObject(type.Name);
            _made.Add(go);
            go.AddComponent(type);
            BasicEnemy enemy = go.GetComponent<BasicEnemy>();
            Assert.That(enemy, Is.Not.Null, type.Name + " is not an enemy.");
            enemy.SetMaxHealth(enemy.MaxHealth, resetCurrentHealth: true);
            enemy.SetPath(new List<Vector3> { Vector3.zero, new Vector3(10f, 0f, 0f) }, startingWaypointIndex: 1);
            go.transform.position = new Vector3(5f, 0f, 0f);
            return enemy;
        }

        [Test]
        public void Snap_PushesAPlainEnemyBack_AndStunsIt()
        {
            BasicEnemy enemy = OnRoad(typeof(BasicEnemy));

            SnapKnockback.Snap(enemy, 0.25f, 0.2f);

            Assert.That(enemy.transform.position.x, Is.EqualTo(4.75f).Within(0.001f));
            Assert.That(enemy.SpeedMultiplier, Is.EqualTo(0f), "Stunned: it stands still.");
        }

        [Test]
        public void Snap_NeverPushesABoss_ButStillStunsIt([ValueSource(nameof(BossTypes))] System.Type bossType)
        {
            BasicEnemy boss = OnRoad(bossType);
            Assert.IsTrue(BossBars.IsBoss(boss), bossType.Name + " is not seen as a boss.");

            SnapKnockback.Snap(boss, 0.25f, 0.2f);

            Assert.That(boss.transform.position.x, Is.EqualTo(5f).Within(0.0001f), bossType.Name + " was pushed back.");
            Assert.That(boss.SpeedMultiplier, Is.EqualTo(0f), bossType.Name + " was not stunned.");
            Assert.AreEqual(0f, SnapKnockback.PushFor(boss, 0.25f));
        }

        [Test]
        public void TrapJawPrefab_HasTheBalancedSnap()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Features/Towers/Prefabs/Tower_TrapJawAnt.prefab");
            Assert.That(prefab, Is.Not.Null, "Tower_TrapJawAnt is missing.");
            var snap = prefab.GetComponent<SnapKnockback>();
            Assert.That(snap, Is.Not.Null);
            Assert.That(snap.KnockbackDistance, Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(snap.StunSeconds, Is.EqualTo(0.2f).Within(1e-5f));
        }
    }
}
