using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nilly.GameUiKit.EditorTools
{
    /// <summary>
    /// What the kit's builders share: the kit's menu input asset and the two lookups that fail loudly when an
    /// asset is missing. In the package so the builders do not depend on a project's own editor code.
    /// </summary>
    public static class KitEditorAssets
    {
        /// <summary>The kit's menu input, in the package so every screen and game shares the one asset.</summary>
        public const string InputPath = "Packages/com.nilly.gameuikit/Runtime/Input/KitUi.inputactions";

        /// <summary>
        /// The reference to one action of <see cref="InputPath"/>. The importer adds two per action: one keyed
        /// by the action's id and a hidden one keyed by its name, kept for old projects. Both work, but only the
        /// first survives renaming the action, and load order decides which comes first, so take the visible one.
        /// </summary>
        public static InputActionReference Action(string name)
        {
            InputActionReference found = AssetDatabase.LoadAllAssetsAtPath(InputPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(reference => (reference.hideFlags & HideFlags.HideInHierarchy) == 0
                    && reference.action != null && reference.action.name == name);
            if (found == null) throw new FileNotFoundException("No action named " + name + " in " + InputPath);
            return found;
        }

        public static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException("No " + typeof(T).Name + " at " + path);
            return asset;
        }
    }
}
