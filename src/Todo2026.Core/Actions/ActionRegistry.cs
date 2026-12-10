namespace Todo2026.Core.Actions;

// The declarative registry (ui-ux-specs §2). Phase 2 adds the BACKLOG capture and the ITEM PAGE Close rows (P-10);
// Phase 3 adds the ITEM PAGE rows of §2.4 (Title, Description, Priority, Deadline, Reminder, Save, unsaved-changes dialog);
// Phase 4 adds the filter, TAG and Contents rows (P4-01); Phase 5 adds the Links rows; Phase 6 adds the ARCHIVE and Change Data
// Path rows.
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
        ["Ctrl+Enter"],
        "Double-click on the card body; clicks on the card's own controls do not open the ITEM PAGE; also Enter on the focused card");

    public static readonly ActionDefinition BacklogToggleStatus = new(
        "Backlog.ToggleStatus",
        "Backlog",
        "Status icon (OPEN / SCHEDULED)",
        ["Ctrl+P"],
        "Circular icon button on the card, next to the Archive/Delete control; shows the current Status, click switches OPEN and SCHEDULED");

    public static readonly ActionDefinition BacklogUnscheduleAll = new(
        "Backlog.UnscheduleAll",
        "Backlog",
        "Unschedule all",
        ["Ctrl+Shift+P"],
        "Keyboard only.");

    public static readonly ActionDefinition BacklogUnscheduleAllConfirm = new(
        "Backlog.UnscheduleAll:Confirm",
        "Backlog.UnscheduleDialog",
        "Unschedule all",
        ["Enter"],
        "Primary button \"Unschedule all\" in the confirmation dialog (Color.Accent), with the initial focus");

    public static readonly ActionDefinition BacklogUnscheduleAllCancel = new(
        "Backlog.UnscheduleAll:Cancel",
        "Backlog.UnscheduleDialog",
        "Cancel",
        ["Esc"],
        "Button \"Cancel\" in the dialog; also Esc, or dismissal");

    public static readonly ActionDefinition BacklogArchiveOrDelete = new(
        "Backlog.ArchiveOrDelete",
        "Backlog",
        "Archive or delete",
        ["Ctrl+Delete"],
        "Circular icon button on the card (archive-box icon). Opens the three-choice dialog.");

    public static readonly ActionDefinition BacklogApplyDefaultOrder = new(
        "Backlog.ApplyDefaultOrder",
        "Backlog",
        "Default order",
        ["Ctrl+D"],
        "Button \"Default order\" in the filtering area, with a sort icon. Disabled while filtered results are shown.");

    // Manual ordering is a mouse drag only, of the grip handle or the card body; there is no keyboard alternative (D-14).
    public static readonly ActionDefinition BacklogMoveItem = new(
        "Backlog.MoveItem",
        "Backlog",
        "Card or grip handle (drag)",
        [],
        "Drag the card, by its grip handle or anywhere on its surface except the Status and Archive/Delete buttons, to the target position. Disabled while filtered results are shown; the drag handle is hidden then.");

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

    // The ITEM PAGE rows of ui-ux-specs §2.4 that Phase 3 realizes (Title, Description, Priority, Deadline, Reminder,
    // Save). Save (Ctrl+S) and EditTitle (Ctrl+T) are window-level; the other rows are controls of the page.
    public static readonly ActionDefinition EditItemEditTitle = new(
        "EditItem.EditTitle",
        "EditItem",
        "Title",
        ["Ctrl+T"],
        "Click in the Title field at the top of the column");

    public static readonly ActionDefinition EditItemEditDescription = new(
        "EditItem.EditDescription",
        "EditItem",
        "Add a description…",
        ["Ctrl+D"],
        "Click in the Description field, below the Title");

    // Ctrl+G reaches the tag entry whatever has the focus on the ITEM PAGE. Like Ctrl+D it is bound on the page view, not on the
    // window (Ctrl+D is the window-level key of Backlog.ApplyDefaultOrder).
    public static readonly ActionDefinition EditItemEditTags = new(
        "EditItem.EditTags",
        "EditItem",
        "Tags",
        ["Ctrl+G"],
        "Click in the entry of the tag bar, below the Description");

    public static readonly ActionDefinition EditItemEditPriority = new(
        "EditItem.EditPriority",
        "EditItem",
        "Priority",
        [],
        "Priority control in the top bar (icon + value); opens a selector with Highest, High, Medium, Low");

    public static readonly ActionDefinition EditItemSetDeadline = new(
        "EditItem.SetDeadline",
        "EditItem",
        "Deadline",
        [],
        "Deadline control in the top bar (calendar icon, plus the date when set); opens the date selection control");

    public static readonly ActionDefinition EditItemSetDeadlineClear = new(
        "EditItem.SetDeadline:ClearDeadline",
        "EditItem",
        "Clear",
        [],
        "Button \"Clear\" inside the open date selection control");

    public static readonly ActionDefinition EditItemClearDeadline = new(
        "EditItem.ClearDeadline",
        "EditItem",
        "Clear deadline",
        [],
        "Small circular \"×\" on the Deadline control, shown only when a Deadline is set");

    public static readonly ActionDefinition EditItemSetReminder = new(
        "EditItem.SetReminder",
        "EditItem",
        "Reminder",
        [],
        "Reminder control in the top bar (bell icon, plus the date when set); opens the Reminder editor dialog");

    // The Reminder editor is a dialog, so its row has its own surface, like every other dialog.
    public static readonly ActionDefinition EditItemReminderEditorClear = new(
        "EditItem.SetReminder.ReminderEditor:ClearReminder",
        "EditItem.ReminderDialog",
        "Clear reminder",
        [],
        "Button \"Clear reminder\" inside the open Reminder editor");

    public static readonly ActionDefinition EditItemClearReminder = new(
        "EditItem.ClearReminder",
        "EditItem",
        "Clear reminder",
        [],
        "Small circular \"×\" on the Reminder control, shown only when a Reminder is set");

    public static readonly ActionDefinition EditItemRefreshReminder = new(
        "EditItem.RefreshReminder",
        "EditItem",
        "Refresh reminder",
        [],
        "Refresh icon on the Reminder control, shown only when the Reminder is expired and recurring");

    public static readonly ActionDefinition EditItemSave = new(
        "EditItem.Save",
        "EditItem",
        "Save",
        ["Ctrl+S"],
        "Primary button \"Save\" at the end of the top bar");

    // Shortcut only, no control. MainWindow also takes the key before the focused element does: a focused button would
    // otherwise treat Ctrl+Enter as a click.
    public static readonly ActionDefinition EditItemSaveAndClose = new(
        "EditItem.SaveAndClose",
        "EditItem",
        "Save and close",
        ["Ctrl+Enter"],
        "Keyboard only");

    // Shortcut only, no control: toggles the Status of the draft OPEN / SCHEDULED. Ctrl+P is also Backlog.ToggleStatus on a card; the
    // two never coexist (the BACKLOG PAGE is not active while the ITEM PAGE is open).
    public static readonly ActionDefinition EditItemToggleStatus = new(
        "EditItem.ToggleStatus",
        "EditItem",
        "Toggle Scheduled",
        ["Ctrl+P"],
        "Keyboard only");

    // Shortcut only, no control: raises / lowers the Priority of the draft one level. Window-level, but the Contents editor
    // keeps Ctrl+Up / Ctrl+Down (paragraph move) because the focused editor handles the key before the window binding sees it.
    public static readonly ActionDefinition EditItemPriorityUp = new(
        "EditItem.PriorityUp",
        "EditItem",
        "Raise priority",
        ["Ctrl+Up"],
        "Keyboard only");

    public static readonly ActionDefinition EditItemPriorityDown = new(
        "EditItem.PriorityDown",
        "EditItem",
        "Lower priority",
        ["Ctrl+Down"],
        "Keyboard only");

    // Shortcut only, no control. Ctrl+C keeps copying the selection; this copies the whole ITEM as HTML plus Markdown.
    public static readonly ActionDefinition EditItemCopyItem = new(
        "EditItem.CopyItem",
        "EditItem",
        "Copy item",
        ["Ctrl+Shift+C"],
        "Keyboard only");

    // The unsaved-changes dialog is its own surface (ui-ux-specs §2 Rules): its Esc must not collide with EditItem.Close.
    public static readonly ActionDefinition EditItemCloseSave = new(
        "EditItem.Close:Save",
        "EditItem.CloseDialog",
        "Save",
        [],
        "Primary button \"Save\" in the unsaved-changes dialog");

    public static readonly ActionDefinition EditItemCloseDiscard = new(
        "EditItem.Close:Discard",
        "EditItem.CloseDialog",
        "Discard",
        [],
        "Button \"Discard\" in the unsaved-changes dialog");

    public static readonly ActionDefinition EditItemCloseCancel = new(
        "EditItem.Close:Cancel",
        "EditItem.CloseDialog",
        "Cancel",
        ["Esc"],
        "Button \"Cancel\" in the unsaved-changes dialog; also Esc");

    // Phase 4 rows (ui-ux-specs §2.3, §2.4, §2.6). A key written "in the field", "in the tag bar" or "in the editor" is bound by
    // that element's own view with ActionKeyBindings.CreateScoped, so each such row has its own Surface (like the dialog
    // surfaces of D-26): Esc in the tag bar or the filter field never clashes with the page-level EditItem.Close (Esc). None
    // of these rows is window-level and none is added to WindowLevel.
    public static readonly ActionDefinition BacklogFilter = new(
        "Backlog.Filter",
        "Backlog.FilterField",
        "Filter by text or #tag",
        ["Enter"],
        "Text field in the filtering area; triggered by Enter in the field, or by the circular search button next to it");

    public static readonly ActionDefinition BacklogFilterClear = new(
        "Backlog.Filter:Clear",
        "Backlog.FilterField",
        "Clear filter",
        ["Esc"],
        "Circular \"×\" button shown inside the filter field while it is non-empty; also Esc while the field has focus");

    // Window-level: Ctrl+F works wherever the focus is on the page. Archive.Filter:Focus shares the gesture and is reached through
    // this binding, which routes to the current page (as Ctrl+N does).
    public static readonly ActionDefinition BacklogFilterFocus = new(
        "Backlog.Filter:Focus",
        "Backlog",
        "Search",
        ["Ctrl+F"],
        "Keyboard only");

    public static readonly ActionDefinition EditItemAddTag = new(
        "EditItem.AddTag",
        "EditItem.TagBar",
        "#tag",
        [],
        "Type # in the tag bar");

    public static readonly ActionDefinition EditItemAddTagSelectExisting = new(
        "EditItem.AddTag:SelectExisting",
        "EditItem.TagBar",
        "Tag suggestion",
        ["Enter"],
        "Click a suggested TAG, or type a terminator (space, tab, Enter) after the name; Enter on a highlighted suggestion");

    public static readonly ActionDefinition EditItemAddTagCancel = new(
        "EditItem.AddTag:Cancel",
        "EditItem.TagBar",
        "Cancel",
        ["Esc"],
        "Esc while typing in the tag bar");

    public static readonly ActionDefinition EditItemRemoveTag = new(
        "EditItem.RemoveTag",
        "EditItem.TagBar",
        "Remove tag",
        [],
        "Circular \"×\" on each TAG badge in the tag bar");

    public static readonly ActionDefinition EditItemReorderTags = new(
        "EditItem.ReorderTags",
        "EditItem.TagBar",
        "Tag (drag)",
        [],
        "Click on the body of a TAG badge in the tag bar and drag it to the target position");

    public static readonly ActionDefinition EditItemEditContent = new(
        "EditItem.EditContent",
        "EditItem",
        "Add content…",
        [],
        "Click in the Contents editor; focus goes into the editor");

    // Ctrl+K belongs to the Contents editor view only (the key is bound on that element), so the row has its own surface.
    public static readonly ActionDefinition EditItemEditLink = new(
        "EditItem.EditContent:EditLink",
        "EditItem.Contents",
        "Link",
        ["Ctrl+K"],
        "Circular link icon in the Contents toolbar; opens the link dialog for the current selection or embedded link");

    // The list rows of the Contents editor (ui-ux-specs §2.4, "Lists in Contents"). The editor handles these keys itself: the
    // native list commands act on the whole list, and the native Tab leaves the editor.
    public static readonly ActionDefinition EditItemBulletedList = new(
        "EditItem.EditContent:BulletedList",
        "EditItem.Contents",
        "Bulleted list",
        ["Ctrl+Shift+L", "Ctrl+-"],
        "list-bullet icon toggle in the Contents toolbar");

    public static readonly ActionDefinition EditItemNumberedList = new(
        "EditItem.EditContent:NumberedList",
        "EditItem.Contents",
        "Numbered list",
        ["Ctrl+Shift+N"],
        "numbered-list icon toggle in the Contents toolbar");

    public static readonly ActionDefinition EditItemIndentListItem = new(
        "EditItem.EditContent:IndentListItem",
        "EditItem.Contents",
        "Nest list line",
        ["Tab"],
        "Keyboard only, while the caret or selection is on a list line");

    public static readonly ActionDefinition EditItemOutdentListItem = new(
        "EditItem.EditContent:OutdentListItem",
        "EditItem.Contents",
        "Un-nest list line",
        ["Shift+Tab"],
        "Keyboard only, while the caret or selection is on a list line");

    // Phase 5 rows (ui-ux-specs §2.4). The Links actions form the surface of the Links control: the Esc of EditItem.MoveLink
    // cancels a drag on that control only and is consumed there, so it never clashes with the page-level EditItem.Close (Esc).
    // None of these rows is window-level and none is added to WindowLevel.
    public static readonly ActionDefinition EditItemAddLinkManual = new(
        "EditItem.AddLink:Manual",
        "EditItem.Links",
        "Add link",
        [],
        "Button \"Add link\" on the Links control; opens the link dialog.");

    public static readonly ActionDefinition EditItemAddLinkCreateAndLink = new(
        "EditItem.AddLink:CreateAndLink",
        "EditItem.Links",
        "New document",
        [],
        "Button \"New document\" on the Links control");

    public static readonly ActionDefinition EditItemEditLinkRow = new(
        "EditItem.EditLink",
        "EditItem.Links",
        "Edit link",
        [],
        "Circular pencil icon on each row of the Links list. Also, Ctrl-click on the row of the link list.");

    public static readonly ActionDefinition EditItemRemoveLink = new(
        "EditItem.RemoveLink",
        "EditItem.Links",
        "Remove link",
        [],
        "Circular \"×\" on each row of the Links list; opens the confirmation dialog.");

    public static readonly ActionDefinition EditItemMoveLink = new(
        "EditItem.MoveLink",
        "EditItem.Links",
        "Row or grip handle (drag)",
        ["Esc"],
        "Drag a row of the Links list, by its grip handle or anywhere on it except the caption, the pencil and the \"×\", to the target position. Esc while dragging");

    public static readonly ActionDefinition EditItemOpenLink = new(
        "EditItem.OpenLink",
        "EditItem.Links",
        "Open link",
        [],
        "Click on the caption of a LINK in the Links list. On an embedded link in the Contents: Ctrl+Click while the Contents are "
        + "editable (a plain click places the caret; the pointer is a hand while Ctrl is held over the link, and the tooltip reads "
        + "\"Ctrl+Click to open\"); a plain click in read-only mode.");

    // Ctrl+N on the SETTINGS page reaches this row through the existing window binding of Backlog.CreateItem, which routes
    // the gesture to the current page: two window bindings of one gesture would make the second unreachable. The two rows
    // therefore sit on different surfaces and the unique-per-surface rule holds.
    public static readonly ActionDefinition SettingsCreateNewTag = new(
        "Settings.CreateNewTag",
        "Settings",
        "New TAG",
        ["Ctrl+N"],
        "Primary button \"New TAG\" in the header of the TAG list (Color.Accent)");

    public static readonly ActionDefinition SettingsEditTag = new(
        "Settings.EditTag",
        "Settings",
        "Edit TAG",
        [],
        "Circular pencil icon on each TAG badge in the TAG list");

    public static readonly ActionDefinition SettingsDeleteTag = new(
        "Settings.DeleteTag",
        "Settings",
        "Delete TAG",
        [],
        "Circular \"×\" on each TAG badge in the TAG list");

    // Phase 6 rows (ui-ux-specs §2.5, and the Change Data Path rows of §2.6). Card and page actions live on the "Archive" surface;
    // the keys written "in the dialog" or "in the field" belong to their own surfaces (the D-26 pattern), so the Enter and Esc of
    // the ARCHIVE filter field never clash with the BACKLOG filter field or a dialog. None of these rows is window-level and none
    // is added to WindowLevel.
    public static readonly ActionDefinition ArchiveOpenItem = new(
        "Archive.OpenItem",
        "Archive",
        "View",
        [],
        "Double-click on the card body. Clicks on the card's own controls (Reopen) do not open the ITEM PAGE; also Enter on the focused card");

    public static readonly ActionDefinition ArchiveReopenItem = new(
        "Archive.ReopenItem",
        "Archive",
        "Reopen",
        [],
        "Circular icon button on the card (arrow-uturn-left icon). Opens the confirmation dialog");

    public static readonly ActionDefinition ArchiveReopenItemConfirm = new(
        "Archive.ReopenItem:Confirm",
        "Archive.ReopenDialog",
        "Reopen",
        ["Enter"],
        "Primary button \"Reopen\" in the confirmation dialog (Color.Accent)");

    public static readonly ActionDefinition ArchiveReopenItemCancel = new(
        "Archive.ReopenItem:Cancel",
        "Archive.ReopenDialog",
        "Cancel",
        ["Esc"],
        "Button \"Cancel\" in the dialog; also Esc, or dismissal");

    // Bound on the card, never on the window: it acts on the selected card only (as Ctrl+Delete of Backlog.ArchiveOrDelete).
    public static readonly ActionDefinition ArchiveDeleteItem = new(
        "Archive.DeleteItem",
        "Archive",
        "Delete",
        ["Ctrl+Delete"],
        "Keyboard only, on the selected card");

    public static readonly ActionDefinition ArchiveFilter = new(
        "Archive.Filter",
        "Archive.FilterField",
        "Filter by text or #tag",
        ["Enter"],
        "Text field in the filtering area; triggered by Enter in the field, or by the circular search button next to it");

    public static readonly ActionDefinition ArchiveFilterClear = new(
        "Archive.Filter:Clear",
        "Archive.FilterField",
        "Clear filter",
        ["Esc"],
        "Circular \"×\" button shown inside the filter field while it is non-empty; also Esc while the field has focus");

    public static readonly ActionDefinition ArchiveFilterFocus = new(
        "Archive.Filter:Focus",
        "Archive",
        "Search",
        ["Ctrl+F"],
        "Keyboard only");

    public static readonly ActionDefinition ArchiveSortBy = new(
        "Archive.SortBy",
        "Archive",
        "Sort by",
        [],
        "Two-segment toggle in the filtering area: Archive date, Relevance");

    public static readonly ActionDefinition ArchiveExport = new(
        "Archive.Export",
        "Archive",
        "Export",
        [],
        "Button \"Export\" on the ARCHIVE PAGE, outside the filtering area. Opens the export dialog");

    public static readonly ActionDefinition SettingsChangeDataPath = new(
        "Settings.ChangeDataPath",
        "Settings.DataPathField",
        "Change",
        ["Enter"],
        "Button \"Change\" next to the browse control of the Data Path field; also Enter in the field");

    public static readonly ActionDefinition SettingsChangeDataPathMove = new(
        "Settings.ChangeDataPath:Move",
        "Settings.MoveDialog",
        "Move",
        [],
        "Primary button \"Move\" in the confirmation dialog (Color.Accent)");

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

    // Shortcut only, no control: shows the commands and keyboard shortcuts of the active page (BACKLOG, ARCHIVE, ITEM PAGE).
    // Window-level and taken before the focused element, because TextBox and RichTextBox read Ctrl+H as Backspace.
    public static readonly ActionDefinition ShowHelp = new(
        "ShowHelp",
        "Application",
        "Help",
        ["Ctrl+H"],
        "Keyboard only");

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
        BacklogApplyDefaultOrder,
        BacklogUnscheduleAll,
        BacklogFilterFocus,
        EditItemClose,
        EditItemSave,
        EditItemSaveAndClose,
        EditItemToggleStatus,
        EditItemPriorityUp,
        EditItemPriorityDown,
        EditItemCopyItem,
        EditItemEditTitle,
        Undo,
        Redo,
        ShowHelp,
    ];

    public static IReadOnlyList<ActionDefinition> All { get; } =
    [
        DashboardShowBacklog,
        DashboardShowArchive,
        DashboardShowSetting,
        BacklogCreateItem,
        EditItemClose,
        BacklogOpenEditItem,
        BacklogToggleStatus,
        BacklogUnscheduleAll,
        BacklogUnscheduleAllConfirm,
        BacklogUnscheduleAllCancel,
        BacklogArchiveOrDelete,
        BacklogArchiveOrDeleteArchive,
        BacklogArchiveOrDeleteDelete,
        BacklogArchiveOrDeleteCancel,
        BacklogApplyDefaultOrder,
        BacklogMoveItem,
        EditItemEditTitle,
        EditItemEditDescription,
        EditItemEditTags,
        EditItemEditPriority,
        EditItemSetDeadline,
        EditItemSetDeadlineClear,
        EditItemClearDeadline,
        EditItemSetReminder,
        EditItemReminderEditorClear,
        EditItemClearReminder,
        EditItemRefreshReminder,
        EditItemSave,
        EditItemSaveAndClose,
        EditItemToggleStatus,
        EditItemPriorityUp,
        EditItemPriorityDown,
        EditItemCopyItem,
        EditItemCloseSave,
        EditItemCloseDiscard,
        EditItemCloseCancel,
        BacklogFilter,
        BacklogFilterClear,
        BacklogFilterFocus,
        EditItemAddTag,
        EditItemAddTagSelectExisting,
        EditItemAddTagCancel,
        EditItemRemoveTag,
        EditItemReorderTags,
        EditItemEditContent,
        EditItemEditLink,
        EditItemBulletedList,
        EditItemNumberedList,
        EditItemIndentListItem,
        EditItemOutdentListItem,
        EditItemAddLinkManual,
        EditItemAddLinkCreateAndLink,
        EditItemEditLinkRow,
        EditItemRemoveLink,
        EditItemMoveLink,
        EditItemOpenLink,
        SettingsCreateNewTag,
        SettingsEditTag,
        SettingsDeleteTag,
        ArchiveOpenItem,
        ArchiveReopenItem,
        ArchiveReopenItemConfirm,
        ArchiveReopenItemCancel,
        ArchiveDeleteItem,
        ArchiveFilter,
        ArchiveFilterClear,
        ArchiveFilterFocus,
        ArchiveSortBy,
        ArchiveExport,
        SettingsChangeDataPath,
        SettingsChangeDataPathMove,
        Undo,
        Redo,
        ShowHelp,
    ];
}
