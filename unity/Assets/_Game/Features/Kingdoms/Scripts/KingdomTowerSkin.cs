using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Dresses a tower in the chosen kingdom's art: its idle loop and attack row come from the
    /// kingdom's <see cref="KingdomTowerArt"/>. With no kingdom chosen, or no art for this tower, the
    /// tower keeps the prefab's own frames. Follows a kingdom change while the tower stands.
    /// Set up by Tools > Hold the Hill > Kingdoms > Build Tower Art.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class KingdomTowerSkin : MonoBehaviour
    {
        [Tooltip("Every kingdom's data, to find the chosen kingdom's art.")]
        [SerializeField] private KingdomRoster _roster;

        [Tooltip("This tower's shop data: the key the kingdom art is listed under.")]
        [SerializeField] private TowerData _tower;

        [Tooltip("The idle loop to swap. Empty means the one on this object.")]
        [SerializeField] private SpriteFlipbook _idle;

        [Tooltip("The attack row to swap. Empty means the one on this object.")]
        [SerializeField] private TowerAttackAnimation _attack;

        private Sprite[] _ownIdle;
        private float _ownIdleSeconds;
        private Sprite[] _ownAttack;
        private float _ownAttackSeconds;
        private int _ownHitFrame;
        private KingdomTowerArt.Entry _shown;

        /// <summary>The kingdom art the tower wears now, or null for its own.</summary>
        public KingdomTowerArt.Entry Shown => _shown;

        private void Awake()
        {
            if (_idle == null)
            {
                _idle = GetComponent<SpriteFlipbook>();
            }

            if (_attack == null)
            {
                _attack = GetComponent<TowerAttackAnimation>();
            }

            if (_idle != null)
            {
                _ownIdle = _idle.Frames;
                _ownIdleSeconds = _idle.FrameSeconds;
            }

            if (_attack != null)
            {
                _ownAttack = _attack.Frames;
                _ownAttackSeconds = _attack.FrameSecondsSetting;
                _ownHitFrame = _attack.HitFrame;
            }
        }

        private void OnEnable()
        {
            ColonyGrowth.KingdomChosen += HandleKingdomChosen;
            Refresh();
        }

        private void OnDisable()
        {
            ColonyGrowth.KingdomChosen -= HandleKingdomChosen;
        }

        private void HandleKingdomChosen(string id)
        {
            Refresh();
        }

        /// <summary>Puts on the chosen kingdom's art, or the tower's own when there is none.</summary>
        public void Refresh()
        {
            KingdomTowerArt.Entry entry = KingdomTowerLook.ForChosen(_roster, _tower);
            if (entry == _shown)
            {
                return;
            }

            _shown = entry;
            if (_idle != null)
            {
                if (entry != null)
                {
                    _idle.SetFrames(entry.Idle, entry.IdleFrameSeconds);
                }
                else
                {
                    _idle.SetFrames(_ownIdle, _ownIdleSeconds);
                }
            }

            if (_attack != null)
            {
                if (entry != null)
                {
                    _attack.SetFrames(entry.Attack, entry.AttackFrameSeconds, entry.HitFrame);
                }
                else
                {
                    _attack.SetFrames(_ownAttack, _ownAttackSeconds, _ownHitFrame);
                }
            }
        }
    }
}
