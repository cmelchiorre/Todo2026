using Todo2026.Core.Links;

namespace Todo2026.Tests;

// What a stored or typed target is (D-01, D-02, D-17; Open LINK 3, 3c; research Pattern 5 and Pitfall 5): the decision is by the
// shape of the trimmed text, never by Uri.Scheme (a drive letter parses as the file scheme). Every row names one pitfall.
[TestClass]
public sealed class TargetClassifierTests
{
    // ----- accepted targets: kind, the path the opener uses, the lower-case scheme of an address -----

    [TestMethod, TestCategory("Unit")]
    [DataRow("http://example.com", "http://example.com", "http", DisplayName = "plain http")]
    [DataRow("HTTPS://EXAMPLE.COM", "HTTPS://EXAMPLE.COM", "https", DisplayName = "upper-case https, scheme lower-cased")]
    [DataRow("https://example.com/a?b=1#c", "https://example.com/a?b=1#c", "https", DisplayName = "https with query and fragment")]
    [DataRow("mailto:a@b.c?subject=x", "mailto:a@b.c?subject=x", "mailto", DisplayName = "mailto with a subject")]
    [DataRow("  https://example.com  ", "https://example.com", "https", DisplayName = "surrounding white space is trimmed")]
    public void Classify_GivesAWebAddress_ForHttpHttpsAndMailto(string target, string path, string scheme)
    {
        var result = TargetClassifier.Classify(target);

        Assert.AreEqual(TargetKind.WebAddress, result.Kind, target);
        Assert.AreEqual(path, result.Path);
        Assert.AreEqual(scheme, result.Scheme);
        Assert.IsNull(result.RefusalReason);
        Assert.IsTrue(TargetClassifier.IsAcceptable(target));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(@"C:\x y\a.txt", @"C:\x y\a.txt", DisplayName = "drive path with a space (parses as file: but is a path)")]
    [DataRow("c:/x/a.txt", "c:/x/a.txt", DisplayName = "drive path with forward slashes")]
    [DataRow(@"C:\My Docs\a b.docx", @"C:\My Docs\a b.docx", DisplayName = "the Phase 4 spaced target")]
    [DataRow(@"\\server\share\a.txt", @"\\server\share\a.txt", DisplayName = "UNC path")]
    [DataRow(@"\\server\share\x y.txt", @"\\server\share\x y.txt", DisplayName = "the Phase 4 UNC target")]
    [DataRow("//server/share/a.txt", "//server/share/a.txt", DisplayName = "UNC path with forward slashes")]
    [DataRow("file:///C:/x%20y/a.txt", @"C:\x y\a.txt", DisplayName = "file URI, decoded to its local path")]
    [DataRow("FILE://server/share/a.txt", @"\\server\share\a.txt", DisplayName = "upper-case file URI to a share")]
    [DataRow("\tC:\\x\\a.txt  ", @"C:\x\a.txt", DisplayName = "a trimmed drive path")]
    public void Classify_GivesALocalPath_ForCompletePathsAndFileUris(string target, string path)
    {
        var result = TargetClassifier.Classify(target);

        Assert.AreEqual(TargetKind.LocalPath, result.Kind, target);
        Assert.AreEqual(path, result.Path);
        Assert.IsNull(result.Scheme);
        Assert.IsNull(result.RefusalReason);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(@"Files\2026\11\a.eml", DisplayName = "managed email copy")]
    [DataRow("Files/2026/11/a.eml", DisplayName = "managed, forward slashes")]
    [DataRow(@"files\2026\11\A.EML", DisplayName = "managed, other case")]
    [DataRow(@"Files\2026\11\note-1.docx", DisplayName = "the Phase 4 relative target")]
    [DataRow(@"Files\2026\11\a.eml.", DisplayName = "managed, trailing dot (Win32 strips it)")]
    public void Classify_GivesAManagedFile_ForARelativePathInsideTheFilesFolder(string target)
    {
        var result = TargetClassifier.Classify(target);

        Assert.AreEqual(TargetKind.ManagedFile, result.Kind, target);
        Assert.AreEqual(target, result.Path, "a managed target keeps its relative text; the store resolves it");
        Assert.IsNull(result.RefusalReason);
    }

    // ----- refused targets: each carries a plain reason -----

    [TestMethod, TestCategory("Unit")]
    [DataRow("", TargetClassifier.Empty, DisplayName = "empty")]
    [DataRow("   ", TargetClassifier.Empty, DisplayName = "white space only")]
    [DataRow("javascript:alert(1)", TargetClassifier.SchemeNotAllowed, DisplayName = "javascript scheme")]
    [DataRow("JAVASCRIPT:alert(1)", TargetClassifier.SchemeNotAllowed, DisplayName = "javascript scheme, upper case")]
    [DataRow("vbscript:x", TargetClassifier.SchemeNotAllowed, DisplayName = "vbscript scheme")]
    [DataRow("ms-msdt:x", TargetClassifier.SchemeNotAllowed, DisplayName = "ms-msdt protocol (Follina)")]
    [DataRow("search-ms:x", TargetClassifier.SchemeNotAllowed, DisplayName = "search-ms protocol")]
    [DataRow("data:text/plain,x", TargetClassifier.SchemeNotAllowed, DisplayName = "data scheme")]
    [DataRow("tel:123", TargetClassifier.SchemeNotAllowed, DisplayName = "tel scheme")]
    [DataRow("foo-nonexistent://x", TargetClassifier.SchemeNotAllowed, DisplayName = "unknown custom protocol")]
    [DataRow("https:example.com", TargetClassifier.SchemeNotAllowed, DisplayName = "https without slashes (not well formed)")]
    [DataRow("http://", TargetClassifier.SchemeNotAllowed, DisplayName = "http without a host")]
    [DataRow("https://", TargetClassifier.SchemeNotAllowed, DisplayName = "https without a host")]
    [DataRow("mailto:", TargetClassifier.SchemeNotAllowed, DisplayName = "mailto without an address")]
    [DataRow("mailto:?subject=x", TargetClassifier.SchemeNotAllowed, DisplayName = "mailto with a subject only")]
    [DataRow("a:b", TargetClassifier.NotAFullPath, DisplayName = "one letter and a colon (drive-relative)")]
    [DataRow(@"C:Windows\x", TargetClassifier.NotAFullPath, DisplayName = "drive-relative path")]
    [DataRow(@"\Windows\x", TargetClassifier.NotAFullPath, DisplayName = "rooted path without a drive")]
    [DataRow(@"\\?\C:\x", TargetClassifier.NotAFullPath, DisplayName = "device path \\?\\")]
    [DataRow(@"\\.\C:\x", TargetClassifier.NotAFullPath, DisplayName = "device path \\.\\")]
    [DataRow("//?/C:/x", TargetClassifier.NotAFullPath, DisplayName = "device path //?/")]
    [DataRow("//./C:/x", TargetClassifier.NotAFullPath, DisplayName = "device path //./")]
    [DataRow(@"\??\C:\x", TargetClassifier.NotAFullPath, DisplayName = "NT object path \\??\\")]
    [DataRow(@"\/?\C:\Windows\notepad.exe", TargetClassifier.NotAFullPath, DisplayName = "mixed separators \\/?\\ (WR-01)")]
    [DataRow(@"/\?\C:\x", TargetClassifier.NotAFullPath, DisplayName = "mixed separators /\\?\\ (WR-01)")]
    [DataRow(@"//?\C:\x", TargetClassifier.NotAFullPath, DisplayName = "mixed separators //?\\ (WR-01)")]
    [DataRow(@"\\?/C:/x", TargetClassifier.NotAFullPath, DisplayName = "mixed separators \\\\?/ (WR-01)")]
    [DataRow(@"\/.\C:\x", TargetClassifier.NotAFullPath, DisplayName = "mixed separators \\/.\\ (WR-01)")]
    [DataRow(@"/\.\C:\x", TargetClassifier.NotAFullPath, DisplayName = "mixed separators /\\.\\ (WR-01)")]
    [DataRow(@"//.\C:\x", TargetClassifier.NotAFullPath, DisplayName = "mixed separators //.\\ (WR-01)")]
    [DataRow(@"\??/C:\x", TargetClassifier.NotAFullPath, DisplayName = "NT object path, mixed separators \\??/ (WR-01)")]
    [DataRow(@"/??\C:\x", TargetClassifier.NotAFullPath, DisplayName = "NT object path, mixed separators /??\\ (WR-01)")]
    [DataRow("/??/C:/x", TargetClassifier.NotAFullPath, DisplayName = "NT object path with slashes /??/ (WR-01)")]
    [DataRow(@"Files\2026\11\a.eml::$DATA", TargetClassifier.NotAFullPath, DisplayName = "alternate data stream")]
    [DataRow("Files", TargetClassifier.OutsideManagedFiles, DisplayName = "the Files folder name itself")]
    [DataRow(@"Files\", TargetClassifier.OutsideManagedFiles, DisplayName = "the Files folder itself")]
    [DataRow(@"Files\.", TargetClassifier.OutsideManagedFiles, DisplayName = "the Files folder through a dot")]
    [DataRow(@"..\..\Windows\x", TargetClassifier.OutsideManagedFiles, DisplayName = "traversal out of the data folder")]
    [DataRow(@"Files\..\settings.yaml", TargetClassifier.OutsideManagedFiles, DisplayName = "traversal out of the Files folder")]
    [DataRow(@"Files2\a.eml", TargetClassifier.OutsideManagedFiles, DisplayName = "a sibling folder with the same prefix")]
    [DataRow("www.example.com", TargetClassifier.OutsideManagedFiles, DisplayName = "web address without a scheme")]
    [DataRow(@"Documents\a.docx", TargetClassifier.OutsideManagedFiles, DisplayName = "relative path outside Files")]
    public void Classify_RefusesEveryOtherTarget_WithAPlainReason(string target, string reason)
    {
        var result = TargetClassifier.Classify(target);

        Assert.AreEqual(TargetKind.Refused, result.Kind, target);
        Assert.IsFalse(string.IsNullOrWhiteSpace(result.RefusalReason), "a refusal carries a reason: " + target);
        Assert.AreEqual(reason, result.RefusalReason, target);
        Assert.IsNull(result.Scheme);
        Assert.IsFalse(TargetClassifier.IsAcceptable(target));
    }

    [TestMethod, TestCategory("Unit")]
    public void Classify_AcceptsANullTarget_AsEmpty()
    {
        var result = TargetClassifier.Classify(null!);

        Assert.AreEqual(TargetKind.Refused, result.Kind);
        Assert.AreEqual(TargetClassifier.Empty, result.RefusalReason);
    }
}
