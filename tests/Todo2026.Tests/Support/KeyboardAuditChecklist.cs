using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;
using Todo2026.Core.Backlog;
using Todo2026.Core.Links;

namespace Todo2026.Tests.Support;

// How an action is reached without a pointer (D-29, UI-07).
internal enum AuditPath
{
    // A control that is a Tab stop of its page or dialog; AutomationId names it.
    TabStop,

    // A registry shortcut. AutomationId is null for a window-level key (bound on the MainWindow, works whatever has focus) and the
    // automation id of the field that binds it otherwise (the key works while that field has focus, and the field is a Tab stop).
    Shortcut,

    // A key of a dialog (Enter, Esc) written in the registry; the dialog tests of KeyboardAuditTests pin it.
    DialogKey,

    // A registry shortcut the card handles in its own code, so there is no KeyBinding to find. AutomationId names the card;
    // the audit of the page presses the key on it and checks what happens.
    CardKey,

    // No keyboard path; Reason says why.
    NotPractical,
}

// One action of the registry and its keyboard path. PageOrDialog is the page state or the dialog (DialogEntry.Name) the path is
// checked in; Key holds the registry shortcuts of a Shortcut, DialogKey or CardKey entry, joined by ", ".
internal sealed record AuditEntry(string ActionId, string PageOrDialog, AuditPath Path, string? AutomationId, string? Key, string? Reason);

// A key rule of a dialog: Enter pressed on the element TargetId (null: the element that has the initial focus) after Prepare ran,
// and what the dialog completes with ("open" when it stays open).
internal sealed record EnterRule(string? TargetId, string Outcome, Action<DialogViewModel>? Prepare = null);

// The running dialog: the view model and a reader of how it completed ("open" while it is still open).
internal sealed record DialogRun(DialogViewModel Dialog, Func<string> Outcome);

// How to open one dialog in a test, its initial focus, its Enter rules and its Esc rule (ui-ux-specs 1.11 and 2.1 Rules).
// InitialFocus is an automation id, "type:<TypeName>" for a control without one (the calendar day of the Reminder editor), or
// "type:BusyDialogView" / "type:ExportDialogView" for the panel that takes the focus of a busy state.
internal sealed record DialogEntry(
    string Name,
    Func<DialogHost, DialogRun> Open,
    string InitialFocus,
    IReadOnlyList<EnterRule> Enters,
    string EscOutcome,
    bool CyclesInsideWithNoStops = false);

internal static class KeyboardAuditChecklist
{
    // Page states (PageOrDialog of the entries that are not dialogs).
    public const string AnyPage = "Any page";
    public const string Backlog = "BACKLOG";
    public const string ItemPage = "ITEM PAGE (editable)";
    public const string DeadlineSelector = "ITEM PAGE (Deadline selector open)";
    public const string Archive = "ARCHIVE";
    public const string Settings = "SETTINGS";

    // Dialogs (DialogEntry.Name).
    public const string ArchiveDeleteDialog = "Archive/Delete dialog";
    public const string UndoConfirmation = "Undo confirmation";
    public const string RedoConfirmation = "Redo confirmation";
    public const string ReopenConfirmation = "Reopen confirmation";
    public const string UnscheduleConfirmation = "Unschedule all confirmation";
    public const string MoveDataConfirmation = "Move data confirmation";
    public const string DeleteTagConfirmation = "Delete TAG confirmation";
    public const string OpenFileConfirmation = "Open this file? confirmation";
    public const string ExportDeleteConfirmation = "Export delete confirmation";
    public const string UnsavedChangesDialog = "Unsaved changes dialog";
    public const string UnsavedChangesBlankTitleDialog = "Unsaved changes dialog (Title blank)";
    public const string ReminderEditor = "Reminder editor";
    public const string LinkDialog = "Link dialog";
    public const string RemoveLinkDialog = "Remove link dialog";
    public const string DeleteItemFilesDialog = "Delete ITEM files dialog";
    public const string ExportDeleteFilesDialog = "Export delete-files dialog";
    public const string TagEditor = "TAG editor";
    public const string ExportDialog = "Export dialog";
    public const string ExportBusyDialog = "Export busy dialog";
    public const string BusyDialog = "Busy dialog";

    private const string DragReason =
        "drag gesture of the spec trigger; a keyboard move would need new registry shortcuts (USER decision)";

    // The actions a viewed ITEM PAGE (Open ITEM for Viewing) keeps reachable by Tab, besides the read-only Title, Description and
    // Contents fields (D-10). Every other TabStop entry of the editable ITEM PAGE is disabled or absent there.
    public static readonly IReadOnlyList<string> ViewingPageActionIds = [ActionRegistry.EditItemOpenLink.Id];

    // One entry per ActionRegistry action, exactly.
    public static IReadOnlyList<AuditEntry> Entries { get; } =
    [
        // Window-level keys: the DASHBOARD menu, Undo and Redo work on every page whatever has focus.
        WindowKey(ActionRegistry.DashboardShowBacklog, AnyPage),
        WindowKey(ActionRegistry.DashboardShowArchive, AnyPage),
        WindowKey(ActionRegistry.DashboardShowSetting, AnyPage),
        WindowKey(ActionRegistry.Undo, AnyPage),
        WindowKey(ActionRegistry.Redo, AnyPage),

        // BACKLOG
        // Help is open on the BACKLOG, the ARCHIVE and the ITEM PAGE, not on the SETTINGS PAGE.
        WindowKey(ActionRegistry.ShowHelp, Backlog),
        WindowKey(ActionRegistry.BacklogCreateItem, Backlog),
        Tab(ActionRegistry.BacklogOpenEditItem, Backlog, "Backlog.Card"),
        Tab(ActionRegistry.BacklogToggleStatus, Backlog, "Card.Toggle"),
        Tab(ActionRegistry.BacklogArchiveOrDelete, Backlog, "Card.ArchiveDelete"),
        WindowKey(ActionRegistry.BacklogApplyDefaultOrder, Backlog),
        WindowKey(ActionRegistry.BacklogUnscheduleAll, Backlog),
        FieldKey(ActionRegistry.BacklogFilter, Backlog, "Backlog.Filter"),
        FieldKey(ActionRegistry.BacklogFilterClear, Backlog, "Backlog.Filter"),
        WindowKey(ActionRegistry.BacklogFilterFocus, Backlog),
        NotPractical(ActionRegistry.BacklogMoveItem, Backlog),

        // ITEM PAGE, editable (the viewing state is the subset of ViewingPageActionIds and the read-only fields)
        WindowKey(ActionRegistry.EditItemClose, ItemPage),
        WindowKey(ActionRegistry.EditItemSave, ItemPage),
        WindowKey(ActionRegistry.EditItemSaveAndClose, ItemPage),
        WindowKey(ActionRegistry.EditItemToggleStatus, ItemPage),
        WindowKey(ActionRegistry.EditItemPriorityUp, ItemPage),
        WindowKey(ActionRegistry.EditItemPriorityDown, ItemPage),
        WindowKey(ActionRegistry.EditItemCopyItem, ItemPage),
        WindowKey(ActionRegistry.EditItemEditTitle, ItemPage),
        FieldKey(ActionRegistry.EditItemEditDescription, ItemPage, "ItemPage.Description"),
        FieldKey(ActionRegistry.EditItemEditTags, ItemPage, "ItemPage.TagEntry"),
        Tab(ActionRegistry.EditItemEditPriority, ItemPage, "ItemPage.Priority"),
        Tab(ActionRegistry.EditItemSetDeadline, ItemPage, "ItemPage.Deadline"),
        Tab(ActionRegistry.EditItemSetDeadlineClear, DeadlineSelector, "DateSelector.Clear"),
        Tab(ActionRegistry.EditItemClearDeadline, ItemPage, "ItemPage.Deadline.Clear"),
        Tab(ActionRegistry.EditItemSetReminder, ItemPage, "ItemPage.Reminder"),
        Tab(ActionRegistry.EditItemClearReminder, ItemPage, "ItemPage.Reminder.Clear"),
        Tab(ActionRegistry.EditItemRefreshReminder, ItemPage, "ItemPage.Reminder.Refresh"),
        FieldKey(ActionRegistry.EditItemAddTag, ItemPage, "ItemPage.TagEntry", tab: true),
        FieldKey(ActionRegistry.EditItemAddTagSelectExisting, ItemPage, "ItemPage.TagEntry"),
        FieldKey(ActionRegistry.EditItemAddTagCancel, ItemPage, "ItemPage.TagEntry"),
        Tab(ActionRegistry.EditItemRemoveTag, ItemPage, "ItemPage.RemoveTag"),
        NotPractical(ActionRegistry.EditItemReorderTags, ItemPage),
        Tab(ActionRegistry.EditItemEditContent, ItemPage, "ItemPage.Contents"),
        FieldKey(ActionRegistry.EditItemEditLink, ItemPage, "ItemPage.Contents"),
        FieldKey(ActionRegistry.EditItemBulletedList, ItemPage, "ItemPage.Contents"),
        FieldKey(ActionRegistry.EditItemNumberedList, ItemPage, "ItemPage.Contents"),
        FieldKey(ActionRegistry.EditItemIndentListItem, ItemPage, "ItemPage.Contents"),
        FieldKey(ActionRegistry.EditItemOutdentListItem, ItemPage, "ItemPage.Contents"),
        Tab(ActionRegistry.EditItemAddLinkManual, ItemPage, "ItemPage.AddLink"),
        Tab(ActionRegistry.EditItemAddLinkCreateAndLink, ItemPage, "ItemPage.NewDocument"),
        Tab(ActionRegistry.EditItemEditLinkRow, ItemPage, "ItemPage.Link.Edit"),
        Tab(ActionRegistry.EditItemRemoveLink, ItemPage, "ItemPage.Link.Remove"),
        NotPractical(ActionRegistry.EditItemMoveLink, ItemPage),
        Tab(ActionRegistry.EditItemOpenLink, ItemPage, "ItemPage.Link.Open"),

        // ARCHIVE
        Tab(ActionRegistry.ArchiveOpenItem, Archive, "Archive.Card"),
        Tab(ActionRegistry.ArchiveReopenItem, Archive, "Archive.Card.Reopen"),
        CardKey(ActionRegistry.ArchiveDeleteItem, Archive, "Archive.Card"),
        FieldKey(ActionRegistry.ArchiveFilter, Archive, "Archive.FilterField"),
        FieldKey(ActionRegistry.ArchiveFilterClear, Archive, "Archive.FilterField"),
        // Ctrl+F reaches the ARCHIVE through the window binding of Backlog.Filter:Focus, so the field is the row's own path.
        Tab(ActionRegistry.ArchiveFilterFocus, Archive, "Archive.FilterField"),
        Tab(ActionRegistry.ArchiveSortBy, Archive, "Archive.SortBy.ArchiveDate"),
        Tab(ActionRegistry.ArchiveExport, Archive, "Archive.Export"),

        // SETTINGS. Ctrl+N of Settings.CreateNewTag reaches the page through the window binding of Backlog.CreateItem (the registry
        // note of SettingsCreateNewTag), so the button is the row's own path.
        Tab(ActionRegistry.SettingsCreateNewTag, Settings, "Settings.NewTag"),
        Tab(ActionRegistry.SettingsEditTag, Settings, "Settings.EditTag"),
        Tab(ActionRegistry.SettingsDeleteTag, Settings, "Settings.DeleteTag"),
        FieldKey(ActionRegistry.SettingsChangeDataPath, Settings, "Settings.DataPath"),

        // Dialogs
        DialogKey(ActionRegistry.BacklogUnscheduleAllConfirm, UnscheduleConfirmation, "ConfirmDialog.Confirm"),
        DialogKey(ActionRegistry.BacklogUnscheduleAllCancel, UnscheduleConfirmation, null),
        Tab(ActionRegistry.BacklogArchiveOrDeleteArchive, ArchiveDeleteDialog, "ArchiveDialog.Archive"),
        Tab(ActionRegistry.BacklogArchiveOrDeleteDelete, ArchiveDeleteDialog, "ArchiveDialog.Delete"),
        DialogKey(ActionRegistry.BacklogArchiveOrDeleteCancel, ArchiveDeleteDialog, null),
        Tab(ActionRegistry.EditItemCloseSave, UnsavedChangesDialog, "UnsavedDialog.Save"),
        Tab(ActionRegistry.EditItemCloseDiscard, UnsavedChangesDialog, "UnsavedDialog.Discard"),
        DialogKey(ActionRegistry.EditItemCloseCancel, UnsavedChangesDialog, null),
        Tab(ActionRegistry.EditItemReminderEditorClear, ReminderEditor, "ReminderDialog.Clear"),
        DialogKey(ActionRegistry.ArchiveReopenItemConfirm, ReopenConfirmation, "ConfirmDialog.Confirm"),
        DialogKey(ActionRegistry.ArchiveReopenItemCancel, ReopenConfirmation, null),
        Tab(ActionRegistry.SettingsChangeDataPathMove, MoveDataConfirmation, "ConfirmDialog.Confirm"),
    ];

    // The facts a test needs to open each dialog. The same shapes the pages build (see the view models named in the comments).
    public static IReadOnlyList<DialogEntry> DialogEntries { get; } =
    [
        new(
            ArchiveDeleteDialog,
            host => Run(host, new ArchiveDeleteDialogViewModel("First"), choice => choice.ToString()),
            "ArchiveDialog.Archive",
            [new EnterRule(null, "Archive")],
            "Cancel"),

        Confirmation(UndoConfirmation, "Undo?", "Undo it?", "Undo", focusCancelFirst: false, neutral: false),
        Confirmation(RedoConfirmation, "Redo?", "Redo it?", "Redo", focusCancelFirst: false, neutral: false),
        Confirmation(UnscheduleConfirmation, "Unschedule all?", "They will be set back to open.", "Unschedule all", focusCancelFirst: false, neutral: false),
        Confirmation(ReopenConfirmation, "Reopen ITEM?", "Reopen it?", "Reopen", focusCancelFirst: false, neutral: false),
        Confirmation(MoveDataConfirmation, "Move data?", "Todo2026 will move all its data.", "Move", focusCancelFirst: false, neutral: false),
        Confirmation(DeleteTagConfirmation, "Delete TAG?", "The TAG will be removed.", "Delete", focusCancelFirst: false, neutral: false),

        // Open LINK 3d (D-17): the safe answer is Cancel, so Cancel has the focus and a reflex Enter runs nothing.
        Confirmation(OpenFileConfirmation, "Open this file?", "x.exe can run programs on this computer.", "Open", focusCancelFirst: true, neutral: false),

        // Export ARCHIVE 3b (D-21): the irreversible deletion, neutral button, Cancel first.
        Confirmation(ExportDeleteConfirmation, "Delete exported ITEMs?", "They will be deleted.", "Delete", focusCancelFirst: true, neutral: true),

        new(
            UnsavedChangesDialog,
            host => Run(host, new UnsavedChangesDialogViewModel(true), choice => choice.ToString()),
            "UnsavedDialog.Save",
            [new EnterRule(null, "Save")],
            "Cancel"),

        // D-05: with a blank Title Save is disabled and Cancel, the safe choice, has the focus.
        new(
            UnsavedChangesBlankTitleDialog,
            host => Run(host, new UnsavedChangesDialogViewModel(false), choice => choice.ToString()),
            "UnsavedDialog.Cancel",
            [new EnterRule(null, "Cancel")],
            "Cancel"),

        // D-06: the initial focus is a day of the calendar; Enter in the interval field confirms.
        new(
            ReminderEditor,
            host => Run(
                host,
                new ReminderEditorDialogViewModel(new ReminderDraft(new DateOnly(2026, 11, 20), 7), new DateOnly(2026, 11, 15)),
                result => result is null ? "Cancel" : "Set"),
            "type:CalendarDayButton",
            [new EnterRule("ReminderDialog.Interval", "Set")],
            "Cancel"),

        new(
            LinkDialog,
            host => Run(host, new LinkDialogViewModel(new LinkContext("", "", false, null)), result => result is null ? "Cancel" : "Set"),
            "LinkDialog.Caption",
            [
                new EnterRule("LinkDialog.Caption", "Set", FillLink),
                new EnterRule("LinkDialog.Target", "Set", FillLink),
            ],
            "Cancel"),

        new(
            RemoveLinkDialog,
            host => Run(host, new RemoveLinkDialogViewModel("Docs", "docs.docx"), choice => choice.ToString()),
            "RemoveLinkDialog.RemoveOnly",
            [new EnterRule(null, "RemoveOnly")],
            "Cancel"),

        new(
            DeleteItemFilesDialog,
            host => Run(host, new DeleteItemFilesDialogViewModel("First", ManagedFiles()), choice => choice.ToString()),
            "DeleteFilesDialog.ItemOnly",
            [new EnterRule(null, "ItemOnly")],
            "Cancel"),

        // Export ARCHIVE 3b (D-21) shows the same dialog with its own texts.
        new(
            ExportDeleteFilesDialog,
            host => Run(
                host,
                new DeleteItemFilesDialogViewModel("Export", ManagedFiles())
                {
                    Heading = "Delete the exported ITEMs and their files?",
                    Message = "The exported ITEMs have files the app manages:",
                    ItemAndFilesLabel = "Delete ITEMs and files",
                    ItemOnlyLabel = "Delete ITEMs only",
                },
                choice => choice.ToString()),
            "DeleteFilesDialog.ItemOnly",
            [new EnterRule(null, "ItemOnly")],
            "Cancel"),

        // ui-ux-specs 1.11 (U6): Enter in either field and on a swatch confirms when the name is valid.
        new(
            TagEditor,
            host => Run(host, NewTagEditor(), result => result is null ? "Cancel" : "Create"),
            "TagDialog.Name",
            [
                new EnterRule("TagDialog.Name", "Create", FillTag),
                new EnterRule("TagDialog.Hex", "Create", FillTag),
                new EnterRule("TagDialog.Swatch", "Create", FillTag),
            ],
            "Cancel"),

        // D-20: the initial focus is Export when the range can be exported; Enter on a format radio button confirms.
        new(
            ExportDialog,
            host => Run(host, NewExport(busy: false), request => request is null ? "Cancel" : "Export"),
            "ExportDialog.Export",
            [new EnterRule("ExportDialog.Json", "Export")],
            "Cancel"),

        // D-22: while the file is written Esc and Enter do nothing and the panel holds the focus.
        new(
            ExportBusyDialog,
            host => Run(host, NewExport(busy: true), request => request is null ? "Cancel" : "Export"),
            "type:ExportDialogView",
            [],
            "open",
            CyclesInsideWithNoStops: true),

        // Pitfall 13: no control, no key; Esc does nothing.
        new(
            BusyDialog,
            host => Run(host, new BusyDialogViewModel("Moving data", "Please wait."), _ => "Finished"),
            "type:BusyDialogView",
            [],
            "open",
            CyclesInsideWithNoStops: true),
    ];

    private static AuditEntry WindowKey(ActionDefinition action, string page) =>
        new(action.Id, page, AuditPath.Shortcut, null, string.Join(", ", action.Shortcuts), null);

    // A key bound on a field of the page. With tab: the field itself is the Tab-stop path (no registry shortcut).
    private static AuditEntry FieldKey(ActionDefinition action, string page, string fieldId, bool tab = false) =>
        tab
            ? new(action.Id, page, AuditPath.TabStop, fieldId, null, null)
            : new(action.Id, page, AuditPath.Shortcut, fieldId, string.Join(", ", action.Shortcuts), null);

    private static AuditEntry CardKey(ActionDefinition action, string page, string cardId) =>
        new(action.Id, page, AuditPath.CardKey, cardId, string.Join(", ", action.Shortcuts), null);

    private static AuditEntry Tab(ActionDefinition action, string pageOrDialog, string automationId) =>
        new(action.Id, pageOrDialog, AuditPath.TabStop, automationId, null, null);

    private static AuditEntry DialogKey(ActionDefinition action, string dialog, string? targetId) =>
        new(action.Id, dialog, AuditPath.DialogKey, targetId, string.Join(", ", action.Shortcuts), null);

    private static AuditEntry NotPractical(ActionDefinition action, string page) =>
        new(action.Id, page, AuditPath.NotPractical, null, null, DragReason);

    private static DialogRun Run<TResult>(DialogHost host, DialogViewModel<TResult> dialog, Func<TResult?, string> outcome)
    {
        var task = host.ShowAsync(dialog);
        return new DialogRun(dialog, () => task.IsCompleted ? outcome(task.Result) : "open");
    }

    // The shared confirmation view: Enter acts on the focused button, so the outcome follows the initial focus.
    private static DialogEntry Confirmation(string name, string heading, string message, string confirmLabel, bool focusCancelFirst, bool neutral) =>
        new(
            name,
            host => Run(
                host,
                new ConfirmationDialogViewModel(heading, message, confirmLabel) { FocusCancelFirst = focusCancelFirst, IsConfirmNeutral = neutral },
                confirmed => confirmed ? "Confirm" : "Cancel"),
            focusCancelFirst ? "ConfirmDialog.Cancel" : "ConfirmDialog.Confirm",
            [new EnterRule(null, focusCancelFirst ? "Cancel" : "Confirm")],
            "Cancel");

    private static void FillLink(DialogViewModel dialog)
    {
        var link = (LinkDialogViewModel)dialog;
        link.Caption = "Docs";
        link.Target = "https://example.com";
    }

    private static void FillTag(DialogViewModel dialog) => ((TagEditorDialogViewModel)dialog).Name = "errands";

    private static TagEditorDialogViewModel NewTagEditor() =>
        new(TagEditorMode.Create, "", "#2E3A6E", Todo2026.Core.Tags.TagColors.Palette, _ => null);

    private static ExportDialogViewModel NewExport(bool busy) =>
        new(new DateOnly(2026, 1, 1), new DateOnly(2026, 11, 1), (_, _) => 2) { IsBusy = busy };

    private static IReadOnlyList<ManagedLinkFile> ManagedFiles() =>
        [new ManagedLinkFile(@"Files\a\docs.docx", "docs.docx", "Docs")];
}
