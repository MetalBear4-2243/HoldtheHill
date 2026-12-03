using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>
    /// The lessons of one Boot Camp level, in order. The level's <see cref="TutorialRunner"/> plays it.
    /// The wording lives in docs/TUTORIAL_PLAN.md first; the Boot Camp builder writes it here.
    /// </summary>
    [CreateAssetMenu(fileName = "TutorialScript", menuName = "Hold the Hill/Tutorial Script")]
    public class TutorialScript : ScriptableObject
    {
        [Tooltip("The lessons, run one after another.")]
        public List<TutorialStep> Steps = new List<TutorialStep>();
    }
}
