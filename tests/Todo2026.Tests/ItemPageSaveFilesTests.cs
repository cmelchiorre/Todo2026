using System.IO;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Save ITEM with staged file deletions (ITEM-19, D-13, D-26): Save writes the ITEM first, in one transaction, and only then
// deletes the managed files the USER chose to delete ("Delete file and remove link"). A file that cannot be deleted never fails
// the Save; it is reported as left on disk.
[TestClass]
public sealed class ItemPageSaveFilesTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private const string MailFile = @"Files\2026\11\a.eml";

    // An ITEM stored with the given LINKs, and a page over it.
    private static (BacklogFixture Fixture, ItemPageViewModel Page, Guid Id) OpenWithLinks(params (string Caption, string Target)[] links)
    {
        var fixture = BacklogFixture.Create(Today);
        var item = Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Links = [.. links.Select(l => new Link { Caption = l.Caption, Target = l.Target })];
        var id = fixture.Seed(item)[0].Id;
        return (fixture, fixture.NewItemPage(id), id);
    }

    private static string WriteManagedFile(BacklogFixture fixture, string relative)
    {
        var file = Path.Combine(fixture.DataPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "managed");
        return file;
    }

    // "Delete file and remove link" on the LINK of the given row.
    private static void DeleteFileAndRemoveLink(BacklogFixture fixture, ItemPageViewModel page, int row)
    {
        page.RemoveLinkCommand.Execute(page.LinkRows[row]);
        var dialog = fixture.Dialogs.Current as RemoveLinkDialogViewModel
            ?? throw new AssertFailedException("The three-choice dialog is not open.");
        dialog.DeleteFileCommand.Execute(null);
    }

    // ITEM-19 tracer: after "Delete file and remove link", Save writes the ITEM without the LINK (LastModifiedDate today), then
    // deletes the staged file; the draft is the new baseline with nothing staged, and Save is off again.
    [TestMethod, TestCategory("Unit")]
    public void Tracer_SaveWritesTheItemThenDeletesTheStagedFile()
    {
        var (fixture, page, id) = OpenWithLinks(("Docs", @"C:\docs"), ("Mail", MailFile));
        using var f = fixture;
        using var p = page;
        var file = WriteManagedFile(fixture, MailFile);

        DeleteFileAndRemoveLink(fixture, page, 1);
        Assert.IsTrue(File.Exists(file), "nothing is deleted before Save");

        Assert.IsTrue(page.TrySave());

        var stored = fixture.Items.FindById(id)!;
        Assert.AreEqual(1, stored.Links.Count);
        Assert.AreEqual("Docs", stored.Links[0].Caption);
        Assert.AreEqual(Today, stored.LastModifiedDate);
        Assert.IsFalse(File.Exists(file), "the staged file is deleted after the commit");
        Assert.AreSame(StagedDeletions.Empty, page.Draft.StagedDeletions);
        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.SaveCommand.CanExecute(null));
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no notice");
    }
}
