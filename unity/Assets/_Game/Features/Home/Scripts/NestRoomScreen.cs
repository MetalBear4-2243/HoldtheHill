using Nilly.GameUiKit;
using Nilly.GameUiKit.UGui;
using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// One room close-up: a kit screen that shows the room's 640x360 painting full-window, with the things in
    /// the painting as kit buttons on top. The room's own behaviour (<see cref="MapRoom"/>, <see cref="Workshop"/>,
    /// <see cref="QueensChamber"/>, <see cref="Surface"/>) sits beside this on the same object.
    /// The Home builder makes one per <see cref="NestRoom"/> from the rectangles in <c>rooms.json</c>.
    /// </summary>
    /// <remarks>
    /// The painting and its buttons are drawn at the same whole-number scale as the nest camera
    /// (<see cref="PixelScale.Compute"/> with no UI-size offset), so the room lines up with the nest and is never
    /// cut off or shrunk by the UI-size setting. The canvas itself follows that setting, so <see cref="_room"/> is
    /// scaled by the ratio and placed on whole screen pixels. Panels (the Map Room's hill panel) stay at the UI
    /// size, but sit on the painting: <see cref="_panelArea"/> covers the painting's footprint at canvas scale, so a
    /// panel anchored in it stays on the picture when the window is not 16:9 (ruling K25). Checked in LateUpdate,
    /// after the kit's scaler has run; work happens only when the window size or the canvas scale changes, with no
    /// allocation.
    /// </remarks>
    [RequireComponent(typeof(UiScreen))]
    public class NestRoomScreen : MonoBehaviour
    {
        [Tooltip("Which room this close-up shows.")]
        [SerializeField] private NestRoom _room;

        [Tooltip("The 640x360 holder of the painting and the room's buttons, anchored at the canvas's bottom left.")]
        [SerializeField] private RectTransform _roomArea;

        [Tooltip("Optional. A holder at canvas scale (not scaled) placed over the painting's footprint, for panels "
            + "that keep the UI size but must stay on the picture. Under the transition's panel, so it rises with it.")]
        [SerializeField] private RectTransform _panelArea;

        [Tooltip("The room painting (Room_*.png), stretched over the holder.")]
        [SerializeField] private Image _painting;

        [Tooltip("The things in the room the player can pick, in left-to-right order.")]
        [SerializeField] private UiButton[] _buttons = new UiButton[0];

        private UiScreen _screen;
        private Canvas _canvas;
        private int _width;
        private int _height;
        private float _canvasScale;

        /// <summary>Which room this close-up shows.</summary>
        public NestRoom Room => _room;

        /// <summary>The kit screen: open, close, ask whether it is open or on top.</summary>
        public UiScreen Screen => _screen != null ? _screen : _screen = GetComponent<UiScreen>();

        /// <summary>The room painting.</summary>
        public Image Painting => _painting;

        /// <summary>How many things in the room can be picked.</summary>
        public int ButtonCount => _buttons.Length;

        /// <summary>One of the room's buttons, left to right.</summary>
        public UiButton GetButton(int index) => _buttons[index];

        private void OnEnable()
        {
            _width = 0; // place the room on the first LateUpdate
            Place();
        }

        private void LateUpdate()
        {
            Place();
        }

        private void Place()
        {
            if (_roomArea == null)
            {
                return;
            }
            if (_canvas == null)
            {
                _canvas = GetComponentInParent<Canvas>();
                if (_canvas == null)
                {
                    return;
                }
            }

            float canvasScale = _canvas.rootCanvas.scaleFactor;
            int width = UnityEngine.Screen.width;
            int height = UnityEngine.Screen.height;
            if (canvasScale <= 0f || (width == _width && height == _height && Mathf.Approximately(canvasScale, _canvasScale)))
            {
                return;
            }

            _width = width;
            _height = height;
            _canvasScale = canvasScale;

            int scale = PixelScale.Compute(width, height);
            float ratio = scale / canvasScale;
            _roomArea.anchorMin = _roomArea.anchorMax = _roomArea.pivot = Vector2.zero;
            _roomArea.sizeDelta = new Vector2(PixelScale.ReferenceWidth, PixelScale.ReferenceHeight);
            _roomArea.localScale = new Vector3(ratio, ratio, 1f);

            // Centred, with the bottom-left corner on a whole screen pixel.
            float left = Mathf.Floor((width - PixelScale.ReferenceWidth * scale) / 2f);
            float bottom = Mathf.Floor((height - PixelScale.ReferenceHeight * scale) / 2f);
            _roomArea.anchoredPosition = new Vector2(left / canvasScale, bottom / canvasScale);

            if (_panelArea != null)
            {
                _panelArea.anchorMin = _panelArea.anchorMax = _panelArea.pivot = Vector2.zero;
                _panelArea.sizeDelta = new Vector2(PixelScale.ReferenceWidth * scale / canvasScale, PixelScale.ReferenceHeight * scale / canvasScale);
                _panelArea.localScale = Vector3.one;
                _panelArea.anchoredPosition = _roomArea.anchoredPosition;
            }
        }
    }
}
