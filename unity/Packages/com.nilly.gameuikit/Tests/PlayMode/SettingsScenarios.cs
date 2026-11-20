using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// What the Settings screen must do, from <c>docs\bakeoff\SPEC.md</c>, played with a simulated gamepad,
    /// keyboard, mouse and touchscreen. The same scenarios run against both sides through
    /// <see cref="ISettingsDriver"/>; a side has not finished until all of them pass.
    /// </summary>
    public abstract class SettingsScenarios : InputTestFixture
    {
        private const float Tolerance = 0.0001f;

        private ISettingsDriver _ui;
        private Gamepad _pad;
        private Keyboard _keys;
        private Mouse _mouse;
        private Touchscreen _touch;
        private string _folder;
        private string _path;
        private float _timeScale;
        private int _vSyncCount;
        private bool _runInBackground;
        private readonly List<UiCue> _cues = new List<UiCue>();

        internal abstract ISettingsDriver NewDriver();

        private SettingsModel Model => _ui.Host.Model;

        public override void Setup()
        {
            base.Setup();
            _pad = InputSystem.AddDevice<Gamepad>();
            _keys = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _touch = InputSystem.AddDevice<Touchscreen>();

            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _path = Path.Combine(_folder, SettingsFile.FileName);
            _timeScale = Time.timeScale;
            _vSyncCount = QualitySettings.vSyncCount;
            _runInBackground = Application.runInBackground;

            _ui = NewDriver();
            UiFeedback.Cue += OnCue;
        }

        public override void TearDown()
        {
            UiFeedback.Cue -= OnCue;
            // Only the scene this test loaded. Before a load, the active scene is the test runner's own,
            // and destroying its objects stops the whole run.
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path == _ui.ScenePath)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    Object.DestroyImmediate(root);
                }
            }

            Time.timeScale = _timeScale;
            QualitySettings.vSyncCount = _vSyncCount;
            Application.runInBackground = _runInBackground;
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            base.TearDown();
        }

        private void OnCue(UiCue cue) => _cues.Add(cue);

        // ---------- opening ----------

        [UnityTest]
        public IEnumerator Opens_OnTheAudioTab_WithTheBracketsOnTheFirstRow()
        {
            yield return Load();

            Assert.IsTrue(_ui.IsOpen);
            Assert.AreEqual(0, _ui.ActiveTab);
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused);
            Assert.IsTrue(_ui.FocusBracketsShown, "brackets");
            Assert.AreEqual(1, _ui.Highlights, "highlights");
        }

        [UnityTest]
        public IEnumerator Shows_TheSavedValues()
        {
            new SettingsFile(_path).Save(new SettingsData { masterVolume = 0.35f, muted = true, uiScaleOffset = -1 });

            yield return Load();

            Assert.AreEqual("35%", _ui.ValueText(Ids.MasterVolume));
            Assert.AreEqual("80%", _ui.ValueText(Ids.MusicVolume));
            Assert.IsTrue(_ui.IsChecked(Ids.Muted));
            yield return Tap(_pad.rightShoulder);
            Assert.AreEqual("Small", _ui.ValueText(Ids.UiScaleOffset));
        }

        [UnityTest]
        public IEnumerator Shows_TheFourTabs_TheRowsOfTheActiveTab_AndBothButtons([Values(0, 1, 2, 3)] int tab)
        {
            yield return Load();
            for (int i = 0; i < tab; i++) yield return Tap(_pad.rightShoulder);

            var expected = new List<string>(Ids.Tabs);
            expected.AddRange(Ids.Rows[tab]);
            expected.Add(Ids.Reset);
            expected.Add(Ids.Back);
            CollectionAssert.AreEquivalent(expected, _ui.ShownControls);

            var window = new Rect(0, 0, Screen.width, Screen.height);
            foreach (string id in _ui.ShownControls)
            {
                Rect rect = _ui.ScreenRect(id);
                Assert.IsTrue(rect.width > 0 && rect.height > 0, id + " has no size");
                Assert.IsTrue(window.Contains(rect.min) && window.Contains(rect.max - Vector2.one * 0.01f),
                    $"{id} at {rect} is outside the {Screen.width}x{Screen.height} window");
            }
        }

        // ---------- gamepad and keyboard focus ----------

        [UnityTest]
        public IEnumerator Dpad_WalksTheRowsInOrder_ThenTheBottomButtons()
        {
            yield return Load();

            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.MusicVolume, _ui.Focused);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.SfxVolume, _ui.Focused);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.Muted, _ui.Focused);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.Reset, _ui.Focused, "down from the last row");
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.Reset, _ui.Focused, "down from the bottom stays");
            yield return Tap(_pad.dpad.right);
            Assert.AreEqual(Ids.Back, _ui.Focused);
            yield return Tap(_pad.dpad.right);
            Assert.AreEqual(Ids.Back, _ui.Focused, "right from the last button stays");
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual(Ids.Reset, _ui.Focused);
            yield return Tap(_pad.dpad.up);
            Assert.AreEqual(Ids.Muted, _ui.Focused, "up from the buttons");
            yield return Tap(_pad.dpad.up);
            yield return Tap(_pad.dpad.up);
            yield return Tap(_pad.dpad.up);
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused);
            yield return Tap(_pad.dpad.up);
            Assert.AreEqual(Ids.TabAudio, _ui.Focused, "up from the first row");
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused, "down from the tab bar");
            Assert.AreEqual(1, _ui.Highlights, "highlights");
        }

        [UnityTest]
        public IEnumerator ArrowKeys_MoveFocusToo()
        {
            yield return Load();

            yield return Tap(_keys.downArrowKey);
            Assert.AreEqual(Ids.MusicVolume, _ui.Focused);
            yield return Tap(_keys.upArrowKey);
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused);
        }

        [UnityTest]
        public IEnumerator Dpad_AlongTheTabBar_SelectsEachTabAtOnce()
        {
            yield return Load();
            yield return Tap(_pad.dpad.up);

            yield return Tap(_pad.dpad.right);
            Assert.AreEqual(Ids.TabDisplay, _ui.Focused);
            Assert.AreEqual(1, _ui.ActiveTab);
            yield return Tap(_pad.dpad.right);
            yield return Tap(_pad.dpad.right);
            Assert.AreEqual(Ids.TabAccessibility, _ui.Focused);
            Assert.AreEqual(3, _ui.ActiveTab);
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual(2, _ui.ActiveTab);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.AutoStartWaves, _ui.Focused, "down goes to the first row of the tab that is showing");
        }

        [UnityTest]
        public IEnumerator ShoulderButtons_SwitchTabsFromAnywhere_AndFocusTheFirstRow()
        {
            yield return Load();

            yield return Tap(_pad.rightShoulder);
            Assert.AreEqual(1, _ui.ActiveTab);
            Assert.AreEqual(Ids.Fullscreen, _ui.Focused);
            yield return Tap(_pad.rightShoulder);
            Assert.AreEqual(2, _ui.ActiveTab);
            Assert.AreEqual(Ids.AutoStartWaves, _ui.Focused);
            yield return Tap(_pad.leftShoulder);
            Assert.AreEqual(1, _ui.ActiveTab);

            // From a bottom button too.
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.Reset, _ui.Focused);
            yield return Tap(_pad.leftShoulder);
            Assert.AreEqual(0, _ui.ActiveTab);
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused);

            // Past the first tab comes round to the last (ledger ruling 13).
            yield return Tap(_pad.leftShoulder);
            Assert.AreEqual(3, _ui.ActiveTab);
            Assert.AreEqual(Ids.ReducedMotion, _ui.Focused);
            Assert.AreEqual(1, _ui.Highlights, "highlights");
        }

        [UnityTest]
        public IEnumerator QAndE_SwitchTabs()
        {
            yield return Load();

            yield return Tap(_keys.eKey);
            Assert.AreEqual(1, _ui.ActiveTab);
            yield return Tap(_keys.qKey);
            Assert.AreEqual(0, _ui.ActiveTab);
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused);
        }

        // ---------- changing values ----------

        [UnityTest]
        public IEnumerator LeftAndRight_StepASliderByFivePercent_AndApplyAtOnce()
        {
            yield return Load();
            Assert.AreEqual("100%", _ui.ValueText(Ids.MasterVolume));

            yield return Tap(_pad.dpad.left);
            Assert.AreEqual("95%", _ui.ValueText(Ids.MasterVolume));
            Assert.AreEqual(0.95f, Model.MasterVolume, Tolerance);
            yield return Tap(_pad.dpad.left);
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual(0.85f, Model.MasterVolume, Tolerance);
            yield return Tap(_pad.dpad.right);
            Assert.AreEqual("90%", _ui.ValueText(Ids.MasterVolume));
            yield return Tap(_pad.dpad.right);
            yield return Tap(_pad.dpad.right);
            yield return Tap(_pad.dpad.right);
            Assert.AreEqual(1f, Model.MasterVolume, Tolerance, "stops at 100%");
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused, "left and right stay on the slider");
        }

        [UnityTest]
        public IEnumerator LeftAndRight_StepTheUiSize_AndStopAtBothEnds()
        {
            yield return Load();
            yield return Tap(_pad.rightShoulder);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.UiScaleOffset, _ui.Focused);
            Assert.AreEqual("Normal", _ui.ValueText(Ids.UiScaleOffset));

            yield return Tap(_pad.dpad.right);
            Assert.AreEqual("Large", _ui.ValueText(Ids.UiScaleOffset));
            Assert.AreEqual(1, Model.UiScaleOffset);
            yield return Tap(_pad.dpad.right);
            Assert.AreEqual("Large", _ui.ValueText(Ids.UiScaleOffset), "does not wrap");
            yield return Tap(_pad.dpad.left);
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual("Small", _ui.ValueText(Ids.UiScaleOffset));
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual(-1, Model.UiScaleOffset, "does not wrap");
            Assert.AreEqual(Ids.UiScaleOffset, _ui.Focused);
        }

        // Ruling 29, changed by Nilly (milestone 2, step 14): a stepper steps forward on Enter, Space and South and
        // stops at the last value (no wrap, no cue); a slider still ignores all three.
        [UnityTest]
        public IEnumerator EnterSpaceAndSouth_StepTheUiSizeForward_AndStopAtTheLastValue()
        {
            yield return Load();
            yield return Tap(_pad.rightShoulder);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.UiScaleOffset, _ui.Focused);
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual("Small", _ui.ValueText(Ids.UiScaleOffset));

            _cues.Clear();
            yield return Tap(_pad.buttonSouth);
            Assert.AreEqual("Normal", _ui.ValueText(Ids.UiScaleOffset), "South");
            Assert.AreEqual(0, Model.UiScaleOffset);
            CollectionAssert.Contains(_cues, UiCue.Change, "stepping raises Change");
            yield return Tap(_keys.enterKey);
            Assert.AreEqual("Large", _ui.ValueText(Ids.UiScaleOffset), "Enter");
            Assert.AreEqual(1, Model.UiScaleOffset);

            _cues.Clear();
            yield return Tap(_keys.spaceKey);
            Assert.AreEqual("Large", _ui.ValueText(Ids.UiScaleOffset), "Space at the last value does not wrap");
            yield return Tap(_pad.buttonSouth);
            Assert.AreEqual("Large", _ui.ValueText(Ids.UiScaleOffset), "South at the last value does not wrap");
            Assert.AreEqual(1, Model.UiScaleOffset);
            CollectionAssert.DoesNotContain(_cues, UiCue.Change, "no cue at the last value");
            CollectionAssert.DoesNotContain(_cues, UiCue.Denied, "no Denied cue at the last value");
            Assert.AreEqual(Ids.UiScaleOffset, _ui.Focused, "focus stays on the stepper");

            yield return Tap(_pad.dpad.left);
            yield return Tap(_keys.spaceKey);
            Assert.AreEqual("Large", _ui.ValueText(Ids.UiScaleOffset), "Space steps forward from Normal");
        }

        [UnityTest]
        public IEnumerator EnterSpaceAndSouth_DoNothingOnASlider()
        {
            yield return Load();
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual("95%", _ui.ValueText(Ids.MasterVolume));

            yield return Tap(_pad.buttonSouth);
            yield return Tap(_keys.enterKey);
            yield return Tap(_keys.spaceKey);

            Assert.AreEqual("95%", _ui.ValueText(Ids.MasterVolume));
            Assert.AreEqual(0.95f, Model.MasterVolume, Tolerance);
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused);
        }

        [UnityTest]
        public IEnumerator South_FlipsAToggle_AndShowsTheTick()
        {
            yield return Load();
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.Muted, _ui.Focused);
            Assert.IsFalse(_ui.IsChecked(Ids.Muted));

            yield return Tap(_pad.buttonSouth);
            Assert.IsTrue(Model.Muted);
            Assert.IsTrue(_ui.IsChecked(Ids.Muted));
            yield return Tap(_pad.buttonSouth);
            Assert.IsFalse(Model.Muted);
            Assert.IsFalse(_ui.IsChecked(Ids.Muted));
        }

        [UnityTest]
        public IEnumerator EnterAndSpace_FlipAToggleToo()
        {
            yield return Load();
            yield return Tap(_keys.downArrowKey);
            yield return Tap(_keys.downArrowKey);
            yield return Tap(_keys.downArrowKey);

            yield return Tap(_keys.enterKey);
            Assert.IsTrue(Model.Muted);
            yield return Tap(_keys.spaceKey);
            Assert.IsFalse(Model.Muted);
        }

        [UnityTest]
        public IEnumerator AToggle_IsAppliedToThePlayerAtOnce()
        {
            yield return Load();
            QualitySettings.vSyncCount = 1;
            yield return Tap(_pad.rightShoulder);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.VSync, _ui.Focused);

            yield return Tap(_pad.buttonSouth);

            Assert.IsFalse(Model.VSync);
            Assert.AreEqual(0, QualitySettings.vSyncCount);
        }

        [UnityTest]
        public IEnumerator AValueChangedByCode_ShowsOnTheScreen()
        {
            yield return Load();

            Model.MusicVolume = 0.25f;
            Model.Muted = true;
            yield return null;
            yield return null;

            Assert.AreEqual("25%", _ui.ValueText(Ids.MusicVolume));
            Assert.IsTrue(_ui.IsChecked(Ids.Muted));
        }

        [UnityTest]
        public IEnumerator UiSize_RescalesTheScreenAtOnce()
        {
            yield return Load();
            Assert.AreEqual(PixelScale.Compute(Screen.width, Screen.height, 0), _ui.Scale);

            Model.UiScaleOffset = 1;
            yield return null;
            yield return null;
            Assert.AreEqual(PixelScale.Compute(Screen.width, Screen.height, 1), _ui.Scale, $"Large in {Screen.width}x{Screen.height}");

            Model.UiScaleOffset = -1;
            yield return null;
            yield return null;
            Assert.AreEqual(PixelScale.Compute(Screen.width, Screen.height, -1), _ui.Scale, $"Small in {Screen.width}x{Screen.height}");
        }

        // ---------- the confirm dialog ----------

        [UnityTest]
        public IEnumerator Reset_OpensTheDialog_WithFocusOnCancel()
        {
            yield return Load();
            yield return FocusReset();

            yield return Tap(_pad.buttonSouth);

            Assert.IsTrue(_ui.IsDialogOpen);
            Assert.AreEqual(Ids.PopupSafe, _ui.Focused);
            Assert.AreEqual(1, _ui.Highlights, "highlights");
        }

        [UnityTest]
        public IEnumerator Back_ClosesOnlyTheDialog_AndFocusReturnsToReset()
        {
            yield return Load();
            yield return FocusReset();
            yield return Tap(_pad.buttonSouth);
            Assert.IsTrue(_ui.IsDialogOpen, "the dialog opened");

            yield return Tap(_pad.buttonEast);

            Assert.IsFalse(_ui.IsDialogOpen, "dialog");
            Assert.IsTrue(_ui.IsOpen, "the screen under the dialog stays open");
            Assert.AreEqual(Ids.Reset, _ui.Focused);
            Assert.AreEqual(JsonUtility.ToJson(new SettingsData()), JsonUtility.ToJson(Model.ToData()), "nothing was reset");
        }

        [UnityTest]
        public IEnumerator Escape_ClosesOnlyTheDialogToo()
        {
            yield return Load();
            yield return FocusReset();
            yield return Tap(_keys.enterKey);
            Assert.IsTrue(_ui.IsDialogOpen);

            yield return Tap(_keys.escapeKey);

            Assert.IsFalse(_ui.IsDialogOpen, "dialog");
            Assert.IsTrue(_ui.IsOpen);
            Assert.AreEqual(Ids.Reset, _ui.Focused);
        }

        [UnityTest]
        public IEnumerator TheDialog_KeepsFocusInside_AndTabsDoNotSwitchUnderIt()
        {
            yield return Load();
            yield return FocusReset();
            yield return Tap(_pad.buttonSouth);

            yield return Tap(_pad.dpad.right);
            Assert.AreEqual(Ids.PopupConfirm, _ui.Focused);
            yield return Tap(_pad.dpad.right);
            Assert.AreEqual(Ids.PopupConfirm, _ui.Focused);
            yield return Tap(_pad.dpad.up);
            Assert.AreEqual(Ids.PopupConfirm, _ui.Focused);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.PopupConfirm, _ui.Focused);
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual(Ids.PopupSafe, _ui.Focused);
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual(Ids.PopupSafe, _ui.Focused);
            yield return Tap(_pad.rightShoulder);
            Assert.AreEqual(0, _ui.ActiveTab, "a shoulder button under the dialog");
            Assert.IsTrue(_ui.IsDialogOpen);
        }

        [UnityTest]
        public IEnumerator TheDialog_BlocksTapsOnTheScreenUnderIt()
        {
            yield return Load();
            Vector2 tab = _ui.ScreenRect(Ids.TabDisplay).center;
            Vector2 mute = _ui.ScreenRect(Ids.Muted).center;
            yield return FocusReset();
            yield return Tap(_pad.buttonSouth);

            yield return TouchTap(tab);
            yield return TouchTap(mute);
            yield return TouchTap(new Vector2(4f, 4f));

            Assert.IsTrue(_ui.IsDialogOpen, "a tap outside the dialog leaves it open");
            Assert.AreEqual(0, _ui.ActiveTab);
            Assert.IsFalse(Model.Muted);
        }

        [UnityTest]
        public IEnumerator Reset_ThenConfirm_RestoresEveryDefault_AndKeepsTheScreenOnItsTab()
        {
            yield return Load();
            Model.MasterVolume = 0.4f;
            Model.Muted = true;
            Model.VSync = false;
            Model.ShowDamageNumbers = false;
            Model.PauseOnFocusLoss = false;
            yield return Tap(_pad.rightShoulder);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual("Small", _ui.ValueText(Ids.UiScaleOffset));
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.Reset, _ui.Focused);

            yield return Tap(_pad.buttonSouth);
            yield return Tap(_pad.dpad.right);
            yield return Tap(_pad.buttonSouth);

            Assert.IsFalse(_ui.IsDialogOpen, "dialog");
            Assert.AreEqual(JsonUtility.ToJson(new SettingsData()), JsonUtility.ToJson(Model.ToData()));
            Assert.IsTrue(_ui.IsOpen);
            Assert.AreEqual(1, _ui.ActiveTab, "stays on the Display tab");
            Assert.AreEqual(Ids.Reset, _ui.Focused);
            Assert.AreEqual("Normal", _ui.ValueText(Ids.UiScaleOffset));
            Assert.IsTrue(_ui.IsChecked(Ids.VSync));
            Assert.AreEqual(1, QualitySettings.vSyncCount, "defaults are applied to the player");
        }

        // ---------- closing and saving ----------

        [UnityTest]
        public IEnumerator Back_ClosesTheScreen_AndWritesTheFile()
        {
            yield return Load();
            yield return Tap(_pad.dpad.left);

            yield return Tap(_pad.buttonEast);
            yield return WaitUntilClosed();

            Assert.IsTrue(File.Exists(_path), "settings file");
            Assert.AreEqual(0.95f, new SettingsFile(_path).Load().masterVolume, Tolerance);
        }

        [UnityTest]
        public IEnumerator TheBackButton_ClosesTheScreen()
        {
            yield return Load();
            yield return FocusReset();
            yield return Tap(_pad.dpad.right);
            Assert.AreEqual(Ids.Back, _ui.Focused);

            yield return Tap(_pad.buttonSouth);
            yield return WaitUntilClosed();

            Assert.IsFalse(_ui.IsOpen);
        }

        [UnityTest]
        public IEnumerator Values_SurviveAReload()
        {
            yield return Load();
            yield return Tap(_pad.dpad.left);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.buttonSouth);
            yield return Tap(_pad.buttonEast);
            yield return WaitUntilClosed();

            yield return Load();

            Assert.AreEqual("95%", _ui.ValueText(Ids.MasterVolume));
            Assert.IsTrue(_ui.IsChecked(Ids.Muted));
        }

        [UnityTest]
        public IEnumerator Reopened_TheScreenIsBackOnItsFirstRow()
        {
            yield return Load();
            yield return Tap(_pad.buttonEast);
            yield return WaitUntilClosed();

            _ui.Open();
            yield return Settle();

            Assert.IsTrue(_ui.IsOpen);
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused);
        }

        // ---------- motion ----------

        [UnityTest]
        public IEnumerator TheTransition_RunsOnUnscaledTime_AndFinishesWhilePaused()
        {
            yield return Load();
            yield return Tap(_pad.buttonEast);
            yield return WaitUntilClosed();
            Time.timeScale = 0f;

            _ui.Open();
            Assert.Less(_ui.PanelOpacity, 1f, "the panel starts faded out");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(_ui.IsSettled, "open transition did not finish at timeScale 0");

            yield return Tap(_pad.buttonEast);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(_ui.IsOpen, "close transition did not finish at timeScale 0");
        }

        [UnityTest]
        public IEnumerator TheOpenTransition_TakesTime()
        {
            yield return Load();
            yield return Tap(_pad.buttonEast);
            yield return WaitUntilClosed();

            _ui.Open();
            float started = Time.realtimeSinceStartup;
            while (!_ui.IsSettled && Time.realtimeSinceStartup - started < 2f) yield return null;
            float took = Time.realtimeSinceStartup - started;

            Assert.IsTrue(_ui.IsSettled);
            Assert.GreaterOrEqual(took, 0.1f, "the open transition is 0.15 s");
            Assert.LessOrEqual(took, 0.6f);
        }

        [UnityTest]
        public IEnumerator ReducedMotion_OpensAndClosesAtOnce()
        {
            yield return Load();
            Model.ReducedMotion = true;

            yield return Tap(_pad.buttonEast);
            Assert.IsFalse(_ui.IsOpen, "closing with reduced motion");

            _ui.Open();
            yield return null;
            yield return null;
            Assert.IsTrue(_ui.IsSettled, "opening with reduced motion");
        }

        // ---------- touch ----------

        [UnityTest]
        public IEnumerator Touch_TapAnywhereOnAToggleRow_FlipsIt()
        {
            yield return Load();
            Rect row = _ui.ScreenRect(Ids.Muted);

            yield return TouchTap(new Vector2(row.xMin + row.width * 0.1f, row.center.y));
            Assert.IsTrue(Model.Muted, "tap on the label side");
            Assert.IsTrue(_ui.IsChecked(Ids.Muted));
            yield return TouchTap(new Vector2(row.xMax - row.width * 0.03f, row.center.y));
            Assert.IsFalse(Model.Muted, "tap on the box");

            Assert.IsFalse(_ui.FocusBracketsShown, "brackets after touch");
            Assert.AreEqual(0, _ui.Highlights, "highlights after touch");
        }

        [UnityTest]
        public IEnumerator Touch_DragOnASlider_SetsItsValueInSteps()
        {
            yield return Load();
            Rect row = _ui.ScreenRect(Ids.MasterVolume);
            int scale = _ui.Scale;
            float left = row.xMin + 200f * scale; // the track starts 200 units into the row and is 140 wide
            float width = 140f * scale;
            float y = row.center.y;

            BeginTouch(1, new Vector2(left + width - 4f * scale, y), screen: _touch);
            yield return null;
            yield return null;
            MoveTouch(1, new Vector2(left + width * 0.75f, y), screen: _touch);
            yield return null;
            MoveTouch(1, new Vector2(left + width * 0.5f, y), screen: _touch);
            yield return null;
            yield return null;
            Assert.AreEqual(0.5f, Model.MasterVolume, 0.051f, "dragged to the middle of the track");
            Assert.AreEqual(0f, Mathf.Abs(Model.MasterVolume * 20f - Mathf.Round(Model.MasterVolume * 20f)), 0.001f, "whole 5% steps");
            Assert.AreEqual(Mathf.RoundToInt(Model.MasterVolume * 100f) + "%", _ui.ValueText(Ids.MasterVolume));

            MoveTouch(1, new Vector2(left - 30f * scale, y), screen: _touch);
            yield return null;
            yield return null;
            EndTouch(1, new Vector2(left - 30f * scale, y), screen: _touch);
            yield return null;
            yield return null;
            Assert.AreEqual(0f, Model.MasterVolume, Tolerance, "dragged past the left end");
            Assert.AreEqual(0, _ui.Highlights, "highlights after touch");
        }

        [UnityTest]
        public IEnumerator Touch_TapOnATab_ShowsIt_AndTheArrowsStepTheUiSize()
        {
            yield return Load();

            yield return TouchTap(_ui.ScreenRect(Ids.TabDisplay).center);
            Assert.AreEqual(1, _ui.ActiveTab);

            yield return TouchTap(_ui.ScreenRect(Ids.UiScaleNext).center);
            Assert.AreEqual(1, Model.UiScaleOffset);
            yield return null;
            yield return TouchTap(_ui.ScreenRect(Ids.UiScalePrevious).center);
            yield return null;
            yield return TouchTap(_ui.ScreenRect(Ids.UiScalePrevious).center);
            Assert.AreEqual(-1, Model.UiScaleOffset);
            Assert.AreEqual("Small", _ui.ValueText(Ids.UiScaleOffset));
            Assert.AreEqual("Arrow", _ui.ArrowSprite(Ids.UiScalePrevious), "no hover look is left on an arrow after a tap");
            Assert.AreEqual("Arrow", _ui.ArrowSprite(Ids.UiScaleNext));
        }

        [UnityTest]
        public IEnumerator Touch_Reset_ThenCancel_ThenBack()
        {
            yield return Load();

            yield return TouchTap(_ui.ScreenRect(Ids.Reset).center);
            Assert.IsTrue(_ui.IsDialogOpen);
            yield return TouchTap(_ui.ScreenRect(Ids.PopupSafe).center);
            Assert.IsFalse(_ui.IsDialogOpen);
            Assert.IsTrue(_ui.IsOpen);

            yield return TouchTap(_ui.ScreenRect(Ids.Back).center);
            yield return WaitUntilClosed();
            Assert.IsFalse(_ui.IsOpen);
        }

        // ---------- mouse ----------

        [UnityTest]
        public IEnumerator Mouse_HoverShowsTheHoverSprite_AndThereIsOnlyEverOneHighlight()
        {
            yield return Load();

            yield return MoveMouse(_ui.ScreenRect(Ids.Back).center);
            Assert.AreEqual("ButtonHover", _ui.Sprite(Ids.Back));
            Assert.IsFalse(_ui.FocusBracketsShown, "brackets while the mouse is in use");
            Assert.AreEqual(1, _ui.Highlights, "highlights with the mouse");

            yield return Tap(_pad.dpad.down);
            Assert.IsTrue(_ui.FocusBracketsShown, "brackets after a d-pad press");
            Assert.AreEqual("Button", _ui.Sprite(Ids.Back), "the hover sprite goes when the gamepad takes over");
            Assert.AreEqual(1, _ui.Highlights, "highlights with the gamepad");

            yield return MoveMouse(_ui.ScreenRect(Ids.Reset).center);
            Assert.IsFalse(_ui.FocusBracketsShown, "brackets after the mouse moves again");
            Assert.AreEqual("ButtonHover", _ui.Sprite(Ids.Reset));
            Assert.AreEqual(1, _ui.Highlights, "highlights back on the mouse");

            yield return MoveMouse(_ui.ScreenRect(Ids.TabGameplay).center);
            Assert.AreEqual("TabHover", _ui.Sprite(Ids.TabGameplay));
            Assert.AreEqual(1, _ui.Highlights);
        }

        // Ruling 30, changed (step 14): the stepper arrows light up under the mouse, one at a time, and the
        // hover goes when the gamepad or a touch takes over. Still one highlight at most.
        [UnityTest]
        public IEnumerator Mouse_HoverOnAStepperArrow_LightsThatArrow_AndThereIsStillOnlyOneHighlight()
        {
            yield return Load();
            yield return Click(_ui.ScreenRect(Ids.TabDisplay).center);
            Assert.AreEqual("Arrow", _ui.ArrowSprite(Ids.UiScalePrevious), "no hover before the mouse is over it");

            yield return MoveMouse(_ui.ScreenRect(Ids.UiScaleNext).center);
            Assert.AreEqual("ArrowHover", _ui.ArrowSprite(Ids.UiScaleNext));
            Assert.AreEqual("Arrow", _ui.ArrowSprite(Ids.UiScalePrevious), "only the arrow under the mouse");
            Assert.IsFalse(_ui.FocusBracketsShown, "brackets while the mouse is in use");
            Assert.AreEqual(1, _ui.Highlights, "highlights with the mouse on an arrow");

            yield return MoveMouse(_ui.ScreenRect(Ids.UiScalePrevious).center);
            Assert.AreEqual("ArrowHover", _ui.ArrowSprite(Ids.UiScalePrevious));
            Assert.AreEqual("Arrow", _ui.ArrowSprite(Ids.UiScaleNext), "the hover moves with the mouse");
            Assert.AreEqual(1, _ui.Highlights);

            yield return Tap(_pad.dpad.down);
            Assert.AreEqual("Arrow", _ui.ArrowSprite(Ids.UiScalePrevious), "the hover goes when the gamepad takes over");
            Assert.AreEqual(1, _ui.Highlights, "highlights with the gamepad");

            yield return MoveMouse(_ui.ScreenRect(Ids.UiScaleNext).center);
            Assert.AreEqual("ArrowHover", _ui.ArrowSprite(Ids.UiScaleNext), "and comes back with the mouse");
            yield return MoveMouse(_ui.ScreenRect(Ids.Back).center);
            Assert.AreEqual("Arrow", _ui.ArrowSprite(Ids.UiScaleNext), "off the arrow, off the hover");
        }

        // Found by the built player (step 9), not in the frozen 39: a real mouse reports where it is when
        // the game starts and whenever it moves anywhere on the desktop. Only a mouse over the game's
        // window is the player using it.
        [UnityTest]
        public IEnumerator Mouse_OutsideTheWindow_DoesNotTakeTheBracketsAway()
        {
            yield return Load();
            Assert.IsTrue(_ui.FocusBracketsShown, "brackets when the screen opens");

            yield return MoveMouse(new Vector2(Screen.width + 300f, Screen.height / 2f));
            Assert.IsTrue(_ui.FocusBracketsShown, "brackets with the mouse to the right of the window");
            Assert.AreEqual(1, _ui.Highlights, "highlights with the mouse to the right of the window");

            yield return MoveMouse(new Vector2(-40f, -40f));
            Assert.IsTrue(_ui.FocusBracketsShown, "brackets with the mouse below and left of the window");
        }

        // Milestone 2, step 3 (ruling 53): a real mouse resting over the window reports where it is when the
        // game starts and when the window gets focus back, without moving. That is not the player using it.
        [UnityTest]
        public IEnumerator Mouse_RestingInsideTheWindowAtStart_KeepsTheBrackets()
        {
            yield return Load();

            yield return RestMouse(_ui.ScreenRect(Ids.Back).center);
            Assert.IsTrue(_ui.FocusBracketsShown, "brackets with a resting mouse over the window");
            Assert.AreEqual("Button", _ui.Sprite(Ids.Back), "no hover under a resting mouse");
            Assert.AreEqual(1, _ui.Highlights, "highlights with a resting mouse over the window");
        }

        [UnityTest]
        public IEnumerator Mouse_RestingAtStart_ThenMoved_ShowsHover()
        {
            yield return Load();
            yield return RestMouse(_ui.ScreenRect(Ids.Back).center);

            yield return MoveMouse(_ui.ScreenRect(Ids.Reset).center);
            Assert.AreEqual("ButtonHover", _ui.Sprite(Ids.Reset), "hover once the mouse moved");
            Assert.IsFalse(_ui.FocusBracketsShown, "brackets once the mouse moved");
            Assert.AreEqual(1, _ui.Highlights, "highlights once the mouse moved");
        }

        [UnityTest]
        public IEnumerator Mouse_APressedButton_ShowsThePressedSprite_AndItsLabelMovesDownOneUnit()
        {
            yield return Load();
            Rect rest = _ui.LabelScreenRect(Ids.Back);
            yield return MoveMouse(_ui.ScreenRect(Ids.Back).center);

            Press(_mouse.leftButton);
            yield return null;
            yield return null;
            Assert.AreEqual("ButtonPressed", _ui.Sprite(Ids.Back));
            Assert.AreEqual(rest.y - _ui.Scale, _ui.LabelScreenRect(Ids.Back).y, 0.01f, "label moved down one unit");

            Release(_mouse.leftButton);
            yield return WaitUntilClosed();
            Assert.IsFalse(_ui.IsOpen, "the click went through");
        }

        [UnityTest]
        public IEnumerator Mouse_ClickOnATab_AToggleAndAnArrow()
        {
            yield return Load();

            yield return Click(_ui.ScreenRect(Ids.TabDisplay).center);
            Assert.AreEqual(1, _ui.ActiveTab);
            yield return Click(_ui.ScreenRect(Ids.Fullscreen).center);
            Assert.IsFalse(Model.Fullscreen);
            yield return Click(_ui.ScreenRect(Ids.UiScalePrevious).center);
            Assert.AreEqual(-1, Model.UiScaleOffset);
        }

        // ---------- sound-cue hook ----------

        [UnityTest]
        public IEnumerator Cues_AreRaisedForFocusChangePressBackOpenAndClose()
        {
            yield return Load();

            _cues.Clear();
            yield return Tap(_pad.dpad.down);
            CollectionAssert.Contains(_cues, UiCue.Focus, "moving focus");

            _cues.Clear();
            yield return Tap(_pad.dpad.left);
            CollectionAssert.Contains(_cues, UiCue.Change, "changing a slider");

            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            _cues.Clear();
            yield return Tap(_pad.buttonSouth);
            CollectionAssert.Contains(_cues, UiCue.Press, "pressing Reset");
            CollectionAssert.Contains(_cues, UiCue.Open, "the dialog opening");

            _cues.Clear();
            yield return Tap(_pad.buttonEast);
            CollectionAssert.Contains(_cues, UiCue.Back, "back on the dialog");
            CollectionAssert.Contains(_cues, UiCue.Close, "the dialog closing");
        }

        // ---------- helpers ----------

        protected IEnumerator Load()
        {
            UGuiDriver.RequireScene(_ui.ScenePath);
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                _ui.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(_ui.ScenePath));
#endif
            yield return null;
            _ui.Bind();
            _ui.Host.Open(_path);
            yield return Settle();
        }

        private IEnumerator Settle()
        {
            float deadline = Time.realtimeSinceStartup + 2f;
            while (!_ui.IsSettled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(_ui.IsSettled, "the screen did not finish opening");
            yield return null;
        }

        private IEnumerator WaitUntilClosed()
        {
            float deadline = Time.realtimeSinceStartup + 2f;
            while (_ui.IsOpen && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(_ui.IsOpen, "the screen did not close");
            yield return null;
        }

        private IEnumerator FocusReset()
        {
            for (int i = 0; i < 8 && _ui.Focused != Ids.Reset; i++) yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.Reset, _ui.Focused);
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            yield return null;
            Release(button);
            yield return null;
            yield return null;
        }

        private IEnumerator TouchTap(Vector2 position)
        {
            BeginTouch(1, position, screen: _touch);
            yield return null;
            yield return null;
            EndTouch(1, position, screen: _touch);
            yield return null;
            yield return null;
        }

        private IEnumerator MoveMouse(Vector2 position)
        {
            Move(_mouse.position, position);
            yield return null;
            yield return null;
        }

        // A report of where the mouse is with no movement in it, as a real mouse sends at start-up.
        private IEnumerator RestMouse(Vector2 position)
        {
            Move(_mouse.position, position, delta: Vector2.zero);
            yield return null;
            yield return null;
        }

        private IEnumerator Click(Vector2 position)
        {
            yield return MoveMouse(position);
            Press(_mouse.leftButton);
            yield return null;
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
        }
    }
}
