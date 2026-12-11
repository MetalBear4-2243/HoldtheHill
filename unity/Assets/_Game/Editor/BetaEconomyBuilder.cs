using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.Economy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// The economy numbers of DESIGN.md 9.1 that live in the level scenes: the pay per wave (50 to 35)
    /// on every classic battle scene, the map fights' pay on the one map battle scene (L10_Field), and
    /// the Meadow's starting Honeydew (300 to 200, then 250 in the BAL2 balance pass). Map fights start
    /// at 150 through <c>MapBattle</c>, and Boot Camp's starting amounts are <c>BootCampPlan</c>'s, so
    /// neither is set here. Runs first in <see cref="BetaBuildAll"/>, so Boot Camp's "wave pay" lesson
    /// reads the new pay. A second run changes nothing.
    /// </summary>
    internal static class BetaEconomyBuilder
    {
        internal const int WavePay = 35;

        /// <summary>
        /// Pay per wave in map fights. Its own number since the BAL2 pass: the paper model kept it at 35
        /// (at 50 the near fights get easier while the expected player already holds them above target).
        /// </summary>
        internal const int MapWavePay = 35;

        internal const int MeadowStart = 250;
        private const string MeadowScene = "Assets/_Game/Scenes/Levels/L01_Meadow/L01_Meadow_Gameplay.unity";
        private const string MapBattleScene = "Assets/_Game/Scenes/Levels/L10_Field/L10_Field_Gameplay.unity";

        [MenuItem("Tools/Hold the Hill/Beta/Build Economy Numbers")]
        private static void BuildMenu()
        {
            if (!BuilderFreeze.Allow(nameof(BetaEconomyBuilder)))
            {
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Build();
            }
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.BetaEconomyBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(BetaEconomyBuilder)))
            {
                return;
            }

            Build();
        }

        private static void Build()
        {
            var report = new List<string>();
            foreach (string path in BetaArtBuilder.GameplayScenes)
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                bool changed = false;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (WaveReward reward in root.GetComponentsInChildren<WaveReward>(true))
                    {
                        changed |= SetInt(reward, "_honeydewPerWave", path == MapBattleScene ? MapWavePay : WavePay);
                    }

                    if (path == MeadowScene)
                    {
                        foreach (HoneydewWallet wallet in root.GetComponentsInChildren<HoneydewWallet>(true))
                        {
                            changed |= SetInt(wallet, "_startingHoneydew", MeadowStart);
                        }
                    }
                }

                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                report.Add($"{scene.name} {(changed ? "set" : "unchanged")}");
            }

            Debug.Log($"[BetaEconomyBuilder] wave pay {WavePay}, map pay {MapWavePay}, Meadow start {MeadowStart}: {string.Join(", ", report)}.");
        }

        private static bool SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null || property.intValue == value)
            {
                return false;
            }

            property.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
