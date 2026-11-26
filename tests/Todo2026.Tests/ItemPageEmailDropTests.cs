using System.IO;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Services.Drops;
using Todo2026.App.Services.Email;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Links;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// A mail dropped on the Links control (Add LINK to ITEM (Drag and Drop), email: steps 2-5, 4a, 4b, 5a; ITEM-13, D-09, D-21, D-22,
// D-24). The subject is read at the drop, the link dialog shows the read-only Target "Email (saved as an .eml copy)", and only
// Confirm writes the .eml copy into <DataPath>\Files\<YYYY>\<MM>\ and appends the LINK with that relative path.
//
// D-11(1): there is no Outlook on the development machine. The drag is imitated by FakeDataObject over real Outlook-authored .msg
// fixtures (Fixtures/Email/README.md); the real classic-Outlook drag stays UNVERIFIED.
[TestClass]
public sealed class ItemPageEmailDropTests
{
    // The fixture clock is noon of this day, local time UTC (FixedTimeProvider).
    private static readonly DateOnly Today = new(2026, 11, 26);

    internal const string EmailTarget = "Email (saved as an .eml copy)";
    internal const string RtfSubject = "RtfSampleEmail";
    internal const string RtfCopy = @"Files\2026\11\email-20261126-120000-rtfsampleemail.eml";

    private static readonly int[] FirstEntry = [0];
    private static readonly string[] RtfCopyOnly = [RtfCopy];

    internal static byte[] RtfMsg() => EmailConverterTests.Fixture("outlook-rtf.msg");

    internal static LinkDialogViewModel LinkDialog(BacklogFixture fixture) =>
        fixture.Dialogs.Current as LinkDialogViewModel ?? throw new AssertFailedException("The link dialog is not open.");

    internal static ItemPageViewModel NewPage(BacklogFixture fixture) => fixture.NewItemPage(fixture.Seed("Pay rent")[0].Id);

    internal static string FilesFolder(BacklogFixture fixture) => Path.Combine(fixture.DataPath, "Files");

    // Every file under <DataPath>\Files (relative to the Data Path), sorted; empty when the folder does not exist.
    internal static string[] ManagedFiles(BacklogFixture fixture) =>
        Directory.Exists(FilesFolder(fixture))
            ? [.. Directory.EnumerateFiles(FilesFolder(fixture), "*", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(fixture.DataPath, file))
                .Order(StringComparer.Ordinal)]
            : [];

    // ITEM-13 tracer, the reader half: a classic-Outlook-style drag (one virtual "Quarterly report.msg", FileContents for lindex 0 as
    // an IStorage) is acceptable during the drag without reading the mail, and the drop reads it in memory as an Outlook message.
    [TestMethod, TestCategory("Unit")]
    public void Tracer_AClassicOutlookDrag_IsReadInMemoryAsAnOutlookMessage()
    {
        var drag = FakeDataObject.Mail("Quarterly report.msg", RtfMsg());

        Assert.AreEqual(DropCheck.Acceptable, DropReader.Inspect(drag));
        Assert.AreEqual(0, drag.ContentRequests.Count, "the drag feedback never reads the mail");

        var result = DropReader.Read(drag);

        var email = result as DropResult.Email ?? throw new AssertFailedException($"Not an email: {result}");
        Assert.AreEqual("Quarterly report.msg", email.Name);
        Assert.AreEqual(EmailFormat.Msg, email.Format);
        Assert.AreEqual(RtfSubject, new MsgEmailConverter().ReadSubject(email.Bytes, email.Format), "the bytes are the .msg");
        CollectionAssert.AreEqual(FirstEntry, drag.ContentRequests.ToArray(), "FileContents is read once, for lindex 0");
    }

    // ITEM-13 tracer, the page half (D-22): the drop opens the link dialog with the subject as Caption and the read-only Target
    // "Email (saved as an .eml copy)"; Confirm writes email-<stamp>-<slug>.eml into Files\2026\11, appends the LINK with the relative
    // path as the step "Add LINK '<caption>'", and the file joins the page's created files (Discard removes it, plan 05-18).
    [TestMethod, TestCategory("Unit")]
    public async Task Tracer_AMailDrop_BecomesAnEmlCopyInManagedStorage_AndALink()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        var drop = page.DropAsync(FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        var dialog = LinkDialog(fixture);
        Assert.AreEqual("Link", dialog.Heading);
        Assert.AreEqual(RtfSubject, dialog.Caption);
        Assert.AreEqual(EmailTarget, dialog.Target);
        Assert.IsTrue(dialog.IsTargetReadOnly);
        Assert.IsFalse(dialog.FocusTargetFirst, "focus starts in the Caption");
        Assert.AreEqual(0, ManagedFiles(fixture).Length, "nothing is written before Confirm");

        dialog.ConfirmCommand.Execute(null);
        await drop;

        CollectionAssert.AreEqual(RtfCopyOnly, ManagedFiles(fixture));
        var copy = EmailConverterTests.Parse(File.ReadAllBytes(Path.Combine(fixture.DataPath, RtfCopy)));
        Assert.AreEqual(RtfSubject, copy.Subject);
        Assert.AreEqual(LinkList.From([new LinkDraft(RtfSubject, RtfCopy)]), page.Draft.Links);
        Assert.AreEqual($"Undo: Add LINK '{RtfSubject}'", page.History.UndoToolTip);
        CollectionAssert.AreEqual(RtfCopyOnly, page.CreatedFiles.ToArray());
        Assert.AreEqual(0, fixture.Notifications.Items.Count, "no notice");
    }

    // 4b, T-5-36: Cancel writes nothing and changes nothing; the bytes were only ever in memory.
    [TestMethod, TestCategory("Unit")]
    public async Task CancellingTheMailDialog_LeavesNoFile_AndTheDraftUnchanged()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        var before = page.Draft;

        var drop = page.DropAsync(FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        LinkDialog(fixture).CancelCommand.Execute(null);
        await drop;

        Assert.AreEqual(0, ManagedFiles(fixture).Length);
        Assert.AreEqual(before, page.Draft);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.AreEqual(0, page.CreatedFiles.Count);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // The composition root registers the converter once and hands it to every ITEM PAGE.
    [TestMethod, TestCategory("Unit")]
    public void TheCompositionRoot_RegistersOneEmailConverter()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);

            var converter = provider.GetRequiredService<IEmailConverter>();

            Assert.IsInstanceOfType<MsgEmailConverter>(converter);
            Assert.AreSame(converter, provider.GetRequiredService<IEmailConverter>());
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }
}
