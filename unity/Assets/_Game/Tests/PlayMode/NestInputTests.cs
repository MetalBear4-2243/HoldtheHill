using System.Collections;
using System.Collections.Generic;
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
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The nest's input and the camera glide (Task 7): keys and gamepad move the highlight and enter a room, mouse
    /// clicks go through the real EventSystem and the camera's Physics2DRaycaster, Back on the nest asks to leave,
    /// the glide can neither open two rooms nor stop between views, and Home from a level lands in the Map Room.
    /// Virtual devices from the Input System's test fixture; Bootstrap loads after the fixture is set up, so the
    /// kit's actions and the UI module bind to them. The player's settings file is set aside.
    /// </summary>
    public class NestInputTests : InputTestFixture
    {
        private const int FrameCap = 600;

        private UiScreenHost _host;
        private NestRoomScreens _rooms;
        private NestHome _home;
        private NestCamera _camera;
        private UiScreen _nest;

        public override void Setup()
        {
            base.Setup();
            NestSceneTestKit.BackUpSettings();
        }

        // Settings go back after the scenes are gone (Bootstrap saves a changed model as it unloads;
        // ReducedMotion_NoCameraMove changes it).
        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("NestInputTests_Clean");
        }

        [UnityTest]
        public IEnumerator ArrowRight_FromMapRoom_HighlightsWorkshop()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            yield return BootToHome();

            Assert.AreEqual(NestRoom.MapRoom, _home.Highlighted, "The nest opens with the Map Room highlighted.");
            Assert.AreSame(Hotspot(NestRoom.MapRoom), _home.Shown, "Keys mode: the Map Room glows at load.");

            yield return Tap(keyboard.rightArrowKey);

            Assert.AreEqual(NestRoom.Workshop, _home.Highlighted);
            Assert.AreSame(Hotspot(NestRoom.Workshop), _home.Shown, "The Workshop glows.");
            Assert.IsTrue(Hotspot(NestRoom.Workshop).Highlighted, "The Workshop's glow is on.");
            Assert.IsTrue(Hotspot(NestRoom.Workshop).Label.gameObject.activeInHierarchy, "The Workshop's name shows.");
            StringAssert.Contains(UiStrings.Workshop, Hotspot(NestRoom.Workshop).Label.GetComponentInChildren<TMP_Text>().text);
            AssertOneGlow();
            Assert.IsTrue(_camera.IsHome, "A highlight moves no camera.");
        }

        [UnityTest]
        public IEnumerator South_EntersHighlightedRoom()
        {
            Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
            yield return BootToHome();
            Assert.AreEqual(NestRoom.MapRoom, _home.Highlighted);

            yield return Tap(gamepad.buttonSouth);

            UiScreen map = _rooms.Get(NestRoom.MapRoom).Screen;
            yield return WaitRealtime(() => map.IsTop, 3f, "South did not open the Map Room");
            Assert.IsNull(_home.Shown, "No nest glow while a room is open.");
        }

        [UnityTest]
        public IEnumerator DoubleClickDuringGlide_OpensOneRoom()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            yield return BootToHome();
            Vector2 workshop = ScreenPointOf(NestRoom.Workshop);
            Vector2 mapRoom = ScreenPointOf(NestRoom.MapRoom);
            UiScreen map = _rooms.Get(NestRoom.MapRoom).Screen;
            int mapOpenings = 0;
            System.Action countMap = () => mapOpenings++;
            map.Opening += countMap;

            yield return Click(mouse, workshop);
            Assert.IsTrue(_home.IsGliding, "A click on the Workshop (through the EventSystem) did not start the glide.");
            yield return new WaitForSecondsRealtime(0.1f);

            // The second click lands on another room, still under the pointer early in the glide.
            Assert.AreSame(Hotspot(NestRoom.MapRoom).gameObject, FirstHitAt(mapRoom), "The second click's point is not on the Map Room.");
            yield return Click(mouse, mapRoom);
            yield return new WaitForSecondsRealtime(1f);
            map.Opening -= countMap;

            UiScreen screen = _rooms.Get(NestRoom.Workshop).Screen;
            Assert.AreSame(screen, _host.Top, "The Workshop is on top.");
            Assert.AreEqual(0, mapOpenings, "The Map Room opened.");
            foreach (NestRoom room in new[] { NestRoom.Surface, NestRoom.MapRoom, NestRoom.QueensChamber })
            {
                Assert.IsFalse(_rooms.Get(room).Screen.IsOpen, room + " opened too.");
            }
            Assert.AreEqual(Hotspot(NestRoom.Workshop).Framing, CameraOffset(), "The camera did not end on the Workshop's framing.");

            // One Back closes the one room and lands on the nest: the stack held one screen above it.
            _host.Back();
            yield return NestSceneTestKit.WaitFor(() => !screen.gameObject.activeSelf, FrameCap, "The Workshop did not close");
            Assert.AreSame(_nest, _host.Top, "More than one screen was above the nest.");
        }

        [UnityTest]
        public IEnumerator RightClickInRoom_IsBack_AndClosesOnlyThatRoom()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            yield return BootToHome();

            yield return Click(mouse, ScreenPointOf(NestRoom.Workshop));
            UiScreen workshop = _rooms.Get(NestRoom.Workshop).Screen;
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreSame(workshop, _host.Top, "The Workshop did not open.");

            // Right button on the room screen, through the kit's RightClick action.
            Press(mouse.rightButton);
            yield return null;
            Release(mouse.rightButton);
            yield return null;
            yield return NestSceneTestKit.WaitFor(() => !workshop.gameObject.activeSelf, FrameCap, "The right click did not close the Workshop");
            yield return new WaitForSecondsRealtime(1f);

            Assert.AreSame(_nest, _host.Top, "Right-click closed more than the one room, or left the nest.");
            Assert.IsFalse(_home.IsGliding, "Still gliding after the right click.");
            Assert.AreEqual(_camera.HomePosition, _camera.transform.position, "The camera is not back on the nest view.");
            foreach (NestRoom room in new[] { NestRoom.Surface, NestRoom.MapRoom, NestRoom.Workshop, NestRoom.QueensChamber })
            {
                Assert.IsFalse(_rooms.Get(room).Screen.gameObject.activeSelf, room + " is open.");
            }
        }

        [UnityTest]
        public IEnumerator BackDuringGlide_EndsOnNest()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            yield return BootToHome();

            _home.Enter(NestRoom.Workshop);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsTrue(_home.IsGliding, "Still gliding at 0.2 s.");
            Assert.AreNotEqual(_camera.HomePosition, _camera.transform.position, "The camera has started to move.");

            yield return Tap(keyboard.escapeKey);
            yield return new WaitForSecondsRealtime(1f);

            Assert.IsFalse(_home.IsGliding, "Still gliding a second after Back.");
            Assert.AreEqual(_camera.HomePosition, _camera.transform.position, "The camera is not on the nest view.");
            Assert.AreSame(_nest, _host.Top, "Something is open above the nest.");
            foreach (NestRoom room in new[] { NestRoom.Surface, NestRoom.MapRoom, NestRoom.Workshop, NestRoom.QueensChamber })
            {
                Assert.IsFalse(_rooms.Get(room).Screen.gameObject.activeSelf, room + " is open.");
            }
            Assert.IsTrue(_home.TakesInput, "The nest takes input again.");
        }

        [UnityTest]
        public IEnumerator ClickOnRoomUnderPopup_DoesNothing()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            yield return BootToHome();
            Surface surface = _rooms.Get(NestRoom.Surface).GetComponent<Surface>();
            UiPopup popup = surface.AskToLeave();
            Assert.IsNotNull(popup, "No popup.");
            yield return NestSceneTestKit.WaitFor(() => popup.Screen.IsTop, FrameCap, "The popup is not on top");

            Vector2 workshop = ScreenPointOf(NestRoom.Workshop);

            // The ray at the Workshop hits the popup's HitArea first, not the hotspot.
            var pointer = new PointerEventData(EventSystem.current) { position = workshop };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.Greater(hits.Count, 0, "Nothing under the pointer.");
            Assert.IsTrue(hits[0].gameObject.transform.IsChildOf(popup.transform),
                "The first hit is " + hits[0].gameObject.name + ", not the popup's.");

            yield return Click(mouse, workshop);
            yield return new WaitForSecondsRealtime(1f);

            Assert.AreSame(popup.Screen, _host.Top, "The popup is no longer on top.");
            Assert.IsFalse(_rooms.Get(NestRoom.Workshop).Screen.IsOpen, "The Workshop opened under the popup.");
            Assert.IsFalse(_home.IsGliding, "The camera glided under the popup.");
            Assert.IsTrue(_camera.IsHome);
        }

        [UnityTest]
        public IEnumerator BackOnNest_OpensLeaveColony()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            yield return BootToHome();

            yield return Tap(keyboard.escapeKey);
            yield return null;

            UiPopup popup = _host.Top != null ? _host.Top.GetComponent<UiPopup>() : null;
            Assert.IsNotNull(popup, "Back on the nest opened no popup.");
            Assert.AreEqual(ScreenKind.Popup, popup.Screen.Kind);
            StringAssert.Contains(UiStrings.LeaveColony, AllText(popup));
            yield return NestSceneTestKit.WaitFor(() => EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(popup.transform), FrameCap, "Focus never reached the popup");
            UiButton focused = EventSystem.current.currentSelectedGameObject.GetComponent<UiButton>();
            Assert.IsNotNull(focused, "Focus is not on a button.");
            Assert.AreEqual(UiStrings.Stay, focused.GetComponentInChildren<TMP_Text>(true).text, "Focus starts on Stay.");
            Assert.IsNull(_home.Shown, "No nest glow under the popup (one highlight).");
            Assert.AreSame(popup.Screen, _host.Top, "Opening the question must leave it on top, unanswered.");

            // Enter on Stay closes only the question: the same press must not also enter the highlighted room.
            yield return Tap(keyboard.enterKey);
            yield return AssertStayClosedOnlyThePopup(popup);
        }

        [UnityTest]
        public IEnumerator BackOnNest_GamepadSouthOnStay_EntersNoRoom()
        {
            Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
            yield return BootToHome();

            yield return Tap(gamepad.buttonEast);
            yield return null;
            UiPopup popup = _host.Top != null ? _host.Top.GetComponent<UiPopup>() : null;
            Assert.IsNotNull(popup, "East on the nest opened no popup.");
            yield return NestSceneTestKit.WaitFor(() => EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(popup.transform), FrameCap, "Focus never reached the popup");

            yield return Tap(gamepad.buttonSouth);
            yield return AssertStayClosedOnlyThePopup(popup);
        }

        [UnityTest]
        public IEnumerator OneHighlight_AcrossAModeSwitch()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            yield return BootToHome();
            UiInputMode mode = _host.GetComponent<UiInputMode>();

            // A click where nothing is (the letterbox corner) puts the kit in mouse mode; then the pointer moves
            // onto the Workshop.
            yield return Click(mouse, new Vector2(1f, 1f));
            Assert.AreEqual(UiInputKind.Mouse, mode.Kind, "The click did not switch the kit to mouse mode.");
            Set(mouse.position, ScreenPointOf(NestRoom.Workshop));
            yield return null;
            yield return null;
            Assert.AreSame(Hotspot(NestRoom.Workshop), _home.Shown, "Mouse mode: the hovered Workshop glows.");
            AssertOneGlow();

            yield return Tap(keyboard.leftArrowKey);
            Assert.AreEqual(UiInputKind.Keys, mode.Kind, "The arrow did not switch the kit to keys mode.");
            Assert.AreEqual(NestRoom.MapRoom, _home.Highlighted, "Left from the Workshop (last pointed at) is the Map Room.");
            Assert.AreSame(Hotspot(NestRoom.MapRoom), _home.Shown, "Keys mode: the keys room glows.");
            AssertOneGlow();
            Assert.IsFalse(Hotspot(NestRoom.Workshop).Highlighted, "The hovered Workshop still glows beside the keys room.");
        }

        [UnityTest]
        public IEnumerator HomeFromLevel_LandsInMapRoomWithHill()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return BootToHome();

            SceneLoader.Current.LoadLevel("L01_Meadow");
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            Assert.AreEqual("L01_Meadow", SceneLoader.Current.OpenLevelId);

            SceneLoader.Current.GoHome();
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return FindHome();

            MapRoom map = _rooms.Get(NestRoom.MapRoom).GetComponent<MapRoom>();
            yield return NestSceneTestKit.WaitFor(() => map.GetComponent<UiScreen>().IsTop, FrameCap, "Home did not land in the Map Room");
            yield return null;
            yield return null;
            Assert.AreEqual("L01_Meadow", map.SelectedLevelId, "The hill just played is picked.");
            Assert.AreSame(map.PinFor("L01_Meadow").gameObject, EventSystem.current.currentSelectedGameObject, "The Meadow pin has focus.");
            Assert.AreNotEqual(_camera.HomePosition, _camera.transform.position, "The camera frames the Map Room (no glide).");

            // Back from there goes to the nest view.
            _host.Back();
            yield return WaitRealtime(() => _camera.IsHome && _host.Top == _nest, 3f, "Back did not reach the nest view");
            Assert.AreEqual(_camera.HomePosition, _camera.transform.position);
        }

        [UnityTest]
        public IEnumerator ReducedMotion_NoCameraMove()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return BootToHome();
            GameSettingsBridge.Current.Host.Model.ReducedMotion = true;
            Vector3 start = _camera.transform.position;

            UiScreen map = _rooms.Get(NestRoom.MapRoom).Screen;
            _home.Enter(NestRoom.MapRoom);
            bool faded = false;
            float until = Time.realtimeSinceStartup + 3f;
            for (int frame = 0; Time.realtimeSinceStartup < until && !(map.IsTop && map.GetComponent<CanvasGroup>().alpha >= 1f); frame++)
            {
                Assert.AreEqual(start, _camera.transform.position, "The camera moved on frame " + frame + ".");
                if (map.IsOpen && map.GetComponent<CanvasGroup>().alpha < 1f) faded = true;
                yield return null;
            }
            Assert.IsTrue(map.IsTop, "The Map Room did not open.");
            Assert.AreEqual(start, _camera.transform.position, "The camera moved.");
            Assert.IsTrue(faded, "The room did not cross-fade in.");

            // Leaving reverses it: the kit closes the room at once, and its painting fades out over the nest.
            _host.Back();
            yield return null;
            Assert.IsFalse(map.gameObject.activeSelf, "The kit did not close the room at once with Reduced motion.");
            Assert.IsTrue(_home.IsFadingOut, "The room did not fade out (it vanished at once).");
            Assert.IsFalse(_home.TakesInput, "The nest takes input while the room is still fading out.");
            bool partly = false;
            float outUntil = Time.realtimeSinceStartup + 0.6f;
            for (int frame = 0; Time.realtimeSinceStartup < outUntil; frame++)
            {
                Assert.AreEqual(start, _camera.transform.position, "The camera moved on the way out, frame " + frame + ".");
                if (_home.IsFadingOut) partly = true;
                yield return null;
            }
            Assert.IsTrue(partly);
            Assert.IsFalse(_home.IsFadingOut, "Still fading out after 0.6 s.");
            Assert.AreSame(_nest, _host.Top);
            Assert.IsTrue(_home.TakesInput);
        }

        [UnityTest]
        public IEnumerator Glide_StaysOnWholePixels()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return BootToHome();
            Vector3 home = _camera.HomePosition;
            UiScreen map = _rooms.Get(NestRoom.MapRoom).Screen;

            _home.Enter(NestRoom.MapRoom);
            var seen = new HashSet<Vector2Int>();
            float until = Time.realtimeSinceStartup + 3f;
            for (int frame = 0; Time.realtimeSinceStartup < until && !map.IsOpen; frame++)
            {
                Vector3 offset = (_camera.transform.position - home) * NestCamera.PixelsPerUnit;
                Assert.AreEqual(Mathf.Round(offset.x), offset.x, 1e-4f, "Off the pixel grid on frame " + frame);
                Assert.AreEqual(Mathf.Round(offset.y), offset.y, 1e-4f, "Off the pixel grid on frame " + frame);
                seen.Add(new Vector2Int(Mathf.RoundToInt(offset.x), Mathf.RoundToInt(offset.y)));
                yield return null;
            }
            Assert.IsTrue(map.IsOpen, "The Map Room did not open after the glide.");
            Assert.AreEqual(Hotspot(NestRoom.MapRoom).Framing, CameraOffset(), "The glide ends on the room's framing.");
            Assert.Greater(seen.Count, 3, "The camera jumped instead of gliding.");
        }

        // ---- helpers ----

        private IEnumerator BootToHome()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return FindHome();

            NestSettingsLink link = Object.FindAnyObjectByType<NestSettingsLink>();
            yield return NestSceneTestKit.WaitFor(() => link != null && link.IsLinked, FrameCap, "Home never linked to Bootstrap's settings");
            yield return NestSceneTestKit.WaitFor(() => EventSystem.current != null, FrameCap, "No EventSystem");
            ResolveUiModuleBindings();
            yield return NestSceneTestKit.WaitFor(() => _home.TakesInput, FrameCap, "The nest never took input");
        }

        // The UI scene's EventSystem runs the Input System's shared DefaultInputActions asset, which stays loaded
        // between tests and, under the test fixture, stays bound to no device (0 controls: the module never sees
        // the test mouse; toggling the module or the map does not rebind it). The module is given a fresh copy of the
        // same default actions, which binds to the fixture's devices. Clicks still go through the scene's own
        // EventSystem, input module and raycasters; a player has its devices before the actions load, so this is a
        // test-fixture matter only.
        private static void ResolveUiModuleBindings()
        {
            var module = EventSystem.current.currentInputModule as InputSystemUIInputModule;
            Assert.IsNotNull(module, "The EventSystem has no InputSystemUIInputModule.");
            if (module.leftClick == null || module.leftClick.action == null || module.leftClick.action.controls.Count == 0)
            {
                module.AssignDefaultActions();
            }
        }

        // Waits on unscaled (real) time, not frames: a batch run draws hundreds of frames in the half second a
        // glide takes.
        private static IEnumerator WaitRealtime(System.Func<bool> done, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
            Assert.IsTrue(done(), $"{what} (waited {seconds} s).");
        }

        private IEnumerator FindHome()
        {
            yield return NestSceneTestKit.WaitFor(() => Object.FindAnyObjectByType<NestHome>() != null, FrameCap, "Home has no NestHome: rerun Tools > Hold the Hill > Build Nest Home");
            _home = Object.FindAnyObjectByType<NestHome>();
            _rooms = Object.FindAnyObjectByType<NestRoomScreens>();
            _camera = Object.FindAnyObjectByType<NestCamera>();
            Assert.IsNotNull(_rooms, "Home has no NestRoomScreens.");
            Assert.IsNotNull(_camera, "The Home camera has no NestCamera.");
            _host = _rooms.GetComponentInParent<UiScreenHost>();
            _nest = _home.GetComponent<UiScreen>();
            Assert.IsNotNull(_nest, "NestHome is not on the nest screen.");
        }

        private NestRoomHotspot Hotspot(NestRoom room)
        {
            foreach (NestRoomHotspot hotspot in Object.FindObjectsByType<NestRoomHotspot>())
            {
                if (hotspot.Room == room) return hotspot;
            }
            Assert.Fail("No hotspot for " + room);
            return null;
        }

        // After Stay: the popup closed, the nest is on top and stays still, and no room opens or starts to.
        private IEnumerator AssertStayClosedOnlyThePopup(UiPopup popup)
        {
            yield return NestSceneTestKit.WaitFor(() => !popup.gameObject.activeSelf, FrameCap, "The popup did not close");
            Assert.IsFalse(_home.IsGliding, "Stay also started a glide into a room.");
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreSame(_nest, _host.Top, "Something is open above the nest.");
            Assert.IsFalse(_home.IsGliding, "The camera is gliding.");
            Assert.IsTrue(_camera.IsHome, "The camera left the nest view.");
            foreach (NestRoom room in new[] { NestRoom.Surface, NestRoom.MapRoom, NestRoom.Workshop, NestRoom.QueensChamber })
            {
                Assert.IsFalse(_rooms.Get(room).Screen.gameObject.activeSelf, room + " opened.");
            }
        }

        private Vector2Int CameraOffset()
        {
            Vector3 offset = (_camera.transform.position - _camera.HomePosition) * NestCamera.PixelsPerUnit;
            return new Vector2Int(Mathf.RoundToInt(offset.x), Mathf.RoundToInt(offset.y));
        }

        private static GameObject FirstHitAt(Vector2 point)
        {
            var pointer = new PointerEventData(EventSystem.current) { position = point };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        private void AssertOneGlow()
        {
            int glowing = 0;
            foreach (NestRoomHotspot hotspot in Object.FindObjectsByType<NestRoomHotspot>())
            {
                if (hotspot.Highlighted) glowing++;
                Assert.AreEqual(hotspot.Highlighted, hotspot.Label.gameObject.activeSelf, hotspot.Room + ": glow and name disagree.");
            }
            Assert.LessOrEqual(glowing, 1, "More than one room glows.");
        }

        // The middle of a room's shape on the screen, with the camera on the nest view.
        private Vector2 ScreenPointOf(NestRoom room)
        {
            Camera view = _camera.GetComponent<Camera>();
            Vector3 centre = Hotspot(room).GetComponent<PolygonCollider2D>().bounds.center;
            Vector3 point = view.WorldToScreenPoint(centre);
            return new Vector2(Mathf.Round(point.x), Mathf.Round(point.y));
        }

        private IEnumerator Click(Mouse mouse, Vector2 at)
        {
            Set(mouse.position, at);
            yield return null;
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return null;
        }

        private IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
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
