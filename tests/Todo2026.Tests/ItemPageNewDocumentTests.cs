using System.IO;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Create FILE and add LINK (ITEM-14, D-08, D-12, D-13, D-24): "New document" on the Links control asks for a caption, checks the
// .docx association, writes an empty .docx into <DataPath>\Files\<YYYY>\<MM>\, opens it through the shell and appends the LINK
// with its path relative to the Data Path. Creating a file empties the page history. Nothing is ever really launched: the fixture's
// launcher only records what it was handed.
[TestClass]
public sealed class ItemPageNewDocumentTests
{
    // The fixture clock is noon of this day, local time (FixedTimeProvider).
    private static readonly DateOnly Today = new(2026, 11, 26);
    private const string MeetingNotes = @"Files\2026\11\note-20261126-120000-meeting-notes.docx";

    private static LinkDialogViewModel NewDocumentDialog(BacklogFixture fixture) =>
        fixture.Dialogs.Current as LinkDialogViewModel ?? throw new AssertFailedException("The New document dialog is not open.");

    // Runs "New document" and creates the document with the given caption.
    private static async Task CreateAsync(BacklogFixture fixture, ItemPageViewModel page, string caption)
    {
        var run = page.NewDocumentCommand.ExecuteAsync(null);
        var dialog = NewDocumentDialog(fixture);
        dialog.Caption = caption;
        dialog.ConfirmCommand.Execute(null);
        await run;
    }

    // ITEM-14 tracer: the dialog "New document" has the one field Caption pre-filled "Note" and the button "Create"; Create writes
    // note-<yyyyMMdd-HHmmss>-<slug>.docx into Files\<YYYY>\<MM>\, hands its full path to the shell once and appends the LINK with the
    // relative path. The draft has unsaved changes, and nothing is left to undo or redo.
    [TestMethod, TestCategory("Unit")]
    public async Task Tracer_NewDocument_CreatesTheNote_OpensIt_AndLinksIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        var run = page.NewDocumentCommand.ExecuteAsync(null);
        var dialog = NewDocumentDialog(fixture);
        Assert.AreEqual("New document", dialog.Heading);
        Assert.AreEqual("Note", dialog.Caption);
        Assert.IsFalse(dialog.ShowsTarget, "only the Caption is shown");
        Assert.AreEqual("Create", dialog.ConfirmLabel);
        Assert.IsFalse(dialog.FocusTargetFirst, "the first focus is in the Caption");
        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null), "the pre-filled caption can be confirmed");

        dialog.Caption = "Meeting notes";
        dialog.ConfirmCommand.Execute(null);
        await run;

        var full = Path.Combine(fixture.DataPath, MeetingNotes);
        Assert.IsTrue(File.Exists(full), "the note is written in Files\\YYYY\\MM");
        CollectionAssert.AreEqual(new[] { full }, fixture.Launcher.Started.ToArray(), "the note is opened once");
        CollectionAssert.Contains(fixture.Associations.Queries.ToArray(), ".docx", "the .docx association was checked");
        Assert.AreEqual(LinkList.From([new LinkDraft("Meeting notes", MeetingNotes)]), page.Draft.Links);
        Assert.AreEqual(1, page.LinkRows.Count);
        Assert.IsTrue(page.HasChanges);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.AreEqual(0, page.PageRedoCount);
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no notice");
        CollectionAssert.AreEqual(new[] { MeetingNotes }, page.CreatedFiles.ToArray());
    }

    // D-08, APP-07 (Undo Last Change): Create FILE and add LINK records no page step and empties the page history; Undo and Redo
    // have nothing left afterwards.
    [TestMethod, TestCategory("Unit")]
    public async Task NewDocument_EmptiesThePageHistory_AndRecordsNoStep()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        foreach (var title in new[] { "Pay the rent", "Pay the rent today" })
        {
            page.BeginTextEdit(ItemTextField.Title);
            page.Title = title;
            page.EndTextEdit();
        }

        page.History.UndoCommand.Execute(null);
        Assert.AreEqual(1, page.PageUndoCount);
        Assert.AreEqual(1, page.PageRedoCount);

        await CreateAsync(fixture, page, "Meeting notes");

        Assert.AreEqual(0, page.PageUndoCount);
        Assert.AreEqual(0, page.PageRedoCount);
        Assert.AreEqual("Nothing to undo", page.History.UndoToolTip);
        Assert.AreEqual("Nothing to redo", page.History.RedoToolTip);
        Assert.AreEqual("Pay the rent", page.Title, "the draft keeps what it held");
        Assert.AreEqual(1, page.Draft.Links.Count);
    }

    // Save ITEM postcondition (D-13): the created file is in the page's created-files set until a successful Save, which stores
    // the LINK and empties the set; the file stays on disk.
    [TestMethod, TestCategory("Unit")]
    public async Task ASuccessfulSave_StoresTheLink_AndEmptiesTheCreatedFiles()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        await CreateAsync(fixture, page, "Meeting notes");
        CollectionAssert.AreEqual(new[] { MeetingNotes }, page.CreatedFiles.ToArray());

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual(0, page.CreatedFiles.Count, "nothing was created since the last save");
        var stored = fixture.Items.FindById(item.Id)!;
        Assert.AreEqual(1, stored.Links.Count);
        Assert.AreEqual("Meeting notes", stored.Links[0].Caption);
        Assert.AreEqual(MeetingNotes, stored.Links[0].Target);
        Assert.IsTrue(File.Exists(Path.Combine(fixture.DataPath, MeetingNotes)), "the saved note stays on disk");
        Assert.IsFalse(page.HasChanges);
    }

    // D-05: no "New document" on a page opened for viewing, and never behind an open dialog.
    [TestMethod, TestCategory("Unit")]
    public void NewDocument_IsOffOnAReadOnlyPage_AndBehindAnOpenDialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var readOnly = new ItemPageViewModel(
            fixture.Items.FindById(item.Id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, fixture.Opener, fixture.FileStore)
        {
            IsReadOnly = true,
        };
        using var page = fixture.NewItemPage(item.Id);

        Assert.IsFalse(readOnly.NewDocumentCommand.CanExecute(null), "not on a page opened for viewing");
        Assert.IsTrue(page.NewDocumentCommand.CanExecute(null));

        var pending = fixture.Dialogs.ShowAsync(new ConfirmationDialogViewModel("Other", "Another dialog.", "OK"));
        Assert.IsFalse(page.NewDocumentCommand.CanExecute(null), "not behind an open dialog");
        fixture.AnswerConfirmation(false);
        Assert.IsTrue(pending.IsCompleted);
        Assert.IsTrue(page.NewDocumentCommand.CanExecute(null), "available again once the dialog is closed");
    }
}
