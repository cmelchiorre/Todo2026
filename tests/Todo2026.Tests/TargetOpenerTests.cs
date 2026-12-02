using System.ComponentModel;
using System.IO;
using Todo2026.App.Services;
using Todo2026.App.Services.Links;
using Todo2026.App.ViewModels.Dialogs;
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

    // D-30, Phase 5 review IN-01 (05-SECURITY R-1): a junction inside Files\ that leads to another folder inside Files\ is fine,
    // and the launcher receives the final path that passed the containment check, not the text path.
    [TestMethod, TestCategory("Unit")]
    public async Task AManagedTargetThroughAJunctionInsideFiles_IsStartedAtItsFinalPath()
    {
        using var rig = new Rig();
        var real = rig.File("Files", "2026", "real", "a.txt");
        var junction = rig.Combine("Files", "2026", "via");
        if (!Junction.TryCreate(junction, Path.GetDirectoryName(real)!))
        {
            Assert.Inconclusive("A directory junction could not be created in the temp folder.");
        }

        try
        {
            var outcome = await rig.Opener.OpenAsync(@"Files\2026\via\a.txt");

            Assert.AreEqual(OpenOutcome.Launched, outcome);
            Assert.AreEqual(real, string.Join("|", rig.Launcher.Started), "the final path, not Files\\2026\\via\\a.txt");
            Assert.AreEqual(0, rig.Notifications.Items.Count);
        }
        finally
        {
            Junction.Remove(junction);
        }
    }

    // A local (not managed) file keeps being started with its full path: the final path only replaces the text of managed targets.
    [TestMethod, TestCategory("Unit")]
    public async Task ALocalFile_IsStillStartedWithItsFullPath()
    {
        using var rig = new Rig();
        var file = rig.File("local", "a.txt");

        var outcome = await rig.Opener.OpenAsync(file);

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

    // ----- Plan 05-16: the "Open this file?" confirmation for a file that runs code (Open LINK 3d; D-01, D-17) -----

    // Open LINK 3d tracer: an existing setup.EXE with a handler asks first. The dialog names the file, its confirm button is
    // "Open" and Cancel has the initial focus; nothing is started before the answer. D-30 (IN-04): the association was already
    // checked once before the question, so the USER is never asked about a file that cannot be opened.
    [TestMethod, TestCategory("Unit")]
    public async Task AFileThatRunsCode_AsksFirst_NamingTheFile_WithCancelFocused()
    {
        using var rig = new Rig();
        var file = rig.File("tools", "setup.EXE");
        var shown = ConfirmationShown(rig.Dialogs);

        var opening = rig.Opener.OpenAsync(file);
        var dialog = await shown.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual("Open this file?", dialog.Heading);
        StringAssert.Contains(dialog.Message, "setup.EXE");
        Assert.AreEqual("Open", dialog.ConfirmLabel);
        Assert.IsTrue(dialog.FocusCancelFirst, "Cancel has the initial focus (D-17)");
        Assert.IsFalse(opening.IsCompleted, "the opener waits for the answer");
        rig.AssertNothingStarted();
        Assert.AreEqual(".EXE", string.Join("|", rig.Associations.Queries), "the association is checked once, before the question");

        dialog.CancelCommand.Execute(null);
        await opening.WaitAsync(TimeSpan.FromSeconds(10));
    }

    // Open LINK 3d: Cancel (and Esc or any dismissal, which complete the same way) starts nothing and shows no notice.
    [TestMethod, TestCategory("Unit")]
    public async Task AFileThatRunsCode_Cancelled_StartsNothing()
    {
        using var rig = new Rig();
        var file = rig.File("tools", "setup.EXE");
        var shown = ConfirmationShown(rig.Dialogs);

        var opening = rig.Opener.OpenAsync(file);
        (await shown.WaitAsync(TimeSpan.FromSeconds(10))).CancelCommand.Execute(null);
        var outcome = await opening.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(OpenOutcome.Cancelled, outcome);
        rig.AssertNothingStarted();
        Assert.AreEqual(".EXE", string.Join("|", rig.Associations.Queries), "asked once, before the question");
        Assert.AreEqual(0, rig.Notifications.Items.Count, "a cancel is no failure");
        Assert.IsNull(rig.Dialogs.Current, "the dialog is closed");
    }

    // Open LINK 3d: Open starts the confirmed full path once; the association was asked once, before the question.
    [TestMethod, TestCategory("Unit")]
    public async Task AFileThatRunsCode_Confirmed_IsStartedOnce()
    {
        using var rig = new Rig();
        var file = rig.File("tools", "setup.EXE");
        var shown = ConfirmationShown(rig.Dialogs);

        var opening = rig.Opener.OpenAsync(file);
        (await shown.WaitAsync(TimeSpan.FromSeconds(10))).ConfirmCommand.Execute(null);
        var outcome = await opening.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.AreEqual(".EXE", string.Join("|", rig.Associations.Queries));
        Assert.AreEqual(file, string.Join("|", rig.Launcher.Started));
        Assert.AreEqual(0, rig.Notifications.Items.Count);
    }

    // D-30, Phase 5 review IN-04 (USER decision): a shortcut asks like any file that runs code, and once confirmed it is handed
    // to the shell, which resolves it, without the association query (there is none for .lnk: 0x80070483).
    [TestMethod, TestCategory("Unit")]
    public async Task AShortcut_AsksFirst_ThenIsStartedThroughTheShell_WithoutAnAssociationQuery()
    {
        using var rig = new Rig();
        rig.Associations.Missing.Add(".lnk");
        var file = rig.File("desk", "Report.lnk");
        var shown = ConfirmationShown(rig.Dialogs);

        var opening = rig.Opener.OpenAsync(file);
        var dialog = await shown.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual("Open this file?", dialog.Heading);
        StringAssert.Contains(dialog.Message, "Report.lnk");
        Assert.IsTrue(dialog.FocusCancelFirst, "Cancel has the initial focus (D-17)");
        rig.AssertNothingStarted();

        dialog.ConfirmCommand.Execute(null);
        var outcome = await opening.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.AreEqual(file, string.Join("|", rig.Launcher.Started));
        Assert.AreEqual(0, rig.Associations.Queries.Count, "the shell resolves a shortcut: it is never asked about .lnk");
        Assert.AreEqual(0, rig.Notifications.Items.Count, "no 'No application is associated with .lnk files.'");
    }

    // The same shortcut with the dialog cancelled starts nothing and says nothing.
    [TestMethod, TestCategory("Unit")]
    public async Task AShortcut_Cancelled_StartsNothing()
    {
        using var rig = new Rig();
        rig.Associations.Missing.Add(".lnk");
        var file = rig.File("desk", "Report.lnk");
        var shown = ConfirmationShown(rig.Dialogs);

        var opening = rig.Opener.OpenAsync(file);
        (await shown.WaitAsync(TimeSpan.FromSeconds(10))).CancelCommand.Execute(null);
        var outcome = await opening.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(OpenOutcome.Cancelled, outcome);
        rig.AssertNothingStarted();
        Assert.AreEqual(0, rig.Associations.Queries.Count);
        Assert.AreEqual(0, rig.Notifications.Items.Count);
    }

    // D-30, Phase 5 review IN-04 (second half): a file that runs code but has no application (.hta on the development machine)
    // is reported without a question: nothing asks and then fails.
    [TestMethod, TestCategory("Unit")]
    public async Task AFileThatRunsCode_WithoutAHandler_ShowsTheNotice_WithoutAsking()
    {
        using var rig = new Rig();
        rig.Associations.Missing.Add(".hta");
        var file = rig.File("tools", "tool.hta");
        var asked = false;
        rig.Dialogs.PropertyChanged += (_, _) => asked |= rig.Dialogs.Current is not null;

        var outcome = await rig.Opener.OpenAsync(file).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(OpenOutcome.NoApplication, outcome);
        Assert.IsFalse(asked, "the USER is never asked about a file that cannot be opened");
        Assert.AreEqual(".hta", string.Join("|", rig.Associations.Queries));
        rig.AssertNothingStarted();
        rig.AssertOneNotice("No application is associated with .hta files.");
    }

    // The same order for a program with a handler: it asks first and starts only after the confirmation (Open LINK 3d unchanged).
    [TestMethod, TestCategory("Unit")]
    public async Task AFileThatRunsCode_WithAHandler_AsksFirst_ThenIsStartedAfterTheConfirmation()
    {
        using var rig = new Rig();
        var file = rig.File("tools", "run.cmd");
        var shown = ConfirmationShown(rig.Dialogs);

        var opening = rig.Opener.OpenAsync(file);
        var dialog = await shown.WaitAsync(TimeSpan.FromSeconds(10));
        rig.AssertNothingStarted();
        dialog.ConfirmCommand.Execute(null);
        var outcome = await opening.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.AreEqual(file, string.Join("|", rig.Launcher.Started));
        Assert.AreEqual(0, rig.Notifications.Items.Count);
    }

    // D-01, Open LINK 2a before 3d: a missing program is Missing, without ever asking.
    [TestMethod, TestCategory("Unit")]
    public async Task AMissingFileThatWouldRunCode_IsMissing_WithoutAsking()
    {
        using var rig = new Rig();
        var missing = rig.Combine("tools", "setup.exe");
        var asked = false;
        rig.Dialogs.PropertyChanged += (_, _) => asked |= rig.Dialogs.Current is not null;

        var outcome = await rig.Opener.OpenAsync(missing).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(OpenOutcome.Missing, outcome);
        Assert.IsFalse(asked, "the existence check comes first");
        rig.AssertNothingStarted();
        rig.AssertOneNotice($"The file or folder does not exist: {missing}.");
    }

    // D-17: a folder never asks, also one named like a program.
    [TestMethod, TestCategory("Unit")]
    public async Task AFolderNamedLikeAProgram_OpensWithoutAsking()
    {
        using var rig = new Rig();
        var folder = rig.Combine("tools.exe");
        Directory.CreateDirectory(folder);
        var asked = false;
        rig.Dialogs.PropertyChanged += (_, _) => asked |= rig.Dialogs.Current is not null;

        var outcome = await rig.Opener.OpenAsync(folder).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.IsFalse(asked, "no confirmation for a folder");
        Assert.AreEqual(folder, string.Join("|", rig.Launcher.Started));
    }

    // A file whose type does not run code opens without asking (a.exe.txt is a text file).
    [TestMethod, TestCategory("Unit")]
    public async Task AFileWhoseLastExtensionDoesNotRunCode_OpensWithoutAsking()
    {
        using var rig = new Rig();
        var file = rig.File("a.exe.txt");
        var asked = false;
        rig.Dialogs.PropertyChanged += (_, _) => asked |= rig.Dialogs.Current is not null;

        var outcome = await rig.Opener.OpenAsync(file).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(OpenOutcome.Launched, outcome);
        Assert.IsFalse(asked);
    }

    // ITEM-18 concurrency edge: a dialog that opened on the UI thread while the worker checked the file is never stacked on: the
    // opener returns Cancelled without asking and starts nothing. A queue stands in for the UI thread, so the other dialog opens
    // exactly between the worker checks and the continuation that would ask.
    [TestMethod, TestCategory("Unit")]
    public void ADialogOpenedDuringTheChecks_IsNotStackedOn_AndNothingStarts()
    {
        using var rig = new Rig();
        var file = rig.File("tools", "setup.EXE");
        var other = new ConfirmationDialogViewModel("Other", "Another dialog.", "OK");
        var ui = new QueueContext();
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(ui);
        try
        {
            var opening = rig.Opener.OpenAsync(file);
            var afterChecks = ui.Next();
            _ = rig.Dialogs.ShowAsync(other); // the USER opened another dialog while the worker checked the file
            afterChecks();
            while (!opening.IsCompleted)
            {
                ui.Next()();
            }

            Assert.AreEqual(OpenOutcome.Cancelled, opening.Result);
            Assert.AreSame(other, rig.Dialogs.Current, "the other dialog stays the only one");
            rig.AssertNothingStarted();
            Assert.AreEqual(0, rig.Notifications.Items.Count);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
            other.CancelCommand.Execute(null);
        }
    }

    // A single-threaded stand-in for the UI thread: continuations posted to it run only when the test takes them.
    private sealed class QueueContext : SynchronizationContext
    {
        private readonly System.Collections.Concurrent.ConcurrentQueue<Action> _work = new();

        public override void Post(SendOrPostCallback d, object? state) => _work.Enqueue(() => d(state));

        // Waits (on the test thread) for the next posted continuation; the worker posts it when its checks are done.
        public Action Next()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (clock.Elapsed < TimeSpan.FromSeconds(10))
            {
                if (_work.TryDequeue(out var work))
                {
                    return work;
                }

                Thread.Sleep(1);
            }

            throw new AssertFailedException("no continuation was posted");
        }
    }

    // Completes with the first confirmation the host shows. The continuation runs asynchronously, so the test answers the dialog
    // after ShowAsync has returned, never from inside the host's change notification.
    private static Task<ConfirmationDialogViewModel> ConfirmationShown(DialogHost dialogs)
    {
        var shown = new TaskCompletionSource<ConfirmationDialogViewModel>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DialogHost.Current) && dialogs.Current is ConfirmationDialogViewModel dialog)
            {
                dialogs.PropertyChanged -= OnChanged;
                shown.TrySetResult(dialog);
            }
        }

        dialogs.PropertyChanged += OnChanged;
        return shown.Task;
    }
}
