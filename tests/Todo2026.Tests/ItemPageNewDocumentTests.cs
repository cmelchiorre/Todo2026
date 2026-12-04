using System.IO;
using System.IO.Packaging;
using System.Windows;
using System.Windows.Controls;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.App.Views.Dialogs;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;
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

    // ----- every failure of Create FILE (3a, 3b, 4a, 5a, 6a) leaves the draft, the page history and the created set alone -----

    private const string NoticeTitle = "The document could not be created";

    // A page with one page step already recorded, so "the page history is unchanged" can be seen.
    private static ItemPageViewModel PageWithOneStep(BacklogFixture fixture)
    {
        var item = fixture.Seed("Pay rent")[0];
        var page = fixture.NewItemPage(item.Id);
        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";
        page.EndTextEdit();
        Assert.AreEqual(1, page.PageUndoCount);
        return page;
    }

    private static void AssertNothingChanged(BacklogFixture fixture, ItemPageViewModel page, ItemDraft before)
    {
        Assert.AreEqual(before, page.Draft, "the draft is unchanged");
        Assert.AreEqual(1, page.PageUndoCount, "the page history is unchanged");
        Assert.AreEqual(0, page.CreatedFiles.Count, "nothing joined the created-files set");
        Assert.AreEqual(0, page.LinkRows.Count);
        var month = Path.Combine(fixture.DataPath, "Files", "2026", "11");
        Assert.AreEqual(0, Directory.Exists(month) ? Directory.GetFiles(month).Length : 0, "no file is left in Files\\2026\\11");
    }

    // 3b: Cancel creates nothing, asks nothing, launches nothing.
    [TestMethod, TestCategory("Unit")]
    public async Task Cancel_CreatesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = PageWithOneStep(fixture);
        var before = page.Draft;

        var run = page.NewDocumentCommand.ExecuteAsync(null);
        NewDocumentDialog(fixture).CancelCommand.Execute(null);
        await run;

        AssertNothingChanged(fixture, page, before);
        Assert.IsFalse(Directory.Exists(Path.Combine(fixture.DataPath, "Files")), "no folder is created");
        Assert.AreEqual(0, fixture.Associations.Queries.Count);
        Assert.AreEqual(0, fixture.Launcher.Started.Count);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // 3a: a blank Caption asks for the caption and keeps the dialog open; nothing is created until a caption is given.
    [TestMethod, TestCategory("Unit")]
    public async Task ABlankCaption_KeepsTheDialogOpen()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = PageWithOneStep(fixture);
        var before = page.Draft;

        var run = page.NewDocumentCommand.ExecuteAsync(null);
        var dialog = NewDocumentDialog(fixture);
        dialog.Caption = "   ";
        dialog.ConfirmCommand.Execute(null);

        Assert.AreSame(dialog, fixture.Dialogs.Current, "the dialog stays open");
        Assert.AreEqual(LinkRules.CaptionRequired, dialog.Message);
        Assert.IsFalse(run.IsCompleted);
        dialog.CancelCommand.Execute(null);
        await run;
        AssertNothingChanged(fixture, page, before);
    }

    // 4a (T-5-34): with no application associated with .docx nothing is created, nothing is launched, no LINK is added, and one
    // notice names the cause.
    [TestMethod, TestCategory("Unit")]
    public async Task NoApplicationForDocx_CreatesNothing_AndShowsTheNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Associations.Missing.Add(".docx");
        using var page = PageWithOneStep(fixture);
        var before = page.Draft;

        await CreateAsync(fixture, page, "Meeting notes");

        AssertNothingChanged(fixture, page, before);
        Assert.IsFalse(Directory.Exists(Path.Combine(fixture.DataPath, "Files")), "the check runs before anything is created");
        Assert.AreEqual(0, fixture.Launcher.Started.Count);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NoticeTitle, notice.Title);
        Assert.AreEqual("No application is associated with .docx files. Your data is unchanged.", notice.Detail);
    }

    // 5a: a file that cannot be written (a file named Files blocks the managed folder) adds nothing and the notice has the cause.
    [TestMethod, TestCategory("Unit")]
    public async Task AFileThatCannotBeWritten_AddsNothing_AndShowsTheCause()
    {
        using var fixture = BacklogFixture.Create(Today);
        File.WriteAllText(Path.Combine(fixture.DataPath, "Files"), "not a folder");
        using var page = PageWithOneStep(fixture);
        var before = page.Draft;

        await CreateAsync(fixture, page, "Meeting notes");

        AssertNothingChanged(fixture, page, before);
        Assert.AreEqual(0, fixture.Launcher.Started.Count);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NoticeTitle, notice.Title);
        Assert.AreEqual(StoreFailure.CannotCreate + " Your data is unchanged.", notice.Detail);
    }

    // 6a: a launch that fails (ThrowOnStart) deletes the new file again, adds no LINK, keeps the draft and the page history, and
    // the notice has the cause.
    [TestMethod, TestCategory("Unit")]
    public async Task ALaunchFailure_DeletesTheNewFile_AddsNothing_AndShowsTheCause()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Launcher.ThrowOnStart = new InvalidOperationException("The shell refused the file.");
        using var page = PageWithOneStep(fixture);
        var before = page.Draft;

        await CreateAsync(fixture, page, "Meeting notes");

        AssertNothingChanged(fixture, page, before);
        Assert.IsFalse(File.Exists(Path.Combine(fixture.DataPath, MeetingNotes)), "the new file is deleted");
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NoticeTitle, notice.Title);
        Assert.AreEqual("The system reported: The shell refused the file. Your data is unchanged.", notice.Detail);
    }

    // 6a, T-5-33: when the new file cannot be removed after a failed launch (something holds it open), it is never left behind
    // silently: the one notice names it with its cause, and still no LINK is added.
    [TestMethod, TestCategory("Unit")]
    public async Task ALaunchFailure_WhoseFileCannotBeRemoved_NamesTheFileLeftOnDisk_InTheOneNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        FileStream? held = null;
        var launcher = new InspectingLauncher(path =>
        {
            held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            throw new InvalidOperationException("The shell refused the file.");
        });
        var opener = new TargetOpener(launcher, fixture.Associations, fixture.Dialogs, fixture.Notifications, fixture.DataPath);
        using var page = new ItemPageViewModel(
            fixture.Items.FindById(item.Id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, opener, fixture.FileStore);

        try
        {
            await CreateAsync(fixture, page, "Meeting notes");
        }
        finally
        {
            held?.Dispose();
        }

        Assert.AreEqual(0, page.Draft.Links.Count);
        Assert.AreEqual(0, page.CreatedFiles.Count);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NoticeTitle, notice.Title);
        Assert.AreEqual(
            "The system reported: The shell refused the file. The new file was left on disk: "
            + "note-20261126-120000-meeting-notes.docx: " + ManagedFileStore.FileInUse + " Your data is unchanged.",
            notice.Detail);
    }

    // ITEM-14 idempotency edge: two New document actions in the same second with the same caption create two distinct files
    // (the second with -2) and two LINKs; both are opened and both are in the created-files set.
    [TestMethod, TestCategory("Unit")]
    public async Task TwoNewDocumentsInTheSameSecond_CreateTwoFiles_AndTwoLinks()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        const string second = @"Files\2026\11\note-20261126-120000-meeting-notes-2.docx";

        await CreateAsync(fixture, page, "Meeting notes");
        await CreateAsync(fixture, page, "Meeting notes");

        Assert.AreEqual(
            LinkList.From([new LinkDraft("Meeting notes", MeetingNotes), new LinkDraft("Meeting notes", second)]),
            page.Draft.Links);
        CollectionAssert.AreEqual(new[] { MeetingNotes, second }, page.CreatedFiles.ToArray());
        CollectionAssert.AreEqual(
            new[] { Path.Combine(fixture.DataPath, MeetingNotes), Path.Combine(fixture.DataPath, second) },
            fixture.Launcher.Started.ToArray());
        Assert.AreEqual(0, page.PageUndoCount);
    }

    // ITEM-14 concurrency edge: when the shell gets the file it is closed (an exclusive open succeeds and it reads as a package),
    // and the draft has not changed yet: the LINK is added only after the launch.
    [TestMethod, TestCategory("Unit")]
    public async Task TheFileIsClosedBeforeTheLaunch_AndTheLinkIsAddedAfterIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        ItemPageViewModel? page = null;
        var launcher = new InspectingLauncher(path =>
        {
            using var exclusive = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            using var package = Package.Open(exclusive, FileMode.Open, FileAccess.Read);
            Assert.IsTrue(package.PartExists(new Uri("/word/document.xml", UriKind.Relative)));
            Assert.AreEqual(0, page!.Draft.Links.Count, "no LINK before the launch");
        });
        var opener = new TargetOpener(launcher, fixture.Associations, fixture.Dialogs, fixture.Notifications, fixture.DataPath);
        page = new ItemPageViewModel(
            fixture.Items.FindById(item.Id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, opener, fixture.FileStore);
        using var owned = page;

        await CreateAsync(fixture, page, "Meeting notes");

        Assert.AreEqual(1, launcher.Calls);
        Assert.IsNull(launcher.Failure, launcher.Failure?.ToString());
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
        Assert.AreEqual(1, page.Draft.Links.Count, "the LINK is added after the launch");
    }

    // D-30, Phase 5 IN-07: a page closed while the note is being created cannot hold the LINK. The new file is removed again, the
    // one notice has the New document failure title, and no LINK is added to the disposed page. (The page is disposed from the
    // launcher, which runs on the worker while the page waits for it.)
    [TestMethod, TestCategory("Unit")]
    public async Task APageClosedWhileTheNoteIsCreated_RemovesTheNewFile_AndAddsNoLink()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        ItemPageViewModel? page = null;
        var launcher = new InspectingLauncher(_ => page!.Dispose());
        var opener = new TargetOpener(launcher, fixture.Associations, fixture.Dialogs, fixture.Notifications, fixture.DataPath);
        page = new ItemPageViewModel(
            fixture.Items.FindById(item.Id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, opener, fixture.FileStore);

        await CreateAsync(fixture, page, "Meeting notes");

        Assert.AreEqual(1, launcher.Calls);
        Assert.AreEqual(0, page.Draft.Links.Count, "no LINK on a closed page");
        Assert.AreEqual(0, page.CreatedFiles.Count);
        Assert.IsFalse(File.Exists(Path.Combine(fixture.DataPath, MeetingNotes)), "the new file is removed again");
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NoticeTitle, notice.Title);
        Assert.AreEqual("The ITEM PAGE was closed before the document was linked. Your data is unchanged.", notice.Detail);
    }

    // D-30, IN-07, T-5-33: a note that cannot be removed from a closed page (something holds it open) is named in the one notice.
    [TestMethod, TestCategory("Unit")]
    public async Task APageClosedWhileTheNoteIsCreated_NamesTheFileThatCannotBeRemoved()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        ItemPageViewModel? page = null;
        FileStream? held = null;
        var launcher = new InspectingLauncher(path =>
        {
            held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            page!.Dispose();
        });
        var opener = new TargetOpener(launcher, fixture.Associations, fixture.Dialogs, fixture.Notifications, fixture.DataPath);
        page = new ItemPageViewModel(
            fixture.Items.FindById(item.Id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, opener, fixture.FileStore);

        try
        {
            await CreateAsync(fixture, page, "Meeting notes");
        }
        finally
        {
            held?.Dispose();
        }

        Assert.AreEqual(0, page.Draft.Links.Count);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NoticeTitle, notice.Title);
        Assert.AreEqual(
            "The ITEM PAGE was closed before the document was linked. The new file was left on disk: "
            + "note-20261126-120000-meeting-notes.docx: " + ManagedFileStore.FileInUse + " Your data is unchanged.",
            notice.Detail);
    }

    // The view: "New document" sits next to "Add link" under the list, and the New document dialog shows only the Caption, with
    // the heading "New document" and the button "Create".
    [TestMethod, TestCategory("Wpf")]
    public void TheButton_IsNextToAddLink_AndTheDialogShowsOnlyTheCaption()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                var add = WpfTestHost.Find<Button>(links, "ItemPage.AddLink");
                var create = WpfTestHost.Find<Button>(links, "ItemPage.NewDocument");
                Assert.AreEqual("New document", System.Windows.Automation.AutomationProperties.GetName(create));
                Assert.AreSame(page.NewDocumentCommand, create.Command);
                var addAt = add.TranslatePoint(new Point(0, 0), view);
                var createAt = create.TranslatePoint(new Point(0, 0), view);
                Assert.AreEqual(addAt.Y, createAt.Y, 0.5, "on the same line");
                Assert.IsTrue(createAt.X > addAt.X, "after \"Add link\"");
            }
            finally
            {
                window.Close();
            }

            var dialogView = new LinkDialogView { DataContext = LinkDialogViewModel.ForNewDocument("Note") };
            var dialogWindow = WpfTestHost.Show(dialogView);
            try
            {
                Assert.AreEqual(Visibility.Collapsed, WpfTestHost.Find<TextBox>(dialogView, "LinkDialog.Target").Visibility);
                Assert.AreEqual(Visibility.Visible, WpfTestHost.Find<TextBox>(dialogView, "LinkDialog.Caption").Visibility);
                Assert.AreEqual("New document", WpfTestHost.Find<TextBlock>(dialogView, "LinkDialog.Heading").Text);
                Assert.AreEqual("Create", WpfTestHost.Find<Button>(dialogView, "LinkDialog.Confirm").Content);
            }
            finally
            {
                dialogWindow.Close();
            }
        });
    }

    // Code review CR-02 (architect's decision): an Edit LINK that changes the target of a LINK to a file created on this page keeps
    // the old file, exactly like "Remove link only". The USER may already have written in the note: Save never deletes it.
    [TestMethod, TestCategory("Unit")]
    public async Task EditingTheTargetOfACreatedNote_KeepsTheNote_AtSave()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        await CreateAsync(fixture, page, "Meeting notes");

        page.EditLinkRowCommand.Execute(page.LinkRows[0]);
        var dialog = NewDocumentDialog(fixture);
        dialog.Target = @"C:\docs\moved-notes.docx";
        dialog.ConfirmCommand.Execute(null);
        Assert.AreEqual(new LinkDraft("Meeting notes", @"C:\docs\moved-notes.docx"), page.Draft.Links.Items[0]);
        Assert.IsFalse(page.HasUnlinkedCreatedFiles, "the old note is kept, not unlinked");

        Assert.IsTrue(page.TrySave());

        Assert.IsTrue(File.Exists(Path.Combine(fixture.DataPath, MeetingNotes)), "the note stays on disk");
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no notice");
        Assert.AreEqual(0, page.CreatedFiles.Count);
    }

    // CR-02: the same rule on a leave without changes. Here the edited LINK becomes exactly the saved one again, so the draft equals
    // the saved ITEM and the page closes at once; the created note, linked by nothing now, is still kept.
    [TestMethod, TestCategory("Unit")]
    public async Task EditingTheTargetOfACreatedNote_KeepsTheNote_OnALeaveWithoutChanges()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today.AddDays(-1));
        seeded.Links = [new Link { Caption = "Docs", Target = @"C:\docs" }];
        var item = fixture.Seed(seeded)[0];
        using var page = fixture.NewItemPage(item.Id);
        await CreateAsync(fixture, page, "Meeting notes");

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        (fixture.Dialogs.Current as ConfirmationDialogViewModel
            ?? throw new AssertFailedException("The confirmation is not open.")).ConfirmCommand.Execute(null);
        page.EditLinkRowCommand.Execute(page.LinkRows[0]);
        var dialog = NewDocumentDialog(fixture);
        dialog.Caption = "Docs";
        dialog.Target = @"C:\docs";
        dialog.ConfirmCommand.Execute(null);
        Assert.IsFalse(page.HasChanges, "back to the saved ITEM");
        Assert.IsFalse(page.HasUnlinkedCreatedFiles);

        await page.CloseCommand.ExecuteAsync(null);

        Assert.IsTrue(File.Exists(Path.Combine(fixture.DataPath, MeetingNotes)), "the note stays on disk");
    }

    // CR-02 boundary: an edit that keeps naming the same file (another caption, another spelling of the path) is no change of
    // target; the created file stays a created file, so a Discard still removes it with the draft.
    [TestMethod, TestCategory("Unit")]
    public async Task EditingOnlyTheCaptionOfACreatedNote_LeavesItACreatedFile_ThatDiscardRemoves()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        await CreateAsync(fixture, page, "Meeting notes");

        page.EditLinkRowCommand.Execute(page.LinkRows[0]);
        var dialog = NewDocumentDialog(fixture);
        dialog.Caption = "Notes";
        dialog.Target = MeetingNotes.Replace('\\', '/').ToUpperInvariant();
        dialog.ConfirmCommand.Execute(null);

        var closing = page.CloseCommand.ExecuteAsync(null);
        (fixture.Dialogs.Current as UnsavedChangesDialogViewModel
            ?? throw new AssertFailedException("The unsaved-changes dialog is not open.")).DiscardCommand.Execute(null);
        await closing;

        Assert.IsFalse(File.Exists(Path.Combine(fixture.DataPath, MeetingNotes)), "Discard removes the created note");
    }

    // A launcher that runs a check on the file it is handed (on the opener's worker) instead of starting anything. A failed
    // assertion is kept for the test to report; any other exception is what the shell would throw.
    private sealed class InspectingLauncher(Action<string> inspect) : ITargetLauncher
    {
        public int Calls { get; private set; }

        public Exception? Failure { get; private set; }

        public void Start(string target)
        {
            Calls++;
            try
            {
                inspect(target);
            }
            catch (AssertFailedException ex)
            {
                Failure = ex;
            }
        }
    }
}
