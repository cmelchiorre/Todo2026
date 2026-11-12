using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Delete or Archive ITEM through the real composition root and the real window (BKLG-06, BKLG-07, APP-07).
[TestClass]
public sealed class ArchiveDeleteFlowTests
{
    private static readonly string[] OneTwoThree = ["one", "two", "three"];
    private static readonly string[] OneThree = ["one", "three"];

    [TestMethod, TestCategory("Wpf")]
    public void ArchiveButton_ArchivesTheMiddleItem_AndUndoBringsItBack()
    {
        Run(OneTwoThree, (window, database) =>
        {
            var items = new ItemRepository(database);
            var cards = BacklogCardViewTests.Cards(window);
            CollectionAssert.AreEqual(OneTwoThree, Titles(window));
            var middleId = ((BacklogCardViewModel)cards[1].DataContext).Id;

            WpfTestHost.Click(WpfTestHost.Find<Button>(cards[1], "Card.ArchiveDelete"));
            Assert.IsTrue(WpfTestHost.Exists(window, "ArchiveDialog.Archive"), "the dialog is open");
            Assert.AreEqual("two", WpfTestHost.Find<TextBlock>(window, "ArchiveDialog.ItemTitle").Text);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ArchiveDialog.Archive"));

            Assert.IsFalse(WpfTestHost.Exists(window, "ArchiveDialog.Archive"), "the dialog closed");
            CollectionAssert.AreEqual(OneThree, Titles(window));
            var stored = items.FindById(middleId)!;
            Assert.AreEqual(ItemStatus.Archived, stored.Status);
            Assert.AreEqual(DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime), stored.ArchivedDate);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));

            CollectionAssert.AreEqual(OneTwoThree, Titles(window), "the card is back in the middle");
            Assert.AreEqual(ItemStatus.Open, items.FindById(middleId)!.Status);
            Assert.IsNull(items.FindById(middleId)!.ArchivedDate);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ArchiveHasInitialFocus_DeleteIsNotTheAccent()
    {
        Run(OneTwoThree, (window, _) =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(BacklogCardViewTests.Cards(window)[0], "Card.ArchiveDelete"));
            WpfTestHost.DoEvents();

            var archive = WpfTestHost.Find<Button>(window, "ArchiveDialog.Archive");
            var delete = WpfTestHost.Find<Button>(window, "ArchiveDialog.Delete");
            var cancel = WpfTestHost.Find<Button>(window, "ArchiveDialog.Cancel");
            Assert.AreSame(archive, FocusManager.GetFocusedElement(window), "logical focus is on Archive, the reversible choice");
            if (window.IsActive)
            {
                Assert.IsTrue(archive.IsKeyboardFocused, "keyboard focus is on Archive");
            }

            var accent = (Color)Application.Current.Resources["Color.Accent"];
            Assert.AreEqual(accent, ((SolidColorBrush)archive.Background).Color, "Archive is the accent primary");
            Assert.AreNotEqual(accent, ((SolidColorBrush)delete.Background).Color, "Delete is neutral, never the accent");
            Assert.IsFalse(delete.IsDefault, "Delete is never the default button");
            Assert.IsFalse(delete.IsCancel);
            Assert.IsFalse(archive.IsDefault, "no IsDefault anywhere: the keys come from the registry");

            var row = (StackPanel)archive.Parent;
            CollectionAssert.AreEqual(new[] { cancel, delete, archive }, row.Children.Cast<Button>().ToArray(), "the row reads Cancel, Delete, Archive");
            Assert.AreEqual("Archive keeps the ITEM on the ARCHIVE page. Delete removes it for good.", WpfTestHost.Find<TextBlock>(window, "ArchiveDialog.Message").Text);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Esc_CancelsTheDialog_AndChangesNothing()
    {
        Run(OneTwoThree, (window, database) =>
        {
            var before = Snapshot(database);
            WpfTestHost.Click(WpfTestHost.Find<Button>(BacklogCardViewTests.Cards(window)[1], "Card.ArchiveDelete"));
            WpfTestHost.DoEvents();

            WpfTestHost.PressKey((Button)FocusManager.GetFocusedElement(window), Key.Escape);

            Assert.IsFalse(WpfTestHost.Exists(window, "ArchiveDialog.Archive"), "Esc closed the dialog");
            Assert.AreEqual(before, Snapshot(database));
            CollectionAssert.AreEqual(OneTwoThree, Titles(window));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void DeleteButton_DeletesWithoutFurtherConfirmation_AndUndoIsDisabled()
    {
        Run(OneTwoThree, (window, database) =>
        {
            var items = new ItemRepository(database);
            var cards = BacklogCardViewTests.Cards(window);
            var middleId = ((BacklogCardViewModel)cards[1].DataContext).Id;
            Assert.IsTrue(WpfTestHost.Find<Button>(window, "History.Undo").IsEnabled, "the creations are undoable before the Delete");

            WpfTestHost.Click(WpfTestHost.Find<Button>(cards[1], "Card.ArchiveDelete"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ArchiveDialog.Delete"));

            Assert.IsFalse(WpfTestHost.Exists(window, "ArchiveDialog.Archive"), "no further confirmation dialog");
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            CollectionAssert.AreEqual(OneThree, Titles(window));
            Assert.IsNull(items.FindById(middleId));
            Assert.IsFalse(WpfTestHost.Find<Button>(window, "History.Undo").IsEnabled, "Undo is disabled after a Delete");
            Assert.IsFalse(WpfTestHost.Find<Button>(window, "History.Redo").IsEnabled);
        });
    }

    private static string Snapshot(LiteDB.LiteDatabase database) =>
        StoreHelpers.Snapshot(database, StoreCollections.Items) + "\n--\n" + StoreHelpers.Snapshot(database, StoreCollections.BacklogOrder);

    private static string[] Titles(MainWindow window) =>
        [.. BacklogCardViewTests.Cards(window).Select(card => ((BacklogCardViewModel)card.DataContext).Title)];

    // The real composition over a fresh store; the titles are created through the service so the first title is first.
    private static void Run(string[] titles, Action<MainWindow, LiteDB.LiteDatabase> body)
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            WpfTestHost.Run(() =>
            {
                using var provider = CompositionRoot.Build(startup);
                var service = provider.GetRequiredService<BacklogService>();
                foreach (var title in Enumerable.Reverse(titles))
                {
                    service.Create(title, "");
                }

                var window = provider.GetRequiredService<MainWindow>();
                window.Show();
                try
                {
                    WpfTestHost.DoEvents();
                    body(window, startup.Database!);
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
