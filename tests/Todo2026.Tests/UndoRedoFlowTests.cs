using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Views;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Undo and Redo through the real composition root and the real window (APP-05, APP-06).
[TestClass]
public sealed class UndoRedoFlowTests
{
    [TestMethod, TestCategory("Wpf")]
    public void UndoRedoControl_IsInTheHeaderOfTheBacklogArchiveAndSettingsPages()
    {
        MainWindowHost.Run(window =>
        {
            foreach (var (nav, page) in new[] { ("Nav.Backlog", "Page.Backlog"), ("Nav.Archive", "Page.Archive"), ("Nav.Settings", "Page.Settings") })
            {
                WpfTestHost.Find<RadioButton>(window, nav).IsChecked = true;
                WpfTestHost.DoEvents();

                Assert.IsTrue(WpfTestHost.Exists(window, page), page);
                Assert.IsTrue(WpfTestHost.Exists(window, "History.Undo"), "Undo on " + page);
                Assert.IsTrue(WpfTestHost.Exists(window, "History.Redo"), "Redo on " + page);
                Assert.IsFalse(WpfTestHost.Find<Button>(window, "History.Undo").IsEnabled, "the history is empty at start");
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void UndoAndRedoButtons_RemoveAndRestoreTheCreatedItem()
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
                    var repository = new BacklogRepository(startup.Database!);

                    // Create "Pay rent" through the dialog, then close the ITEM PAGE.
                    WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
                    WpfTestHost.Find<TextBox>(window, "Capture.Title").Text = "Pay rent";
                    WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Create"));
                    WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Close"));
                    Assert.IsTrue(WpfTestHost.Exists(window, "Backlog.Card"));
                    Assert.IsTrue(WpfTestHost.Find<Button>(window, "History.Undo").IsEnabled);
                    Assert.IsFalse(WpfTestHost.Find<Button>(window, "History.Redo").IsEnabled);

                    WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));
                    Assert.IsFalse(WpfTestHost.Exists(window, "Backlog.Card"), "the card is gone");
                    Assert.AreEqual(0, repository.GetOrderedBacklog().Count);
                    Assert.AreEqual(0, new ItemRepository(startup.Database!).GetAll().Count, "the store holds no ITEM");

                    WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Redo"));
                    Assert.IsTrue(WpfTestHost.Exists(window, "Backlog.Card"));
                    Assert.AreEqual("Pay rent", repository.GetOrderedBacklog()[0].Title);
                    Assert.IsTrue(WpfTestHost.Find<Button>(window, "History.Undo").IsEnabled);
                    Assert.IsFalse(WpfTestHost.Find<Button>(window, "History.Redo").IsEnabled);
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
