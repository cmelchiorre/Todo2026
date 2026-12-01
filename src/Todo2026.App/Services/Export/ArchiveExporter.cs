using System.Globalization;
using System.IO;
using Todo2026.Core.Domain;
using Todo2026.Core.Export;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;

namespace Todo2026.App.Services.Export;

// The file format of an export (Export ARCHIVE step 2): JSON keeps the data in structured form, DOCX is a document to read.
public enum ArchiveExportFormat
{
    Json,
    Docx,
}

// Writes one export file (Export ARCHIVE steps 4-6, ARCH-05, ARCH-06, D-22): the Save As details of a format, and the write
// itself. The file is written to a temporary file beside the target and moved over the target only once it is complete, so a
// failed export never leaves a partial file and never damages an existing one (6a). The format choice and Save As are UI
// concerns, so this lives in the App; the writers in Core and in Services/Export own the content of the file.
public sealed class ArchiveExporter(StartupResult startup, TimeProvider time)
{
    public const string InUseCause = "The file is open in another program. Close it and export again.";

    // The fully qualified Data Path managed LINK targets resolve against in a DOCX (DocxArchiveWriter needs it qualified).
    private readonly string _dataPath = startup.DataPath;

    // Test-only seam (like DataPathMover.AfterCopyForTests): awaited, when set, after the temporary file is complete and before it
    // replaces the target, so a test can hold the write open (the busy dialog) or make it fail there (6a). Never set by the app.
    public Func<Task>? BeforeMoveForTests { get; set; }

    public string? LastFolder { get; private set; }

    public static string DescribeFailure(Exception exception) => StoreFailure.Describe(exception);

    // Export ARCHIVE step 4: "Todo2026-archive-<From>_<To>.<ext>", the dates as yyyy-MM-dd in the invariant culture, so the name
    // is the same whatever the USER's regional settings (a culture with another calendar never changes the year).
    public static string SuggestedFileName(DateOnly from, DateOnly to, ArchiveExportFormat format) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Todo2026-archive-{from:yyyy-MM-dd}_{to:yyyy-MM-dd}.{Extension(format)}");

    public static string Extension(ArchiveExportFormat format) => format == ArchiveExportFormat.Docx ? "docx" : "json";

    // The Save As filter of the chosen format (step 4: "filtered on the chosen format").
    public static string FileFilter(ArchiveExportFormat format) =>
        format == ArchiveExportFormat.Docx ? "Word document (*.docx)|*.docx" : "JSON file (*.json)|*.json";

    // Writes the ITEMs to targetPath on a background task. The ITEMs must be copies read on the UI thread (ArchiveService
    // .ItemsInRange): no store access happens here (T-06-28). The temporary file "<file name>.<guid>.tmp" sits in the target
    // folder, so the final File.Move is a rename on the same volume; overwrite is allowed because Save As has already asked (5b).
    // On any failure the temporary file is deleted best effort and the exception reaches the caller, which shows the notice (6a).
    public Task WriteAsync(string targetPath, ArchiveExportFormat format, DateOnly from, DateOnly to, IReadOnlyList<Item> items)
    {
        ArgumentException.ThrowIfNullOrEmpty(targetPath);
        ArgumentNullException.ThrowIfNull(items);
        var exportedAt = time.GetLocalNow();
        var dataPath = _dataPath;
        var beforeMove = BeforeMoveForTests;

        return Task.Run(async () =>
        {
            var target = Path.GetFullPath(targetPath);
            var folder = Path.GetDirectoryName(target) ?? throw new IOException("The export file has no folder.");
            var temp = Path.Combine(folder, $"{Path.GetFileName(target)}.{Guid.NewGuid():N}.tmp");
            try
            {
                // ReadWrite: the Open XML package of a DOCX reads back what it writes, so its stream must be readable and seekable.
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                {
                    if (format == ArchiveExportFormat.Docx)
                    {
                        DocxArchiveWriter.Write(stream, from, to, items, dataPath);
                    }
                    else
                    {
                        JsonArchiveWriter.Write(stream, exportedAt, from, to, items);
                    }

                    stream.Flush(flushToDisk: true);
                }

                if (beforeMove is not null)
                {
                    await beforeMove().ConfigureAwait(false);
                }

                File.Move(temp, target, overwrite: true);
            }
            catch
            {
                DeleteBestEffort(temp);
                throw;
            }
        });
    }

    private static void DeleteBestEffort(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Left behind: the export still reports its own failure, which is what the USER needs to know.
        }
    }
}

public sealed class ExportTargetInUseException(Exception inner) : IOException(ArchiveExporter.InUseCause, inner);
