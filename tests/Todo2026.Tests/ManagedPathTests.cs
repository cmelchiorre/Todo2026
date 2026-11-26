using Todo2026.Core.Domain;
using Todo2026.Core.Links;

namespace Todo2026.Tests;

// Where managed LINK files live and how they are named (system-use-cases §3 "Managed LINK files"; D-12, D-17, D-23; research
// Pattern 5 containment matrix and Pattern 8 names).
[TestClass]
public sealed class ManagedPathTests
{
    private const string Data = @"C:\Data";
    private static readonly DateTime At = new(2026, 11, 23, 14, 15, 0);

    // ----- containment -----

    [TestMethod, TestCategory("Unit")]
    [DataRow(@"Files\2026\11\a.eml", @"C:\Data\Files\2026\11\a.eml", DisplayName = "plain")]
    [DataRow("Files/2026/11/a.eml", @"C:\Data\Files\2026\11\a.eml", DisplayName = "forward slashes")]
    [DataRow(@"Files/2026\11/a.eml", @"C:\Data\Files\2026\11\a.eml", DisplayName = "mixed separators")]
    [DataRow(@"files\2026\11\A.EML", @"C:\Data\files\2026\11\A.EML", DisplayName = "other case stays as typed")]
    [DataRow(@"Files\2026\11\a.eml.", @"C:\Data\Files\2026\11\a.eml", DisplayName = "trailing dot stripped")]
    [DataRow(@"Files\2026\.\11\a.eml", @"C:\Data\Files\2026\11\a.eml", DisplayName = "a dot segment")]
    [DataRow(@"Files\2026\x\..\11\a.eml", @"C:\Data\Files\2026\11\a.eml", DisplayName = "traversal that stays inside")]
    public void TryResolve_GivesTheFullPathInsideFiles(string relative, string expected)
    {
        Assert.IsTrue(ManagedPath.TryResolve(Data, relative, out var full), relative);
        Assert.AreEqual(expected, full);
        Assert.IsTrue(ManagedPath.IsManaged(relative));
    }

    [TestMethod, TestCategory("Unit")]
    public void TryResolve_AcceptsADataPathWithATrailingSeparator() =>
        Assert.IsTrue(ManagedPath.TryResolve(@"C:\Data\", @"Files\2026\11\a.eml", out _));

    [TestMethod, TestCategory("Unit")]
    [DataRow("", DisplayName = "empty")]
    [DataRow(@"..\x", DisplayName = "traversal out of the data folder")]
    [DataRow(@"Files\..\settings.yaml", DisplayName = "traversal out of Files")]
    [DataRow("Files", DisplayName = "the folder name")]
    [DataRow(@"Files\", DisplayName = "the folder itself")]
    [DataRow("Files/", DisplayName = "the folder itself, forward slash")]
    [DataRow(@"Files\2026\11\a.eml::$DATA", DisplayName = "alternate data stream")]
    [DataRow(@"C:Files\a.eml", DisplayName = "drive-relative")]
    [DataRow(@"\Files\a.eml", DisplayName = "rooted without a drive")]
    [DataRow(@"C:\Data\Files\a.eml", DisplayName = "rooted, even inside (a stored managed target is relative)")]
    [DataRow(@"\\server\share\Files\a.eml", DisplayName = "UNC")]
    [DataRow(@"Files2\a.eml", DisplayName = "sibling folder with the same prefix")]
    [DataRow("Files\0\\a.eml", DisplayName = "embedded NUL")]
    public void TryResolve_RefusesEverythingElse(string relative)
    {
        Assert.IsFalse(ManagedPath.TryResolve(Data, relative, out var full), relative);
        Assert.AreEqual("", full);
        Assert.IsFalse(ManagedPath.IsManaged(relative));
    }

    [TestMethod, TestCategory("Unit")]
    public void TryResolve_RejectsADataPathThatIsNotFullyQualified() =>
        Assert.ThrowsExactly<ArgumentException>(() => ManagedPath.TryResolve("Data", @"Files\a.eml", out _));

    // ----- the key of a managed file (D-24: staged deletions, the file-still-in-use rule) -----

    // One key per file: backslashes, dot segments resolved, the casing as written; keys compare ignoring case like the file system.
    [TestMethod, TestCategory("Unit")]
    [DataRow("Files/2026/11/A.eml", @"Files\2026\11\A.eml", DisplayName = "forward slashes")]
    [DataRow(@"files\2026\11\.\A.eml", @"files\2026\11\A.eml", DisplayName = "a dot segment, the casing kept")]
    [DataRow(@"Files\2026\x\..\11\A.eml", @"Files\2026\11\A.eml", DisplayName = "traversal that stays inside")]
    [DataRow(@"Files\2026\11\A.eml", @"Files\2026\11\A.eml", DisplayName = "already canonical")]
    [DataRow(@" Files\2026\11\A.eml ", @"Files\2026\11\A.eml", DisplayName = "surrounding spaces, trimmed like the classifier")]
    public void Normalize_GivesTheCanonicalRelativeForm(string relative, string expected)
    {
        Assert.AreEqual(expected, ManagedPath.Normalize(relative));
    }

    [TestMethod, TestCategory("Unit")]
    public void Normalize_GivesTheSameKeyForEverySpellingOfOneFile()
    {
        var a = ManagedPath.Normalize("Files/2026/11/A.eml");
        var b = ManagedPath.Normalize(@"files\2026\11\.\A.eml");

        Assert.IsNotNull(a);
        Assert.IsTrue(string.Equals(a, b, StringComparison.OrdinalIgnoreCase), $"{a} vs {b}");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("", DisplayName = "empty")]
    [DataRow(@"..\x", DisplayName = "traversal out of the data folder")]
    [DataRow(@"Files\..\settings.yaml", DisplayName = "traversal out of Files")]
    [DataRow(@"Files\", DisplayName = "the folder itself")]
    [DataRow(@"Files\2026\11\a.eml::$DATA", DisplayName = "alternate data stream")]
    [DataRow(@"C:\Data\Files\a.eml", DisplayName = "rooted")]
    [DataRow("https://example.com/Files/a.eml", DisplayName = "a web address")]
    public void Normalize_IsNullForATextThatIsNotAManagedFile(string relative)
    {
        Assert.IsNull(ManagedPath.Normalize(relative));
    }

    // ----- names (D-12) -----

    [TestMethod, TestCategory("Unit")]
    [DataRow("Rechnung März 2026!", "rechnung-marz-2026", DisplayName = "diacritics folded, punctuation dropped")]
    [DataRow("My Note", "my-note")]
    [DataRow("  a -- b __ c  ", "a-b-c", DisplayName = "runs become one hyphen, ends trimmed")]
    [DataRow("Crème brûlée à côté", "creme-brulee-a-cote")]
    [DataRow("", "untitled", DisplayName = "empty")]
    [DataRow("!!!", "untitled", DisplayName = "nothing left")]
    [DataRow("日本語", "untitled", DisplayName = "no ASCII letter or digit")]
    [DataRow("CON", "con", DisplayName = "reserved device name (harmless behind the prefix)")]
    [DataRow("note. ", "note", DisplayName = "trailing dot and space")]
    [DataRow("RE: FW: Offer 12/2026", "re-fw-offer-12-2026")]
    public void Slug_FollowsTheD12Rules(string text, string expected) =>
        Assert.AreEqual(expected, ManagedPath.Slug(text));

    [TestMethod, TestCategory("Unit")]
    public void Slug_IsAtMost40Characters_AndNeverEndsWithAHyphen()
    {
        Assert.AreEqual(new string('a', 40), ManagedPath.Slug(new string('a', 60)));

        // Character 40 would be the hyphen between the two words: it is cut.
        var cut = ManagedPath.Slug(new string('b', 39) + " tail");
        Assert.AreEqual(new string('b', 39), cut);
    }

    [TestMethod, TestCategory("Unit")]
    public void Slug_OfAnyText_IsSafeAsAFileNamePart()
    {
        foreach (var text in new[] { "a.b.c.", "x ", "-x-", "..", "a\tb\nc", "x/y\\z:w*?\"<>|" })
        {
            var slug = ManagedPath.Slug(text);
            Assert.IsTrue(slug.Length is > 0 and <= 40, text);
            Assert.IsTrue(slug.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-'), slug);
            Assert.IsFalse(slug.StartsWith('-') || slug.EndsWith('-'), slug);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Folder_IsFilesYearMonth() =>
        Assert.AreEqual(@"Files\2026\11", ManagedPath.Folder(At));

    [TestMethod, TestCategory("Unit")]
    public void Folder_PadsTheMonth() =>
        Assert.AreEqual(@"Files\2027\01", ManagedPath.Folder(new DateTime(2027, 1, 5, 0, 0, 0)));

    [TestMethod, TestCategory("Unit")]
    [DataRow(ManagedFileKind.Note, 1, "note-20261123-141500-my-note.docx")]
    [DataRow(ManagedFileKind.Email, 1, "email-20261123-141500-my-note.eml")]
    [DataRow(ManagedFileKind.Note, 2, "note-20261123-141500-my-note-2.docx")]
    [DataRow(ManagedFileKind.Email, 3, "email-20261123-141500-my-note-3.eml")]
    public void FileName_IsKindTimeSlugAndAttempt(ManagedFileKind kind, int attempt, string expected) =>
        Assert.AreEqual(expected, ManagedPath.FileName(kind, At, "My Note", attempt));

    [TestMethod, TestCategory("Unit")]
    public void FileName_UsesUntitled_WhenTheTextLeavesNothing() =>
        Assert.AreEqual("note-20261123-141500-untitled.docx", ManagedPath.FileName(ManagedFileKind.Note, At, "???", 1));

    [TestMethod, TestCategory("Unit")]
    public void RelativeTarget_IsFolderAndFileName() =>
        Assert.AreEqual(@"Files\2026\11\email-20261123-141500-offer.eml",
            ManagedPath.RelativeTarget(ManagedFileKind.Email, At, "Offer", 1));

    [TestMethod, TestCategory("Unit")]
    [DataRow(ManagedFileKind.Note, "My Note", 1)]
    [DataRow(ManagedFileKind.Email, "RE: Rechnung März", 4)]
    [DataRow(ManagedFileKind.Email, "", 1)]
    [DataRow(ManagedFileKind.Note, "CON", 1)]
    public void RelativeTarget_IsAManagedFile(ManagedFileKind kind, string text, int attempt)
    {
        var target = ManagedPath.RelativeTarget(kind, At, text, attempt);

        var result = TargetClassifier.Classify(target);

        Assert.AreEqual(TargetKind.ManagedFile, result.Kind, target);
        Assert.IsTrue(ManagedPath.TryResolve(Data, target, out var full));
        Assert.AreEqual(Data + "\\" + target, full);
    }

    // ----- the managed files of an ITEM (Delete or Archive ITEM 3a.2, Additional Information: each file is listed once) -----

    private static Link L(string caption, string target) => new() { Caption = caption, Target = target };

    [TestMethod, TestCategory("Unit")]
    public void ManagedFilesOf_ListsEachFileOnce_WithTheCaptionOfItsFirstLink()
    {
        var files = ManagedPath.ManagedFilesOf(
        [
            L("Mail", @"Files\2026\11\email-x.eml"),
            L("Site", "https://e.com"),
            L("Mail again", "files/2026/11/email-x.eml"),
        ]);

        Assert.AreEqual(1, files.Count);
        Assert.AreEqual(new ManagedLinkFile(@"Files\2026\11\email-x.eml", "email-x.eml", "Mail"), files[0]);
    }

    [TestMethod, TestCategory("Unit")]
    public void ManagedFilesOf_KeepsTheOrderOfTheFirstLinks_AndIgnoresEveryOtherTarget()
    {
        var files = ManagedPath.ManagedFilesOf(
        [
            L("Docs", @"C:\docs\a.docx"),
            L("Note", @"Files\2026\11\note-b.docx"),
            L("Share", @"\\server\share\x.txt"),
            L("Mail", @"Files\2026\10\email-a.eml"),
            L("Outside", @"..\settings.yaml"),
            L("Folder", "Files"),
            L("Address", "mailto:someone@example.com"),
            L("Note again", @" Files\2026\11\.\NOTE-B.docx "),
        ]);

        CollectionAssert.AreEqual(
            new[]
            {
                new ManagedLinkFile(@"Files\2026\11\note-b.docx", "note-b.docx", "Note"),
                new ManagedLinkFile(@"Files\2026\10\email-a.eml", "email-a.eml", "Mail"),
            },
            files.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void ManagedFilesOf_IsEmpty_ForNoLinksOrNoManagedLink()
    {
        Assert.AreEqual(0, ManagedPath.ManagedFilesOf([]).Count);
        Assert.AreEqual(0, ManagedPath.ManagedFilesOf([L("Site", "https://e.com"), L("Docs", @"C:\docs")]).Count);
    }
}
