using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Views;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.History;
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
                    Foreground.Ensure(window, required: false);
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
                    WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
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

    [TestMethod, TestCategory("Wpf")]
    public void AStepThatRemovesAnItem_AsksFirst_EscKeepsIt_UndoRunsIt()
    {
        RunReal((window, provider, _) =>
        {
            var history = provider.GetRequiredService<ChangeHistory>();
            var undone = 0;
            var redone = 0;
            history.Push(new HistoryStep("Create 'Pay rent'", () => undone++, () => redone++)
            {
                UndoRemoves = new RemovedEntity(RemovedEntityKind.Item, "Pay rent"),
            });

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));
            Assert.AreEqual("Undo?", WpfTestHost.Find<TextBlock>(window, "ConfirmDialog.Heading").Text);
            Assert.AreEqual(
                "Undo \"Create 'Pay rent'\"? The ITEM 'Pay rent' will be removed. Redo can bring it back until your next change.",
                WpfTestHost.Find<TextBlock>(window, "ConfirmDialog.Message").Text);
            var confirm = WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm");
            Assert.AreEqual("Undo", confirm.Content);
            Assert.AreSame(confirm, FocusManager.GetFocusedElement(window), "logical focus is on the primary button");

            Foreground.Ensure(window);
            WpfTestHost.PressKey((Button)FocusManager.GetFocusedElement(window), Key.Escape);
            Assert.IsFalse(WpfTestHost.Exists(window, "ConfirmDialog.Confirm"), "Esc closed the dialog");
            Assert.AreEqual(0, undone);
            Assert.AreEqual(1, history.UndoCount);
            Assert.AreEqual(0, history.RedoCount);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
            Assert.AreEqual(1, undone);
            Assert.AreEqual(0, history.UndoCount);
            Assert.AreEqual(1, history.RedoCount);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Redo"));
            Assert.IsFalse(WpfTestHost.Exists(window, "ConfirmDialog.Confirm"), "Redo of a Create does not ask");
            Assert.AreEqual(1, redone);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void UndoOfACreatedItem_AsksFirst_EscKeepsIt_ConfirmRemovesIt()
    {
        RunReal((window, _, database) =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            WpfTestHost.Find<TextBox>(window, "Capture.Title").Text = "Pay rent";
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Create"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Close"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Backlog.Card"));
            var itemsBefore = new ItemRepository(database).GetAll().Count;

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));
            Assert.AreEqual("Undo?", WpfTestHost.Find<TextBlock>(window, "ConfirmDialog.Heading").Text);
            Assert.AreEqual(
                "Undo \"Create 'Pay rent'\"? The ITEM 'Pay rent' will be removed. Redo can bring it back until your next change.",
                WpfTestHost.Find<TextBlock>(window, "ConfirmDialog.Message").Text);
            var confirm = WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm");
            Assert.AreSame(confirm, FocusManager.GetFocusedElement(window), "logical focus is on the primary button");

            Foreground.Ensure(window);
            WpfTestHost.PressKey((Button)FocusManager.GetFocusedElement(window), Key.Escape);
            Assert.IsFalse(WpfTestHost.Exists(window, "ConfirmDialog.Confirm"), "Esc closed the dialog");
            Assert.IsTrue(WpfTestHost.Exists(window, "Backlog.Card"), "the card is unchanged");
            Assert.AreEqual(itemsBefore, new ItemRepository(database).GetAll().Count);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
            Assert.IsFalse(WpfTestHost.Exists(window, "Backlog.Card"), "the card is gone");
            Assert.AreEqual(0, new ItemRepository(database).GetAll().Count, "the store holds no ITEM");

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Redo"));
            Assert.IsFalse(WpfTestHost.Exists(window, "ConfirmDialog.Confirm"), "Redo of a Create does not ask");
            Assert.IsTrue(WpfTestHost.Exists(window, "Backlog.Card"), "the card is back");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void UndoOnSettingsOfABacklogArchive_AsksAndNamesTheBacklogPage()
    {
        RunReal((window, _, database) =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            WpfTestHost.Find<TextBox>(window, "Capture.Title").Text = "Pay rent";
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Create"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Close"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Card.ArchiveDelete"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ArchiveDialog.Archive"));
            Assert.IsFalse(WpfTestHost.Exists(window, "Backlog.Card"), "the ITEM left the BACKLOG");

            WpfTestHost.Find<RadioButton>(window, "Nav.Settings").IsChecked = true;
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Settings"));
            Assert.IsTrue(WpfTestHost.Find<Button>(window, "History.Undo").IsEnabled, "the history is shared with SETTINGS");

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));

            Assert.AreEqual("Undo?", WpfTestHost.Find<TextBlock>(window, "ConfirmDialog.Heading").Text);
            StringAssert.Contains(
                WpfTestHost.Find<TextBlock>(window, "ConfirmDialog.Message").Text,
                "This change was made on the BACKLOG page.");
            Assert.IsTrue(
                new ItemRepository(database).GetAll().All(item => item.Status == Todo2026.Core.Domain.ItemStatus.Archived),
                "nothing changed while the dialog is open");

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"));
            Assert.IsFalse(WpfTestHost.Exists(window, "ConfirmDialog.Confirm"), "the dialog closed");

            WpfTestHost.Find<RadioButton>(window, "Nav.Backlog").IsChecked = true;
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(window, "Backlog.Card"), "the USER finds the ITEM on its own page");
        });
    }

    // The real composition over a temp store, the window shown, the body run on the WPF thread.
    private static void RunReal(Action<MainWindow, IServiceProvider, LiteDatabase> body)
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
                    Foreground.Ensure(window, required: false);
                    body(window, provider, startup.Database!);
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
