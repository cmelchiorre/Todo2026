namespace Todo2026.App.ViewModels;

// What a TAG badge shows: the name and the TAG's color as "#RRGGBB". A null Color means "no TAG with this name",
// which renders the neutral badge (P4-08). UI Automation reads AutomationStatus as ItemStatus.
public sealed record TagBadgeViewModel(string Name, string? Color)
{
    public string AutomationStatus => Color ?? "neutral";

    // The name of the "x" on the ITEM PAGE tag bar (EditItem.RemoveTag), so a screen reader says which TAG it removes.
    public string RemoveAutomationName => $"Remove tag '{Name}'";
}
