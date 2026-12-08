using System;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.Almanac;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Brings in the art export's framed Almanac portraits (F5: 96 px, enemies, bosses, hazards, power-ups) and
    /// shows each on its Almanac entry in place of the creature's body sprite. Touches only the portrait files and
    /// the entry assets, not the UI scene. Entries with no portrait keep their icon. The 8 plain-class tower icons are
    /// not used: the Almanac's towers are the named towers, which have no matching icon.
    /// </summary>
    internal static class AlmanacPortraitImporter
    {
        private const string ExportFolder = "B:/Projects/GameDev/Source/2D/hold-the-hill-beta-build-art/export/almanac";
        internal const string PortraitFolder = "Assets/_Game/Features/Almanac/Art/Portraits";
        private const string EntriesFolder = "Assets/_Game/Features/Almanac/Data/Entries";

        // Entry asset name (after its "Hazard_" / "PowerUp_" prefix) to the portrait's id.
        private static readonly Dictionary<string, string> Hazards = new Dictionary<string, string>
        {
            { "BirdShadow", "bird" }, { "DiatomaceousEarth", "dust" }, { "Eclipse", "eclipse" },
            { "PesticideHuman", "pesticide" }, { "SandPit", "sandpit" }, { "SapDrip", "sap" },
            { "Sunbeam", "sunbeam" }, { "WaspStinger", "stinger" }, { "WindGust", "gust" },
        };

        private static readonly Dictionary<string, string> PowerUps = new Dictionary<string, string>
        {
            { "AcidRain", "acid_rain" }, { "HardShell", "hard_shell" }, { "RoyalGift", "royal_gift" },
            { "RoyalJelly", "royal_jelly" }, { "StickyFlood", "sticky_flood" }, { "SwarmFrenzy", "swarm_frenzy" },
        };

        [MenuItem("Tools/Hold the Hill/Almanac/Import Portraits")]
        private static void ImportMenu()
        {
            Import();
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.AlmanacPortraitImporter.Import</c>.</summary>
        public static void Import()
        {
            CopyPortraits();
            int set = 0;
            var missing = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:AlmanacEntry", new[] { EntriesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var entry = AssetDatabase.LoadAssetAtPath<AlmanacEntry>(path);
                Sprite portrait = PortraitFor(Path.GetFileNameWithoutExtension(path), entry);
                if (portrait == null)
                {
                    if (!path.Contains("/Tower_")) missing.Add(Path.GetFileNameWithoutExtension(path));
                    continue;
                }

                var so = new SerializedObject(entry);
                SerializedProperty icon = so.FindProperty("_icon");
                if (icon.objectReferenceValue != portrait)
                {
                    icon.objectReferenceValue = portrait;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    set++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Almanac portraits: {set} entr(ies) set; no portrait for {missing.Count}: {string.Join(", ", missing)}.");
        }

        private static Sprite PortraitFor(string entryName, AlmanacEntry entry)
        {
            if (entryName.StartsWith("Hazard_"))
            {
                return Hazards.TryGetValue(entryName.Substring("Hazard_".Length), out string id) ? Load("hazard_" + id) : null;
            }

            if (entryName.StartsWith("PowerUp_"))
            {
                return PowerUps.TryGetValue(entryName.Substring("PowerUp_".Length), out string id) ? Load("powerup_" + id) : null;
            }

            if (!entryName.StartsWith("Enemy_"))
            {
                return null;
            }

            // An enemy's portrait is named after the creature sheet its body sprite comes from ("EnemyGrunt"); the
            // Queen Mantis has one portrait (the Black shade) for all her shades. A portrait already set maps to itself.
            Sprite current = entry.Icon;
            string sheet = current != null ? Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(current)) : null;
            if (string.IsNullOrEmpty(sheet))
            {
                return null;
            }

            if (sheet.StartsWith("almanac_"))
            {
                return current;
            }

            if (sheet.StartsWith("QueenMantisTopDown"))
            {
                sheet = "QueenMantisTopDown_Black";
            }
            else if (entryName == "Enemy_Centipede")
            {
                sheet = "EnemyCentipede";   // its body sprite is the old splitter sheet; the portrait is the centipede
            }

            return Load("enemy_" + sheet) ?? Load("boss_" + sheet);
        }

        private static Sprite Load(string id)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{PortraitFolder}/almanac_{id}.png");
        }

        // Copies new or changed portraits in and gives them the pixel-art import (no tower icons).
        private static void CopyPortraits()
        {
            Directory.CreateDirectory(PortraitFolder);
            if (Directory.Exists(ExportFolder))
            {
                foreach (string source in Directory.GetFiles(ExportFolder, "almanac_*.png"))
                {
                    string name = Path.GetFileName(source);
                    if (name.StartsWith("almanac_tower_"))
                    {
                        continue;
                    }

                    string target = $"{PortraitFolder}/{name}";
                    byte[] bytes = File.ReadAllBytes(source);
                    if (!File.Exists(target) || !File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes))
                    {
                        File.WriteAllBytes(target, bytes);
                    }
                }
            }
            else
            {
                Debug.Log($"Almanac portraits: {ExportFolder} is not on this computer; using the copies in {PortraitFolder}.");
            }

            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(PortraitFolder, "*.png"))
            {
                var importer = AssetImporter.GetAtPath(file.Replace('\\', '/')) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool right = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                    && importer.filterMode == FilterMode.Point && !importer.mipmapEnabled
                    && importer.textureCompression == TextureImporterCompression.Uncompressed;
                if (right)
                {
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }
    }
}
