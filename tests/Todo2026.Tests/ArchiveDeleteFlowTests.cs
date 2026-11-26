using System.IO;
using System.Windows;
using System.Windows.Automation;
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

    // ----- Delete ITEM with managed files (BKLG-08; Delete or Archive ITEM 3a.2-3a.5) -----

    private const string OfferMail = @"Files\2026\11\email-offer.eml";
    private const string PlanNote = @"Files\2026\11\note-plan.docx";
    private static readonly string[] FileRows = ["email-offer.eml - Offer mail", "note-plan.docx - Plan"];

    // Gives the middle ITEM ("two") LINKs to two managed files (one of them twice, in another spelling) and writes both files.
    private static (Guid Id, string Mail, string Note) GiveTheMiddleItemManagedFiles(MainWindow window, LiteDB.LiteDatabase database, string dataPath)
    {
        var items = new ItemRepository(database);
        var id = ((BacklogCardViewModel)BacklogCardViewTests.Cards(window)[1].DataContext).Id;
        var item = items.FindById(id)!;
        item.Links =
        [
            new Link { Caption = "Offer mail", Target = OfferMail },
            new Link { Caption = "Site", Target = "https://example.com" },
            new Link { Caption = "Plan", Target = PlanNote },
            new Link { Caption = "Offer again", Target = "files/2026/11/email-offer.eml" },
        ];
        Assert.IsTrue(items.Update(item));

        var mail = Path.Combine(dataPath, OfferMail);
        var note = Path.Combine(dataPath, PlanNote);
        Directory.CreateDirectory(Path.GetDirectoryName(mail)!);
        File.WriteAllText(mail, "mail");
        File.WriteAllText(note, "note");
        return (id, mail, note);
    }

    private static void OpenTheFilesDialog(MainWindow window)
    {
        WpfTestHost.Click(WpfTestHost.Find<Button>(BacklogCardViewTests.Cards(window)[1], "Card.ArchiveDelete"));
        WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ArchiveDialog.Delete"));
        WpfTestHost.DoIdle();
    }

    private static List<TextBlock> FileRowsOf(DependencyObject root)
    {
        var rows = new List<TextBlock>();
        var pending = new Stack<DependencyObject>([root]);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (current is TextBlock text && AutomationProperties.GetAutomationId(text) == "DeleteFilesDialog.File")
            {
                rows.Add(text);
            }

            for (var i = VisualTreeHelper.GetChildrenCount(current) - 1; i >= 0; i--)
            {
                pending.Push(VisualTreeHelper.GetChild(current, i));
            }
        }

        return rows;
    }

    // The managed-files dialog in the real window: the heading, the message naming the ITEM, one row per file (listed once, in the
    // order of the first LINK) with its file name and caption, and the row Cancel, "Delete ITEM and files" (neutral), "Delete ITEM
    // only" (primary, rightmost, initial focus). "Delete ITEM and files" deletes the ITEM and both files.
    [TestMethod, TestCategory("Wpf")]
    public void DeleteWithManagedFiles_ShowsTheFilesDialog_AndDeleteItemAndFilesDeletesBoth()
    {
        Run(OneTwoThree, (window, database, dataPath) =>
        {
            var (id, mail, note) = GiveTheMiddleItemManagedFiles(window, database, dataPath);

            OpenTheFilesDialog(window);

            Assert.IsFalse(WpfTestHost.Exists(window, "ArchiveDialog.Archive"), "the Archive/Delete dialog closed");
            Assert.AreEqual("Delete ITEM and its files?", WpfTestHost.Find<TextBlock>(window, "DeleteFilesDialog.Heading").Text);
            Assert.AreEqual("'two' has files the app manages:", WpfTestHost.Find<TextBlock>(window, "DeleteFilesDialog.Message").Text);
            CollectionAssert.AreEqual(FileRows, FileRowsOf(window).Select(row => row.Text).ToArray());

            var cancel = WpfTestHost.Find<Button>(window, "DeleteFilesDialog.Cancel");
            var itemOnly = WpfTestHost.Find<Button>(window, "DeleteFilesDialog.ItemOnly");
            var itemAndFiles = WpfTestHost.Find<Button>(window, "DeleteFilesDialog.ItemAndFiles");
            Assert.AreEqual("Cancel", cancel.Content);
            Assert.AreEqual("Delete ITEM only", itemOnly.Content);
            Assert.AreEqual("Delete ITEM and files", itemAndFiles.Content);
            Assert.AreSame(Application.Current.FindResource("Style.Button.Secondary"), cancel.Style);
            Assert.AreSame(Application.Current.FindResource("Style.Button.Primary"), itemOnly.Style);
            Assert.AreSame(Application.Current.FindResource("Style.Button.Neutral"), itemAndFiles.Style);
            Assert.IsFalse(cancel.IsCancel || itemOnly.IsDefault || itemAndFiles.IsDefault, "no IsDefault or IsCancel");
            var row = (StackPanel)itemOnly.Parent;
            CollectionAssert.AreEqual(new[] { cancel, itemAndFiles, itemOnly }, row.Children.Cast<Button>().ToArray(), "primary rightmost");
            Assert.AreSame(itemOnly, FocusManager.GetFocusedElement(window), "\"Delete ITEM only\", the choice that keeps the files, has the initial focus");

            WpfTestHost.Click(itemAndFiles);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "the overlay is gone");
            CollectionAssert.AreEqual(OneThree, Titles(window));
            Assert.IsNull(new ItemRepository(database).FindById(id));
            Assert.IsFalse(File.Exists(mail));
            Assert.IsFalse(File.Exists(note));
        });
    }

    // Esc in the managed-files dialog is Cancel (3a.5): nothing is changed and both files stay.
    [TestMethod, TestCategory("Wpf")]
    public void EscInTheFilesDialog_ChangesNothing()
    {
        Run(OneTwoThree, (window, database, dataPath) =>
        {
            var (_, mail, note) = GiveTheMiddleItemManagedFiles(window, database, dataPath);
            var before = Snapshot(database);
            OpenTheFilesDialog(window);

            WpfTestHost.PressKey((IInputElement)FocusManager.GetFocusedElement(window), Key.Escape);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "Esc closed the dialog");
            Assert.AreEqual(before, Snapshot(database));
            CollectionAssert.AreEqual(OneTwoThree, Titles(window));
            Assert.IsTrue(File.Exists(mail));
            Assert.IsTrue(File.Exists(note));
        });
    }

    private static string Snapshot(LiteDB.LiteDatabase database) =>
        StoreHelpers.Snapshot(database, StoreCollections.Items) + "\n--\n" + StoreHelpers.Snapshot(database, StoreCollections.BacklogOrder);

    private static string[] Titles(MainWindow window) =>
        [.. BacklogCardViewTests.Cards(window).Select(card => ((BacklogCardViewModel)card.DataContext).Title)];

    // The real composition over a fresh store; the titles are created through the service so the first title is first.
    private static void Run(string[] titles, Action<MainWindow, LiteDB.LiteDatabase> body) =>
        Run(titles, (window, database, _) => body(window, database));

    // The same, with the Data Path the managed LINK files resolve against (<DataPath>\Files\).
    private static void Run(string[] titles, Action<MainWindow, LiteDB.LiteDatabase, string> body)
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
                    body(window, startup.Database!, startup.DataPath);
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
