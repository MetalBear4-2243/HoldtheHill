using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Nilly.GameUiKit.UGui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// <see cref="UiScreenHost"/> built from nothing at run time, with no scene: what a game that copies the
    /// package meets (fixes of the final review: draw order, Back without the UI module, two hosts,
    /// <see cref="UiScreenHost.IsHidden"/>, a transition left unwired). These run in any project.
    /// </summary>
    public class UiScreenHostBareTests : InputTestFixture
    {
        private readonly List<Object> _made = new List<Object>();
        private Keyboard _keyboard;
        private Gamepad _pad;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            _made.Clear();
        }

        public override void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }

            _made.Clear();
            base.TearDown();
        }

        // ---------- fix 1: draw order follows the stack ----------

        [UnityTest]
        public IEnumerator AScreenOpenedOverALaterSibling_IsMovedToTheEnd_SoItDrawsAbove()
        {
            UiScreenHost host = MakeHost("Host", null);
            UiScreen early = MakeScreen(host, "Early");
            UiScreen late = MakeScreen(host, "Late");
            host.gameObject.SetActive(true);

            late.Open();
            yield return null;
            Assert.Less(early.transform.GetSiblingIndex(), late.transform.GetSiblingIndex(), "made in this order");

            early.Open(); // an earlier sibling opened over a later one
            yield return null;

            Assert.AreSame(early, host.Top, "on top of the stack");
            Assert.AreEqual(host.transform.childCount - 1, early.transform.GetSiblingIndex(),
                "the last sibling, so uGUI draws it above the screen under it");
        }

        // ---------- fix 2: Back works without the UI module owning Cancel ----------

        [UnityTest]
        public IEnumerator BackWorks_WhenTheUiModuleRunsAnotherActionAsset([Values(false, true)] bool gamepad)
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            _made.Add(asset);
            InputActionMap map = asset.AddActionMap("UI");
            InputAction cancel = map.AddAction("Cancel", InputActionType.Button);
            cancel.AddBinding("<Keyboard>/escape");
            cancel.AddBinding("<Gamepad>/buttonEast");
            Assert.IsFalse(cancel.enabled, "nobody has switched the host's Cancel on");

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            _made.Add(events); // the module makes and runs its own default actions: a different asset

            UiScreenHost host = MakeHost("Host", cancel);
            UiScreen screen = MakeScreen(host, "Only");
            host.gameObject.SetActive(true);
            screen.Open();
            yield return null;
            Assert.IsTrue(host.IsOpen(screen));

            yield return Tap(gamepad ? _pad.buttonEast : (ButtonControl)_keyboard.escapeKey);

            Assert.IsFalse(screen.gameObject.activeSelf, "Back closed the screen (no transition: at once)");

            host.gameObject.SetActive(false);
            Assert.IsFalse(cancel.enabled, "the host switches off the action it switched on");
        }

        [UnityTest]
        public IEnumerator TheHost_LeavesOnAnActionSomeoneElseSwitchedOn()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            _made.Add(asset);
            InputAction cancel = asset.AddActionMap("UI").AddAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
            cancel.Enable(); // as the UI module does when it runs the same asset

            UiScreenHost host = MakeHost("Host", cancel);
            host.gameObject.SetActive(true);
            yield return null;
            host.gameObject.SetActive(false);

            Assert.IsTrue(cancel.enabled, "not the host's to switch off");
            cancel.Disable();
        }

        // ---------- fix 4: two hosts ----------

        [UnityTest]
        public IEnumerator ASecondEnabledHost_LogsAWarningNamingBoth()
        {
            UiScreenHost first = MakeHost("FirstHost", null);
            first.gameObject.SetActive(true);
            UiScreenHost second = MakeHost("SecondHost", null);

            LogAssert.Expect(LogType.Warning, new Regex("Two UiScreenHosts.*SecondHost.*FirstHost"));
            second.gameObject.SetActive(true);
            yield return null;

            second.gameObject.SetActive(false);
            first.gameObject.SetActive(false);
            first.gameObject.SetActive(true); // alone again: no warning
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        // ---------- fix 5: IsHidden, HiddenChanged, TopChanged ----------

        [UnityTest]
        public IEnumerator AScreenOpenedAbove_HidesTheOneUnder_AndTheHostSaysSo()
        {
            UiScreenHost host = MakeHost("Host", null);
            UiScreen under = MakeScreen(host, "Under");
            UiScreen above = MakeScreen(host, "Above");
            UiScreen popup = MakeScreen(host, "Popup", ScreenKind.Popup);
            host.gameObject.SetActive(true);
            under.Open();
            yield return null;

            var hidden = new List<string>();
            var tops = new List<string>();
            host.HiddenChanged += (screen, isHidden) => hidden.Add(screen.name + " " + isHidden);
            host.TopChanged += top => tops.Add(top != null ? top.name : "none");

            popup.Open();
            Assert.IsFalse(host.IsHidden(under), "a popup covers nothing");
            Assert.AreEqual(0, hidden.Count);
            popup.Close();

            above.Open();
            Assert.IsTrue(host.IsHidden(under), "covered by a screen");
            Assert.IsFalse(host.IsHidden(above));
            CollectionAssert.AreEqual(new[] { "Under True" }, hidden);

            above.Close();
            Assert.IsFalse(host.IsHidden(under), "uncovered");
            CollectionAssert.AreEqual(new[] { "Under True", "Under False" }, hidden);
            CollectionAssert.AreEqual(new[] { "Popup", "Under", "Above", "Under" }, tops);
            yield return null;
        }

        // ---------- fix 6: a transition left unwired ----------

        [UnityTest]
        public IEnumerator ATransitionMissingItsFields_LogsAnError_AndOpensAndClosesAtOnce()
        {
            UiScreenHost host = MakeHost("Host", null);
            UiScreen screen = MakeScreen(host, "Unwired");
            screen.gameObject.AddComponent<UiTransition>(); // no group, panel or skin
            screen.GetComponent<CanvasGroup>().alpha = 0f;
            UiScreen second = MakeScreen(host, "After");
            host.gameObject.SetActive(true);

            LogAssert.Expect(LogType.Error, new Regex("UiTransition on 'Unwired'.*_group.*_panel.*_skin"));
            screen.Open();
            yield return null;

            Assert.IsTrue(host.IsOpen(screen), "open");
            Assert.AreEqual(1f, screen.GetComponent<CanvasGroup>().alpha, "shown at once");

            second.Open(); // the stack still delivers its events
            Assert.AreSame(second, host.Top);
            Assert.IsTrue(host.IsHidden(screen));
            second.Close();
            yield return null;

            Assert.AreEqual(BackResult.Closed, host.Back());
            yield return null;
            Assert.IsFalse(screen.gameObject.activeSelf, "closed at once");
            LogAssert.NoUnexpectedReceived();
        }

        // ---------- fix 3: scenes this project may not have ----------

        [Test]
        public void RequireScene_IgnoresTheTest_WhenTheSceneIsMissing()
        {
            Assert.Throws<IgnoreException>(() => UGuiDriver.RequireScene("Assets/NoSuchFolder/NoSuchScene.unity"));
        }

        // ---------- helpers ----------

        // An inactive host on its own canvas; activate it when its screens are made.
        private UiScreenHost MakeHost(string name, InputAction cancel)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            _made.Add(go);
            go.SetActive(false);
            var host = go.AddComponent<UiScreenHost>();
            if (cancel != null) Set(host, "_cancel", InputActionReference.Create(cancel));
            return host;
        }

        // An inactive screen under the host, with no transition and no controls.
        private UiScreen MakeScreen(UiScreenHost host, string name, ScreenKind kind = ScreenKind.Screen)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.SetActive(false);
            go.transform.SetParent(host.transform, false);
            var screen = go.AddComponent<UiScreen>();
            Set(screen, "_kind", kind);
            return screen;
        }

        private static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, target.GetType().Name + " has no field " + field);
            info.SetValue(target, value);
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
    }
}
