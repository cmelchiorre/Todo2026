namespace Todo2026.Core.Actions;

// The declarative registry (ui-ux-specs §2). Phase 2 adds the BACKLOG capture and the ITEM PAGE Close rows (P-10).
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

    public static readonly ActionDefinition BacklogCreateItem = new(
        "Backlog.CreateItem",
        "Backlog",
        "New item",
        ["Ctrl+N"],
        "Primary button \"New item\" in the BACKLOG page header");

    // The capture dialog rows use the dialog's own Surface (D-26): Esc is bound by several dialogs on the Backlog
    // prefix, they are never open together, so each dialog is its own surface and Esc stays unique within it.
    public static readonly ActionDefinition BacklogCreateItemConfirm = new(
        "Backlog.CreateItem:Confirm",
        "Backlog.CaptureDialog",
        "Create",
        ["Enter"],
        "Primary button \"Create\" in the capture dialog; also Enter in the Title field");

    public static readonly ActionDefinition BacklogCreateItemCancel = new(
        "Backlog.CreateItem:Cancel",
        "Backlog.CaptureDialog",
        "Cancel",
        ["Esc"],
        "Secondary button \"Cancel\" in the capture dialog; also Esc, or dismissal");

    public static readonly ActionDefinition EditItemClose = new(
        "EditItem.Close",
        "EditItem",
        "Close",
        ["Esc"],
        "Circular \"×\" as the first control of the ITEM PAGE top bar");

    public static readonly ActionDefinition BacklogOpenEditItem = new(
        "Backlog.OpenEditItem",
        "Backlog",
        "Edit",
        [],
        "Double-click on the card body; clicks on the card's own controls do not open the ITEM PAGE");

    public static readonly ActionDefinition BacklogToggleStatus = new(
        "Backlog.ToggleStatus",
        "Backlog",
        "Status icon (OPEN / SCHEDULED)",
        [],
        "Circular icon button on the card, next to the Archive/Delete control; shows the current Status, click switches OPEN and SCHEDULED");

    public static readonly ActionDefinition BacklogArchiveOrDelete = new(
        "Backlog.ArchiveOrDelete",
        "Backlog",
        "Archive or delete",
        [],
        "Circular icon button on the card (archive-box icon). Opens the three-choice dialog.");

    public static readonly ActionDefinition BacklogApplyDefaultOrder = new(
        "Backlog.ApplyDefaultOrder",
        "Backlog",
        "Default order",
        [],
        "Button \"Default order\" in the filtering area, with a sort icon. Disabled while filtered results are shown.");

    // Manual ordering is a mouse drag on the grip handle only; there is no keyboard alternative in Phase 2 (D-14).
    public static readonly ActionDefinition BacklogMoveItem = new(
        "Backlog.MoveItem",
        "Backlog",
        "Grip handle (drag)",
        [],
        "Drag the card by its grip handle on the left edge to the target position. Disabled while filtered results are shown; the drag handle is hidden then.");

    // The Archive/Delete dialog has its own Surface (D-26), like the capture dialog: both bind Esc and are never open together.
    public static readonly ActionDefinition BacklogArchiveOrDeleteArchive = new(
        "Backlog.ArchiveOrDelete:Archive",
        "Backlog.ArchiveDialog",
        "Archive",
        [],
        "Button \"Archive\" in the dialog (primary).");

    public static readonly ActionDefinition BacklogArchiveOrDeleteDelete = new(
        "Backlog.ArchiveOrDelete:Delete",
        "Backlog.ArchiveDialog",
        "Delete",
        [],
        "Button \"Delete\" in the dialog, in a neutral (non-saturated) style, not the primary accent.");

    public static readonly ActionDefinition BacklogArchiveOrDeleteCancel = new(
        "Backlog.ArchiveOrDelete:Cancel",
        "Backlog.ArchiveDialog",
        "Cancel",
        ["Esc"],
        "Button \"Cancel\" in the dialog; also Esc, or dismissal.");

    // Undo and Redo have no surface prefix and are grouped under Application (ui-ux-specs §2.1).
    public static readonly ActionDefinition Undo = new(
        "Undo",
        "Application",
        "Undo",
        ["Ctrl+Z"],
        "Circular icon button on the BACKLOG, ARCHIVE and SETTINGS page headers; disabled when the history is empty");

    public static readonly ActionDefinition Redo = new(
        "Redo",
        "Application",
        "Redo",
        ["Ctrl+Y", "Ctrl+Shift+Z"],
        "Circular icon button next to Undo, with the same rules");

    // The DASHBOARD main menu actions.
    public static IReadOnlyList<ActionDefinition> Dashboard { get; } =
    [
        DashboardShowBacklog,
        DashboardShowArchive,
        DashboardShowSetting,
    ];

    // Actions bound on the main window, so they work whatever has focus. Dialog-scoped rows are not here:
    // their Enter and Esc are bound by the dialog view itself.
    public static IReadOnlyList<ActionDefinition> WindowLevel { get; } =
    [
        DashboardShowBacklog,
        DashboardShowArchive,
        DashboardShowSetting,
        BacklogCreateItem,
        EditItemClose,
        Undo,
        Redo,
    ];

    public static IReadOnlyList<ActionDefinition> All { get; } =
    [
        DashboardShowBacklog,
        DashboardShowArchive,
        DashboardShowSetting,
        BacklogCreateItem,
        BacklogCreateItemConfirm,
        BacklogCreateItemCancel,
        EditItemClose,
        BacklogOpenEditItem,
        BacklogToggleStatus,
        BacklogArchiveOrDelete,
        BacklogArchiveOrDeleteArchive,
        BacklogArchiveOrDeleteDelete,
        BacklogArchiveOrDeleteCancel,
        BacklogApplyDefaultOrder,
        BacklogMoveItem,
        Undo,
        Redo,
    ];
}
