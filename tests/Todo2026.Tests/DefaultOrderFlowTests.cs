using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Backlog;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Default order through the real composition root and the real window (BKLG-09, D-18, D-19).
[TestClass]
public sealed class DefaultOrderFlowTests
{
    private static readonly string[] CBA = ["C", "B", "A"];
    private static readonly string[] AFirst = ["A", "C", "B"];

    [TestMethod, TestCategory("Wpf")]
    public void DefaultOrderButton_PutsTheScheduledItemFirst_AndItPersists()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = StartUp(appData, baseDirectory);
        try
        {
            WpfTestHost.Run(() =>
            {
                using var provider = CompositionRoot.Build(startup);
                var service = provider.GetRequiredService<BacklogService>();
                var a = service.Create("A", "");
                service.Create("B", "");
                service.Create("C", "");
                service.ToggleStatus(a.Id);

                var window = provider.GetRequiredService<MainWindow>();
                window.Show();
                try
                {
                    WpfTestHost.DoEvents();
                    CollectionAssert.AreEqual(CBA, Titles(window), "C is first before Default order");

                    WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.DefaultOrder"));

                    CollectionAssert.AreEqual(AFirst, Titles(window), "the SCHEDULED ITEM A moved to the top");
                    Assert.AreEqual("Default order", WpfTestHost.Find<Button>(window, "Backlog.DefaultOrder").ToolTip);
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

        // A new start on the same folders: A is still first.
        var reopened = StartUp(appData, baseDirectory);
        try
        {
            var ordered = new BacklogRepository(reopened.Database!).GetOrderedBacklog();
            CollectionAssert.AreEqual(AFirst, ordered.Select(item => item.Title).ToArray());
        }
        finally
        {
            reopened.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Wpf")]
    public void UndoButton_RestoresThePreviousOrder_AfterDefaultOrder()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = StartUp(appData, baseDirectory);
        try
        {
            WpfTestHost.Run(() =>
            {
                using var provider = CompositionRoot.Build(startup);
                var service = provider.GetRequiredService<BacklogService>();
                var a = service.Create("A", "");
                service.Create("B", "");
                service.Create("C", "");
                service.ToggleStatus(a.Id);

                var window = provider.GetRequiredService<MainWindow>();
                window.Show();
                try
                {
                    WpfTestHost.DoEvents();
                    WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.DefaultOrder"));
                    CollectionAssert.AreEqual(AFirst, Titles(window));

                    WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));

                    CollectionAssert.AreEqual(CBA, Titles(window), "Undo restored the previous order");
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

    private static string[] Titles(MainWindow window) =>
        [.. BacklogCardViewTests.Cards(window).Select(card => ((BacklogCardViewModel)card.DataContext).Title)];

    private static StartupResult StartUp(TempFolder appData, TempFolder baseDirectory) =>
        new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
}
