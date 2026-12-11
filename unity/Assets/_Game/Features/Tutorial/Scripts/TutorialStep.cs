using System;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>What has to happen before a step shows. Steps run in order, so a trigger is only checked once the step before is done.</summary>
    public enum TutorialTrigger
    {
        /// <summary>As soon as the step before is done (or at level start for the first step).</summary>
        Immediately,
        /// <summary>Once <see cref="TutorialStep.Wave"/> waves have been sent.</summary>
        WaveStarted,
        /// <summary>Once <see cref="TutorialStep.Wave"/> waves have been cleared.</summary>
        WaveCleared,
        /// <summary>Once any enemy has died.</summary>
        FirstKill,
        /// <summary>Once the Queen has lost health, or once <see cref="TutorialStep.Wave"/> waves are cleared if that is above 0.</summary>
        QueenHurt,
        /// <summary>Once the player holds at least <see cref="TutorialStep.Amount"/> Honeydew.</summary>
        HoneydewAtLeast,
        /// <summary>Once the player has started placing a tower (a card or a number key).</summary>
        PlacementStarted,
        /// <summary>Once <see cref="TutorialStep.Amount"/> towers have been built in this run.</summary>
        TowersBuilt,
        /// <summary>Once the hazard named by <see cref="TutorialStep.Key"/> (its prefab name) has appeared; any hazard when the key is empty.</summary>
        HazardWarning,
        /// <summary>Once that hazard has appeared and gone again.</summary>
        HazardEnded,
        /// <summary>Once an enemy of the kind named by <see cref="TutorialStep.Key"/> (its prefab name) has walked on.</summary>
        EnemyFirstSeen,
        /// <summary>Once a power-up drop has landed on the map.</summary>
        PowerUpDropped,
        /// <summary>Once the slot has held the power-up named by <see cref="TutorialStep.Key"/> (the PowerUpKind name); any kind when the key is empty.</summary>
        PowerUpHeld,
        /// <summary>Once a boss has reported the phase named by <see cref="TutorialStep.Key"/> through <see cref="Lessons.RaiseFlag"/> ("boss:" + key).</summary>
        BossPhase,
        /// <summary>Once a siege fight has started (the siege raises the "siege" flag).</summary>
        SiegeStarted,
    }

    /// <summary>What ends a step.</summary>
    public enum TutorialDone
    {
        /// <summary>Only the timer: <see cref="TutorialStep.Seconds"/> after the step showed.</summary>
        Timer,
        PlacementStarted,
        TowerBuilt,
        WaveSent,
        TowerUpgraded,
        TowerSold,
        SpeedToggled,
        /// <summary>A tower went under ground.</summary>
        Burrowed,
        /// <summary>A burrowed tower came back up.</summary>
        Unburrowed,
        /// <summary>A standing tower's order changed (First / Last / Closest).</summary>
        TargetOrderChanged,
        PowerUpCollected,
        PowerUpUsed,
        /// <summary>A silverfish died.</summary>
        EnemySquashed,
        /// <summary>No name card is open.</summary>
        CardClosed,
        /// <summary>The siege's Charge was pressed (the siege raises the "charged" flag).</summary>
        Charged,
    }

    /// <summary>What the pointer marks while a step is up.</summary>
    public enum TutorialTarget
    {
        None,
        /// <summary>The shop card of <see cref="TutorialStep.Tower"/>.</summary>
        ShopCard,
        /// <summary>A map point, <see cref="TutorialStep.WorldPoint"/>.</summary>
        MapPoint,
        NextWaveButton,
        Honeydew,
        QueenBar,
        /// <summary>The newest tower; once a tower is selected, the tower card's Upgrade button.</summary>
        UpgradeFlow,
        /// <summary>The newest tower; once a tower is selected, the tower card's Sell button.</summary>
        SellFlow,
        /// <summary>The newest tower; once a tower is selected, the tower card's Burrow button.</summary>
        BurrowButton,
        /// <summary>The newest tower that aims; once a tower is selected, the tower card's order buttons.</summary>
        TargetOrderButton,
        PowerUpSlot,
        /// <summary>A block of the frame's rails, found by the object name in <see cref="TutorialStep.Key2"/>.</summary>
        RailBlock,
        /// <summary>The first living enemy of the kind in <see cref="TutorialStep.Key"/>.</summary>
        Enemy,
        /// <summary>Where the hazard named by <see cref="TutorialStep.Key"/> is.</summary>
        HazardSpot,
        /// <summary>The first power-up drop lying on the map.</summary>
        PowerUpDrop,
    }

    /// <summary>
    /// One lesson: when it shows, the Queen's line, what the pointer marks and what ends it.
    /// Kept in a <see cref="TutorialScript"/>.
    /// </summary>
    [Serializable]
    public class TutorialStep
    {
        [Tooltip("A short name for logs and tests, e.g. \"build-first-ant\".")]
        public string Id;

        [Tooltip("The lesson this step teaches, as kept in the save file's seenLessons. A lesson already seen never holds the game: it shows for a few seconds and moves on. Empty: never remembered.")]
        public string LessonId;

        [Tooltip("Not part of the order: shows whenever its trigger holds and no other step is up, once. For lessons that hang on luck (a drop, a cluster).")]
        public bool Floating;

        [Header("When")]
        public TutorialTrigger Trigger;

        [Tooltip("The wave count for WaveStarted / WaveCleared, or the fallback wave for QueenHurt.")]
        [Min(0)] public int Wave;

        [Tooltip("Honeydew for HoneydewAtLeast, or the tower count for TowersBuilt.")]
        [Min(0)] public int Amount;

        [Tooltip("A prefab or kind name for the triggers and ends that ask for one: an enemy or hazard prefab (\"Enemy_Wasp\"), a PowerUpKind (\"RoyalGift\"). Empty: any.")]
        public string Key;

        [Tooltip("For a TowerBuilt end, the tower asset that must be built (\"CrazyAnt\", or \"SapAnt|CarpenterAnt\" for either). Empty: any tower.")]
        public string DoneKey;

        [Tooltip("For Target = RailBlock, the name of the HUD object to mark.")]
        public string Key2;

        [Tooltip("An ordered step still waiting for its trigger when this wave starts is dropped, so it can't block the ones after it. 0: wait for ever.")]
        [Min(0)] public int SkipAtWave;

        [Header("What")]
        [Tooltip("The Queen's line. One sentence that names the key or the click.")]
        [TextArea(1, 3)] public string Line;

        public TutorialTarget Target;

        [Tooltip("The tower whose shop card the pointer marks, for Target = ShopCard.")]
        public TowerData Tower;

        [Tooltip("The map point the pointer marks, for Target = MapPoint.")]
        public Vector2 WorldPoint;

        [Header("Until")]
        public TutorialDone Done;

        [Tooltip("For Timer, how long the line stays. For the others, a give-up time after which the step ends anyway; 0 waits for ever.")]
        [Min(0f)] public float Seconds;

        [Tooltip("The first time through, hold the game still until the step is done.")]
        public bool Gate;
    }
}
