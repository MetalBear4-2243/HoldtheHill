using UnityEngine;

namespace Nilly.GameUiKit.UGui
{
    /// <summary>
    /// Keeps a fixed-size child centred in this rectangle on whole canvas units. A centre anchor would put
    /// it on a half unit whenever the window is an odd number of units wide or high, and every sprite
    /// in it would blur.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("Game UI Kit/uGUI/Centre On Grid")]
    public class UiCentreOnGrid : MonoBehaviour
    {
        [Tooltip("Anchored and pivoted at the top left of this rectangle.")]
        [SerializeField] private RectTransform _target;

        private void OnEnable() => Place();

        private void OnRectTransformDimensionsChange() => Place();

        private void Place()
        {
            if (_target == null) return;

            Rect area = ((RectTransform)transform).rect;
            Vector2 size = _target.rect.size;
            _target.anchoredPosition = new Vector2(Mathf.Floor((area.width - size.x) / 2f), -Mathf.Floor((area.height - size.y) / 2f));
        }
    }
}
