using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// Puts the Centipede on the HUD's boss bar. Sits beside Jason's <see cref="CentipedeEnemy"/> and
    /// follows its splits, so the whole family shares one count: the bar reads "5 of 7 parts left"
    /// and empties as parts are killed. Each part is on the bar while it lives, so the bar stays up
    /// until the last one is gone.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CentipedeEnemy))]
    public class CentipedeBossBar : MonoBehaviour, IBossBarSource
    {
        // One per Centipede that walked in, shared by all the parts it splits into.
        private sealed class Family
        {
            public int Total;
            public int Gone;
            public string Text = string.Empty;
            public int TextForGone = -1;
        }

        private CentipedeEnemy _centipede;
        private Family _family;
        private bool _entered;

        /// <inheritdoc />
        public string BossName => BossStrings.Centipede;

        /// <inheritdoc />
        public string PhaseText
        {
            get
            {
                if (_family == null || _family.Total <= 0)
                {
                    return string.Empty;
                }

                // Rewritten only when a part is lost: the bar asks every frame.
                if (_family.TextForGone != _family.Gone)
                {
                    _family.TextForGone = _family.Gone;
                    _family.Text = string.Format(BossStrings.CentipedePartsFormat, _family.Total - _family.Gone, _family.Total);
                }
                return _family.Text;
            }
        }

        /// <summary>The share of the family's parts not yet gone, 0 to 1.</summary>
        public float HealthFraction => _family == null || _family.Total <= 0 ? 1f : 1f - (float)_family.Gone / _family.Total;

        /// <summary>
        /// How many parts a centipede ends up as, counting itself: 7 for two splits into two.
        /// Zero when it cannot be counted (unlimited splits).
        /// </summary>
        public static int PartsInAll(int splitsRemaining, int childrenPerSplit)
        {
            if (splitsRemaining < 0)
            {
                return 0;
            }

            int total = 1;
            int generation = 1;
            for (int i = 0; i < splitsRemaining; i++)
            {
                generation *= Mathf.Max(1, childrenPerSplit);
                total += generation;
            }
            return total;
        }

        private void Awake()
        {
            _centipede = GetComponent<CentipedeEnemy>();
        }

        private void OnEnable()
        {
            _centipede.OnSplit += HandleSplit;
        }

        // The first Centipede starts the family; its children were put in it as they split off.
        private void Start()
        {
            if (!_entered)
            {
                Join(new Family { Total = PartsInAll(_centipede.SplitsRemaining, _centipede.ChildrenPerSplit) });
            }
        }

        private void OnDisable()
        {
            _centipede.OnSplit -= HandleSplit;
            if (_entered)
            {
                _entered = false;
                _family.Gone++;
                BossBars.Remove(this);
            }
        }

        // The children join before their parent leaves, so the bar never drops between the two.
        private void HandleSplit(CentipedeEnemy parent, List<CentipedeEnemy> children)
        {
            if (_family == null)
            {
                return;
            }

            for (int i = 0; i < children.Count; i++)
            {
                CentipedeBossBar bar = children[i] != null ? children[i].GetComponent<CentipedeBossBar>() : null;
                if (bar != null)
                {
                    bar.Join(_family);
                }
            }
        }

        private void Join(Family family)
        {
            if (_entered)
            {
                return;
            }

            _family = family;
            _entered = true;
            BossBars.Add(this);
        }
    }
}
