using HoldTheHill.Core.Animation;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The shield's drawn Hit and Break rows. Sits on the Shield child of a shielded enemy
    /// (<see cref="RhinoBeetleEnemy"/> and the bosses built on it), which keeps the shield rule
    /// and fades the bubble with its strength. A hit flickers the bubble; the break plays once
    /// where the bubble was.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyShieldLook : MonoBehaviour
    {
        [SerializeField] private RhinoBeetleEnemy _owner;
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private SpriteFlipbook _idle;
        [SerializeField] private Sprite[] _hitFrames = new Sprite[0];
        [SerializeField, Min(0.01f)] private float _hitFrameSeconds = 0.07f;
        [SerializeField] private Sprite[] _breakFrames = new Sprite[0];
        [SerializeField, Min(0.01f)] private float _breakFrameSeconds = 0.07f;

        private float _last = -1f;
        private float _hitClock = -1f;

        private void LateUpdate()
        {
            if (_owner == null || _owner.Shield == null || _renderer == null)
            {
                return;
            }

            float now = _owner.Shield.Fraction;
            if (_last < 0f)
            {
                _last = now;
                return;
            }

            if (now < _last - 0.0001f)
            {
                if (now <= 0f && _breakFrames.Length > 0)
                {
                    SpriteOneShot shot = SpriteOneShot.Spawn(_breakFrames, _breakFrameSeconds, transform.position,
                        _renderer.sortingOrder, null, "Fx_ShieldBreak");
                    if (shot != null)
                    {
                        shot.transform.localScale = transform.lossyScale;
                        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(shot.gameObject, gameObject.scene);
                    }

                    EndHit();
                }
                else if (_hitFrames.Length > 0)
                {
                    _hitClock = 0f;
                    if (_idle != null)
                    {
                        _idle.Held = true;
                    }
                }
            }

            _last = now;
            if (_hitClock < 0f)
            {
                return;
            }

            _hitClock += Time.deltaTime;
            int index = (int)(_hitClock / _hitFrameSeconds);
            if (index >= _hitFrames.Length)
            {
                EndHit();
            }
            else if (_hitFrames[index] != null)
            {
                _renderer.sprite = _hitFrames[index];
            }
        }

        private void EndHit()
        {
            _hitClock = -1f;
            if (_idle != null)
            {
                _idle.Held = false;
            }
        }
    }
}
