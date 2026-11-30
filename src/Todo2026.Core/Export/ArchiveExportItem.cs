using Todo2026.Core.Contents;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Export;

public sealed record ExportContents(string Text, string Html);

public sealed record ExportReminder(DateOnly Date, int? IntervalDays);

public sealed record ExportLink(string Caption, string Target);

// RED skeleton (06-02 Task 1).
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
    public static ArchiveExportItem From(Item item)
    {
        var document = ContentsWalker.Walk(item.Contents);
        return new(
            item.Title, item.Description, new(ContentsWalker.ToText(document), HtmlFragment.From(document)), [], "", null, null, [],
            item.CreatedDate, item.ArchivedDate, item.LastModifiedDate);
    }
}
