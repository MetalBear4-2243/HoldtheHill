using UnityEngine;
using UnityEngine.UI;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// Scales the canvas by whole numbers only, so pixel art and the pixel font stay square
    /// (<see cref="PixelScale"/>: 2x at 720p, 3x at 1080p).
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    [AddComponentMenu("Game UI Kit/uGUI/Pixel Canvas Scaler")]
    public class UiPixelCanvasScaler : MonoBehaviour
    {
        [Tooltip("Added to the automatic scale. The UI-size setting: -1 smaller, +1 larger.")]
        [SerializeField] private int _scaleOffset;

        private CanvasScaler _scaler;
        private int _width;
        private int _height;
        private int _appliedOffset = int.MinValue;

        public int ScaleOffset
        {
            get => _scaleOffset;
            set => _scaleOffset = value;
        }

        private void OnEnable()
        {
            _scaler = GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _width = 0; // force a refresh
            Refresh();
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            if (Screen.width == _width && Screen.height == _height && _scaleOffset == _appliedOffset) return;

            _width = Screen.width;
            _height = Screen.height;
            _appliedOffset = _scaleOffset;
            _scaler.scaleFactor = PixelScale.Compute(_width, _height, _scaleOffset);
        }
    }
}
