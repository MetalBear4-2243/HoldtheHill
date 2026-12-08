using HoldTheHill.Core.Audio;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// Plays a short "no" when the placer refuses a build or an upgrade for want of Honeydew (alpha
    /// feedback #11 / #27: the visual cue was there, the sound was not). The sound is left empty until a
    /// clip is picked; with none set it does nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public class RefusedSound : MonoBehaviour
    {
        [SerializeField] private TowerPlacer _placer;

        [Tooltip("The refuse sound. Empty: silent.")]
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
