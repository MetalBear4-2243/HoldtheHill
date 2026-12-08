namespace Nilly.GameUiKit.Tests
{
    /// <summary>The shared scenarios against the uGUI screen.</summary>
    public class UGuiSettingsScenarios : SettingsScenarios
    {
        internal override ISettingsDriver NewDriver() => new UGuiDriver();
    }
}
