using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
using Todo2026.Core.Links;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;

namespace Todo2026.App;

// D-28: the single owner of the application's store at runtime. It holds one StartupResult, one ServiceProvider built from it
// and the one MainWindow. The app changes its Data Path only by reloading: the old root and its database are disposed, startup
// runs again on settings.yaml, a new root is built and the SAME window is rebound to it (position, size and state kept). No
// singleton is ever re-pointed at another Data Path in place. A reload starts a new, empty session history.
public sealed class AppReloader(SettingsLocator locator, string baseDirectory) : IDisposable
{
    public StartupResult? Startup { get; private set; }

    public ServiceProvider? Services { get; private set; }

    public MainWindow? Window { get; private set; }

    // True once the window is on screen: an unexpected UI-thread error can then become a notice.
    public bool IsWindowShown { get; private set; }

    public string BaseDirectory => baseDirectory;

    // Test-only seam (like DataPathMover.AfterCopyForTests): called after settings.yaml names the new folder and before the
    // reload, so a test can make the new location unusable. Never set by the application.
    public Action? BeforeReloadForTests { get; set; }

    // Start APPLICATION: startup, the first root, the window, then the startup notices (shown after the window exists).
    public void Start()
    {
        if (Window is not null)
        {
            throw new InvalidOperationException("The application has already started.");
        }

        var window = Compose(RunStartup(), initialActionId: null, services => services.GetRequiredService<MainWindow>());
        Window = window;
        window.Show();
        IsWindowShown = true;
        PostNotices(Startup!.Notices, []);
    }

    // Rebuilds the composition root on the Data Path settings.yaml names now, shows initialActionId (when that page is usable)
    // in the same window, then posts the startup notices and extraNotices to the NEW NotificationCenter (Pitfall 23): notices
    // shown before the reload go with the old root.
    public void Reload(string initialActionId, IReadOnlyList<StartupNotice> extraNotices)
    {
        var window = Window ?? throw new InvalidOperationException("The application has not started.");
        var replacedPage = (window.DataContext as DashboardViewModel)?.ActivePage;

        // The provider first (nothing resolved from it may outlive it), then the database it was built on (DI does not dispose
        // an instance it did not create).
        ReleaseStore();

        var dashboard = Compose(RunStartup(), initialActionId, services => services.GetRequiredService<DashboardViewModel>());
        window.Rebind(dashboard);

        // The page of the old root listened to the old history and dialogs; the window no longer shows it.
        (replacedPage as IDisposable)?.Dispose();

        PostNotices(Startup!.Notices, extraNotices);
    }

    // Change Data Path 3b / 6 / 7a: stores the new Data Path (relative inside the executable folder, else absolute), then
    // reloads with the SETTINGS PAGE active. A failed write reloads nothing: the session and settings.yaml stay as they were.
    // If the new store cannot be read, the reload itself degrades to the unavailable flow with the new path kept (7a).
    public SettingsWriteResult SwitchDataPath(string fullPath)
    {
        var written = SettingsFile.Replace(locator.SettingsFilePath, DataPathResolver.ToStored(fullPath, baseDirectory));
        if (written.Outcome == SettingsWriteOutcome.Failed)
        {
            return written;
        }

        Reload(ActionRegistry.DashboardShowSetting.Id, []);
        return written;
    }

    // Change Data Path 3 vs 3a (D-26): whether the current, available Data Path holds data (an ITEM of any Status, a TAG, or a
    // file under Files). Reads only. When the store cannot be read (or is not open), the answer is "yes": the change then takes
    // the confirmed, all-or-nothing move, never the path that removes the old store.
    public bool CurrentHoldsData()
    {
        var startup = Startup ?? throw new InvalidOperationException("The application has not started.");
        if (startup.Status != StoreStatus.Ready || Services is not { } services)
        {
            return true;
        }

        try
        {
            return DataPathChange.HoldsData(
                services.GetRequiredService<ItemRepository>().GetAll().Count,
                services.GetRequiredService<TagRepository>().GetAll().Count,
                startup.DataPath);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Debug.WriteLine(ex);
            return true;
        }
    }

    // Change Data Path 3a (D-26, D-28): the current Data Path holds no data, so there is no confirmation and no copy. settings.yaml
    // names the new folder, the reload disposes the old store and opens a new empty one there with SETTINGS active, and then the
    // empty store at the old location is removed, best effort and without a notice. A failed settings.yaml write reloads nothing
    // and removes nothing; the caller reports it, exactly as for the switch.
    public SettingsWriteResult ChangeToEmptyLocation(DataPathTarget target)
    {
        var oldDataPath = (Startup ?? throw new InvalidOperationException("The application has not started.")).DataPath;
        var written = SettingsFile.Replace(locator.SettingsFilePath, DataPathResolver.ToStored(target.FullPath, baseDirectory));
        if (written.Outcome == SettingsWriteOutcome.Failed)
        {
            return written;
        }

        BeforeReloadForTests?.Invoke();
        Reload(ActionRegistry.DashboardShowSetting.Id, []);

        // Silent either way (3a); the reload has already said why a new folder cannot be used.
        if (RunsOn(target.FullPath))
        {
            DataPathMover.RemoveEmptyStore(oldDataPath);
        }

        return written;
    }

    // Change Data Path 4-7 on an available Data Path (D-27, D-28): the all-or-nothing move. The busy dialog opens on the current
    // root and is never awaited; then the provider and the database are disposed before the first byte is copied (Pitfall 1),
    // the copy and its verification run on the thread pool, settings.yaml names the new Data Path only after the verification,
    // the reload rebuilds the root in the same window with SETTINGS active (its new view replaces the busy dialog), and only then
    // is the old data deleted, by explicit paths. A failure of copy, verification or the settings.yaml write rolls back (5a); a
    // failure of the deletion does not, and lists what was left. The reloader runs the move because it outlives the root it tears
    // down.
    public async Task MoveDataPathAsync(DataPathTarget target)
    {
        _ = Window ?? throw new InvalidOperationException("The application has not started.");
        var oldDataPath = (Startup ?? throw new InvalidOperationException("The application has not started.")).DataPath;
        var newDataPath = target.FullPath;
        var busy = new BusyDialogViewModel("Move data", "Moving data…");
        _ = Services!.GetRequiredService<DialogHost>().ShowAsync(busy);
        try
        {
            ReleaseStore();
            var copy = MoveCopy.Empty;
            try
            {
                copy = await Task.Run(() => DataPathMover.Copy(oldDataPath, newDataPath));
                DataPathMover.AfterCopyForTests?.Invoke(copy);
                await Task.Run(() => DataPathMover.Verify(oldDataPath, newDataPath, copy));

                var written = SettingsFile.Replace(locator.SettingsFilePath, DataPathResolver.ToStored(newDataPath, baseDirectory));
                if (written.Outcome == SettingsWriteOutcome.Failed)
                {
                    throw new DataPathMoveException(written.Problem ?? "the settings file could not be saved", copy, null);
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // 5a: all or nothing. Exactly what the move created in the target goes again (files, then its folders, then the
                // folder the 2a preparation created), settings.yaml still names the old Data Path, and the reload reopens the
                // untouched old store. The notice goes to the new root (Pitfall 23).
                // A copied file another program holds cannot go again: the notice names it, so the USER can delete it (the data
                // itself is unchanged, and the stray copy would otherwise make a retry meet 2c).
                var failure = ex as DataPathMoveException ?? new DataPathMoveException(StoreFailure.Describe(ex), copy, ex);
                var notRemoved = DataPathMover.Rollback(failure.Partial);
                DataPathChange.RemoveCreatedFolder(target);
                Reload(ActionRegistry.DashboardShowSetting.Id, [new StartupNotice("The data could not be moved", UnchangedDetail(failure.Cause, notRemoved))]);
                return;
            }

            BeforeReloadForTests?.Invoke();
            Reload(ActionRegistry.DashboardShowSetting.Id, []);

            // The old data is the only other copy: it goes only once the reload has opened the new folder.
            if (!RunsOn(newDataPath))
            {
                Services!.GetRequiredService<NotificationCenter>().ShowError(
                    "The old data was kept",
                    $"The new folder {newDataPath} could not be opened. Nothing was removed from {oldDataPath}.");
                return;
            }

            // D-27 step 5: the move stands whatever happens here. Old data that cannot be deleted is reported on the new root
            // with the full path of each file left (store files first, then the Files tree); nothing is undone.
            IReadOnlyList<string> left;
            try
            {
                left = DataPathMover.DeleteOld(oldDataPath, newDataPath, copy);
            }
            catch (LinkInFilesException ex)
            {
                // A link appeared under the old Files folder after the copy: nothing there is deleted, and the notice says why.
                Services!.GetRequiredService<NotificationCenter>().ShowError(
                    "The old data was kept",
                    $"{ex.Message}. Your data is in the new folder, and nothing was removed from {oldDataPath}.");
                return;
            }

            if (left.Count > 0)
            {
                Services!.GetRequiredService<NotificationCenter>().ShowError(
                    "Some files were left in the old folder",
                    string.Join(" ", left) + " Your data is in the new folder.");
            }
        }
        finally
        {
            // The old root's host is no longer on screen after the reload; completing the dialog just releases it.
            busy.Finish();
        }
    }

    public void Dispose() => ReleaseStore();

    // "<Cause>. Your data is unchanged." A cause may already be a full sentence (StoreFailure texts end with a period). Copied
    // files the rollback could not remove are listed before the last sentence, with their full paths.
    private static string UnchangedDetail(string cause, IReadOnlyList<string> leftInNewFolder)
    {
        var sentence = cause.Length == 0 ? cause : char.ToUpperInvariant(cause[0]) + cause[1..];
        var left = leftInNewFolder.Count == 0
            ? ""
            : " Some copied files were left in the new folder: " + string.Join(" ", leftInNewFolder);
        return (sentence.EndsWith('.') ? sentence : sentence + ".") + left + " Your data is unchanged.";
    }

    // Whether the application now has an open store in dataPath. A reload does not throw when the new store cannot be used (it
    // degrades to the unavailable state), and startup can fall back to another path when settings.yaml cannot be read.
    private bool RunsOn(string dataPath) =>
        Startup is { Status: StoreStatus.Ready } startup
        && string.Equals(
            Path.TrimEndingDirectorySeparator(startup.DataPath),
            Path.TrimEndingDirectorySeparator(dataPath),
            StringComparison.OrdinalIgnoreCase);

    private StartupResult RunStartup() => new StartupCoordinator(locator, baseDirectory).Run();

    // Builds the root and resolves the first object that shows a page (the window at start, the DASHBOARD at a reload). The
    // store may open and still fail on the first page (a damaged record): that degrades to the unavailable flow of Start
    // APPLICATION 3b, SETTINGS active and BACKLOG and ARCHIVE disabled, exactly as the first start does.
    private T Compose<T>(StartupResult startup, string? initialActionId, Func<ServiceProvider, T> resolve)
        where T : notnull
    {
        Startup = startup;
        try
        {
            Services = CompositionRoot.Build(startup, this, initialActionId);
            return resolve(Services);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Debug.WriteLine(ex);
            ReleaseStore();
            Startup = StartupCoordinator.DegradeToUnavailable(startup, StoreFailure.Damaged);
            Services = CompositionRoot.Build(Startup, this, initialActionId);
            return resolve(Services);
        }
    }

    private void PostNotices(IReadOnlyList<StartupNotice> startupNotices, IReadOnlyList<StartupNotice> extraNotices)
    {
        var notifications = Services!.GetRequiredService<NotificationCenter>();
        foreach (var notice in startupNotices.Concat(extraNotices))
        {
            notifications.ShowError(notice.Title, notice.Detail);
        }
    }

    private void ReleaseStore()
    {
        Services?.Dispose();
        Services = null;
        Startup?.Database?.Dispose();
    }
}
