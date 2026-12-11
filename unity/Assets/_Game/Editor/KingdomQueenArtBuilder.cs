using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoldTheHill.Features.Kingdoms;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Gives each kingdom its animated 96 px queen for the HUD's queen corner. Reads
    /// <c>Art/&lt;id&gt;/queen/&lt;id&gt;_queen.png</c> and its Aseprite JSON (copied by
    /// <c>B:\Library\Tools\hth-kingdom-select\prep_queens.py</c>), cuts the frames, and stores the
    /// idle, command (used as talk) and hurt tags on the <see cref="KingdomData"/>.
    /// </summary>
    internal static class KingdomQueenArtBuilder
    {
        private const int FrameSize = 96;

        [Serializable]
        private class Sheet
        {
            public List<SheetFrame> frames = new List<SheetFrame>();
            public SheetMeta meta;
        }

        [Serializable]
        private class SheetFrame
        {
            public int duration;
        }

        [Serializable]
        private class SheetMeta
        {
            public List<SheetTag> frameTags = new List<SheetTag>();
        }

        [Serializable]
        private class SheetTag
        {
            public string name;
            public int from;
            public int to;
        }

        [MenuItem("Tools/Hold the Hill/Kingdoms/Build Queen Portraits")]
        private static void BuildMenu()
        {
            Build();
        }

        /// <summary>Returns false when a kingdom's queen art is missing or incomplete.</summary>
        internal static bool Build()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            if (roster == null)
            {
                Debug.LogError($"No kingdom roster at {KingdomDataBuilder.RosterPath}; run Build Kingdom Data first.");
                return false;
            }

            bool ok = true;
            foreach (KingdomData kingdom in roster.Kingdoms)
            {
                ok &= BuildQueen(kingdom);
            }

            AssetDatabase.SaveAssets();
            Debug.Log(ok ? $"Queen portraits set for {roster.Kingdoms.Count} kingdoms." : "Queen portraits built with errors; see above.");
            return ok;
        }

        private static bool BuildQueen(KingdomData kingdom)
        {
            string id = kingdom.Id;
            string png = $"{KingdomDataBuilder.ArtFolder}/{id}/queen/{id}_queen.png";
            string json = $"{KingdomDataBuilder.ArtFolder}/{id}/queen/{id}_queen.json";
            if (!File.Exists(png) || !File.Exists(json))
            {
                Debug.LogError($"No queen art for '{id}' at {png}; run prep_queens.py.");
                return false;
            }

            Sheet sheet = JsonUtility.FromJson<Sheet>(File.ReadAllText(json));
            Sprite[] frames = KingdomUiKitBuilder.CutRow(png, FrameSize, FrameSize, sheet.frames.Count);
            if (frames.Any(f => f == null))
            {
                Debug.LogError($"Queen sheet {png} cut with missing frames.");
                return false;
            }

            QueenClip idle = Clip(sheet, frames, "idle");
            QueenClip talk = Clip(sheet, frames, "command");
            QueenClip hurt = Clip(sheet, frames, "hurt");
            if (idle == null || talk == null || hurt == null)
            {
                Debug.LogError($"Queen sheet {json} lacks an idle, command or hurt tag.");
                return false;
            }

            kingdom.SetQueenForBuilder(idle, talk, hurt);
            EditorUtility.SetDirty(kingdom);
            return true;
        }

        private static QueenClip Clip(Sheet sheet, Sprite[] frames, string tag)
        {
            SheetTag found = sheet.meta?.frameTags?.Find(t => t.name == tag);
            if (found == null || found.from < 0 || found.to >= frames.Length || found.to < found.from)
            {
                return null;
            }

            int count = found.to - found.from + 1;
            var sprites = new Sprite[count];
            var seconds = new float[count];
            for (int i = 0; i < count; i++)
            {
                sprites[i] = frames[found.from + i];
                seconds[i] = sheet.frames[found.from + i].duration / 1000f;
            }

            return new QueenClip(sprites, seconds);
        }
    }
}
