using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// A UI part that dresses itself in a kingdom UI kit: the kit of the nearest <see cref="KitScope"/> above it,
    /// or else <see cref="KingdomTheme.Current"/>. With no kit it shows exactly what it showed before (the team's
    /// art), so adding one never changes a screen until a kingdom is chosen.
    /// </summary>
    public abstract class KitElement : MonoBehaviour
    {
        private KitScope _scope;

        protected virtual void OnEnable()
        {
            _scope = GetComponentInParent<KitScope>(true);
            if (_scope != null)
            {
                _scope.Changed += Apply;
            }
            else
            {
                KingdomTheme.Changed += Apply;
            }

            Apply();
        }

        protected virtual void OnDisable()
        {
            if (_scope != null)
            {
                _scope.Changed -= Apply;
            }
            else
            {
                KingdomTheme.Changed -= Apply;
            }
        }

        /// <summary>Re-reads the kit and redraws. Called on enable and whenever the kit changes.</summary>
        public void Apply()
        {
            ApplyKit(_scope != null ? _scope.Kit : KingdomTheme.Current);
        }

        /// <summary>Show this kit, or the original look when the kit is null or lacks the piece.</summary>
        protected abstract void ApplyKit(KingdomUiKit kit);
    }
}
