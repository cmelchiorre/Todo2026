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
}
