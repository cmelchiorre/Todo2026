using System.IO;
using System.Text.Json;
using Todo2026.App.Services.Export;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The write of Export ARCHIVE under failure (6a, D-22, T-06-29): the file goes to a temporary file in the target folder that
// replaces the target only once complete, so a failed write never leaves a partial file and never changes an existing one; the
// folder of the last successful export is remembered for the session only. Faults come from temp folders only: a target held
// open by another handle, a folder that does not exist, and the test-only hook before the move (no attribute or ACL change).
[TestClass]
public sealed class ArchiveExporterTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);
    private static readonly DateOnly From = new(2026, 11, 1);
    private static readonly DateOnly To = new(2026, 11, 30);

    private static readonly string[] ExportJsonOnly = ["export.json"];
    private static readonly string[] ExportDocxOnly = ["export.docx"];

    private static readonly byte[] OldBytes = "an older export, kept as it was"u8.ToArray();

    private static Item Archived(string title, DateOnly archivedDate)
    {
        var item = Item.Create(title, "", new DateOnly(2026, 1, 1));
        item.Status = ItemStatus.Archived;
        item.ArchivedDate = archivedDate;
        return item;
    }

    private static BacklogFixture SeededFixture()
    {
        var fixture = BacklogFixture.Create(Today);
        fixture.Items.Insert(Archived("first", new(2026, 11, 5)));
        fixture.Items.Insert(Archived("second", new(2026, 11, 20)));
        return fixture;
    }

    private static IReadOnlyList<Item> Items(BacklogFixture fixture) => fixture.ArchiveService.ItemsInRange(From, To);

    private static string[] FileNames(string folder) => [.. Directory.GetFiles(folder).Select(Path.GetFileName).Order()!];

    // 6a "file locked": another program holds the target. The write fails, the target keeps its bytes, no ".tmp" remains.
    [TestMethod, TestCategory("Unit")]
    public async Task WriteAsync_ToATargetHeldOpen_Throws_KeepsItsBytes_AndLeavesNoTempFile()
    {
        using var fixture = SeededFixture();
        using var target = new TempFolder();
        var path = target.Combine("export.json");
        await File.WriteAllBytesAsync(path, OldBytes);
        var exporter = ArchiveExportFlowTests.NewExporter(fixture);

        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            await Assert.ThrowsAsync<ExportTargetInUseException>(
                () => exporter.WriteAsync(path, ArchiveExportFormat.Json, From, To, Items(fixture)));
        }

        CollectionAssert.AreEqual(OldBytes, await File.ReadAllBytesAsync(path));
        CollectionAssert.AreEqual(ExportJsonOnly, FileNames(target.Path), "no temp file is left");
        Assert.IsNull(exporter.LastFolder, "a failed export remembers no folder");
    }

    // 6a: the chosen folder does not exist (a drive removed after Save As). Nothing is created.
    [TestMethod, TestCategory("Unit")]
    public async Task WriteAsync_IntoAFolderThatDoesNotExist_Throws_AndCreatesNothing()
    {
        using var fixture = SeededFixture();
        using var target = new TempFolder();
        var before = DirectorySnapshot.Capture(target.Path);
        var exporter = ArchiveExportFlowTests.NewExporter(fixture);

        await Assert.ThrowsAsync<DirectoryNotFoundException>(
            () => exporter.WriteAsync(target.Combine("missing", "export.json"), ArchiveExportFormat.Json, From, To, Items(fixture)));

        before.AssertEqual(DirectorySnapshot.Capture(target.Path));
        Assert.IsNull(exporter.LastFolder);
    }

    // 6a: the writer fails after the temporary file was written, before it replaces the target: the target is intact.
    [TestMethod, TestCategory("Unit")]
    public async Task WriteAsync_WhenTheWriteFailsBeforeTheMove_KeepsAnExistingTarget_AndLeavesNoTempFile()
    {
        using var fixture = SeededFixture();
        using var target = new TempFolder();
        var path = target.Combine("export.docx");
        await File.WriteAllBytesAsync(path, OldBytes);
        var exporter = ArchiveExportFlowTests.NewExporter(fixture);
        exporter.BeforeMoveForTests = () => throw new IOException("Injected writer failure.");

        await Assert.ThrowsAsync<IOException>(
            () => exporter.WriteAsync(path, ArchiveExportFormat.Docx, From, To, Items(fixture)));

        CollectionAssert.AreEqual(OldBytes, await File.ReadAllBytesAsync(path));
        CollectionAssert.AreEqual(ExportDocxOnly, FileNames(target.Path), "no temp file is left");
        Assert.IsNull(exporter.LastFolder);
    }

    // D-22: the folder of the last successful export, for this exporter (one per composition root) only; a new one starts empty.
    [TestMethod, TestCategory("Unit")]
    public async Task LastFolder_IsTheFolderOfTheLastSuccessfulExport_AndANewExporterStartsEmpty()
    {
        using var fixture = SeededFixture();
        using var target = new TempFolder();
        var exporter = ArchiveExportFlowTests.NewExporter(fixture);
        Assert.IsNull(exporter.LastFolder);
        Directory.CreateDirectory(target.Combine("a"));

        await exporter.WriteAsync(target.Combine("a", "x.json"), ArchiveExportFormat.Json, From, To, Items(fixture));

        Assert.AreEqual(target.Combine("a"), exporter.LastFolder);
        Assert.IsNull(ArchiveExportFlowTests.NewExporter(fixture).LastFolder, "a restart or a reload builds a new exporter");
    }

    // ARCH-05 idempotency edge: the same range written twice to the same file leaves one file with the same ITEMs in the same
    // order; only exportedAt differs.
    [TestMethod, TestCategory("Unit")]
    public async Task WriteAsync_Twice_ToTheSameFile_LeavesOneFile_WithTheSameItems()
    {
        using var fixture = SeededFixture();
        using var target = new TempFolder();
        var path = target.Combine("export.json");
        var exporter = ArchiveExportFlowTests.NewExporter(fixture);

        await exporter.WriteAsync(path, ArchiveExportFormat.Json, From, To, Items(fixture));
        var first = await File.ReadAllBytesAsync(path);
        fixture.Time.SetDate(Today.AddDays(1));
        await exporter.WriteAsync(path, ArchiveExportFormat.Json, From, To, Items(fixture));
        var second = await File.ReadAllBytesAsync(path);

        CollectionAssert.AreEqual(ExportJsonOnly, FileNames(target.Path));
        using var firstJson = JsonDocument.Parse(first);
        using var secondJson = JsonDocument.Parse(second);
        Assert.AreEqual(
            firstJson.RootElement.GetProperty("items").GetRawText(),
            secondJson.RootElement.GetProperty("items").GetRawText());
        Assert.AreNotEqual(
            firstJson.RootElement.GetProperty("exportedAt").GetString(),
            secondJson.RootElement.GetProperty("exportedAt").GetString());
    }

    // WR-04: the export never writes over the data of the application: the store, its log or anything under Files.
    [TestMethod, TestCategory("Unit")]
    [DataRow("Todo2026.db")]
    [DataRow("Todo2026-log.db")]
    [DataRow(@"Files\2026\11\note-a.docx")]
    [DataRow(@"FILES\new.json")]
    public async Task WriteAsync_OntoTheDataOfTheApplication_IsRefused_AndChangesNothing(string relative)
    {
        using var fixture = SeededFixture();
        var managed = Path.Combine(fixture.DataPath, @"Files\2026\11\note-a.docx");
        Directory.CreateDirectory(Path.GetDirectoryName(managed)!);
        await File.WriteAllBytesAsync(managed, OldBytes);
        var items = Items(fixture);
        var before = DirectorySnapshot.Capture(fixture.DataPath);
        var exporter = ArchiveExportFlowTests.NewExporter(fixture);

        var refusal = await Assert.ThrowsExactlyAsync<ExportTargetIsAppDataException>(
            () => exporter.WriteAsync(Path.Combine(fixture.DataPath, relative), ArchiveExportFormat.Json, From, To, items));

        Assert.AreEqual(ArchiveExporter.AppDataCause, ArchiveExporter.DescribeFailure(refusal));
        before.AssertEqual(DirectorySnapshot.Capture(fixture.DataPath));
        Assert.IsNull(exporter.LastFolder);
    }

    // WR-04: paths are compared as resolved too, so a junction that leads into Files is refused.
    [TestMethod, TestCategory("Unit")]
    public async Task WriteAsync_ThroughAJunctionIntoFiles_IsRefused()
    {
        using var fixture = SeededFixture();
        using var outside = new TempFolder();
        var folder = Path.Combine(fixture.DataPath, @"Files\2026\11");
        Directory.CreateDirectory(folder);
        var managed = Path.Combine(folder, "note-a.docx");
        await File.WriteAllBytesAsync(managed, OldBytes);
        var junction = outside.Combine("shortcut");
        if (!Junction.TryCreate(junction, folder))
        {
            Assert.Inconclusive("The file system refused to create a junction.");
        }

        try
        {
            var exporter = ArchiveExportFlowTests.NewExporter(fixture);

            await Assert.ThrowsExactlyAsync<ExportTargetIsAppDataException>(
                () => exporter.WriteAsync(Path.Combine(junction, "note-a.docx"), ArchiveExportFormat.Docx, From, To, Items(fixture)));

            CollectionAssert.AreEqual(OldBytes, await File.ReadAllBytesAsync(managed));
        }
        finally
        {
            Junction.Remove(junction);
        }
    }

    // WR-04: the rest of the Data Path is not the application's (it can be a folder such as Documents), so it stays usable.
    [TestMethod, TestCategory("Unit")]
    [DataRow("export.json")]
    [DataRow(@"Files-backup\export.json")]
    public async Task WriteAsync_ElsewhereInTheDataPath_IsAllowed(string relative)
    {
        using var fixture = SeededFixture();
        var path = Path.Combine(fixture.DataPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await ArchiveExportFlowTests.NewExporter(fixture).WriteAsync(path, ArchiveExportFormat.Json, From, To, Items(fixture));

        Assert.IsTrue(File.Exists(path));
    }

    // The plain cause of the 6a notice: a file open in another program says so (StoreFailure's in-use text names the data file
    // and another Todo2026); every other cause is the StoreFailure text.
    [TestMethod, TestCategory("Unit")]
    public void DescribeFailure_NamesAFileOpenElsewhere_AndOtherwiseUsesTheStoreFailureText()
    {
        Assert.AreEqual(
            "The file is open in another program. Close it and export again.",
            ArchiveExporter.DescribeFailure(new ExportTargetInUseException(new UnauthorizedAccessException())));
        Assert.AreEqual(StoreFailure.FolderMissing, ArchiveExporter.DescribeFailure(new DirectoryNotFoundException()));
        var other = new IOException("There is not enough space on the disk.");
        Assert.AreEqual(StoreFailure.Describe(other), ArchiveExporter.DescribeFailure(other));
    }
}
