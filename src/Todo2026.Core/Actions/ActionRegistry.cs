namespace Todo2026.Core.Actions;

// The declarative registry. Phase 1 registers only the DASHBOARD actions (P-10).
public static class ActionRegistry
{
    public static readonly ActionDefinition DashboardShowBacklog = new(
        "Dashboard.ShowBacklog",
        "Dashboard",
        "Backlog",
        ["Ctrl+1"],
        "Click on the Backlog item in the DASHBOARD main menu");

    public static readonly ActionDefinition DashboardShowArchive = new(
        "Dashboard.ShowArchive",
        "Dashboard",
        "Archive",
        ["Ctrl+2"],
        "Click on the Archive item in the DASHBOARD main menu");

    public static readonly ActionDefinition DashboardShowSetting = new(
        "Dashboard.ShowSetting",
        "Dashboard",
        "Settings",
        ["Ctrl+3"],
        "Click on the Settings item in the DASHBOARD main menu");

    public static IReadOnlyList<ActionDefinition> Dashboard { get; } =
    [
        DashboardShowBacklog,
        DashboardShowArchive,
        DashboardShowSetting,
    ];

    public static IReadOnlyList<ActionDefinition> WindowLevel => Dashboard;

    public static IReadOnlyList<ActionDefinition> All => Dashboard;
}
