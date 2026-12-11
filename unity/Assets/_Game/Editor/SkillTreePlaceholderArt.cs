using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Placeholder sprites for the Amber Sky page, drawn in code until the real skill tree art is
    /// approved: the night sky, a crescent Moon, round node rings and fills, the root's diamond gem,
    /// a soft glow, a line segment, an amber drop and a rounded card panel. All white (or grey) so
    /// the page tints them. Written once to <c>Features/SkillTree/Art/Placeholder/</c>; an existing
    /// file is left alone, so reruns change nothing.
    /// </summary>
    /// <remarks>
    /// <see cref="SkillTreeBuilder.LoadArt"/> prefers a same-named PNG in <c>Features/SkillTree/Art/</c>,
    /// so dropping real art there and rerunning the builder replaces these.
    /// </remarks>
    internal static class SkillTreePlaceholderArt
    {
        internal const string Folder = "Assets/_Game/Features/SkillTree/Art/Placeholder";

        internal const string Sky = "Sky";
        internal const string Moon = "Moon";
        internal const string NodeRing = "NodeRing";
        internal const string NodeFill = "NodeFill";
        internal const string RootRing = "RootRing";
        internal const string RootFill = "RootFill";
        internal const string Glow = "Glow";
        internal const string Line = "Line";
        internal const string AmberDrop = "AmberDrop";
        internal const string Panel = "Panel";

        private const int PanelBorder = 12;

        /// <summary>Writes any missing placeholder PNG and makes sure each imports as a sprite.</summary>
        internal static void EnsureAll()
        {
            Directory.CreateDirectory(Folder);
            Ensure(Sky, 384, 216, DrawSky, FilterMode.Point, 0);
            Ensure(Moon, 64, 64, DrawMoon, FilterMode.Bilinear, 0);
            Ensure(NodeRing, 64, 64, (x, y) => Ring(x, y, 64, 30f, 24.5f), FilterMode.Bilinear, 0);
            Ensure(NodeFill, 64, 64, DrawNodeFill, FilterMode.Bilinear, 0);
            Ensure(RootRing, 128, 128, (x, y) => DiamondRing(x, y, 128, 62f, 52f), FilterMode.Bilinear, 0);
            Ensure(RootFill, 128, 128, DrawRootFill, FilterMode.Bilinear, 0);
            Ensure(Glow, 128, 128, DrawGlow, FilterMode.Bilinear, 0);
            Ensure(Line, 16, 16, DrawLine, FilterMode.Bilinear, 0);
            Ensure(AmberDrop, 64, 64, DrawDrop, FilterMode.Bilinear, 0);
            Ensure(Panel, 48, 48, DrawPanel, FilterMode.Bilinear, PanelBorder);
        }

        internal static string PathOf(string name)
        {
            return Folder + "/" + name + ".png";
        }

        private static void Ensure(string name, int width, int height, Func<int, int, Color> draw, FilterMode filter, int border)
        {
            string path = PathOf(name);
            if (!File.Exists(path))
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var pixels = new Color[width * height];
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        pixels[y * width + x] = draw(x, y);
                    }
                }

                texture.SetPixels(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"No texture importer for {path}.");
                return;
            }

            var spriteBorder = new Vector4(border, border, border, border);
            bool changed = importer.textureType != TextureImporterType.Sprite
                           || importer.spriteImportMode != SpriteImportMode.Single
                           || importer.filterMode != filter
                           || importer.mipmapEnabled
                           || !importer.alphaIsTransparency
                           || importer.textureCompression != TextureImporterCompression.Uncompressed
                           || importer.spriteBorder != spriteBorder;
            if (!changed)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = filter;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = spriteBorder;
            importer.SaveAndReimport();
        }

        // ---- Drawing --------------------------------------------------------------------------

        // A deep navy gradient, a faint diagonal band of haze, and a fixed scatter of stars.
        private static Color DrawSky(int x, int y)
        {
            float t = y / 215f;
            var top = new Color(0.035f, 0.05f, 0.13f);
            var bottom = new Color(0.075f, 0.06f, 0.17f);
            Color colour = Color.Lerp(bottom, top, t);

            // The band runs from lower left to upper right.
            float band = Mathf.Abs(y - (0.42f * x + 40f)) / 60f;
            colour += new Color(0.05f, 0.05f, 0.08f) * Mathf.Exp(-band * band);

            float star = Star(x, y);
            colour = Color.Lerp(colour, new Color(0.92f, 0.94f, 1f), star);
            colour.a = 1f;
            return colour;
        }

        // A stable hash per pixel: about one pixel in sixty is a star, a few of them bright.
        private static float Star(int x, int y)
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ 0x9E3779B9u;
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            float roll = (h & 0xFFFF) / 65535f;
            if (roll > 0.01f)
            {
                return 0f;
            }

            float brightness = ((h >> 16) & 0xFF) / 255f;
            return 0.2f + 0.65f * brightness * brightness;
        }

        // A soft crescent: a disc with an offset disc taken out, and a faint halo.
        private static Color DrawMoon(int x, int y)
        {
            var centre = new Vector2(32f, 32f);
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float disc = Coverage(26f - Vector2.Distance(p, centre));
            float bite = Coverage(24f - Vector2.Distance(p, centre + new Vector2(-11f, 7f)));
            float crescent = disc * (1f - bite);
            float halo = Mathf.Clamp01(1f - Vector2.Distance(p, centre) / 32f) * 0.18f;
            float alpha = Mathf.Max(crescent, halo * disc + halo * 0.6f);
            return new Color(1f, 0.96f, 0.84f, Mathf.Clamp01(alpha));
        }

        private static Color Ring(int x, int y, int size, float outer, float inner)
        {
            float half = size / 2f;
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
            float alpha = Coverage(outer - d) * Coverage(d - inner);
            return new Color(1f, 1f, 1f, alpha);
        }

        // A disc, lighter at the top left like a drop of resin catching the light.
        private static Color DrawNodeFill(int x, int y)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            var centre = new Vector2(32f, 32f);
            float d = Vector2.Distance(p, centre);
            float alpha = Coverage(26f - d);
            float shade = Mathf.Lerp(1f, 0.72f, d / 26f);
            float highlight = Mathf.Clamp01(1f - Vector2.Distance(p, new Vector2(24f, 41f)) / 8f);
            float v = Mathf.Clamp01(shade + highlight * 0.5f);
            return new Color(v, v, v, alpha);
        }

        private static Color DiamondRing(int x, int y, int size, float outer, float inner)
        {
            float half = size / 2f;
            float d = Mathf.Abs(x + 0.5f - half) + Mathf.Abs(y + 0.5f - half);
            float alpha = Coverage(outer - d) * Coverage(d - inner);
            return new Color(1f, 1f, 1f, alpha);
        }

        // The root's gem: a diamond with four facets and a bright table in the middle.
        private static Color DrawRootFill(int x, int y)
        {
            float dx = x + 0.5f - 64f;
            float dy = y + 0.5f - 64f;
            float d = Mathf.Abs(dx) + Mathf.Abs(dy);
            float alpha = Coverage(54f - d);
            float facet = dx < 0f ? (dy > 0f ? 1f : 0.78f) : (dy > 0f ? 0.88f : 0.68f);
            if (d < 22f)
            {
                facet = 1f;
            }

            return new Color(facet, facet, facet, alpha);
        }

        private static Color DrawGlow(int x, int y)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64f, 64f)) / 64f;
            float alpha = Mathf.Clamp01(Mathf.Exp(-d * d * 4.5f) - 0.011f);
            return new Color(1f, 1f, 1f, alpha);
        }

        // A horizontal strip, solid in the middle and soft at the top and bottom edges.
        private static Color DrawLine(int x, int y)
        {
            float d = Mathf.Abs(y + 0.5f - 8f) / 8f;
            float alpha = Mathf.Clamp01(1.25f - d * d * 1.6f);
            return new Color(1f, 1f, 1f, alpha);
        }

        // A drop of amber: round at the bottom, pointed at the top.
        private static Color DrawDrop(int x, int y)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            var centre = new Vector2(32f, 24f);
            float radius = 18f;
            float inside = radius - Vector2.Distance(p, centre);
            if (p.y > centre.y)
            {
                // Above the round part the sides narrow to a point at y = 60.
                float halfWidth = radius * Mathf.Clamp01(1f - (p.y - centre.y) / (60f - centre.y));
                inside = Mathf.Max(inside, halfWidth - Mathf.Abs(p.x - centre.x));
                if (p.y > 60f)
                {
                    inside = -1f;
                }
            }

            float alpha = Coverage(inside);
            float highlight = Mathf.Clamp01(1f - Vector2.Distance(p, new Vector2(25f, 30f)) / 7f);
            float v = Mathf.Clamp01(0.82f + highlight * 0.4f);
            return new Color(v, v, v, alpha);
        }

        // A rounded rectangle for the card, sliced at 12 px.
        private static Color DrawPanel(int x, int y)
        {
            const float radius = 10f;
            const int size = 48;
            float px = Mathf.Clamp(x + 0.5f, radius, size - radius);
            float py = Mathf.Clamp(y + 0.5f, radius, size - radius);
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(px, py));
            return new Color(1f, 1f, 1f, Coverage(radius - d));
        }

        // Turns a signed distance (positive inside) into one pixel of anti-aliased coverage.
        private static float Coverage(float signedDistance)
        {
            return Mathf.Clamp01(signedDistance + 0.5f);
        }
    }
}
