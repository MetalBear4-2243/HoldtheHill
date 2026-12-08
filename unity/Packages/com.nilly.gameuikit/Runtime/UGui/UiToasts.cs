using TMPro;
using UnityEngine;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// Shows toasts: a short line in a panel at the top centre of the window, a few seconds each, one at a
    /// time. It is the view of a <see cref="ToastQueue"/>; the game asks through
    /// <see cref="UiScreenHost.Toast"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The toasts sit in their own layer: this object has a nested canvas that overrides sorting, so a toast
    /// draws above every screen and popup whatever order they were put under the host in (a popup's copy is
    /// made as the last sibling, so sibling order alone would put it over the toast). The layer has no raycaster, no
    /// selectable control and no graphic that takes a click, so a toast never takes focus and every click
    /// passes through it. The fade runs on unscaled time and honours Reduced motion through the host.
    /// </para>
    /// <para>
    /// The text is one line. The panel is as wide as the text plus a margin, and at most as wide as the window
    /// minus a margin each side; a longer line runs out of the panel.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(Canvas))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Game UI Kit/uGUI/Toasts")]
    public class UiToasts : MonoBehaviour
    {
        /// <summary>Between the top edge of the window and the toast, in canvas units (ruling 55).</summary>
        public const float TopMargin = 8f;

        private const float SideMargin = 8f; // the least space left either side of a wide toast
        private const float TextPadding = 8f; // either side of the text, inside the panel

        [Tooltip("The sorting order of the toast layer's own canvas. Above anything else under the kit canvas.")]
        [SerializeField, Min(1)] private int _sortingOrder = 10;

        [Tooltip("Where the toast's fade and rise come from.")]
        [SerializeField] private UiSkin _skin;

        [Tooltip("Placed at the top centre. Switched off while nothing shows.")]
        [SerializeField] private RectTransform _holder;

        [Tooltip("What the motion moves: it starts above its resting place and comes down as it fades in.")]
        [SerializeField] private RectTransform _panel;

        [Tooltip("Faded with the toast.")]
        [SerializeField] private CanvasGroup _group;

        [SerializeField] private TMP_Text _label;

        private ToastQueue _queue;
        private UiScreenHost _host;
        private int _serial;

        private ToastQueue Queue => _queue ??
            (_queue = new ToastQueue(_skin.ToastSeconds, _skin.OpenSeconds, _skin.CloseSeconds));

        /// <summary>The toast on show, or null.</summary>
        public string Current => Queue.Current;

        /// <summary>The toasts waiting behind the one on show.</summary>
        public int Waiting => Queue.Waiting;

        /// <summary>
        /// Shows <paramref name="text"/> now, or after the toasts ahead of it. The same text asked again while
        /// it shows lives a little longer instead of being queued.
        /// </summary>
        public void Show(string text)
        {
            if (!isActiveAndEnabled)
            {
                Debug.LogWarning("UiToasts.Show(\"" + text + "\"): the toast layer is not active.", this);
                return;
            }

            SyncMotion();
            Queue.Add(text);
            Apply();
        }

        private void OnEnable()
        {
            // Set here, not only in the prefab: a canvas at the root of a prefab asset has no sorting to override,
            // so the flag is not kept there, and it is only a nested canvas once the layer sits under the kit canvas.
            var canvas = GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = _sortingOrder;
            Hide();
        }

        private void OnDisable()
        {
            if (_queue != null) _queue.Clear();
        }

        private void Update()
        {
            if (Queue.Phase == ToastPhase.Idle) return;

            SyncMotion();
            Queue.Tick(Time.unscaledDeltaTime);
            Apply();
        }

        private void SyncMotion()
        {
            if (_host == null) _host = GetComponentInParent<UiScreenHost>(true);
            Queue.Immediate = _host != null && _host.ReducedMotion;
        }

        private void Apply()
        {
            if (_queue.Serial != _serial)
            {
                _serial = _queue.Serial;
                if (_queue.Current != null) Begin(_queue.Current);
            }

            if (_queue.Current == null)
            {
                Hide();
                return;
            }

            float shown = _queue.Shown;
            _group.alpha = shown;
            _panel.anchoredPosition = new Vector2(0f, _skin.Rise * (1f - shown));
        }

        // A new toast: its text, a panel to fit it, placed at the top centre on whole units.
        private void Begin(string text)
        {
            _holder.gameObject.SetActive(true);
            _label.text = text;
            Place();
            _label.GetComponent<UiCentredText>().Text = text; // keeps the text on whole units now the box is its size
            UiFeedback.Raise(UiCue.Notify);
        }

        // The panel as wide as the text plus its padding (at most the window less a margin each side), at the top centre.
        private void Place()
        {
            float window = ((RectTransform)transform).rect.width;
            float width = Mathf.Min(Mathf.Ceil(_label.preferredWidth) + 2f * TextPadding, Mathf.Max(0f, window - 2f * SideMargin));
            _holder.anchorMin = _holder.anchorMax = _holder.pivot = new Vector2(0f, 1f);
            _holder.sizeDelta = new Vector2(width, _holder.sizeDelta.y);
            _holder.anchoredPosition = new Vector2(Mathf.Floor((window - width) / 2f), -TopMargin);

            var labelRect = (RectTransform)_label.transform;
            labelRect.sizeDelta = new Vector2(width, labelRect.sizeDelta.y);
        }

        private void Hide()
        {
            if (_holder != null && _holder.gameObject.activeSelf) _holder.gameObject.SetActive(false);
        }

        // The window changed size: the toast on show stays at the top centre.
        private void OnRectTransformDimensionsChange()
        {
            if (_queue == null || _queue.Current == null || _holder == null) return;

            Place();
            _label.GetComponent<UiCentredText>().Text = _queue.Current;
        }
    }
}
