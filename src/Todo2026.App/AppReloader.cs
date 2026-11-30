using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.Services;
using Todo2026.App.Views;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;

namespace Todo2026.App;

// RED skeleton: Start shows the window; Reload and SwitchDataPath are not implemented yet.
public sealed class AppReloader(SettingsLocator locator, string baseDirectory) : IDisposable
{
    public StartupResult? Startup { get; private set; }

    public ServiceProvider? Services { get; private set; }

    public MainWindow? Window { get; private set; }

    public void Start()
    {
        Startup = new StartupCoordinator(locator, baseDirectory).Run();
        Services = CompositionRoot.Build(Startup);
        Window = Services.GetRequiredService<MainWindow>();
        Window.Show();
        var notifications = Services.GetRequiredService<NotificationCenter>();
        foreach (var notice in Startup.Notices)
        {
            notifications.ShowError(notice.Title, notice.Detail);
        }
    }

    public void Reload(string initialActionId, IReadOnlyList<StartupNotice> extraNotices) => _ = Window;

    public SettingsWriteResult SwitchDataPath(string fullPath) => new(SettingsWriteOutcome.Failed, Window is null ? fullPath : "not implemented");

    public void Dispose()
    {
        Services?.Dispose();
        Startup?.Database?.Dispose();
    }
}
