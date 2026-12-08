using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The boss health bar, shown only while a boss walks. It began as the Queen Mantis's bar and
    /// keeps her name so the UI scene's reference holds, but it now shows any boss: the first of
    /// <see cref="BossBars.Live"/>, read through <see cref="IBossBarSource"/>. The label gives the
    /// boss's name and what it is doing in words, so it never relies on colour alone.
    /// </summary>
    /// <remarks>
    /// The marks at the thirds (children named "Third 1", "Third 2") are the Queen Mantis's shade
    /// changes and show only for her; the fill takes her shade's colour for her and
    /// <see cref="_bossFill"/> for every other boss.
    /// </remarks>
    public class QueenMantisBossBar : MonoBehaviour
    {
        private const string ThirdMarkPrefix = "Third";

        [Tooltip("Everything the bar draws, on a child, hidden while no boss walks; this component stays on to listen.")]
        [SerializeField] private GameObject _panel;

        [Tooltip("A filled Image; its fill amount is the boss's health over its maximum.")]
        [SerializeField] private Image _fill;

        [Tooltip("The boss's name and what it is doing.")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("Fill colour in the Queen Mantis's white shade.")]
        [SerializeField] private Color _whiteFill = new Color(0.93f, 0.93f, 0.85f);

        [Tooltip("Fill colour in the Queen Mantis's black shade; light enough to read on the dark bar.")]
        [SerializeField] private Color _blackFill = new Color(0.55f, 0.35f, 0.75f);

        [Tooltip("Fill colour for every other boss.")]
        [SerializeField] private Color _bossFill = new Color(0.9f, 0.45f, 0.3f);

        private readonly List<GameObject> _thirdMarks = new List<GameObject>();
        private IBossBarSource _shown;
        private string _shownName;
        private string _shownPhase;

        /// <summary>The boss the bar is showing; null while none walks.</summary>
        public IBossBarSource Shown => _shown;

        private void Awake()
        {
            if (_fill == null)
            {
                return;
            }

            // The builder puts the third marks beside the fill; found once, by name.
            Transform bar = _fill.transform.parent;
            for (int i = 0; bar != null && i < bar.childCount; i++)
            {
                Transform child = bar.GetChild(i);
                if (child.name.StartsWith(ThirdMarkPrefix, System.StringComparison.Ordinal))
                {
                    _thirdMarks.Add(child.gameObject);
                }
            }
        }

        private void OnEnable()
        {
            BossBars.Appeared += HandleAppeared;
            BossBars.Gone += HandleGone;
            ShowFirstLive();
        }

        private void OnDisable()
        {
            BossBars.Appeared -= HandleAppeared;
            BossBars.Gone -= HandleGone;
            Watch(null);
        }

        private void HandleAppeared(IBossBarSource boss)
        {
            if (_shown == null)
            {
                Watch(boss);
            }
        }

        // It has already left Live when this is raised, so the next one (if any) takes over.
        private void HandleGone(IBossBarSource boss)
        {
            if (ReferenceEquals(boss, _shown))
            {
                ShowFirstLive();
            }
        }

        private void ShowFirstLive()
        {
            IReadOnlyList<IBossBarSource> live = BossBars.Live;
            Watch(live.Count > 0 ? live[0] : null);
        }

        private void Watch(IBossBarSource boss)
        {
            _shown = boss;
            _shownName = null;
            _shownPhase = null;

            if (_panel != null)
            {
                _panel.SetActive(_shown != null);
            }

            bool mantis = _shown is QueenMantisBoss;
            for (int i = 0; i < _thirdMarks.Count; i++)
            {
                if (_thirdMarks[i] != null)
                {
                    _thirdMarks[i].SetActive(mantis);
                }
            }
            Refresh();
        }

        // A boss's phase changes on its own clock, so the bar reads it each frame; the label is
        // only rewritten when the words change.
        private void Update()
        {
            if (_shown != null)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            if (_shown == null)
            {
                return;
            }

            // A boss removed without its OnDisable reaching us (a scene torn down) reads as destroyed.
            if (_shown is Object shownObject && shownObject == null)
            {
                Watch(null);
                return;
            }

            if (_fill != null)
            {
                _fill.fillAmount = _shown.HealthFraction;
                _fill.color = _shown is QueenMantisBoss mantis
                    ? (mantis.Shade == QueenMantisShade.Black ? _blackFill : _whiteFill)
                    : _bossFill;
            }

            if (_label != null)
            {
                string bossName = _shown.BossName;
                string phase = _shown.PhaseText;
                if (!ReferenceEquals(bossName, _shownName) || !ReferenceEquals(phase, _shownPhase))
                {
                    _shownName = bossName;
                    _shownPhase = phase;
                    _label.text = string.IsNullOrEmpty(phase) ? bossName : string.Format(UiStrings.MantisBarFormat, bossName, phase);
                }
            }
        }
    }
}
