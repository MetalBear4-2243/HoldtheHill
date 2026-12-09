using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The battle UI's kingdom theme (FX3, 12-08). With no kingdom chosen every battle wears the plain kit
    /// (coordinator call, for Nilly to overturn), and each battle reads the kit afresh: the battle UI stays loaded
    /// between battles, and a kit from an earlier scene (the World Map's plain kit, or a kingdom no longer chosen)
    /// used to carry over.
    /// </summary>
    public class KingdomThemeSourcePlayTests
    {
        private readonly List<Object> _made = new List<Object>();
        private string _chosenBefore;
        private KingdomUiKit _themeBefore;

        [SetUp]
        public void SetUp()
        {
            // The run's own save (PlayModeSaveFolder): no kingdom chosen for these tests, put back afterwards.
            _chosenBefore = SaveStore.Data.chosenKingdom;
            SaveStore.Data.chosenKingdom = "";
            _themeBefore = KingdomTheme.Current;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                if (made != null)
                {
                    Object.Destroy(made);
                }
            }

            _made.Clear();
            SaveStore.Data.chosenKingdom = _chosenBefore;
            KingdomTheme.Set(_themeBefore);
        }

#if UNITY_EDITOR
        [Test]
        public void TheBattleUi_WearsThePlainKit_WithNoKingdomChosen()
        {
            string meta = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "_Game/Features/Kingdoms/Scripts/KingdomThemeSource.cs.meta"));
            string guid = meta.Split('\n').First(line => line.StartsWith("guid:")).Substring(5).Trim();
            string scene = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "_Game/Scenes/UI.unity"));
            string[] sources = scene.Split(new[] { "\n--- !u!" }, StringSplitOptions.None)
                .Where(block => block.Contains("guid: " + guid)).ToArray();

            Assert.AreEqual(1, sources.Length, "The battle UI has one KingdomThemeSource, on its canvas.");
            StringAssert.Contains("_plainWhenNone: 1", sources[0],
                "With no kingdom chosen the battle UI wears the plain kit, as the World Map does (rerun BetaBuildAll).");
        }
#endif

        [Test]
        public void EachBattleStart_ReadsTheKitAfresh_SoNoKitCarriesOver()
        {
            var plain = Make(ScriptableObject.CreateInstance<KingdomUiKit>());
            var earlier = Make(ScriptableObject.CreateInstance<KingdomUiKit>());
            var roster = Make(ScriptableObject.CreateInstance<KingdomRoster>());
            SetField(roster, "_plainKit", plain);

            var go = Make(new GameObject("Battle UI Theme"));
            go.SetActive(false);
            var source = go.AddComponent<KingdomThemeSource>();
            SetField(source, "_roster", roster);
            SetField(source, "_plainWhenNone", true);
            go.SetActive(true);
            Assert.AreSame(plain, KingdomTheme.Current, "With no kingdom chosen the battle UI wears the plain kit.");

            // An earlier scene left its own kit on: the World Map's, or a kingdom chosen then and cleared since.
            KingdomTheme.Set(earlier);
            Delegate listener = RunStartedListeners().FirstOrDefault(d => ReferenceEquals(d.Target, source));
            Assert.IsNotNull(listener, "The theme source listens for each battle's start (LevelRun.Started).");
            listener.DynamicInvoke(new object[] { null });
            Assert.AreSame(plain, KingdomTheme.Current, "A new battle reads the kit afresh: the earlier scene's kit is gone.");

            go.SetActive(false);
            Assert.IsFalse(RunStartedListeners().Any(d => ReferenceEquals(d.Target, source)), "A disabled source stops listening.");
        }

        private T Make<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        private static Delegate[] RunStartedListeners()
        {
            FieldInfo field = typeof(LevelRun).GetField(nameof(LevelRun.Started), BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "LevelRun.Started's field not found: the test needs updating.");
            return field.GetValue(null) is Delegate started ? started.GetInvocationList() : Array.Empty<Delegate>();
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name}.{name} not found: the test needs updating.");
            field.SetValue(target, value);
        }
    }
}
