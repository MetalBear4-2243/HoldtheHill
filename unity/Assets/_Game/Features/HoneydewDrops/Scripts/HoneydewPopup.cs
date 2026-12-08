using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.HoneydewDrops
{
    /// <summary>
    /// The "+25 Honeydew" or "Poisoned! -100 Honeydew" text that rises from a collected cluster and
    /// fades out, then removes itself. Made in code with <see cref="Spawn"/>; no prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public class HoneydewPopup : MonoBehaviour
    {
        // Above the map, enemies and drops.
        private const int SortingOrder = 50;

        private TextMeshPro _text;
        private Vector3 _start;
        private float _seconds;
        private float _rise;
        private float _age;

        /// <summary>Shows <paramref name="content"/> in <paramref name="color"/> at <paramref name="where"/>, under <paramref name="parent"/>.</summary>
        public static HoneydewPopup Spawn(Transform parent, Vector3 where, string content, Color color, HoneydewDropSettings settings)
        {
            var go = new GameObject("Honeydew Popup");
            go.transform.SetParent(parent, worldPositionStays: false);
            go.transform.position = where;

            TextMeshPro text = go.AddComponent<TextMeshPro>();
            text.text = content;
            text.fontSize = settings.PopupSize;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(4f, 1f);
            text.sortingOrder = SortingOrder;
            // A dark edge so the text reads on grass and on dirt.
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(20, 30, 10, 255);

            HoneydewPopup popup = go.AddComponent<HoneydewPopup>();
            popup._text = text;
            popup._start = where;
            popup._seconds = settings.PopupSeconds;
            popup._rise = settings.PopupRise;
            return popup;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _seconds);

            // Quick rise that eases out; stays solid for the first half, then fades.
            float eased = 1f - (1f - t) * (1f - t);
            transform.position = _start + Vector3.up * (_rise * eased);
            Color color = _text.color;
            color.a = t < 0.5f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.5f) * 2f);
            _text.color = color;

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
