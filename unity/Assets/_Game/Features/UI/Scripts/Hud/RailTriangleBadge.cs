using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.WorldMap;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The left rail's triangle badge: a small hex cut into six wedges, one per fight on this hex.
    /// Won fights are filled, the fight being played pulses, the rest are dim, and a line under it
    /// says "Fight 3 of 6". Hidden outside map battles and until the campaign feeds it through
    /// <see cref="RailFeed.SetTriangles"/>.
    /// </summary>
    public class RailTriangleBadge : LevelRunListener
    {
        [Tooltip("The whole block; off outside map battles.")]
        [SerializeField] private GameObject _block;

        [Tooltip("The wedges, clockwise from the upper right one.")]
        [SerializeField] private Image[] _wedges = new Image[6];

        [SerializeField] private TMP_Text _line;

        [SerializeField] private Color _won = new Color(0.47f, 0.8f, 0.45f, 1f);
        [SerializeField] private Color _current = Color.white;
        [SerializeField] private Color _toCome = new Color(0.22f, 0.25f, 0.24f, 1f);

        private int _pulsing = -1;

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
            bool shown = Run != null && MapBattle.Active && !MapBattle.IsTutorial && RailFeed.TrianglesShown;
            if (_block != null)
            {
                _block.SetActive(shown);
            }

            _pulsing = -1;
            if (!shown)
            {
                return;
            }

            int won = RailFeed.TrianglesWon;
            int current = RailFeed.TriangleCurrent;
            for (int i = 0; i < _wedges.Length; i++)
            {
                if (_wedges[i] == null)
                {
                    continue;
                }

                bool isCurrent = i + 1 == current && i >= won;
                _wedges[i].color = i < won ? _won : isCurrent ? _current : _toCome;
                if (isCurrent)
                {
                    _pulsing = i;
                }
            }

            if (_line != null)
            {
                _line.text = current > 0
                    ? string.Format(FrameStrings.TriangleFormat, current, RailFeed.TrianglesTotal)
                    : FrameStrings.TriangleDone;
            }
        }

        private void Update()
        {
            if (_pulsing < 0 || _wedges[_pulsing] == null)
            {
                return;
            }

            // Unscaled: the wedge keeps breathing under the pause menu.
            Color colour = _current;
            colour.a = 0.7f + 0.3f * HoldTheHill.Core.Animation.Glimmer.Wave();   // slow shared swell, not a 1 s blink
            _wedges[_pulsing].color = colour;
        }
    }
}
