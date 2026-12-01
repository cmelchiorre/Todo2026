using Todo2026.Core.Domain;
using Todo2026.Core.Startup;

namespace Todo2026.App.Services.Export;

public enum ArchiveExportFormat
{
    Json,
    Docx,
}

public sealed class ArchiveExporter(StartupResult startup, TimeProvider time)
{
    private readonly StartupResult _startup = startup;
    private readonly TimeProvider _time = time;

    public static string SuggestedFileName(DateOnly from, DateOnly to, ArchiveExportFormat format) => "";

    public static string Extension(ArchiveExportFormat format) => "";

    public static string FileFilter(ArchiveExportFormat format) => "";

    public Task WriteAsync(string targetPath, ArchiveExportFormat format, DateOnly from, DateOnly to, IReadOnlyList<Item> items)
    {
        _ = (_startup, _time);
        return Task.CompletedTask;
    }
}
