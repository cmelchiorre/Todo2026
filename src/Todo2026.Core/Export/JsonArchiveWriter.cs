using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Export;

// The JSON export file (D-18): { format, formatVersion, exportedAt, from, to, itemCount, items[] }.
public sealed record ArchiveExportEnvelope(
    string Format,
    int FormatVersion,
    DateTimeOffset ExportedAt,
    DateOnly From,
    DateOnly To,
    int ItemCount,
    IReadOnlyList<ArchiveExportItem> Items);

// Writes the JSON export of the ARCHIVE (ARCH-06, D-18) with System.Text.Json (BCL, no package): UTF-8 without BOM (the
// serializer writes no BOM to a stream), indented, camelCase, dates as yyyy-MM-dd, exportedAt as ISO 8601 with its offset, null
// fields written as null. The relaxed encoder writes non-ASCII BMP text literally (the file is never embedded in HTML);
// supplementary-plane characters may still be escaped (research Pitfall 15). Items are written in the order given
// (ArchivedDate desc from ArchiveOrdering).
public static class JsonArchiveWriter
{
    public const string FormatName = "Todo2026 archive export";

    public const int FormatVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static void Write(Stream stream, DateTimeOffset exportedAt, DateOnly from, DateOnly to, IReadOnlyList<Item> items)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(items);
        var envelope = new ArchiveExportEnvelope(
            FormatName, FormatVersion, exportedAt, from, to, items.Count, [.. items.Select(ArchiveExportItem.From)]);
        JsonSerializer.Serialize(stream, envelope, Options);
    }
}
