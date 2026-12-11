using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HoldTheHill.EditorTools;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The builder freeze (owner, 2026-12-08): a builder that writes a scene or a prefab refuses to run unless
    /// it is overridden on purpose. See Assets/_Game/Editor/BUILDERS_FROZEN.md.
    /// </summary>
    public class BuilderFreezeTests
    {
        private static readonly string[] NoArgs = { "Unity.exe", "-batchmode", "-executeMethod", "X.Y" };
        private static readonly string[] WithFlag = { "Unity.exe", "-batchmode", BuilderFreeze.OverrideFlag, "-executeMethod", "X.Y" };

        private static string EditorFolder => Path.Combine(Application.dataPath, "_Game", "Editor");
        private static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        [Test]
        public void BatchMode_WithoutTheFlag_IsRefused()
        {
            Assert.AreEqual(BuilderFreeze.Verdict.Refused, BuilderFreeze.Decide(NoArgs, batchMode: true, sessionUnfrozen: false, testUnfrozen: false));
            Assert.AreEqual(BuilderFreeze.Verdict.Refused, BuilderFreeze.Decide(null, batchMode: true, sessionUnfrozen: false, testUnfrozen: false));
        }

        [Test]
        public void TheFlag_Allows_InBatchAndInTheEditor_WhateverItsCase()
        {
            Assert.AreEqual(BuilderFreeze.Verdict.AllowedByFlag, BuilderFreeze.Decide(WithFlag, true, false, false));
            Assert.AreEqual(BuilderFreeze.Verdict.AllowedByFlag, BuilderFreeze.Decide(WithFlag, false, false, false));
            Assert.AreEqual(BuilderFreeze.Verdict.AllowedByFlag, BuilderFreeze.Decide(new[] { "-HTHUNFREEZEBUILDERS" }, true, false, false));
            Assert.AreEqual("-hthUnfreezeBuilders", BuilderFreeze.OverrideFlag);
        }

        [Test]
        public void ALookAlikeFlag_DoesNotAllow()
        {
            Assert.AreEqual(BuilderFreeze.Verdict.Refused, BuilderFreeze.Decide(new[] { "-hthUnfreeze", "hthUnfreezeBuilders", "-hthUnfreezeBuildersNow" }, true, false, false));
        }

        [Test]
        public void TheInteractiveEditor_Asks_UntilSomeoneSaidYesThisSession()
        {
            Assert.AreEqual(BuilderFreeze.Verdict.Ask, BuilderFreeze.Decide(new[] { "Unity.exe" }, batchMode: false, sessionUnfrozen: false, testUnfrozen: false));
            Assert.AreEqual(BuilderFreeze.Verdict.AllowedThisSession, BuilderFreeze.Decide(new[] { "Unity.exe" }, false, sessionUnfrozen: true, testUnfrozen: false));
        }

        [Test]
        public void ATestThatAsks_IsAllowed()
        {
            Assert.AreEqual(BuilderFreeze.Verdict.AllowedForTests, BuilderFreeze.Decide(NoArgs, true, false, testUnfrozen: true));
        }

        [Test]
        public void TheRefusal_SaysWho_WhichFiles_AndHowToOverride()
        {
            string message = BuilderFreeze.RefusalMessage("HudLayoutBuilder");
            StringAssert.Contains("REFUSED", message);
            StringAssert.Contains("HudLayoutBuilder", message);
            StringAssert.Contains("Scenes/UI.unity", message);
            StringAssert.Contains(BuilderFreeze.OverrideFlag, message);
            StringAssert.Contains(BuilderFreeze.DocPath, message);
            StringAssert.Contains(BuilderFreeze.FrozenSince, message);
            StringAssert.Contains("authored scenes or prefabs", BuilderFreeze.RefusalMessage("SomeNewBuilder"));
        }

        // Runs the real gate. Only in a batch run without the flag: in a window it would open the dialog.
        [Test]
        public void Allow_RefusesAndLogsWhy_AndATestCanUnfreezeOnPurpose()
        {
            if (!Application.isBatchMode || Environment.GetCommandLineArgs().Contains(BuilderFreeze.OverrideFlag, StringComparer.OrdinalIgnoreCase))
            {
                Assert.Ignore("Needs a batch run without " + BuilderFreeze.OverrideFlag + ".");
            }

            LogAssert.Expect(LogType.Error, new Regex(@"\[BuilderFreeze\] REFUSED: SiegeBuilder is frozen"));
            Assert.IsFalse(BuilderFreeze.Allow("SiegeBuilder"));

            using (BuilderFreeze.UnfreezeForTests())
            {
                Assert.IsTrue(BuilderFreeze.Allow("SiegeBuilder"));
                using (BuilderFreeze.UnfreezeForTests())
                {
                    Assert.IsTrue(BuilderFreeze.Allow("SiegeBuilder"));
                }

                Assert.IsTrue(BuilderFreeze.Allow("SiegeBuilder"), "the outer scope still holds");
            }

            LogAssert.Expect(LogType.Error, new Regex(@"\[BuilderFreeze\] REFUSED: SiegeBuilder is frozen"));
            Assert.IsFalse(BuilderFreeze.Allow("SiegeBuilder"), "frozen again after the scope");
        }

        [Test]
        public void EveryFrozenName_IsARealBuilder()
        {
            Assert.That(BuilderFreeze.Frozen.Count, Is.GreaterThanOrEqualTo(36));
            foreach (string name in BuilderFreeze.Frozen.Keys)
            {
                Assert.IsNotNull(typeof(BuilderFreeze).Assembly.GetType("HoldTheHill.EditorTools." + name), name + " is not a class in the editor tools");
                Assert.That(BuilderFreeze.Frozen[name], Is.Not.Empty, name);
            }
        }

        private static readonly Regex Writes = new Regex(@"SaveScene|SaveOpenScenes|SaveAsPrefabAsset|SavePrefabAsset|LoadPrefabContents|EditPrefabContentsScope");
        private static readonly Regex Entry = new Regex(@"\[MenuItem\(|public static void \w*CommandLine\w*\(");

        // A new builder that writes a scene or a prefab must join the freeze: this is what catches it.
        [Test]
        public void EveryBuilderThatWritesAScenesOrAPrefab_IsFrozen_AndAsksAtEveryEntryPoint()
        {
            foreach (string path in Directory.GetFiles(EditorFolder, "*.cs"))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                string source = File.ReadAllText(path);
                bool frozen = BuilderFreeze.Frozen.ContainsKey(name);
                if (name == nameof(BuilderFreeze)) continue;

                if (!frozen)
                {
                    bool writes = Writes.IsMatch(source) && Entry.IsMatch(source);
                    Assert.IsFalse(writes, $"{name} has a menu item or a command-line method and writes a scene or a prefab: add it to BuilderFreeze.Frozen, guard it, and list it in BUILDERS_FROZEN.md");
                    StringAssert.DoesNotContain("BuilderFreeze.Allow(", source, name + " asks the freeze but is not in the list");
                    continue;
                }

                int entries = Entry.Matches(source).Count;
                int asks = Regex.Matches(source, @"BuilderFreeze\.Allow\(nameof\(" + name + @"\)\)").Count;
                Assert.That(entries, Is.GreaterThan(0), name + " has an entry point");
                Assert.AreEqual(entries, asks, $"{name}: every menu item and command-line method asks BuilderFreeze.Allow first");
            }
        }

        [Test]
        public void TheDoc_NamesEveryFrozenBuilder_AndTheRepoPointsAtIt()
        {
            string doc = File.ReadAllText(Path.Combine(EditorFolder, "BUILDERS_FROZEN.md"));
            foreach (string name in BuilderFreeze.Frozen.Keys)
            {
                StringAssert.Contains("`" + name + "`", doc, name + " is missing from BUILDERS_FROZEN.md");
            }

            StringAssert.Contains(BuilderFreeze.OverrideFlag, doc);
            StringAssert.Contains(BuilderFreeze.FrozenSince, doc);
            StringAssert.Contains("BUILDERS_FROZEN.md", File.ReadAllText(Path.Combine(RepoRoot, "README.md")));
            StringAssert.Contains("BUILDERS_FROZEN.md", File.ReadAllText(Path.Combine(RepoRoot, "CLAUDE.md")));
        }
    }
}
