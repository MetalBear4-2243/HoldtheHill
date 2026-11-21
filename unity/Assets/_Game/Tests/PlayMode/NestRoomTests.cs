using System.Collections;
using HoldTheHill.Core;
using HoldTheHill.Core.Settings;
using HoldTheHill.Features.Home;
using HoldTheHill.Features.UI;
using Nilly.GameUiKit;
using Nilly.GameUiKit.UGui;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The four room close-ups of Home, opened by code (the nest's hotspots come with Task 7): the Map Room's pins
    /// and Defend, the Workshop's objects opening Settings tabs, the Queen's stations, the Surface's quit question.
    /// Boots the game from Bootstrap, as the player does, with the player's settings file set aside.
    /// </summary>
    public class NestRoomTests
    {
        private const int FrameCap = 600;

        private UiScreenHost _host;
        private NestRoomScreens _rooms;

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
        }

        // Settings go back after the scenes are gone (Bootstrap saves a changed model as it unloads).
        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("NestRoomTests_Clean");
        }

        [UnityTest]
        public IEnumerator MapRoom_HasOnePinPerLevel()
        {
            yield return BootToHome();
            MapRoom map = Room<MapRoom>(NestRoom.MapRoom);
            yield return OpenRoom(NestRoom.MapRoom);

            Assert.AreEqual(LevelCatalogue.All.Count, map.PinCount, "One pin per level.");
            foreach (LevelInfo level in LevelCatalogue.All)
            {
                UiButton pin = map.PinFor(level.Id);
                Assert.IsNotNull(pin, "No pin for " + level.Id);
                Assert.IsTrue(pin.gameObject.activeInHierarchy, "The pin for " + level.Id + " is hidden.");
            }
            Assert.AreEqual(LevelCatalogue.All[0].Id, map.SelectedLevelId, "With no level played, the first hill is picked on opening.");
            Assert.IsTrue(map.PanelShown, "The hill panel shows once a hill is picked.");
        }

        [UnityTest]
        public IEnumerator Defend_LoadsTheSelectedLevel()
        {
            yield return BootToHome();
            MapRoom map = Room<MapRoom>(NestRoom.MapRoom);
            yield return OpenRoom(NestRoom.MapRoom);

            map.Select("L01_Meadow");
            yield return null;
            yield return null;

            Assert.AreEqual("L01_Meadow", map.SelectedLevelId);
            Assert.AreEqual("Meadow", map.HillTitle);
            Assert.AreSame(map.PinFor("L01_Meadow").gameObject, EventSystem.current.currentSelectedGameObject, "The Meadow pin has focus.");
            Assert.AreEqual(string.Format(UiStrings.DefendFormat, "Meadow"), LabelOf(map.DefendButton));

            map.DefendButton.Clicked.Invoke();
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            Assert.AreEqual("L01_Meadow", SceneLoader.Current.OpenLevelId);
        }

        // Ruling K25: the hill panel sits on the 640x360 painting at every window size, not on the window bottom
        // (at 1024x768 it used to float in the letterbox below the picture).
        [UnityTest]
        public IEnumerator MapRoom_HillPanel_SitsOnThePainting()
        {
            yield return BootToHome();
            MapRoom map = Room<MapRoom>(NestRoom.MapRoom);
            NestRoomScreen screen = _rooms.Get(NestRoom.MapRoom);
            yield return OpenRoom(NestRoom.MapRoom);
            // Let the kit's open transition (the panel's rise) finish: it is well under a second.
            float until = Time.unscaledTime + 1f;
            yield return NestSceneTestKit.WaitFor(() => Time.unscaledTime >= until, 100000, "A second of unscaled time did not pass");
            yield return null;

            Assert.IsTrue(map.PanelShown, "The hill panel shows once a hill is picked.");
            Rect painting = ScreenRect(screen.Painting.rectTransform);
            Rect hill = ScreenRect((RectTransform)map.DefendButton.transform.parent);
            string where = $"window {Screen.width}x{Screen.height}: painting {painting}, hill panel {hill}";
            Assert.IsTrue(painting.Contains(hill.min) && painting.Contains(hill.max), "The hill panel is off the painting; " + where);
            Assert.That(painting.yMin + 6f * painting.height / 360f, Is.EqualTo(hill.yMin).Within(1f),
                "The hill panel should sit 6 picture pixels above the painting's bottom (rooms.json panel_area); " + where);
        }

        private static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners); // overlay canvas: world corners are screen pixels
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        [UnityTest]
        public IEnumerator MapRoom_DownToDefendAndUp_KeepsThePickedHill()
        {
            yield return BootToHome();
            MapRoom map = Room<MapRoom>(NestRoom.MapRoom);
            yield return OpenRoom(NestRoom.MapRoom);

            map.Select("L01_Meadow");
            yield return null;
            yield return null;
            GameObject meadow = map.PinFor("L01_Meadow").gameObject;
            Assert.AreSame(meadow, EventSystem.current.currentSelectedGameObject, "The Meadow pin has focus.");

            yield return Move(MoveDirection.Down);
            Assert.AreSame(map.DefendButton.gameObject, EventSystem.current.currentSelectedGameObject, "Down from a pin goes to Defend.");

            yield return Move(MoveDirection.Up);
            Assert.AreEqual("L01_Meadow", map.SelectedLevelId, "Up from Defend changed the picked hill.");
            Assert.AreSame(meadow, EventSystem.current.currentSelectedGameObject, "Up from Defend should return to the Meadow pin.");
            Assert.AreEqual(string.Format(UiStrings.DefendFormat, "Meadow"), LabelOf(map.DefendButton));
        }

        [UnityTest]
        public IEnumerator Workshop_EaselOpensDisplayTab()
        {
            yield return BootToHome();
            Workshop workshop = Room<Workshop>(NestRoom.Workshop);
            yield return OpenRoom(NestRoom.Workshop);

            workshop.Easel.Clicked.Invoke();
            yield return null;

            SettingsScreen settings = Object.FindAnyObjectByType<SettingsScreen>();
            Assert.IsNotNull(settings, "Settings did not open.");
            Assert.AreSame(settings.Screen, _host.Top, "Settings is on top of the Workshop.");
            Assert.AreEqual("Display", SelectedTabLabel(settings));
        }

        [UnityTest]
        public IEnumerator Workshop_SettingsHasNoGameplayTab()
        {
            yield return BootToHome();
            Workshop workshop = Room<Workshop>(NestRoom.Workshop);
            yield return OpenRoom(NestRoom.Workshop);

            // The builder already writes the game's hidden rows; start from something else so the test sees the
            // Workshop set them.
            SettingsScreen settings = Object.FindAnyObjectByType<SettingsScreen>(FindObjectsInactive.Include);
            Assert.IsNotNull(settings, "Home has no Settings screen.");
            settings.HiddenRows = SettingsRows.None;

            workshop.Lantern.Clicked.Invoke();
            yield return null;

            Assert.IsTrue(settings.Screen.IsOpen, "Settings did not open.");
            Assert.AreEqual(GameSettingsBridge.HiddenRows, settings.HiddenRows, "The Workshop did not set the game's hidden rows.");
            UiTabBar tabs = settings.GetComponentInChildren<UiTabBar>();
            Assert.AreEqual(3, tabs.VisibleCount, "Audio, Display, Accessibility.");
            foreach (UiButton tab in tabs.GetComponentsInChildren<UiButton>())
            {
                Assert.AreNotEqual("Gameplay", LabelOf(tab), "The Gameplay tab shows.");
            }
            Assert.AreEqual("Accessibility", SelectedTabLabel(settings), "The lantern opens the third visible tab.");

            // Back closes Settings only, and the Workshop is on top again.
            _host.Back();
            yield return NestSceneTestKit.WaitFor(() => !settings.gameObject.activeSelf, FrameCap, "Settings did not close");
            Assert.AreSame(_rooms.Get(NestRoom.Workshop).Screen, _host.Top);
        }

        [UnityTest]
        public IEnumerator QueenStation_ShowsComingSoonToast()
        {
            yield return BootToHome();
            QueensChamber chamber = Room<QueensChamber>(NestRoom.QueensChamber);
            yield return OpenRoom(NestRoom.QueensChamber);

            chamber.Throne.Clicked.Invoke();
            yield return null;

            UiToasts toasts = Object.FindAnyObjectByType<UiToasts>();
            Assert.IsNotNull(toasts, "Home has no toasts.");
            Assert.AreEqual(UiStrings.ComingSoon, toasts.Current);
            Assert.AreSame(_rooms.Get(NestRoom.QueensChamber).Screen, _host.Top, "A toast never takes the top.");
        }

        [UnityTest]
        public IEnumerator Surface_AsksBeforeQuitting_FocusOnStay()
        {
            yield return BootToHome();
            Surface surface = Room<Surface>(NestRoom.Surface);
            yield return OpenRoom(NestRoom.Surface);

            surface.Exit.Clicked.Invoke();
            yield return null;
            yield return null;

            UiPopup popup = _host.Top != null ? _host.Top.GetComponent<UiPopup>() : null;
            Assert.IsNotNull(popup, "No popup on top after the tunnel exit.");
            Assert.AreEqual(ScreenKind.Popup, popup.Screen.Kind);
            GameObject focused = EventSystem.current.currentSelectedGameObject;
            Assert.IsNotNull(focused, "Nothing is focused.");
            Assert.IsTrue(focused.transform.IsChildOf(popup.transform), "Focus is not on the popup.");
            Assert.AreEqual(UiStrings.Stay, LabelOf(focused.GetComponent<UiButton>()), "Focus starts on Stay.");
            StringAssert.Contains(UiStrings.LeaveColony, AllText(popup));
        }

        [UnityTest]
        public IEnumerator LeaveColony_BackAnswersStay()
        {
            yield return BootToHome();
            Surface surface = Room<Surface>(NestRoom.Surface);
            yield return OpenRoom(NestRoom.Surface);

            UiPopup popup = surface.AskToLeave();
            yield return null;
            Assert.AreSame(popup.Screen, _host.Top, "The question is on top.");

            _host.Back();
            yield return NestSceneTestKit.WaitFor(() => !popup.gameObject.activeSelf, FrameCap, "The popup did not close");

            Assert.AreSame(_rooms.Get(NestRoom.Surface).Screen, _host.Top, "Back closed only the popup; the Surface stays open.");
            Assert.IsTrue(SceneManager.GetSceneByName(NestSceneTestKit.HomeScene).isLoaded, "Still in Home.");
            Assert.IsTrue(Application.isPlaying, "Back must not quit.");
        }

        [UnityTest]
        public IEnumerator EachRoom_OpensOverTheNest_AndBackReturns()
        {
            yield return BootToHome();
            UiScreen nest = _host.Top;
            Assert.IsNotNull(nest, "Nothing open at load: the nest should be the bottom screen.");

            foreach (NestRoom room in new[] { NestRoom.Surface, NestRoom.MapRoom, NestRoom.Workshop, NestRoom.QueensChamber })
            {
                NestRoomScreen screen = _rooms.Get(room);
                Assert.IsNotNull(screen, "Home has no screen for " + room);
                Assert.IsNotNull(screen.Painting.sprite, room + " has no painting.");
                Assert.AreEqual(new Vector2(640f, 360f), screen.Painting.sprite.rect.size, room + " painting is not 640x360.");
                Assert.Greater(screen.ButtonCount, 0, room + " has no buttons.");

                yield return OpenRoom(room);
                Assert.IsNotNull(EventSystem.current.currentSelectedGameObject, room + ": nothing focused.");
                Assert.IsTrue(EventSystem.current.currentSelectedGameObject.transform.IsChildOf(screen.transform), room + ": focus is not in the room.");

                _host.Back();
                yield return NestSceneTestKit.WaitFor(() => !screen.gameObject.activeSelf, FrameCap, room + " did not close on Back");
                Assert.AreSame(nest, _host.Top, "Back from " + room + " should land on the nest.");
            }
        }

        // ---- helpers ----

        // Bootstrap loads UI and Home itself; waits for the settings link, which Settings needs.
        private IEnumerator BootToHome()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            _rooms = Object.FindAnyObjectByType<NestRoomScreens>();
            Assert.IsNotNull(_rooms, "Home has no NestRoomScreens: rerun Tools > Hold the Hill > Build Nest Home.");
            _host = _rooms.GetComponentInParent<UiScreenHost>();
            Assert.IsNotNull(_host, "NestRoomScreens is not under the kit canvas.");

            NestSettingsLink link = Object.FindAnyObjectByType<NestSettingsLink>();
            yield return NestSceneTestKit.WaitFor(() => link != null && link.IsLinked, FrameCap, "Home never linked to Bootstrap's settings");
            yield return NestSceneTestKit.WaitFor(() => EventSystem.current != null, FrameCap, "No EventSystem");
        }

        private T Room<T>(NestRoom room) where T : Component
        {
            NestRoomScreen screen = _rooms.Get(room);
            Assert.IsNotNull(screen, "Home has no screen for " + room);
            T behaviour = screen.GetComponent<T>();
            Assert.IsNotNull(behaviour, room + " has no " + typeof(T).Name);
            return behaviour;
        }

        // Opens by code, as Task 7's nest will, and waits for the room to take focus.
        private IEnumerator OpenRoom(NestRoom room)
        {
            UiScreen screen = _rooms.Get(room).Screen;
            _host.Open(screen);
            yield return NestSceneTestKit.WaitFor(() => screen.IsTop, FrameCap, room + " is not on top");
            yield return NestSceneTestKit.WaitFor(() =>
                EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(screen.transform), FrameCap, room + " never took focus");
        }

        // One d-pad / arrow press, the way the EventSystem's input module sends it, then two frames.
        private static IEnumerator Move(MoveDirection direction)
        {
            EventSystem events = EventSystem.current;
            var move = new AxisEventData(events) { moveDir = direction };
            ExecuteEvents.Execute(events.currentSelectedGameObject, move, ExecuteEvents.moveHandler);
            yield return null;
            yield return null;
        }

        private static string LabelOf(UiButton button)
        {
            Assert.IsNotNull(button, "Not a kit button.");
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            return label != null ? label.text : null;
        }

        private static string SelectedTabLabel(SettingsScreen settings)
        {
            UiTabBar tabs = settings.GetComponentInChildren<UiTabBar>();
            Selectable selected = tabs.SelectedButton;
            Assert.IsNotNull(selected, "No tab selected.");
            return LabelOf(selected.GetComponent<UiButton>());
        }

        private static string AllText(Component root)
        {
            var text = new System.Text.StringBuilder();
            foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>())
            {
                text.Append(t.text).Append('|');
            }
            return text.ToString();
        }
    }
}
