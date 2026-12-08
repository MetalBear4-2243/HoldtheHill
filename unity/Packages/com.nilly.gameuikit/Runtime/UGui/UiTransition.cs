using System;
using UnityEngine;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// The open and close motion of a screen: it fades in while its panel rises into place, and the
    /// reverse to close. It runs on unscaled time, so it plays the same while the game is paused. Its numbers come from the skin.
    /// </summary>
    [AddComponentMenu("Game UI Kit/uGUI/Transition")]
    public class UiTransition : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Rises into place as the screen opens. It rests at anchored position y 0.")]
        [SerializeField] private RectTransform _panel;

        [Tooltip("Where the open and close times and the rise come from.")]
        [SerializeField] private UiSkin _skin;

        private readonly UiTween _tween = new UiTween(); // 0 hidden, 1 open and at rest
        private Action _closed;
        private bool _checked;
        private bool _usable;

        /// <summary>
        /// All three fields are set. Checked once; a missing one is logged as an error naming it, and the
        /// screen then opens and closes at once instead of throwing (ruling 114).
        /// </summary>
        internal bool Usable
        {
            get
            {
                if (_checked) return _usable;

                _checked = true;
                _usable = _group != null && _panel != null && _skin != null;
                if (!_usable)
                {
                    string missing = (_group == null ? " _group" : "") + (_panel == null ? " _panel" : "") +
                                     (_skin == null ? " _skin" : "");
                    Debug.LogError("UiTransition on '" + name + "' has nothing in" + missing +
                                   ": the screen opens and closes at once until it is set.", this);
                }

                return _usable;
            }
        }

        /// <summary>
        /// Plays the open motion from wherever the screen is now: from hidden when it was closed, from
        /// part-way when it was still closing.
        /// </summary>
        public void Open(bool immediate)
        {
            _closed = null;
            if (!Usable) return;

            _tween.MoveTo(1f, _skin.OpenSeconds, immediate);
            Apply();
        }

        /// <summary>Plays the close motion, then calls <paramref name="closed"/>.</summary>
        public void Close(bool immediate, Action closed)
        {
            if (!Usable)
            {
                if (closed != null) closed();
                return;
            }

            _closed = closed;
            _tween.MoveTo(0f, _skin.CloseSeconds, immediate);
            Apply();
            if (!_tween.Running) Finish();
        }

        private void Update()
        {
            if (!_tween.Running) return;

            bool arrived = _tween.Tick(Time.unscaledDeltaTime);
            Apply();
            if (arrived) Finish();
        }

        private void Apply()
        {
            // Quick at first, then easing into place. Closing plays the same curve backwards.
            float eased = _tween.Eased;

            _group.alpha = eased;
            Vector2 position = _panel.anchoredPosition;
            position.y = -_skin.Rise * (1f - eased);
            _panel.anchoredPosition = position;
        }

        private void Finish()
        {
            Action closed = _closed;
            _closed = null;
            if (_tween.Target == 0f) closed?.Invoke();
        }
    }
}
