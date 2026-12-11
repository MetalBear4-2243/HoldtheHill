using System;
using UnityEngine;

namespace HoldTheHill.Core
{
    /// <summary>
    /// The player always opens full screen at the monitor's own resolution. Unity remembers the last window size
    /// per game in the registry (or the macOS preferences) and reuses it on the next launch; with a resizable
    /// window, one dragged edge (1904 x 714 on 12-11) made every later launch draw a thin strip in the middle of
    /// a full screen. A launch that asks for a screen size on the command line (the windowed capture runs) keeps
    /// it, and the Editor and batch runs are left alone.
    /// </summary>
    public static class ScreenStart
    {
        private static readonly string[] SizeArgs = { "-screen-fullscreen", "-screen-width", "-screen-height", "-popupwindow", "-window-mode" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void FullScreenAtStart()
        {
            if (!ShouldForce(Application.isEditor, Application.isBatchMode, Environment.GetCommandLineArgs()))
            {
                return;
            }

            DisplayInfo display = Screen.mainWindowDisplayInfo;
            int width = display.width > 0 ? display.width : Screen.currentResolution.width;
            int height = display.height > 0 ? display.height : Screen.currentResolution.height;
            if (width > 0 && height > 0)
            {
                Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
            }
        }

        /// <summary>The rule: a player build started with no screen size of its own on the command line.</summary>
        public static bool ShouldForce(bool editor, bool batchMode, string[] args)
        {
            if (editor || batchMode)
            {
                return false;
            }

            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (Array.IndexOf(SizeArgs, arg) >= 0)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
