using System.Globalization;
using System.IO;
using Todo2026.App.Services.Links;
using Todo2026.Core.Domain;
using Todo2026.Core.Export;
using Todo2026.Core.Links;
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
    // The cause of a 6a notice when the target is open in another program (Word holding the previous export, say).
    // StoreFailure.InUse speaks of the data file and of another Todo2026, which is not what happened here.
    public const string InUseCause = "The file is open in another program. Close it and export again.";

    // The cause of the 6a notice for a target that is data of the application: the export would replace it, and a deleting export
    // could then delete the export itself together with the managed files.
    public const string AppDataCause = "Todo2026 keeps its own data there. Choose another place for the export.";

    private const int ErrorSharingViolation = 32;
    private const int ErrorLockViolation = 33;

    // The fully qualified Data Path managed LINK targets resolve against in a DOCX (DocxArchiveWriter needs it qualified).
    private readonly string _dataPath = startup.DataPath;

    // Test-only seam (like DataPathMover.AfterCopyForTests): awaited, when set, after the temporary file is complete and before it
    // replaces the target, so a test can hold the write open (the busy dialog) or make it fail there (6a). Never set by the app.
    public Func<Task>? BeforeMoveForTests { get; set; }

    // D-22: the folder of the last successful export, the initial folder of the next Save As. Session memory only: never
    // persisted, and the exporter is a singleton of the composition root, so a restart or a Data Path reload starts empty.
    // Set after a successful move only; a failed export leaves it as it was.
    public string? LastFolder { get; private set; }

    // The plain cause of the 6a notice: a target open in another program says so; every other cause is the StoreFailure text
    // (missing folder, no permission, the system's own message for a full disk).
    public static string DescribeFailure(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (exception is ExportTargetIsAppDataException)
        {
            return AppDataCause;
        }

        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is ExportTargetInUseException || IsSharingViolation(current))
            {
                return InUseCause;
            }
        }

        return StoreFailure.Describe(exception);
    }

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
    // A target that is data of the application is refused before anything is written (ExportTargetIsAppDataException).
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
            if (IsApplicationData(target, dataPath))
            {
                throw new ExportTargetIsAppDataException();
            }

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

                ReplaceTarget(temp, target);
                LastFolder = folder;
            }
            catch
            {
                // Every failure path, the move included: the temporary file goes, the target is as it was (6a, T-06-29).
                DeleteBestEffort(temp);
                throw;
            }
        });
    }

    // The data of the application in the Data Path: the store, its log and everything under Files. Other files there are the
    // USER's. Both sides are compared as written and as resolved, so a junction or a link that leads there is covered.
    private static bool IsApplicationData(string target, string dataPath)
    {
        string[] own = [StoreFile.FileName, StoreFile.LogFileName, ManagedPath.FilesFolder];
        string[] targets = [target, Resolved(target)];
        return own
            .Select(name => Path.GetFullPath(name, dataPath))
            .SelectMany(item => new[] { item, Resolved(item) })
            .Any(item => targets.Any(path => IsAtOrUnder(path, item)));
    }

    // The real location of a path that may not exist yet: that of its nearest existing part, followed by the rest as written.
    private static string Resolved(string path)
    {
        var rest = new Stack<string>();
        for (var current = path; current is not null; current = Path.GetDirectoryName(current))
        {
            if (FinalPath.TryGet(current, out var real))
            {
                return rest.Aggregate(real, Path.Combine);
            }

            rest.Push(Path.GetFileName(current));
        }

        return path;
    }

    private static bool IsAtOrUnder(string path, string item) =>
        string.Equals(path, item, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(item.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);

    // The move over an existing target fails with "access denied" when another program holds that file (Windows reports no
    // sharing violation for a replace). An exclusive open of the target then tells "in use" from a real lack of permission.
    private static void ReplaceTarget(string temp, string target)
    {
        try
        {
            File.Move(temp, target, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && IsHeldOpen(target))
        {
            throw new ExportTargetInUseException(ex);
        }
    }

    private static bool IsHeldOpen(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            // Opened and closed at once: nothing is read or written.
            using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
            }

            return false;
        }
        catch (IOException ex) when (IsSharingViolation(ex))
        {
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool IsSharingViolation(Exception exception) =>
        exception is IOException && (exception.HResult & 0xFFFF) is ErrorSharingViolation or ErrorLockViolation;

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

// The export target is data of the application: nothing was written.
public sealed class ExportTargetIsAppDataException() : IOException(ArchiveExporter.AppDataCause);

// 6a "file locked": the export target is open in another program, so it could not be replaced (and was not changed).
public sealed class ExportTargetInUseException(Exception inner) : IOException(ArchiveExporter.InUseCause, inner);
