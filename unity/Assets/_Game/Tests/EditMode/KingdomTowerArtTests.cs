using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HoldTheHill.Core.Animation;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The kingdom tower art (Build Tower Art): every kingdom, and the plain brown set used before one is
    /// chosen, has the full stack for all eight towers in Nilly's mapping (towers, path A upgrades, attack
    /// effects, the mound), imported as pixel art, and every tower prefab and the shop card can wear it.
    /// Plus the rules of the two new towers (Trap-Jaw snap, Matabele rally).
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
                AssertFullStack(kingdom.TowerArt, kingdom.Id);
            }
        }

        [Test]
        public void ThePlainSet_HasTheFullStack_ForAllEightTowers()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.That(roster.PlainTowerArt, Is.Not.Null, "No plain tower art; run Build Tower Art.");
            Assert.That(roster.PlainTowerArt.KingdomId, Is.EqualTo("plain"));
            AssertFullStack(roster.PlainTowerArt, "plain");
        }

        [Test]
        public void EveryKingdomTower_HasItsOwnNameOfAtMostTwoWords_AndThePlainSetKeepsTheTowersName()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            var seen = new Dictionary<string, string>();
            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                foreach (KingdomTowerArt.Entry entry in kingdom.TowerArt.Towers)
                {
                    string where = $"{kingdom.Id} {entry.ArtClass}";
                    Assert.That(entry.DisplayName, Does.Match("^[A-Za-z]+( [A-Za-z]+)?$"), $"{where} needs a name of one or two words (her rule); run prep.py and Build Tower Art.");
                    Assert.That(seen.ContainsKey(entry.DisplayName), Is.False,
                        $"'{entry.DisplayName}' is used by {(seen.TryGetValue(entry.DisplayName, out string other) ? other : "")} and {where}.");
                    seen[entry.DisplayName] = where;
                }
            }

            Assert.That(seen.Count, Is.EqualTo(KingdomCatalogue.All.Count * Mapping.Length));
            foreach (KingdomTowerArt.Entry entry in roster.PlainTowerArt.Towers)
            {
                Assert.That(KingdomTowerLook.NameFor(entry, entry.Tower), Is.EqualTo(entry.Tower.towerName), $"plain {entry.ArtClass}");
            }
        }

        [Test]
        public void NameFor_IsTheKingdomsName_ElseTheTowersOwn()
        {
            var tower = ScriptableObject.CreateInstance<TowerData>();
            tower.towerName = "Fire Ant";
            try
            {
                Assert.That(KingdomTowerLook.NameFor(new KingdomTowerArt.Entry { DisplayName = "Rime Brewer" }, tower), Is.EqualTo("Rime Brewer"));
                Assert.That(KingdomTowerLook.NameFor(new KingdomTowerArt.Entry(), tower), Is.EqualTo("Fire Ant"));
                Assert.That(KingdomTowerLook.NameFor(null, tower), Is.EqualTo("Fire Ant"));
                Assert.That(TowerCardUI.TooltipFor("Rime Brewer", "Throws acid."), Does.StartWith("<size=120%><b>Rime Brewer</b></size>\n"));
            }
            finally
            {
                Object.DestroyImmediate(tower);
            }
        }

        private static void AssertFullStack(KingdomTowerArt art, string id)
        {
            foreach (var (data, artClass) in Mapping)
            {
                var tower = AssetDatabase.LoadAssetAtPath<TowerData>($"{TowerDataFolder}/{data}.asset");
                Assert.That(tower, Is.Not.Null, $"{data}.asset is missing.");
                KingdomTowerArt.Entry entry = art.Find(tower);
                Assert.That(entry, Is.Not.Null, $"{id} has no art for {data}.");
                Assert.That(entry.ArtClass, Is.EqualTo(artClass), $"{id} {data}");
                Assert.That(entry.Idle.Length, Is.EqualTo(4), $"{id} {data} idle");
                Assert.That(entry.Attack.Length, Is.EqualTo(6), $"{id} {data} attack");
                Assert.That(entry.HitFrame, Is.InRange(0, 5));
                Assert.That(entry.Idle[0].name, Does.StartWith($"{id}_{artClass} "));
                Assert.That(entry.Idle[0].rect.width, Is.EqualTo(64f), $"{id} {data} map art is 64 px");
                Assert.That(entry.Card, Is.SameAs(entry.Idle[0]), $"{id} {data}: the card is the first idle frame (her pick)");

                Assert.That(entry.Upgrades.Length, Is.EqualTo(2), $"{id} {data}: path A, level 2 and 3");
                for (int step = 0; step < 2; step++)
                {
                    KingdomTowerArt.Look look = entry.Upgrades[step];
                    Assert.That(look.Idle.Length, Is.EqualTo(4), $"{id} {data} a{step + 1} idle");
                    Assert.That(look.Attack.Length, Is.EqualTo(6), $"{id} {data} a{step + 1} attack");
                    Assert.That(look.Idle[0].name, Does.StartWith($"{id}_{artClass}_a{step + 1} "));
                }

                Assert.That(entry.Impact.Length, Is.GreaterThan(0), $"{id} {data} impact");
            }

            Assert.That(art.MoundBuild.Count, Is.EqualTo(14), $"{id} mound build");
            Assert.That(art.MoundIdle.Count, Is.EqualTo(4), $"{id} mound idle");
            Assert.That(art.MoundBuildSeconds, Is.InRange(0.5f, 3f), $"{id}: the build takes a moment, not an age");
        }

        [TestCase("Art/fire/towers/fire_tank.png")]
        [TestCase("Art/army/towers/upgrades/army_cleric_a2.png")]
        [TestCase("Art/carpenter/towers/fx/carpenter_sniper_fx.png")]
        [TestCase("Art/plain/towers/plain_monk.png")]
        [TestCase("Art/plain/mound/plain_mound.png")]
        public void TowerSheets_AreImportedAsPixelArt(string file)
        {
            string path = $"Assets/_Game/Features/Kingdoms/{file}";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(64f), "One frame fills one grid cell.");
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

                // Its own look is the plain set's (the old art is gone), and so is its shop icon.
                Assert.That(prefab.GetComponent<SpriteRenderer>().sprite.name, Does.StartWith("plain_"), $"Tower_{data} own look");
                var towerData = AssetDatabase.LoadAssetAtPath<TowerData>($"{TowerDataFolder}/{data}.asset");
                Assert.That(towerData.towerIcon, Is.SameAs(roster.PlainTowerArt.Find(towerData).Card), $"{data} icon");

                var mound = prefab.GetComponent<KingdomTowerMound>();
                Assert.That(mound, Is.Not.Null, $"Tower_{data} has no mound.");
                var moundSo = new SerializedObject(mound);
                var moundRenderer = moundSo.FindProperty("_mound").objectReferenceValue as SpriteRenderer;
                Assert.That(moundRenderer, Is.Not.Null);
                Assert.That(moundRenderer.transform.parent, Is.SameAs(prefab.transform));
                Assert.That(moundRenderer.sortingOrder, Is.LessThan(prefab.GetComponent<SpriteRenderer>().sortingOrder), "The mound draws under the ant.");
                Assert.That(prefab.GetComponent<KingdomTowerFx>(), Is.Not.Null, $"Tower_{data} has no attack effects.");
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
        public void LookAt_Level2IsA1_Level3AndUpIsA2_Level1IsTheBase()
        {
            var texture = new Texture2D(4, 4);
            Sprite base0 = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            Sprite a1 = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            Sprite a2 = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            try
            {
                var entry = new KingdomTowerArt.Entry
                {
                    Idle = new[] { base0 },
                    Attack = new[] { base0 },
                    IdleFrameSeconds = 0.1f,
                    Upgrades = new[]
                    {
                        new KingdomTowerArt.Look { Idle = new[] { a1 }, Attack = new[] { a1 }, IdleFrameSeconds = 0.2f, HitFrame = 3 },
                        new KingdomTowerArt.Look { Idle = new[] { a2 }, Attack = new[] { a2 }, IdleFrameSeconds = 0.3f },
                    },
                };

                Assert.That(Shown(entry, 1), Is.SameAs(base0));
                Assert.That(Shown(entry, 2), Is.SameAs(a1));
                Assert.That(Shown(entry, 3), Is.SameAs(a2));
                Assert.That(Shown(entry, 5), Is.SameAs(a2), "Past the last upgrade art the tower keeps it.");
                entry.LookAt(2, out _, out float seconds, out _, out _, out int hit);
                Assert.That(seconds, Is.EqualTo(0.2f));
                Assert.That(hit, Is.EqualTo(3));

                entry.Upgrades = new KingdomTowerArt.Look[0];
                Assert.That(Shown(entry, 3), Is.SameAs(base0), "No upgrade art: the base look.");
            }
            finally
            {
                Object.DestroyImmediate(a2);
                Object.DestroyImmediate(a1);
                Object.DestroyImmediate(base0);
                Object.DestroyImmediate(texture);
            }
        }

        private static Sprite Shown(KingdomTowerArt.Entry entry, int level)
        {
            entry.LookAt(level, out Sprite[] idle, out _, out _, out _, out _);
            return idle[0];
        }

        [Test]
        public void MoundBuildSeconds_IsTheSumOfItsFrames()
        {
            var art = ScriptableObject.CreateInstance<KingdomTowerArt>();
            var texture = new Texture2D(4, 4);
            Sprite frame = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            try
            {
                Assert.That(art.MoundBuildSeconds, Is.EqualTo(0f), "No mound, no build time.");
                art.SetMoundForBuilder(new[] { frame, frame, frame }, new[] { 0.1f, 0.2f, 0.3f }, new[] { frame }, 0.2f);
                Assert.That(art.MoundBuildSeconds, Is.EqualTo(0.6f).Within(1e-5f));
                Assert.That(art.MoundBuildFrameSeconds(1), Is.EqualTo(0.2f).Within(1e-5f));
            }
            finally
            {
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(art);
            }
        }

        [Test]
        public void WithNoKingdomChosen_TheLookIsThePlainSet()
        {
            // A fresh save in memory, at a temp path, stands in for this computer's (which may have a kingdom chosen);
            // the player's save goes back afterwards, unread and untouched.
            FieldInfo fileField = typeof(SaveStore).GetField("s_file", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(fileField, Is.Not.Null, "SaveStore.s_file not found: the test's save swap needs updating.");
            object playersFile = fileField.GetValue(null);
            string tempFolder = Path.Combine(Path.GetTempPath(), "hth-tests-" + Path.GetRandomFileName());
            fileField.SetValue(null, new SaveFile(Path.Combine(tempFolder, SaveStore.FileName)));
            try
            {
                Assert.That(ColonyGrowth.HasChosen, Is.False, "A fresh save has no kingdom chosen.");
                var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
                var tower = AssetDatabase.LoadAssetAtPath<TowerData>($"{TowerDataFolder}/Ant.asset");
                Assert.That(KingdomTowerLook.SetForChosen(roster), Is.SameAs(roster.PlainTowerArt));
                Assert.That(KingdomTowerLook.ForChosen(roster, tower), Is.SameAs(roster.PlainTowerArt.Find(tower)));
            }
            finally
            {
                fileField.SetValue(null, playersFile);
                if (Directory.Exists(tempFolder))
                {
                    Directory.Delete(tempFolder, recursive: true);
                }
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
