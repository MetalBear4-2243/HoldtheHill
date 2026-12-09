using System;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Rebuilds everything the Beta build generates, in the one order that works. Each step is another
    /// builder's own batch entry; this file only fixes their order:
    /// <list type="number">
    /// <item><see cref="BetaEconomyBuilder"/>: the pay per wave and the Meadow's starting Honeydew (DESIGN 9.1).</item>
    /// <item><see cref="BetaPowerUpsBuilder"/>: the six power-ups' numbers and looks in PowerUpSettings.</item>
    /// <item><see cref="BetaHazardsBuilder"/>: the five Beta hazard prefabs (only the missing ones). Before the
    /// enemies, because the Antlion is linked to <c>Hazard_SandPit</c> by path.</item>
    /// <item><see cref="BetaEnemiesBuilder"/>: the eleven Beta enemy and boss prefabs, and the boss health numbers.</item>
    /// <item><see cref="BattlefieldBuilder"/>: the battlefield assets and the L10_Field scene pair.</item>
    /// <item><see cref="BootCampBuilder"/>: Boot Camp B1 to B4 (waves, hazards, lessons, level wiring), the lesson UI
    /// in the UI scene, and the Almanac pages for hazards, power-ups and the Beta enemies. After the enemies,
    /// hazards and power-ups, because it reads their prefabs and settings.</item>
    /// <item><see cref="WorldMapBuilder"/>: the campaign map (regions, buffs, layout, hex prefab, World Map scene).
    /// After the enemies, hazards and Boot Camp, because its region rosters name their prefabs and its scene
    /// carries the lesson coach mark.</item>
    /// <item><see cref="NestHomeBuilder"/>: the Home scene, for one Map Room pin per level of the level list.</item>
    /// <item><see cref="BetaArtBuilder"/>: the Beta art on the enemies, bosses, hazards, power-ups and Honeydew drops,
    /// the two hills in every level, the rail icons and the battle-feel pieces. After everything it dresses exists. The Almanac pages
    /// (step 5) read their icons from the prefabs, so they are written once more right after this step.</item>
    /// <item><see cref="HudLayoutBuilder"/>: LAST. It is the only builder that places HUD pieces; it remakes the bars
    /// and rails, puts the tooltips back on them, and sets every battle camera to the map window.</item>
    /// </list>
    /// Not in the list on purpose: <c>KingdomSelectBuilder</c> (its full run regenerates every kingdom's art; it
    /// ends with HudLayoutBuilder itself), <c>SkillTreeBuilder</c> and
    /// <c>SettingsMenuBuilder</c> (nothing in the Beta packages changes what they write).
    /// </summary>
    internal static class BetaBuildAll
    {
        [MenuItem("Tools/Hold the Hill/Beta/Build Everything (canonical order)")]
        private static void BuildMenu()
        {
            if (!BuilderFreeze.Allow(nameof(BetaBuildAll)))
            {
                return;
            }

            if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Build();
            }
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.BetaBuildAll.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(BetaBuildAll)))
            {
                return;
            }

            Build();
        }

        private static void Build()
        {
            // First, so Boot Camp's "wave pay" lesson (step 5) reads the new pay.
            Step("0/9 economy numbers (wave pay, Meadow start)", BetaEconomyBuilder.BuildFromCommandLine);
            Step("1/9 power-ups", BetaPowerUpsBuilder.BuildFromCommandLine);
            Step("2/9 hazards", BetaHazardsBuilder.BuildFromCommandLine);
            Step("3/9 enemies and bosses", BetaEnemiesBuilder.BuildFromCommandLine);
            Step("4/9 battlefields", BattlefieldBuilder.BuildFromCommandLine);
            Step("5/9 Boot Camp, lessons, Almanac pages", BootCampBuilder.BuildFromCommandLine);
            Step("6/9 world map (campaign)", WorldMapBuilder.BuildFromCommandLine);
            Step("7/9 nest home (Map Room pins)", NestHomeBuilder.BuildFromCommandLine);
            Step("8/9 battle art (enemies, hills, hazards, power-ups, feel)", BetaArtBuilder.BuildFromCommandLine);
            // The Almanac pages of step 5 read their icons from the prefabs step 8 dresses: write them again so one
            // run is enough after an art change.
            Step("8b/9 Almanac pages again (icons from the dressed prefabs)", BootCampBuilder.RefreshAlmanacPages);
            // The siege after the art (it adds the Moon Hill to the hill art and copies the dressed enemy prefabs)
            // and before the layout, which calls its HUD pieces into place.
            Step("8c/9 siege (unit cards, ants, the Moon Hill, the director in the battle scene)", SiegeBuilder.BuildFromCommandLine);
            Step("9/9 battle layout (frame HUD)", HudLayoutBuilder.BuildFromCommandLine);
            Debug.Log("[BetaBuildAll] done: all 9 steps ran.");
        }

        private static void Step(string name, Action run)
        {
            Debug.Log($"[BetaBuildAll] step {name}");
            try
            {
                run();
            }
            catch (Exception)
            {
                Debug.LogError($"[BetaBuildAll] step {name} threw; the steps after it did not run.");
                throw;
            }

            AssetDatabase.SaveAssets();
        }
    }
}
