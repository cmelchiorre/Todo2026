using System.IO;
using System.Text.Json;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Export ARCHIVE with "Delete the exported ITEMs from the system after export" (ARCH-07; D-20, D-21, D-22, D-23; alternate flows
// 2b, 3b, 6b): the second sanctioned deletion path of STORE-05. The extra confirmation comes after the export dialog; Cancel goes
// back to a new export dialog seeded with the inputs; the ITEMs are deleted in one transaction only after the file was written
// completely, and the deletion empties the session history (Undo Last Change).
[TestClass]
public sealed class ArchiveExportDeleteTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    private static readonly string[] ExportedTitles = ["on 11-20", "on 11-15"];

    private static readonly string[] LeftInTheArchive = ["on 11-09"];

    private static Item Archived(string title, DateOnly archivedDate, DateOnly? createdDate = null)
    {
        var item = Item.Create(title, "", createdDate ?? new DateOnly(2026, 1, 1));
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = archivedDate;
        return item;
    }

    // Three ARCHIVED ITEMs (11-09, 11-15, 11-20) and one OPEN ITEM on the BACKLOG; returns the two of the range 11-10 .. 11-21.
    private static (Item On1115, Item On1120) SeedArchive(BacklogFixture fixture)
    {
        var on1115 = Archived("on 11-15", new(2026, 11, 15));
        var on1120 = Archived("on 11-20", new(2026, 11, 20));
        fixture.Items.Insert(Archived("on 11-09", new(2026, 11, 9)));
        fixture.Items.Insert(on1115);
        fixture.Items.Insert(on1120);
        fixture.Seed("still open");
        return (on1115, on1120);
    }

    private static ArchiveExporter NewExporter(BacklogFixture fixture) =>
        new(ArchiveExportFlowTests.Startup(fixture.DataPath), fixture.Time);

    private static ArchivePageViewModel NewPage(BacklogFixture fixture, FakeFileDialogs fileDialogs, ArchiveExporter? exporter = null) =>
        new(fixture.ArchiveService, fixture.TagService, fixture.SessionHistory, fixture.Notifications, fixture.Dialogs,
            fixture.Navigator, fileDialogs, exporter ?? NewExporter(fixture));

    private static ExportDialogViewModel ExportDialog(BacklogFixture fixture) =>
        fixture.Dialogs.Current as ExportDialogViewModel ?? throw new AssertFailedException("The export dialog is not open.");

    // Opens the export dialog, narrows the range to 11-10 .. 11-21 (the ITEMs of 11-15 and 11-20), ticks the delete option and
    // confirms. Returns the running export.
    private static Task ConfirmWithDelete(BacklogFixture fixture, ArchivePageViewModel page)
    {
        var running = page.ExportCommand.ExecuteAsync(null);
        var dialog = ExportDialog(fixture);
        dialog.PickFromCommand.Execute(new DateOnly(2026, 11, 10));
        dialog.DeleteAfterExport = true;
        dialog.ConfirmCommand.Execute(null);
        return running;
    }

    private static string[] Titles(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        return [.. document.RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString()!)];
    }

    // ---- Core: ArchiveService.DeleteExported (STORE-05 second path, entity-model 3.1) ----

    [TestMethod, TestCategory("Unit")]
    public void DeleteExported_RemovesEveryExportedItem_KeepsTheBacklog_AndEmptiesTheSessionHistory()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, on1120) = SeedArchive(fixture);
        fixture.Service.Create("a step on the session history", "");
        var backlog = fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray();
        Assert.IsTrue(fixture.History.CanUndo);

        fixture.ArchiveService.DeleteExported([on1115.Id, on1120.Id]);

        Assert.IsNull(fixture.Items.FindById(on1115.Id));
        Assert.IsNull(fixture.Items.FindById(on1120.Id));
        CollectionAssert.AreEqual(LeftInTheArchive, fixture.ArchiveService.GetArchive().Select(item => item.Title).ToArray());
        CollectionAssert.AreEqual(backlog, fixture.Backlog.GetOrderedBacklog().Select(item => item.Id).ToArray());
        Assert.IsFalse(fixture.History.CanUndo, "a deletion empties the session history");
        Assert.IsFalse(fixture.History.CanRedo);
    }

    // ARCH-07 concurrency edge: one id that is no longer ARCHIVED (reopened meanwhile) makes the whole deletion fail; nothing is
    // deleted and the history keeps its steps.
    [TestMethod, TestCategory("Unit")]
    public void DeleteExported_WithAnItemNoLongerArchived_ThrowsAndDeletesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, on1120) = SeedArchive(fixture);
        fixture.ArchiveService.Reopen(on1120.Id);
        var store = fixture.StoreSnapshot();

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.ArchiveService.DeleteExported([on1115.Id, on1120.Id]));

        Assert.IsNotNull(fixture.Items.FindById(on1115.Id), "the first ITEM is not deleted: one transaction or nothing");
        Assert.AreEqual(store, fixture.StoreSnapshot());
        Assert.IsTrue(fixture.History.CanUndo, "a failed deletion keeps the history");
    }

    [TestMethod, TestCategory("Unit")]
    public void DeleteExported_WithAnUnknownId_ThrowsAndDeletesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, _) = SeedArchive(fixture);
        var store = fixture.StoreSnapshot();

        Assert.ThrowsExactly<InvalidOperationException>(() => fixture.ArchiveService.DeleteExported([on1115.Id, Guid.NewGuid()]));

        Assert.AreEqual(store, fixture.StoreSnapshot());
    }

    // ---- The export dialog carries the option ----

    [TestMethod, TestCategory("Unit")]
    public async Task TheDeleteOption_IsOffByDefault_AndExportReturnsIt()
    {
        var dialog = new ExportDialogViewModel(new(2026, 11, 1), new(2026, 11, 30), (_, _) => 2);
        Assert.IsFalse(dialog.DeleteAfterExport, "off by default (step 2)");
        Assert.AreEqual("Delete the exported ITEMs from the system after export", dialog.DeleteLabel);

        var result = new DialogHost().ShowAsync(dialog);
        dialog.DeleteAfterExport = true;
        dialog.ConfirmCommand.Execute(null);

        Assert.AreEqual(
            new ExportRequest(new(2026, 11, 1), new(2026, 11, 30), ArchiveExportFormat.Json, DeleteAfterExport: true), await result);
    }

    [TestMethod, TestCategory("Unit")]
    public void ASeededDialog_KeepsTheDeleteOption()
    {
        var previous = new ExportRequest(new(2026, 11, 5), new(2026, 11, 20), ArchiveExportFormat.Docx, DeleteAfterExport: true);

        var dialog = new ExportDialogViewModel(new(2026, 11, 1), new(2026, 11, 30), (_, _) => 2, previous);

        Assert.AreEqual(new DateOnly(2026, 11, 5), dialog.FromDate);
        Assert.AreEqual(new DateOnly(2026, 11, 20), dialog.ToDate);
        Assert.AreEqual(ArchiveExportFormat.Docx, dialog.Format);
        Assert.IsTrue(dialog.DeleteAfterExport);
    }

    // ---- The page (tracer): confirm, Save As, write, delete ----

    // Tracer (ARCH-07, D-21, D-22, D-23): with the option on and no managed file, Export asks "Delete 2 ITEM(s)?" with Cancel
    // focused and Delete neutral; after Delete, Save As and a successful write the two ITEMs are deleted, the session history is
    // empty, their cards leave the ARCHIVE and the notice says they were deleted.
    [TestMethod, TestCategory("Unit")]
    public async Task Tracer_DeleteAfterExport_ConfirmsWritesThenDeletes()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, on1120) = SeedArchive(fixture);
        fixture.Service.Create("a step on the session history", "");
        using var target = new TempFolder();
        var path = target.Combine("deleted.json");
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = path };
        using var page = NewPage(fixture, fileDialogs);

        var running = ConfirmWithDelete(fixture, page);

        var confirmation = fixture.Dialogs.Current as ConfirmationDialogViewModel;
        Assert.IsNotNull(confirmation, "the extra confirmation of 3b is open");
        Assert.AreEqual("Delete 2 ITEM(s)?", confirmation.Heading);
        Assert.AreEqual(
            "After the export, the 2 exported ITEM(s) will be deleted permanently. This cannot be undone.",
            confirmation.Message);
        Assert.AreEqual("Delete", confirmation.ConfirmLabel);
        Assert.IsTrue(confirmation.FocusCancelFirst, "Cancel has the initial focus");
        Assert.IsTrue(confirmation.IsConfirmNeutral, "Delete is the neutral button");
        Assert.AreEqual(0, fileDialogs.SaveAsRequests.Count, "Save As comes after the confirmation");

        confirmation.ConfirmCommand.Execute(null);
        await running;

        CollectionAssert.AreEqual(ExportedTitles, Titles(path), "the file holds the ITEMs that were deleted");
        Assert.IsNull(fixture.Items.FindById(on1115.Id));
        Assert.IsNull(fixture.Items.FindById(on1120.Id));
        CollectionAssert.AreEqual(LeftInTheArchive, page.Items.Select(card => card.Title).ToArray(), "their cards left the ARCHIVE");
        Assert.AreEqual(1, page.TotalCount);
        Assert.IsFalse(fixture.History.CanUndo, "the deletion emptied the session history");
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NotificationKind.Info, notice.Kind);
        Assert.AreEqual("Export complete", notice.Title);
        Assert.AreEqual($"2 ITEM(s) exported to {path}. They were deleted from Todo2026.", notice.Detail);
        Assert.IsFalse(fixture.Dialogs.IsOpen);
    }

    // Without the option the export runs as before: no confirmation, nothing deleted, the history untouched.
    [TestMethod, TestCategory("Unit")]
    public async Task WithoutTheOption_NoConfirmation_AndNothingIsDeleted()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedArchive(fixture);
        fixture.Service.Create("a step on the session history", "");
        using var target = new TempFolder();
        var path = target.Combine("kept.json");
        using var page = NewPage(fixture, new FakeFileDialogs { SaveAsAnswer = path });
        var store = fixture.StoreSnapshot();

        var running = page.ExportCommand.ExecuteAsync(null);
        ExportDialog(fixture).ConfirmCommand.Execute(null);
        await running;

        Assert.AreEqual(store, fixture.StoreSnapshot());
        Assert.IsTrue(fixture.History.CanUndo);
        Assert.AreEqual("3 ITEM(s) exported to " + path + ".", fixture.Notifications.Items.Single().Detail);
    }

    // 6a with the option on: the write fails, so nothing is deleted.
    [TestMethod, TestCategory("Unit")]
    public async Task AFailedWrite_DeletesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedArchive(fixture);
        fixture.Service.Create("a step on the session history", "");
        using var target = new TempFolder();
        var exporter = NewExporter(fixture);
        exporter.BeforeMoveForTests = () => throw new IOException("Injected writer failure.");
        using var page = NewPage(fixture, new FakeFileDialogs { SaveAsAnswer = target.Combine("fails.json") }, exporter);
        var store = fixture.StoreSnapshot();

        var running = ConfirmWithDelete(fixture, page);
        fixture.AnswerConfirmation(confirm: true);
        await running;

        Assert.AreEqual(store, fixture.StoreSnapshot(), "a failed write deletes nothing");
        Assert.IsTrue(fixture.History.CanUndo);
        Assert.AreEqual(3, page.TotalCount);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The archive could not be exported", notice.Title);
        StringAssert.EndsWith(notice.Detail, " Your data is unchanged.");
    }

    // 3b, Pitfall 13: Cancel on the confirmation shows a NEW export dialog seeded with the previous inputs; nothing is written
    // and nothing is deleted.
    [TestMethod, TestCategory("Unit")]
    public async Task CancelOnTheConfirmation_ReturnsToASeededExportDialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedArchive(fixture);
        using var target = new TempFolder();
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = target.Combine("never.json") };
        using var page = NewPage(fixture, fileDialogs);
        var store = fixture.StoreSnapshot();

        var running = page.ExportCommand.ExecuteAsync(null);
        var first = ExportDialog(fixture);
        first.PickFromCommand.Execute(new DateOnly(2026, 11, 10));
        first.PickToCommand.Execute(new DateOnly(2026, 11, 20));
        first.IsDocx = true;
        first.DeleteAfterExport = true;
        first.ConfirmCommand.Execute(null);
        fixture.AnswerConfirmation(confirm: false);

        var again = ExportDialog(fixture);
        Assert.AreNotSame(first, again, "a new instance: a dialog completes only once");
        Assert.AreEqual(new DateOnly(2026, 11, 10), again.FromDate);
        Assert.AreEqual(new DateOnly(2026, 11, 20), again.ToDate);
        Assert.AreEqual(ArchiveExportFormat.Docx, again.Format);
        Assert.IsTrue(again.DeleteAfterExport);
        Assert.IsFalse(again.IsBusy);

        again.CancelCommand.Execute(null);
        await running;

        Assert.AreEqual(0, fileDialogs.SaveAsRequests.Count, "nothing was written");
        Assert.AreEqual(0, Directory.GetFiles(target.Path).Length);
        Assert.AreEqual(store, fixture.StoreSnapshot(), "nothing was deleted");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // The record deletion fails after a successful write (an exported ITEM was reopened meanwhile): the file stays, nothing is
    // deleted, and the notice says so.
    [TestMethod, TestCategory("Unit")]
    public async Task AFailedDeletion_AfterASuccessfulWrite_KeepsEveryItem_AndSaysTheFileWasWritten()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, on1120) = SeedArchive(fixture);
        using var target = new TempFolder();
        var path = target.Combine("written.json");
        var exporter = NewExporter(fixture);
        exporter.BeforeMoveForTests = () =>
        {
            var reopened = fixture.Items.FindById(on1120.Id)!;
            reopened.Status = ItemStatus.Open;
            reopened.ArchivedDate = null;
            fixture.Items.Update(reopened);
            return Task.CompletedTask;
        };
        using var page = NewPage(fixture, new FakeFileDialogs { SaveAsAnswer = path }, exporter);

        var running = ConfirmWithDelete(fixture, page);
        fixture.AnswerConfirmation(confirm: true);
        await running;

        Assert.IsTrue(File.Exists(path), "the export file was written");
        Assert.IsNotNull(fixture.Items.FindById(on1115.Id), "nothing was deleted");
        Assert.IsNotNull(fixture.Items.FindById(on1120.Id));
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NotificationKind.Error, notice.Kind);
        Assert.AreEqual("The exported ITEMs could not be deleted", notice.Title);
        StringAssert.EndsWith(notice.Detail, " The export file was written. Your data is unchanged.");
    }

    // ARCH-07 idempotency edge: after a deleting export of a range the same range holds no ITEM, so the dialog says so and the
    // deletion cannot run twice.
    [TestMethod, TestCategory("Unit")]
    public async Task AfterADeletingExport_TheSameRangeIsEmpty()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedArchive(fixture);
        using var target = new TempFolder();
        using var page = NewPage(fixture, new FakeFileDialogs { SaveAsAnswer = target.Combine("once.json") });

        var running = ConfirmWithDelete(fixture, page);
        fixture.AnswerConfirmation(confirm: true);
        await running;

        var again = page.ExportCommand.ExecuteAsync(null);
        var dialog = ExportDialog(fixture);
        dialog.PickFromCommand.Execute(new DateOnly(2026, 11, 10));
        dialog.PickToCommand.Execute(new DateOnly(2026, 11, 21));

        Assert.AreEqual("No items in this range.", dialog.CountText);
        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        dialog.CancelCommand.Execute(null);
        await again;
    }
}
