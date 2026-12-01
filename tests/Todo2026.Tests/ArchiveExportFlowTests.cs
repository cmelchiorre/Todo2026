using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.App.Views.Dialogs;
using Todo2026.Core.Domain;
using Todo2026.Core.Startup;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Export ARCHIVE (ARCH-05, ARCH-06, D-01, D-20, D-22, D-23): the inclusive date range of the Core service, the file name and
// filter of the exporter, the temp-file-then-move write, and the flow of the page from the Export button to the informational
// notice. Every file is written into a temp folder; Save As is the scripted FakeFileDialogs.
[TestClass]
public sealed class ArchiveExportFlowTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    private static readonly string[] InRangeTitles = ["on 11-20", "on 11-15", "on 11-10"];

    private static readonly string[] AllTitles = ["on 11-21", "on 11-20", "on 11-15", "on 11-10", "on 11-09"];

    private static readonly string[] ExportJsonOnly = ["export.json"];

    private static readonly string[] Cultures = ["de-DE", "en-US", "th-TH", "ar-SA"];

    private static Item Archived(string title, DateOnly archivedDate, DateOnly? createdDate = null)
    {
        var item = Item.Create(title, "", createdDate ?? new DateOnly(2026, 1, 1));
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = archivedDate;
        return item;
    }

    // Five ARCHIVED ITEMs around the range 2026-11-10 .. 2026-11-20 and one OPEN ITEM, which never counts.
    private static void SeedAroundTheRange(BacklogFixture fixture)
    {
        fixture.Items.Insert(Archived("on 11-09", new(2026, 11, 9)));
        fixture.Items.Insert(Archived("on 11-10", new(2026, 11, 10)));
        fixture.Items.Insert(Archived("on 11-15", new(2026, 11, 15)));
        fixture.Items.Insert(Archived("on 11-20", new(2026, 11, 20)));
        fixture.Items.Insert(Archived("on 11-21", new(2026, 11, 21)));
        fixture.Seed("still open");
    }

    internal static StartupResult Startup(string dataPath) => new()
    {
        SettingsFilePath = Path.Combine(dataPath, "settings.yaml"),
        StoredDataPath = dataPath,
        DataPath = dataPath,
        IsFirstRun = false,
        Status = StoreStatus.Ready,
        Notices = [],
    };

    internal static ArchiveExporter NewExporter(BacklogFixture fixture) => new(Startup(fixture.DataPath), fixture.Time);

    internal static ArchivePageViewModel NewExportPage(BacklogFixture fixture, FakeFileDialogs fileDialogs) =>
        NewExportPage(fixture, fileDialogs, NewExporter(fixture));

    internal static ArchivePageViewModel NewExportPage(BacklogFixture fixture, FakeFileDialogs fileDialogs, ArchiveExporter exporter) =>
        new(fixture.ArchiveService, fixture.TagService, fixture.SessionHistory, fixture.Notifications, fixture.Dialogs,
            fixture.Navigator, fileDialogs, exporter);

    private static JsonElement ReadJson(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        return document.RootElement.Clone();
    }

    private static string[] Titles(JsonElement root) =>
        [.. root.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString()!)];

    // ---- Core: the range (ArchiveService) ----

    [TestMethod, TestCategory("Unit")]
    public void ArchivedDateRange_IsNull_OnAnEmptyArchive()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("open only");

        Assert.IsNull(fixture.ArchiveService.ArchivedDateRange());
    }

    [TestMethod, TestCategory("Unit")]
    public void ArchivedDateRange_IsTheOldestAndTheNewestArchivedDate()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);

        var range = fixture.ArchiveService.ArchivedDateRange();

        Assert.AreEqual((new DateOnly(2026, 11, 9), new DateOnly(2026, 11, 21)), range);
    }

    // Both bounds inclusive (ARCH-05 adjacency edge), in the ARCHIVE order (ordering edge), OPEN ITEMs never.
    [TestMethod, TestCategory("Unit")]
    public void ItemsInRange_IsInclusive_InArchiveOrder_AndCountInRangeAgrees()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);

        var items = fixture.ArchiveService.ItemsInRange(new(2026, 11, 10), new(2026, 11, 20));

        CollectionAssert.AreEqual(InRangeTitles, items.Select(item => item.Title).ToArray());
        Assert.AreEqual(3, fixture.ArchiveService.CountInRange(new(2026, 11, 10), new(2026, 11, 20)));
    }

    [TestMethod, TestCategory("Unit")]
    public void ItemsInRange_FromEqualToTo_IsAOneDayRange()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);

        var items = fixture.ArchiveService.ItemsInRange(new(2026, 11, 15), new(2026, 11, 15));

        Assert.AreEqual("on 11-15", items.Single().Title);
        Assert.AreEqual(0, fixture.ArchiveService.CountInRange(new(2026, 11, 16), new(2026, 11, 19)));
    }

    // Equal ArchivedDates: CreatedDate most recent first, then the Id (ArchiveOrdering).
    [TestMethod, TestCategory("Unit")]
    public void ItemsInRange_OrdersEqualArchivedDatesByCreatedDate()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("created early", new(2026, 11, 10), new(2026, 10, 1)));
        fixture.Items.Insert(Archived("created late", new(2026, 11, 10), new(2026, 10, 20)));

        var items = fixture.ArchiveService.ItemsInRange(new(2026, 11, 10), new(2026, 11, 10));

        Assert.AreEqual("created late", items[0].Title);
        Assert.AreEqual("created early", items[1].Title);
    }

    // The ITEMs are clones: changing one never reaches the store (they cross to the background write, T-06-28).
    [TestMethod, TestCategory("Unit")]
    public void ItemsInRange_ReturnsClones()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        var before = fixture.StoreSnapshot();

        var items = fixture.ArchiveService.ItemsInRange(new(2026, 11, 10), new(2026, 11, 20));
        items[0].Title = "changed";

        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    // ---- Exporter: name, filter, write ----

    [TestMethod, TestCategory("Unit")]
    public void SuggestedFileName_UsesIsoDates_WhateverTheCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in Cultures)
            {
                CultureInfo.CurrentCulture = new CultureInfo(culture);
                Assert.AreEqual(
                    "Todo2026-archive-2026-11-01_2026-11-30.json",
                    ArchiveExporter.SuggestedFileName(new(2026, 11, 1), new(2026, 11, 30), ArchiveExportFormat.Json),
                    culture);
            }

            Assert.AreEqual(
                "Todo2026-archive-2026-01-05_2026-12-31.docx",
                ArchiveExporter.SuggestedFileName(new(2026, 1, 5), new(2026, 12, 31), ArchiveExportFormat.Docx));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void FileFilter_AndExtension_FollowTheFormat()
    {
        Assert.AreEqual("JSON file (*.json)|*.json", ArchiveExporter.FileFilter(ArchiveExportFormat.Json));
        Assert.AreEqual("Word document (*.docx)|*.docx", ArchiveExporter.FileFilter(ArchiveExportFormat.Docx));
        Assert.AreEqual("json", ArchiveExporter.Extension(ArchiveExportFormat.Json));
        Assert.AreEqual("docx", ArchiveExporter.Extension(ArchiveExportFormat.Docx));
    }

    // 5b: Save As already asked; the existing file is replaced, and only after the complete write (no .tmp left behind).
    [TestMethod, TestCategory("Unit")]
    public async Task WriteAsync_Json_ReplacesAnExistingTarget_AndLeavesNoTempFile()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        var path = target.Combine("export.json");
        await File.WriteAllTextAsync(path, "an older export");
        var items = fixture.ArchiveService.ItemsInRange(new(2026, 11, 10), new(2026, 11, 20));

        await NewExporter(fixture).WriteAsync(path, ArchiveExportFormat.Json, new(2026, 11, 10), new(2026, 11, 20), items);

        var root = ReadJson(path);
        Assert.AreEqual(3, root.GetProperty("itemCount").GetInt32());
        Assert.AreEqual("2026-11-10", root.GetProperty("from").GetString());
        Assert.AreEqual("2026-11-20", root.GetProperty("to").GetString());
        CollectionAssert.AreEqual(InRangeTitles, Titles(root));
        CollectionAssert.AreEqual(ExportJsonOnly, Directory.GetFiles(target.Path).Select(Path.GetFileName).ToArray());
    }

    // 6a (first cut): a write that cannot complete leaves no temp file and the failure reaches the caller.
    [TestMethod, TestCategory("Unit")]
    public async Task WriteAsync_ThatFails_DeletesTheTempFile_AndThrows()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        // A folder where the file should go: the move over it fails after the temp file was written.
        var path = target.Combine("export.json");
        Directory.CreateDirectory(path);
        var items = fixture.ArchiveService.ItemsInRange(new(2026, 11, 10), new(2026, 11, 20));

        await Assert.ThrowsAsync<Exception>(
            () => NewExporter(fixture).WriteAsync(path, ArchiveExportFormat.Json, new(2026, 11, 10), new(2026, 11, 20), items));

        Assert.AreEqual(0, Directory.GetFiles(target.Path).Length, "no temp file is left");
    }

    // ---- Page: the Export ARCHIVE flow ----

    // The tracer (ARCH-05): Export, the pre-filled dialog, Save As with the suggested name, the file, the "Export complete" notice,
    // and both histories exactly as before (Export changes no data).
    [TestMethod, TestCategory("Unit")]
    public async Task Export_WritesTheWholeRange_ShowsExportComplete_AndChangesNoData()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        fixture.Service.Create("a step on the session history", "");
        using var target = new TempFolder();
        var path = target.Combine("chosen.json");
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = path };
        using var page = NewExportPage(fixture, fileDialogs);
        var canUndo = fixture.History.CanUndo;
        var canRedo = fixture.History.CanRedo;
        var before = fixture.StoreSnapshot();

        Assert.IsTrue(page.ExportCommand.CanExecute(null));
        var running = page.ExportCommand.ExecuteAsync(null);
        var dialog = fixture.Dialogs.Current as ExportDialogViewModel;
        Assert.IsNotNull(dialog, "the export dialog is open");
        Assert.AreEqual("Export archive", dialog.Heading);
        Assert.AreEqual(new DateOnly(2026, 11, 9), dialog.FromDate);
        Assert.AreEqual(new DateOnly(2026, 11, 21), dialog.ToDate);
        Assert.AreEqual(ArchiveExportFormat.Json, dialog.Format);
        dialog.ConfirmCommand.Execute(null);
        await running;

        var request = fileDialogs.SaveAsRequests.Single();
        Assert.AreEqual("Todo2026-archive-2026-11-09_2026-11-21.json", request.FileName);
        Assert.AreEqual("JSON file (*.json)|*.json", request.Filter);
        Assert.AreEqual("json", request.DefaultExtension);
        Assert.AreEqual(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), request.InitialFolder);

        var root = ReadJson(path);
        Assert.AreEqual(5, root.GetProperty("itemCount").GetInt32());
        CollectionAssert.AreEqual(AllTitles, Titles(root));

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NotificationKind.Info, notice.Kind);
        Assert.AreEqual("Export complete", notice.Title);
        Assert.AreEqual($"5 ITEM(s) exported to {path}.", notice.Detail);

        Assert.AreEqual(canUndo, fixture.History.CanUndo);
        Assert.AreEqual(canRedo, fixture.History.CanRedo);
        Assert.IsTrue(canUndo, "the step made before the export is still there");
        Assert.AreEqual(before, fixture.StoreSnapshot());
        Assert.IsFalse(fixture.Dialogs.IsOpen);
    }

    // A narrower range chosen in the dialog is what Save As names and what the file holds.
    [TestMethod, TestCategory("Unit")]
    public async Task Export_OfAChosenRange_NamesAndWritesThatRange()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        var path = target.Combine("range.json");
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = path };
        using var page = NewExportPage(fixture, fileDialogs);

        var running = page.ExportCommand.ExecuteAsync(null);
        var dialog = (ExportDialogViewModel)fixture.Dialogs.Current!;
        dialog.PickFromCommand.Execute(new DateOnly(2026, 11, 10));
        dialog.PickToCommand.Execute(new DateOnly(2026, 11, 20));
        dialog.ConfirmCommand.Execute(null);
        await running;

        Assert.AreEqual("Todo2026-archive-2026-11-10_2026-11-20.json", fileDialogs.SaveAsRequests.Single().FileName);
        CollectionAssert.AreEqual(InRangeTitles, Titles(ReadJson(path)));
        Assert.AreEqual($"3 ITEM(s) exported to {path}.", fixture.Notifications.Items.Single().Detail);
    }

    // Additional Information: the range applies to the whole ARCHIVE and ignores the filter and the sort of the page.
    [TestMethod, TestCategory("Unit")]
    public async Task Export_IgnoresTheFilterOfThePage()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        var path = target.Combine("all.json");
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = path };
        using var page = NewExportPage(fixture, fileDialogs);
        page.FilterText = "11-15";
        page.ApplyFilterCommand.Execute(null);
        Assert.AreEqual(1, page.Items.Count, "the page shows one card");

        var running = page.ExportCommand.ExecuteAsync(null);
        ((ExportDialogViewModel)fixture.Dialogs.Current!).ConfirmCommand.Execute(null);
        await running;

        CollectionAssert.AreEqual(AllTitles, Titles(ReadJson(path)));
    }

    // 3a: Cancel on the export dialog writes nothing, asks nothing more and says nothing.
    [TestMethod, TestCategory("Unit")]
    public async Task CancelOnTheDialog_WritesNothing_AndPostsNoNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = Path.Combine(fixture.DataPath, "never.json") };
        using var page = NewExportPage(fixture, fileDialogs);

        var running = page.ExportCommand.ExecuteAsync(null);
        Assert.IsInstanceOfType<ExportDialogViewModel>(fixture.Dialogs.Current);
        fixture.Dialogs.Current!.CancelCommand.Execute(null);
        await running;

        Assert.AreEqual(0, fileDialogs.SaveAsRequests.Count);
        Assert.IsFalse(File.Exists(Path.Combine(fixture.DataPath, "never.json")));
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // 5a: Cancel on Save As writes nothing and says nothing.
    [TestMethod, TestCategory("Unit")]
    public async Task CancelOnSaveAs_WritesNothing_AndPostsNoNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = null };
        using var page = NewExportPage(fixture, fileDialogs);
        var filesBefore = Directory.GetFiles(fixture.DataPath, "*", SearchOption.AllDirectories);

        var running = page.ExportCommand.ExecuteAsync(null);
        ((ExportDialogViewModel)fixture.Dialogs.Current!).ConfirmCommand.Execute(null);
        await running;

        Assert.AreEqual(1, fileDialogs.SaveAsRequests.Count, "Save As was shown");
        CollectionAssert.AreEquivalent(filesBefore, Directory.GetFiles(fixture.DataPath, "*", SearchOption.AllDirectories));
        Assert.AreEqual(0, fixture.Notifications.Items.Count);
    }

    // 6a (first cut): the failure notice, and no temp file next to the target.
    [TestMethod, TestCategory("Unit")]
    public async Task AFailedWrite_ShowsTheExportFailure_AndLeavesNoTempFile()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        var path = target.Combine("blocked.json");
        Directory.CreateDirectory(path);
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = path };
        using var page = NewExportPage(fixture, fileDialogs);
        var before = fixture.StoreSnapshot();

        var running = page.ExportCommand.ExecuteAsync(null);
        ((ExportDialogViewModel)fixture.Dialogs.Current!).ConfirmCommand.Execute(null);
        await running;

        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NotificationKind.Error, notice.Kind);
        Assert.AreEqual("The archive could not be exported", notice.Title);
        StringAssert.EndsWith(notice.Detail, " Your data is unchanged.");
        Assert.AreEqual(0, Directory.GetFiles(target.Path).Length, "no temp file is left");
        Assert.AreEqual(before, fixture.StoreSnapshot());
    }

    // Show ARCHIVE PAGE 3a, D-05: Export is disabled on an empty ARCHIVE.
    [TestMethod, TestCategory("Unit")]
    public void Export_IsDisabled_OnAnEmptyArchive()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Seed("open only");
        using var page = NewExportPage(fixture, new FakeFileDialogs());

        Assert.IsFalse(page.ExportCommand.CanExecute(null));
    }

    // D-01: Export is disabled while any dialog is open, and enabled again when it closes.
    [TestMethod, TestCategory("Unit")]
    public void Export_IsDisabled_WhileADialogIsOpen()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var page = NewExportPage(fixture, new FakeFileDialogs());
        var changes = 0;
        page.ExportCommand.CanExecuteChanged += (_, _) => changes++;

        var confirmation = new ConfirmationDialogViewModel("Heading", "Text", "OK");
        _ = fixture.Dialogs.ShowAsync(confirmation);
        Assert.IsFalse(page.ExportCommand.CanExecute(null));

        confirmation.CancelCommand.Execute(null);
        Assert.IsTrue(page.ExportCommand.CanExecute(null));
        Assert.IsTrue(changes >= 2, "the button follows the dialog state");
    }

    // The last ITEM reopened empties the ARCHIVE: Export follows (TotalCount).
    [TestMethod, TestCategory("Unit")]
    public async Task Export_IsDisabled_OnceTheLastArchivedItemIsReopened()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = Archived("the only one", new(2026, 11, 10));
        fixture.Items.Insert(item);
        using var page = NewExportPage(fixture, new FakeFileDialogs());
        Assert.IsTrue(page.ExportCommand.CanExecute(null));

        var reopening = page.ReopenAsync(item.Id);
        fixture.AnswerConfirmation(true);
        await reopening;

        Assert.IsFalse(page.ExportCommand.CanExecute(null));
    }

    // An ARCHIVE of one ITEM opens the dialog with From = To = its ArchivedDate.
    [TestMethod, TestCategory("Unit")]
    public async Task OneArchivedItem_OpensTheDialogOnThatDay()
    {
        using var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("the only one", new(2026, 11, 10)));
        using var page = NewExportPage(fixture, new FakeFileDialogs());

        var running = page.ExportCommand.ExecuteAsync(null);
        var dialog = (ExportDialogViewModel)fixture.Dialogs.Current!;
        Assert.AreEqual(new DateOnly(2026, 11, 10), dialog.FromDate);
        Assert.AreEqual(new DateOnly(2026, 11, 10), dialog.ToDate);
        dialog.CancelCommand.Execute(null);
        await running;
    }

    // Without Save As or the exporter (the plan 06-01 constructor), Export is never offered.
    [TestMethod, TestCategory("Unit")]
    public void Export_IsDisabled_WithoutTheExportServices()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var page = fixture.NewArchivePage();

        Assert.IsFalse(page.ExportCommand.CanExecute(null));
    }

    // D-23: an informational notice is its own kind; an error notice keeps the error kind.
    [TestMethod, TestCategory("Unit")]
    public void ShowInfo_AddsAnInformationalNotice_ShowErrorStaysAnError()
    {
        var center = new NotificationCenter();

        center.ShowInfo("Export complete", "1 ITEM(s) exported to C:\\x.json.");
        center.ShowError("Failed", "Cause.");

        Assert.AreEqual(NotificationKind.Info, center.Items[0].Kind);
        Assert.AreEqual("Export complete", center.Items[0].Title);
        Assert.AreEqual(NotificationKind.Error, center.Items[1].Kind);
        center.Dismiss(center.Items[0]);
        Assert.AreEqual("Failed", center.Items.Single().Title);
    }

    // ---- The busy state while the file is written (D-22, Pitfall 13) ----

    // An exporter whose write waits for the returned gate after the temp file is complete, just before the move.
    private static (ArchiveExporter Exporter, TaskCompletionSource Gate) PausedExporter(BacklogFixture fixture)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var exporter = NewExporter(fixture);
        exporter.BeforeMoveForTests = () => gate.Task;
        return (exporter, gate);
    }

    // The tracer: after Save As the export dialog is shown again, seeded with the confirmed request, in its busy state; while it
    // is open nothing runs and nothing closes it; it closes when the write ends, then "Export complete" is posted.
    [TestMethod, TestCategory("Unit")]
    public async Task WhileTheFileIsWritten_TheBusyExportDialogIsShown_AndNothingCanRun()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        var path = target.Combine("busy.json");
        var (exporter, gate) = PausedExporter(fixture);
        using var page = NewExportPage(fixture, new FakeFileDialogs { SaveAsAnswer = path }, exporter);

        var running = page.ExportCommand.ExecuteAsync(null);
        var dialog = (ExportDialogViewModel)fixture.Dialogs.Current!;
        dialog.PickFromCommand.Execute(new DateOnly(2026, 11, 10));
        dialog.ConfirmCommand.Execute(null);
        try
        {
            var busy = fixture.Dialogs.Current as ExportDialogViewModel;
            Assert.IsNotNull(busy, "the export dialog is shown again while the file is written");
            Assert.AreNotSame(dialog, busy, "a new instance: a dialog completes only once (Pitfall 13)");
            Assert.IsTrue(busy.IsBusy);
            Assert.AreEqual("Exporting…", busy.StatusText);
            Assert.AreEqual(new DateOnly(2026, 11, 10), busy.FromDate);
            Assert.AreEqual(new DateOnly(2026, 11, 21), busy.ToDate);
            Assert.AreEqual(ArchiveExportFormat.Json, busy.Format);
            Assert.IsFalse(page.ExportCommand.CanExecute(null));

            busy.CancelCommand.Execute(null);
            busy.ConfirmCommand.Execute(null);

            Assert.AreSame(busy, fixture.Dialogs.Current, "nothing closes the dialog while the file is written");
            Assert.AreEqual(0, fixture.Notifications.Items.Count);
            Assert.IsFalse(File.Exists(path), "the target appears only once the write is complete");
        }
        finally
        {
            gate.TrySetResult();
            await running;
        }

        Assert.IsFalse(fixture.Dialogs.IsOpen);
        Assert.AreEqual("Export complete", fixture.Notifications.Items.Single().Title);
        CollectionAssert.AreEqual(AllTitles[..4], Titles(ReadJson(path)));
    }

    // The busy dialog closes first; only then is "Export complete" posted.
    [TestMethod, TestCategory("Unit")]
    public async Task TheBusyDialog_ClosesBeforeExportCompleteIsPosted()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        var (exporter, gate) = PausedExporter(fixture);
        using var page = NewExportPage(fixture, new FakeFileDialogs { SaveAsAnswer = target.Combine("order.json") }, exporter);
        bool? dialogOpenAtTheNotice = null;
        fixture.Notifications.Items.CollectionChanged += (_, _) => dialogOpenAtTheNotice ??= fixture.Dialogs.IsOpen;

        var running = page.ExportCommand.ExecuteAsync(null);
        ((ExportDialogViewModel)fixture.Dialogs.Current!).ConfirmCommand.Execute(null);
        var busyWhileWriting = fixture.Dialogs.Current is ExportDialogViewModel { IsBusy: true };
        gate.TrySetResult();
        await running;

        Assert.IsTrue(busyWhileWriting, "the busy export dialog is open during the write");
        Assert.AreEqual(false, dialogOpenAtTheNotice, "the dialog is closed before the notice");
        Assert.AreEqual("Export complete", fixture.Notifications.Items.Single().Title);
    }

    // A write that fails closes the busy dialog first, then posts the 6a failure notice.
    [TestMethod, TestCategory("Unit")]
    public async Task AFailingWrite_ClosesTheBusyDialog_BeforeTheFailureNotice()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var exporter = NewExporter(fixture);
        exporter.BeforeMoveForTests = async () =>
        {
            await gate.Task;
            throw new IOException("Injected writer failure.");
        };
        using var page = NewExportPage(fixture, new FakeFileDialogs { SaveAsAnswer = target.Combine("fails.json") }, exporter);
        bool? dialogOpenAtTheNotice = null;
        fixture.Notifications.Items.CollectionChanged += (_, _) => dialogOpenAtTheNotice ??= fixture.Dialogs.IsOpen;

        var running = page.ExportCommand.ExecuteAsync(null);
        ((ExportDialogViewModel)fixture.Dialogs.Current!).ConfirmCommand.Execute(null);
        var busyWhileWriting = fixture.Dialogs.Current is ExportDialogViewModel { IsBusy: true };
        gate.TrySetResult();
        await running;

        Assert.IsTrue(busyWhileWriting, "the busy export dialog is open during the write");
        Assert.AreEqual(false, dialogOpenAtTheNotice, "the dialog is closed before the notice");
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual("The archive could not be exported", notice.Title);
        StringAssert.EndsWith(notice.Detail, " Your data is unchanged.");
        Assert.AreEqual(0, Directory.GetFiles(target.Path).Length, "no temp file is left");
    }

    // ---- 6a on the page: one notice, and the data, the store files and both histories unchanged (D-22) ----

    private static async Task ExportOnce(BacklogFixture fixture, ArchivePageViewModel page)
    {
        var running = page.ExportCommand.ExecuteAsync(null);
        ((ExportDialogViewModel)fixture.Dialogs.Current!).ConfirmCommand.Execute(null);
        await running;
    }

    // Runs one export that is expected to fail and returns its single notice, after checking that nothing else changed.
    private static async Task<Notification> FailingExport(BacklogFixture fixture, ArchiveExporter exporter, string path)
    {
        var canUndo = fixture.History.CanUndo;
        var canRedo = fixture.History.CanRedo;
        var store = fixture.StoreSnapshot();
        var files = DirectorySnapshot.Capture(fixture.DataPath);
        using var page = NewExportPage(fixture, new FakeFileDialogs { SaveAsAnswer = path }, exporter);

        await ExportOnce(fixture, page);

        Assert.AreEqual(store, fixture.StoreSnapshot());
        files.AssertEqual(DirectorySnapshot.Capture(fixture.DataPath));
        Assert.AreEqual(canUndo, fixture.History.CanUndo);
        Assert.AreEqual(canRedo, fixture.History.CanRedo);
        Assert.IsFalse(fixture.Dialogs.IsOpen);
        var notice = fixture.Notifications.Items.Single();
        Assert.AreEqual(NotificationKind.Error, notice.Kind);
        Assert.AreEqual("The archive could not be exported", notice.Title);
        StringAssert.EndsWith(notice.Detail, " Your data is unchanged.");
        return notice;
    }

    private static readonly byte[] OlderExport = "an older export"u8.ToArray();

    // 6a "file locked": the notice says the file is open in another program; that file keeps its bytes.
    [TestMethod, TestCategory("Unit")]
    public async Task ExportToAFileOpenInAnotherProgram_SaysSo_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        fixture.Service.Create("a step on the session history", "");
        using var target = new TempFolder();
        var path = target.Combine("open.json");
        await File.WriteAllBytesAsync(path, OlderExport);

        Notification notice;
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            notice = await FailingExport(fixture, NewExporter(fixture), path);
        }

        Assert.AreEqual(ArchiveExporter.InUseCause + " Your data is unchanged.", notice.Detail);
        CollectionAssert.AreEqual(OlderExport, await File.ReadAllBytesAsync(path));
        Assert.AreEqual(1, Directory.GetFiles(target.Path).Length, "no temp file is left");
    }

    // 6a: the folder chosen in Save As is gone by the time the file is written.
    [TestMethod, TestCategory("Unit")]
    public async Task ExportIntoAFolderThatNoLongerExists_SaysSo_AndCreatesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();

        var notice = await FailingExport(fixture, NewExporter(fixture), target.Combine("gone", "export.json"));

        Assert.AreEqual(Todo2026.Core.Storage.StoreFailure.FolderMissing + " Your data is unchanged.", notice.Detail);
        Assert.IsFalse(Directory.Exists(target.Combine("gone")));
    }

    // 6a: the writer fails before the temporary file replaces the target; the existing file is intact.
    [TestMethod, TestCategory("Unit")]
    public async Task AWriterFailure_KeepsTheExistingFile_AndChangesNothing()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        fixture.Service.Create("a step on the session history", "");
        using var target = new TempFolder();
        var path = target.Combine("kept.json");
        await File.WriteAllBytesAsync(path, OlderExport);
        var exporter = NewExporter(fixture);
        exporter.BeforeMoveForTests = () => throw new IOException("Injected writer failure.");

        await FailingExport(fixture, exporter, path);

        CollectionAssert.AreEqual(OlderExport, await File.ReadAllBytesAsync(path));
        Assert.AreEqual(1, Directory.GetFiles(target.Path).Length, "no temp file is left");
    }

    // ---- The Save As folder of the session (D-22) ----

    // Save As opens in the folder of the last successful export of the session; a new root (restart, Data Path reload) builds a
    // new exporter, so Save As opens in Documents again.
    [TestMethod, TestCategory("Unit")]
    public async Task SaveAs_OpensInTheFolderOfTheLastExport_AndANewRootStartsInDocuments()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        Directory.CreateDirectory(target.Combine("a"));
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = target.Combine("a", "x.json") };
        using var page = NewExportPage(fixture, fileDialogs, NewExporter(fixture));

        await ExportOnce(fixture, page);
        fileDialogs.SaveAsAnswer = null;
        await ExportOnce(fixture, page);

        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        Assert.AreEqual(documents, fileDialogs.SaveAsRequests[0].InitialFolder);
        Assert.AreEqual(target.Combine("a"), fileDialogs.SaveAsRequests[1].InitialFolder);

        var restarted = new FakeFileDialogs();
        using var newRootPage = NewExportPage(fixture, restarted, NewExporter(fixture));
        await ExportOnce(fixture, newRootPage);
        Assert.AreEqual(documents, restarted.SaveAsRequests.Single().InitialFolder);
    }

    // A failed export does not move the remembered folder.
    [TestMethod, TestCategory("Unit")]
    public async Task AFailedExport_KeepsTheRememberedFolder()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        Directory.CreateDirectory(target.Combine("a"));
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = target.Combine("a", "x.json") };
        using var page = NewExportPage(fixture, fileDialogs, NewExporter(fixture));

        await ExportOnce(fixture, page);
        fileDialogs.SaveAsAnswer = target.Combine("gone", "y.json");
        await ExportOnce(fixture, page);
        fileDialogs.SaveAsAnswer = null;
        await ExportOnce(fixture, page);

        Assert.AreEqual("The archive could not be exported", fixture.Notifications.Items[1].Title);
        Assert.AreEqual(target.Combine("a"), fileDialogs.SaveAsRequests[2].InitialFolder);
    }

    // ARCH-05 idempotency edge on the page: the same range exported twice to the same file (the second time through the overwrite
    // prompt of Save As) leaves one file with the same ITEMs in the same order; the data and both histories are unchanged.
    [TestMethod, TestCategory("Unit")]
    public async Task ExportingTheSameRangeTwice_ToTheSameFile_KeepsTheSameItems_AndChangesNoData()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        fixture.Service.Create("a step on the session history", "");
        using var target = new TempFolder();
        var path = target.Combine("twice.json");
        using var page = NewExportPage(fixture, new FakeFileDialogs { SaveAsAnswer = path }, NewExporter(fixture));
        var canUndo = fixture.History.CanUndo;
        var store = fixture.StoreSnapshot();

        await ExportOnce(fixture, page);
        var first = ReadJson(path);
        Assert.AreEqual(store, fixture.StoreSnapshot());
        await ExportOnce(fixture, page);
        var second = ReadJson(path);

        Assert.AreEqual(first.GetProperty("items").GetRawText(), second.GetProperty("items").GetRawText());
        CollectionAssert.AreEqual(AllTitles, Titles(second));
        Assert.AreEqual(1, Directory.GetFiles(target.Path).Length);
        Assert.AreEqual(store, fixture.StoreSnapshot());
        Assert.AreEqual(canUndo, fixture.History.CanUndo);
        Assert.IsFalse(fixture.History.CanRedo);
    }

    // ---- DOCX (ARCH-06) ----

    // The DOCX choice reaches Save As (filter and name) and the file is a valid Word document (no "unreadable content").
    [TestMethod, TestCategory("Unit")]
    public async Task Export_AsDocx_UsesTheDocxSaveAs_AndWritesAValidDocument()
    {
        using var fixture = BacklogFixture.Create(Today);
        SeedAroundTheRange(fixture);
        using var target = new TempFolder();
        var path = target.Combine("chosen.docx");
        var fileDialogs = new FakeFileDialogs { SaveAsAnswer = path };
        using var page = NewExportPage(fixture, fileDialogs);

        var running = page.ExportCommand.ExecuteAsync(null);
        var dialog = (ExportDialogViewModel)fixture.Dialogs.Current!;
        dialog.IsDocx = true;
        dialog.ConfirmCommand.Execute(null);
        await running;

        var request = fileDialogs.SaveAsRequests.Single();
        Assert.AreEqual("Word document (*.docx)|*.docx", request.Filter);
        Assert.AreEqual("docx", request.DefaultExtension);
        Assert.AreEqual("Todo2026-archive-2026-11-09_2026-11-21.docx", request.FileName);
        using (var document = WordprocessingDocument.Open(path, isEditable: false))
        {
            var errors = new OpenXmlValidator(DocumentFormat.OpenXml.FileFormatVersions.Office2019).Validate(document).ToList();
            Assert.AreEqual(0, errors.Count, string.Join("; ", errors.Select(error => error.Description)));
            var text = document.MainDocumentPart!.Document!.Body!.InnerText;
            foreach (var title in AllTitles)
            {
                StringAssert.Contains(text, title);
            }
        }

        Assert.AreEqual(NotificationKind.Info, fixture.Notifications.Items.Single().Kind);
        Assert.AreEqual(1, Directory.GetFiles(target.Path).Length, "no temp file is left");
    }

    // ---- The dialog view (D-20 keys and Tab order), shown through the real DialogOverlay ----

    private static readonly DateOnly DialogOldest = new(2026, 11, 1);
    private static readonly DateOnly DialogNewest = new(2026, 11, 30);

    // Runs the body with an export dialog open in the real overlay; the count is 3 for every valid range.
    private static void WithDialogView(Action<DialogHost, ExportDialogViewModel, ExportDialogView, Task<ExportRequest?>, Window> body)
    {
        WpfTestHost.Run(() =>
        {
            var host = new DialogHost();
            var overlay = new DialogOverlay { DataContext = host };
            var window = WpfTestHost.Show(new Grid { Children = { overlay } }, 900, 700);
            window.Activate();
            try
            {
                var dialog = new ExportDialogViewModel(DialogOldest, DialogNewest, (from, to) => from <= to ? 3 : 0);
                var result = host.ShowAsync(dialog);
                WpfTestHost.DoIdle();
                var view = Descendants<ExportDialogView>(overlay).Single();
                body(host, dialog, view, result, window);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in Descendants<T>(child))
            {
                yield return nested;
            }
        }
    }

    private static IInputElement? Next(Window window, UIElement from)
    {
        from.Focus();
        from.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        WpfTestHost.DoEvents();
        return FocusManager.GetFocusedElement(window);
    }

    // The Tab cycle: From, To, the format group (one stop, on the chosen format), the delete option (plan 06-13), Cancel, Export,
    // and back to From.
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_TabCycle_IsFromToFormatDeleteCancelExport()
    {
        WithDialogView((_, _, view, _, window) =>
        {
            var from = WpfTestHost.Find<Button>(view, "ExportDialog.From");
            var to = WpfTestHost.Find<Button>(view, "ExportDialog.To");
            var json = WpfTestHost.Find<RadioButton>(view, "ExportDialog.Json");
            var delete = WpfTestHost.Find<CheckBox>(view, "ExportDialog.Delete");
            var cancel = WpfTestHost.Find<Button>(view, "ExportDialog.Cancel");
            var export = WpfTestHost.Find<Button>(view, "ExportDialog.Export");

            Assert.AreSame(to, Next(window, from));
            Assert.AreSame(json, Next(window, to));
            Assert.AreSame(delete, Next(window, json), "the format group is one Tab stop");
            Assert.AreSame(cancel, Next(window, delete));
            Assert.AreSame(export, Next(window, cancel));
            Assert.AreSame(from, Next(window, export), "Tab cycles inside the dialog");
            Assert.AreEqual("From", System.Windows.Automation.AutomationProperties.GetName(from));
            Assert.AreEqual("To", System.Windows.Automation.AutomationProperties.GetName(to));
        });
    }

    // The format is two radio buttons with the D-20 labels; Right on JSON selects DOCX and the focus follows.
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_RightOnJson_SelectsDocx()
    {
        WithDialogView((_, dialog, view, _, window) =>
        {
            var json = WpfTestHost.Find<RadioButton>(view, "ExportDialog.Json");
            var docx = WpfTestHost.Find<RadioButton>(view, "ExportDialog.Docx");
            Assert.AreEqual("JSON - all data, structured", json.Content);
            Assert.AreEqual("DOCX - a document to read", docx.Content);
            Assert.IsTrue(json.IsChecked);

            json.Focus();
            WpfTestHost.PressKey(json, Key.Right);

            Assert.AreEqual(ArchiveExportFormat.Docx, dialog.Format);
            Assert.IsTrue(docx.IsChecked);
            Assert.AreSame(docx, FocusManager.GetFocusedElement(window));

            WpfTestHost.PressKey(docx, Key.Left);
            Assert.AreEqual(ArchiveExportFormat.Json, dialog.Format);
        });
    }

    // The count line and the range hint follow the view model.
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_ShowsTheCountLine_AndTheHintOnlyForAnImpossibleRange()
    {
        WithDialogView((_, dialog, view, _, _) =>
        {
            Assert.AreEqual("3 ITEM(s) in this range", WpfTestHost.Find<TextBlock>(view, "ExportDialog.Count").Text);
            Assert.IsFalse(WpfTestHost.Exists(view, "ExportDialog.RangeHint"));

            dialog.PickFromCommand.Execute(new DateOnly(2026, 12, 5));
            WpfTestHost.DoEvents();

            Assert.IsTrue(WpfTestHost.Exists(view, "ExportDialog.RangeHint"));
            Assert.AreEqual(
                "The start date must not be later than the end date.",
                WpfTestHost.Find<TextBlock>(view, "ExportDialog.RangeHint").Text);
            Assert.AreEqual("No items in this range.", WpfTestHost.Find<TextBlock>(view, "ExportDialog.Count").Text);
            Assert.IsFalse(WpfTestHost.Find<Button>(view, "ExportDialog.Export").IsEnabled);
        });
    }

    // A first Esc with the From popup open closes only the popup; a second Esc cancels the dialog.
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_Esc_ClosesTheOpenPopupFirst_ThenCancels()
    {
        WithDialogView((host, _, view, result, _) =>
        {
            var from = WpfTestHost.Find<Button>(view, "ExportDialog.From");
            var popup = (Popup)view.FindName("FromPopup");
            WpfTestHost.Click(from);
            Assert.IsTrue(popup.IsOpen, "the calendar popup opens from the date field");
            var selector = (DateSelectorView)view.FindName("FromSelector");

            WpfTestHost.PressKey(selector, Key.Escape);

            Assert.IsFalse(popup.IsOpen);
            Assert.IsTrue(host.IsOpen, "the dialog stays open");

            WpfTestHost.PressKey(from, Key.Escape);

            Assert.IsFalse(host.IsOpen);
            Assert.IsTrue(result.IsCompleted);
            Assert.IsNull(result.Result);
        });
    }

    // Enter on the DOCX radio button confirms (the format group is not a button), with the chosen format.
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_EnterOnTheDocxRadioButton_Confirms()
    {
        WithDialogView((host, dialog, view, result, _) =>
        {
            var docx = WpfTestHost.Find<RadioButton>(view, "ExportDialog.Docx");
            dialog.IsDocx = true;
            WpfTestHost.DoEvents();
            docx.Focus();

            WpfTestHost.PressKey(docx, Key.Enter);

            Assert.IsFalse(host.IsOpen);
            Assert.AreEqual(new ExportRequest(DialogOldest, DialogNewest, ArchiveExportFormat.Docx), result.Result);
        });
    }

    // Enter on a focused button runs that button: on Cancel it cancels.
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_EnterOnCancel_Cancels()
    {
        WithDialogView((host, _, view, result, _) =>
        {
            var cancel = WpfTestHost.Find<Button>(view, "ExportDialog.Cancel");
            cancel.Focus();

            WpfTestHost.PressKey(cancel, Key.Enter);

            Assert.IsFalse(host.IsOpen);
            Assert.IsNull(result.Result);
        });
    }

    // Enter while Export is disabled does nothing: the dialog stays open (2a).
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_EnterWhileExportIsDisabled_KeepsTheDialogOpen()
    {
        WithDialogView((host, dialog, view, _, _) =>
        {
            dialog.PickFromCommand.Execute(new DateOnly(2026, 12, 5));
            WpfTestHost.DoEvents();
            var json = WpfTestHost.Find<RadioButton>(view, "ExportDialog.Json");
            json.Focus();

            WpfTestHost.PressKey(json, Key.Enter);

            Assert.IsTrue(host.IsOpen);
        });
    }

    // A day picked in the calendar popup becomes the date of the field and closes the popup.
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_PickingADay_SetsTheDate_AndClosesThePopup()
    {
        WithDialogView((_, dialog, view, _, _) =>
        {
            var to = WpfTestHost.Find<Button>(view, "ExportDialog.To");
            var popup = (Popup)view.FindName("ToPopup");
            WpfTestHost.Click(to);
            Assert.IsTrue(popup.IsOpen);
            var selector = (DateSelectorView)view.FindName("ToSelector");

            selector.PickCommand!.Execute(new DateOnly(2026, 11, 20));
            WpfTestHost.DoEvents();

            Assert.AreEqual(new DateOnly(2026, 11, 20), dialog.ToDate);
            Assert.IsFalse(popup.IsOpen);
            Assert.IsFalse(selector.IsClearVisible, "both dates are required: no Clear");
        });
    }

    private static readonly string[] DialogButtons = ["ExportDialog.From", "ExportDialog.To", "ExportDialog.Cancel", "ExportDialog.Export"];

    private static ExportDialogViewModel NewBusyDialog() =>
        new(DialogOldest, DialogNewest, (_, _) => 3, new ExportRequest(DialogOldest, DialogNewest, ArchiveExportFormat.Docx))
        {
            IsBusy = true,
        };

    // D-22: the busy dialog in the real overlay: "Exporting…" in place of the count line, every control disabled, and Esc and
    // Enter change nothing; only the code that opened it closes it.
    [TestMethod, TestCategory("Wpf")]
    public void DialogView_Busy_ShowsExporting_DisablesEveryControl_AndIgnoresEscAndEnter()
    {
        WpfTestHost.Run(() =>
        {
            var host = new DialogHost();
            var overlay = new DialogOverlay { DataContext = host };
            var window = WpfTestHost.Show(new Grid { Children = { overlay } }, 900, 700);
            window.Activate();
            try
            {
                var busy = NewBusyDialog();
                var shown = host.ShowAsync(busy);
                WpfTestHost.DoIdle();
                var view = Descendants<ExportDialogView>(overlay).Single();

                Assert.AreEqual("Exporting…", WpfTestHost.Find<TextBlock>(view, "ExportDialog.Count").Text);
                foreach (var id in DialogButtons)
                {
                    Assert.IsFalse(WpfTestHost.Find<Button>(view, id).IsEnabled, id);
                }

                Assert.IsFalse(WpfTestHost.Find<RadioButton>(view, "ExportDialog.Json").IsEnabled);
                Assert.IsFalse(WpfTestHost.Find<RadioButton>(view, "ExportDialog.Docx").IsEnabled);
                Assert.IsFalse(WpfTestHost.Find<CheckBox>(view, "ExportDialog.Delete").IsEnabled, "the delete option too (plan 06-13)");

                WpfTestHost.PressKey(view, Key.Escape);
                WpfTestHost.PressKey(view, Key.Enter);

                Assert.AreSame(busy, host.Current, "Esc and Enter change nothing");
                Assert.IsFalse(shown.IsCompleted);

                busy.Finish();
                Assert.IsFalse(host.IsOpen);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Pitfall 18: while the export dialog is busy, closing the window is cancelled (the close guard of plan 06-10 extended).
    [TestMethod, TestCategory("Wpf")]
    public void MainWindow_WhileTheExportDialogIsBusy_CannotBeClosed()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var busy = NewBusyDialog();
            var shown = dashboard.Dialogs.ShowAsync(busy);
            WpfTestHost.DoEvents();
            try
            {
                window.Close();
                WpfTestHost.DoEvents();

                Assert.IsNotNull(PresentationSource.FromVisual(window), "the close is cancelled while the export writes");
                Assert.IsTrue(window.IsVisible);
            }
            finally
            {
                busy.Finish();
            }

            Assert.IsTrue(shown.IsCompleted);
        });
    }
}
