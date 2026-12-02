using System;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Features.Kingdoms;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Makes one <see cref="KingdomData"/> per <see cref="KingdomCatalogue"/> kingdom, plus the
    /// <see cref="KingdomRoster"/>, from the art that B:\Library\Tools\hth-kingdom-select\prep.py
    /// copies into Features/Kingdoms/Art (crest_32, crest_16, wordmark per kingdom, a shared
    /// padlock, kingdoms.json with the trait lines). Sets the art's import settings for pixel art.
    /// Safe to run again: assets are kept and their fields rewritten.
    /// </summary>
    internal static class KingdomDataBuilder
    {
        internal const string ArtFolder = "Assets/_Game/Features/Kingdoms/Art";
        internal const string DataFolder = "Assets/_Game/Features/Kingdoms/Data";
        internal const string RosterPath = DataFolder + "/KingdomRoster.asset";
        internal const string PadlockPath = ArtFolder + "/padlock.png";

        [Serializable]
        private class TraitTable
        {
            public List<TraitRow> kingdoms = new List<TraitRow>();
        }

        [Serializable]
        private class TraitRow
        {
            public string id;
            public string name;
            public string trait;
        }

        [MenuItem("Tools/Hold the Hill/Kingdoms/Build Kingdom Data")]
        private static void BuildMenu()
        {
            Build();
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.KingdomDataBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            Build();
        }

        /// <summary>Builds the data and returns the roster (null when the art is missing).</summary>
        internal static KingdomRoster Build()
        {
            Dictionary<string, string> traits = ReadTraits();
            if (traits == null)
            {
                return null;
            }

            AlphaCoreLoopBuilder.EnsureFolder(DataFolder);
            SetPixelImport(PadlockPath);

            var kingdoms = new List<KingdomData>();
            foreach (KingdomInfo info in KingdomCatalogue.All)
            {
                string folder = $"{ArtFolder}/{info.Id}";
                Sprite crest = LoadPixelSprite($"{folder}/crest_32.png");
                Sprite crestSmall = LoadPixelSprite($"{folder}/crest_16.png");
                Sprite wordmark = LoadPixelSprite($"{folder}/wordmark.png");
                if (crest == null || crestSmall == null || wordmark == null)
                {
                    Debug.LogError($"Kingdom art for '{info.Id}' is missing under {folder}; run prep.py first.");
                }

                string path = $"{DataFolder}/Kingdom_{info.Id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<KingdomData>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<KingdomData>();
                    AssetDatabase.CreateAsset(data, path);
                }

                var so = new SerializedObject(data);
                so.FindProperty("_id").stringValue = info.Id;
                so.FindProperty("_trait").stringValue = traits.TryGetValue(info.Id, out string trait) ? trait : "";
                so.FindProperty("_crest").objectReferenceValue = crest;
                so.FindProperty("_crestSmall").objectReferenceValue = crestSmall;
                so.FindProperty("_wordmark").objectReferenceValue = wordmark;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                kingdoms.Add(data);
            }

            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            if (roster == null)
            {
                roster = ScriptableObject.CreateInstance<KingdomRoster>();
                AssetDatabase.CreateAsset(roster, RosterPath);
            }

            roster.SetKingdomsForBuilder(kingdoms);
            EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssets();
            Debug.Log($"Kingdom data built: {kingdoms.Count} kingdoms in {RosterPath}.");
            return roster;
        }

        /// <summary>The padlock sprite, with pixel import settings.</summary>
        internal static Sprite Padlock() => LoadPixelSprite(PadlockPath);

        private static Dictionary<string, string> ReadTraits()
        {
            string jsonPath = $"{ArtFolder}/kingdoms.json";
            if (!File.Exists(jsonPath))
            {
                Debug.LogError($"{jsonPath} is missing; run B:/Library/Tools/hth-kingdom-select/prep.py <unity folder> first.");
                return null;
            }

            var table = JsonUtility.FromJson<TraitTable>(File.ReadAllText(jsonPath));
            var traits = new Dictionary<string, string>();
            foreach (TraitRow row in table.kingdoms)
            {
                traits[row.id] = row.trait;
            }

            return traits;
        }

        private static Sprite LoadPixelSprite(string path)
        {
            SetPixelImport(path);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Single sprite, point filter, no compression or mipmaps, 1 pixel per unit: the menus scale it by whole numbers.
        private static void SetPixelImport(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                return;
            }

            bool changed = importer.textureType != TextureImporterType.Sprite
                           || importer.spriteImportMode != SpriteImportMode.Single
                           || importer.filterMode != FilterMode.Point
                           || importer.textureCompression != TextureImporterCompression.Uncompressed
                           || importer.mipmapEnabled
                           || !Mathf.Approximately(importer.spritePixelsPerUnit, 1f);
            if (!changed)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 1f;
            importer.SaveAndReimport();
        }
    }
}
