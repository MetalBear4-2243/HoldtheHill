using System;
using UnityEngine;

namespace HoldTheHill.Features.Audio
{
    /// <summary>
    /// One row of the <see cref="SfxCatalog"/>: the takes of one sound and how they play. The same
    /// fields as the team's <see cref="HoldTheHill.Core.Audio.SoundEffectSO"/> (volume, pitch range,
    /// cooldown), kept as rows of one asset so 55 sounds are one file to tune.
    /// </summary>
    [Serializable]
    public class SfxCue
    {
        [Tooltip("The moment this row is for.")]
        [SerializeField] private SfxEvent _event;

        [Tooltip("When it plays, in words (from the import table). Read only by people.")]
        [SerializeField] private string _when = string.Empty;

        [Tooltip("The takes. One is picked at random, never the same one twice in a row.")]
        [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();

        [Tooltip("Playback volume, 0 to 1, before the SFX mixer group and the player's SFX slider.")]
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        [Tooltip("Random pitch between x and y each play (1 = as recorded).")]
        [SerializeField] private Vector2 _pitchRange = Vector2.one;

        [Tooltip("Seconds (real time) before this row may play again, so a crowd of the same event does not stack into a roar.")]
        [SerializeField, Min(0f)] private float _cooldown = 0.05f;

        public SfxCue()
        {
        }

        /// <summary>A row with every field set; the catalog builder makes rows this way.</summary>
        public SfxCue(SfxEvent sfxEvent, string when, AudioClip[] clips, float volume, Vector2 pitchRange, float cooldown)
        {
            _event = sfxEvent;
            _when = when ?? string.Empty;
            _clips = clips ?? Array.Empty<AudioClip>();
            _volume = Mathf.Clamp01(volume);
            _pitchRange = pitchRange;
            _cooldown = Mathf.Max(0f, cooldown);
        }

        public SfxEvent Event => _event;

        public string When => _when;

        public AudioClip[] Clips => _clips;

        public float Volume => _volume;

        public Vector2 PitchRange => _pitchRange;

        public float Cooldown => _cooldown;

        /// <summary>Puts <paramref name="clips"/> in a row that has none (the builder fills rows it did not make).</summary>
        public void FillClips(AudioClip[] clips)
        {
            _clips = clips ?? Array.Empty<AudioClip>();
        }

        /// <summary>A pitch inside the range, from <paramref name="t01"/> between 0 and 1.</summary>
        public float PitchAt(float t01)
        {
            return _pitchRange.x >= _pitchRange.y ? _pitchRange.x : Mathf.Lerp(_pitchRange.x, _pitchRange.y, Mathf.Clamp01(t01));
        }
    }
}
