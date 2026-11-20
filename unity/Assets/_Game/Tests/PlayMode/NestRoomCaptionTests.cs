using System.Collections;
using HoldTheHill.Features.Home;
using Nilly.GameUiKit.UGui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// A room object's name caption follows the kit's one-highlight rule: with keys it shows on the focused object,
    /// with the mouse it shows on the object under the pointer and hides when the pointer leaves (ruling K21).
    /// Uses the Input System's test fixture for a virtual mouse, as the kit's own input tests do; Bootstrap loads
    /// after the fixture is set up, so the kit's actions bind to the test devices.
    /// </summary>
    public class NestRoomCaptionTests : InputTestFixture
    {
        private const int FrameCap = 600;

        public override void Setup()
        {
            base.Setup();
            NestSceneTestKit.BackUpSettings();
        }

        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            yield return NestSceneTestKit.UnloadGameScenes("NestRoomCaptionTests_Clean");
        }

        public override void TearDown()
        {
            NestSceneTestKit.RestoreSettings();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator RoomObject_CaptionShowsOnHover_WithTheMouse()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();

            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            var rooms = Object.FindAnyObjectByType<NestRoomScreens>();
            Assert.IsNotNull(rooms, "Home has no NestRoomScreens.");
            UiScreenHost host = rooms.GetComponentInParent<UiScreenHost>();
            yield return NestSceneTestKit.WaitFor(() => EventSystem.current != null, FrameCap, "No EventSystem");

            NestRoomScreen screen = rooms.Get(NestRoom.QueensChamber);
            QueensChamber chamber = screen.GetComponent<QueensChamber>();
            host.Open(screen.Screen);
            yield return NestSceneTestKit.WaitFor(() => EventSystem.current.currentSelectedGameObject == chamber.Throne.gameObject,
                FrameCap, "The throne never took focus");

            NestRoomCaption throne = chamber.Throne.GetComponent<NestRoomCaption>();
            NestRoomCaption table = chamber.Table.GetComponent<NestRoomCaption>();
            Assert.IsNotNull(throne, "Room objects have no NestRoomCaption.");
            Assert.IsTrue(throne.Shown, "Keys mode: the focused throne shows its caption.");
            Assert.IsFalse(table.Shown, "Keys mode: an unfocused station shows no caption.");

            // A mouse click makes the kit's input mode Mouse (its own rule: any press counts). Bottom-left corner:
            // only the room's HitArea is there.
            Set(mouse.position, new Vector2(1f, 1f));
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return null;
            UiInputMode mode = host.GetComponent<UiInputMode>();
            Assert.AreEqual(UiInputKind.Mouse, mode.Kind, "The click did not switch the kit to mouse mode.");
            Assert.IsFalse(throne.Shown, "Mouse mode: focus alone shows no caption (one highlight, as in the kit).");

            var pointer = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(table.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
            Assert.IsTrue(table.Shown, "Hovering the table shows its caption.");
            ExecuteEvents.Execute(table.gameObject, pointer, ExecuteEvents.pointerExitHandler);
            Assert.IsFalse(table.Shown, "Leaving the table hides its caption.");
        }
    }
}
