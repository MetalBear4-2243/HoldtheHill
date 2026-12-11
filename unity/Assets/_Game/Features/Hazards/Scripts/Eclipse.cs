using HoldTheHill.Core.Stats;
using UnityEngine;

namespace HoldTheHill.Features.Hazards
{
    /// <summary>
    /// The Moon Queen covers the sun. The map darkens over a warning spell, then for a while every
    /// tower's reach is shorter: one multiply on <see cref="StatId.TowerRange"/> in the stat book,
    /// taken out again when the eclipse passes or the level goes away. Burrowing does not dodge it,
    /// which is why it is announced early.
    /// </summary>
    [DisallowMultipleComponent]
    public class Eclipse : MonoBehaviour
    {
        /// <summary>The eclipse's name as a source in the stat book.</summary>
        public const string StatSource = "eclipse";

        [Tooltip("Seconds the map darkens before reach shortens.")]
        [SerializeField, Min(0f)] private float _warningSeconds = 3f;

        [Tooltip("Seconds every tower's reach stays shorter.")]
        [SerializeField, Min(0.1f)] private float _duration = 8f;

        [Tooltip("What is left of every tower's reach. 0.75 is a quarter shorter.")]
        [SerializeField, Range(0.1f, 1f)] private float _rangeFactor = 0.75f;

        [Tooltip("The darkness over the map (art: hazard_eclipse_veil). Fades in over the warning and out at the end.")]
        [SerializeField] private SpriteRenderer _veil;

        [Tooltip("How dark the veil is at its darkest.")]
        [SerializeField, Range(0f, 1f)] private float _peakAlpha = 0.35f;

        [Tooltip("Seconds the veil takes to lift at the end.")]
        [SerializeField, Min(0.05f)] private float _liftSeconds = 1f;

        // Two eclipses can overlap; the book has one "eclipse" source, and only the newest one owns it.
        private static Eclipse s_owner;

        private float _age;
        private bool _dark;

        /// <summary>True while this eclipse shortens reach.</summary>
        public bool Dark => _dark;

        /// <summary>A reach of <paramref name="range"/> under an eclipse of <paramref name="rangeFactor"/>.</summary>
        public static float Shortened(float range, float rangeFactor)
        {
            return range * Mathf.Clamp(rangeFactor, 0f, 1f);
        }

        private void Start()
        {
            SetAlpha(0f);
            HazardAnnouncer.Warn(HazardKind.Eclipse, _warningSeconds, transform.position);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float end = _warningSeconds + _duration;

            if (!_dark && _age >= _warningSeconds && _age < end)
            {
                _dark = true;
                s_owner = this;
                Stats.Set(StatSource, new[] { new StatModifier(StatId.TowerRange, ModOp.Multiply, _rangeFactor) });
                HazardAnnouncer.Start(HazardKind.Eclipse, transform.position);
            }

            if (_age >= end)
            {
                Lift();
                Destroy(gameObject);
                return;
            }

            float alpha = _age < _warningSeconds
                ? _peakAlpha * (_warningSeconds > 0f ? _age / _warningSeconds : 1f)
                : _peakAlpha * Mathf.Clamp01((end - _age) / _liftSeconds);
            SetAlpha(alpha);
        }

        // The level going away mid-eclipse must not leave reach short in the next one.
        private void OnDisable()
        {
            Lift();
        }

        private void Lift()
        {
            if (!_dark)
            {
                return;
            }

            _dark = false;
            if (s_owner == this)
            {
                s_owner = null;
                Stats.Remove(StatSource);
            }
        }

        private void SetAlpha(float alpha)
        {
            if (_veil == null)
            {
                return;
            }

            Color colour = _veil.color;
            colour.a = alpha;
            _veil.color = colour;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_owner = null;
        }
    }
}
