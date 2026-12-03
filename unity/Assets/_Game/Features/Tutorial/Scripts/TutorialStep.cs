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

        [Header("When")]
        public TutorialTrigger Trigger;

        [Tooltip("The wave count for WaveStarted / WaveCleared, or the fallback wave for QueenHurt.")]
        [Min(0)] public int Wave;

        [Tooltip("Honeydew for HoneydewAtLeast, or the tower count for TowersBuilt.")]
        [Min(0)] public int Amount;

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
