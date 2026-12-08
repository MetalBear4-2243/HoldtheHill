using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Levels
{
    /// <summary>
    /// The pictures of the two hills at the ends of the road: one friendly hill per kingdom (and the
    /// plain one for "no kingdom chosen"), and the enemy ant hill the bugs come out of.
    /// Written by Build Beta Art from the hill sheets; do not edit by hand.
    /// </summary>
    [CreateAssetMenu(fileName = "HillArt", menuName = "Hold the Hill/Hill Art")]
    public class HillArt : ScriptableObject
    {
        /// <summary>One friendly hill's rows of frames.</summary>
        [Serializable]
        public class Hill
        {
            [Tooltip("The kingdom's id (fire, carpenter, ...). Empty for the plain hill.")]
            public string KingdomId;

            [Tooltip("Played once when the level starts. May be empty (the plain hill has none).")]
            public Sprite[] Build = Array.Empty<Sprite>();

            [Tooltip("Loop while the Queen is healthy.")]
            public Sprite[] Idle = Array.Empty<Sprite>();

            [Tooltip("Loop while the Queen is hurt.")]
            public Sprite[] Damaged = Array.Empty<Sprite>();

            [Tooltip("Loop while the Queen is nearly lost.")]
            public Sprite[] Critical = Array.Empty<Sprite>();

            [Tooltip("Shown when the Queen is lost.")]
            public Sprite Ruined;

            [Min(0.01f)] public float BuildFrameSeconds = 0.12f;
            [Min(0.01f)] public float FrameSeconds = 0.2f;
        }

        [Tooltip("One per kingdom that has a drawn hill.")]
        public List<Hill> Hills = new List<Hill>();

        [Tooltip("The hill shown when no kingdom is chosen, or the chosen one has no hill.")]
        public Hill Plain = new Hill();

        [Header("Enemy ant hill")]
        public Sprite[] EnemyIdle = Array.Empty<Sprite>();
        public Sprite[] EnemySpawn = Array.Empty<Sprite>();
        public Sprite EnemyDestroyed;
        public Sprite EnemyCaptured;
        [Min(0.01f)] public float EnemyIdleFrameSeconds = 0.22f;
        [Min(0.01f)] public float EnemySpawnFrameSeconds = 0.09f;

        /// <summary>The hill of the kingdom <paramref name="kingdomId"/>; the plain hill when it has none.</summary>
        public Hill For(string kingdomId)
        {
            if (!string.IsNullOrEmpty(kingdomId))
            {
                for (int i = 0; i < Hills.Count; i++)
                {
                    if (Hills[i] != null && string.Equals(Hills[i].KingdomId, kingdomId, StringComparison.OrdinalIgnoreCase))
                    {
                        return Hills[i];
                    }
                }
            }

            return Plain;
        }
    }
}
