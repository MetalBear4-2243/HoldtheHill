namespace HoldTheHill.Features.UI
{
    /// <summary>How a skill node looks on the Amber Sky page. <see cref="NodeStates.StateOf"/> works it out.</summary>
    public enum NodeState
    {
        /// <summary>No requirement owned yet: dim outline, dark line.</summary>
        Locked,

        /// <summary>Can be bought once there is enough amber: amber outline.</summary>
        Available,

        /// <summary>Can be bought now: amber outline with a slow pulse.</summary>
        Affordable,

        /// <summary>Bought: filled and glowing, line to its parent lit.</summary>
        Owned,
    }
}
