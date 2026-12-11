using System;
using System.Collections.Generic;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>
    /// The lessons of one Boot Camp level, in order. The level's <see cref="TutorialRunner"/> plays it.
    /// The wording lives in docs/TUTORIAL_PLAN.md and LessonStrings first; the Boot Camp builder writes it here.
    /// </summary>
    [CreateAssetMenu(fileName = "TutorialScript", menuName = "Hold the Hill/Tutorial Script")]
    public class TutorialScript : ScriptableObject
    {
        /// <summary>A tower this level shows in the shop but does not sell yet.</summary>
        [Serializable]
        public struct LockedTower
        {
            public TowerData Tower;

            [Tooltip("The title of the Boot Camp level that teaches it, for the card's hover text.")]
            public string TaughtIn;
        }

        [Tooltip("The lessons, run one after another.")]
        public List<TutorialStep> Steps = new List<TutorialStep>();

        [Tooltip("Towers not taught yet: their cards show locked and cannot be picked.")]
        public List<LockedTower> Locked = new List<LockedTower>();

        [Tooltip("PowerUpKind names dropped for certain, one per kill while the slot is empty and no drop lies on the map, so the power-up lessons never hang on luck.")]
        public List<string> PromisedDrops = new List<string>();
    }
}
