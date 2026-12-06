using System.Collections.Generic;
using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The kingdom tower art (Build Tower Art): every kingdom has art for all eight towers in Nilly's
    /// mapping, imported as pixel art, and every tower prefab and the shop card can wear it. Plus the
    /// rules of the two new towers (Trap-Jaw snap, Matabele rally).
    /// </summary>
    public class KingdomTowerArtTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";
        private const string TowerDataFolder = "Assets/_Game/Features/Towers/Data";

        private static readonly (string Data, string ArtClass)[] Mapping =
        {
            ("Ant", "tank"),
            ("BulletAnt", "sniper"),
            ("CrazyAnt", "assassin"),
            ("FireAnt", "alchemist"),
            ("SapAnt", "artificer"),
            ("CarpenterAnt", "knight"),
            ("TrapJawAnt", "monk"),
            ("MatabeleAnt", "cleric"),
        };

        [Test]
        public void EveryKingdom_HasArtForAllEightTowers_InTheMapping()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.That(roster, Is.Not.Null);
            Assert.That(roster.Kingdoms.Count, Is.EqualTo(KingdomCatalogue.All.Count));

            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                Assert.That(kingdom.TowerArt, Is.Not.Null, $"{kingdom.Id} has no tower art; run Build Tower Art.");
                Assert.That(kingdom.TowerArt.KingdomId, Is.EqualTo(kingdom.Id));
                foreach (var (data, artClass) in Mapping)
                {
                    var tower = AssetDatabase.LoadAssetAtPath<TowerData>($"{TowerDataFolder}/{data}.asset");
                    Assert.That(tower, Is.Not.Null, $"{data}.asset is missing.");
                    KingdomTowerArt.Entry entry = kingdom.TowerArt.Find(tower);
                    Assert.That(entry, Is.Not.Null, $"{kingdom.Id} has no art for {data}.");
                    Assert.That(entry.ArtClass, Is.EqualTo(artClass), $"{kingdom.Id} {data}");
                    Assert.That(entry.Idle.Length, Is.EqualTo(4), $"{kingdom.Id} {data} idle");
                    Assert.That(entry.Attack.Length, Is.EqualTo(6), $"{kingdom.Id} {data} attack");
                    Assert.That(entry.HitFrame, Is.InRange(0, 5));
                    Assert.That(entry.Idle[0].name, Does.StartWith($"{kingdom.Id}_{artClass} "));
                    Assert.That(entry.Idle[0].rect.width, Is.EqualTo(64f), $"{kingdom.Id} {data} map art is 64 px");
                    Assert.That(entry.Card, Is.Not.Null, $"{kingdom.Id} {data} card");
                    Assert.That(entry.Card.rect.width, Is.EqualTo(32f), $"{kingdom.Id} {data} card art is 32 px");
                }
            }
        }

        [TestCase("fire", "tank", 64f)]
        [TestCase("goo", "cleric", 64f)]
        [TestCase("winter", "monk", 32f)]
        public void TowerSheets_AreImportedAsPixelArt(string kingdom, string artClass, float pixelsPerUnit)
        {
            string folder = pixelsPerUnit > 32f ? "towers" : "towers/card";
            string path = $"Assets/_Game/Features/Kingdoms/Art/{kingdom}/{folder}/{kingdom}_{artClass}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(pixelsPerUnit), "One frame fills one grid cell.");
        }

        [Test]
        public void EveryTowerPrefab_WearsKingdomArt_AndTheCardShowsIt()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            foreach (var (data, _) in Mapping)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Features/Towers/Prefabs/Tower_{data}.prefab");
                Assert.That(prefab, Is.Not.Null, $"Tower_{data} is missing.");
                var skin = prefab.GetComponent<KingdomTowerSkin>();
                Assert.That(skin, Is.Not.Null, $"Tower_{data} has no KingdomTowerSkin.");
                var so = new SerializedObject(skin);
                Assert.That(so.FindProperty("_roster").objectReferenceValue, Is.SameAs(roster));
                Assert.That(AssetDatabase.GetAssetPath(so.FindProperty("_tower").objectReferenceValue),
                    Is.EqualTo($"{TowerDataFolder}/{data}.asset"));
                Assert.That(prefab.GetComponent<SpriteFlipbook>(), Is.Not.Null);
                Assert.That(prefab.GetComponent<TowerAttackAnimation>(), Is.Not.Null);
            }

            var card = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Features/UI/TowerCardAssets/TowerCardBase.prefab");
            Assert.That(card.GetComponent<KingdomTowerCardIcon>(), Is.Not.Null);
        }

        [Test]
        public void TheNewTowers_HaveTheirAbilities()
        {
            var trapJaw = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Features/Towers/Prefabs/Tower_TrapJawAnt.prefab");
            var matabele = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Features/Towers/Prefabs/Tower_MatabeleAnt.prefab");
            Assert.That(trapJaw.GetComponent<SnapKnockback>(), Is.Not.Null);
            Assert.That(trapJaw.GetComponent<Tower>().UsesTargeting, Is.True, "The Trap-Jaw Ant attacks on its own.");
            Assert.That(matabele.GetComponent<RallyAura>(), Is.Not.Null);
        }

        [Test]
        public void Look_IsTheKingdomsArt_OrNoneWhenTheKingdomHasNone()
        {
            var tower = ScriptableObject.CreateInstance<TowerData>();
            var other = ScriptableObject.CreateInstance<TowerData>();
            var art = ScriptableObject.CreateInstance<KingdomTowerArt>();
            var kingdom = ScriptableObject.CreateInstance<KingdomData>();
            var texture = new Texture2D(4, 4);
            Sprite frame = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            try
            {
                var entry = new KingdomTowerArt.Entry { Tower = tower, Idle = new[] { frame }, Attack = new[] { frame } };
                art.SetForBuilder("fire", new List<KingdomTowerArt.Entry> { entry });

                Assert.That(KingdomTowerLook.For(kingdom, tower), Is.Null, "A kingdom with no art set gives none.");
                kingdom.SetTowerArtForBuilder(art);
                Assert.That(KingdomTowerLook.For(kingdom, tower), Is.SameAs(entry));
                Assert.That(KingdomTowerLook.For(kingdom, other), Is.Null, "A tower the kingdom has no art for keeps its own.");
                Assert.That(KingdomTowerLook.For(null, tower), Is.Null);

                entry.Idle = new Sprite[0];
                Assert.That(KingdomTowerLook.For(kingdom, tower), Is.Null, "Art with no frames counts as none.");
            }
            finally
            {
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(kingdom);
                Object.DestroyImmediate(art);
                Object.DestroyImmediate(other);
                Object.DestroyImmediate(tower);
            }
        }

        [Test]
        public void Rally_TheStrongestCounts_AndRunsOut()
        {
            var rally = new TowerRally();
            Assert.That(rally.Factor, Is.EqualTo(1f));

            rally.Apply(1.2f, 2f);
            Assert.That(rally.Factor, Is.EqualTo(1.2f));
            rally.Apply(1.4f, 1f);
            Assert.That(rally.Factor, Is.EqualTo(1.4f), "A stronger rally replaces a weaker one.");
            rally.Apply(1.1f, 3f);
            Assert.That(rally.Factor, Is.EqualTo(1.4f), "A weaker rally does not lower it, nor stack.");

            Assert.That(rally.Tick(2.9f), Is.False);
            Assert.That(rally.Active, Is.True, "The weaker one topped the time up to 3 s.");
            Assert.That(rally.Tick(0.2f), Is.True);
            Assert.That(rally.Factor, Is.EqualTo(1f));

            rally.Apply(0.5f, 5f);
            Assert.That(rally.Active, Is.False, "A factor of 1 or less is no rally.");
        }

        [TestCase(0f, 1f)]
        [TestCase(20f, 1.2f)]
        [TestCase(40f, 1.4f)]
        [TestCase(-10f, 1f)]
        public void RallyStrength_IsDamageReadAsAPercent(float strength, float factor)
        {
            Assert.That(RallyAura.FactorFor(strength), Is.EqualTo(factor).Within(1e-5f));
        }

        [Test]
        public void SnapStun_StopsTheEnemy_AndDealsNoDamage()
        {
            var stun = SnapKnockback.StunEffect(0.5f);
            Assert.That(stun.IsValid, Is.True);
            Assert.That(stun.SlowMultiplier, Is.EqualTo(0f));
            Assert.That(stun.DamagePerTick, Is.EqualTo(0f));
            Assert.That(stun.Duration, Is.EqualTo(0.5f));
        }
    }
}
