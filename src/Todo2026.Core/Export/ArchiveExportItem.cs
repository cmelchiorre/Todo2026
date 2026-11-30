using Todo2026.Core.Contents;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Export;

// The Contents of an exported ITEM: the plain text (link captions included) and the html fragment, from the same walk (D-17).
public sealed record ExportContents(string Text, string Html);

public sealed record ExportReminder(DateOnly Date, int? IntervalDays);

public sealed record ExportLink(string Caption, string Target);

// One ITEM of the JSON export (D-18): every data field of the ITEM (system-use-cases *Export ARCHIVE*), camelCase through the
// serializer policy. No Id and no Status: every exported ITEM is ARCHIVED, and the ids mean nothing outside the store.
public sealed record ArchiveExportItem(
    string Title,
    string Description,
    ExportContents Contents,
    IReadOnlyList<string> Tags,
    string Priority,
    DateOnly? Deadline,
    ExportReminder? Reminder,
    IReadOnlyList<ExportLink> Links,
    DateOnly CreatedDate,
    DateOnly? ArchivedDate,
    DateOnly LastModifiedDate)
{
    // A field-by-field copy like Item.Clone: the lists are copied into new collections, never shared with the ITEM.
    public static ArchiveExportItem From(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var document = ContentsWalker.Walk(item.Contents);
        return new(
            item.Title,
            item.Description,
            new(ContentsWalker.ToText(document), HtmlFragment.From(document)),
            [.. item.Tags],
            item.Priority.ToString(),
            item.Deadline,
            item.Reminder is null ? null : new(item.Reminder.Date, item.Reminder.IntervalDays),
            [.. item.Links.Select(link => new ExportLink(link.Caption, link.Target))],
            item.CreatedDate,
            item.ArchivedDate,
            item.LastModifiedDate);
    }
}
