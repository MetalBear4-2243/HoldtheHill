using HoldTheHill.Core.Audio;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// Plays a short "no" when the placer refuses a build or an upgrade for want of Honeydew (alpha
    /// feedback #11 / #27: the visual cue was there, the sound was not). The Beta sound pack's
    /// SfxDirector already plays its UiRefuse for every <see cref="TowerPlacer.Refused"/>, so the sound
    /// here stays empty: set one and each refusal plays twice. With none set it only counts.
    /// </summary>
    [DisallowMultipleComponent]
    public class RefusedSound : MonoBehaviour
    {
        [SerializeField] private TowerPlacer _placer;

        [Tooltip("Leave empty: SfxDirector plays the Beta refuse sound for the same event. Empty: silent.")]
        [SerializeField] private SoundEffectSO _sound;

        /// <summary>How many refusals were heard (for tests).</summary>
        public int Heard { get; private set; }

        private void OnEnable()
        {
            if (_placer != null)
            {
                _placer.Refused += OnRefused;
            }
        }

        private void OnDisable()
        {
            if (_placer != null)
            {
                _placer.Refused -= OnRefused;
            }
        }

        private void OnRefused()
        {
            Heard++;
            if (_sound != null && _sound.CanPlay)
            {
                _sound.Play();
            }
        }
    }
}
