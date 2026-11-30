using System.Text.Json;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Export;

public sealed record ArchiveExportEnvelope(
    string Format, int FormatVersion, DateTimeOffset ExportedAt, DateOnly From, DateOnly To, int ItemCount,
    IReadOnlyList<ArchiveExportItem> Items);

// RED skeleton (06-02 Task 1): the envelope constants and the serializer options are not in place yet.
public static class JsonArchiveWriter
{
    public static void Write(Stream stream, DateTimeOffset exportedAt, DateOnly from, DateOnly to, IReadOnlyList<Item> items) =>
        JsonSerializer.Serialize(
            stream, new ArchiveExportEnvelope("", 0, exportedAt, from, to, 0, [.. items.Select(ArchiveExportItem.From)]));
}
