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
                case "sugar": return new Color32(0xf2, 0x8f, 0xc0, 0xff);
                case "winter": return new Color32(0x4a, 0x9f, 0xe0, 0xff);
                case "army": return new Color32(0x8a, 0x6a, 0x2f, 0xff);
                default: return Plain;
            }
        }
    }
}
