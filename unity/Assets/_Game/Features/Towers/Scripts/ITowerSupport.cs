namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// An ability that helps the towers around it and does nothing to bugs on its own (a rally, a
    /// scaffold, a hearth, a mark). A defence only places such a tower where it has neighbours.
    /// </summary>
    public interface ITowerSupport : ITowerAbility
    {
    }
}
