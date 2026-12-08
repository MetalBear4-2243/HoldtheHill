using UnityEngine;

namespace HoldTheHill.Features.HoneydewDrops
{
    /// <summary>
    /// The pixel-art look of a Honeydew cluster: a shimmer loop for a good one and another for a
    /// rotten one. Sits beside <see cref="HoneydewCluster"/>, which is left as it is: this only
    /// swaps the sprite, and keeps the alpha the cluster fades with.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HoneydewCluster))]
    public class HoneydewClusterLook : MonoBehaviour
    {
        [SerializeField] private Sprite[] _goodFrames = System.Array.Empty<Sprite>();
        [SerializeField] private Sprite[] _rottenFrames = System.Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float _frameSeconds = 0.16f;

        private HoneydewCluster _cluster;
        private SpriteRenderer _sprite;
        private float _clock;
        private int _shown = -1;
        private bool _shownRotten;

        private void Awake()
        {
            _cluster = GetComponent<HoneydewCluster>();
            _sprite = GetComponent<SpriteRenderer>();
        }

        // After the cluster's own Update, which writes the colour: the rotten art carries its own
        // colours, so the dark tint comes off and only the fade's alpha stays.
        private void LateUpdate()
        {
            bool rotten = _cluster.IsRotten;
            Sprite[] frames = rotten ? _rottenFrames : _goodFrames;
            if (frames == null || frames.Length == 0)
            {
                return;
            }

            _clock += Time.deltaTime;
            int index = (int)(_clock / _frameSeconds) % frames.Length;
            if ((index != _shown || rotten != _shownRotten) && frames[index] != null)
            {
                _shown = index;
                _shownRotten = rotten;
                _sprite.sprite = frames[index];
            }

            Color color = _sprite.color;
            if (color.r != 1f || color.g != 1f || color.b != 1f)
            {
                _sprite.color = new Color(1f, 1f, 1f, color.a);
            }
        }
    }
}
