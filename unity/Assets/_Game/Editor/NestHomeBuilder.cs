using HoldTheHill.Core.Audio;
using HoldTheHill.Core.Settings;
using Nilly.GameUiKit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Builds the nest home screen's pieces. For now: the settings objects in Bootstrap and the kit's
    /// prefab-mode environment. Every step is idempotent: a second run changes nothing.
    /// </summary>
    public static class NestHomeBuilder
    {
        private const string BootstrapScenePath = "Assets/_Game/Scenes/Bootstrap.unity";
        private const string PrefabEnvironmentPath = "Packages/com.nilly.gameuikit/Prefabs/PrefabEnvironment.unity";
        private const string SettingsObjectName = "Settings";

        /// <summary>Adds SettingsHost and GameSettingsBridge to Bootstrap if missing and wires the bridge.</summary>
        public static void WireBootstrap()
        {
            Scene scene = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);

            SettingsHost host = Object.FindAnyObjectByType<SettingsHost>();
            GameSettingsBridge bridge = Object.FindAnyObjectByType<GameSettingsBridge>();
            AudioManager audio = Object.FindAnyObjectByType<AudioManager>();
            if (audio == null)
            {
                Debug.LogError("Bootstrap has no AudioManager; the settings bridge has nothing to drive. Nothing saved: fix Bootstrap and rerun.");
                return;
            }

            GameObject holder = host != null ? host.gameObject : bridge != null ? bridge.gameObject : new GameObject(SettingsObjectName);
            if (host == null)
            {
                host = holder.AddComponent<SettingsHost>();
            }
            if (bridge == null)
            {
                bridge = holder.AddComponent<GameSettingsBridge>();
            }

            var so = new SerializedObject(bridge);
            so.FindProperty("_host").objectReferenceValue = host;
            so.FindProperty("_audio").objectReferenceValue = audio;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            EnsurePrefabEnvironment();
        }

        // Prefab Mode opens UI prefabs in the kit's environment scene (32 pixels per unit, not Unity's 100).
        // Writes ProjectSettings/EditorSettings.asset (kit wiring checklist, item 8).
        private static void EnsurePrefabEnvironment()
        {
            var environment = AssetDatabase.LoadAssetAtPath<SceneAsset>(PrefabEnvironmentPath);
            if (environment == null)
            {
                Debug.LogError("Kit prefab environment scene is missing: " + PrefabEnvironmentPath);
                return;
            }
            if (EditorSettings.prefabUIEnvironment != environment)
            {
                EditorSettings.prefabUIEnvironment = environment;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
