using System.IO;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Code review WR-07 (the architect's decision): a managed LINK file is never deleted from disk while something still references
// it: a LINK of any other stored ITEM (BACKLOG or ARCHIVE), an embedded link in the Contents of any other ITEM, or, for the ITEM on
// the page, another LINK or an embedded link of its draft. The rule holds at every deletion point: Remove LINK (the three-choice
// dialog is not offered), Save ITEM (a staged file still referenced is kept) and Delete ITEM (only the files no other ITEM references
// are listed and deleted).
[TestClass]
public sealed class ManagedFileSharedReferenceTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private const string P = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private const string MailFile = @"Files\2026\11\a.eml";
    private const string NoteFile = @"Files\2026\11\note.docx";
    private static readonly string[] JustMailFile = [MailFile];
    private static readonly string[] OthersLeft = ["one", "Other"];

    private static string ContentsLinkingTo(string target) =>
        $"<FlowDocument xmlns=\"{P}\"><Paragraph>see <Hyperlink NavigateUri=\"{target}\">the mail</Hyperlink></Paragraph></FlowDocument>";

    private static Item NewItem(string title, string? linkTarget = null, string contents = "")
    {
        var item = Item.Create(title, "", Today.AddDays(-1));
        item.Contents = contents;
        if (linkTarget is not null)
        {
            item.Links = [new Link { Caption = "Mail", Target = linkTarget }];
        }

        return item;
    }

    private static string WriteManagedFile(BacklogFixture fixture, string relative)
    {
        var file = Path.Combine(fixture.DataPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "managed");
        return file;
    }

    // ----- Remove LINK from ITEM: a file still referenced elsewhere gets the two-choice confirmation, nothing is staged -----

    private static void AssertTwoChoiceRemovalStagesNothing(BacklogFixture fixture, ItemPageViewModel page)
    {
        page.RemoveLinkCommand.Execute(page.LinkRows[0]);

        var dialog = fixture.Dialogs.Current as ConfirmationDialogViewModel
            ?? throw new AssertFailedException("The two-choice confirmation is not open.");
        Assert.AreEqual("The link 'Mail' will be removed from this ITEM.", dialog.Message);
        dialog.ConfirmCommand.Execute(null);

        Assert.AreEqual(0, page.Draft.Links.Count);
        Assert.AreSame(StagedDeletions.Empty, page.Draft.StagedDeletions, "the file is still in use");
    }

    [TestMethod, TestCategory("Unit")]
    public void RemoveLink_OfAFileTheDraftContentsStillLinkTo_GetsTheTwoChoiceConfirmation()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed(NewItem("Pay rent", MailFile, ContentsLinkingTo("files/2026/11/A.EML")))[0];
        using var page = fixture.NewItemPage(item.Id);

        AssertTwoChoiceRemovalStagesNothing(fixture, page);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(false, DisplayName = "a LINK of an archived ITEM")]
    [DataRow(true, DisplayName = "an embedded link of another ITEM")]
    public void RemoveLink_OfAFileAnotherItemStillReferences_GetsTheTwoChoiceConfirmation(bool fromContents)
    {
        using var fixture = BacklogFixture.Create(Today);
        var other = fromContents
            ? NewItem("Other", contents: ContentsLinkingTo("Files/2026/11/a.eml"))
            : NewItem("Other", @"files\2026\11\a.eml");
        if (!fromContents)
        {
            other.Status = ItemStatus.Archived;
        }

        var item = fixture.Seed(NewItem("Pay rent", MailFile), other)[0];
        using var page = fixture.NewItemPage(item.Id);

        AssertTwoChoiceRemovalStagesNothing(fixture, page);
    }

    // ----- Save ITEM: a staged file is kept when the saved draft or another ITEM still references it -----

    private static void StageTheMailFile(BacklogFixture fixture, ItemPageViewModel page)
    {
        page.RemoveLinkCommand.Execute(page.LinkRows[0]);
        (fixture.Dialogs.Current as RemoveLinkDialogViewModel
            ?? throw new AssertFailedException("The three-choice dialog is not open.")).DeleteFileCommand.Execute(null);
        CollectionAssert.AreEqual(JustMailFile, page.Draft.StagedDeletions.Keys.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_KeepsAStagedFile_ThatTheSavedContentsLinkTo()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed(NewItem("Pay rent", MailFile))[0];
        using var page = fixture.NewItemPage(item.Id);
        var file = WriteManagedFile(fixture, MailFile);
        StageTheMailFile(fixture, page);

        var editor = new FakeEditor();
        page.AttachContentsEditor(editor);
        editor.Xaml = ContentsLinkingTo(MailFile);
        page.MarkContentsDirty();

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual(ContentsLinkingTo(MailFile), fixture.Items.FindById(item.Id)!.Contents);
        Assert.IsTrue(File.Exists(file), "the saved Contents still link to the file");
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no notice");
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_KeepsAStagedFile_ThatAnotherItemReferences()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(NewItem("Pay rent", MailFile), NewItem("Other"));
        using var page = fixture.NewItemPage(seeded[0].Id);
        var file = WriteManagedFile(fixture, MailFile);
        StageTheMailFile(fixture, page);

        // Another ITEM gains a LINK to the same file while the page is open (another spelling).
        var other = fixture.Items.FindById(seeded[1].Id)!;
        other.Links = [new Link { Caption = "Copy", Target = "Files/2026/11/a.eml" }];
        fixture.Items.Update(other);

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual(0, fixture.Items.FindById(seeded[0].Id)!.Links.Count);
        Assert.IsTrue(File.Exists(file), "another ITEM still links to the file");
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no notice");
    }

    // Regression guard: with no reference left, the staged file is still deleted at Save.
    [TestMethod, TestCategory("Unit")]
    public void Save_StillDeletesAStagedFile_ThatNothingReferences()
    {
        using var fixture = BacklogFixture.Create(Today);
        var seeded = fixture.Seed(NewItem("Pay rent", MailFile), NewItem("Other", NoteFile, ContentsLinkingTo(NoteFile)));
        using var page = fixture.NewItemPage(seeded[0].Id);
        var file = WriteManagedFile(fixture, MailFile);
        StageTheMailFile(fixture, page);

        Assert.IsTrue(page.TrySave());

        Assert.IsFalse(File.Exists(file));
    }

    // ----- Delete ITEM: only the files no other ITEM references are listed and deleted -----

    private static Task ChooseDelete(BacklogFixture fixture, BacklogPageViewModel page, Guid id)
    {
        var running = page.ArchiveOrDeleteAsync(id);
        (fixture.Dialogs.Current as ArchiveDeleteDialogViewModel
            ?? throw new AssertFailedException("The Archive/Delete dialog is not open.")).DeleteCommand.Execute(null);
        return running;
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(false, DisplayName = "a LINK of an archived ITEM")]
    [DataRow(true, DisplayName = "an embedded link of another ITEM")]
    public async Task DeleteItem_WhoseOnlyManagedFileAnotherItemReferences_IsDeletedWithNoFilesDialog_AndTheFileStays(bool fromContents)
    {
        using var fixture = BacklogFixture.Create(Today);
        var archived = NewItem("Archived", fromContents ? null : @"FILES\2026\11\a.eml");
        archived.Status = ItemStatus.Archived;
        var other = NewItem("Other", contents: fromContents ? ContentsLinkingTo("Files/2026/11/a.eml") : "");
        var item = NewItem("Pay rent", MailFile);
        fixture.Seed(NewItem("one"), item, other);
        fixture.Items.Insert(archived);
        using var page = fixture.NewPage();
        var file = WriteManagedFile(fixture, MailFile);

        var running = ChooseDelete(fixture, page, item.Id);

        // Checked before the await: an open managed-files dialog would wait for an answer forever.
        Assert.IsFalse(fixture.Dialogs.IsOpen, "no managed-files dialog");
        await running;
        Assert.IsNull(fixture.Items.FindById(item.Id));
        CollectionAssert.AreEqual(OthersLeft, page.Items.Select(card => card.Title).ToArray());
        Assert.IsTrue(File.Exists(file), "another ITEM still references the file");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    [TestMethod, TestCategory("Unit")]
    public async Task DeleteItemAndFiles_ListsAndDeletesOnlyTheFilesNoOtherItemReferences()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = NewItem("Pay rent", MailFile);
        item.Links.Add(new Link { Caption = "Note", Target = NoteFile });
        fixture.Seed(NewItem("one"), item, NewItem("Other", contents: ContentsLinkingTo(MailFile)));
        using var page = fixture.NewPage();
        var mail = WriteManagedFile(fixture, MailFile);
        var note = WriteManagedFile(fixture, NoteFile);

        var running = ChooseDelete(fixture, page, item.Id);
        var dialog = fixture.Dialogs.Current as DeleteItemFilesDialogViewModel
            ?? throw new AssertFailedException("The managed-files dialog is not open.");
        CollectionAssert.AreEqual(new[] { new ManagedLinkFile(NoteFile, "note.docx", "Note") }, dialog.Files.ToArray());
        dialog.ItemAndFilesCommand.Execute(null);
        await running;

        Assert.IsNull(fixture.Items.FindById(item.Id));
        Assert.IsFalse(File.Exists(note), "the file only this ITEM referenced is deleted");
        Assert.IsTrue(File.Exists(mail), "the file another ITEM references stays");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    private sealed class FakeEditor : IContentsEditor
    {
        public string Xaml { get; set; } = "";

        public string Serialize() => Xaml;

        public LinkContext GetLinkContext() => new("", "", false, null);

        public void ApplyLink(LinkContext context, string caption, string target)
        {
        }
    }
}
