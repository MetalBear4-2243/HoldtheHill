using HoldTheHill.Features.Tutorial;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// A coach mark: a small bubble with one line, and a ring over the thing it is about. Shown by
    /// <see cref="Lessons.Coach"/> (once per key) for things outside a fight: the world map, the
    /// kingdom page, the Amber counter. It never pauses; it leaves after a few seconds or on a click.
    /// </summary>
    [DisallowMultipleComponent]
    public class CoachMark : MonoBehaviour
    {
        [Tooltip("The bubble; hidden while no coach mark is up.")]
        [SerializeField] private RectTransform _bubble;

        [SerializeField] private TMP_Text _text;

        [Tooltip("The ring over the target; hidden when the mark has no target.")]
        [SerializeField] private RectTransform _ring;

        [Tooltip("A button over the bubble; a click closes the mark.")]
        [SerializeField] private Button _close;

        [Tooltip("How long a mark stays, in real seconds.")]
        [SerializeField, Min(1f)] private float _seconds = 7f;

        [Tooltip("How far from the target the bubble sits, in pixels.")]
        [SerializeField] private float _gap = 90f;

        private RectTransform _target;
        private Vector2? _point;
        private float _until;
        private bool _showing;

        /// <summary>True while a mark is on screen.</summary>
        public bool Showing => _showing;

        private void Awake()
        {
            Hide();
        }

        private void OnEnable()
        {
            Lessons.CoachRequested += Show;
            if (_close != null)
            {
                _close.onClick.AddListener(Hide);
            }
        }

        private void OnDisable()
        {
            Lessons.CoachRequested -= Show;
            if (_close != null)
            {
                _close.onClick.RemoveListener(Hide);
            }

            Hide();
        }

        private void Show(Lessons.CoachRequest request)
        {
            _target = request.Target;
            _point = request.ScreenPoint;
            _until = Time.unscaledTime + _seconds;
            _showing = true;
            if (_text != null)
            {
                _text.text = request.Text.Line;
            }

            if (_bubble != null)
            {
                _bubble.gameObject.SetActive(true);
            }

            Place();
        }

        /// <summary>Takes the mark off the screen.</summary>
        public void Hide()
        {
            _showing = false;
            _target = null;
            _point = null;
            if (_bubble != null)
            {
                _bubble.gameObject.SetActive(false);
            }

            if (_ring != null)
            {
                _ring.gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (!_showing)
            {
                return;
            }

            if (Time.unscaledTime >= _until)
            {
                Hide();
                return;
            }

            Place();
        }

        // On a screen-space overlay canvas a rect's world position is in screen pixels.
        private void Place()
        {
            bool has = false;
            Vector2 at = default;
            if (_target != null && _target.gameObject.activeInHierarchy)
            {
                at = _target.TransformPoint(_target.rect.center);
                has = true;
            }
            else if (_point.HasValue)
            {
                at = _point.Value;
                has = true;
            }

            if (_ring != null)
            {
                _ring.gameObject.SetActive(has);
                if (has)
                {
                    _ring.position = at;
                }
            }

            if (_bubble == null)
            {
                return;
            }

            if (!has)
            {
                _bubble.position = new Vector2(Screen.width * 0.5f, Screen.height * 0.72f);
                return;
            }

            // The bubble sits on the side of the target that has more room, kept on screen.
            float scale = _bubble.lossyScale.y;
            float half = _bubble.rect.height * 0.5f * scale;
            float halfWide = _bubble.rect.width * 0.5f * scale;
            float y = at.y > Screen.height * 0.5f ? at.y - _gap * scale - half : at.y + _gap * scale + half;
            float x = Mathf.Clamp(at.x, halfWide + 8f, Mathf.Max(halfWide + 8f, Screen.width - halfWide - 8f));
            _bubble.position = new Vector2(x, y);
        }
    }
}
