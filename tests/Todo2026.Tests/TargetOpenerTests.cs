using System.ComponentModel;
using System.IO;
using Todo2026.App.Services;
using Todo2026.App.Services.Links;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Opening a stored target (Open LINK; ITEM-18, INTEG-01, D-01, D-04, D-17). The opener classifies the text, checks what it points
// to and only then hands it to the shell; every refusal or failure is the three-part notice. Nothing is ever launched: the
// launcher and the association query are fakes.
[TestClass]
public sealed class TargetOpenerTests
{
    private const string NoticeTitle = "The link could not be opened";
    private const string Unchanged = " Your data is unchanged.";

    // One opener over fakes and a temp folder as the Data Path.
    private sealed class Rig : IDisposable
    {
        private readonly TempFolder _folder = new();

        public Rig()
        {
            Opener = new TargetOpener(Launcher, Associations, Dialogs, Notifications, _folder.Path);
        }

        public FakeTargetLauncher Launcher { get; } = new();

        public FakeFileAssociation Associations { get; } = new();

        public DialogHost Dialogs { get; } = new();

        public NotificationCenter Notifications { get; } = new();

        public TargetOpener Opener { get; }

        public string DataPath => _folder.Path;

        public string Combine(params string[] parts) => _folder.Combine(parts);

        // Creates the file (and its folders) and returns its full path.
        public string File(params string[] parts)
        {
            var path = Combine(parts);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            System.IO.File.WriteAllText(path, "x");
            return path;
        }

        public void AssertOneNotice(string cause)
        {
            Assert.AreEqual(1, Notifications.Items.Count, "exactly one notice");
            Assert.AreEqual(NoticeTitle, Notifications.Items[0].Title);
            Assert.AreEqual(cause + Unchanged, Notifications.Items[0].Detail);
        }

        public void AssertNothingStarted() =>
            Assert.AreEqual(0, Launcher.Started.Count, $"nothing is launched: {string.Join(", ", Launcher.Started)}");

        public void Dispose() => _folder.Dispose();
    }

    // ----- Task 1: web addresses and refused schemes -----

    // ITEM-18 tracer: an http or https address is handed to the shell exactly as stored, without an association query (the
    // default browser always handles them), and no notice appears.
    [TestMethod, TestCategory("Unit")]
    [DataRow("https://example.com")]
    [DataRow("http://example.com/a?b=c#d")]
    [DataRow("HTTPS://EXAMPLE.COM/Path")]
    public async Task AWebAddress_IsStartedAsStored_WithoutAnAssociationQuery(string target)
    {
        using var rig = new Rig();

        var outcome = await rig.Opener.OpenAsync(target);

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.AreEqual(target, string.Join("|", rig.Launcher.Started));
        Assert.AreEqual(0, rig.Associations.Queries.Count, "http and https need no pre-check");
        Assert.AreEqual(0, rig.Notifications.Items.Count);
    }

    // D-17: a mailto address is a non-web address: the association of the protocol "mailto" is asked first.
    [TestMethod, TestCategory("Unit")]
    public async Task AMailAddress_WithAHandler_IsStartedAfterTheQuery()
    {
        using var rig = new Rig();

        var outcome = await rig.Opener.OpenAsync("mailto:a@b.c?subject=Hi");

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.AreEqual("mailto", string.Join("|", rig.Associations.Queries));
        Assert.AreEqual("mailto:a@b.c?subject=Hi", string.Join("|", rig.Launcher.Started));
        Assert.AreEqual(0, rig.Notifications.Items.Count);
    }

    // D-17, research F1: without a mail application nothing is launched (the shell would show "Open with") and the notice says so.
    [TestMethod, TestCategory("Unit")]
    public async Task AMailAddress_WithoutAHandler_ShowsTheNotice_AndLaunchesNothing()
    {
        using var rig = new Rig();
        rig.Associations.Missing.Add("mailto");

        var outcome = await rig.Opener.OpenAsync("mailto:a@b.c");

        Assert.AreEqual(OpenOutcome.NoApplication, outcome);
        rig.AssertNothingStarted();
        rig.AssertOneNotice("No application is set up for mailto addresses.");
    }

    // D-01, T-5-11: the open-time classification is authoritative (stored data can be replaced, D-02). A refused target never
    // reaches the shell and is never asked about.
    [TestMethod, TestCategory("Unit")]
    [DataRow("javascript:alert(1)", TargetClassifier.SchemeNotAllowed)]
    [DataRow("ms-msdt:/id PCWDiagnostic", TargetClassifier.SchemeNotAllowed)]
    [DataRow("search-ms:query=x", TargetClassifier.SchemeNotAllowed)]
    [DataRow("vbscript:msgbox(1)", TargetClassifier.SchemeNotAllowed)]
    [DataRow("foo-nonexistent://x", TargetClassifier.SchemeNotAllowed)]
    [DataRow(@"..\..\Windows\notepad.exe", TargetClassifier.OutsideManagedFiles)]
    [DataRow(@"\\?\C:\Windows\notepad.exe", TargetClassifier.NotAFullPath)]
    [DataRow("", TargetClassifier.Empty)]
    public async Task ARefusedTarget_ShowsTheNoticeWithTheReason_AndLaunchesNothing(string target, string reason)
    {
        using var rig = new Rig();

        var outcome = await rig.Opener.OpenAsync(target);

        Assert.AreEqual(OpenOutcome.Refused, outcome);
        rig.AssertNothingStarted();
        Assert.AreEqual(0, rig.Associations.Queries.Count, "a refused target is never asked about");
        rig.AssertOneNotice(reason);
    }

    // D-04, Open LINK 3b: a launch that throws becomes the notice with the plain cause, never an unhandled error.
    [TestMethod, TestCategory("Unit")]
    public async Task AWebLaunchThatThrows_ShowsThePlainCause()
    {
        using var rig = new Rig();
        var failure = new Win32Exception(2, "The system cannot find the file specified.");
        rig.Launcher.ThrowOnStart = failure;

        var outcome = await rig.Opener.OpenAsync("https://example.com");

        Assert.AreEqual(OpenOutcome.Failed, outcome);
        rig.AssertNothingStarted();
        rig.AssertOneNotice(StoreFailure.Describe(failure));
    }

    // InvalidOperationException (an empty name, research Pattern 5) is a launch failure like any other.
    [TestMethod, TestCategory("Unit")]
    public async Task ALaunchThatThrowsInvalidOperation_IsAFailure()
    {
        using var rig = new Rig();
        rig.Launcher.ThrowOnStart = new InvalidOperationException("Cannot start process because a file name has not been provided.");

        var outcome = await rig.Opener.OpenAsync("mailto:a@b.c");

        Assert.AreEqual(OpenOutcome.Failed, outcome);
        Assert.AreEqual(1, rig.Notifications.Items.Count);
    }

    // ----- Task 2: local and managed files and folders -----

    // D-01, D-17: an existing local file whose type has an application is started with its full path, after the association
    // query for its extension.
    [TestMethod, TestCategory("Unit")]
    public async Task AnExistingLocalFile_WithAHandler_IsStartedWithItsFullPath()
    {
        using var rig = new Rig();
        var file = rig.File("docs", "a b.txt");

        var outcome = await rig.Opener.OpenAsync(file);

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.AreEqual(".txt", string.Join("|", rig.Associations.Queries));
        Assert.AreEqual(file, string.Join("|", rig.Launcher.Started));
        Assert.AreEqual(0, rig.Notifications.Items.Count);
    }

    // The other spellings of a complete path open the same file: forward slashes and a file: URI (decoded by the classifier).
    [TestMethod, TestCategory("Unit")]
    [DataRow("slashes")]
    [DataRow("uri")]
    public async Task OtherSpellingsOfALocalPath_StartTheFullPath(string spelling)
    {
        using var rig = new Rig();
        var file = rig.File("docs", "a b.txt");
        var target = spelling == "uri" ? new Uri(file).AbsoluteUri : file.Replace('\\', '/');

        var outcome = await rig.Opener.OpenAsync(target);

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.AreEqual(file, string.Join("|", rig.Launcher.Started));
    }

    // Open LINK 2a: a file or folder that does not exist is never launched; the notice names the path.
    [TestMethod, TestCategory("Unit")]
    public async Task AMissingFileOrFolder_ShowsTheNotice_AndLaunchesNothing()
    {
        using var rig = new Rig();
        var missing = rig.Combine("gone", "a.txt");

        var outcome = await rig.Opener.OpenAsync(missing);

        Assert.AreEqual(OpenOutcome.Missing, outcome);
        rig.AssertNothingStarted();
        Assert.AreEqual(0, rig.Associations.Queries.Count);
        rig.AssertOneNotice($"The file or folder does not exist: {missing}.");
    }

    // D-17: a folder opens in the shell's default handler without an association query, even one named like a program.
    [TestMethod, TestCategory("Unit")]
    [DataRow("Projects")]
    [DataRow("x.exe")]
    public async Task AnExistingFolder_IsStartedWithoutAnAssociationQuery(string name)
    {
        using var rig = new Rig();
        var folder = rig.Combine(name);
        Directory.CreateDirectory(folder);

        var outcome = await rig.Opener.OpenAsync(folder);

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.AreEqual(folder, string.Join("|", rig.Launcher.Started));
        Assert.AreEqual(0, rig.Associations.Queries.Count, "folders need no association");
        Assert.IsNull(rig.Dialogs.Current, "no confirmation for a folder");
    }

    // Open LINK 3a, research F1: without an application for the extension nothing is launched (the shell would show "Open with").
    [TestMethod, TestCategory("Unit")]
    public async Task AFileWithoutAHandler_ShowsTheNotice_AndLaunchesNothing()
    {
        using var rig = new Rig();
        rig.Associations.Missing.Add(".zzz9");
        var file = rig.File("x.zzz9");

        var outcome = await rig.Opener.OpenAsync(file);

        Assert.AreEqual(OpenOutcome.NoApplication, outcome);
        Assert.AreEqual(".zzz9", string.Join("|", rig.Associations.Queries));
        rig.AssertNothingStarted();
        rig.AssertOneNotice("No application is associated with .zzz9 files.");
    }

    // A file without an extension has no association at all: the same alternate flow.
    [TestMethod, TestCategory("Unit")]
    public async Task AFileWithoutAnExtension_IsTreatedAsHavingNoApplication()
    {
        using var rig = new Rig();
        var file = rig.File("README");

        var outcome = await rig.Opener.OpenAsync(file);

        Assert.AreEqual(OpenOutcome.NoApplication, outcome);
        rig.AssertNothingStarted();
        rig.AssertOneNotice("No application is associated with files without an extension.");
    }

    // D-01: a managed relative target is resolved against the Data Path, checked and started with its full path.
    [TestMethod, TestCategory("Unit")]
    public async Task AManagedTarget_IsResolvedAgainstTheDataPath_AndStarted()
    {
        using var rig = new Rig();
        var file = rig.File("Files", "2026", "11", "note-20261123-141500-a.docx");

        var outcome = await rig.Opener.OpenAsync(@"Files\2026\11\note-20261123-141500-a.docx");

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.AreEqual(".docx", string.Join("|", rig.Associations.Queries));
        Assert.AreEqual(file, string.Join("|", rig.Launcher.Started));
    }

    // Open LINK 2a for a managed file that was removed from Files\.
    [TestMethod, TestCategory("Unit")]
    public async Task AMissingManagedTarget_ShowsTheNotice_WithItsFullPath()
    {
        using var rig = new Rig();

        var outcome = await rig.Opener.OpenAsync(@"Files\2026\11\email-x.eml");

        Assert.AreEqual(OpenOutcome.Missing, outcome);
        rig.AssertNothingStarted();
        rig.AssertOneNotice($"The file or folder does not exist: {rig.Combine("Files", "2026", "11", "email-x.eml")}.");
    }

    // Open LINK 3c, T-5-12: with Files\2026\junc a junction to a folder outside the Data Path, a managed target through it passes
    // the text test but its final path lies outside Files\: it is refused and nothing is launched. The junction itself (a
    // folder) is refused the same way.
    [TestMethod, TestCategory("Unit")]
    [DataRow(@"Files\2026\junc\x.txt")]
    [DataRow(@"Files\2026\junc")]
    public async Task AManagedTargetThroughAJunctionOutsideFiles_IsRefused(string target)
    {
        using var rig = new Rig();
        using var outside = new TempFolder();
        File.WriteAllText(outside.Combine("x.txt"), "x");
        Directory.CreateDirectory(rig.Combine("Files", "2026"));
        var junction = rig.Combine("Files", "2026", "junc");
        if (!Junction.TryCreate(junction, outside.Path))
        {
            Assert.Inconclusive("A directory junction could not be created in the temp folder.");
        }

        try
        {
            Assert.IsTrue(File.Exists(rig.Combine("Files", "2026", "junc", "x.txt")), "the junction leads to the outside file");

            var outcome = await rig.Opener.OpenAsync(target);

            Assert.AreEqual(OpenOutcome.Refused, outcome);
            rig.AssertNothingStarted();
            Assert.AreEqual(0, rig.Associations.Queries.Count);
            rig.AssertOneNotice(TargetClassifier.OutsideManagedFiles);
        }
        finally
        {
            Junction.Remove(junction);
        }
    }

    // A real folder inside Files\ is still inside: the final-path check does not refuse ordinary managed files in subfolders.
    [TestMethod, TestCategory("Unit")]
    public async Task AManagedTargetInARealSubfolder_IsNotRefused()
    {
        using var rig = new Rig();
        var file = rig.File("Files", "2026", "real", "x.txt");

        var outcome = await rig.Opener.OpenAsync(@"Files\2026\real\x.txt");

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.AreEqual(file, string.Join("|", rig.Launcher.Started));
    }

    // Open LINK 3b for a file: the launcher throws, the notice carries the plain cause.
    [TestMethod, TestCategory("Unit")]
    public async Task AFileLaunchThatThrows_ShowsThePlainCause()
    {
        using var rig = new Rig();
        var file = rig.File("a.pdf");
        var failure = new Win32Exception(5, "Access is denied.");
        rig.Launcher.ThrowOnStart = failure;

        var outcome = await rig.Opener.OpenAsync(file);

        Assert.AreEqual(OpenOutcome.Failed, outcome);
        rig.AssertOneNotice(StoreFailure.Describe(failure));
    }
}
