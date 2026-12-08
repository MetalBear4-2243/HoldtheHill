using System.Collections.Generic;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>The six power-ups: their words, their gates, their data asset and the Hard Shell rule on a tower.</summary>
    public class BetaPowerUpsTests
    {
        private const string SettingsPath = "Assets/_Game/Features/PowerUps/Data/PowerUpSettings.asset";

        private static readonly PowerUpKind[] Kinds = (PowerUpKind[])System.Enum.GetValues(typeof(PowerUpKind));

        [TearDown]
        public void TearDown()
        {
            PowerUpTeaching.IsTaught = null;
            PowerUpTeaching.FightAllows = null;
            Tower.HazardImmuneUntil = 0f;
        }

        [Test]
        public void EveryPowerUp_HasAName_ADescription_AndArtKeys()
        {
            var names = new HashSet<string>();
            var icons = new HashSet<string>();
            foreach (PowerUpKind kind in Kinds)
            {
                string name = PowerUpStrings.Name(kind);
                Assert.IsNotEmpty(name, kind.ToString());
                Assert.That(name.Split(' ').Length, Is.LessThanOrEqualTo(2), "two words at most: " + name);
                Assert.IsTrue(names.Add(name), "two power-ups share the name " + name);

                string description = PowerUpStrings.Description(kind, null);
                Assert.IsNotEmpty(description, kind.ToString());
                Assert.That(description.Length, Is.LessThanOrEqualTo(90), "one line: " + description);
                Assert.IsFalse(description.Contains("\n"), "one line: " + description);

                Assert.IsNotEmpty(PowerUpStrings.Used(kind, null), kind.ToString());
                Assert.IsTrue(icons.Add(PowerUpStrings.IconKey(kind)));
                StringAssert.StartsWith("icon_powerup_", PowerUpStrings.IconKey(kind));
                StringAssert.StartsWith("pickup_", PowerUpStrings.PickupKey(kind));
                StringAssert.Contains(PowerUpStrings.ClickToCollect, PowerUpStrings.DropTag(kind));
                StringAssert.Contains(name, PowerUpStrings.DropTag(kind));
            }
        }

        [Test]
        public void Descriptions_CarryTheSettingsNumbers()
        {
            var settings = ScriptableObject.CreateInstance<PowerUpSettings>();
            settings.JellyHeal = 35f;
            settings.RainDamage = 44f;
            settings.ShellDuration = 7f;
            settings.FloodSlow = 0.25f;

            StringAssert.Contains("35", PowerUpStrings.Description(PowerUpKind.RoyalJelly, settings));
            StringAssert.Contains("44", PowerUpStrings.Description(PowerUpKind.AcidRain, settings));
            StringAssert.Contains("7 s", PowerUpStrings.Description(PowerUpKind.HardShell, settings));
            StringAssert.Contains("75%", PowerUpStrings.Description(PowerUpKind.StickyFlood, settings));

            Object.DestroyImmediate(settings);
        }

        [Test]
        public void Teaching_AllowsEverything_UntilSomeoneSaysOtherwise()
        {
            foreach (PowerUpKind kind in Kinds)
            {
                Assert.IsTrue(PowerUpTeaching.Allows(kind), kind.ToString());
            }
        }

        [Test]
        public void Teaching_AKindDrops_OnlyWhenTaughtAndAllowedByTheFight()
        {
            PowerUpTeaching.IsTaught = kind => kind != PowerUpKind.AcidRain;
            Assert.IsFalse(PowerUpTeaching.Allows(PowerUpKind.AcidRain));
            Assert.IsTrue(PowerUpTeaching.Allows(PowerUpKind.RoyalJelly));

            PowerUpTeaching.FightAllows = kind => PowerUpTeaching.AllowedInWedge(kind, 2);
            Assert.IsTrue(PowerUpTeaching.Allows(PowerUpKind.RoyalJelly), "Jelly opens in wedge 2");
            Assert.IsTrue(PowerUpTeaching.Allows(PowerUpKind.HardShell), "Shell opens in wedge 2, the first fight with a hazard");
            Assert.IsFalse(PowerUpTeaching.Allows(PowerUpKind.StickyFlood), "Flood opens in wedge 3");
            Assert.IsFalse(PowerUpTeaching.Allows(PowerUpKind.AcidRain), "untaught, whatever the wedge");
        }

        [Test]
        public void Teaching_FirstWedges_FollowTheDesign()
        {
            Assert.AreEqual(1, PowerUpTeaching.FirstWedge(PowerUpKind.SwarmFrenzy));
            Assert.AreEqual(1, PowerUpTeaching.FirstWedge(PowerUpKind.RoyalGift));
            Assert.AreEqual(2, PowerUpTeaching.FirstWedge(PowerUpKind.RoyalJelly));
            Assert.AreEqual(3, PowerUpTeaching.FirstWedge(PowerUpKind.StickyFlood));
            Assert.AreEqual(4, PowerUpTeaching.FirstWedge(PowerUpKind.AcidRain));
            Assert.AreEqual(2, PowerUpTeaching.FirstWedge(PowerUpKind.HardShell));
            Assert.IsFalse(PowerUpTeaching.AllowedInWedge(PowerUpKind.AcidRain, 3));
            Assert.IsTrue(PowerUpTeaching.AllowedInWedge(PowerUpKind.AcidRain, 4));
        }

        [Test]
        public void TheDropTable_WithTheTaughtGate_NeverDropsAnUntaughtKind()
        {
            float[] weights = { 1f, 1f, 1f, 1f, 0.8f, 0.8f };
            // Boot Camp B4: only the two old ones have been taught.
            PowerUpTeaching.IsTaught = kind => kind == PowerUpKind.SwarmFrenzy || kind == PowerUpKind.RoyalGift;
            var random = new System.Random(20261208);
            int frenzy = 0;
            int gift = 0;
            for (int i = 0; i < 4000; i++)
            {
                if (!PowerUpRule.RollDrop(random.NextDouble(), 0.25f, weights, PowerUpTeaching.Allows, out PowerUpKind kind))
                {
                    continue;
                }

                Assert.That(kind, Is.EqualTo(PowerUpKind.SwarmFrenzy).Or.EqualTo(PowerUpKind.RoyalGift));
                if (kind == PowerUpKind.SwarmFrenzy) frenzy++; else gift++;
            }

            Assert.That(frenzy + gift, Is.InRange(900, 1100), "a quarter of 4000 kills still drop");
            Assert.That(frenzy, Is.InRange(420, 580), "the two taught kinds share the drops evenly");
        }

        [Test]
        public void HardShell_KeepsStunAndMissOffATower_UntilItEnds()
        {
            var go = new GameObject("Tower");
            Tower tower = go.AddComponent<Tower>();
            try
            {
                Tower.HazardImmuneUntil = Time.time + 10f;
                Assert.IsTrue(Tower.HazardImmune);
                tower.Stun(4f);
                tower.Miss(4f);
                Assert.IsFalse(tower.IsStunned, "a shelled tower is not stunned");
                Assert.IsFalse(tower.IsMissing, "a shelled tower does not miss");

                Tower.HazardImmuneUntil = 0f;
                Assert.IsFalse(Tower.HazardImmune);
                tower.Miss(4f);
                Assert.IsTrue(tower.IsMissing, "with the shell gone the hazard lands again");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SettingsAsset_HoldsTheBetaNumbers_AndALookForEveryKind()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PowerUpSettings>(SettingsPath);
            Assert.IsNotNull(settings, SettingsPath);

            Assert.AreEqual(0.06f, settings.DropChance, 1e-4f, "drop chance of the balance pass");
            CollectionAssert.AreEqual(new[] { 1f, 1f, 1f, 1f, 0.8f, 0.8f }, settings.Weights);
            Assert.AreEqual(20f, settings.JellyHeal);
            Assert.AreEqual(0.5f, settings.FloodSlow);
            Assert.AreEqual(6f, settings.FloodDuration);
            Assert.AreEqual(30f, settings.RainDamage);
            Assert.AreEqual(10f, settings.ShellDuration);
            Assert.AreEqual(2f, settings.FrenzyFireRateFactor);
            Assert.AreEqual(6f, settings.FrenzyDuration, "BAL2 balance pass: 10 -> 6 s");

            foreach (PowerUpKind kind in Kinds)
            {
                Assert.IsNotNull(settings.LookFor(kind), "no look for " + kind);
                Assert.IsNotNull(settings.IconFor(kind), "no HUD icon for " + kind);
                Assert.IsNotNull(settings.PickupFor(kind), "no drop sprite for " + kind);
                Assert.IsNotNull(settings.FxFor(kind), "no use effect sprite for " + kind);
            }
        }

        [Test]
        public void SlotLabel_ShowsNameAndDescription_AndTheRunningCountdowns()
        {
            string held = PowerUpSlotPanel.HeldLabel(PowerUpKind.RoyalJelly, null, hovered: false);
            StringAssert.Contains("Royal Jelly", held);
            StringAssert.Contains(PowerUpStrings.Description(PowerUpKind.RoyalJelly, null), held);
            StringAssert.DoesNotContain(PowerUpStrings.ClickToUse, held);
            StringAssert.Contains(PowerUpStrings.ClickToUse, PowerUpSlotPanel.HeldLabel(PowerUpKind.RoyalJelly, null, hovered: true));

            Assert.AreEqual("Frenzy 3 s", PowerUpSlotPanel.RunningLabel(2.2f, 0f));
            Assert.AreEqual("Hard Shell 10 s", PowerUpSlotPanel.RunningLabel(0f, 9.5f));
            Assert.AreEqual("Frenzy 1 s\nHard Shell 2 s", PowerUpSlotPanel.RunningLabel(0.4f, 1.5f));
            Assert.AreEqual(UiStrings.PowerUpEmpty, PowerUpSlotPanel.RunningLabel(0f, 0f));

            StringAssert.StartsWith("Acid Rain: ", PowerUpSlotPanel.HoverTextFor(PowerUpKind.AcidRain, null));
            Assert.AreEqual(UiStrings.PowerUpEmpty, PowerUpSlotPanel.HoverTextFor(null, null));
        }
    }
}
