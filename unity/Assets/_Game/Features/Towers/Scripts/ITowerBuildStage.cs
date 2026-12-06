namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// Something on a tower that is built before it fights (the kingdom mound). The placer asks it how
    /// long the build takes and calls <see cref="Tower.BeginBuild"/>; towers placed any other way
    /// (scenes, tests) stand at once.
    /// </summary>
    public interface ITowerBuildStage
    {
        /// <summary>Seconds from placing the tower until it stands and fights; 0 for none.</summary>
        float BuildSeconds { get; }
    }
}
