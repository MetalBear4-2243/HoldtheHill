using TMPro;
using UnityEngine;

namespace HoldTheHill.Core
{
    /// <summary>
    /// Makes a small piece of text in the world (not on a canvas), with an optional dark box behind
    /// it so it reads on any ground: the tag over a power-up drop, a hazard's warning. Made in code,
    /// so no prefab has to carry one.
    /// </summary>
    public static class WorldLabel
    {
        private static readonly Color BoxColor = new Color(0.06f, 0.08f, 0.07f, 0.85f);
        private static Sprite s_box;

        /// <summary>
        /// A centred text object at <paramref name="position"/>. <paramref name="size"/> is its box in
        /// world units; with <paramref name="boxed"/> a dark box of that size sits behind the text.
        /// </summary>
        public static TextMeshPro Make(string name, Vector3 position, Vector2 size, float fontSize, int sortingOrder, bool boxed)
        {
            var go = new GameObject(name);
            go.transform.position = position;

            var text = go.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = size;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = fontSize;
            text.enableAutoSizing = true;
            text.fontSizeMin = fontSize * 0.5f;
            text.fontSizeMax = fontSize;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.color = Color.white;
            text.sortingOrder = sortingOrder;

            if (boxed)
            {
                var box = new GameObject("Box");
                box.transform.SetParent(go.transform, false);
                // The box sprite is one unit square, so its scale is its size.
                box.transform.localScale = new Vector3(size.x + 0.2f, size.y + 0.1f, 1f);
                var renderer = box.AddComponent<SpriteRenderer>();
                renderer.sprite = BoxSprite();
                renderer.color = BoxColor;
                renderer.sortingOrder = sortingOrder - 1;
            }

            return text;
        }

        // One white unit square, shared by every box. Made again if a scene sweep destroyed it.
        private static Sprite BoxSprite()
        {
            if (s_box == null)
            {
                Texture2D white = Texture2D.whiteTexture;
                s_box = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
                s_box.name = "WorldLabelBox";
            }

            return s_box;
        }
    }
}
