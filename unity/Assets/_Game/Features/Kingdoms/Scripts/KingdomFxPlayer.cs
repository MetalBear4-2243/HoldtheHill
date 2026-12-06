using HoldTheHill.Core.Animation;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Plays a kingdom attack effect's frames on a SpriteRenderer: once (an impact, which then removes
    /// its object) or looping (a shot's travel frames, turned to face the way the shot moves unless a
    /// <see cref="FaceTravel"/> already does; the effects are drawn facing right). Added at run time by <see cref="KingdomTowerFx"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class KingdomFxPlayer : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Sprite[] _frames;
        private float _frameSeconds;
        private bool _loop;
        private bool _turn;
        private float _clock;
        private int _shown = -1;
        private Vector3 _lastPosition;

        /// <summary>Starts <paramref name="frames"/>; a one-shot removes its object when the last frame ends.</summary>
        public void Play(Sprite[] frames, float frameSeconds, bool loop)
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }

            _frames = frames;
            _frameSeconds = Mathf.Max(0.01f, frameSeconds);
            _loop = loop;
            _turn = loop && GetComponent<FaceTravel>() == null;
            _clock = 0f;
            _shown = -1;
            _lastPosition = transform.position;
            _renderer.color = Color.white;
            Show(0);
        }

        private void Update()
        {
            if (_frames == null || _frames.Length == 0)
            {
                return;
            }

            _clock += Time.deltaTime;
            int frame = (int)(_clock / _frameSeconds);
            if (!_loop && frame >= _frames.Length)
            {
                Destroy(gameObject);
                return;
            }

            Show(_loop ? frame % _frames.Length : frame);
            if (_turn)
            {
                FaceMotion();
            }
        }

        private void Show(int frame)
        {
            if (frame != _shown)
            {
                _shown = frame;
                _renderer.sprite = _frames[frame];
            }
        }

        private void FaceMotion()
        {
            Vector3 position = transform.position;
            Vector3 step = position - _lastPosition;
            _lastPosition = position;
            if (step.sqrMagnitude > 0.000001f)
            {
                float angle = Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }
}
