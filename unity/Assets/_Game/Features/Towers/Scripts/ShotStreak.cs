using HoldTheHill.Core;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// A short streak drawn behind a fast, thin shot (the Nail Lancer's nail) so the eye can follow it:
    /// a plain bar from where the shot is back along the way it came. Only a picture.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class ShotStreak : MonoBehaviour
    {
        [Tooltip("The streak's full length, in world units. It grows to this over the shot's first moments.")]
        [SerializeField, Min(0.05f)] private float _length = 0.9f;

        [Tooltip("The streak's width, in world units.")]
        [SerializeField, Min(0.01f)] private float _width = 0.06f;

        [Tooltip("The streak's colour.")]
        [SerializeField] private Color _colour = new Color(0.95f, 0.9f, 0.75f, 0.75f);

        private Transform _streak;
        private SpriteRenderer _streakRenderer;
        private Vector3 _start;

        public float Length => _length;

        private void Start()
        {
            SpriteRenderer shot = GetComponent<SpriteRenderer>();
            var go = new GameObject("Streak");
            _streak = go.transform;
            _streak.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteUtil.Square;
            renderer.color = _colour;
            renderer.sharedMaterial = shot.sharedMaterial;
            renderer.sortingLayerID = shot.sortingLayerID;
            renderer.sortingOrder = shot.sortingOrder - 1;
            renderer.enabled = false;
            _streakRenderer = renderer;
            _start = transform.position;
        }

        // After the shot has moved and turned this frame; set in world space, so the shot's own scale and turn do not bend it.
        private void LateUpdate()
        {
            Vector3 here = transform.position;
            Vector3 back = _start - here;
            back.z = 0f;
            float flown = back.magnitude;
            if (flown < 0.01f)
            {
                return;
            }

            float length = Mathf.Min(_length, flown);
            Vector3 direction = back / flown;
            _streak.position = here + direction * (length * 0.5f);
            _streak.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            Vector3 parent = transform.lossyScale;
            _streak.localScale = new Vector3(length / Mathf.Max(0.0001f, parent.x), _width / Mathf.Max(0.0001f, parent.y), 1f);
            _streakRenderer.enabled = true;
        }
    }
}
