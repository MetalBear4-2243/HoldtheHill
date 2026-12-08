using System;
using Nilly.GameUiKit.EditorTools;
using Nilly.GameUiKit.UGui;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes the two <see cref="UiSkin"/> assets, Hold the Hill and Plain, and only fills what is missing: an
/// asset that exists keeps every value a person set, and only its empty sprite slots and empty font are
/// filled (milestone 2, step 6). A new asset starts from the defaults in <see cref="UiSkin"/>, which are the
/// Hold the Hill values; Plain's colours are written once, when its asset is made.
/// Menu: Tools > Game UI Kit > Build Skins.
/// </summary>
public static class UiSkinBuilder
{
    // Every path of the skins is in this block. They live in the package (task 9).
    public const string HoldTheHillAsset = "Packages/com.nilly.gameuikit/Skins/HoldTheHill/HoldTheHill.asset";
    public const string PlainAsset = "Packages/com.nilly.gameuikit/Skins/Plain/Plain.asset";
    private const string HoldTheHillSprites = "Packages/com.nilly.gameuikit/Skins/HoldTheHill/Sprites/";
    private const string PlainSprites = "Packages/com.nilly.gameuikit/Skins/Plain/Sprites/";
    private const string SharedFont = "Packages/com.nilly.gameuikit/Skins/HoldTheHill/Font/HoldTheHillPixel-TMP.asset"; // Plain draws with it too

    [MenuItem("Tools/Game UI Kit/Build Skins")]
    public static void Build()
    {
        Ensure(HoldTheHillAsset, HoldTheHillSprites, null);
        Ensure(PlainAsset, PlainSprites, plain =>
        {
            plain.FindProperty("_text").colorValue = new Color32(0x20, 0x26, 0x2E, 0xFF);
            plain.FindProperty("_textDim").colorValue = new Color32(0x56, 0x60, 0x6B, 0xFF);
            plain.FindProperty("_title").colorValue = new Color32(0x1F, 0x5F, 0xA8, 0xFF);
            plain.FindProperty("_background").colorValue = new Color32(0xE9, 0xE7, 0xE2, 0xFF);
        });
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// The skin at a path, made or filled first if anything is missing. Call it after the scene is open:
    /// opening a scene unloads loose assets (UNITY_RULES, traps).
    /// </summary>
    public static UiSkin Load(string assetPath)
    {
        Build();
        return AssetDatabase.LoadAssetAtPath<UiSkin>(assetPath);
    }

    // Makes the asset when missing (setting the colours of a new one), then fills the empty slots and font.
    private static void Ensure(string assetPath, string spriteFolder, Action<SerializedObject> newColours)
    {
        var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(assetPath);
        bool created = skin == null;
        if (created)
        {
            skin = ScriptableObject.CreateInstance<UiSkin>();
            AssetDatabase.CreateAsset(skin, assetPath);
        }

        var serialized = new SerializedObject(skin);
        if (created) newColours?.Invoke(serialized);

        foreach (UiSkinSlot slot in Enum.GetValues(typeof(UiSkinSlot)))
        {
            SerializedProperty property = serialized.FindProperty(UiSkin.FieldName(slot));
            if (property == null) throw new MissingFieldException(nameof(UiSkin), UiSkin.FieldName(slot));
            if (property.objectReferenceValue != null) continue;
            property.objectReferenceValue = KitEditorAssets.Require<Sprite>(spriteFolder + slot + ".png");
        }

        SerializedProperty font = serialized.FindProperty("_font");
        if (font.objectReferenceValue == null) font.objectReferenceValue = KitEditorAssets.Require<TMP_FontAsset>(SharedFont);

        if (serialized.hasModifiedProperties)
        {
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(skin);
            Debug.Log("[Skin] filled " + assetPath);
        }
    }
}
