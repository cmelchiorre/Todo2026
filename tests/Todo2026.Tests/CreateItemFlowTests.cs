using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Views;
using Todo2026.Core.Domain;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The button path of Create New ITEM through the real composition root and the real window (BKLG-03, BKLG-04).
[TestClass]
public sealed class CreateItemFlowTests
{
    [TestMethod, TestCategory("Wpf")]
    public void NewItemButton_CreatesTheItemFirst_AndItPersists()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();

        RunInMainWindow(appData, baseDirectory, window =>
        {
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));

            WpfTestHost.Find<TextBox>(window, "Capture.Title").Text = "Pay rent";
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Create"));

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            var firstCard = WpfTestHost.Find<UserControl>(window, "Backlog.Card");
            Assert.AreEqual("Pay rent", AutomationProperties.GetName(firstCard));
        });

        // A new start on the same folders: the ITEM is still first, OPEN and Medium.
        var reopened = StartUp(appData, baseDirectory);
        try
        {
            var first = new BacklogRepository(reopened.Database!).GetOrderedBacklog()[0];
            Assert.AreEqual("Pay rent", first.Title);
            Assert.AreEqual(ItemStatus.Open, first.Status);
            Assert.AreEqual(Priority.Medium, first.Priority);
        }
        finally
        {
            reopened.Database?.Dispose();
        }
    }

    private static StartupResult StartUp(TempFolder appData, TempFolder baseDirectory) =>
        new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();

    // Starts the app in a temp environment, shows the real main window on the shared WPF thread and disposes everything.
    private static void RunInMainWindow(TempFolder appData, TempFolder baseDirectory, Action<Window> body)
    {
        var startup = StartUp(appData, baseDirectory);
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
                    body(window);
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
