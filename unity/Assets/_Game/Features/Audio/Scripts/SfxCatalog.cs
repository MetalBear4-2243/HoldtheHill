using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace HoldTheHill.Features.Audio
{
    /// <summary>
    /// The Beta sound pack as data: one <see cref="SfxCue"/> per <see cref="SfxEvent"/>, with its
    /// takes, volume, pitch range and cooldown, and the mixer group they all play through (MainMixer's
    /// SFX). <see cref="SfxDirector"/> plays from it. Written by <c>Tools &gt; Hold the Hill &gt; Audio &gt;
    /// Build Beta SFX</c>, which adds missing rows and keeps tuned ones; tune volumes here by ear.
    /// </summary>
    [CreateAssetMenu(menuName = "Hold the Hill/Audio/SFX Catalog", fileName = "SfxCatalog")]
    public class SfxCatalog : ScriptableObject
    {
        [Tooltip("The mixer group every row plays through (MainMixer > SFX), so the player's SFX slider covers them.")]
        [SerializeField] private AudioMixerGroup _mixerGroup;

        [Tooltip("One row per moment. A moment with no row, or a row with no takes, is silent.")]
        [SerializeField] private List<SfxCue> _cues = new List<SfxCue>();

        // Rows by event number, made on first lookup; cleared when the asset changes in the Editor.
        [NonSerialized] private SfxCue[] _byEvent;

        public AudioMixerGroup MixerGroup
        {
            get => _mixerGroup;
            set => _mixerGroup = value;
        }

        public IReadOnlyList<SfxCue> Cues => _cues;

        /// <summary>The highest event number plus one: the size of a table indexed by <see cref="SfxEvent"/>.</summary>
        public static int EventCount
        {
            get
            {
                int max = 0;
                foreach (SfxEvent value in (SfxEvent[])Enum.GetValues(typeof(SfxEvent)))
                {
                    max = Mathf.Max(max, (int)value);
                }

                return max + 1;
            }
        }

        /// <summary>The row for <paramref name="sfxEvent"/>, or null when it has none.</summary>
        public SfxCue Find(SfxEvent sfxEvent)
        {
            if (_byEvent == null)
            {
                _byEvent = new SfxCue[EventCount];
                for (int i = 0; i < _cues.Count; i++)
                {
                    SfxCue cue = _cues[i];
                    int index = cue != null ? (int)cue.Event : -1;
                    if (index >= 0 && index < _byEvent.Length && _byEvent[index] == null)
                    {
                        _byEvent[index] = cue;
                    }
                }
            }

            int at = (int)sfxEvent;
            return at >= 0 && at < _byEvent.Length ? _byEvent[at] : null;
        }

        /// <summary>Adds a row (the builder adds the missing ones).</summary>
        public void Add(SfxCue cue)
        {
            if (cue != null)
            {
                _cues.Add(cue);
                _byEvent = null;
            }
        }

        private void OnValidate()
        {
            _byEvent = null;
        }
    }
}
