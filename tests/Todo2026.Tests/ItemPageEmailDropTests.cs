using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.Services.Drops;
using Todo2026.App.Services.Email;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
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

    // ---- Task 2: every email-drop edge.

    private const string FailureTitle = "The email could not be added";
    private const string Unchanged = " Your data is unchanged.";
    private const string CannotConvert = "The message format cannot be converted.";

    private static void AssertOneNotice(BacklogFixture fixture, string title, string detail)
    {
        var notice = fixture.Notifications.Items.SingleOrDefault() ?? throw new AssertFailedException("No notice is shown.");
        Assert.AreEqual(title, notice.Title);
        Assert.AreEqual(detail, notice.Detail);
    }

    // Drops, waits for the dialog, optionally types a caption, confirms and waits for the copy.
    private static async Task DropAndConfirmAsync(BacklogFixture fixture, ItemPageViewModel page, System.Windows.IDataObject data, string? caption = null)
    {
        var drop = page.DropAsync(data);
        var dialog = LinkDialog(fixture);
        if (caption is not null)
        {
            dialog.Caption = caption;
        }

        dialog.ConfirmCommand.Execute(null);
        await drop;
    }

    // ITEM-13 adjacency edge: the same mail dropped twice in the same second (FixedTimeProvider) gives two distinct files, the
    // second ending with -2, and two LINKs in drop order.
    [TestMethod, TestCategory("Unit")]
    public async Task TheSameMailDroppedTwiceInOneSecond_GivesTwoFiles_AndTwoLinks()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        const string second = @"Files\2026\11\email-20261126-120000-rtfsampleemail-2.eml";

        await DropAndConfirmAsync(fixture, page, FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        await DropAndConfirmAsync(fixture, page, FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));

        CollectionAssert.AreEqual(new[] { second, RtfCopy }, ManagedFiles(fixture), "ordinal order: '-' sorts before '.'");
        Assert.AreEqual(
            LinkList.From([new LinkDraft(RtfSubject, RtfCopy), new LinkDraft(RtfSubject, second)]),
            page.Draft.Links);
        CollectionAssert.AreEqual(new[] { RtfCopy, second }, page.CreatedFiles.ToArray());
    }

    // ITEM-13 empty edge, 4a: a mail without a subject opens the dialog with an empty Caption that cannot be confirmed; the name of
    // the copy is derived from the Caption the USER types ("untitled" when nothing ASCII is left).
    [TestMethod, TestCategory("Unit")]
    [DataRow("Invoice März", @"Files\2026\11\email-20261126-120000-invoice-marz.eml")]
    [DataRow("請求書", @"Files\2026\11\email-20261126-120000-untitled.eml")]
    public async Task AMailWithoutSubject_CannotBeConfirmedUntilACaptionIsTyped(string typed, string expected)
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.EmailConverter = new FakeEmailConverter { Subject = (_, _) => "" };
        using var page = NewPage(fixture);

        var drop = page.DropAsync(FakeDataObject.Mail("note.eml", DropReaderEmailTests.PlainEml, FakeDataObject.TymedIStream));
        var dialog = LinkDialog(fixture);
        Assert.AreEqual("", dialog.Caption);
        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null), "Set link stays disabled");
        Assert.IsTrue(dialog.HasMessage);

        dialog.Caption = typed;
        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
        dialog.ConfirmCommand.Execute(null);
        await drop;

        CollectionAssert.AreEqual(new[] { expected }, ManagedFiles(fixture));
        Assert.AreEqual(LinkList.From([new LinkDraft(typed, expected)]), page.Draft.Links);
    }

    // Research Pattern 2: a virtual .eml (stream or memory block) is stored as it was dropped, byte for byte.
    [TestMethod, TestCategory("Unit")]
    [DataRow(FakeDataObject.TymedIStream, DisplayName = "IStream")]
    [DataRow(FakeDataObject.TymedHGlobal, DisplayName = "HGLOBAL")]
    public async Task AVirtualEml_IsStoredByteForByte(int tymed)
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        const string copy = @"Files\2026\11\email-20261126-120000-note-from-ann.eml";

        await DropAndConfirmAsync(fixture, page, FakeDataObject.Mail("note.eml", DropReaderEmailTests.PlainEml, tymed));

        CollectionAssert.AreEqual(DropReaderEmailTests.PlainEml, File.ReadAllBytes(Path.Combine(fixture.DataPath, copy)));
        Assert.AreEqual(LinkList.From([new LinkDraft("Note from Ann", copy)]), page.Draft.Links);
    }

    // D-21: a mail file in the temp folder is copied into the managed storage like a dragged mail; the LINK never stores the temp
    // path, and the original is left as it was.
    [TestMethod, TestCategory("Unit")]
    public async Task ATemporaryEmlFile_IsCopiedIntoManagedStorage_NeverLinkedInPlace()
    {
        using var temp = new TempFolder();
        var original = temp.Combine("Note from Ann.eml");
        File.WriteAllBytes(original, DropReaderEmailTests.PlainEml);
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        const string copy = @"Files\2026\11\email-20261126-120000-note-from-ann.eml";

        var drop = page.DropAsync(DropReaderTests.FileDrop(original));
        var dialog = LinkDialog(fixture);
        Assert.AreEqual(EmailTarget, dialog.Target, "the temp path is never shown as the Target");
        Assert.AreEqual("Note from Ann", dialog.Caption);
        dialog.ConfirmCommand.Execute(null);
        await drop;

        Assert.AreEqual(LinkList.From([new LinkDraft("Note from Ann", copy)]), page.Draft.Links);
        CollectionAssert.AreEqual(DropReaderEmailTests.PlainEml, File.ReadAllBytes(Path.Combine(fixture.DataPath, copy)));
        Assert.IsTrue(File.Exists(original), "the original is only read");
    }

    // Add LINK (Drag and Drop), Additional Information: an .msg file from anywhere else is a file the USER keeps, linked in place.
    [TestMethod, TestCategory("Unit")]
    public async Task AnMsgFileOutsideTheTempFolder_IsAPlainFileLink()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Email", "outlook-rtf.msg");
        if (file.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase))
        {
            Assert.Inconclusive("The test binaries are inside the temp folder.");
        }

        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        var drop = page.DropAsync(DropReaderTests.FileDrop(file));
        var dialog = LinkDialog(fixture);
        Assert.AreEqual(file, dialog.Target);
        dialog.ConfirmCommand.Execute(null);
        await drop;

        Assert.AreEqual(LinkList.From([new LinkDraft("outlook-rtf.msg", file)]), page.Draft.Links);
        Assert.AreEqual(0, ManagedFiles(fixture).Length);
        Assert.AreEqual(0, page.CreatedFiles.Count);
    }

    // D-11(3), D-21, 5a: the new Outlook's description of a mail alone cannot be read: one notice, no dialog, nothing written.
    [TestMethod, TestCategory("Unit")]
    public async Task TheNewOutlooksChromiumFormatAlone_ShowsTheEmailNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        await page.DropAsync(new FakeDataObject().With("Chromium Web Custom MIME Data Format", new byte[] { 0x7B, 0x7D }));

        AssertOneNotice(fixture, FailureTitle, CannotConvert + Unchanged);
        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(0, ManagedFiles(fixture).Length);
    }

    // D-09: several mails keep the D-09 notice of a multiple drop.
    [TestMethod, TestCategory("Unit")]
    public async Task TwoMails_ShowTheMultipleDropNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        var drag = new FakeDataObject().WithGroup("a.msg", "b.msg").WithContents(0, FakeDataObject.TymedIStorage, RtfMsg());

        await page.DropAsync(drag);

        AssertOneNotice(
            fixture,
            "That item cannot be added as a LINK",
            "Drop one file, folder, web address or email at a time. Your data is unchanged.");
        Assert.AreEqual(0, drag.ContentRequests.Count);
        Assert.IsNull(fixture.Dialogs.Current);
    }

    // T-5-35, 5a: a mail above the cap is refused with its own cause.
    [TestMethod, TestCategory("Unit")]
    public async Task AMailAboveTheSizeCap_ShowsTheTooLargeNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        await page.DropAsync(new FakeDataObject().WithGroup("Huge.eml").WithOversizedContents(0, FakeDataObject.TymedHGlobal, DropReader.MaxEmailBytes + 1));

        AssertOneNotice(fixture, FailureTitle, "The email is larger than 100 MB." + Unchanged);
        Assert.IsNull(fixture.Dialogs.Current);
    }

    // D-22, 5a at the drop: a message that could never become an .eml is refused before any dialog opens.
    [TestMethod, TestCategory("Unit")]
    public async Task ASubjectThatCannotBeRead_ShowsTheNotice_AndOpensNoDialog()
    {
        using var fixture = BacklogFixture.Create(Today);
        const string cause = "The message is not an email (it may be an appointment, a contact, a task or a note).";
        fixture.EmailConverter = new FakeEmailConverter { Subject = (_, _) => throw new EmailNotConvertibleException(cause) };
        using var page = NewPage(fixture);

        var drop = page.DropAsync(FakeDataObject.Mail("Meeting.msg", RtfMsg()));

        Assert.IsTrue(drop.IsCompleted, "no dialog is awaited");
        AssertOneNotice(fixture, FailureTitle, cause + Unchanged);
        Assert.IsNull(fixture.Dialogs.Current);
        Assert.AreEqual(0, ManagedFiles(fixture).Length);
        await drop;
    }

    // D-22, 5a at Confirm: a conversion that fails after the dialog adds no LINK and leaves no file.
    [TestMethod, TestCategory("Unit")]
    public async Task AConversionThatFailsAtConfirm_ShowsTheNotice_AndLeavesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.EmailConverter = new FakeEmailConverter
        {
            Subject = (_, _) => "Quarterly report",
            Eml = (_, _) => throw new EmailNotConvertibleException(CannotConvert),
        };
        using var page = NewPage(fixture);

        await DropAndConfirmAsync(fixture, page, FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));

        AssertOneNotice(fixture, FailureTitle, CannotConvert + Unchanged);
        Assert.AreEqual(0, page.Draft.Links.Count);
        Assert.AreEqual(0, page.PageUndoCount);
        Assert.AreEqual(0, page.CreatedFiles.Count);
        Assert.AreEqual(0, ManagedFiles(fixture).Length);
    }

    // 5a at Confirm: the managed folder cannot be created (a file is in the way); nothing is added and no file is left.
    [TestMethod, TestCategory("Unit")]
    public async Task AWriteThatFailsAtConfirm_ShowsTheNotice_AndLeavesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        File.WriteAllBytes(FilesFolder(fixture), [1]);
        using var page = NewPage(fixture);

        await DropAndConfirmAsync(fixture, page, FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));

        AssertOneNotice(fixture, FailureTitle, "The folder could not be created." + Unchanged);
        Assert.AreEqual(0, page.Draft.Links.Count);
        Assert.AreEqual(0, page.CreatedFiles.Count);
        Assert.IsTrue(File.Exists(FilesFolder(fixture)), "the file in the way is untouched");
    }

    // ITEM-13 concurrency edge, plan 05-18 seam: a confirmed copy is in flight until the file is written and linked;
    // PendingEmailCopies lets a page operation wait for it, and completes once the LINK is in the draft.
    [TestMethod, TestCategory("Unit")]
    public async Task ACopyInFlight_IsPending_UntilTheLinkIsAppended()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var gate = new ManualResetEventSlim();
        using var entered = new ManualResetEventSlim();
        fixture.EmailConverter = Gated(gate, entered);
        using var page = NewPage(fixture);
        Assert.IsTrue(page.PendingEmailCopies.IsCompleted, "nothing in flight at first");

        var drop = page.DropAsync(FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        LinkDialog(fixture).ConfirmCommand.Execute(null);
        Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(10)), "the conversion started");
        Assert.IsTrue(SpinWait.SpinUntil(() => !page.PendingEmailCopies.IsCompleted, TimeSpan.FromSeconds(10)), "the copy is pending");
        var pending = page.PendingEmailCopies;
        Assert.AreEqual(0, page.Draft.Links.Count, "no LINK before the file exists");

        gate.Set();
        await pending.WaitAsync(TimeSpan.FromSeconds(10));
        await drop;

        Assert.AreEqual(1, page.Draft.Links.Count);
        Assert.AreEqual(1, page.CreatedFiles.Count);
        Assert.IsTrue(page.PendingEmailCopies.IsCompleted);
    }

    // T-5-33: a page closed (disposed) while its copy was in flight cannot hold the LINK; the new file is removed again and the
    // USER is told, so no unlinked, unregistered file is left behind.
    [TestMethod, TestCategory("Unit")]
    public async Task APageClosedWhileTheCopyIsInFlight_RemovesTheNewFile_AndSaysSo()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var gate = new ManualResetEventSlim();
        using var entered = new ManualResetEventSlim();
        fixture.EmailConverter = Gated(gate, entered);
        var page = NewPage(fixture);

        var drop = page.DropAsync(FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        LinkDialog(fixture).ConfirmCommand.Execute(null);
        Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(10)), "the conversion started");
        page.Dispose();
        gate.Set();
        await drop.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(0, ManagedFiles(fixture).Length, "the copy is removed again");
        Assert.AreEqual(0, page.Draft.Links.Count);
        Assert.AreEqual(0, page.CreatedFiles.Count);
        AssertOneNotice(fixture, FailureTitle, "The ITEM PAGE was closed before the copy was saved." + Unchanged);
    }

    // ITEM-12, D-10, D-18 and the wait cursor (research "Threading and slow sources"): one mail is an acceptable drag (Copy and the
    // highlight), several mails a refusable one (Copy, no highlight); during the drop the wait cursor is shown while the mail is read
    // synchronously from the source, and the previous cursor is back as soon as Drop returns (the dialog is then open).
    [TestMethod, TestCategory("Wpf")]
    public void TheLinksControl_ShowsTheWaitCursor_WhileTheMailIsRead()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);

        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView { DataContext = page };
            var window = WpfTestHost.Show(view);
            try
            {
                var links = WpfTestHost.Find<LinksView>(view, "ItemPage.Links");

                Assert.AreEqual(DragDropEffects.Copy, links.EnterDrag(FakeDataObject.Mail("a.msg", RtfMsg())));
                Assert.IsTrue(links.IsDropHighlighted, "one mail is highlighted");
                links.LeaveDrag();

                var several = new FakeDataObject().WithGroup("a.msg", "b.msg");
                Assert.AreEqual(DragDropEffects.Copy, links.EnterDrag(several));
                Assert.IsFalse(links.IsDropHighlighted, "several mails are refusable, not highlighted");
                links.LeaveDrag();

                var drag = FakeDataObject.Mail("Quarterly report.msg", RtfMsg());
                Cursor? duringRead = null;
                drag.ContentRequested = () => duringRead = Mouse.OverrideCursor;
                var before = Mouse.OverrideCursor;

                Assert.AreEqual(DragDropEffects.Copy, links.DropData(drag));

                Assert.AreSame(Cursors.Wait, duringRead, "the wait cursor is shown while the mail is read");
                Assert.AreSame(before, Mouse.OverrideCursor, "the previous cursor is back");
                Assert.IsInstanceOfType<LinkDialogViewModel>(fixture.Dialogs.Current);
                LinkDialog(fixture).CancelCommand.Execute(null);
                WpfTestHost.DoEvents();
            }
            finally
            {
                window.Close();
            }
        });

        Assert.AreEqual(0, ManagedFiles(fixture).Length);
    }

    // ----- Integration of 05-13 with 05-18 (orchestrator, wave 11): no copy written by the page escapes the Save / Discard decision -----

    // A close requested while a confirmed copy is still being written waits for it, like a New document in flight; the copy is then
    // linked and in the created files, the unsaved-changes dialog asks, and Discard deletes it.
    [TestMethod, TestCategory("Unit")]
    public async Task ACloseRequestedWhileTheCopyIsInFlight_WaitsForIt_ThenDiscardRemovesTheCopy()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var gate = new ManualResetEventSlim();
        using var entered = new ManualResetEventSlim();
        fixture.EmailConverter = Gated(gate, entered);
        var closes = 0;
        fixture.Navigator.ItemCloseRequested += (_, _) => closes++;
        using var page = NewPage(fixture);

        var drop = page.DropAsync(FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        LinkDialog(fixture).ConfirmCommand.Execute(null);
        Assert.IsTrue(entered.Wait(TimeSpan.FromSeconds(10)), "the conversion started");
        Assert.IsTrue(page.HasPendingOperations, "the window close asks for the copy in flight too");

        var closing = page.CloseCommand.ExecuteAsync(null);
        Assert.IsFalse(closing.IsCompleted, "the page does not close while the copy is being written");
        Assert.IsFalse(fixture.Dialogs.IsOpen, "no dialog yet: the change is not there yet");

        gate.Set();
        await drop.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.IsTrue(SpinWait.SpinUntil(() => fixture.UnsavedChangesDialog is not null, TimeSpan.FromSeconds(10)), "then it asks");
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);
        await closing.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(1, closes);
        Assert.AreEqual(0, ManagedFiles(fixture).Length, "Discard deletes the copy that was being written");
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // D-24 concern of 05-13: Undo of "Add LINK" deletes no file, but the copy then belongs to nothing. Leaving the page (no changes
    // left, so no dialog) removes it; the window close asks the page for it too.
    [TestMethod, TestCategory("Unit")]
    public async Task AnUndoneMailLink_ThenClose_RemovesTheUnlinkedCopy()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        var drop = page.DropAsync(FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        LinkDialog(fixture).ConfirmCommand.Execute(null);
        await drop;

        page.History.UndoCommand.Execute(null);
        Assert.IsFalse(page.HasChanges);
        CollectionAssert.AreEqual(RtfCopyOnly, ManagedFiles(fixture), "Undo deletes no file");
        Assert.IsTrue(page.HasUnlinkedCreatedFiles, "the window close must not skip the page");

        await page.CloseCommand.ExecuteAsync(null);

        Assert.IsFalse(fixture.Dialogs.IsOpen, "no changes: no dialog");
        Assert.AreEqual(0, ManagedFiles(fixture).Length, "the unlinked copy is removed");
        Assert.AreEqual(0, page.CreatedFiles.Count);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // The same through a Save: the copy whose LINK was undone is deleted after the commit, the saved ITEM has no LINK to it.
    [TestMethod, TestCategory("Unit")]
    public async Task AnUndoneMailLink_ThenSave_RemovesTheUnlinkedCopy()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        var drop = page.DropAsync(FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        LinkDialog(fixture).ConfirmCommand.Execute(null);
        await drop;
        page.History.UndoCommand.Execute(null);
        page.Title = "Pay the rent";

        Assert.IsTrue(page.TrySave());

        Assert.AreEqual(0, ManagedFiles(fixture).Length, "the unlinked copy is removed after the commit");
        Assert.AreEqual(0, page.CreatedFiles.Count);
        Assert.IsFalse(page.HasUnlinkedCreatedFiles);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // "Remove link only" is the USER's explicit choice to keep the file: neither a Save nor a leave deletes it afterwards.
    [TestMethod, TestCategory("Unit")]
    public async Task RemoveLinkOnly_OfACreatedCopy_KeepsTheFile_OnSaveAndOnLeave()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        var drop = page.DropAsync(FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        LinkDialog(fixture).ConfirmCommand.Execute(null);
        await drop;
        Assert.IsTrue(page.TrySave(), "the copy is saved with its LINK");

        var second = page.DropAsync(FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        LinkDialog(fixture).ConfirmCommand.Execute(null);
        await second;
        Assert.AreEqual(2, ManagedFiles(fixture).Length);
        var created = page.CreatedFiles.Single();

        page.RemoveLinkCommand.Execute(page.LinkRows[1]);
        var remove = fixture.Dialogs.Current as RemoveLinkDialogViewModel
            ?? throw new AssertFailedException("The three-choice dialog is not open.");
        remove.RemoveOnlyCommand.Execute(null);
        Assert.IsFalse(page.HasChanges, "back to the saved ITEM");
        Assert.IsFalse(page.HasUnlinkedCreatedFiles, "the USER chose to keep it");

        await page.CloseCommand.ExecuteAsync(null);

        Assert.IsTrue(File.Exists(Path.Combine(fixture.DataPath, created)), "the kept copy stays on disk");
        Assert.AreEqual(2, ManagedFiles(fixture).Length);
    }

    // Code review CR-02 (architect's decision): an Edit LINK that changes the target of a LINK to an email copy made on this page
    // keeps the copy, exactly like "Remove link only": neither the Save nor a later leave deletes it.
    [TestMethod, TestCategory("Unit")]
    public async Task EditingTheTargetOfACreatedCopy_KeepsTheCopy_OnSaveAndOnLeave()
    {
        using var fixture = BacklogFixture.Create(Today);
        using var page = NewPage(fixture);
        var drop = page.DropAsync(FakeDataObject.Mail("Quarterly report.msg", RtfMsg()));
        LinkDialog(fixture).ConfirmCommand.Execute(null);
        await drop;
        var created = page.CreatedFiles.Single();

        page.EditLinkRowCommand.Execute(page.LinkRows[0]);
        var edit = LinkDialog(fixture);
        edit.Target = "https://example.com/quarterly-report";
        edit.ConfirmCommand.Execute(null);
        Assert.IsFalse(page.HasUnlinkedCreatedFiles, "the copy is kept, not unlinked");

        Assert.IsTrue(page.TrySave());
        await page.CloseCommand.ExecuteAsync(null);

        Assert.IsTrue(File.Exists(Path.Combine(fixture.DataPath, created)), "the copy stays on disk");
        Assert.AreEqual(1, ManagedFiles(fixture).Length);
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // A converter whose ToEml waits for the gate (the real conversion of the fixture runs afterwards).
    private static FakeEmailConverter Gated(ManualResetEventSlim gate, ManualResetEventSlim entered)
    {
        var real = new MsgEmailConverter();
        return new FakeEmailConverter
        {
            Subject = real.ReadSubject,
            Eml = (bytes, format) =>
            {
                entered.Set();
                gate.Wait(TimeSpan.FromSeconds(30));
                return real.ToEml(bytes, format);
            },
        };
    }

    // The converter seam of the page with replaceable behaviour (D-22): subject and conversion succeed unless a test says otherwise.
    private sealed class FakeEmailConverter : IEmailConverter
    {
        public Func<byte[], EmailFormat, string> Subject { get; init; } = (_, _) => "Fake subject";

        public Func<byte[], EmailFormat, byte[]> Eml { get; init; } = (bytes, _) => bytes;

        public string ReadSubject(byte[] message, EmailFormat format) => Subject(message, format);

        public byte[] ToEml(byte[] message, EmailFormat format) => Eml(message, format);
    }
}
