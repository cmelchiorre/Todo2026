namespace Todo2026.App.ViewModels;

// What a row of the ITEM PAGE Links control shows (D-05): the caption, with the target kept for the commands of the row. A value
// with record equality, like TagBadgeViewModel, so the rows are rebuilt only when the draft's LINKs really changed. The Index (the
// position in Draft.Links) identifies the row, because two LINKs may be identical (duplicates are allowed, ITEM-11).
public sealed record LinkRowViewModel(int Index, string Caption, string Target)
{
    // The name of the row's pencil (EditItem.EditLink), so a screen reader says which LINK it edits.
    public string EditAutomationName => $"Edit LINK '{Caption}'";

    // RED skeleton: the kind icon follows in the GREEN commit of plan 05-15.
    public string IconKey => Target.Length >= 0 ? "Icon.Link" : "";
}
