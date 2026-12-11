using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.GameFeel
{
    /// <summary>
    /// "Wave 3 of 5" on a banner across the top of the map window for a moment when a wave starts.
    /// It never catches clicks, and it fades on unscaled time so a pause does not leave it stuck.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaveBanner : LevelRunListener
    {
        /// <summary>The banner's words: wave number, total waves.</summary>
        public const string Format = "Wave {0} of {1}";

        /// <summary>The words for the last wave.</summary>
        public const string LastFormat = "Last wave!";

        [Tooltip("The banner and its text; shown and faded as one.")]
        [SerializeField] private CanvasGroup _group;

        [SerializeField] private TMP_Text _text;

        [Tooltip("Seconds the banner stays fully shown.")]
        [SerializeField, Min(0.1f)] private float _holdSeconds = 1.4f;

        [Tooltip("Seconds it takes to fade out after that.")]
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.5f;

        [Tooltip("Boxes the banner must not cover (the Queen's line, the objective). While one of them shows where the banner would be, the banner sits under it.")]
        [SerializeField] private RectTransform[] _keepClear = new RectTransform[0];

        [Tooltip("The gap left under a box the banner moved clear of, in canvas units.")]
        [SerializeField, Min(0f)] private float _clearGap = 8f;

        private static readonly Vector3[] s_corners = new Vector3[4];
        private float[] _tops = new float[0];
        private float[] _bottoms = new float[0];
        private float _homeY;
        private bool _homeKnown;
        private float _age = -1f;

        /// <summary>The words on the banner.</summary>
        public string Text => _text != null ? _text.text : null;

        /// <summary>True while the banner shows.</summary>
        public bool Showing => _age >= 0f;

        /// <summary>The banner's words for a wave.</summary>
        public static string Line(int wave, int total)
        {
            return total > 1 && wave >= total ? LastFormat : string.Format(Format, wave, total);
        }

        private void Awake()
        {
            Hide();
        }

        protected override void Bind(LevelRun run)
        {
            if (run.Spawner != null)
            {
                run.Spawner.onWaveStarted.AddListener(HandleWaveStarted);
            }
        }

        protected override void Unbind(LevelRun run)
        {
            if (run.Spawner != null)
            {
                run.Spawner.onWaveStarted.RemoveListener(HandleWaveStarted);
            }

            Hide();
        }

        private void HandleWaveStarted(int wave, int total)
        {
            if (_text != null)
            {
                _text.text = Line(wave, total);
            }

            _age = 0f;
            if (_group != null)
            {
                _group.alpha = 1f;
                _group.gameObject.SetActive(true);
            }

            StayClear();
        }

        /// <summary>
        /// Where the banner's top edge goes so it covers no box: its own place, or just under the lowest box it
        /// would touch (y grows upward; a box is a top and a bottom edge). Boxes are tried again after each move,
        /// so a banner pushed under one box is pushed on under the next.
        /// </summary>
        public static float ClearTop(float top, float height, float gap, float[] boxTops, float[] boxBottoms, int boxes)
        {
            for (int pass = 0; pass < boxes; pass++)
            {
                bool moved = false;
                for (int i = 0; i < boxes; i++)
                {
                    if (top - height < boxTops[i] && top > boxBottoms[i] - gap)
                    {
                        top = boxBottoms[i] - gap;
                        moved = true;
                    }
                }

                if (!moved)
                {
                    break;
                }
            }

            return top;
        }

        // A lesson's line can open as a wave starts (B3's flyers line): the banner and the Queen's line shared the
        // same strip of the screen (FX4 12-10). The banner gives way, and goes home again when the strip is free.
        private void StayClear()
        {
            if (_group == null || _keepClear.Length == 0 || !(_group.transform is RectTransform rect) || !(rect.parent is RectTransform parent))
            {
                return;
            }

            if (!_homeKnown)
            {
                _homeKnown = true;
                _homeY = rect.anchoredPosition.y;
            }

            if (_tops.Length != _keepClear.Length)
            {
                _tops = new float[_keepClear.Length];
                _bottoms = new float[_keepClear.Length];
            }

            int boxes = 0;
            for (int i = 0; i < _keepClear.Length; i++)
            {
                RectTransform box = _keepClear[i];
                if (box == null || !box.gameObject.activeInHierarchy)
                {
                    continue;
                }

                box.GetWorldCorners(s_corners);
                _bottoms[boxes] = parent.InverseTransformPoint(s_corners[0]).y;
                _tops[boxes] = parent.InverseTransformPoint(s_corners[2]).y;
                boxes++;
            }

            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, _homeY);
            if (boxes == 0)
            {
                return;
            }

            rect.GetWorldCorners(s_corners);
            float top = parent.InverseTransformPoint(s_corners[2]).y;
            float clear = ClearTop(top, rect.rect.height, _clearGap, _tops, _bottoms, boxes);
            if (clear != top)
            {
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, _homeY + clear - top);
            }
        }

        private void Update()
        {
            if (_age < 0f)
            {
                return;
            }

            _age += Time.unscaledDeltaTime;
            StayClear();
            if (_age >= _holdSeconds + _fadeSeconds)
            {
                Hide();
            }
            else if (_group != null && _age > _holdSeconds)
            {
                _group.alpha = 1f - (_age - _holdSeconds) / _fadeSeconds;
            }
        }

        private void Hide()
        {
            _age = -1f;
            if (_group != null)
            {
                _group.alpha = 0f;
            }
        }
    }
}
