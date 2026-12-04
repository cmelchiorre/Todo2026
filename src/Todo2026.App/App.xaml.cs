using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.Services;
using Todo2026.Core.Settings;

namespace Todo2026.App;

// The reloader lives exactly as long as the application: OnExit disposes it (an Application is never disposed itself).
#pragma warning disable CA1001
public partial class App : Application
#pragma warning restore CA1001
{
    // The one owner of the store, the composition root and the window for the whole run (D-28).
    private AppReloader? _reloader;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        // Start APPLICATION; a first page that cannot be read degrades to the unavailable flow inside the reloader (3b).
        _reloader = new AppReloader(SettingsLocator.FromEnvironment(), AppContext.BaseDirectory);
        _reloader.Start();
    }

    // Logoff, shutdown or restart must not drop an unsaved draft (requirements 1.4; code review 03 CR-02).
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        if (_reloader?.Window?.HoldSessionEnd() == true)
        {
            e.Cancel = true;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // DI does not dispose instances it did not create; the reloader disposes the root, then the store (checkpoints the file).
        _reloader?.Dispose();
        base.OnExit(e);
    }

    // An unexpected UI-thread error becomes a notice, and the window stays open. Writes are transactional (research Pattern 15).
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Debug.WriteLine(e.Exception);
        if (_reloader is not { IsWindowShown: true })
        {
            // Startup did not finish (a failure in the store, the composition or the first page): there is no window
            // to show a notice in, so the failure must not be swallowed. Leaving it unhandled ends the process and
            // releases the data file.
            return;
        }

        // The notification center of the CURRENT root: after a reload the old one is gone with its window content.
        var notifications = _reloader.Services?.GetService<NotificationCenter>();
        notifications?.ShowError(
            "Todo2026 could not complete the last action",
            string.IsNullOrWhiteSpace(e.Exception.Message) ? "An unexpected problem occurred. Your data is unchanged." : e.Exception.Message);
        e.Handled = true;
    }
}
