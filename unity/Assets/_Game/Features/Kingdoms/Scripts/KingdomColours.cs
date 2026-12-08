using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// One signature colour per kingdom, for marks that are tinted in code (the siege ants' bands).
    /// The kingdom data has no colour of its own; this is the single table. An unknown or empty id
    /// gives the plain colony's tan.
    /// </summary>
    public static class KingdomColours
    {
        public static readonly Color Plain = new Color32(0xbe, 0x9b, 0x6e, 0xff);

        public static Color For(string kingdomId)
        {
            switch (kingdomId)
            {
                case "fire": return new Color32(0xd9, 0x3a, 0x2b, 0xff);
                case "carpenter": return new Color32(0xb8, 0x7a, 0x3d, 0xff);
                case "crazy": return new Color32(0xc9, 0x4f, 0xd6, 0xff);
                case "pharaoh": return new Color32(0xe8, 0xb8, 0x2e, 0xff);
                case "grease": return new Color32(0x7d, 0x8a, 0x96, 0xff);
                case "argentine": return new Color32(0x6f, 0xb7, 0xe8, 0xff);
                case "field": return new Color32(0x8f, 0xc2, 0x3c, 0xff);
                case "odorous": return new Color32(0x3b, 0xb8, 0xa5, 0xff);
                case "bull": return new Color32(0xb5, 0x5a, 0x2a, 0xff);
                case "sugar": return new Color32(0xf2, 0x8f, 0xc0, 0xff);
                case "acrobat": return new Color32(0x6a, 0x5a, 0xd8, 0xff);
                case "bighead": return new Color32(0xe0, 0x7b, 0x2a, 0xff);
                case "leafcutter": return new Color32(0x3f, 0xa8, 0x4a, 0xff);
                case "trapjaw": return new Color32(0xf0, 0x8a, 0x1e, 0xff);
                case "winter": return new Color32(0x4a, 0x9f, 0xe0, 0xff);
                case "redwood": return new Color32(0xa8, 0x32, 0x32, 0xff);
                case "turtle": return new Color32(0x4f, 0x9a, 0x7a, 0xff);
                case "army": return new Color32(0x8a, 0x6a, 0x2f, 0xff);
                case "goo": return new Color32(0x9a, 0xd8, 0x3a, 0xff);
                default: return Plain;
            }
        }
    }
}
