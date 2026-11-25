using System.Diagnostics;
using Todo2026.App.ViewModels;
using Todo2026.Core.Links;

namespace Todo2026.Tests;

// The kind of a LINK target and its row icon (D-06, D-27; T-5-41): decided from the text of the target only, never from the
// disk, so laying out the Links control never waits on a dead share or a slow drive.
[TestClass]
public sealed class LinkKindsTests
{
    [TestMethod, TestCategory("Unit")]
    [DataRow("https://e.com", LinkKind.WebPage, DisplayName = "https address")]
    [DataRow("http://example.com/a?b=1", LinkKind.WebPage, DisplayName = "http address with a query")]
    [DataRow("mailto:a@b.c", LinkKind.MailAddress, DisplayName = "mailto address")]
    [DataRow(@"Files\2026\11\email-20261123-141500-x.eml", LinkKind.Email, DisplayName = "managed saved email")]
    [DataRow(@"Files\2026\11\note-20261123-141500-x.docx", LinkKind.Note, DisplayName = "managed note")]
    [DataRow(@"Files\2026\11\report.pdf", LinkKind.File, DisplayName = "any other managed file")]
    [DataRow(@"C:\Projects\", LinkKind.Folder, DisplayName = "path with a trailing separator")]
    [DataRow(@"C:\Projects", LinkKind.Folder, DisplayName = "path without an extension")]
    [DataRow(@"\\server\share", LinkKind.Folder, DisplayName = "UNC share")]
    [DataRow("file:///C:/x%20y/", LinkKind.Folder, DisplayName = "file URI to a folder")]
    [DataRow(@"C:\a.pdf", LinkKind.File, DisplayName = "path with an extension")]
    [DataRow("file:///C:/x%20y/a.txt", LinkKind.File, DisplayName = "file URI to a file")]
    [DataRow("javascript:x", LinkKind.Unknown, DisplayName = "refused scheme")]
    [DataRow("", LinkKind.Unknown, DisplayName = "empty target")]
    [DataRow(@"..\outside.txt", LinkKind.Unknown, DisplayName = "relative path outside the managed files")]
    public void Of_GivesTheKind_FromTheTargetText(string target, LinkKind expected)
    {
        Assert.AreEqual(expected, LinkKinds.Of(target), target);
    }

    // T-5-41: a target on a drive that does not exist still gets its kind at once, because the disk is never asked.
    [TestMethod, TestCategory("Unit")]
    public void Of_NeverTouchesTheDisk_ATargetOnAMissingDriveIsClassifiedAtOnce()
    {
        var watch = Stopwatch.StartNew();

        Assert.AreEqual(LinkKind.Folder, LinkKinds.Of(@"Q:\does\not\exist\"));
        Assert.AreEqual(LinkKind.File, LinkKinds.Of(@"Q:\does\not\exist\a.txt"));
        Assert.AreEqual(LinkKind.Folder, LinkKinds.Of(@"\\no-such-host-todo2026\share\folder"));

        Assert.IsTrue(watch.ElapsedMilliseconds < 1000, $"classification took {watch.ElapsedMilliseconds} ms");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("https://example.com", "Icon.Globe")]
    [DataRow("mailto:a@b.c", "Icon.Envelope")]
    [DataRow(@"Files\2026\11\email-20261123-141500-x.eml", "Icon.Envelope")]
    [DataRow(@"Files\2026\11\note-20261123-141500-x.docx", "Icon.DocumentText")]
    [DataRow(@"C:\Projects\", "Icon.Folder")]
    [DataRow(@"C:\a.pdf", "Icon.Document")]
    [DataRow("javascript:x", "Icon.Link")]
    public void TheRowIcon_FollowsTheKindOfTheTarget(string target, string iconKey)
    {
        Assert.AreEqual(iconKey, new LinkRowViewModel(0, "Caption", target).IconKey);
    }

    // The icon is derived from the target, so it does not take part in the value equality of the row.
    [TestMethod, TestCategory("Unit")]
    public void TheRowIcon_DoesNotChangeTheValueEqualityOfARow()
    {
        Assert.AreEqual(new LinkRowViewModel(1, "Docs", @"C:\docs"), new LinkRowViewModel(1, "Docs", @"C:\docs"));
        Assert.AreNotEqual(new LinkRowViewModel(1, "Docs", @"C:\docs"), new LinkRowViewModel(1, "Docs", @"C:\docs.txt"));
    }
}
