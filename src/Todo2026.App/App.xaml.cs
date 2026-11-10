using System.Windows;
using Microsoft.Extensions.DependencyInjection;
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

        _startup = new StartupCoordinator(SettingsLocator.FromEnvironment(), AppContext.BaseDirectory).Run();
        _services = CompositionRoot.Build(_startup);

        var window = _services.GetRequiredService<MainWindow>();
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // DI does not dispose instances it did not create; the store is disposed here (checkpoints the file).
        _services?.Dispose();
        _startup?.Database?.Dispose();
        base.OnExit(e);
    }
}
