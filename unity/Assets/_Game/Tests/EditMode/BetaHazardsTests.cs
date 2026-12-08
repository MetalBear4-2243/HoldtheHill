using System.Collections.Generic;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>The hazards' rules, their words, the announcer, and the numbers on the new prefabs.</summary>
    public class BetaHazardsTests
    {
        private const string PrefabFolder = "Assets/_Game/Features/Hazards/Prefabs/";

        private static readonly HazardKind[] Kinds = (HazardKind[])System.Enum.GetValues(typeof(HazardKind));

        private readonly List<HazardNotice> _warnings = new List<HazardNotice>();
        private readonly List<HazardNotice> _started = new List<HazardNotice>();

        [SetUp]
        public void SetUp()
        {
            _warnings.Clear();
            _started.Clear();
            HazardAnnouncer.HazardWarning += _warnings.Add;
            HazardAnnouncer.HazardStarted += _started.Add;
        }

        [TearDown]
        public void TearDown()
        {
            HazardAnnouncer.HazardWarning -= _warnings.Add;
            HazardAnnouncer.HazardStarted -= _started.Add;
            Stats.Remove(Eclipse.StatSource);
        }

        [Test]
        public void EveryHazard_HasAName_AnAnswer_AndItsOwnIcon()
        {
            var names = new HashSet<string>();
            var icons = new HashSet<string>();
            foreach (HazardKind kind in Kinds)
            {
                Assert.IsNotEmpty(HazardStrings.Name(kind), kind.ToString());
                Assert.IsTrue(names.Add(HazardStrings.Name(kind)), "two hazards share a name");

                string answer = HazardStrings.Answer(kind);
                Assert.IsNotEmpty(answer, kind.ToString());
                Assert.That(answer.Length, Is.LessThanOrEqualTo(90), "one line: " + answer);

                StringAssert.StartsWith("icon_hazard_", HazardStrings.IconKey(kind));
                Assert.IsTrue(icons.Add(HazardStrings.IconKey(kind)), "two hazards share an icon");
                Assert.IsNotEmpty(HazardStrings.LessonId(kind));
            }
        }

        [Test]
        public void TheWarnings_ThatBurrowingAnswers_SayToBurrow()
        {
            StringAssert.Contains("Press B to burrow", HazardStrings.Answer(HazardKind.Pesticide));
            StringAssert.Contains("Press B to burrow", HazardStrings.Answer(HazardKind.Bird));
            StringAssert.Contains("Press B to burrow", HazardStrings.Answer(HazardKind.WindGust));
            StringAssert.Contains("Burrow", HazardStrings.Answer(HazardKind.SapDrip));
            StringAssert.Contains("Burrow", HazardStrings.Answer(HazardKind.Sunbeam));
            StringAssert.Contains("Burrow", HazardStrings.Answer(HazardKind.SandPit));
            // No dodge for these two, so the line must not promise one. Dust says burrowing doesn't help (12-08):
            // players who just learned B would press it.
            StringAssert.DoesNotContain("urrow", HazardStrings.Answer(HazardKind.Eclipse));
            StringAssert.DoesNotContain("Press B", HazardStrings.Answer(HazardKind.Dust));
            StringAssert.Contains("even burrowed", HazardStrings.Answer(HazardKind.Dust));
        }

        [Test]
        public void Announcer_Warn_RaisesTheWarning_WithNameAnswerSecondsAndIcon()
        {
            HazardAnnouncer.Warn(HazardKind.WindGust, 2f, new Vector3(1f, 2f, 0f));

            Assert.AreEqual(1, _warnings.Count);
            Assert.AreEqual(0, _started.Count);
            HazardNotice notice = _warnings[0];
            Assert.AreEqual(HazardKind.WindGust, notice.Kind);
            Assert.AreEqual("Wind Gust", notice.Name);
            Assert.AreEqual(HazardStrings.Answer(HazardKind.WindGust), notice.Answer);
            Assert.AreEqual(2f, notice.SecondsUntilHit);
            Assert.AreEqual("icon_hazard_gust", notice.IconKey);
            Assert.AreEqual(new Vector3(1f, 2f, 0f), notice.Position);
        }

        [Test]
        public void Announcer_Start_RaisesStarted_WithNoSecondsLeft()
        {
            HazardAnnouncer.Start(HazardKind.Eclipse, Vector3.zero);

            Assert.AreEqual(0, _warnings.Count);
            Assert.AreEqual(1, _started.Count);
            Assert.AreEqual(HazardKind.Eclipse, _started[0].Kind);
            Assert.AreEqual(0f, _started[0].SecondsUntilHit);
        }

        [Test]
        public void Notice_NeverCountsBelowZero()
        {
            Assert.AreEqual(0f, new HazardNotice(HazardKind.Dust, -3f, Vector3.zero).SecondsUntilHit);
        }

        [Test]
        public void Banner_NamesTheHazard_CountsDown_AndCarriesTheAnswer()
        {
            string coming = HazardWarningBanner.TextFor("Poison cloud", "Press B to burrow.", 3);
            StringAssert.Contains("Poison cloud in 3 s", coming);
            StringAssert.Contains("Press B to burrow.", coming);

            string landed = HazardWarningBanner.TextFor("Poison cloud", "Press B to burrow.", 0);
            StringAssert.Contains("Poison cloud!", landed);
            StringAssert.DoesNotContain(" in 0 s", landed);
        }

        [Test]
        public void Banner_DoesNotRepeatTheSameHazard_RightAway()
        {
            Assert.IsTrue(HazardWarningBanner.MayShow(now: 5f, lastShown: -1f), "never shown");
            Assert.IsFalse(HazardWarningBanner.MayShow(now: 5f, lastShown: 4f), "a stream of stingers is one warning");
            Assert.IsTrue(HazardWarningBanner.MayShow(now: 4f + HazardWarningBanner.RepeatSeconds, lastShown: 4f));
        }

        [Test]
        public void WindGust_CatchesOnlyWhatIsInItsBand()
        {
            Assert.IsTrue(WindGust.InBand(1f, 1f, 1.5f));
            Assert.IsTrue(WindGust.InBand(2.5f, 1f, 1.5f), "the band's edge is in");
            Assert.IsTrue(WindGust.InBand(-0.5f, 1f, 1.5f));
            Assert.IsFalse(WindGust.InBand(2.6f, 1f, 1.5f));
            Assert.IsFalse(WindGust.InBand(-0.6f, 1f, 1.5f));
        }

        [Test]
        public void Eclipse_ShortensEveryTowersReach_ThroughTheStatBook()
        {
            Assert.AreEqual(3f, Eclipse.Shortened(4f, 0.75f), 1e-5f);

            // Other sources may already sit in the book; the eclipse multiplies whatever is there.
            float reachBefore = Stats.Get(StatId.TowerRange, 4f, "Tower_Ant");
            float damageBefore = Stats.Get(StatId.TowerDamage, 10f);

            Stats.Set(Eclipse.StatSource, new[] { new StatModifier(StatId.TowerRange, ModOp.Multiply, 0.75f) });
            Assert.AreEqual(reachBefore * 0.75f, Stats.Get(StatId.TowerRange, 4f, "Tower_Ant"), 1e-4f);
            Assert.AreEqual(damageBefore, Stats.Get(StatId.TowerDamage, 10f), "only reach is touched");

            Stats.Remove(Eclipse.StatSource);
            Assert.AreEqual(reachBefore, Stats.Get(StatId.TowerRange, 4f, "Tower_Ant"), 1e-4f, "reach is back when the eclipse passes");
        }

        [Test]
        public void Sunbeam_StaysPutWhileItSettles_ThenDrifts()
        {
            var start = new Vector2(-2f, 1f);
            var drift = new Vector2(0.8f, 0f);

            Assert.AreEqual(start, DiatomaceousEarth.DriftedPosition(start, drift, 1f, 2f), "still settling");
            Assert.AreEqual(start, DiatomaceousEarth.DriftedPosition(start, drift, 2f, 2f));
            Vector2 later = DiatomaceousEarth.DriftedPosition(start, drift, 7f, 2f);
            Assert.AreEqual(2f, later.x, 1e-5f, "five seconds at 0.8 a second");
            Assert.AreEqual(1f, later.y, 1e-5f);
        }

        [Test]
        public void APatch_SparesABurrowedTower_OnlyWhenToldTo()
        {
            Assert.IsTrue(DiatomaceousEarth.StunsTower(towerBurrowed: false, sparesBurrowed: false));
            Assert.IsTrue(DiatomaceousEarth.StunsTower(towerBurrowed: true, sparesBurrowed: false), "dust stuns as it always did");
            Assert.IsTrue(DiatomaceousEarth.StunsTower(towerBurrowed: false, sparesBurrowed: true));
            Assert.IsFalse(DiatomaceousEarth.StunsTower(towerBurrowed: true, sparesBurrowed: true), "burrow under the Sunbeam");
        }

        [Test]
        public void NewPrefabs_Exist_WithTheDesignNumbers()
        {
            SerializedObject gust = Prefab<WindGust>("Hazard_WindGust");
            Assert.AreEqual(2f, gust.FindProperty("_warningSeconds").floatValue);
            Assert.AreEqual(1.5f, gust.FindProperty("_bandHalfHeight").floatValue);
            Assert.AreEqual(1.5f, gust.FindProperty("_knockback").floatValue);
            Assert.AreEqual(5f, gust.FindProperty("_missSeconds").floatValue);
            Assert.IsNotNull(gust.FindProperty("_band").objectReferenceValue, "Wind Gust has no picture");

            SerializedObject drip = Prefab<SapDrip>("Hazard_SapDrip");
            Assert.AreEqual(2f, drip.FindProperty("_warningSeconds").floatValue);
            Assert.AreEqual(0.8f, drip.FindProperty("_towerRadius").floatValue);
            Assert.AreEqual(3f, drip.FindProperty("_gumSeconds").floatValue);
            Assert.IsNotNull(drip.FindProperty("_shadow").objectReferenceValue, "Sap Drip has no shadow");
            var puddle = drip.FindProperty("_puddlePrefab").objectReferenceValue as GameObject;
            Assert.IsNotNull(puddle, "Sap Drip leaves no puddle");
            var puddleSo = new SerializedObject(puddle.GetComponent<SapPuddle>());
            Assert.AreEqual(10f, puddleSo.FindProperty("_seconds").floatValue, "the drip's puddle slows for 10 s");

            SerializedObject sun = Prefab<DiatomaceousEarth>("Hazard_Sunbeam");
            Assert.AreEqual((int)HazardKind.Sunbeam, sun.FindProperty("_kind").enumValueIndex);
            Assert.AreEqual(0.9f, sun.FindProperty("_radius").floatValue);
            Assert.AreEqual(2f, sun.FindProperty("_settleSeconds").floatValue);
            Assert.AreEqual(8f, sun.FindProperty("_duration").floatValue);
            Assert.AreEqual(0.5f, sun.FindProperty("_tickInterval").floatValue);
            Assert.AreEqual(6f, sun.FindProperty("_damagePerTick").floatValue);
            Assert.AreEqual(new Vector2(0.8f, 0f), sun.FindProperty("_drift").vector2Value);
            Assert.IsTrue(sun.FindProperty("_sparesBurrowed").boolValue);

            SerializedObject pit = Prefab<DiatomaceousEarth>("Hazard_SandPit");
            Assert.AreEqual((int)HazardKind.SandPit, pit.FindProperty("_kind").enumValueIndex);
            Assert.AreEqual(1.3f, pit.FindProperty("_radius").floatValue);
            Assert.AreEqual(8f, pit.FindProperty("_duration").floatValue);
            Assert.AreEqual(0f, pit.FindProperty("_damagePerTick").floatValue, "the pit only stuns");

            SerializedObject eclipse = Prefab<Eclipse>("Hazard_Eclipse");
            Assert.AreEqual(3f, eclipse.FindProperty("_warningSeconds").floatValue);
            Assert.AreEqual(8f, eclipse.FindProperty("_duration").floatValue);
            Assert.AreEqual(0.75f, eclipse.FindProperty("_rangeFactor").floatValue);
            Assert.IsNotNull(eclipse.FindProperty("_veil").objectReferenceValue, "Eclipse has no veil");
        }

        [Test]
        public void TheOldDustPatch_IsStillDust_AndLiesStill()
        {
            SerializedObject dust = Prefab<DiatomaceousEarth>("Hazard_DiatomaceousEarth");
            Assert.AreEqual((int)HazardKind.Dust, dust.FindProperty("_kind").enumValueIndex);
            Assert.AreEqual(Vector2.zero, dust.FindProperty("_drift").vector2Value);
            Assert.IsFalse(dust.FindProperty("_sparesBurrowed").boolValue);
        }

        private static SerializedObject Prefab<T>(string name) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab");
            Assert.IsNotNull(prefab, name + ".prefab is missing; run Tools > Hold the Hill > Beta > Build Hazards.");
            T component = prefab.GetComponent<T>();
            Assert.IsNotNull(component, name + " has no " + typeof(T).Name);
            return new SerializedObject(component);
        }
    }
}
