namespace HoldTheHill.Features.SkillTree
{
    /// <summary>Marching Orders, the Army crown's capstone: every fifth tower the player builds in a run is free. Plain C#.</summary>
    public static class MarchingOrders
    {
        /// <summary>Every this-many-th build is free.</summary>
        public const int Every = 5;

        /// <summary>True when the next build is the free one, with <paramref name="towersBuilt"/> built so far this run.</summary>
        public static bool NextIsFree(int towersBuilt)
        {
            return towersBuilt >= 0 && (towersBuilt + 1) % Every == 0;
        }
    }
}
