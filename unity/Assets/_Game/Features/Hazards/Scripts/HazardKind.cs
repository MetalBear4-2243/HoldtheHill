namespace HoldTheHill.Features.Hazards
{
    /// <summary>Every hazard the game can announce. New kinds go at the end.</summary>
    public enum HazardKind
    {
        /// <summary>Diatomaceous earth: a patch that stuns towers and hurts bugs.</summary>
        Dust,

        /// <summary>The pesticide cloud: stuns every tower that is not burrowed.</summary>
        Pesticide,

        /// <summary>The bird's shadow: takes what is under it.</summary>
        Bird,

        /// <summary>A wasp's stinger: towers near it miss.</summary>
        Stinger,

        /// <summary>Rotten Honeydew: a click may poison the supply.</summary>
        RottenHoneydew,

        /// <summary>A gust across one strip: pushes bugs back, towers in it miss.</summary>
        WindGust,

        /// <summary>A drop of tree sap: slows bugs, gums a tower under it.</summary>
        SapDrip,

        /// <summary>A creeping spot of sunlight: burns bugs, stuns towers in it.</summary>
        Sunbeam,

        /// <summary>The sun is covered: every tower's reach is shorter.</summary>
        Eclipse,

        /// <summary>The Antlion's pit: stuns towers beside it.</summary>
        SandPit
    }
}
