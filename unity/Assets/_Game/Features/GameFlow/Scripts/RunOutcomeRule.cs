namespace HoldTheHill.Features.GameFlow
{
    /// <summary>
    /// The win and lose rule of a level, as a pure function so EditMode tests cover it.
    /// Lost when the Queen is beaten; won when every wave has been sent, no enemy is left, and all
    /// enemy death animations have finished; a lost Queen wins over a cleared map.
    /// </summary>
    public static class RunOutcomeRule
    {
        /// <param name="queenDefeated">True once the Queen's health hit zero.</param>
        /// <param name="allWavesSent">True once the spawner has finished its last wave.</param>
        /// <param name="livingEnemies">Enemies still alive on the map.</param>
        /// <param name="activeDeathEffects">Enemy death animations still playing on the map.</param>
        public static RunOutcome Decide(bool queenDefeated, bool allWavesSent, int livingEnemies, int activeDeathEffects = 0)
        {
            if (queenDefeated)
            {
                return RunOutcome.Lost;
            }

            if (allWavesSent && livingEnemies <= 0 && activeDeathEffects <= 0)
            {
                return RunOutcome.Won;
            }

            return RunOutcome.Playing;
        }

        /// <summary>
        /// The rule of a siege, where the roles are reversed: won when the enemy hill is down; lost
        /// when the time is up, or when no ant is left to send (no brood, none walking, none mustered).
        /// A hill that falls on the last second is still a win.
        /// </summary>
        /// <param name="hillDown">True once the enemy hill's health hit zero.</param>
        /// <param name="secondsLeft">Seconds left on the siege clock.</param>
        /// <param name="broodLeft">Ants the player can still muster.</param>
        /// <param name="livingAnts">The player's ants on the road.</param>
        /// <param name="mustered">Ants paid for and waiting: in the muster queue or leaving the camp.</param>
        public static RunOutcome DecideSiege(bool hillDown, float secondsLeft, int broodLeft, int livingAnts, int mustered)
        {
            if (hillDown)
            {
                return RunOutcome.Won;
            }

            if (secondsLeft <= 0f)
            {
                return RunOutcome.Lost;
            }

            if (broodLeft <= 0 && livingAnts <= 0 && mustered <= 0)
            {
                return RunOutcome.Lost;
            }

            return RunOutcome.Playing;
        }
    }
}
