using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;

namespace Todo2026.App.Services;

// The text of the Help dialog, per page. The keys of a command come from the ActionRegistry, so the help cannot drift from the
// real shortcuts; only the wording is written here. Keys the registry does not hold (pointer-free rules of the page, such as the
// arrow keys on the cards) are given as literal text.
public static class HelpContent
{
    // Null when the page has no help (the SETTINGS PAGE).
    public static HelpDialogViewModel? For(ObservableObject? page) => page switch
    {
        BacklogPageViewModel => new HelpDialogViewModel("BACKLOG: commands and shortcuts", BacklogSections()),
        ArchivePageViewModel => new HelpDialogViewModel("ARCHIVE: commands and shortcuts", ArchiveSections()),
        ItemPageViewModel { IsReadOnly: true } => new HelpDialogViewModel("ITEM PAGE (view): commands and shortcuts", ViewingSections()),
        ItemPageViewModel => new HelpDialogViewModel("ITEM PAGE: commands and shortcuts", ItemPageSections()),
        _ => null,
    };

    private static IReadOnlyList<HelpSection> BacklogSections() =>
    [
        new("ITEMs",
        [
            Line(ActionRegistry.BacklogCreateItem, "New item"),
            Line(ActionRegistry.BacklogOpenEditItem, "Edit the selected ITEM", "Enter"),
            Line(ActionRegistry.BacklogToggleStatus, "Schedule or unschedule the selected ITEM"),
            Line(ActionRegistry.BacklogUnscheduleAll, "Set every scheduled ITEM back to open"),
            Line(ActionRegistry.BacklogArchiveOrDelete, "Archive or delete the selected ITEM"),
            Line(ActionRegistry.BacklogApplyDefaultOrder, "Restore the default order"),
        ]),
        new("Search and selection",
        [
            Line(ActionRegistry.BacklogFilterFocus, "Search: jump to the filter field"),
            new("Filter, then clear it", "Enter, then Esc (in the field)"),
            new("Select the next or previous card", "Down, Up"),
        ]),
        .. CommonSections(),
    ];

    private static IReadOnlyList<HelpSection> ArchiveSections() =>
    [
        new("ARCHIVED ITEMs",
        [
            new("View the selected ITEM", "Enter"),
            Line(ActionRegistry.ArchiveDeleteItem, "Delete the selected ITEM"),
        ]),
        new("Search and selection",
        [
            Line(ActionRegistry.ArchiveFilterFocus, "Search: jump to the filter field"),
            new("Filter, then clear it", "Enter, then Esc (in the field)"),
            new("Select the next or previous card", "Down, Up"),
        ]),
        .. CommonSections(),
    ];

    private static IReadOnlyList<HelpSection> ItemPageSections() =>
    [
        new("Save and close",
        [
            Line(ActionRegistry.EditItemSave, "Save"),
            Line(ActionRegistry.EditItemSaveAndClose, "Save and close"),
            Line(ActionRegistry.EditItemClose, "Close"),
            Line(ActionRegistry.EditItemCopyItem, "Copy the whole ITEM to the clipboard"),
        ]),
        new("Fields",
        [
            Line(ActionRegistry.EditItemEditTitle, "Go to the Title"),
            Line(ActionRegistry.EditItemEditDescription, "Go to the Description"),
            Line(ActionRegistry.EditItemEditTags, "Go to the tag bar"),
            new("Move between Title, Description, Tags and Contents", "Up, Down"),
        ]),
        new("Status and priority",
        [
            Line(ActionRegistry.EditItemToggleStatus, "Schedule or unschedule the ITEM"),
            Line(ActionRegistry.EditItemPriorityUp, "Raise the priority"),
            Line(ActionRegistry.EditItemPriorityDown, "Lower the priority"),
        ]),
        new("Contents",
        [
            Line(ActionRegistry.EditItemEditLink, "Add or edit a link"),
            Line(ActionRegistry.EditItemBulletedList, "Bulleted list"),
            Line(ActionRegistry.EditItemNumberedList, "Numbered list"),
            new("Nest or un-nest a list line", "Tab, Shift+Tab"),
        ]),
        new("History",
        [
            Line(ActionRegistry.Undo, "Undo the last change on this page"),
            Line(ActionRegistry.Redo, "Redo"),
            Line(ActionRegistry.ShowHelp, "Show this help"),
        ]),
    ];

    private static IReadOnlyList<HelpSection> ViewingSections() =>
    [
        new("ARCHIVED ITEM",
        [
            Line(ActionRegistry.EditItemClose, "Close"),
            Line(ActionRegistry.EditItemCopyItem, "Copy the whole ITEM to the clipboard"),
            Line(ActionRegistry.ShowHelp, "Show this help"),
        ]),
    ];

    // The history, the main menu and the help itself: the same on the BACKLOG and the ARCHIVE.
    private static IReadOnlyList<HelpSection> CommonSections() =>
    [
        new("History and navigation",
        [
            Line(ActionRegistry.Undo, "Undo the last change"),
            Line(ActionRegistry.Redo, "Redo"),
            Line(ActionRegistry.DashboardShowBacklog, "Go to the BACKLOG"),
            Line(ActionRegistry.DashboardShowArchive, "Go to the ARCHIVE"),
            Line(ActionRegistry.DashboardShowSetting, "Go to the SETTINGS"),
            Line(ActionRegistry.ShowHelp, "Show this help"),
        ]),
    ];

    // extraKeys: a key the registry row does not list (the "also Enter on the card" of a trigger).
    private static HelpEntry Line(ActionDefinition action, string description, string? extraKeys = null) =>
        new(description, string.Join(", ", extraKeys is null ? action.Shortcuts : [.. action.Shortcuts, extraKeys]));
}
