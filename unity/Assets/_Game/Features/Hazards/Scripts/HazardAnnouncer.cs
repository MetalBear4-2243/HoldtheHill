using System;
using UnityEngine;

namespace HoldTheHill.Features.Hazards
{
    /// <summary>What a hazard says about itself when its warning starts and when it lands.</summary>
    public readonly struct HazardNotice
    {
        /// <summary>Which hazard.</summary>
        public readonly HazardKind Kind;

        /// <summary>Its name, for the player ("Wind Gust").</summary>
        public readonly string Name;

        /// <summary>The one-line answer to "what do I do?" ("Press B to burrow ...").</summary>
        public readonly string Answer;

        /// <summary>Seconds (scaled time) from this notice until the hazard hits. 0 when it has landed.</summary>
        public readonly float SecondsUntilHit;

        /// <summary>The art file name of its 64 px icon, without extension ("icon_hazard_gust").</summary>
        public readonly string IconKey;

        /// <summary>Where it is on the map, in world units. The pesticide and the eclipse cover the whole map.</summary>
        public readonly Vector3 Position;

        public HazardNotice(HazardKind kind, float secondsUntilHit, Vector3 position)
        {
            Kind = kind;
            Name = HazardStrings.Name(kind);
            Answer = HazardStrings.Answer(kind);
            SecondsUntilHit = Mathf.Max(0f, secondsUntilHit);
            IconKey = HazardStrings.IconKey(kind);
            Position = position;
        }
    }

    /// <summary>
    /// Where every hazard, old and new, says "I am coming" and "I am here". The HUD's hazard forecast,
    /// the tutorial and the Queen's speech listen; no hazard knows about any of them.
    /// Until the HUD rail shows the warning, each hazard also puts its own
    /// <see cref="HazardWarningBanner"/> on the map; set <see cref="ShowOwnBanner"/> to false to stop that.
    /// </summary>
    public static class HazardAnnouncer
    {
        /// <summary>
        /// A hazard's warning has started: it will hit in <see cref="HazardNotice.SecondsUntilHit"/>
        /// seconds. Raised once per hazard, the moment it appears.
        /// </summary>
        public static event Action<HazardNotice> HazardWarning;

        /// <summary>
        /// A hazard has landed and is doing its harm now (<see cref="HazardNotice.SecondsUntilHit"/> is 0).
        /// Raised once per hazard.
        /// </summary>
        public static event Action<HazardNotice> HazardStarted;

        /// <summary>
        /// True (the default) while hazards show their own warning banner on the map. The HUD rail's
        /// forecast sets it to false in its OnEnable once it shows warnings itself, and back to true
        /// in its OnDisable.
        /// </summary>
        public static bool ShowOwnBanner { get; set; } = true;

        /// <summary>A hazard calls this the moment it appears. Raises <see cref="HazardWarning"/> and shows the banner.</summary>
        public static void Warn(HazardKind kind, float secondsUntilHit, Vector3 position)
        {
            var notice = new HazardNotice(kind, secondsUntilHit, position);
            HazardWarning?.Invoke(notice);
            if (ShowOwnBanner && Application.isPlaying)
            {
                HazardWarningBanner.Show(notice);
            }
        }

        /// <summary>A hazard calls this the moment it lands. Raises <see cref="HazardStarted"/>.</summary>
        public static void Start(HazardKind kind, Vector3 position)
        {
            HazardStarted?.Invoke(new HazardNotice(kind, 0f, position));
        }

        // Statics outlive a level and a test run: no listener and the default banner on every Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            HazardWarning = null;
            HazardStarted = null;
            ShowOwnBanner = true;
        }
    }
}
