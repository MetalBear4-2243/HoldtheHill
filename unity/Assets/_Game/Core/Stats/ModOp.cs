namespace HoldTheHill.Core.Stats
{
    /// <summary>How a modifier combines: all Add first, then summed Percent, then each Multiply.</summary>
    public enum ModOp
    {
        Add,
        Percent,
        Multiply,
    }
}
