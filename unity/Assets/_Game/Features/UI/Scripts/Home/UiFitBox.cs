using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// Shrinks a fixed-size layout (its own rect size) evenly until it fits inside its parent, and
    /// never grows it. The kingdom page is laid out at 1920x1080; on a 4:3 or 16:10 screen the canvas
    /// is narrower than that, and this keeps the whole page on screen instead of cutting off its sides.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class UiFitBox : MonoBehaviour
    {
        private void OnEnable()
        {
            Fit();
        }

        private void OnRectTransformDimensionsChange()
        {
            Fit();
        }

        private void Update()
        {
            // Cheap, and catches a parent resize that sends no callback to this child.
            Fit();
        }

        private void Fit()
        {
            var rect = (RectTransform)transform;
            if (!(rect.parent is RectTransform parent))
            {
                return;
            }

            Vector2 size = rect.rect.size;
            Vector2 room = parent.rect.size;
            if (size.x <= 0f || size.y <= 0f || room.x <= 0f || room.y <= 0f)
            {
                return;
            }

            float scale = Mathf.Min(1f, room.x / size.x, room.y / size.y);
            if (!Mathf.Approximately(rect.localScale.x, scale))
            {
                rect.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
