using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Builder helpers that put the kingdom-kit components on existing UI. Each one is safe to run again: it
    /// reuses a component that is already there and only rewrites its settings. Nothing changes on screen until a
    /// kit is shown (see <see cref="KitElement"/>).
    /// </summary>
    internal static class KitDressing
    {
        /// <summary>Kit piece on an Image.</summary>
        internal static KitImage Image(Image image, KitSlot slot, bool animate = true)
        {
            KitImage kit = Ensure<KitImage>(image.gameObject);
            kit.SetForBuilder(slot, animate);
            return kit;
        }

        /// <summary>Kit font on a text; the colour comes from the kit piece it sits on.</summary>
        internal static KitText Text(TMP_Text text, KitText.Role role, KitSlot colourFrom, bool useKitColour = true)
        {
            KitText kit = Ensure<KitText>(text.gameObject);
            kit.SetForBuilder(role, useKitColour, colourFrom);
            return kit;
        }

        /// <summary>A button in the kit's button pieces, with its labels in the body font.</summary>
        internal static void Button(Button button, KitSlot normal = KitSlot.ButtonNormal)
        {
            Button(button, normal, KitSlot.ButtonHover, KitSlot.ButtonPressed, KitSlot.ButtonDisabled);
        }

        /// <summary>A button with its own four looks (F6: Next Wave, Burrow All, Charge, Fight).</summary>
        internal static void Button(Button button, KitSlot normal, KitSlot hover, KitSlot pressed, KitSlot disabled)
        {
            if (button.targetGraphic is Image graphic)
            {
                Image(graphic, normal);
            }

            Ensure<KitButton>(button.gameObject).SetForBuilder(hover, pressed, disabled);
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                Text(label, KitText.Role.Body, normal);
            }
        }

        /// <summary>
        /// A kit piece behind a group with no box of its own (the pause and result menus sit straight on a
        /// full-screen dimmer). Clear with no kit, so the team's look is unchanged.
        /// </summary>
        internal static KitImage Frame(Transform parent, string name, Vector2 position, Vector2 size, KitSlot slot)
        {
            Transform old = parent.Find(name);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            Image image = AlphaRunFrameBuilder.MakeImage(parent, name, new Color(1f, 1f, 1f, 0f), parent.gameObject.layer);
            image.raycastTarget = false;
            AlphaRunFrameBuilder.Anchor(image.rectTransform, new Vector2(0.5f, 0.5f), position, size);
            image.transform.SetAsFirstSibling();
            return Image(image, slot);
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }
    }
}
