using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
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

    public void Dispose() => ReleaseStore();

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
