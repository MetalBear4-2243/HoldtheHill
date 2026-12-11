using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.GameFeel
{
    /// <summary>
    /// A short, small camera shake when a bug gets into the hill. Subtle by default (a few pixels for
    /// under a fifth of a second) so it is easy on the eyes; set the size to 0 to switch it off.
    /// </summary>
    [DisallowMultipleComponent]
    public class QueenHitShake : MonoBehaviour
    {
        [Tooltip("The level camera. It is moved around its resting place and put back.")]
        [SerializeField] private Camera _camera;

        [Tooltip("How far the camera moves at most, in world units. 0.06 is about 4 pixels. 0 = no shake.")]
        [SerializeField, Range(0f, 0.3f)] private float _size = 0.06f;

        [Tooltip("Seconds one shake lasts.")]
        [SerializeField, Range(0.05f, 0.5f)] private float _seconds = 0.18f;

        private Vector3 _rest;
        private float _left;
        private bool _displaced;

        /// <summary>True while a shake is running.</summary>
        public bool Shaking => _left > 0f;

        private void OnEnable()
        {
            BasicEnemy.OnAnyDestinationReached += HandleReached;
        }

        private void OnDisable()
        {
            BasicEnemy.OnAnyDestinationReached -= HandleReached;
            Settle();
        }

        private void HandleReached(BasicEnemy enemy)
        {
            // Reduce Motion (Settings) turns the shake off.
            if (_camera == null || _size <= 0f || MotionSetting.Reduced)
            {
                return;
            }

            if (_left <= 0f)
            {
                _rest = _camera.transform.position;
            }

            _left = _seconds;
        }

        // Unscaled, so a shake that starts as the game pauses still ends.
        private void LateUpdate()
        {
            if (_left <= 0f)
            {
                return;
            }

            _left -= Time.unscaledDeltaTime;
            if (_left <= 0f)
            {
                Settle();
                return;
            }

            Vector2 offset = Random.insideUnitCircle * (_size * (_left / _seconds));
            _camera.transform.position = _rest + new Vector3(offset.x, offset.y, 0f);
            _displaced = true;
        }

        private void Settle()
        {
            if (_displaced && _camera != null)
            {
                _camera.transform.position = _rest;
            }

            _displaced = false;
            _left = 0f;
        }
    }
}
