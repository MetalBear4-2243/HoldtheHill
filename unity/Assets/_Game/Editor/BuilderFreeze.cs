using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// The builder freeze (owner, 2026-12-08). Scenes and prefabs are hand-edited assets from now on, so a
    /// builder that writes them would overwrite a teammate's hand edit. Every such builder asks
    /// <see cref="Allow"/> first, at its menu item and at its command-line method, and stops when the answer
    /// is no. The override is on purpose only: <c>-hthUnfreezeBuilders</c> on the command line, or "Run it
    /// anyway" in the Editor's dialog (which lasts until the next script reload).
    /// Builders that write only data (balance tables, catalogues, imported art) are not frozen and do not ask.
    /// The list for people: Assets/_Game/Editor/BUILDERS_FROZEN.md. Keep it and <see cref="Frozen"/> in step.
    /// </summary>
    public static class BuilderFreeze
    {
        public const string OverrideFlag = "-hthUnfreezeBuilders";
        public const string DocPath = "Assets/_Game/Editor/BUILDERS_FROZEN.md";

        /// <summary>The last commit whose scenes and prefabs came from the builders.</summary>
        public const string FrozenSince = "65986ee83";

        public enum Verdict
        {
            /// <summary>The command line carries the override flag.</summary>
            AllowedByFlag,
            /// <summary>Someone already chose "Run it anyway" since the last script reload.</summary>
            AllowedThisSession,
            /// <summary>A test asked for it with <see cref="UnfreezeForTests"/>.</summary>
            AllowedForTests,
            /// <summary>Interactive Editor, no override yet: ask.</summary>
            Ask,
            /// <summary>Batch mode without the flag: no.</summary>
            Refused,
        }

        /// <summary>Every frozen builder (its class name) and the authored files it would rewrite.</summary>
        public static readonly IReadOnlyDictionary<string, string> Frozen = new Dictionary<string, string>
        {
            { "AlphaAlignmentBuilder", "Scenes/Bootstrap.unity, Scenes/UI.unity and the L00_TutorialHill and L01_Meadow gameplay scenes" },
            { "AlphaAlmanacBuilder", "Scenes/UI.unity (the Almanac panel)" },
            { "AlphaAudioSetupBuilder", "Scenes/Bootstrap.unity and the Hill01, L00_TutorialHill and L01_Meadow gameplay scenes" },
            { "AlphaBossesBuilder", "Enemy_Centipede.prefab and Enemy_QueenMantis.prefab" },
            { "AlphaCoreLoopBuilder", "Hill01_Gameplay.unity, Enemy_Basic.prefab and the tower prefabs in Features/Towers/Prefabs (Mine_Carpenter.prefab too)" },
            { "AlphaEnemiesBuilder", "the enemy prefabs in Features/Enemies/Prefabs and the L00_TutorialHill and L01_Meadow gameplay scenes" },
            { "AlphaHazardsBuilder", "Scenes/UI.unity, the L00_TutorialHill and L01_Meadow gameplay scenes, Enemy_Wasp.prefab and the Hazard_BirdShadow, Hazard_DiatomaceousEarth, Hazard_PesticideHuman and Hazard_WaspStinger prefabs" },
            { "AlphaHomeAndLevelsBuilder", "Scenes/Bootstrap.unity, Scenes/Home.unity and every listed level's Terrain and Gameplay scenes (copied fresh from the Hill01 template)" },
            { "AlphaHoneydewDropsBuilder", "HoneydewCluster.prefab and the L00_TutorialHill and L01_Meadow gameplay scenes" },
            { "AlphaPlaytestToolsBuilder", "Scenes/Bootstrap.unity, Scenes/UI.unity, the L00_TutorialHill and L01_Meadow gameplay scenes and Enemy_Centipede.prefab" },
            { "AlphaPowerUpsBuilder", "Scenes/UI.unity, the L00_TutorialHill and L01_Meadow gameplay scenes and PowerUp_Pickup.prefab" },
            { "AlphaRunFrameBuilder", "Scenes/UI.unity and Hill01_Gameplay.unity" },
            { "AlphaSellAndHelpBuilder", "Scenes/UI.unity" },
            { "AlphaShopBindingBuilder", "Scenes/UI.unity" },
            { "AlphaSpritesBuilder", "the enemy, tower and shot prefabs (Features/Enemies/Prefabs, Features/Towers/Prefabs)" },
            { "AlphaTowerRolesBuilder", "the tower prefabs in Features/Towers/Prefabs" },
            { "AlphaTowersBuilder", "Scenes/UI.unity and the Hill01, L00_TutorialHill and L01_Meadow gameplay scenes" },
            { "BattlefieldBuilder", "the L10_Field Terrain and Gameplay scenes" },
            { "BetaArtBuilder", "Scenes/UI.unity, every level's gameplay scene (Hill01, L00, L01, B2, B3, B4, L10_Field), the enemy and hazard prefabs, HoneydewCluster.prefab and PowerUp_Pickup.prefab" },
            { "BetaBuildAll", "everything its steps write: Scenes/UI.unity, Scenes/Home.unity, Scenes/WorldMap.unity, Scenes/Bootstrap.unity, every level scene, and the enemy, hazard, tower, siege and tower-card prefabs" },
            { "BetaEconomyBuilder", "L01_Meadow_Gameplay.unity and L10_Field_Gameplay.unity (the Honeydew numbers on their level runs)" },
            { "BetaEnemiesBuilder", "the enemy prefabs in Features/Enemies/Prefabs, Hazard_DiatomaceousEarth.prefab and Hazard_SandPit.prefab" },
            { "BetaHazardsBuilder", "the Beta hazard prefabs (Wind Gust, Sap Drip and its puddle, Sunbeam, Eclipse, Sand Pit, Diatomaceous Earth) and Fx_SapPuddle.prefab" },
            { "BetaSfxBuilder", "Scenes/Bootstrap.unity (the audio manager's clip lists)" },
            { "BootCampBuilder", "the B2_KnowYourAnts, B3_WeatherTheHill and B4_RoyalDecree Terrain and Gameplay scenes, L01_Meadow_Gameplay.unity and Scenes/UI.unity" },
            { "HudLayoutBuilder", "Scenes/UI.unity, TowerCardBase.prefab, TowerList.prefab and the six level gameplay scenes (L00, L01, B2, B3, B4, L10_Field)" },
            { "KingdomSelectBuilder", "Scenes/Home.unity, Scenes/UI.unity, TowerCardBase.prefab and TowerList.prefab" },
            { "KingdomTowerArtBuilder", "the Tower_*.prefab files, TowerCardBase.prefab, TowerList.prefab, Scenes/UI.unity and the Hill01, L00_TutorialHill and L01_Meadow gameplay scenes" },
            { "MapArtBuilder", "the L00_TutorialHill and L01_Meadow Terrain and Gameplay scenes" },
            { "NestHomeBuilder", "Scenes/Home.unity and Scenes/Bootstrap.unity" },
            { "QueenMantisBuilder", "Enemy_QueenMantis.prefab, Enemy_MantisSpawn.prefab, Scenes/Bootstrap.unity and Scenes/UI.unity" },
            { "SettingsMenuBuilder", "VolumeSettingsPanel.prefab, Scenes/Bootstrap.unity, Scenes/Home.unity and Scenes/UI.unity" },
            { "SiegeBuilder", "L10_Field_Gameplay.unity, the Siege_*.prefab defenders and the siege ant prefabs" },
            { "SkillTreeBuilder", "Scenes/Home.unity and Scenes/UI.unity" },
            { "SkillTreeDataBuilder", "Scenes/Bootstrap.unity (and the skill tree data)" },
            { "WorldMapBuilder", "Scenes/WorldMap.unity and Hex_Base.prefab (and the map data in Map_Handmade.asset)" },
        };

        private static bool s_sessionUnfrozen;
        private static int s_testUnfreezes;

        /// <summary>The rule itself, with nothing read from the Editor, so tests can check every case.</summary>
        public static Verdict Decide(IEnumerable<string> commandLine, bool batchMode, bool sessionUnfrozen, bool testUnfrozen)
        {
            if (testUnfrozen) return Verdict.AllowedForTests;
            if (commandLine != null)
            {
                foreach (string arg in commandLine)
                {
                    if (string.Equals(arg, OverrideFlag, StringComparison.OrdinalIgnoreCase)) return Verdict.AllowedByFlag;
                }
            }

            if (sessionUnfrozen) return Verdict.AllowedThisSession;
            return batchMode ? Verdict.Refused : Verdict.Ask;
        }

        /// <summary>What a refused builder logs: who, since when, which files, and how to override.</summary>
        public static string RefusalMessage(string builder)
        {
            string files = Frozen.TryGetValue(builder, out string found) ? found : "authored scenes or prefabs";
            return $"[BuilderFreeze] REFUSED: {builder} is frozen (since {FrozenSince}). It rewrites {files}, which are hand-edited now, " +
                   $"so running it would overwrite a teammate's edit. To run it on purpose pass {OverrideFlag} on the command line, " +
                   $"or use its menu item and choose \"Run it anyway\". See {DocPath}.";
        }

        /// <summary>
        /// True when <paramref name="builder"/> may run. Call it first in every menu item and command-line
        /// method of a builder that writes a scene or a prefab, and return when it says no.
        /// </summary>
        public static bool Allow(string builder)
        {
            Verdict verdict = Decide(Environment.GetCommandLineArgs(), Application.isBatchMode, s_sessionUnfrozen, s_testUnfreezes > 0);
            switch (verdict)
            {
                case Verdict.AllowedByFlag:
                case Verdict.AllowedThisSession:
                case Verdict.AllowedForTests:
                    return true;
                case Verdict.Ask:
                    string files = Frozen.TryGetValue(builder, out string found) ? found : "authored scenes or prefabs";
                    bool yes = EditorUtility.DisplayDialog(
                        "Builders are frozen",
                        $"{builder} rewrites {files}.\n\nThose are hand-edited now. Running it will overwrite any edit made by hand " +
                        $"(yours or a teammate's) since {FrozenSince}.\n\nSee {DocPath}.",
                        "Run it anyway", "Cancel");
                    if (yes)
                    {
                        s_sessionUnfrozen = true;
                        Debug.LogWarning($"[BuilderFreeze] {builder}: unfrozen by hand for this Editor session (until the next script reload).");
                        return true;
                    }

                    Debug.Log($"[BuilderFreeze] {builder}: cancelled, nothing was written.");
                    return false;
                default:
                    Debug.LogError(RefusalMessage(builder));
                    return false;
            }
        }

        /// <summary>For a test that runs a frozen builder on purpose: <c>using (BuilderFreeze.UnfreezeForTests()) { ... }</c>.</summary>
        public static IDisposable UnfreezeForTests()
        {
            s_testUnfreezes++;
            return new TestUnfreeze();
        }

        private sealed class TestUnfreeze : IDisposable
        {
            private bool _done;

            public void Dispose()
            {
                if (_done) return;
                _done = true;
                s_testUnfreezes = Math.Max(0, s_testUnfreezes - 1);
            }
        }
    }
}
