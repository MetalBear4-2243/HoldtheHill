using System;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Rebuilds everything the Beta build generates, in the one order that works. Each step is another
    /// builder's own batch entry; this file only fixes their order:
    /// <list type="number">
    /// <item><see cref="BetaPowerUpsBuilder"/>: the six power-ups' numbers and looks in PowerUpSettings.</item>
    /// <item><see cref="BetaHazardsBuilder"/>: the five Beta hazard prefabs (only the missing ones). Before the
    /// enemies, because the Antlion is linked to <c>Hazard_SandPit</c> by path.</item>
    /// <item><see cref="BetaEnemiesBuilder"/>: the eleven Beta enemy and boss prefabs, and the boss health numbers.</item>
    /// <item><see cref="BattlefieldBuilder"/>: the battlefield assets and the L10_Field scene pair.</item>
    /// <item><see cref="BootCampBuilder"/>: Boot Camp B1 to B4 (waves, hazards, lessons, level wiring), the lesson UI
    /// in the UI scene, and the Almanac pages for hazards, power-ups and the Beta enemies. After the enemies,
    /// hazards and power-ups, because it reads their prefabs and settings.</item>
    /// <item><see cref="NestHomeBuilder"/>: the Home scene, for one Map Room pin per level of the level list.</item>
    /// <item><see cref="BetaArtBuilder"/>: the Beta art on the enemies, bosses, hazards, power-ups and Honeydew drops,
    /// the two hills in every level, the rail icons and the battle-feel pieces. After everything it dresses exists. The Almanac pages
    /// (step 5) read their icons from the prefabs, so after an art change run this twice.</item>
    /// <item><see cref="HudLayoutBuilder"/>: LAST. It is the only builder that places HUD pieces; it remakes the bars
    /// and rails, puts the tooltips back on them, and sets every battle camera to the map window.</item>
    /// </list>
    /// Not in the list on purpose: <c>KingdomSelectBuilder</c> (its full run regenerates every kingdom's art; it
    /// ends with HudLayoutBuilder itself), <c>WorldMapBuilder</c>, <c>SkillTreeBuilder</c> and
    /// <c>SettingsMenuBuilder</c> (nothing in the Beta packages changes what they write).
    /// </summary>
    internal static class BetaBuildAll
    {
        [MenuItem("Tools/Hold the Hill/Beta/Build Everything (canonical order)")]
        private static void BuildMenu()
        {
            if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Build();
            }
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.BetaBuildAll.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            Build();
        }

        private static void Build()
        {
            Step("1/8 power-ups", BetaPowerUpsBuilder.BuildFromCommandLine);
            Step("2/8 hazards", BetaHazardsBuilder.BuildFromCommandLine);
            Step("3/8 enemies and bosses", BetaEnemiesBuilder.BuildFromCommandLine);
            Step("4/8 battlefields", BattlefieldBuilder.BuildFromCommandLine);
            Step("5/8 Boot Camp, lessons, Almanac pages", BootCampBuilder.BuildFromCommandLine);
            Step("6/8 nest home (Map Room pins)", NestHomeBuilder.BuildFromCommandLine);
            Step("7/8 battle art (enemies, hills, hazards, power-ups, feel)", BetaArtBuilder.BuildFromCommandLine);
            Step("8/8 battle layout (frame HUD)", HudLayoutBuilder.BuildFromCommandLine);
            Debug.Log("[BetaBuildAll] done: all 8 steps ran.");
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
