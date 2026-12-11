using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// One kingdom that is not playable in this build: what the kingdom page needs to show it as a locked icon
    /// with a description box. No tower art, UI kit or data asset stands behind it.
    /// </summary>
    [Serializable]
    public class LockedKingdom
    {
        [Tooltip("Lower-case id, e.g. \"bull\"; the art folder's name. Never an id of the playable catalogue.")]
        public string Id;

        [Tooltip("What the box calls it, e.g. \"Bull Ants\".")]
        public string Name;

        [Tooltip("One line about the kingdom.")]
        public string Blurb;

        [Tooltip("The crest (Kingdoms/Art/<id>/crest_32.png).")]
        public Sprite Icon;

        [Tooltip("The kingdom's signature colour: the box's frame and the icon's focus ring.")]
        public Color Accent = Color.white;

        [Tooltip("The box's dark background, a deep shade of the accent.")]
        public Color Fill = Color.black;

        [Tooltip("The box's text colour. Must read on Fill at 4.5:1 or better; never pale yellow.")]
        public Color Ink = Color.white;
    }

    /// <summary>
    /// The kingdoms shown on the kingdom page as locked "coming soon" icons (owner, 2026-12-09): the 14 kept
    /// on nilly/kingdoms-all-20 plus Winter and Sugar. The price is for show: nothing can be bought.
    /// </summary>
    [CreateAssetMenu(fileName = "LockedKingdoms", menuName = "Hold the Hill/Kingdoms/Locked Kingdoms")]
    public class LockedKingdoms : ScriptableObject
    {
        /// <summary>The smallest text contrast the box may have (WCAG AA for normal text).</summary>
        public const float MinContrast = 4.5f;

        [Tooltip("The price tag every box shows. For show only.")]
        public string PriceLabel = "$0.99";

        [Tooltip("The line under the price.")]
        public string ComingSoon = "Coming soon";

        public List<LockedKingdom> Kingdoms = new List<LockedKingdom>();

        /// <summary>The locked kingdom with this id, or null.</summary>
        public LockedKingdom Find(string id)
        {
            if (string.IsNullOrEmpty(id) || Kingdoms == null) return null;
            foreach (LockedKingdom kingdom in Kingdoms)
            {
                if (kingdom != null && kingdom.Id == id) return kingdom;
            }

            return null;
        }

        /// <summary>The WCAG contrast ratio of two opaque colours, 1 (none) to 21 (black on white).</summary>
        public static float Contrast(Color a, Color b)
        {
            float la = Luminance(a);
            float lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        /// <summary>True for the pale yellows the owner ruled out for text: light, warm, and clearly short of blue.</summary>
        public static bool IsPaleYellow(Color c)
        {
            return c.r > 0.8f && c.g > 0.75f && c.b < c.r - 0.12f && c.b < c.g - 0.08f;
        }

        private static float Luminance(Color c)
        {
            return 0.2126f * Linear(c.r) + 0.7152f * Linear(c.g) + 0.0722f * Linear(c.b);
        }

        private static float Linear(float channel)
        {
            return channel <= 0.03928f ? channel / 12.92f : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
        }
    }
}
