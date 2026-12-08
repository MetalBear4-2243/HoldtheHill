using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The small moon over the Moon Queen: a clock for her New Moon (dark, then waxing back to full).
    /// Hidden at Full Moon and when she dies, because those rows of her sheet draw the moon on her.
    /// </summary>
    [DisallowMultipleComponent]
    public class MoonQueenCrownLook : MonoBehaviour
    {
        [SerializeField] private MoonQueenBoss _boss;
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("The twelve phase pictures: full, waning to new (the seventh), waxing to full.")]
        [SerializeField] private Sprite[] _phases = new Sprite[0];

        [Tooltip("Where the moon floats, in world units from her centre.")]
        [SerializeField] private Vector2 _offset = new Vector2(0f, 1.1f);

        private void LateUpdate()
        {
            if (_boss == null || _renderer == null || _phases.Length == 0)
            {
                return;
            }

            bool show = !_boss.IsDead && _boss.Phase == MoonPhase.NewMoon;
            if (_renderer.enabled != show)
            {
                _renderer.enabled = show;
            }

            if (!show)
            {
                return;
            }

            // Never turned with her body: it hangs straight above her.
            transform.position = _boss.transform.position + (Vector3)_offset;
            transform.rotation = Quaternion.identity;
            int last = _phases.Length - 1;
            int index = Mathf.Clamp(1 + Mathf.FloorToInt(_boss.PhaseProgress * (last - 1)), 1, last);
            if (_phases[index] != null && _renderer.sprite != _phases[index])
            {
                _renderer.sprite = _phases[index];
            }
        }
    }
}
