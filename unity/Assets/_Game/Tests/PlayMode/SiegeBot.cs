using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Siege;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// A scripted siege player for the play tests and the balance runs: it musters the cards of one
    /// plan as the Honeydew comes in and presses Charge when a group is ready. Card numbers are the
    /// muster bar's: 0 Worker, 1 Runner, 2 Crazy Swarm, 3 Fire Sapper, 4 Sap Carrier, 5 Shield
    /// Bearer, 6 Jaw Roller, 7 Field Medic.
    /// </summary>
    public sealed class SiegeBot
    {
        public enum Strategy
        {
            /// <summary>Only Workers, six at a time.</summary>
            SpamCheapest,
            /// <summary>A tank in front, workers, a carrier, then sappers and a runner.</summary>
            Balanced,
            /// <summary>Two shields and a roller, then three sappers.</summary>
            TanksThenDamage,
            /// <summary>A sloppy cheap army (BAL2): workers, a crazy swarm, a runner and one sapper.</summary>
            CheapMix,
        }

        private static readonly int[] Cheapest = { 0, 0, 0, 0, 0, 0 };
        private static readonly int[] Mixed = { 5, 0, 0, 4, 3, 3, 1 };
        private static readonly int[] Tanks = { 5, 5, 6, 3, 3, 3 };
        private static readonly int[] Cheap = { 0, 0, 2, 1, 0, 3 };

        private readonly int[] _group;
        private int _next;

        public SiegeBot(Strategy strategy)
        {
            _group = strategy == Strategy.SpamCheapest ? Cheapest : strategy == Strategy.Balanced ? Mixed : strategy == Strategy.CheapMix ? Cheap : Tanks;
        }

        /// <summary>How many times Charge was pressed.</summary>
        public int Charges { get; private set; }

        /// <summary>One decision per frame.</summary>
        public void Tick(LevelRun run, SiegeDirector siege)
        {
            if (run.Outcome != RunOutcome.Playing || run.Clock.Paused)
            {
                return;
            }

            SiegeMuster.Verdict verdict = siege.Check(_group[_next]);
            if (verdict == SiegeMuster.Verdict.Ready)
            {
                siege.TryMuster(_group[_next]);
                _next++;
                if (_next >= _group.Length)
                {
                    Charge(run);
                }
            }
            else if (verdict == SiegeMuster.Verdict.NoBrood || verdict == SiegeMuster.Verdict.QueueFull)
            {
                // The brood cannot fill the group: send what is there, then fall back to single Workers.
                if (run.CanSendNextWave)
                {
                    Charge(run);
                }
                else if (siege.Check(0) == SiegeMuster.Verdict.Ready)
                {
                    siege.TryMuster(0);
                    Charge(run);
                }
            }
        }

        private void Charge(LevelRun run)
        {
            _next = 0;
            if (run.CanSendNextWave)
            {
                run.StartNextWave();
                Charges++;
            }
        }
    }
}
