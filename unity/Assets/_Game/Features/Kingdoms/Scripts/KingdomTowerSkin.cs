using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Dresses a tower in the chosen kingdom's art, or the plain brown set before a kingdom is chosen:
    /// its idle loop and attack row come from the <see cref="KingdomTowerArt"/>, and follow the tower's
    /// level (level 2 wears upgrade A1, level 3 wears A2; Nilly 12-06). Follows a kingdom change while the
    /// tower stands. The prefab's own frames are used only if no art is found at all.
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

        private Tower _owner;
        private Sprite[] _ownIdle;
        private float _ownIdleSeconds;
        private Sprite[] _ownAttack;
        private float _ownAttackSeconds;
        private int _ownHitFrame;
        private KingdomTowerArt.Entry _shown;
        private int _shownLevel;

        /// <summary>The art the tower wears now, or null for its own.</summary>
        public KingdomTowerArt.Entry Shown => _shown;

        /// <summary>The tower level the shown frames are for.</summary>
        public int ShownLevel => _shownLevel;

        private void Awake()
        {
            _owner = GetComponent<Tower>();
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
            _owner.Upgraded += HandleUpgraded;
            Refresh();
        }

        private void OnDisable()
        {
            ColonyGrowth.KingdomChosen -= HandleKingdomChosen;
            _owner.Upgraded -= HandleUpgraded;
        }

        private void HandleKingdomChosen(string id)
        {
            Refresh();
        }

        private void HandleUpgraded(int level)
        {
            Refresh();
        }

        /// <summary>Puts on the art for the chosen kingdom and the tower's level.</summary>
        public void Refresh()
        {
            KingdomTowerArt.Entry entry = KingdomTowerLook.ForChosen(_roster, _tower);
            int level = _owner != null ? _owner.Level : 1;
            if (entry == _shown && level == _shownLevel)
            {
                return;
            }

            _shown = entry;
            _shownLevel = level;
            Sprite[] idle = _ownIdle;
            float idleSeconds = _ownIdleSeconds;
            Sprite[] attack = _ownAttack;
            float attackSeconds = _ownAttackSeconds;
            int hitFrame = _ownHitFrame;
            if (entry != null)
            {
                entry.LookAt(level, out idle, out idleSeconds, out attack, out attackSeconds, out hitFrame);
            }

            if (_idle != null)
            {
                _idle.SetFrames(idle, idleSeconds);
            }

            if (_attack != null)
            {
                _attack.SetFrames(attack, attackSeconds, hitFrame);
            }
        }
    }
}
