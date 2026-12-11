using UnityEngine;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>
    /// Fits the hex board into the map window: the hole the frame leaves (top bar above, side panel on
    /// the right). It sizes and moves the World Map camera so the whole board, plus a small margin,
    /// sits centred in that window at any screen shape. Nothing scrolls or pans.
    /// </summary>
    public class MapBoardFit : MonoBehaviour
    {
        [SerializeField] Camera _camera;
        [SerializeField] HexMapView _view;
        [SerializeField] MapLayout _layout;

        [Tooltip("The map window: a rect under the canvas that marks where the board may show.")]
        [SerializeField] RectTransform _window;
        [SerializeField, Min(0.05f)] float _hexSize = 0.5f;

        [Tooltip("Free space kept round the board inside the window, in world units.")]
        [SerializeField, Min(0f)] float _margin = 0.12f;

        int _lastWidth;
        int _lastHeight;

        void Start() => FitNow();

        void LateUpdate()
        {
            if (Screen.width != _lastWidth || Screen.height != _lastHeight) FitNow();
        }

        /// <summary>Fits for the current screen.</summary>
        public void FitNow()
        {
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            Fit(Screen.width, Screen.height);
        }

        /// <summary>Fits for a screen of this many pixels (the offscreen renders pass their own size).</summary>
        public void Fit(int screenWidth, int screenHeight)
        {
            if (_camera == null || _view == null || _window == null || screenWidth <= 0 || screenHeight <= 0) return;
            Canvas canvas = _window.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            Rect window = WindowShare((RectTransform)canvas.rootCanvas.transform, _window);
            Vector2 board = HexMapView.SizeOf(_layout, _hexSize);
            if (window.width <= 0f || window.height <= 0f || board.x <= 0f) return;

            float size = SizeFor(board, _margin, window, (float)screenWidth / screenHeight);
            _camera.orthographicSize = size;

            // Put the board's centre (the view's own position) at the window's centre.
            float worldHeight = 2f * size;
            float worldWidth = worldHeight * screenWidth / screenHeight;
            Vector2 centre = window.center - new Vector2(0.5f, 0.5f);
            Vector3 at = _view.transform.position;
            Vector3 cam = _camera.transform.position;
            _camera.transform.position = new Vector3(at.x - centre.x * worldWidth, at.y - centre.y * worldHeight, cam.z);
        }

        /// <summary>
        /// The orthographic size that shows a board of <paramref name="board"/> world units (plus the
        /// margin each side) inside a window covering <paramref name="window"/> (shares of the screen,
        /// 0 to 1) on a screen of this <paramref name="aspect"/> (width over height).
        /// </summary>
        public static float SizeFor(Vector2 board, float margin, Rect window, float aspect)
        {
            float wide = board.x + 2f * margin;
            float tall = board.y + 2f * margin;
            float byHeight = tall / (2f * window.height);
            float byWidth = wide / (2f * window.width * aspect);
            return Mathf.Max(byHeight, byWidth);
        }

        // The window as shares of the canvas (0 to 1 each way), whatever the canvas's render mode.
        static Rect WindowShare(RectTransform canvas, RectTransform window)
        {
            var corners = new Vector3[4];
            window.GetWorldCorners(corners);
            Vector2 min = canvas.InverseTransformPoint(corners[0]);
            Vector2 max = canvas.InverseTransformPoint(corners[2]);
            Rect area = canvas.rect;
            if (area.width <= 0f || area.height <= 0f) return default;
            return Rect.MinMaxRect(
                (min.x - area.xMin) / area.width, (min.y - area.yMin) / area.height,
                (max.x - area.xMin) / area.width, (max.y - area.yMin) / area.height);
        }
    }
}
