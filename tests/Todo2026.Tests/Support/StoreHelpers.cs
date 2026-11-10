using LiteDB;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;

namespace Todo2026.Tests.Support;

internal static class StoreHelpers
{
    // A valid settings.yaml pointing at dataFolder, then a normal startup (the store is opened, never created).
    public static StartupResult StartPointingAt(string appDataRoot, string dataFolder, string baseDirectory)
    {
        var locator = new SettingsLocator(appDataRoot);
        var written = SettingsFile.CreateNew(locator.SettingsFilePath, dataFolder);
        if (written.Outcome != SettingsWriteOutcome.Created)
        {
            throw new InvalidOperationException("settings.yaml could not be written for the test: " + written.Outcome);
        }

        return new StartupCoordinator(locator, baseDirectory).Run();
    }

    // Deterministic text of every document in a collection, for before/after comparisons.
    public static string Snapshot(LiteDatabase database, string collection) =>
        string.Join("\n", database.GetCollection(collection).FindAll()
            .Select(document => document.ToString())
            .OrderBy(text => text, StringComparer.Ordinal));
}
