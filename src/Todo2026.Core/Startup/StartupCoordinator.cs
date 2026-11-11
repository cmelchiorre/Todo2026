using Todo2026.Core.Settings;
using Todo2026.Core.Storage;

namespace Todo2026.Core.Startup;

// Start APPLICATION decision table (system-use-cases; research Pattern 4; DC-07).
public sealed class StartupCoordinator(SettingsLocator locator, string baseDirectory)
{
    public StartupResult Run()
    {
        var notices = new List<StartupNotice>();
        var settingsPath = locator.SettingsFilePath;
        var isFirstRun = false;
        var storedDataPath = DataPathResolver.DefaultStoredDataPath;
        var settingsAreValid = false;
        var defaultDataPath = DataPathResolver.Resolve(DataPathResolver.DefaultStoredDataPath, baseDirectory);

        var load = SettingsFile.Load(settingsPath);
        switch (load.Status)
        {
            case SettingsLoadStatus.Missing:
                isFirstRun = true;
                var write = SettingsFile.CreateNew(settingsPath, DataPathResolver.DefaultStoredDataPath);
                if (write.Outcome == SettingsWriteOutcome.Failed)
                {
                    notices.Add(new StartupNotice(
                        "Settings could not be saved",
                        $"{settingsPath}: {write.Problem}. Todo2026 uses the default Data Path {defaultDataPath} for this session."));
                }
                else if (write.Outcome == SettingsWriteOutcome.AlreadyExists)
                {
                    // Another launch created the file first: continue with what it says.
                    (storedDataPath, settingsAreValid) = ApplyReloaded(settingsPath, defaultDataPath, notices);
                }
                else
                {
                    settingsAreValid = true;
                }

                break;

            case SettingsLoadStatus.Valid:
                storedDataPath = load.StoredDataPath!;
                settingsAreValid = true;
                break;

            default:
                var problem = load.Problem ?? "the file could not be read";
                notices.Add(new StartupNotice(
                    "Settings could not be read",
                    $"{settingsPath}: {problem}. Todo2026 uses the default Data Path {defaultDataPath} for this session and has not changed the file."));
                break;
        }

        string dataPath;
        try
        {
            dataPath = DataPathResolver.Resolve(storedDataPath, baseDirectory);
        }
        catch (ArgumentException)
        {
            return Unavailable(settingsPath, storedDataPath, Path.Combine(baseDirectory, storedDataPath), isFirstRun, notices, StoreFailure.InvalidPath);
        }
        catch (NotSupportedException)
        {
            return Unavailable(settingsPath, storedDataPath, Path.Combine(baseDirectory, storedDataPath), isFirstRun, notices, StoreFailure.InvalidPath);
        }

        // Only the default path, and only in a first run or a session with unusable settings, may be created (DC-07).
        var mayCreateFolder = isFirstRun || !settingsAreValid;
        var store = StoreFile.OpenOrCreate(dataPath, mayCreateFolder);
        if (!store.IsReady)
        {
            notices.Add(new StartupNotice(
                "Data Path unavailable",
                $"{dataPath}: {store.UnavailableCause} Backlog and Archive stay unavailable until the Data Path can be read; the SETTINGS PAGE shows what to do."));
        }

        return new StartupResult
        {
            SettingsFilePath = settingsPath,
            StoredDataPath = storedDataPath,
            DataPath = dataPath,
            IsFirstRun = isFirstRun,
            Status = store.IsReady ? StoreStatus.Ready : StoreStatus.Unavailable,
            Database = store.Database,
            UnavailableCause = store.UnavailableCause,
            Notices = notices,
        };
    }

    // A failure after the store opened (for example an unreadable record on the first page) degrades the start to the
    // unavailable flow (Start APPLICATION 3b): the caller closes the store; the notice names the path and the cause.
    public static StartupResult DegradeToUnavailable(StartupResult result, string cause)
    {
        var notices = new List<StartupNotice>(result.Notices)
        {
            new(
                "Data Path unavailable",
                $"{result.DataPath}: {cause} Backlog and Archive stay unavailable until the Data Path can be read; the SETTINGS PAGE shows what to do."),
        };

        return new StartupResult
        {
            SettingsFilePath = result.SettingsFilePath,
            StoredDataPath = result.StoredDataPath,
            DataPath = result.DataPath,
            IsFirstRun = result.IsFirstRun,
            Status = StoreStatus.Unavailable,
            Database = null,
            UnavailableCause = cause,
            Notices = notices,
        };
    }

    private static (string StoredDataPath, bool Valid) ApplyReloaded(string settingsPath, string defaultDataPath, List<StartupNotice> notices)
    {
        var reloaded = SettingsFile.Load(settingsPath);
        if (reloaded.Status == SettingsLoadStatus.Valid)
        {
            return (reloaded.StoredDataPath!, true);
        }

        notices.Add(new StartupNotice(
            "Settings could not be read",
            $"{settingsPath}: {reloaded.Problem}. Todo2026 uses the default Data Path {defaultDataPath} for this session and has not changed the file."));
        return (DataPathResolver.DefaultStoredDataPath, false);
    }

    private static StartupResult Unavailable(
        string settingsPath,
        string storedDataPath,
        string dataPath,
        bool isFirstRun,
        List<StartupNotice> notices,
        string cause)
    {
        notices.Add(new StartupNotice(
            "Data Path unavailable",
            $"{dataPath}: {cause} Backlog and Archive stay unavailable until the Data Path can be read; the SETTINGS PAGE shows what to do."));
        return new()
        {
            SettingsFilePath = settingsPath,
            StoredDataPath = storedDataPath,
            DataPath = dataPath,
            IsFirstRun = isFirstRun,
            Status = StoreStatus.Unavailable,
            Database = null,
            UnavailableCause = cause,
            Notices = notices,
        };
    }
}
