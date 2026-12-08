using System.Collections.Generic;
using HoldTheHill.Features.Tutorial;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The lesson text table: every key has its words, the Queen's lines are one short sentence or
    /// two, and everything can be drawn by the kit fonts (printable ASCII only).
    /// </summary>
    public class LessonStringsTests
    {
        private static void AssertPrintable(string text, string what)
        {
            foreach (char c in text)
            {
                Assert.IsTrue(c >= 32 && c <= 126, $"{what} has a character the kit fonts can't draw: '{c}' in \"{text}\"");
            }
        }

        [Test]
        public void EveryKey_IsUnique_AndHasALine()
        {
            var keys = new HashSet<string>();
            Assert.AreEqual(79, LessonStrings.All.Count, "36 lines, 8 coach marks, 35 cards");
            foreach (LessonText text in LessonStrings.All)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(text.Key));
                Assert.IsTrue(keys.Add(text.Key), $"'{text.Key}' is listed twice.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(text.Line), $"'{text.Key}' has no line.");
                Assert.LessOrEqual(text.Line.Length, LessonStrings.MaxLineLength, $"'{text.Key}': {text.Line}");
                AssertPrintable(text.Line, text.Key);
                Assert.IsTrue(LessonStrings.TryGet(text.Key, out LessonText found));
                Assert.AreEqual(text.Line, found.Line);
                Assert.AreEqual(text.Line, LessonStrings.LineFor(text.Key));
            }
        }

        [Test]
        public void EveryCard_HasAName_WhatItDoes_AndATip()
        {
            int cards = 0;
            foreach (LessonText text in LessonStrings.All)
            {
                if (text.Kind != LessonKind.Card)
                {
                    continue;
                }

                cards++;
                Assert.IsFalse(string.IsNullOrWhiteSpace(text.Title), text.Key);
                Assert.IsFalse(string.IsNullOrWhiteSpace(text.What), text.Key);
                Assert.IsFalse(string.IsNullOrWhiteSpace(text.Tip), text.Key);
                AssertPrintable(text.Title + text.What + text.Tip, text.Key);
            }

            Assert.AreEqual(35, cards, "14 enemies, 6 bosses, 9 hazards, 6 power-ups");
        }

        [Test]
        public void EveryDesignKey_IsInTheTable()
        {
            foreach (string key in new[]
                     {
                         // Lines
                         "objective", "place", "place-square", "upgrade", "second-ant", "next-wave", "honeydew", "queen-bar",
                         "wave-pay", "tracker", "scarabs", "sell", "speed", "class-tank", "class-sniper", "too-dear", "roles",
                         "class-assassin", "class-alchemist", "target-order", "class-artificer", "class-knight", "class-monk",
                         "burrow", "unburrow", "forecast", "flyers", "squash", "powerup", "cluster", "class-cleric",
                         "mantis-spawn", "boss", "siege-1", "siege-2", "siege-3",
                         // Coach marks
                         "amber", "kingdoms", "map", "map-reward", "map-distance", "map-thread", "map-border", "moon-open",
                         // Cards: enemies and bosses
                         "enemy-basic", "enemy-scarab", "enemy-rhino", "enemy-rolly", "enemy-wasp", "enemy-silverfish",
                         "enemy-mantis-spawn", "enemy-tick", "enemy-wolf-spider", "enemy-spiderling", "enemy-pond-skater",
                         "enemy-bombardier", "enemy-medic-mite", "enemy-moon-ant", "boss-centipede", "boss-queen-mantis",
                         "boss-stag-beetle", "boss-marsh-toad", "boss-antlion", "boss-moon-queen",
                         // Cards: hazards and power-ups
                         "haz-dust", "haz-pesticide", "haz-stinger", "haz-bird", "haz-gust", "haz-sap", "haz-sun", "haz-eclipse",
                         "haz-pit", "pu-frenzy", "pu-gift", "pu-jelly", "pu-flood", "pu-rain", "pu-shell",
                     })
            {
                Assert.IsTrue(LessonStrings.TryGet(key, out _), $"'{key}' is missing.");
            }
        }

        [Test]
        public void EveryPrefabAndKindName_PointsAtACard()
        {
            Assert.GreaterOrEqual(LessonStrings.KeysByName.Count, 35);
            foreach (KeyValuePair<string, string> pair in LessonStrings.KeysByName)
            {
                Assert.IsTrue(LessonStrings.TryGet(pair.Value, out LessonText text), $"{pair.Key} points at '{pair.Value}', which is missing.");
                Assert.AreEqual(LessonKind.Card, text.Kind, pair.Key);
                Assert.AreEqual(pair.Value, LessonStrings.KeyFor(pair.Key));
                Assert.AreEqual(pair.Value, LessonStrings.KeyFor(pair.Key + "(Clone)"), "an instance's name works too");
            }

            Assert.IsNull(LessonStrings.KeyFor("Enemy_Nobody"));
            Assert.IsNull(LessonStrings.KeyFor(null));
        }

        [Test]
        public void OnlyThePlainBeetle_GetsNoPopUp()
        {
            foreach (LessonText text in LessonStrings.All)
            {
                Assert.AreEqual(text.Key == "enemy-basic", text.Quiet, text.Key);
            }
        }

        [Test]
        public void EveryTooltip_IsOneShortPrintableLine()
        {
            int count = 0;
            foreach (string key in LessonStrings.TooltipKeys)
            {
                count++;
                string tip = LessonStrings.Tooltip(key);
                Assert.IsFalse(string.IsNullOrWhiteSpace(tip), key);
                Assert.LessOrEqual(tip.Length, LessonStrings.MaxLineLength, tip);
                AssertPrintable(tip, key);
            }

            Assert.GreaterOrEqual(count, 20);
            Assert.IsNull(LessonStrings.Tooltip("tip-nothing"));
        }

        [Test]
        public void LossHints_NameTheEnemyThatGotThrough_OrGiveTheDefault()
        {
            Assert.AreEqual(LessonStrings.LossHintDefault, LessonStrings.LossHint(null));
            Assert.AreEqual(LessonStrings.LossHintDefault, LessonStrings.LossHint("Enemy_Nobody"));
            foreach (string enemy in new[]
                     {
                         "Enemy_Scarab", "Enemy_RhinoBeetle", "Enemy_RollyPolly", "Enemy_Wasp", "Enemy_Silverfish",
                         "Enemy_Tick", "Enemy_WolfSpider", "Enemy_PondSkater", "Enemy_Bombardier", "Enemy_MedicMite", "Enemy_MoonAnt",
                     })
            {
                string hint = LessonStrings.LossHint(enemy + "(Clone)");
                Assert.AreNotEqual(LessonStrings.LossHintDefault, hint, enemy);
                Assert.LessOrEqual(hint.Length, LessonStrings.MaxLineLength, hint);
                AssertPrintable(hint, enemy);
            }
        }

        [Test]
        public void EveryTower_HasARole_AndSaysWhetherItHitsFlyers()
        {
            var roles = new HashSet<string>();
            foreach (string tower in new[]
                     {
                         BootCampPlan.Ant, BootCampPlan.BulletAnt, BootCampPlan.CrazyAnt, BootCampPlan.FireAnt,
                         BootCampPlan.SapAnt, BootCampPlan.CarpenterAnt, BootCampPlan.TrapJawAnt, BootCampPlan.MatabeleAnt,
                     })
            {
                Assert.IsFalse(string.IsNullOrEmpty(LessonStrings.TowerRole(tower)), tower);
                Assert.IsTrue(roles.Add(LessonStrings.TowerRole(tower)), $"{tower} shares its role.");
                Assert.IsFalse(string.IsNullOrEmpty(LessonStrings.TowerFlyers(tower)), tower);
            }

            Assert.AreEqual(LessonStrings.HitsFlyersYes, LessonStrings.TowerFlyers(BootCampPlan.BulletAnt));
            Assert.AreEqual(LessonStrings.HitsFlyersNo, LessonStrings.TowerFlyers(BootCampPlan.Ant));
            Assert.IsNull(LessonStrings.TowerRole("Nobody"));
        }

        [Test]
        public void TheShopHover_ShowsRoleAndFlyers_AndALockedCardSaysWhereItIsTaught()
        {
            string hover = TowerCardUI.TooltipFor("Bullet Ant", "Shoots far.", BootCampPlan.BulletAnt);
            StringAssert.Contains("Bullet Ant", hover);
            StringAssert.Contains("Sniper", hover);
            StringAssert.Contains("Shoots far.", hover);
            StringAssert.Contains(LessonStrings.HitsFlyersYes, hover);

            Assert.AreEqual(TowerCardUI.TooltipFor("Mystery", "Does things."), TowerCardUI.TooltipFor("Mystery", "Does things.", "Nobody"),
                "a tower the table doesn't know keeps the plain hover text");

            string locked = TowerCardUI.LockedTooltipFor("Matabele Ant", "Royal Decree");
            StringAssert.Contains(LessonStrings.LockedTag, locked);
            StringAssert.Contains("Taught in Royal Decree", locked);
        }

        [Test]
        public void TheObjective_IsTheDesignLine()
        {
            Assert.AreEqual("Hold the Hill: don't let them reach your Queen", LessonStrings.Objective);
            Assert.AreEqual("Hold 4 waves", LessonStrings.ObjectiveWaves(4));
        }

        [Test]
        public void TheMeadowWaveLines_ReplaceThePlaceholdersAndTheBees()
        {
            var waves = new HashSet<int>();
            foreach ((int wave, string was, string line) in BootCampPlan.MeadowWaveLines)
            {
                waves.Add(wave);
                Assert.IsFalse(line.Contains("Default") || line.Contains("Bees"), line);
                Assert.LessOrEqual(line.Length, LessonStrings.MaxLineLength);
                AssertPrintable(line, "Meadow wave " + wave);
                Assert.AreNotEqual(was, line);
            }

            // 12-08 text pass: waves 2, 3, 5, 6 and 10 got lines that name their bugs too.
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, waves);
        }
    }
}
