using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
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

                    // Best effort: tests that need real keyboard focus call Foreground.Ensure(window) themselves and fail there, by name.
                    Foreground.Ensure(window, required: false);
                    body(window, provider);
                }
                finally
                {
                    CloseWindow(window);
                }
            });
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }

    // A test may already have closed the window (calling Close again would throw). A page left with unsaved changes
    // asks first (D-08): answer Discard so no test ever leaks an open window into the next one.
    private static void CloseWindow(MainWindow window)
    {
        if (!IsOpen(window))
        {
            return;
        }

        window.Close();
        if (window.DataContext is DashboardViewModel { Dialogs.Current: UnsavedChangesDialogViewModel dialog })
        {
            dialog.DiscardCommand.Execute(null);
            for (var attempt = 0; attempt < 20 && IsOpen(window); attempt++)
            {
                WpfTestHost.DoIdle();
            }
        }
    }

    private static bool IsOpen(MainWindow window) => PresentationSource.FromVisual(window) is not null;
}
