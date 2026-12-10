using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.Core.Links;

namespace Todo2026.App.ViewModels;

// What a row of the ITEM PAGE Links control shows (D-05, D-06): the kind icon and the caption, with the target kept for the
// commands of the row and shown as the caption's tooltip. A value with record equality, like TagBadgeViewModel, so the rows are
// rebuilt only when the draft's LINKs really changed. The Index (the position in Draft.Links) identifies the row, because two
// LINKs may be identical (duplicates are allowed, ITEM-11).
public sealed record LinkRowViewModel(int Index, string Caption, string Target)
{
    // The name of the row's pencil (EditItem.EditLink), so a screen reader says which LINK it edits.
    public string EditAutomationName => $"Edit LINK '{Caption}'";

    // The name of the row's caption button (EditItem.OpenLink), so a screen reader says what activating it does.
    public string OpenAutomationName => $"Open LINK '{Caption}'";

    // The name of the row's "x" (EditItem.RemoveLink, D-05), so a screen reader says which LINK it removes.
    public string RemoveAutomationName => $"Remove LINK '{Caption}'";

    // The icon resource of the row (D-06, D-27), from the target text only (LinkKinds never touches the disk). Derived from
    // Target, so it takes no part in the value equality of the record.
    public string IconKey => IconKeyOf(LinkKinds.Of(Target));

    // The coloured icon of a file (its shell icon), a folder (the yellow shell folder) or a web address (a coloured globe); null
    // for the other kinds, which keep the outline icon of IconKey. Derived from Target, so outside the record's value equality.
    public ImageSource? ColorIcon => LinkIcons.Of(Target);

    public bool HasColorIcon => ColorIcon is not null;

    public static string IconKeyOf(LinkKind kind) => kind switch
    {
        LinkKind.WebPage => "Icon.Globe",
        LinkKind.MailAddress or LinkKind.Email => "Icon.Envelope",
        LinkKind.Note => "Icon.DocumentText",
        LinkKind.Folder => "Icon.Folder",
        LinkKind.File => "Icon.Document",
        _ => "Icon.Link",
    };
}
