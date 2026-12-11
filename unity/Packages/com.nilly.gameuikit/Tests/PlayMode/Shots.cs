using System;
using System.Collections;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// Screenshot helper for the capture tests. Captures only work in a windowed Editor started with
    /// <c>-bakeoffCapture &lt;folder&gt;</c>; without that argument the capture tests are skipped.
    /// Each shot is added to <c>index.jsonl</c> in the folder, which <c>tools\shot_check.py --index</c> reads.
    /// </summary>
    internal static class Shots
    {
        private const string Argument = "-bakeoffCapture";

        /// <summary>The folder shots are written to, or null when this run is not a capture run.</summary>
        public static string Folder
        {
            get
            {
                string[] args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, Argument);
                return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
            }
        }

        /// <summary>Skips the calling test unless this is a capture run.</summary>
        public static void RequireCaptureRun()
        {
            if (Folder == null) Assert.Ignore("Capture tests need a windowed Editor started with " + Argument + " <folder>.");
            Directory.CreateDirectory(Folder);
        }

        /// <summary>Sets the Game view to an exact size in screen pixels and waits until the player reports it.</summary>
        public static IEnumerator SetWindow(int width, int height)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExecuteMenuItem("Window/General/Game");
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, "bakeoff");
#endif
            for (int i = 0; i < 120 && (Screen.width != width || Screen.height != height); i++) yield return null;

            Assert.AreEqual(new Vector2Int(width, height), new Vector2Int(Screen.width, Screen.height), "Game view size");
        }

        /// <summary>
        /// Saves the screen as <paramref name="name"/>.png and records its scale and, when given, the
        /// rectangle (in screen pixels, from the top left) that holds body text: cream, or
        /// <paramref name="textColour"/> ("#RRGGBB") for a skin whose text is another colour.
        /// </summary>
        public static IEnumerator Capture(string name, int scale, Rect? creamBox = null, string textColour = null)
        {
            string path = Path.Combine(Folder, name + ".png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (File.Exists(path)) File.Delete(path);

            // Two frames for layout and text to settle before the frame that is saved.
            yield return null;
            yield return null;
            ScreenCapture.CaptureScreenshot(path);
            for (int i = 0; i < 600 && !File.Exists(path); i++) yield return null;

            Assert.IsTrue(File.Exists(path), "no screenshot at " + path);

            string box = "null";
            if (creamBox.HasValue)
            {
                Rect r = creamBox.Value;
                box = string.Format(CultureInfo.InvariantCulture, "[{0},{1},{2},{3}]",
                    Mathf.FloorToInt(r.xMin), Mathf.FloorToInt(r.yMin), Mathf.CeilToInt(r.xMax), Mathf.CeilToInt(r.yMax));
            }

            string line = string.Format(CultureInfo.InvariantCulture,
                "{{\"file\":\"{0}.png\",\"scale\":{1},\"width\":{2},\"height\":{3},\"cream_box\":{4}{5}}}\n",
                name.Replace('\\', '/'), scale, Screen.width, Screen.height, box,
                textColour != null ? ",\"text_colour\":\"" + textColour + "\"" : string.Empty);
            File.AppendAllText(Path.Combine(Folder, "index.jsonl"), line);
        }
    }
}
