using System.IO;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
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
        var capture = fixture.Dialogs.ShowAsync(new CaptureItemDialogViewModel());

        var leaving = page.ConfirmLeaveAsync();

        Assert.IsTrue(capture.IsCompleted, "the open dialog was cancelled first");
        Assert.IsNull(await capture, "its Cancel changes nothing");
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
