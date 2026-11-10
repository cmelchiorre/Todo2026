namespace Todo2026.Core.Settings;

// The one place the settings location is resolved (architectural-decisions §1.4, DC-16).
public sealed class SettingsLocator(string appDataRoot)
{
    public string AppDataRoot { get; } = appDataRoot;

    public string SettingsDirectory => Path.Combine(AppDataRoot, "Todo2026");

    public string SettingsFilePath => Path.Combine(SettingsDirectory, "settings.yaml");

    public static SettingsLocator FromEnvironment()
    {
        var appData = Environment.GetEnvironmentVariable("APPDATA");
        if (string.IsNullOrWhiteSpace(appData))
        {
            appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        }

        return new SettingsLocator(appData);
    }
}
