using System;
using System.Collections.Generic;
using HoldTheHill.Core.Animation;
using UnityEngine;

namespace HoldTheHill.Features.Hazards
{
    /// <summary>
    /// The one-shot pictures hazards leave when they land (a stinger's burst, a sap drip's splat) and
    /// the marker some show while they warn (the bird's strike ring). Listens to
    /// <see cref="HazardAnnouncer"/>, so no hazard script had to change. One per level scene.
    /// </summary>
    [DisallowMultipleComponent]
    public class HazardLandingFx : MonoBehaviour
    {
        /// <summary>One picture for one hazard kind.</summary>
        [Serializable]
        public class Entry
        {
            public HazardKind Kind;

            [Tooltip("On: played when the warning starts. Off: played when the hazard lands.")]
            public bool OnWarning;

            public Sprite[] Frames = Array.Empty<Sprite>();
            [Min(0.01f)] public float FrameSeconds = 0.08f;
            public int SortingOrder = 46;
        }

        [SerializeField] private List<Entry> _entries = new List<Entry>();

        /// <summary>Pictures played since this was enabled (for tests).</summary>
        public int Played { get; private set; }

        private void OnEnable()
        {
            HazardAnnouncer.HazardWarning += HandleWarning;
            HazardAnnouncer.HazardStarted += HandleStarted;
        }

        private void OnDisable()
        {
            HazardAnnouncer.HazardWarning -= HandleWarning;
            HazardAnnouncer.HazardStarted -= HandleStarted;
        }

        private void HandleWarning(HazardNotice notice)
        {
            Play(notice, onWarning: true);
        }

        private void HandleStarted(HazardNotice notice)
        {
            Play(notice, onWarning: false);
        }

        private void Play(HazardNotice notice, bool onWarning)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (entry.Kind == notice.Kind && entry.OnWarning == onWarning)
                {
                    Vector3 where = notice.Position;
                    where.z = 0f;
                    if (SpriteOneShot.Spawn(entry.Frames, entry.FrameSeconds, where, entry.SortingOrder, transform, "Fx_Hazard_" + entry.Kind) != null)
                    {
                        Played++;
                    }
                }
            }
        }
    }
}
