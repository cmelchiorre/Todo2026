using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Views;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;

namespace Todo2026.Tests.Support;

// Starts the real application composition in temp folders and shows the real main window on the shared WPF thread.
internal static class MainWindowHost
{
    public static void Run(Action<MainWindow> body) => Run((window, _) => body(window));

    // The same, with the composition's services for tests that look into the store.
    public static void Run(Action<MainWindow, IServiceProvider> body)
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            WpfTestHost.Run(() =>
            {
                using var provider = CompositionRoot.Build(startup);
                var window = provider.GetRequiredService<MainWindow>();
                window.Show();
                try
                {
                    WpfTestHost.DoEvents();
                    body(window, provider);
                }
                finally
                {
                    window.Close();
                }
            });
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }
}
