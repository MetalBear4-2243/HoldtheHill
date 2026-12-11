using UnityEngine;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// Marks the besieged hill as the rival's (owner, 2026-12-08): a black swallow-tailed flag with a white
    /// cross on top of it, and the hill itself drawn darker. Every siege gets both, so the enemy hill never
    /// depends on its label or on colour alone; it matters most when a colony besieges a hill of its own kingdom
    /// (Fire against Fire), where both hills are the same picture.
    /// The flag is drawn in code, so it needs no art file and reads the same in every kingdom.
    /// </summary>
    public static class RivalHillMark
    {
        public const string FlagName = "Rival Flag";
        public const int FlagWidth = 16;
        public const int FlagHeight = 22;
        private const float PixelsPerUnit = 20f;

        /// <summary>The besieged hill is drawn this much darker (a multiply tint; white is unchanged).</summary>
        public static readonly Color HillTint = new Color(0.58f, 0.58f, 0.66f, 1f);

        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Black = new Color32(16, 14, 18, 255);
        private static readonly Color32 White = new Color32(255, 255, 255, 255);
        private static readonly Color32 Pole = new Color32(74, 70, 78, 255);

        private static Sprite s_flag;

        /// <summary>
        /// The flag's pixels, row 0 at the bottom: a pole up the left side, and at its top a black pennant with a
        /// white edge, a notch cut into its free end and a white cross on it.
        /// </summary>
        public static Color32[] FlagPixels()
        {
            var pixels = new Color32[FlagWidth * FlagHeight];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Clear;

            const int clothLeft = 2, clothRight = FlagWidth - 1, clothBottom = 10, clothTop = FlagHeight - 1;
            for (int y = 0; y < FlagHeight; y++)
            {
                pixels[y * FlagWidth] = White;
                pixels[y * FlagWidth + 1] = Pole;
            }

            int middle = (clothBottom + clothTop) / 2;
            for (int y = clothBottom; y <= clothTop; y++)
            {
                // The swallow tail: the free end is cut back toward the middle row.
                int cut = Mathf.Max(0, 4 - Mathf.Abs(y - middle));
                int right = clothRight - cut;
                for (int x = clothLeft; x <= right; x++)
                {
                    bool edge = y == clothBottom || y == clothTop || x == right;
                    pixels[y * FlagWidth + x] = edge ? White : Black;
                }
            }

            // The cross, two pixels thick, inside the cloth.
            for (int i = 0; i < 6; i++)
            {
                int x = clothLeft + 2 + i;
                int up = clothBottom + 3 + i;
                int down = clothTop - 3 - i;
                pixels[up * FlagWidth + x] = White;
                pixels[up * FlagWidth + x + 1] = White;
                pixels[down * FlagWidth + x] = White;
                pixels[down * FlagWidth + x + 1] = White;
            }

            return pixels;
        }

        public static Sprite Flag()
        {
            if (s_flag != null)
            {
                return s_flag;
            }

            var texture = new Texture2D(FlagWidth, FlagHeight, TextureFormat.RGBA32, false)
            {
                name = "rival_flag", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(FlagPixels());
            texture.Apply(false, true);
            // Pivot at the pole's foot.
            s_flag = Sprite.Create(texture, new Rect(0, 0, FlagWidth, FlagHeight), new Vector2(0.5f / FlagWidth, 0f), PixelsPerUnit);
            s_flag.name = "rival_flag";
            s_flag.hideFlags = HideFlags.HideAndDontSave;
            return s_flag;
        }

        /// <summary>Darkens the hill and plants the flag on its top. Returns the flag (null with no hill).</summary>
        public static SpriteRenderer Mark(SpriteRenderer hill)
        {
            if (hill == null)
            {
                return null;
            }

            hill.color = HillTint;
            Transform old = hill.transform.Find(FlagName);
            SpriteRenderer flag = old != null ? old.GetComponent<SpriteRenderer>() : null;
            if (flag == null)
            {
                var go = new GameObject(FlagName) { layer = hill.gameObject.layer };
                go.transform.SetParent(hill.transform, false);
                flag = go.AddComponent<SpriteRenderer>();
            }

            flag.sprite = Flag();
            flag.sortingLayerID = hill.sortingLayerID;
            flag.sortingOrder = hill.sortingOrder + 3;
            flag.color = Color.white;
            Bounds bounds = hill.bounds;
            // On the hill's crown, a little left of centre so it clears a kingdom's own banner or smoke.
            flag.transform.position = new Vector3(bounds.center.x - bounds.extents.x * 0.35f, bounds.max.y - bounds.size.y * 0.22f, hill.transform.position.z);
            Vector3 scale = hill.transform.lossyScale;
            flag.transform.localScale = new Vector3(scale.x != 0f ? 1f / scale.x : 1f, scale.y != 0f ? 1f / scale.y : 1f, 1f);
            return flag;
        }
    }
}
