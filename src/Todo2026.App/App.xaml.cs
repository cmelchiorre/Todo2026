using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.Services;
using Todo2026.App.Views;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;

namespace Todo2026.App;

public partial class App : Application
{
    private StartupResult? _startup;
    private ServiceProvider? _services;
    private bool _windowShown;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        _startup = new StartupCoordinator(SettingsLocator.FromEnvironment(), AppContext.BaseDirectory).Run();
        try
        {
            ShowMain(_startup);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // The store opened but the first page could not be read (a damaged record). Fall back to the unavailable
            // flow: Settings is shown with the cause, and Backlog and Archive stay disabled (Start APPLICATION 3b).
            Debug.WriteLine(ex);
            _services?.Dispose();
            _services = null;
            _startup.Database?.Dispose();
            _startup = StartupCoordinator.DegradeToUnavailable(_startup, StoreFailure.Damaged);
            ShowMain(_startup);
        }
    }

    private void ShowMain(StartupResult startup)
    {
        _services = CompositionRoot.Build(startup);

        var window = _services.GetRequiredService<MainWindow>();
        window.Show();
        _windowShown = true;

        // Startup notices (settings problems, store problems) are shown after the window exists, in order.
        var notifications = _services.GetRequiredService<NotificationCenter>();
        foreach (var notice in startup.Notices)
        {
            notifications.ShowError(notice.Title, notice.Detail);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // DI does not dispose instances it did not create; the store is disposed here (checkpoints the file).
        _services?.Dispose();
        _startup?.Database?.Dispose();
        base.OnExit(e);
    }

    // An unexpected UI-thread error becomes a notice, and the window stays open. Writes are transactional (research Pattern 15).
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Debug.WriteLine(e.Exception);
        if (!_windowShown)
        {
            // Startup did not finish (a failure in the store, the composition or the first page): there is no window
            // to show a notice in, so the failure must not be swallowed. Leaving it unhandled ends the process and
            // releases the data file.
            return;
        }

        var notifications = _services?.GetService<NotificationCenter>();
        notifications?.ShowError(
            "Todo2026 could not complete the last action",
            string.IsNullOrWhiteSpace(e.Exception.Message) ? "An unexpected problem occurred. Your data is unchanged." : e.Exception.Message);
        e.Handled = true;
    }
}
