using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.WorldMap;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The right rail's colony buffs: one row (icon and amount) per hex buff carried into this map
    /// battle, then the rows fed through <see cref="RailFeed.SetExtraBuffs"/> (new buff kinds, run
    /// perks). The whole block hides when there is nothing to list.
    /// </summary>
    public class RailBuffList : LevelRunListener
    {
        [Tooltip("The whole block; off when no buff is active.")]
        [SerializeField] private GameObject _block;

        [SerializeField] private Image[] _icons = new Image[0];
        [SerializeField] private TMP_Text[] _lines = new TMP_Text[0];

        [Header("Hex buff icons")]
        [SerializeField] private Sprite _honeydew;
        [SerializeField] private Sprite _damage;
        [SerializeField] private Sprite _speed;
        [SerializeField] private Sprite _queen;

        private int _rows;

        protected override void OnEnable()
        {
            RailFeed.Changed += Refresh;
            base.OnEnable();
            Refresh();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            RailFeed.Changed -= Refresh;
        }

        protected override void Bind(LevelRun run) => Refresh();

        protected override void Unbind(LevelRun run) => Refresh();

        private void Refresh()
        {
            _rows = 0;
            int hidden = 0;
            if (Run != null)
            {
                if (MapBattle.Active && !MapBattle.IsTutorial)
                {
                    BuffTotals buffs = MapBattle.Buffs;
                    hidden += Row(_honeydew, FrameStrings.BuffHoneydewFormat, buffs.Honeydew);
                    hidden += Row(_damage, FrameStrings.BuffDamageFormat, buffs.DamagePercent);
                    hidden += Row(_speed, FrameStrings.BuffSpeedFormat, buffs.SpeedPercent);
                    hidden += Row(_queen, FrameStrings.BuffQueenFormat, buffs.QueenHealth);
                }

                for (int i = 0; i < RailFeed.ExtraBuffs.Count; i++)
                {
                    hidden += Row(RailFeed.ExtraBuffs[i].Icon, RailFeed.ExtraBuffs[i].Text) ? 0 : 1;
                }
            }

            // No room for the rest: the last row says how many more there are.
            if (hidden > 0 && _lines.Length > 0)
            {
                int last = _lines.Length - 1;
                _lines[last].text = string.Format(FrameStrings.BuffMoreFormat, hidden + 1);
                _icons[last].enabled = false;
            }

            for (int i = _rows; i < _lines.Length; i++)
            {
                _lines[i].gameObject.SetActive(false);
                _icons[i].gameObject.SetActive(false);
            }

            if (_block != null)
            {
                _block.SetActive(_rows > 0);
            }
        }

        // Returns how many rows could not be shown (0 or 1).
        private int Row(Sprite icon, string format, int amount)
        {
            return amount == 0 || Row(icon, string.Format(format, amount)) ? 0 : 1;
        }

        private bool Row(Sprite icon, string text)
        {
            if (_rows >= _lines.Length || _rows >= _icons.Length)
            {
                return false;
            }

            _lines[_rows].gameObject.SetActive(true);
            _lines[_rows].text = text;
            _icons[_rows].gameObject.SetActive(true);
            _icons[_rows].enabled = icon != null;
            _icons[_rows].sprite = icon;
            _rows++;
            return true;
        }
    }
}
