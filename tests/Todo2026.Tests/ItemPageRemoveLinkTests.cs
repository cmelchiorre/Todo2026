using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Remove LINK from ITEM (ITEM-16, D-05, D-08): the circular small "x" of a LINK row asks "Remove link?" (Cancel, "Remove link");
// "Remove link" takes exactly that entry out of the draft as one page step, Save stores the shorter list. Removal is by the row's
// position, never by value, because identical LINKs are allowed (ITEM-11). Plan 05-17 puts the three-choice dialog of a managed
// file in front of the same command.
[TestClass]
public sealed class ItemPageRemoveLinkTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] JustDocs = ["Docs"];
    private static readonly string[] DocsSiteMail = ["Docs", "Site", "Mail"];
    private static readonly string[] DocsSite = ["Docs", "Site"];
    private static readonly string[] SiteDocs = ["Site", "Docs"];
    private static readonly string[] DocsMail = ["Docs", "Mail"];

    private static readonly (string, string)[] TwinDocs =
        [("Docs", @"C:\docs"), ("Site", "https://example.com"), ("Docs", @"C:\docs")];

    private static readonly (string, string)[] ThreeLinks =
        [("Docs", @"C:\docs"), ("Site", "https://example.com"), ("Mail", "mailto:a@example.com")];

    // An ITEM stored with the given LINKs, and a page over it.
    private static (BacklogFixture Fixture, ItemPageViewModel Page, Guid Id) OpenWithLinks(params (string Caption, string Target)[] links)
    {
        var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Links = [.. links.Select(l => new Link { Caption = l.Caption, Target = l.Target })];
        var id = fixture.Seed(item)[0].Id;
        return (fixture, fixture.NewItemPage(id), id);
    }

    private static ConfirmationDialogViewModel Confirmation(BacklogFixture fixture) =>
        fixture.Dialogs.Current as ConfirmationDialogViewModel ?? throw new AssertFailedException("The confirmation is not open.");

    private static string[] Captions(ItemPageViewModel page) => [.. page.LinkRows.Select(row => row.Caption)];

    // ITEM-16 tracer: the "x" of the row of a web address or an absolute path asks "Remove link?" naming the caption, with Cancel
    // and "Remove link"; "Remove link" removes exactly that LINK as the step "Remove LINK 'Site'", and Save stores the shorter list
    // for the next page over the ITEM.
    [TestMethod, TestCategory("Unit")]
    [DataRow("https://example.com")]
    [DataRow(@"C:\docs\site.txt")]
    public void Tracer_RemovingALink_AsksOnce_RemovesThatRowAsOneStep_AndSaveStoresTheShorterList(string target)
    {
        var (fixture, page, id) = OpenWithLinks(("Docs", @"C:\docs"), ("Site", target));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);

        var dialog = Confirmation(fixture);
        Assert.AreEqual("Remove link?", dialog.Heading);
        Assert.AreEqual("The link 'Site' will be removed from this ITEM.", dialog.Message);
        Assert.AreEqual("Remove link", dialog.ConfirmLabel);
        Assert.AreEqual(2, page.Draft.Links.Count, "nothing changes before the answer");

        dialog.ConfirmCommand.Execute(null);

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(LinkList.From([new LinkDraft("Docs", @"C:\docs")]), page.Draft.Links);
        CollectionAssert.AreEqual(JustDocs, Captions(page));
        Assert.AreEqual(1, page.PageUndoCount, "one page step");
        Assert.AreEqual("Undo: Remove LINK 'Site'", page.History.UndoToolTip);
        Assert.IsTrue(page.HasChanges);

        Assert.IsTrue(page.TrySave());
        var stored = fixture.Items.FindById(id)!;
        Assert.AreEqual(1, stored.Links.Count);
        Assert.AreEqual("Docs", stored.Links[0].Caption);
        using var reopened = fixture.NewItemPage(id);
        CollectionAssert.AreEqual(JustDocs, Captions(reopened));
    }

    // ITEM-16 4a: Cancel (and Esc, which the confirmation binds to Cancel) changes nothing and records nothing.
    [TestMethod, TestCategory("Unit")]
    public void CancellingTheConfirmation_ChangesNothing_AndRecordsNothing()
    {
        var (fixture, page, _) = OpenWithLinks(("Docs", @"C:\docs"), ("Site", "https://example.com"));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        Confirmation(fixture).CancelCommand.Execute(null);

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(2, page.Draft.Links.Count);
        Assert.AreEqual(2, page.LinkRows.Count);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.HasChanges);
    }

    // A page Undo takes the removed LINK back at its old place.
    [TestMethod, TestCategory("Unit")]
    public void UndoAfterARemoval_PutsTheLinkBackAtItsPlace()
    {
        var (fixture, page, _) = OpenWithLinks(("Docs", @"C:\docs"), ("Site", "https://example.com"), ("Mail", "mailto:a@example.com"));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        Confirmation(fixture).ConfirmCommand.Execute(null);
        page.History.UndoCommand.Execute(null);

        CollectionAssert.AreEqual(DocsSiteMail, Captions(page));
        Assert.IsFalse(page.HasChanges);
    }

    // ----- A managed file (Remove LINK from ITEM 2a; D-24): three choices, the deletion staged in the draft -----

    private const string MailFile = @"Files\2026\11\a.eml";
    private static readonly string[] JustMailFile = [MailFile];
    private static readonly string[] DocsAndMail = ["Docs", "Mail"];
    private static readonly string[] JustCopy = ["Copy"];

    private static RemoveLinkDialogViewModel RemoveLinkDialog(BacklogFixture fixture) =>
        fixture.Dialogs.Current as RemoveLinkDialogViewModel ?? throw new AssertFailedException("The three-choice dialog is not open.");

    private static string WriteManagedFile(BacklogFixture fixture, string relative)
    {
        var file = Path.Combine(fixture.DataPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "managed");
        return file;
    }

    // ITEM-16 tracer (2a, 2a.2a): the "x" of a LINK to a managed file asks with three choices, naming the caption and the file;
    // "Delete file and remove link" removes the LINK and stages its file in ONE step "Remove LINK 'Mail'". Nothing touches the disk
    // before Save (plan 05-09 deletes after the commit).
    [TestMethod, TestCategory("Unit")]
    public void Tracer_DeleteFileAndRemoveLink_RemovesTheLinkAndStagesTheFileInOneStep_AndTheFileStays()
    {
        var (fixture, page, _) = OpenWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);

        var dialog = RemoveLinkDialog(fixture);
        Assert.AreEqual("Remove link?", dialog.Heading);
        Assert.AreEqual("'Mail' points to a file the app manages: a.eml.", dialog.Message);
        Assert.AreEqual("Mail", dialog.Caption);
        Assert.AreEqual("a.eml", dialog.FileName);
        Assert.AreEqual(2, page.Draft.Links.Count, "nothing changes before the answer");

        dialog.DeleteFileCommand.Execute(null);

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(LinkList.From([new LinkDraft("Docs", @"C:\docs")]), page.Draft.Links);
        CollectionAssert.AreEqual(JustMailFile, page.Draft.StagedDeletions.Keys.ToArray());
        Assert.AreEqual(1, page.PageUndoCount, "one page step for the removal and the staging");
        Assert.AreEqual("Undo: Remove LINK 'Mail'", page.History.UndoToolTip);
        Assert.IsTrue(page.HasChanges);
        Assert.IsTrue(File.Exists(file), "the file is untouched until Save");
    }

    // Undo Last Change ("including the staging of a LINK removal"): a page Undo brings the LINK back and unstages its file; Redo
    // stages it again.
    [TestMethod, TestCategory("Unit")]
    public void UndoOfADeleteFileRemoval_BringsTheLinkBackAndUnstagesTheFile_AndRedoStagesItAgain()
    {
        var (fixture, page, _) = OpenWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        RemoveLinkDialog(fixture).DeleteFileCommand.Execute(null);

        page.History.UndoCommand.Execute(null);
        CollectionAssert.AreEqual(DocsAndMail, Captions(page));
        Assert.AreSame(StagedDeletions.Empty, page.Draft.StagedDeletions, "the file is no longer staged");
        Assert.IsFalse(page.HasChanges);

        page.History.RedoCommand.Execute(null);
        CollectionAssert.AreEqual(JustDocs, Captions(page));
        CollectionAssert.AreEqual(JustMailFile, page.Draft.StagedDeletions.Keys.ToArray(), "Redo stages it again");
    }

    // 2a.2b: "Remove link only" removes the LINK as the same step and stages nothing.
    [TestMethod, TestCategory("Unit")]
    public void RemoveLinkOnly_RemovesTheLink_AndStagesNothing()
    {
        var (fixture, page, _) = OpenWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        RemoveLinkDialog(fixture).RemoveOnlyCommand.Execute(null);

        Assert.IsNull(fixture.Dialogs.Current);
        CollectionAssert.AreEqual(JustDocs, Captions(page));
        Assert.AreSame(StagedDeletions.Empty, page.Draft.StagedDeletions);
        Assert.AreEqual("Undo: Remove LINK 'Mail'", page.History.UndoToolTip);
        Assert.IsTrue(page.TrySave());
        Assert.IsTrue(File.Exists(file), "the file stays on disk");
    }

    // 2a, Cancel (and Esc, every dismissal): nothing changes and nothing is recorded.
    [TestMethod, TestCategory("Unit")]
    public void CancellingTheThreeChoiceDialog_ChangesNothing_AndRecordsNothing()
    {
        var (fixture, page, _) = OpenWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        RemoveLinkDialog(fixture).CancelCommand.Execute(null);

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(2, page.Draft.Links.Count);
        Assert.AreSame(StagedDeletions.Empty, page.Draft.StagedDeletions);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.IsFalse(page.HasChanges);
    }

    // Adjacency edge (T-5-23): while another LINK of the draft still references the same managed file (any spelling: case,
    // separators, dot segments), the file is in use: the two-choice confirmation of an ordinary LINK is shown and nothing is staged.
    [TestMethod, TestCategory("Unit")]
    [DataRow(MailFile, DisplayName = "the same text")]
    [DataRow(@"files\2026\11\A.EML", DisplayName = "another case")]
    [DataRow("Files/2026/11/a.eml", DisplayName = "forward slashes")]
    [DataRow(@"Files\2026\.\11\a.eml", DisplayName = "a dot segment")]
    public void AManagedFileThatAnotherLinkStillUses_GetsTheTwoChoiceConfirmation_AndNothingIsStaged(string otherSpelling)
    {
        var (fixture, page, _) = OpenWithLinks(("Mail", MailFile), ("Copy", otherSpelling));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        var dialog = Confirmation(fixture);
        Assert.AreEqual("The link 'Mail' will be removed from this ITEM.", dialog.Message);
        dialog.ConfirmCommand.Execute(null);

        CollectionAssert.AreEqual(JustCopy, Captions(page));
        Assert.AreSame(StagedDeletions.Empty, page.Draft.StagedDeletions, "the file is still in use");
        Assert.AreEqual("Undo: Remove LINK 'Mail'", page.History.UndoToolTip);

        // The last LINK to the file asks with three choices again.
        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        Assert.IsInstanceOfType<RemoveLinkDialogViewModel>(fixture.Dialogs.Current);
        fixture.Dialogs.Current!.CancelCommand.Execute(null);
    }

    // Code review IN-05: a LINK to a folder under Files\ (Files\2026) is not a managed file: its removal asks the ordinary two-choice
    // confirmation and stages nothing, so no Save reports a folder as deleted.
    [TestMethod, TestCategory("Unit")]
    public void AFolderTarget_GetsTheTwoChoiceConfirmation_AndNothingIsStaged()
    {
        var (fixture, page, _) = OpenWithLinks(("Year", @"Files\2026"));
        using var f = fixture;
        using var p = page;
        WriteManagedFile(fixture, MailFile);

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        var dialog = Confirmation(fixture);
        Assert.AreEqual("The link 'Year' will be removed from this ITEM.", dialog.Message);
        dialog.ConfirmCommand.Execute(null);

        Assert.AreEqual(0, page.LinkRows.Count);
        Assert.AreSame(StagedDeletions.Empty, page.Draft.StagedDeletions);
    }

    // A managed file of another name is not "in use": the three-choice dialog shows.
    [TestMethod, TestCategory("Unit")]
    public void AnotherManagedFile_DoesNotCountAsInUse()
    {
        var (fixture, page, _) = OpenWithLinks(("Mail", MailFile), ("Note", @"Files\2026\11\note-1.docx"));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);

        Assert.IsInstanceOfType<RemoveLinkDialogViewModel>(fixture.Dialogs.Current);
        fixture.Dialogs.Current!.CancelCommand.Execute(null);
    }

    // Removes the managed LINK at row 0 with "Delete file and remove link", then adds a LINK with the same caption and target back
    // through "Add link" (the link dialog), so the LINKs equal the stored ones and only the staging differs.
    private static void StageThenAddTheSameLinkBack(BacklogFixture fixture, ItemPageViewModel page)
    {
        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        RemoveLinkDialog(fixture).DeleteFileCommand.Execute(null);

        page.AddLinkCommand.Execute(null);
        var add = fixture.Dialogs.Current as LinkDialogViewModel ?? throw new AssertFailedException("The link dialog is not open.");
        add.Caption = "Mail";
        add.Target = MailFile;
        add.ConfirmCommand.Execute(null);
        Assert.IsNull(fixture.Dialogs.Current);
    }

    // Idempotency edge: staging the same file twice (remove, add the LINK back, remove again) keeps one key.
    [TestMethod, TestCategory("Unit")]
    public void StagingTheSameFileTwice_KeepsOneKey()
    {
        var (fixture, page, _) = OpenWithLinks(("Mail", MailFile));
        using var f = fixture;
        using var p = page;

        StageThenAddTheSameLinkBack(fixture, page);
        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        RemoveLinkDialog(fixture).DeleteFileCommand.Execute(null);

        CollectionAssert.AreEqual(JustMailFile, page.Draft.StagedDeletions.Keys.ToArray());
        Assert.AreEqual(0, page.LinkRows.Count);
        Assert.AreEqual(3, page.PageUndoCount);
    }

    // D-13, Close ITEM PAGE 2 and Pitfall 10: a draft whose only difference is a staged deletion has unsaved changes (Save is on),
    // and Save writes no record for it (LastModifiedDate kept). Afterwards the page has no unsaved change.
    [TestMethod, TestCategory("Unit")]
    public void ADraftThatDiffersOnlyByAStagedDeletion_HasChanges_AndSaveWritesNoRecord()
    {
        var (fixture, page, id) = OpenWithLinks(("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var storeBefore = fixture.StoreSnapshot();
        var modifiedBefore = fixture.Items.FindById(id)!.LastModifiedDate;
        fixture.Time.SetDate(Today.AddDays(3));

        StageThenAddTheSameLinkBack(fixture, page);

        Assert.AreEqual(ItemDraft.From(fixture.Items.FindById(id)!).Links, page.Draft.Links, "the LINKs are the stored ones");
        Assert.AreEqual(1, page.Draft.StagedDeletions.Keys.Count);
        Assert.IsTrue(page.HasChanges, "the staging is an unsaved change");
        Assert.IsTrue(page.SaveCommand.CanExecute(null));

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "no record is written");
        Assert.AreEqual(modifiedBefore, fixture.Items.FindById(id)!.LastModifiedDate, "LastModifiedDate is kept");
        Assert.IsFalse(page.HasChanges);
    }

    // Close ITEM PAGE 2b.3: Discard after "Delete file and remove link" drops the staging; the file stays on disk and nothing is
    // written.
    [TestMethod, TestCategory("Unit")]
    public void DiscardAfterDeleteFile_LeavesTheFileOnDisk_AndWritesNothing()
    {
        var (fixture, page, id) = OpenWithLinks(("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        var storeBefore = fixture.StoreSnapshot();

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        RemoveLinkDialog(fixture).DeleteFileCommand.Execute(null);
        Assert.IsTrue(page.HasChanges);

        page.CloseCommand.Execute(null);
        Assert.IsNotNull(fixture.UnsavedChangesDialog, "the staged deletion is an unsaved change");
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);

        Assert.AreEqual(1, closes);
        Assert.IsTrue(File.Exists(file), "Discard leaves the file on disk");
        Assert.AreEqual(storeBefore, fixture.StoreSnapshot(), "Discard writes nothing");
        Assert.AreEqual(1, fixture.Items.FindById(id)!.Links.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void TheRemoveAutomationName_NamesTheCaption()
    {
        Assert.AreEqual("Remove LINK 'Docs'", new LinkRowViewModel(0, "Docs", @"C:\docs").RemoveAutomationName);
    }

    // ----- The edges of a removal (ITEM-16): identical LINKs, the last LINK, the order of the rest, the step name, disabled states -----

    // Adjacency edge: duplicates are allowed, so removing one of two identical LINKs removes only the row whose "x" was used.
    [TestMethod, TestCategory("Unit")]
    [DataRow(0)]
    [DataRow(2)]
    public void RemovingOneOfTwoIdenticalLinks_RemovesOnlyThatRow(int index)
    {
        var (fixture, page, id) = OpenWithLinks(TwinDocs);
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[index]);
        Confirmation(fixture).ConfirmCommand.Execute(null);

        CollectionAssert.AreEqual(index == 0 ? SiteDocs : DocsSite, Captions(page));
        Assert.AreEqual(1, page.PageUndoCount);
        Assert.IsTrue(page.TrySave());
        Assert.AreEqual(2, fixture.Items.FindById(id)!.Links.Count, "the other identical LINK is kept");
    }

    // Empty edge: removing the last LINK leaves an empty Links list, which is valid for saving.
    [TestMethod, TestCategory("Unit")]
    public void RemovingTheLastLink_LeavesAnEmptyList_ThatSaveStores()
    {
        var (fixture, page, id) = OpenWithLinks(("Docs", @"C:\docs"));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        Confirmation(fixture).ConfirmCommand.Execute(null);

        Assert.AreSame(LinkList.Empty, page.Draft.Links);
        Assert.AreEqual(0, page.LinkRows.Count);
        Assert.IsTrue(page.SaveCommand.CanExecute(null), "an empty Links list is fine to save");
        Assert.IsTrue(page.TrySave());
        Assert.AreEqual(0, fixture.Items.FindById(id)!.Links.Count);
    }

    // Ordering edge: with three LINKs, removing the middle one closes the gap; the first and the third keep their order and the
    // rows are renumbered, so the next removal again takes exactly the chosen row.
    [TestMethod, TestCategory("Unit")]
    public void RemovingTheMiddleLink_KeepsTheFirstAndTheThirdInOrder()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        Confirmation(fixture).ConfirmCommand.Execute(null);

        CollectionAssert.AreEqual(DocsMail, Captions(page));
        Assert.AreEqual(1, page.LinkRows[1].Index, "the rows are renumbered");

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        Assert.AreEqual("The link 'Mail' will be removed from this ITEM.", Confirmation(fixture).Message);
        Confirmation(fixture).ConfirmCommand.Execute(null);

        CollectionAssert.AreEqual(JustDocs, Captions(page));
        Assert.AreEqual(2, page.PageUndoCount);
    }

    // D-08: the step name cuts a long caption like a TAG name (39 characters plus an ellipsis beyond 40); the dialog names it whole.
    [TestMethod, TestCategory("Unit")]
    public void TheStepName_CutsACaptionOfSixtyCharacters()
    {
        var caption = new string('c', 60);
        var (fixture, page, _) = OpenWithLinks((caption, "https://example.com"));
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        Assert.AreEqual($"The link '{caption}' will be removed from this ITEM.", Confirmation(fixture).Message);
        Confirmation(fixture).ConfirmCommand.Execute(null);

        Assert.AreEqual($"Undo: Remove LINK '{new string('c', 39)}…'", page.History.UndoToolTip);
    }

    // Concurrency edge: the "x" is off while a dialog is open, so a removal never runs behind an open dialog.
    [TestMethod, TestCategory("Unit")]
    public void TheRemoveCommand_IsOffWhileADialogIsOpen()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;
        Assert.IsTrue(page.RemoveLinkCommand.CanExecute(page.LinkRows[0]));

        page.AddLinkCommand.Execute(null);
        Assert.IsNotNull(fixture.Dialogs.Current);
        Assert.IsFalse(page.RemoveLinkCommand.CanExecute(page.LinkRows[0]), "off while a dialog is open");
        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        Assert.IsInstanceOfType<LinkDialogViewModel>(fixture.Dialogs.Current, "no confirmation over the open dialog");

        fixture.Dialogs.Current!.CancelCommand.Execute(null);
        Assert.IsTrue(page.RemoveLinkCommand.CanExecute(page.LinkRows[0]), "on again after the dialog closed");
        Assert.AreEqual(3, page.Draft.Links.Count);
    }

    // D-05: a page opened for viewing (IsReadOnly) cannot remove a LINK.
    [TestMethod, TestCategory("Unit")]
    public void AReadOnlyPage_CannotRemoveALink()
    {
        var (fixture, editable, id) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        editable.Dispose();
        using var page = new ItemPageViewModel(
            fixture.Items.FindById(id)!, fixture.EditService, fixture.Dialogs, fixture.Notifications, fixture.Navigator,
            fixture.TagService, fixture.Opener, fixture.FileStore)
        {
            IsReadOnly = true,
        };

        Assert.IsFalse(page.RemoveLinkCommand.CanExecute(page.LinkRows[0]));
        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        Assert.IsNull(fixture.Dialogs.Current, "nothing opens");
        Assert.AreEqual(3, page.Draft.Links.Count);
        Assert.IsFalse(page.RemoveLinkCommand.CanExecute(null), "no row, nothing to remove");
    }

    // T-5-43: a row that no longer matches the draft at its position (a stale row) asks nothing and never removes another LINK.
    [TestMethod, TestCategory("Unit")]
    [DataRow(1, "Other", "https://example.com")]
    [DataRow(7, "Docs", @"C:\docs")]
    public void AStaleRow_AsksNothing_AndRemovesNothing(int index, string caption, string target)
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        page.RemoveLinkCommand.Execute(new LinkRowViewModel(index, caption, target));

        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(3, page.Draft.Links.Count);
        Assert.AreEqual(0, page.PageUndoCount);
    }

    // ----- The three-choice dialog in the real window (ui-ux-specs 1.11 Dialogs) -----

    // The overlay shows the dialog's own view: heading, the message naming the caption and the file, and the row Cancel,
    // "Delete file and remove link" (neutral), "Remove link only" (primary, rightmost), the order of the other three-choice dialogs
    // (ui-ux-specs 1.11: Archive/Delete, unsaved changes). A click on "Delete file and remove link" completes with DeleteFile.
    [TestMethod, TestCategory("Wpf")]
    public void TheThreeChoiceDialog_InTheRealWindow_ShowsItsTextsAndButtons_AndDeleteFileCompletes()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var pending = dashboard.Dialogs.ShowAsync(new RemoveLinkDialogViewModel("Mail", "a.eml"));
            WpfTestHost.DoIdle();

            Assert.AreEqual("Remove link?", WpfTestHost.Find<TextBlock>(window, "RemoveLinkDialog.Heading").Text);
            Assert.AreEqual(
                "'Mail' points to a file the app manages: a.eml.", WpfTestHost.Find<TextBlock>(window, "RemoveLinkDialog.Message").Text);

            var cancel = WpfTestHost.Find<Button>(window, "RemoveLinkDialog.Cancel");
            var removeOnly = WpfTestHost.Find<Button>(window, "RemoveLinkDialog.RemoveOnly");
            var deleteFile = WpfTestHost.Find<Button>(window, "RemoveLinkDialog.DeleteFile");
            Assert.AreEqual("Cancel", cancel.Content);
            Assert.AreEqual("Remove link only", removeOnly.Content);
            Assert.AreEqual("Delete file and remove link", deleteFile.Content);
            Assert.AreSame(Application.Current.FindResource("Style.Button.Secondary"), cancel.Style);
            Assert.AreSame(Application.Current.FindResource("Style.Button.Primary"), removeOnly.Style);
            Assert.AreSame(Application.Current.FindResource("Style.Button.Neutral"), deleteFile.Style);
            Assert.IsFalse(cancel.IsCancel || removeOnly.IsDefault || deleteFile.IsDefault, "no IsDefault or IsCancel");
            var row = (StackPanel)removeOnly.Parent;
            CollectionAssert.AreEqual(new[] { cancel, deleteFile, removeOnly }, row.Children.Cast<Button>().ToArray(), "primary rightmost");

            WpfTestHost.Click(deleteFile);

            Assert.IsTrue(pending.IsCompleted);
            Assert.AreEqual(RemoveLinkChoice.DeleteFile, pending.Result);
            WpfTestHost.DoIdle();
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "the overlay is gone");
        });
    }

    // "Remove link only", the choice that keeps the file, has the initial focus, so a reflex Enter never stages a deletion; Esc is
    // Cancel (dialog-local, like the confirmation: ui-ux-specs 1.16 needs no registry row for it).
    [TestMethod, TestCategory("Wpf")]
    public void TheThreeChoiceDialog_FocusesRemoveLinkOnly_AndEscCancels()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            Foreground.Ensure(window);
            var pending = dashboard.Dialogs.ShowAsync(new RemoveLinkDialogViewModel("Mail", "a.eml"));
            WpfTestHost.DoIdle();

            Assert.AreSame(
                WpfTestHost.Find<Button>(window, "RemoveLinkDialog.RemoveOnly"),
                FocusManager.GetFocusedElement(window),
                "\"Remove link only\" has the initial focus");

            Foreground.Ensure(window);
            WpfTestHost.PressKey((IInputElement)FocusManager.GetFocusedElement(window), Key.Escape);

            Assert.IsTrue(pending.IsCompleted, "Esc completed the dialog");
            Assert.AreEqual(RemoveLinkChoice.Cancel, pending.Result);
            WpfTestHost.DoIdle();
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "the overlay is gone");
        });
    }

    // ----- The "x" in the real view (D-05) -----

    // The "x" is the circular small button after the pencil, named for its LINK; a click opens the confirmation and starts no drag
    // (no adorner, the order unchanged). It is a Tab stop with the focus ring; the row container is not.
    [TestMethod, TestCategory("Wpf")]
    public void TheX_IsASmallCircularButtonAfterThePencil_ItsClickAsks_AndStartsNoDrag()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                var rows = WpfTestHost.Find<ItemsControl>(links, "ItemPage.LinkRows");
                var scroller = WpfTestHost.Find<ScrollViewer>(links, "ItemPage.LinkScroller");
                var container = (FrameworkElement)rows.ItemContainerGenerator.ContainerFromIndex(1);
                var pencil = WpfTestHost.Find<Button>(container, "ItemPage.Link.Edit");
                var remove = WpfTestHost.Find<Button>(container, "ItemPage.Link.Remove");

                Assert.AreEqual(24, remove.ActualWidth, 0.5, "Size.IconButtonSmall");
                Assert.AreEqual(24, remove.ActualHeight, 0.5, "Size.IconButtonSmall");
                Assert.AreSame(Application.Current.FindResource("Style.IconButton.CircularSmall"), remove.Style, "the circular small look");
                Assert.AreSame(Application.Current.FindResource("Icon.Close"), ((System.Windows.Shapes.Path)remove.Content).Data);
                Assert.AreEqual("Remove LINK 'Site'", AutomationProperties.GetName(remove));
                Assert.AreEqual("Remove link", remove.ToolTip);
                Assert.IsTrue(
                    remove.TranslatePoint(new Point(0, 0), container).X > pencil.TranslatePoint(new Point(0, 0), container).X,
                    "the x is after the pencil");

                Assert.IsTrue(remove.Focusable && KeyboardNavigation.GetIsTabStop(remove), "the x is a Tab stop");
                Assert.IsFalse(container.Focusable, "the row container is not focusable");
                Foreground.Ensure(window);
                Assert.IsTrue(remove.Focus(), "the x takes the keyboard focus");
                WpfTestHost.DoEvents();
                var ring = (FrameworkElement)remove.Template.FindName("Ring", remove);
                Assert.AreEqual(Visibility.Visible, ring.Visibility, "the focus ring shows");

                remove.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent });
                remove.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent });
                ((IInvokeProvider)new ButtonAutomationPeer(remove).GetPattern(PatternInterface.Invoke)).Invoke();
                WpfTestHost.DoEvents();

                Assert.AreEqual("The link 'Site' will be removed from this ITEM.", Confirmation(fixture).Message);
                Assert.IsFalse(links.Reorder!.IsDragging, "the x starts no drag");
                Assert.AreEqual(0, AdornerLayer.GetAdornerLayer(scroller)?.GetAdorners(scroller)?.Length ?? 0, "no ghost or line");
                CollectionAssert.AreEqual(DocsSiteMail, Captions(page), "the order is unchanged");

                Confirmation(fixture).ConfirmCommand.Execute(null);
                WpfTestHost.DoEvents();
                CollectionAssert.AreEqual(DocsMail, Captions(page));
            }
            finally
            {
                window.Close();
            }
        });
    }

    // ui-ux-specs 2.4: a Ctrl+Click on the row body is EditItem.EditLink, but a Ctrl+Click whose source is the "x" keeps the meaning
    // of the "x": the row handler leaves it alone, so no edit dialog opens.
    [TestMethod, TestCategory("Wpf")]
    public void ACtrlClickOnTheX_IsNotTheRowsEditGesture()
    {
        var (fixture, page, _) = OpenWithLinks(ThreeLinks);
        using var f = fixture;
        using var p = page;

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");
                var rows = WpfTestHost.Find<ItemsControl>(links, "ItemPage.LinkRows");
                var container = (FrameworkElement)rows.ItemContainerGenerator.ContainerFromIndex(0);
                var remove = WpfTestHost.Find<Button>(container, "ItemPage.Link.Remove");
                var icon = (DependencyObject)remove.Content;

                Assert.IsFalse(LinksView.HandleRowPreviewMouseDown(page, page.LinkRows[0], ModifierKeys.Control, remove));
                Assert.IsFalse(
                    LinksView.HandleRowPreviewMouseDown(page, page.LinkRows[0], ModifierKeys.Control, icon), "the icon inside the x too");
                Assert.IsNull(fixture.Dialogs.Current, "no edit dialog");

                var caption = WpfTestHost.Find<TextBlock>(container, "ItemPage.Link.Caption");
                Assert.IsTrue(
                    LinksView.HandleRowPreviewMouseDown(page, page.LinkRows[0], ModifierKeys.Control, caption),
                    "the caption is still the row's Edit gesture");
                Assert.IsInstanceOfType<LinkDialogViewModel>(fixture.Dialogs.Current);
                fixture.Dialogs.Current!.CancelCommand.Execute(null);
                WpfTestHost.DoEvents();
            }
            finally
            {
                window.Close();
            }
        });
    }
}
