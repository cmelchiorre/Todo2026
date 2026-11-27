using Todo2026.Core.Contents;
using Todo2026.Core.Domain;
using Todo2026.Core.Links;

namespace Todo2026.Tests;

// Code review WR-07 (the architect's decision): a managed LINK file is never deleted while something still references it. A
// reference is a LINK target or an embedded link (Hyperlink NavigateUri) of the Contents that names the same managed file, however
// its relative path is spelled (the ManagedPath.Normalize key). Contents that cannot be read fall back to a plain search for the file
// name, so a file is never deleted on uncertainty.
[TestClass]
public sealed class ManagedFileReferencesTests
{
    private const string P = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private const string MailFile = @"Files\2026\11\a.eml";
    private static readonly string[] JustMail = [MailFile];
    private static readonly string[] BothTargets = ["Files/2026/11/a.eml", "https://example.com/?a=1&b=2"];
    private static readonly string[] BAndC = [@"Files\2026\11\b.eml", @"Files\2026\11\c.eml"];

    private static string ContentsLinkingTo(string target) =>
        $"<FlowDocument xmlns=\"{P}\"><Paragraph>see <Hyperlink NavigateUri=\"{target}\">the mail</Hyperlink></Paragraph></FlowDocument>";

    private static Item ItemWith(string? linkTarget = null, string contents = "", ItemStatus status = ItemStatus.Open)
    {
        var item = Item.Create("Other", "", new DateOnly(2026, 11, 10));
        item.Status = status;
        item.Contents = contents;
        if (linkTarget is not null)
        {
            item.Links = [new Link { Caption = "Mail", Target = linkTarget }];
        }

        return item;
    }

    // ----- ContentsXaml.LinkTargets -----

    [TestMethod, TestCategory("Unit")]
    public void LinkTargets_ListsEveryNavigateUri_AsWritten()
    {
        var xaml = $"<FlowDocument xmlns=\"{P}\"><Paragraph><Hyperlink NavigateUri=\"Files/2026/11/a.eml\">a</Hyperlink> and "
            + "<Hyperlink NavigateUri=\"https://example.com/?a=1&amp;b=2\">b</Hyperlink></Paragraph></FlowDocument>";

        CollectionAssert.AreEqual(BothTargets, ContentsXaml.LinkTargets(xaml)!.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("", DisplayName = "empty Contents")]
    [DataRow("<FlowDocument xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><Paragraph>x</Paragraph></FlowDocument>", DisplayName = "no link")]
    public void LinkTargets_WithoutALink_IsEmpty(string xaml) =>
        Assert.AreEqual(0, ContentsXaml.LinkTargets(xaml)!.Count);

    [TestMethod, TestCategory("Unit")]
    [DataRow("<FlowDocument><Paragraph>", DisplayName = "not well-formed")]
    [DataRow("plain text", DisplayName = "not XML")]
    [DataRow("<!DOCTYPE x [<!ENTITY e \"y\">]><x>&e;</x>", DisplayName = "a DTD")]
    public void LinkTargets_OfUnreadableContents_IsNull(string xaml) =>
        Assert.IsNull(ContentsXaml.LinkTargets(xaml));

    // ----- ReferencedIn: one ITEM's LINKs and Contents -----

    [TestMethod, TestCategory("Unit")]
    [DataRow(MailFile, DisplayName = "the same text")]
    [DataRow(@"files\2026\11\A.EML", DisplayName = "another case")]
    [DataRow("Files/2026/11/a.eml", DisplayName = "forward slashes")]
    [DataRow(@"Files\2026\.\11\a.eml", DisplayName = "a dot segment")]
    public void ReferencedIn_FindsALinkTarget_InAnySpelling(string spelling)
    {
        var found = ManagedFileReferences.ReferencedIn([@"C:\docs", spelling], "", JustMail);

        CollectionAssert.AreEqual(JustMail, found.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(MailFile, DisplayName = "the same text")]
    [DataRow("files/2026/11/A.EML", DisplayName = "another spelling")]
    public void ReferencedIn_FindsAnEmbeddedLinkOfTheContents(string spelling)
    {
        var found = ManagedFileReferences.ReferencedIn([], ContentsLinkingTo(spelling), JustMail);

        CollectionAssert.AreEqual(JustMail, found.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void ReferencedIn_IgnoresAnotherFile_AndPlainTextThatOnlyMentionsTheName()
    {
        var contents = $"<FlowDocument xmlns=\"{P}\"><Paragraph>a.eml <Hyperlink NavigateUri=\"Files\\2026\\11\\b.eml\">b</Hyperlink></Paragraph></FlowDocument>";

        var found = ManagedFileReferences.ReferencedIn([@"Files\2026\11\c.eml"], contents, JustMail);

        Assert.AreEqual(0, found.Count, "readable Contents count only their embedded links");
    }

    // Fail-safe: Contents that cannot be read are searched for the file name; a mention keeps the file.
    [TestMethod, TestCategory("Unit")]
    public void ReferencedIn_UnreadableContentsThatMentionTheFileName_CountAsAReference()
    {
        var damaged = $"<FlowDocument xmlns=\"{P}\"><Paragraph><Hyperlink NavigateUri=\"Files/2026/11/A.EML\">x</Paragraph>";

        CollectionAssert.AreEqual(JustMail, ManagedFileReferences.ReferencedIn([], damaged, JustMail).ToArray());
        Assert.AreEqual(0, ManagedFileReferences.ReferencedIn([], "<FlowDocument><Paragraph>other", JustMail).Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void ReferencedIn_GivesTheKeysAsNormalized()
    {
        var found = ManagedFileReferences.ReferencedIn([MailFile], "", ["Files/2026/11/a.eml"]);

        CollectionAssert.AreEqual(JustMail, found.ToArray());
    }

    // ----- ReferencedByOtherItems: every stored ITEM but one -----

    [TestMethod, TestCategory("Unit")]
    public void ReferencedByOtherItems_CountsTheLinksAndContentsOfEveryOtherItem_ArchivedToo()
    {
        var self = ItemWith(MailFile);
        Item[] items = [self, ItemWith(@"Files\2026\11\b.eml"), ItemWith(contents: ContentsLinkingTo(@"Files\2026\11\c.eml"), status: ItemStatus.Archived)];

        var found = ManagedFileReferences.ReferencedByOtherItems(
            items, self.Id, [MailFile, @"Files\2026\11\b.eml", @"Files\2026\11\c.eml"]);

        CollectionAssert.AreEquivalent(BAndC, found.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void ReferencedByOtherItems_IgnoresTheExcludedItem()
    {
        var self = ItemWith(MailFile, ContentsLinkingTo(MailFile));

        Assert.AreEqual(0, ManagedFileReferences.ReferencedByOtherItems([self], self.Id, JustMail).Count);
    }

    [TestMethod, TestCategory("Unit")]
    public void ReferencedByOtherItems_WithNoKeys_IsEmpty() =>
        Assert.AreEqual(0, ManagedFileReferences.ReferencedByOtherItems([ItemWith(MailFile)], Guid.NewGuid(), []).Count);
}
