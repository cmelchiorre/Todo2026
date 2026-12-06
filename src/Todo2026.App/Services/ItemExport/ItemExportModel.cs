using System.Windows;

namespace Todo2026.App.Services.ItemExport;

// The neutral model "Copy item" writes its two formats from (ui-ux-specs 2.4, Copy item): the page's fields plus the Contents
// reduced to what both writers need. Nothing here is a WPF document type, so the HTML and Markdown writers are plain string work.
public sealed record ExportItem(
    string Title,
    string Description,
    IReadOnlyList<string> Tags,
    IReadOnlyList<ExportBlock> Contents,
    IReadOnlyList<ExportLink> Links);

// A LINK of the Links field. Href is null when the target cannot be turned into an address (the caption is then plain text).
public sealed record ExportLink(string Caption, string? Href);

public abstract record ExportBlock;

// One line of the Contents. Empty paragraphs are kept in the model; the writers decide what to do with them.
public sealed record ExportParagraph(IReadOnlyList<ExportInline> Inlines) : ExportBlock
{
    public bool IsEmpty => Inlines.All(inline => inline is ExportText { Text.Length: 0 });
}

public sealed record ExportList(bool Numbered, int StartIndex, TextMarkerStyle Marker, IReadOnlyList<ExportListItem> Items) : ExportBlock;

public sealed record ExportListItem(IReadOnlyList<ExportBlock> Blocks);

public abstract record ExportInline;

// A run of text with one formatting. Colors are "#RRGGBB" or null.
public sealed record ExportText(
    string Text,
    bool Bold = false,
    bool Italic = false,
    bool Underline = false,
    string? Color = null,
    string? Background = null) : ExportInline;

public sealed record ExportLineBreak : ExportInline;

// An embedded link of the Contents. Href is null when the target cannot be turned into an address.
public sealed record ExportEmbeddedLink(IReadOnlyList<ExportInline> Content, string? Href) : ExportInline;
