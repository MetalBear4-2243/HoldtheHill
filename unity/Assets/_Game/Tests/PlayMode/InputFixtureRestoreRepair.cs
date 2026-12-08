using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Puts back the Input System's native before-update hook that <c>InputTestFixture</c>'s TearDown drops, so the
    /// PlayMode test classes may run in any order (no more naming a class for its place in the run).
    /// </summary>
    /// <remarks>
    /// <para>The fault (Input System 1.20.0, the version in Packages/manifest.json): <c>InputTestFixture.TearDown</c>
    /// restores the saved input system through <c>InputManager.InstallRuntime</c>. Given the same native runtime it
    /// already had, that clears <c>NativeInputRuntime.onBeforeUpdate</c> and hooks it again only if the manager has
    /// before-update listeners at that moment, but it leaves the manager's <c>m_NativeBeforeUpdateHooked</c> flag set.
    /// <c>InstallBeforeUpdateHookIfNecessary</c> trusts the flag, so <see cref="InputSystem.onBeforeUpdate"/> never
    /// fires again outside a fixture for the rest of the run.</para>
    /// <para>What it breaks: a plain (non-fixture) test that switches actions on after that point hooks each action
    /// state's one-time initial state check on that dead event, and the hook is never taken off. The input manager
    /// then holds the action state, the state holds its <see cref="InputActionAsset"/> (the kit's KitUi), and Unity
    /// cannot unload the asset at the next scene load. The next <c>InputTestFixture</c> test switches the same asset's
    /// actions on again; they keep their old state, which belongs to the saved outer input system and is never told
    /// about the fixture's virtual devices, so keys, pad and mouse buttons do nothing. Seen as "a fixture class, then
    /// a plain class that boots Home, then a fixture class": NestInputTests failed 2 of 4 after a probe fixture and
    /// NestAmbienceTests, and passed 4 of 4 with this repair (2026-12-08).</para>
    /// <para>The repair: the restore always ends with <c>InputManager.ApplySettings</c>, which raises
    /// <see cref="InputSystem.onSettingsChange"/> on the restored manager. This listener, added to the outer manager
    /// before the first test of the namespace, hooks the native before-update call again whenever the flag says
    /// hooked but nothing is. Reflection on internals: if a package update renames them, every test fails with the
    /// message below instead of quietly going back to order-dependent input.</para>
    /// </remarks>
    [SetUpFixture]
    public class InputFixtureRestoreRepair
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [OneTimeSetUp]
        public void AddRepair()
        {
            InputSystem.onSettingsChange += RepairAfterRestore;
            Repair(); // a fixture in an earlier assembly may have dropped it already
        }

        [OneTimeTearDown]
        public void RemoveRepair()
        {
            InputSystem.onSettingsChange -= RepairAfterRestore;
        }

        private static void RepairAfterRestore() => Repair();

        /// <summary>
        /// Hooks the current input manager's native before-update call again if its flag says hooked but the runtime
        /// has no hook. True when it had to.
        /// </summary>
        internal static bool Repair()
        {
            FieldInfo managerField = typeof(InputSystem).GetField("s_Manager", BindingFlags.Static | BindingFlags.NonPublic);
            object manager = managerField?.GetValue(null);
            if (manager == null)
            {
                return false;
            }

            Type managerType = manager.GetType();
            FieldInfo hookedField = managerType.GetField("m_NativeBeforeUpdateHooked", Instance);
            FieldInfo runtimeField = managerType.GetField("m_Runtime", Instance);
            MethodInfo install = managerType.GetMethod("InstallBeforeUpdateHookIfNecessary", Instance);
            object runtime = runtimeField?.GetValue(manager);
            PropertyInfo hookProperty = runtime?.GetType().GetProperty("onBeforeUpdate", Instance);
            if (hookedField == null || install == null || runtime == null || hookProperty == null)
            {
                throw new InvalidOperationException(
                    "InputFixtureRestoreRepair: the Input System internals it repairs have changed (InputManager.m_NativeBeforeUpdateHooked, "
                    + "m_Runtime, InstallBeforeUpdateHookIfNecessary, IInputRuntime.onBeforeUpdate). Check whether the new package still "
                    + "drops the native before-update hook in InputTestFixture.TearDown; remove this class if not, else update the names.");
            }

            if (!(bool)hookedField.GetValue(manager) || hookProperty.GetValue(runtime) != null)
            {
                return false;
            }

            hookedField.SetValue(manager, false);
            install.Invoke(manager, null);
            Debug.Log("InputFixtureRestoreRepair: hooked InputSystem.onBeforeUpdate again after an InputTestFixture restore.");
            return true;
        }
    }
}
