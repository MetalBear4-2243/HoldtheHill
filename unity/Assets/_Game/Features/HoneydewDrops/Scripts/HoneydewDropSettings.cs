using UnityEngine;

namespace HoldTheHill.Features.HoneydewDrops
{
    /// <summary>
    /// The numbers behind honeydew clusters: how often a kill leaves one, what a click on it pays,
    /// how long it waits on the map, how often one is rotten and what a poisoning costs, and how the
    /// popups look. One asset per game.
    /// </summary>
    [CreateAssetMenu(fileName = "HoneydewDropSettings", menuName = "Hold the Hill/Honeydew Drop Settings")]
    public class HoneydewDropSettings : ScriptableObject
    {
        [Header("Drops")]
        [Tooltip("Chance, 0 to 1, that a killed enemy leaves a cluster. 1/10 is about 0.1. Rolled apart from power-up drops, so both can drop from one kill.")]
        [Range(0f, 1f)] public float DropChance = 1f / 10f;

        [Tooltip("Honeydew added when a cluster is clicked.")]
        [Min(1)] public int Amount = 25;

        [Tooltip("Seconds a cluster waits on the map before it fades away.")]
        [Min(1f)] public float Lifetime = 15f;

        [Tooltip("A cluster lands up to this far from where the enemy died, in world units, so it does not sit exactly on a power-up dropped by the same kill.")]
        [Min(0f)] public float Scatter = 0.3f;

        [Header("Rotten honeydew")]
        [Tooltip("Chance, 0 to 1, that a dropped cluster is rotten. Part of the drop above, not an extra drop.")]
        [Range(0f, 1f)] public float RottenChance = 0.25f;

        [Tooltip("Chance, 0 to 1, that clicking a rotten cluster poisons the supply. Otherwise it pays Amount like a good one.")]
        [Range(0f, 1f)] public float PoisonChance = 1f / 3f;

        [Tooltip("Most honeydew a poisoning takes. Never takes the supply below zero.")]
        [Min(0)] public int PoisonLoss = 100;

        [Tooltip("Multiplied over the cluster sprite to make it look rotten.")]
        public Color RottenTint = new Color(0.42f, 0.36f, 0.22f, 1f);

        [Header("Popup")]
        public Color PopupColor = new Color(0.75f, 1f, 0.3f, 1f);

        [Tooltip("Colour of the popup when a rotten cluster poisons the supply.")]
        public Color PoisonPopupColor = new Color(0.95f, 0.35f, 0.3f, 1f);

        [Tooltip("Text size of the popup, in world units.")]
        [Min(0.5f)] public float PopupSize = 3.5f;

        [Tooltip("Seconds the popup takes to rise and fade.")]
        [Min(0.1f)] public float PopupSeconds = 0.9f;

        [Tooltip("How far the popup rises, in world units.")]
        [Min(0f)] public float PopupRise = 0.7f;
    }
}
