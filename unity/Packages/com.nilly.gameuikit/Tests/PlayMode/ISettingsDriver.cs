using System.Collections.Generic;
using UnityEngine;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// The names both Settings screens give their controls (GameObject names in uGUI, element names in
    /// UI Toolkit). The shared scenarios talk about controls only through these.
    /// </summary>
    internal static class Ids
    {
        public const string Screen = "SettingsScreen";
        public const string Panel = "Panel";
        public const string Dialog = "ResetPopup";

        public const string TabAudio = "TabAudio";
        public const string TabDisplay = "TabDisplay";
        public const string TabGameplay = "TabGameplay";
        public const string TabAccessibility = "TabAccessibility";
        public static readonly string[] Tabs = { TabAudio, TabDisplay, TabGameplay, TabAccessibility };

        public const string MasterVolume = "MasterVolume";
        public const string MusicVolume = "MusicVolume";
        public const string SfxVolume = "SfxVolume";
        public const string Muted = "Muted";
        public const string Fullscreen = "Fullscreen";
        public const string VSync = "VSync";
        public const string UiScaleOffset = "UiScaleOffset";
        public const string UiScalePrevious = "UiScaleOffsetPrevious";
        public const string UiScaleNext = "UiScaleOffsetNext";
        public const string AutoStartWaves = "AutoStartWaves";
        public const string ShowDamageNumbers = "ShowDamageNumbers";
        public const string ReducedMotion = "ReducedMotion";
        public const string PauseOnFocusLoss = "PauseOnFocusLoss";

        /// <summary>The rows of each tab, top to bottom.</summary>
        public static readonly string[][] Rows =
        {
            new[] { MasterVolume, MusicVolume, SfxVolume, Muted },
            new[] { Fullscreen, VSync, UiScaleOffset },
            new[] { AutoStartWaves, ShowDamageNumbers },
            new[] { ReducedMotion, PauseOnFocusLoss },
        };

        public const string Reset = "Reset";
        public const string Back = "Back";
        public const string PopupSafe = "PopupSafe";
        public const string PopupConfirm = "PopupConfirm";

        /// <summary>Every name focus can land on.</summary>
        public static readonly HashSet<string> Focusable = new HashSet<string>
        {
            TabAudio, TabDisplay, TabGameplay, TabAccessibility,
            MasterVolume, MusicVolume, SfxVolume, Muted, Fullscreen, VSync, UiScaleOffset,
            AutoStartWaves, ShowDamageNumbers, ReducedMotion, PauseOnFocusLoss,
            Reset, Back, PopupSafe, PopupConfirm,
        };
    }

    /// <summary>
    /// What a scenario can see and do on one side's Settings screen, described the way a player would see
    /// it (what is shown, where, and what has the highlight), so the same scenarios run on both sides.
    /// </summary>
    internal interface ISettingsDriver
    {
        /// <summary>The scene that holds this side's screen.</summary>
        string ScenePath { get; }

        /// <summary>Finds the screen in the loaded scene. Throws when it is not there.</summary>
        void Bind();

        SettingsHost Host { get; }

        /// <summary>Opens the screen the way the game would (after it was closed with Back).</summary>
        void Open();

        /// <summary>The screen is on screen, at any stage of its transition.</summary>
        bool IsOpen { get; }

        /// <summary>The screen is open and its transition has finished: fully opaque, at its resting place.</summary>
        bool IsSettled { get; }

        /// <summary>The opacity the panel is drawn with, 0 to 1.</summary>
        float PanelOpacity { get; }

        /// <summary>The Reset popup is open and not closing.</summary>
        bool IsDialogOpen { get; }

        /// <summary>0 Audio, 1 Display, 2 Gameplay, 3 Accessibility: the tab whose rows are showing.</summary>
        int ActiveTab { get; }

        /// <summary>The name of the control that has focus, or null.</summary>
        string Focused { get; }

        /// <summary>The focus brackets are drawn around some control.</summary>
        bool FocusBracketsShown { get; }

        /// <summary>How many highlights are drawn right now: focus brackets plus controls showing a hover sprite.</summary>
        int Highlights { get; }

        /// <summary>The tick of a toggle row is drawn.</summary>
        bool IsChecked(string id);

        /// <summary>The value a slider or stepper row shows as text ("80%", "Normal").</summary>
        string ValueText(string id);

        /// <summary>The name of the sprite a button or tab is drawn with right now.</summary>
        string Sprite(string id);

        /// <summary>The name of the sprite a stepper arrow is drawn with right now; id is the arrow's hit area (Ids.UiScaleNext).</summary>
        string ArrowSprite(string id);

        /// <summary>A control's rectangle in screen pixels, origin at the bottom left (where a pointer would hit it).</summary>
        Rect ScreenRect(string id);

        /// <summary>The rectangle of a button's label, in screen pixels, origin at the bottom left.</summary>
        Rect LabelScreenRect(string id);

        /// <summary>The names of the controls that are showing now (tabs, rows of the active tab, buttons).</summary>
        IReadOnlyList<string> ShownControls { get; }

        /// <summary>The whole-number scale the screen is drawn at.</summary>
        int Scale { get; }
    }
}
