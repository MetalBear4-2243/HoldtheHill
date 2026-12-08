using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.GameFeel
{
    /// <summary>
    /// A red edge round the map window that flashes and fades when a bug gets into the hill.
    /// The art is flat (no alpha of its own); this fades the Image.
    /// </summary>
    [DisallowMultipleComponent]
    public class QueenHitVignette : MonoBehaviour
    {
        [Tooltip("The vignette picture, stretched over the map window. Never catches clicks.")]
        [SerializeField] private Image _image;

        [Tooltip("How strong the edge is at the moment of the hit.")]
        [SerializeField, Range(0f, 1f)] private float _peakAlpha = 0.55f;

        [Tooltip("Seconds it takes to fade out.")]
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.45f;

        private float _left;

        /// <summary>The Image's alpha now.</summary>
        public float Alpha => _image != null ? _image.color.a : 0f;

        private void OnEnable()
        {
            BasicEnemy.OnAnyDestinationReached += HandleReached;
            SetAlpha(0f);
        }

        private void OnDisable()
        {
            BasicEnemy.OnAnyDestinationReached -= HandleReached;
            _left = 0f;
            SetAlpha(0f);
        }

        private void HandleReached(BasicEnemy enemy)
        {
            // In a siege the hill being hit is the enemy's: good news, no red flash.
            if (LevelRun.Current != null && LevelRun.Current.IsSiege)
            {
                return;
            }

            _left = _fadeSeconds;
            SetAlpha(_peakAlpha);
        }

        private void Update()
        {
            if (_left <= 0f)
            {
                return;
            }

            _left -= Time.unscaledDeltaTime;
            SetAlpha(_left > 0f ? _peakAlpha * (_left / _fadeSeconds) : 0f);
        }

        private void SetAlpha(float alpha)
        {
            if (_image == null)
            {
                return;
            }

            Color color = _image.color;
            color.a = alpha;
            _image.color = color;
            _image.enabled = alpha > 0.001f;
        }
    }
}
