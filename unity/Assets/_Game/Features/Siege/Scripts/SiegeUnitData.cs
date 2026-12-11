using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// One unit card of the siege muster (DESIGN 5.3): what it costs, how many ants it sends, the
    /// prefab that walks the road, and the tower class whose kingdom art the ants wear.
    /// Health, speed and hill damage are on the prefab (a <see cref="BasicEnemy"/>).
    /// Written by Tools > Hold the Hill > Beta > Build Siege.
    /// </summary>
    [CreateAssetMenu(fileName = "SiegeUnit", menuName = "Hold the Hill/Siege Unit")]
    public class SiegeUnitData : ScriptableObject
    {
        [Tooltip("Two words at most; shown under the card.")]
        public string DisplayName;

        [Tooltip("One line for the hover box: what the unit does.")]
        [TextArea] public string Description;

        [Min(0)] public int Cost = 20;

        [Tooltip("Ants this card takes out of the brood, and bodies it sends (the Crazy Swarm sends 4).")]
        [Min(1)] public int Ants = 1;

        [Tooltip("The ant that walks the road.")]
        public BasicEnemy Prefab;

        [Tooltip("The tower class this unit comes from: its art in the player's kingdom is what the ant wears.")]
        public TowerData Class;

        [Tooltip("The muster card picture (56 x 72, the glyph in its window).")]
        public Sprite Card;

        [Tooltip("The class glyph alone (32 x 32).")]
        public Sprite Glyph;
    }
}
