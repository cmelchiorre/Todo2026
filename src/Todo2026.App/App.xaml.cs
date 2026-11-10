using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.Services;
using Todo2026.App.Views;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;

namespace Todo2026.App;

public partial class App : Application
{
    private StartupResult? _startup;
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        _startup = new StartupCoordinator(SettingsLocator.FromEnvironment(), AppContext.BaseDirectory).Run();
        _services = CompositionRoot.Build(_startup);

        var window = _services.GetRequiredService<MainWindow>();
        window.Show();

        // Startup notices (settings problems, first-run write failures) are shown after the window exists, in order.
        var notifications = _services.GetRequiredService<NotificationCenter>();
        foreach (var notice in _startup.Notices)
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
        var notifications = _services?.GetService<NotificationCenter>();
        notifications?.ShowError(
            "Todo2026 could not complete the last action",
            string.IsNullOrWhiteSpace(e.Exception.Message) ? "An unexpected problem occurred. Your data is unchanged." : e.Exception.Message);
        e.Handled = true;
    }
}
