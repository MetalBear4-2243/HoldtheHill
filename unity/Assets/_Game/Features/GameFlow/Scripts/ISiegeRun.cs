namespace HoldTheHill.Features.GameFlow
{
    /// <summary>
    /// What a level's run needs from a siege (the fight where the player attacks a hill): whether the
    /// mustered ants can be sent, sending them, and the facts the reversed win and lose rule reads.
    /// The siege's director implements it and hands itself to <see cref="LevelRun.EnterSiege"/>.
    /// </summary>
    public interface ISiegeRun
    {
        /// <summary>True when at least one ant is mustered. Ants mustered while others are still leaving the camp join the back of the line.</summary>
        bool CanCharge { get; }

        /// <summary>Seconds left before the siege is lost.</summary>
        float SecondsLeft { get; }

        /// <summary>Ants the player can still muster.</summary>
        int BroodLeft { get; }

        /// <summary>The player's ants alive on the road.</summary>
        int LivingAnts { get; }

        /// <summary>Ants paid for and not yet on the road.</summary>
        int Mustered { get; }

        /// <summary>Sends the muster queue down the road.</summary>
        void Charge();

        /// <summary>The result panel's title for a finished siege: the roles are reversed, so "the hill is held" is wrong.</summary>
        string ResultTitle(RunOutcome outcome);
    }
}
