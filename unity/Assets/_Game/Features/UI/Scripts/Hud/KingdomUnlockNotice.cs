using System.Collections.Generic;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// One line on the result panel when the win just opened a kingdom: "Bull Ants have joined your
    /// colony!". Sits on the result panel's always-active root; its text is inside the panel, so it
    /// shows and hides with it. Kingdoms open from <see cref="ColonyGrowth.Grow"/>, which
    /// LevelProgressRecorder calls on a first-time win after the tutorial.
    /// </summary>
    public class KingdomUnlockNotice : LevelRunListener
    {
        [SerializeField] private TMP_Text _line;

        private readonly List<string> _opened = new List<string>();

        protected override void OnEnable()
        {
            ColonyGrowth.KingdomUnlocked += HandleUnlocked;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            ColonyGrowth.KingdomUnlocked -= HandleUnlocked;
        }

        protected override void Bind(LevelRun run)
        {
            _opened.Clear();
            Redraw();
        }

        protected override void Unbind(LevelRun run)
        {
            _opened.Clear();
            Redraw();
        }

        private void HandleUnlocked(string id)
        {
            if (Run == null)
            {
                return;
            }

            _opened.Add(KingdomCatalogue.NameOf(id));
            Redraw();
        }

        private void Redraw()
        {
            if (_line == null)
            {
                return;
            }

            _line.text = _opened.Count switch
            {
                0 => "",
                1 => string.Format(UiStrings.KingdomJoinedFormat, _opened[0]),
                _ => string.Format(UiStrings.NewKingdomsFormat, _opened.Count),
            };
            _line.gameObject.SetActive(_opened.Count > 0);
        }
    }
}
