using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.App.Views.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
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
            fixture.Navigator, fileDialogs, exporter ?? NewExporter(fixture), fixture.FileStore);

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

    // ---- The managed files of an export (D-21; Delete or Archive ITEM 3a, store-wide reference rule WR-07) ----

    private const string P = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private const string NoteFile = @"Files\2026\11\note-1.docx";
    private const string MailFile = @"Files\2026\11\email-2.eml";
    private const string SharedFile = @"Files\2026\11\shared-3.docx";
    private const string HeldByOther = @"Files\2026\11\other-4.eml";
    private const string EmbeddedByOther = @"Files\2026\11\embedded-5.docx";

    private static string ContentsLinkingTo(string target) =>
        $"<FlowDocument xmlns=\"{P}\"><Paragraph>see <Hyperlink NavigateUri=\"{target}\">it</Hyperlink></Paragraph></FlowDocument>";

    private static Link LinkTo(string caption, string target) => new() { Caption = caption, Target = target };

    private static string WriteManagedFile(BacklogFixture fixture, string relative)
    {
        var file = Path.Combine(fixture.DataPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "managed");
        return file;
    }

    // The ARCHIVE of SeedArchive with LINKs: the ITEM of 11-20 (exported first) links the note and the shared file; the ITEM of
    // 11-15 links the mail, the shared file, the file the ITEM of 11-09 also links, and the file the OPEN ITEM embeds in its
    // Contents. Returns the two ITEMs of the range 11-10 .. 11-21.
    private static (Item On1115, Item On1120) SeedArchiveWithFiles(BacklogFixture fixture)
    {
        var on1120 = Archived("on 11-20", new(2026, 11, 20));
        on1120.Links = [LinkTo("Note", NoteFile), LinkTo("Shared (first)", SharedFile)];
        var on1115 = Archived("on 11-15", new(2026, 11, 15));
        on1115.Links =
        [
            LinkTo("Shared (second)", SharedFile),
            LinkTo("Mail", MailFile),
            LinkTo("Held", HeldByOther),
            LinkTo("Embedded", EmbeddedByOther),
            LinkTo("Site", "https://example.com"),
        ];
        var on1109 = Archived("on 11-09", new(2026, 11, 9));
        on1109.Links = [LinkTo("Also held", HeldByOther)];
        fixture.Items.Insert(on1109);
        fixture.Items.Insert(on1115);
        fixture.Items.Insert(on1120);
        var open = Item.Create("still open", "", Today);
        open.Contents = ContentsLinkingTo(EmbeddedByOther);
        fixture.Seed(open);
        return (on1115, on1120);
    }

    private static readonly ManagedLinkFile[] ExportedFiles =
    [
        new(NoteFile, "note-1.docx", "Note"),
        new(SharedFile, "shared-3.docx", "Shared (first)"),
        new(MailFile, "email-2.eml", "Mail"),
    ];

    private static DeleteItemFilesDialogViewModel FilesDialog(BacklogFixture fixture) =>
        fixture.Dialogs.Current as DeleteItemFilesDialogViewModel
            ?? throw new AssertFailedException("The managed-files dialog is not open.");

    [TestMethod, TestCategory("Unit")]
    public void ReferencedByItemsOutside_CountsTheLinksAndEmbeddedLinksOfEveryOtherItem()
    {
        var a = Item.Create("a", "", Today);
        a.Links = [LinkTo("Note", NoteFile)];
        var b = Item.Create("b", "", Today);
        b.Contents = ContentsLinkingTo(MailFile);
        var c = Archived("c", Today);
        c.Links = [LinkTo("Held", HeldByOther)];
        var d = Item.Create("d", "", Today);
        d.Contents = ContentsLinkingTo(EmbeddedByOther);
        string[] keys = [NoteFile, MailFile, HeldByOther, EmbeddedByOther];

        var found = ManagedFileReferences.ReferencedByItemsOutside([a, b, c, d], new HashSet<Guid> { a.Id, b.Id }, keys);

        CollectionAssert.AreEquivalent(new[] { HeldByOther, EmbeddedByOther }, found.ToArray(), "the excluded ITEMs do not count");
    }

    // ARCH-07 adjacency and ordering edges: the files of the exported ITEMs in export order (11-20 first) and LINK order, each
    // file once with the caption of its first LINK; a file an ITEM outside the export links or embeds is left out; a web address
    // is never a managed file.
    [TestMethod, TestCategory("Unit")]
    public void ManagedFilesToDeleteWithExport_ListsEachFileOnce_InExportOrder_WithoutTheFilesOthersReference()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, on1120) = SeedArchiveWithFiles(fixture);

        var files = fixture.ArchiveService.ManagedFilesToDeleteWithExport([on1115.Id, on1120.Id]);

        CollectionAssert.AreEqual(ExportedFiles, files.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void ManagedFilesToDeleteWithExport_IsEmpty_WhenNoExportedItemHasAManagedFile()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, on1120) = SeedArchive(fixture);

        Assert.AreEqual(0, fixture.ArchiveService.ManagedFilesToDeleteWithExport([on1115.Id, on1120.Id]).Count);
    }

    // The BACKLOG Delete ITEM dialog keeps its texts byte for byte.
    [TestMethod, TestCategory("Unit")]
    public void TheDeleteItemFilesDialog_KeepsItsBacklogTexts_ByDefault()
    {
        var dialog = new DeleteItemFilesDialogViewModel("Pay rent", ExportedFiles);

        Assert.AreEqual("Delete ITEM and its files?", dialog.Heading);
        Assert.AreEqual("'Pay rent' has files the app manages:", dialog.Message);
        Assert.AreEqual("Delete ITEM and files", dialog.ItemAndFilesLabel);
        Assert.AreEqual("Delete ITEM only", dialog.ItemOnlyLabel);
    }

    // WR-04: choosing a managed file of an exported ITEM as the export target would write over it and then delete the export
    // with the ITEMs. The export is refused: the file, the ITEMs and the other files stay.
    [TestMethod, TestCategory("Unit")]
    public async Task ExportOntoAManagedFileOfAnExportedItem_IsRefused_AndDeletesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, on1120) = SeedArchiveWithFiles(fixture);
        var note = WriteManagedFile(fixture, NoteFile);
        var mail = WriteManagedFile(fixture, MailFile);
        using var page = NewPage(fixture, new FakeFileDialogs { SaveAsAnswer = note });

        var running = ConfirmWithDelete(fixture, page);
        FilesDialog(fixture).ItemAndFilesCommand.Execute(null);
        await running;

        Assert.AreEqual("managed", File.ReadAllText(note), "the managed file is not written over");
        Assert.IsTrue(File.Exists(mail));
        Assert.IsNotNull(fixture.Items.FindById(on1115.Id));
        Assert.IsNotNull(fixture.Items.FindById(on1120.Id));
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The archive could not be exported", notice.Title);
        Assert.AreEqual(ArchiveExporter.AppDataCause + " Your data is unchanged.", notice.Detail);
    }

    // D-21: with managed files the confirmation is the managed-files dialog with the export texts; "Delete ITEMs and files"
    // deletes the records, then the listed files, and keeps the files other ITEMs still reference.
    [TestMethod, TestCategory("Unit")]
    public async Task DeleteItemsAndFiles_DeletesTheRecordsThenTheListedFiles_AndKeepsTheOthers()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, on1120) = SeedArchiveWithFiles(fixture);
        var note = WriteManagedFile(fixture, NoteFile);
        var mail = WriteManagedFile(fixture, MailFile);
        var shared = WriteManagedFile(fixture, SharedFile);
        var held = WriteManagedFile(fixture, HeldByOther);
        var embedded = WriteManagedFile(fixture, EmbeddedByOther);
        using var target = new TempFolder();
        var path = target.Combine("with-files.json");
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = path };
        using var page = NewPage(fixture, fileDialogs);

        var running = ConfirmWithDelete(fixture, page);

        var dialog = FilesDialog(fixture);
        Assert.AreEqual("Delete 2 ITEM(s)?", dialog.Heading);
        Assert.AreEqual(
            "After the export, the 2 exported ITEM(s) will be deleted permanently. This cannot be undone. They have files the app manages:",
            dialog.Message);
        Assert.AreEqual("Delete ITEMs and files", dialog.ItemAndFilesLabel);
        Assert.AreEqual("Delete ITEMs only", dialog.ItemOnlyLabel);
        CollectionAssert.AreEqual(ExportedFiles, dialog.Files.ToArray());
        Assert.AreEqual(0, fileDialogs.SaveAsRequests.Count, "Save As comes after the confirmation");

        dialog.ItemAndFilesCommand.Execute(null);
        await running;

        Assert.IsNull(fixture.Items.FindById(on1115.Id));
        Assert.IsNull(fixture.Items.FindById(on1120.Id));
        Assert.IsFalse(File.Exists(note));
        Assert.IsFalse(File.Exists(mail));
        Assert.IsFalse(File.Exists(shared));
        Assert.IsTrue(File.Exists(held), "an ARCHIVED ITEM outside the export still links it");
        Assert.IsTrue(File.Exists(embedded), "an OPEN ITEM still embeds it in its Contents");
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual($"2 ITEM(s) exported to {path}. They were deleted from Todo2026.", notice.Detail);
    }

    // "Delete ITEMs only" deletes the records and no file.
    [TestMethod, TestCategory("Unit")]
    public async Task DeleteItemsOnly_DeletesNoFile()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, on1120) = SeedArchiveWithFiles(fixture);
        var note = WriteManagedFile(fixture, NoteFile);
        var mail = WriteManagedFile(fixture, MailFile);
        using var target = new TempFolder();
        using var page = NewPage(fixture, new FakeFileDialogs { SaveAsAnswer = target.Combine("only.json") });

        var running = ConfirmWithDelete(fixture, page);
        FilesDialog(fixture).ItemOnlyCommand.Execute(null);
        await running;

        Assert.IsNull(fixture.Items.FindById(on1115.Id));
        Assert.IsNull(fixture.Items.FindById(on1120.Id));
        Assert.IsTrue(File.Exists(note));
        Assert.IsTrue(File.Exists(mail));
        Assert.AreEqual("Export complete", fixture.Notifications.Items.Single().Title);
    }

    // 3a.3a: a listed file held open by another program is left on disk; the ITEMs are deleted anyway, and one notice names the
    // file with its cause and says the ITEMs were deleted.
    [TestMethod, TestCategory("Unit")]
    public async Task AFileHeldOpen_IsLeftOnDisk_TheItemsAreDeleted_AndOneNoticeNamesIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        var (on1115, _) = SeedArchiveWithFiles(fixture);
        WriteManagedFile(fixture, NoteFile);
        var mail = WriteManagedFile(fixture, MailFile);
        using var target = new TempFolder();
        using var page = NewPage(fixture, new FakeFileDialogs { SaveAsAnswer = target.Combine("held.json") });

        var running = ConfirmWithDelete(fixture, page);
        using (new FileStream(mail, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            FilesDialog(fixture).ItemAndFilesCommand.Execute(null);
            await running;
        }

        Assert.IsNull(fixture.Items.FindById(on1115.Id), "the ITEMs are deleted anyway");
        Assert.IsTrue(File.Exists(mail));
        var leftover = fixture.Notifications.Items.Single(notice => notice.Kind == NotificationKind.Error);
        Assert.AreEqual("A file was left on disk", leftover.Title);
        Assert.AreEqual("email-2.eml: The file is open in another program. The ITEMs were deleted.", leftover.Detail);
        Assert.AreEqual(
            "Export complete", fixture.Notifications.Items.Single(notice => notice.Kind == NotificationKind.Info).Title);
    }

    // 3b, Pitfall 13: Cancel on the managed-files dialog returns to the seeded export dialog; nothing is written or deleted.
    [TestMethod, TestCategory("Unit")]
    public async Task CancelOnTheFilesDialog_ReturnsToTheSeededExportDialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedArchiveWithFiles(fixture);
        var note = WriteManagedFile(fixture, NoteFile);
        var fileDialogs = new FakeFileDialogs();
        using var page = NewPage(fixture, fileDialogs);
        var store = fixture.StoreSnapshot();

        var running = ConfirmWithDelete(fixture, page);
        FilesDialog(fixture).CancelCommand.Execute(null);

        var again = ExportDialog(fixture);
        Assert.AreEqual(new DateOnly(2026, 11, 10), again.FromDate);
        Assert.IsTrue(again.DeleteAfterExport);
        again.CancelCommand.Execute(null);
        await running;

        Assert.AreEqual(0, fileDialogs.SaveAsRequests.Count);
        Assert.AreEqual(store, fixture.StoreSnapshot());
        Assert.IsTrue(File.Exists(note));
    }

    // ARCH-07 empty edge (IN-05): a managed folder target is never listed and never deleted; with nothing else left the
    // two-choice confirmation is shown.
    [TestMethod, TestCategory("Unit")]
    public async Task AManagedFolder_IsNeverListed_SoTheTwoChoiceConfirmationIsShown()
    {
        const string Folder = @"Files\2026";
        using var fixture = BacklogFixture.Create(Today);
        var (_, on1120) = SeedArchive(fixture);
        var withFolder = fixture.Items.FindById(on1120.Id)!;
        withFolder.Links = [LinkTo("Year", Folder)];
        fixture.Items.Update(withFolder);
        Directory.CreateDirectory(Path.Combine(fixture.DataPath, Folder));
        using var target = new TempFolder();
        using var page = NewPage(fixture, new FakeFileDialogs { SaveAsAnswer = target.Combine("folder.json") });

        var running = ConfirmWithDelete(fixture, page);

        Assert.IsInstanceOfType<ConfirmationDialogViewModel>(fixture.Dialogs.Current);
        fixture.AnswerConfirmation(confirm: true);
        await running;

        Assert.IsTrue(Directory.Exists(Path.Combine(fixture.DataPath, Folder)), "the folder is never deleted");
        Assert.IsNull(fixture.Items.FindById(on1120.Id));
    }

    // ---- The view: the DOCX warning and the keyboard path of the option (D-20, 2b; ui-ux-specs 1.10) ----

    private static readonly DateOnly DialogOldest = new(2026, 11, 1);
    private static readonly DateOnly DialogNewest = new(2026, 11, 30);

    private static IEnumerable<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in Descendants<T>(child))
            {
                yield return nested;
            }
        }
    }

    // Runs the body with the given dialog host shown in the real overlay.
    private static void WithOverlay(DialogHost host, Action<DialogOverlay, Window> body)
    {
        var overlay = new DialogOverlay { DataContext = host };
        var window = WpfTestHost.Show(new Grid { Children = { overlay } }, 900, 700);
        window.Activate();
        try
        {
            body(overlay, window);
        }
        finally
        {
            window.Close();
        }
    }

    // Runs the body with an export dialog open in the real overlay; the count is 3 for every valid range.
    private static void WithDialogView(Action<DialogHost, ExportDialogViewModel, ExportDialogView, Task<ExportRequest?>> body) =>
        WpfTestHost.Run(() =>
        {
            var host = new DialogHost();
            WithOverlay(host, (overlay, _) =>
            {
                var dialog = new ExportDialogViewModel(DialogOldest, DialogNewest, (from, to) => from <= to ? 3 : 0);
                var result = host.ShowAsync(dialog);
                WpfTestHost.DoIdle();
                body(host, dialog, Descendants<ExportDialogView>(overlay).Single(), result);
            });
        });

    private static void PressSpace(CheckBox target)
    {
        var source = PresentationSource.FromVisual(target)!;
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Space) { RoutedEvent = Keyboard.KeyDownEvent });
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Space) { RoutedEvent = Keyboard.KeyUpEvent });
        WpfTestHost.DoEvents();
    }

    // 2b: the warning is on the peach pill under the option, shown only for DOCX with the option on; JSON hides it.
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_DocxWarning_ShowsOnlyForDocxWithTheOption()
    {
        WithDialogView((_, dialog, view, _) =>
        {
            var delete = WpfTestHost.Find<CheckBox>(view, "ExportDialog.Delete");
            Assert.AreEqual("Delete the exported ITEMs from the system after export", delete.Content);
            Assert.IsFalse(delete.IsChecked == true, "off by default");
            Assert.IsFalse(WpfTestHost.Exists(view, "ExportDialog.DocxWarning"));

            dialog.IsDocx = true;
            WpfTestHost.DoEvents();
            Assert.IsFalse(WpfTestHost.Exists(view, "ExportDialog.DocxWarning"), "DOCX alone shows no warning");

            dialog.DeleteAfterExport = true;
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(view, "ExportDialog.DocxWarning"));
            StringAssert.EndsWith(WpfTestHost.Find<TextBlock>(view, "ExportDialog.DocxWarning").Text, "Choose JSON to keep it.");

            dialog.IsJson = true;
            WpfTestHost.DoEvents();
            Assert.IsFalse(WpfTestHost.Exists(view, "ExportDialog.DocxWarning"));
        });
    }

    // The option is a normal Tab stop after the format; Space toggles it, and Enter on it confirms with the option.
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_SpaceTogglesTheOption_AndEnterOnItConfirms()
    {
        WithDialogView((host, dialog, view, result) =>
        {
            var delete = WpfTestHost.Find<CheckBox>(view, "ExportDialog.Delete");
            Assert.IsTrue(delete.IsTabStop);
            delete.Focus();

            PressSpace(delete);
            Assert.IsTrue(dialog.DeleteAfterExport, "Space ticks the option");
            PressSpace(delete);
            Assert.IsFalse(dialog.DeleteAfterExport, "Space unticks it");
            PressSpace(delete);

            WpfTestHost.PressKey(delete, Key.Enter);

            Assert.IsFalse(host.IsOpen);
            Assert.AreEqual(new ExportRequest(DialogOldest, DialogNewest, ArchiveExportFormat.Json, DeleteAfterExport: true), result.Result);
        });
    }

    // 3b in the real overlay: the confirmation has Cancel focused and Delete in the neutral style; Esc cancels back to the export
    // dialog seeded with the inputs.
    [TestMethod, TestCategory("Wpf")]
    public void Confirmation_HasCancelFocused_AndEscReturnsToTheSeededExportDialog()
    {
        WpfTestHost.Run(() =>
        {
            using var fixture = BacklogFixture.Create(Today);
            SeedArchive(fixture);
            using var page = NewPage(fixture, new FakeFileDialogs());
            WithOverlay(fixture.Dialogs, (overlay, window) =>
            {
                var running = ConfirmWithDelete(fixture, page);
                WpfTestHost.DoIdle();

                var view = Descendants<ConfirmationDialogView>(overlay).Single();
                var cancel = WpfTestHost.Find<Button>(view, "ConfirmDialog.Cancel");
                var confirm = WpfTestHost.Find<Button>(view, "ConfirmDialog.Confirm");
                Assert.AreSame(cancel, FocusManager.GetFocusedElement(window), "Cancel has the initial focus");
                Assert.AreEqual("Delete", confirm.Content);
                Assert.AreEqual(
                    ((SolidColorBrush)view.FindResource("Brush.Separator")).Color,
                    ((SolidColorBrush)confirm.Background).Color,
                    "Delete is the neutral button");

                WpfTestHost.PressKey(cancel, Key.Escape);
                WpfTestHost.DoIdle();

                var again = fixture.Dialogs.Current as ExportDialogViewModel;
                Assert.IsNotNull(again, "Esc returns to the export dialog");
                Assert.AreEqual(new DateOnly(2026, 11, 10), again.FromDate);
                Assert.IsTrue(again.DeleteAfterExport);
                Assert.IsTrue(WpfTestHost.Find<CheckBox>(Descendants<ExportDialogView>(overlay).Single(), "ExportDialog.Delete").IsChecked == true);

                again.CancelCommand.Execute(null);
                WpfTestHost.DoEvents();
                Assert.IsTrue(running.IsCompleted);
            });
        });
    }

    // D-21 in the real overlay: the managed-files dialog shows the export labels, and "Delete ITEMs only" has the initial focus.
    [TestMethod, TestCategory("Wpf")]
    public void FilesDialog_ShowsTheExportLabels_AndFocusesDeleteItemsOnly()
    {
        WpfTestHost.Run(() =>
        {
            using var fixture = BacklogFixture.Create(Today);
            SeedArchiveWithFiles(fixture);
            using var page = NewPage(fixture, new FakeFileDialogs());
            WithOverlay(fixture.Dialogs, (overlay, window) =>
            {
                var running = ConfirmWithDelete(fixture, page);
                WpfTestHost.DoIdle();

                var view = Descendants<DeleteItemFilesDialogView>(overlay).Single();
                var itemOnly = WpfTestHost.Find<Button>(view, "DeleteFilesDialog.ItemOnly");
                Assert.AreEqual("Delete 2 ITEM(s)?", WpfTestHost.Find<TextBlock>(view, "DeleteFilesDialog.Heading").Text);
                Assert.AreEqual("Delete ITEMs only", itemOnly.Content);
                Assert.AreEqual("Delete ITEMs and files", WpfTestHost.Find<Button>(view, "DeleteFilesDialog.ItemAndFiles").Content);
                Assert.AreSame(itemOnly, FocusManager.GetFocusedElement(window), "Delete ITEMs only has the initial focus");

                WpfTestHost.Find<Button>(view, "DeleteFilesDialog.Cancel").Command.Execute(null);
                ExportDialog(fixture).CancelCommand.Execute(null);
                WpfTestHost.DoEvents();
                Assert.IsTrue(running.IsCompleted);
            });
        });
    }
}
