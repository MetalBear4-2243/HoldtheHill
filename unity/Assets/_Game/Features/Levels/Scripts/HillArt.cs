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

            [Tooltip("Played once over the idle loop when the Queen is hit. May be empty.")]
            public Sprite[] Hurt = Array.Empty<Sprite>();

            [Tooltip("Played once over the damaged loop when the Queen is hit. May be empty.")]
            public Sprite[] HurtDamaged = Array.Empty<Sprite>();

            [Tooltip("Played once over the critical loop when the Queen is hit. May be empty.")]
            public Sprite[] HurtCritical = Array.Empty<Sprite>();

            [Tooltip("Played once when the Queen is lost, before the ruin stays. May be empty.")]
            public Sprite[] Fallen = Array.Empty<Sprite>();

            [Min(0.01f)] public float BuildFrameSeconds = 0.12f;
            [Min(0.01f)] public float FrameSeconds = 0.2f;
            [Min(0.01f)] public float HurtFrameSeconds = 0.07f;
            [Min(0.01f)] public float FallenFrameSeconds = 0.12f;

            /// <summary>The hit row for a loop: the damaged hit over the damaged loop, and so on; empty when not drawn.</summary>
            public Sprite[] HurtFor(bool damaged, bool critical)
            {
                Sprite[] row = critical ? HurtCritical : damaged ? HurtDamaged : Hurt;
                return row != null && row.Length > 0 ? row : Hurt ?? Array.Empty<Sprite>();
            }
        }

        /// <summary>
        /// Where the road meets each hill sheet's picture: the height of its gate, in pixels from the frame's
        /// bottom. The sheet's sprites pivot there (centred across), so a hill put on a road end has the road
        /// running into its entrance. A sheet not listed pivots on its centre (the Fire hill's gate is there).
        /// The thread collars share their hill's pivot. Build Beta Art slices the sheets with these.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, float> RoadPivotPixels = new Dictionary<string, float>
        {
            { "enemy_hill", 52f }, { "plain_hill", 52f },
            { "carpenter_hill", 77f }, { "carpenter_hill_thread", 77f },
            { "army_hill", 74f }, { "army_hill_thread", 74f },
            { "moon_hill", 77f }, { "moon_hill_thread", 77f },
        };

        /// <summary>
        /// Every friendly hill (the plain mound too) is drawn with its gate on its left side, so it suits a
        /// road that reaches it from the left. True when the hill must be mirrored (SpriteRenderer.flipX) for
        /// its gate to face a road that lies in <paramref name="towardRoad"/> from it; the sprites pivot on
        /// their middle across, so a mirrored hill's gate is still on the road line. A road straight up or
        /// down keeps the drawn side.
        /// </summary>
        public static bool GateNeedsMirror(Vector2 towardRoad)
        {
            return towardRoad.x > 0.01f;
        }

        /// <summary>
        /// The enemy ant hill is drawn with its mouth on its right side. True when it must be mirrored for the
        /// mouth to face a road that lies in <paramref name="towardRoad"/> from it.
        /// </summary>
        public static bool MouthNeedsMirror(Vector2 towardRoad)
        {
            return towardRoad.x < -0.01f;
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
