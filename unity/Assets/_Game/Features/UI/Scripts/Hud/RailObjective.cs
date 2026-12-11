using HoldTheHill.Features.GameFlow;
using TMPro;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The left rail's objective plate: one line saying what this fight asks for. Writes "Hold 5 waves"
    /// from the spawner unless something set a line through <see cref="RailFeed.SetObjective"/>
    /// (a boss fight, a siege with its timer).
    /// </summary>
    public class RailObjective : LevelRunListener
    {
        [SerializeField] private TMP_Text _line;

        private EnemySpawner _spawner;
        private int _wavesShown = -1;

        protected override void OnEnable()
        {
            RailFeed.Changed += Refresh;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            RailFeed.Changed -= Refresh;
        }

        protected override void Bind(LevelRun run)
        {
            _spawner = run.Spawner;
            Refresh();
        }

        protected override void Unbind(LevelRun run)
        {
            _spawner = null;
            RailFeed.ClearRunScoped();
        }

        // A map battle hands its waves to the spawner after the run starts, so the count is watched:
        // one int compare a frame.
        private void Update()
        {
            if (_spawner != null && _spawner.TotalWaves != _wavesShown)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            if (_line == null)
            {
                return;
            }

            _wavesShown = _spawner != null ? _spawner.TotalWaves : -1;
            _line.text = RailFeed.Objective ?? DefaultLine(_wavesShown);
        }

        /// <summary>The plate's own line for a fight of <paramref name="waves"/> waves.</summary>
        public static string DefaultLine(int waves)
        {
            if (waves <= 0)
            {
                return FrameStrings.ObjectiveDefend;
            }

            return waves == 1 ? FrameStrings.ObjectiveHoldOne : string.Format(FrameStrings.ObjectiveHoldFormat, waves);
        }
    }
}
