using System;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// One node's frames from the Amber Sky art: a trunk drop, a capstone drop, a crown's drop, or the
    /// Queen root gem. The skill tree builder fills it; <see cref="SkillNodeView"/> picks the frame for
    /// the node's state.
    /// </summary>
    [Serializable]
    public class NodeFrameSet
    {
        [Tooltip("Cold black glass. The root is never locked, so its set repeats Available here.")]
        public Sprite Locked;

        [Tooltip("Dark amber glass in its rim: can be bought once there is enough amber.")]
        public Sprite Available;

        [Tooltip("The affordable halo cycle, 4 frames, peaking on frame 2.")]
        public Sprite[] Pulse = new Sprite[0];

        [Tooltip("Filled and glowing.")]
        public Sprite Owned;

        [Tooltip("The set-in-amber fill, 6 frames; the last is the owned look. Empty for the root, which goes straight to Owned.")]
        public Sprite[] Fill = new Sprite[0];
    }
}
