using Todo2026.Core.Domain;

namespace Todo2026.Core.Search;

// What the BACKLOG filter reads of an ITEM: plain strings only, so Core never touches FlowDocument XAML.
// The caller supplies the Contents plain text (Contents without embedded links, architectural-decisions 1.4).
public sealed record SearchableItem(
    Guid Id,
    string Title,
    string Description,
    string ContentsText,
    IReadOnlyList<string> Tags)
{
    public static SearchableItem From(Item item, string contentsText) =>
        new(item.Id, item.Title, item.Description, contentsText, [.. item.Tags]);
}
