using System.IO;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Close ITEM PAGE on the page view model: the Save / Discard / Cancel flow of the unsaved-changes dialog (ITEM-20, D-05).
[TestClass]
public sealed class ItemPageCloseTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    // Runs "New document" with the given caption (the fixture's launcher only records the hand-over, nothing is started) and
    // returns the full path of the created .docx.
    private static async Task<string> CreateDocumentAsync(BacklogFixture fixture, ItemPageViewModel page, string caption)
    {
        var run = page.NewDocumentCommand.ExecuteAsync(null);
        var dialog = fixture.Dialogs.Current as LinkDialogViewModel
            ?? throw new AssertFailedException("The New document dialog is not open.");
        dialog.Caption = caption;
        dialog.ConfirmCommand.Execute(null);
        await run;
        return Path.Combine(fixture.DataPath, page.CreatedFiles[^1]);
    }

    // ITEM-20 tracer (D-13, Close ITEM PAGE 2b.3): after "New document", Close then Discard deletes the created .docx, closes the
    // page and writes nothing to the store; nothing is left in the page's created-files set.
    [TestMethod, TestCategory("Unit")]
    public async Task Tracer_NewDocumentThenDiscard_DeletesTheCreatedFile_ClosesAndWritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        var file = await CreateDocumentAsync(fixture, page, "Meeting notes");
        Assert.IsTrue(File.Exists(file), "the note was created");
        var storeBefore = fixture.StoreSnapshot();

        var closing = page.CloseCommand.ExecuteAsync(null);
        Assert.IsNotNull(fixture.UnsavedChangesDialog, "the new LINK is an unsaved change");
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);
        await closing;

        Assert.IsFalse(File.Exists(file), "Discard deletes the document created since the last save");
        Assert.AreEqual(1, closes, "the page closes");
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "Discard writes nothing");
        Assert.AreEqual(0, fixture.Items.FindById(item.Id)!.Links.Count, "no LINK was stored");
        Assert.AreEqual(0, page.CreatedFiles.Count, "the created-files set is empty");
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "a deleted file needs no notice");
    }

    // Close ITEM PAGE 2b.3a: a created file held open (as Word does) cannot be deleted. The page closes anyway, and once it has
    // closed one notice names the file with its cause and says the changes were discarded.
    [TestMethod, TestCategory("Unit")]
    public async Task Discard_ACreatedFileHeldOpen_IsLeftOnDisk_ThePageCloses_AndTheNoticeNamesIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var noticesAtClose = -1;
        fixture.Navigator.ItemCloseRequested += (_, _) => noticesAtClose = fixture.Notifications.Items.Count;
        using var page = fixture.NewItemPage(item.Id);
        var file = await CreateDocumentAsync(fixture, page, "Meeting notes");
        var storeBefore = fixture.StoreSnapshot();

        using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var closing = page.CloseCommand.ExecuteAsync(null);
            fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);
            await closing;
        }

        Assert.AreEqual(0, noticesAtClose, "the page closes first; the notice lands on the page the USER returns to");
        Assert.IsTrue(File.Exists(file), "the file held open is left on disk");
        Assert.AreEqual(1, fixture.Notifications.Items.Count, "one notice names the files left on disk");
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("A file was left on disk", notice.Title);
        Assert.AreEqual(
            Path.GetFileName(file) + ": " + ManagedFileStore.FileInUse + " Your changes were discarded.", notice.Detail);
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "Discard writes nothing");
        Assert.AreEqual(0, page.CreatedFiles.Count, "the set is emptied either way");
    }

    // Two leftovers: one notice, the plural title, one "<name>: <cause>" per file in creation order.
    [TestMethod, TestCategory("Unit")]
    public async Task Discard_TwoCreatedFilesHeldOpen_AreNamedInOneNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var first = await CreateDocumentAsync(fixture, page, "Meeting notes");
        var second = await CreateDocumentAsync(fixture, page, "Agenda");

        using (new FileStream(first, FileMode.Open, FileAccess.Read, FileShare.None))
        using (new FileStream(second, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var closing = page.CloseCommand.ExecuteAsync(null);
            fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);
            await closing;
        }

        Assert.AreEqual(1, fixture.Notifications.Items.Count, "one notice names the files left on disk");
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("Files were left on disk", notice.Title);
        Assert.AreEqual(
            Path.GetFileName(first) + ": " + ManagedFileStore.FileInUse + " "
            + Path.GetFileName(second) + ": " + ManagedFileStore.FileInUse + " Your changes were discarded.",
            notice.Detail);
    }

    // Idempotency edge: a created file the USER already deleted by hand is ignored on Discard, without a notice.
    [TestMethod, TestCategory("Unit")]
    public async Task Discard_ACreatedFileAlreadyGone_ProducesNoNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        var file = await CreateDocumentAsync(fixture, page, "Meeting notes");
        File.Delete(file);

        var closing = page.CloseCommand.ExecuteAsync(null);
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);
        await closing;

        Assert.AreEqual(1, closes);
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "a file that is gone is no problem");
    }

    // Adjacency edge (D-13): a document saved with the ITEM is no longer "created since the last save". A later change, then
    // Discard, keeps it.
    [TestMethod, TestCategory("Unit")]
    public async Task Discard_AfterASuccessfulSave_KeepsTheSavedDocument()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var saved = await CreateDocumentAsync(fixture, page, "Meeting notes");
        Assert.IsTrue(page.TrySave());
        var unsaved = await CreateDocumentAsync(fixture, page, "Agenda");
        page.Title = "Pay the rent";

        var closing = page.CloseCommand.ExecuteAsync(null);
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);
        await closing;

        Assert.IsTrue(File.Exists(saved), "the document a saved LINK references is kept");
        Assert.IsFalse(File.Exists(unsaved), "only the document created after the Save is deleted");
        Assert.AreEqual(1, fixture.Items.FindById(item.Id)!.Links.Count);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // Empty edge: Discard with nothing created deletes nothing (not even a managed file a saved LINK references); a page without
    // changes closes at once and deletes nothing.
    [TestMethod, TestCategory("Unit")]
    public async Task Discard_WithNoCreatedFile_AndCloseWithoutChanges_DeleteNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using (var creating = fixture.NewItemPage(item.Id))
        {
            await CreateDocumentAsync(fixture, creating, "Meeting notes");
            Assert.IsTrue(creating.TrySave());
        }

        var file = Path.Combine(fixture.DataPath, fixture.Items.FindById(item.Id)!.Links[0].Target);
        Assert.IsTrue(File.Exists(file));

        using (var unchanged = fixture.NewItemPage(item.Id))
        {
            await unchanged.CloseCommand.ExecuteAsync(null);
            Assert.IsFalse(fixture.Dialogs.IsOpen, "no dialog without unsaved changes");
        }

        using (var changed = fixture.NewItemPage(item.Id))
        {
            changed.Title = "Pay the rent";
            var closing = changed.CloseCommand.ExecuteAsync(null);
            fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);
            await closing;
        }

        Assert.AreEqual(2, closes);
        Assert.IsTrue(File.Exists(file), "nothing was created on these pages, so nothing is deleted");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // Cancel in the unsaved-changes dialog keeps the created file, the draft and the created-files set.
    [TestMethod, TestCategory("Unit")]
    public async Task Cancel_KeepsTheCreatedFile_AndTheDraft()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var file = await CreateDocumentAsync(fixture, page, "Meeting notes");
        var draft = page.Draft;
        var created = page.CreatedFiles.ToArray();

        var closing = page.CloseCommand.ExecuteAsync(null);
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Cancel);
        await closing;

        Assert.IsTrue(File.Exists(file), "Cancel deletes nothing");
        Assert.AreEqual(draft, page.Draft);
        CollectionAssert.AreEqual(created, page.CreatedFiles.ToArray());
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // Concurrency edge (D-08): closing the application window runs ConfirmLeaveAsync, the same Discard path as the page Close, so
    // the created file is deleted the same way.
    [TestMethod, TestCategory("Unit")]
    public async Task TheWindowClosePath_Discard_DeletesTheCreatedFile()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var file = await CreateDocumentAsync(fixture, page, "Meeting notes");

        var leaving = page.ConfirmLeaveAsync();
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);

        Assert.IsTrue(await leaving, "the window may close");
        Assert.IsFalse(File.Exists(file), "the created file is deleted");
        Assert.AreEqual(0, page.CreatedFiles.Count);
    }

    // D-24: the created-files set is page state, not part of the draft snapshot. Undo never deletes a file and keeps the set.
    [TestMethod, TestCategory("Unit")]
    public async Task Undo_NeverDeletesACreatedFile()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        var file = await CreateDocumentAsync(fixture, page, "Meeting notes");
        page.BeginTextEdit(ItemTextField.Title);
        page.Title = "Pay the rent";
        page.EndTextEdit();

        page.History.UndoCommand.Execute(null);

        Assert.AreEqual("Pay rent", page.Title);
        Assert.IsTrue(File.Exists(file), "Undo deletes no file");
        Assert.AreEqual(1, page.CreatedFiles.Count, "the set is untouched by Undo");
    }

    // D-24: files staged for deletion ("Delete file and remove link") are dropped with the discarded draft and stay on disk.
    [TestMethod, TestCategory("Unit")]
    public void Discard_DropsTheStagedDeletions_AndTheirFilesStayOnDisk()
    {
        const string MailFile = @"Files\2026\11\a.eml";
        using var fixture = BacklogFixture.Create(Today);
        var seeded = Item.Create("Pay rent", "", Today.AddDays(-1));
        seeded.Links = [new Link { Caption = "Mail", Target = MailFile }];
        var item = fixture.Seed(seeded)[0];
        var file = Path.Combine(fixture.DataPath, MailFile);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "managed");
        using var page = fixture.NewItemPage(item.Id);
        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        var remove = fixture.Dialogs.Current as RemoveLinkDialogViewModel
            ?? throw new AssertFailedException("The three-choice dialog is not open.");
        remove.DeleteFileCommand.Execute(null);

        page.CloseCommand.Execute(null);
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);

        Assert.IsTrue(File.Exists(file), "a staged deletion is dropped with the draft");
        Assert.AreEqual(1, fixture.Items.FindById(item.Id)!.Links.Count, "the stored LINK is untouched");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // A launcher whose launch the test finishes: Start reports that it was entered, then waits for Release (never longer than
    // 30 s, so a failing test cannot hang a worker). Nothing is ever started.
    private sealed class GatedLauncher : ITargetLauncher
    {
        private readonly TaskCompletionSource<string> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Exception? ThrowOnStart { get; set; }

        // Completes with the full path handed over, once the launch is in flight.
        public Task<string> Entered => _entered.Task;

        public void Release() => _release.TrySetResult();

        public void Start(string target)
        {
            _entered.TrySetResult(target);
            _release.Task.Wait(TimeSpan.FromSeconds(30));
            if (ThrowOnStart is { } failure)
            {
                throw failure;
            }
        }
    }

    // A page over the ITEM whose opener hands every launch to the given launcher.
    private static ItemPageViewModel NewItemPage(BacklogFixture fixture, Guid id, ITargetLauncher launcher) =>
        new(fixture.Items.FindById(id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, new TargetOpener(launcher, fixture.Associations, fixture.Dialogs, fixture.Notifications, fixture.DataPath),
            fixture.FileStore);

    // Starts "New document" with the given caption and returns the full path of the note once its launch is in flight.
    private static async Task<(Task Run, string File)> StartDocumentAsync(
        BacklogFixture fixture, ItemPageViewModel page, GatedLauncher launcher, string caption)
    {
        var run = page.NewDocumentCommand.ExecuteAsync(null);
        var dialog = fixture.Dialogs.Current as LinkDialogViewModel
            ?? throw new AssertFailedException("The New document dialog is not open.");
        dialog.Caption = caption;
        dialog.ConfirmCommand.Execute(null);
        var file = await launcher.Entered.WaitAsync(TimeSpan.FromSeconds(10));
        return (run, file);
    }

    private static void WaitForTheUnsavedChangesDialog(BacklogFixture fixture) =>
        Assert.IsTrue(
            SpinWait.SpinUntil(() => fixture.UnsavedChangesDialog is not null, TimeSpan.FromSeconds(10)),
            "the unsaved-changes dialog opens once the document is linked");

    // Orchestrator decision (resolves the open concern of 05-12): Close while "New document" is still opening the note waits for
    // it. The note is then linked and in the created-files set, so the unsaved-changes dialog asks, and Discard deletes it: no
    // file created by the page escapes the Save / Discard decision.
    [TestMethod, TestCategory("Unit")]
    public async Task CloseWhileANewDocumentIsOpening_WaitsForIt_ThenDiscardDeletesIt()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        var launcher = new GatedLauncher();
        using var page = NewItemPage(fixture, item.Id, launcher);
        try
        {
            var (run, file) = await StartDocumentAsync(fixture, page, launcher, "Meeting notes");
            Assert.IsTrue(File.Exists(file), "the note exists while its launch is in flight");
            Assert.IsFalse(page.HasChanges, "nothing is linked yet");

            var closing = page.CloseCommand.ExecuteAsync(null);

            Assert.AreEqual(0, closes, "the page does not close while the document is being created");
            Assert.IsFalse(closing.IsCompleted);
            Assert.IsFalse(fixture.Dialogs.IsOpen, "no dialog yet: the change is not there yet");

            launcher.Release();
            await run;
            WaitForTheUnsavedChangesDialog(fixture);
            Assert.AreEqual(0, closes);
            fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);
            await closing;

            Assert.AreEqual(1, closes);
            Assert.IsFalse(File.Exists(file), "Discard deletes the note that was being opened");
            Assert.AreEqual(0, page.CreatedFiles.Count);
            Assert.AreEqual(0, fixture.Items.FindById(item.Id)!.Links.Count, "no LINK was stored");
        }
        finally
        {
            launcher.Release();
        }
    }

    // The window close (MainWindow) asks HasPendingOperations as well as HasChanges, and goes through the same ConfirmLeaveAsync:
    // it waits for the document, then the unsaved-changes dialog asks, and Discard deletes the note.
    [TestMethod, TestCategory("Unit")]
    public async Task TheWindowClosePath_WhileANewDocumentIsOpening_WaitsForIt_ThenAsks()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var launcher = new GatedLauncher();
        using var page = NewItemPage(fixture, item.Id, launcher);
        try
        {
            Assert.IsFalse(page.HasPendingOperations);
            var (run, file) = await StartDocumentAsync(fixture, page, launcher, "Meeting notes");
            Assert.IsTrue(page.HasPendingOperations, "the window close must not let the page go now");

            var leaving = page.ConfirmLeaveAsync();
            Assert.IsFalse(leaving.IsCompleted, "the leave waits for the document");

            launcher.Release();
            await run;
            WaitForTheUnsavedChangesDialog(fixture);
            Assert.IsFalse(page.HasPendingOperations);
            fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);

            Assert.IsTrue(await leaving);
            Assert.IsFalse(File.Exists(file));
        }
        finally
        {
            launcher.Release();
        }
    }

    // When the awaited launch fails (Create FILE and add LINK 6a), "New document" has already removed the note and added nothing:
    // after the wait there is nothing to lose, the page closes without a dialog and only the 6a notice is shown.
    [TestMethod, TestCategory("Unit")]
    public async Task CloseWhileANewDocumentFailsToOpen_ClosesWithoutADialog_AndLeavesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        var launcher = new GatedLauncher { ThrowOnStart = new InvalidOperationException("The launch failed.") };
        using var page = NewItemPage(fixture, item.Id, launcher);
        try
        {
            var (run, file) = await StartDocumentAsync(fixture, page, launcher, "Meeting notes");
            var closing = page.CloseCommand.ExecuteAsync(null);
            Assert.AreEqual(0, closes, "the page waits for the document");

            launcher.Release();
            await run;
            await closing.WaitAsync(TimeSpan.FromSeconds(10));

            Assert.AreEqual(1, closes);
            Assert.IsFalse(fixture.Dialogs.IsOpen, "nothing to lose: no dialog");
            Assert.IsFalse(File.Exists(file), "the failed note was removed by New document");
            Assert.AreEqual("The document could not be created", fixture.Notifications.Items.Single().Title);
        }
        finally
        {
            launcher.Release();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Discard_ClosesAndWritesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";
        var storeBefore = fixture.StoreSnapshot();
        var undoBefore = fixture.History.UndoCount;
        fixture.Time.SetDate(Today.AddDays(2));

        page.CloseCommand.Execute(null);

        Assert.IsNotNull(fixture.UnsavedChangesDialog, "the unsaved-changes dialog is open");
        Assert.IsTrue(fixture.UnsavedChangesDialog.IsSaveAvailable);
        Assert.AreEqual(0, closes, "nothing closes before the USER decides");

        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);

        Assert.AreEqual(1, closes);
        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "Discard writes nothing");
        Assert.AreEqual("Pay rent", fixture.Items.FindById(item.Id)!.Title);
        Assert.AreEqual(Today, fixture.Items.FindById(item.Id)!.LastModifiedDate);
        Assert.AreEqual(undoBefore, fixture.History.UndoCount, "the session history is untouched");
    }

    [TestMethod, TestCategory("Unit")]
    public void NoChanges_ClosesAtOnce_WithoutADialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);

        page.CloseCommand.Execute(null);

        Assert.AreEqual(1, closes);
        Assert.IsFalse(fixture.Dialogs.IsOpen, "no dialog without unsaved changes");
    }

    [TestMethod, TestCategory("Unit")]
    public void EditsTypedBackToThePersistedValues_CloseAtOnce()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay rents";
        page.Title = "Pay rent";

        page.CloseCommand.Execute(null);

        Assert.AreEqual(1, closes);
        Assert.IsFalse(fixture.Dialogs.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_SavesThenCloses()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "Pay rent");
        fixture.Service.ToggleStatus(seeded[0].Id);
        Assert.AreEqual(1, fixture.History.UndoCount);
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(seeded[1].Id);
        page.Title = "Pay the rent";
        page.Description = "By the 5th";

        page.CloseCommand.Execute(null);
        Assert.AreEqual(0, closes, "nothing closes before the USER decides");
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Save);

        var stored = fixture.Items.FindById(seeded[1].Id)!;
        Assert.AreEqual("Pay the rent", stored.Title);
        Assert.AreEqual("By the 5th", stored.Description);
        Assert.AreEqual(1, closes);
        Assert.AreEqual(0, fixture.History.UndoCount, "Save empties the session history");
        Assert.IsFalse(page.HasChanges);
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "a successful Save shows no notice");
    }

    [TestMethod, TestCategory("Unit")]
    public void Cancel_StaysWithTheDraft()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";
        var draft = page.Draft;
        var storeBefore = fixture.StoreSnapshot();

        page.CloseCommand.Execute(null);
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Cancel);

        Assert.AreEqual(0, closes);
        Assert.AreEqual(draft, page.Draft, "the draft is unchanged");
        Assert.IsTrue(page.HasChanges);
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "Cancel writes nothing");
        Assert.IsFalse(fixture.Dialogs.IsOpen);

        // Esc in the dialog is the dialog's own CancelCommand (EditItem.Close:Cancel); a dismissal changes nothing either.
        page.CloseCommand.Execute(null);
        fixture.UnsavedChangesDialog!.CancelCommand.Execute(null);

        Assert.AreEqual(0, closes);
        Assert.AreEqual(draft, page.Draft);
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
    }

    [TestMethod, TestCategory("Unit")]
    public void BlankTitle_DialogHasSaveDisabled_DiscardAndCancelWork()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "  ";
        var storeBefore = fixture.StoreSnapshot();

        page.CloseCommand.Execute(null);

        var dialog = fixture.UnsavedChangesDialog!;
        Assert.IsFalse(dialog.IsSaveAvailable);
        Assert.IsFalse(dialog.SaveCommand.CanExecute(null));
        Assert.IsTrue(dialog.IsTitleRequiredVisible);
        Assert.AreEqual("A title is required to save.", dialog.TitleRequiredMessage);

        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Cancel);
        Assert.AreEqual(0, closes, "Cancel keeps the page open");
        Assert.AreEqual("  ", page.Title, "the blank draft is kept");

        page.CloseCommand.Execute(null);
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);

        Assert.AreEqual(1, closes, "Discard closes");
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot());
        Assert.AreEqual("Pay rent", fixture.Items.FindById(item.Id)!.Title);
    }

    [TestMethod, TestCategory("Unit")]
    public void FailedSaveFromTheDialog_StaysOpen_KeepsTheDraft_AndShowsOneNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";
        Assert.IsTrue(fixture.Items.Delete(item.Id), "the ITEM is removed behind the service");

        page.CloseCommand.Execute(null);
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Save);

        Assert.AreEqual(0, closes, "a failed Save keeps the page open");
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The ITEM could not be saved", notice.Title);
        StringAssert.EndsWith(notice.Detail, "Your data is unchanged.");
        Assert.AreEqual("Pay the rent", page.Title, "the draft is kept");
        Assert.IsTrue(page.HasChanges);
        Assert.IsFalse(fixture.Dialogs.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void CloseAgainWhileTheDialogIsOpen_OpensNoSecondDialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";

        page.CloseCommand.Execute(null);
        var first = fixture.Dialogs.Current;
        page.CloseCommand.Execute(null);

        Assert.AreSame(first, fixture.Dialogs.Current, "the same dialog is still the open one");
        Assert.AreEqual(0, closes);

        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Cancel);
        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.AreEqual(0, closes);
    }

    [TestMethod, TestCategory("Unit")]
    public async Task ConfirmLeave_WithAnotherDialogOpen_CancelsItFirst()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";
        var capture = fixture.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Stand-in"));

        var leaving = page.ConfirmLeaveAsync();

        Assert.IsTrue(capture.IsCompleted, "the open dialog was cancelled first");
        Assert.AreEqual(ArchiveDeleteChoice.Cancel, await capture, "its Cancel changes nothing");
        Assert.IsNotNull(fixture.UnsavedChangesDialog, "then the unsaved-changes dialog asks");
        Assert.IsFalse(leaving.IsCompleted);

        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Cancel);
        Assert.IsFalse(await leaving);
        Assert.AreEqual("Pay rent", fixture.Items.FindById(item.Id)!.Title);
    }

    [TestMethod, TestCategory("Unit")]
    public async Task ConfirmLeave_WhileTheUnsavedDialogIsOpen_ReturnsFalseAtOnce()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";
        var first = page.ConfirmLeaveAsync();
        var dialog = fixture.UnsavedChangesDialog;
        Assert.IsNotNull(dialog);

        var second = page.ConfirmLeaveAsync();

        Assert.IsTrue(second.IsCompleted, "answered at once");
        Assert.IsFalse(await second);
        Assert.AreSame(dialog, fixture.UnsavedChangesDialog, "the one dialog is untouched");

        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);
        Assert.IsTrue(await first, "the first request still gets the USER's answer");
    }

    [TestMethod, TestCategory("Unit")]
    public void NoChoiceChangesTheOrdering()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed("one", "two", "three");
        var orderingBefore = StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder);

        foreach (var choice in new[] { UnsavedChangesChoice.Discard, UnsavedChangesChoice.Save, UnsavedChangesChoice.Cancel })
        {
            using var page = fixture.NewItemPage(seeded[1].Id);
            page.Title = "second " + choice;

            page.CloseCommand.Execute(null);
            fixture.AnswerUnsavedChanges(choice);

            Assert.AreEqual(
                orderingBefore,
                StoreHelpers.Snapshot(fixture.Database, StoreCollections.BacklogOrder),
                $"{choice} leaves the BACKLOG ordering as it was");
        }
    }
}
