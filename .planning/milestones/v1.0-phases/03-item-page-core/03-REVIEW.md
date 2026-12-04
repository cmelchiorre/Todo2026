---
phase: 03-item-page-core
reviewed: 2026-12-04T08:53:53Z
depth: standard
files_reviewed: 24
files_reviewed_list:
  - src/Todo2026.Core/Backlog/ItemDraft.cs
  - src/Todo2026.Core/Backlog/ItemEditService.cs
  - src/Todo2026.Core/Backlog/ReminderRules.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs
  - src/Todo2026.App/ViewModels/Dialogs/ReminderEditorDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/UnsavedChangesDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/CaptureItemDialogViewModel.cs
  - src/Todo2026.App/ViewModels/DashboardViewModel.cs
  - src/Todo2026.App/ViewModels/BacklogCardViewModel.cs
  - src/Todo2026.App/Services/DateText.cs
  - src/Todo2026.App/Services/SessionHistoryCommands.cs
  - src/Todo2026.App/Views/ItemPageView.xaml
  - src/Todo2026.App/Views/ItemPageView.xaml.cs
  - src/Todo2026.App/Views/DateSelectorView.xaml
  - src/Todo2026.App/Views/DateSelectorView.xaml.cs
  - src/Todo2026.App/Views/PopupKeyboard.cs
  - src/Todo2026.App/Views/PopupAnchorToggle.cs
  - src/Todo2026.App/Views/MainWindow.xaml.cs
  - src/Todo2026.App/Views/Dialogs/ReminderEditorDialogView.xaml.cs
  - src/Todo2026.App/Views/Dialogs/UnsavedChangesDialogView.xaml.cs
  - src/Todo2026.App/CompositionRoot.cs
findings:
  critical: 2
  warning: 3
  info: 4
  total: 9
  necessity: 0
status: issues_found
---

# Phase 3: Code Review Report

**Reviewed:** 2026-12-04T08:53:53Z
**Depth:** standard
**Files Reviewed:** 24
**Status:** issues_found

## Summary

Retroactive review of the Phase 3 files at HEAD (8470f36), concentrating on the draft, Save, Close and discard, page undo and redo, Priority, Deadline, Reminder and the window close. Supporting files outside the list (storage, history, dialog host, a few other ITEM PAGE partials, views) were read for call tracing. The app, the tests and the smoke scripts were not run.

The Core rules (Reminder arithmetic, interval grammar, transactional Save) and the draft and history state machine held up. The defects are at the edges between the view models and WPF:

- Pasting multi-line text into Title or Description silently drops everything after the first line, against an explicit use-case rule. The tests set the view-model property directly and so cannot see it.
- Windows logoff or shutdown bypasses the unsaved-changes guard.
- Three smaller failure-path problems: Discard followed by a failed page close, a wrong Save failure cause, and a window close while minimized.

No necessity findings.

## Narrative Findings (AI reviewer)

## Critical Issues

### CR-01: Pasted multi-line text is truncated to its first line in Title, Description and the capture dialog

**File:** `src/Todo2026.App/Views/ItemPageView.xaml:207-217` and `:231-239`; `src/Todo2026.App/Views/Dialogs/CaptureItemDialogView.xaml:9-25`; `src/Todo2026.Core/Backlog/ItemDraft.cs:73-80`

**Issue:** All four text boxes set `AcceptsReturn="False"` and have no `DataObject.Pasting` handler (the only handlers in the app are on the Contents editor and the tag entry). WPF filters plain text before inserting it into such a box: it keeps only the text before the first line break. Pasting three lines of an email into Description keeps line 1 and discards lines 2 and 3, with no notice.

The specs require the opposite: "Line breaks in pasted text become single spaces" (*Edit ITEM Title*, *Edit ITEM Description*, and *Create New ITEM* step 3), as does D-09.

`ItemDraft.SingleLine` never sees the line breaks on this path. `LineBreaksInAPastedTitle_BecomeSpacesAtSave`, `LineBreaks_BecomeSpacesWhenTheVisitIsCommitted` and `CaptureItemDialogViewModelTests.LineBreaks_BecomeSingleSpaces` assign the view-model property directly, bypassing the TextBox.

Verification: invoking the TextBox's internal `TextEditor._FilterText` with `AcceptsReturn=false` on `"first line\r\nsecond line\r\nthird"` returned `"first line"`. This was checked on the .NET Framework WPF assembly available to Windows PowerShell, not on the .NET 10 runtime of the app. The WPF filtering code is shared, but a regression test through a real paste should confirm it.

**Fix:** Flatten the text before the TextBox filters it, with one shared handler on all four boxes:
```csharp
DataObject.AddPastingHandler(box, (_, e) =>
{
    if (e.SourceDataObject.GetData(DataFormats.UnicodeText, true) is string text)
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, ItemDraft.SingleLine(text));
        e.DataObject = data;
    }
});
```
Also widen the `SingleLine` pattern to every character WPF treats as a line break, otherwise those still truncate: `[\r\n\v\f\u0085\u2028\u2029]+`. Add a view test that pastes (or raises the pasting route) instead of setting `Text` or the view-model property, and check that dragging text onto a box goes through the same handler.

### CR-02: Windows logoff, shutdown or restart discards an unsaved draft without asking

**File:** `src/Todo2026.App/Views/MainWindow.xaml.cs:108-129`; `src/Todo2026.App/App.xaml.cs:20-28`

**Issue:** The only guard for an unsaved draft on application exit is `Window.Closing` with `e.Cancel = true`. The application handles no `SessionEnding` (no occurrence of it in `src/`). When the Windows session ends, WPF's default is to shut the application down, and during an application shutdown a window's `Closing` cancellation is ignored. The dialog that `ConfirmThenCloseAsync` starts is then torn down with the process and the draft is lost.

This contradicts requirements 1.4 ("never silently loses or corrupts data") and the intent of D-08. *Close ITEM PAGE* only speaks of "closing the application window", so the specs leave session end open.

This rests on documented WPF shutdown behaviour; it was not exercised here.

**Fix:** Cancel the session end while there is something to lose, and run the existing flow:
```csharp
// App
protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
{
    base.OnSessionEnding(e);
    if (_reloader?.Window is { HasUnsavedWork: true } window)
    {
        e.Cancel = true;
        window.Close(); // runs the Save / Discard / Cancel flow of OnClosing
    }
}
```
`HasUnsavedWork` should be the same predicate `OnClosing` uses (including the busy-dialog case). Present this to the USER as a decision with a spec diff, per CLAUDE.md.

## Warnings

### WR-01: Discard is not applied to the draft, so a failed page close leaves a draft that links deleted files

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs:47-51` and `:90-109`; `src/Todo2026.App/ViewModels/DashboardViewModel.cs:251-266`

**Issue:** On Discard, `DiscardCreatedFiles` deletes the files created on the page and clears `_createdFiles`, but leaves `Draft` and the page history untouched on the assumption that the page will close. `CloseItemPage` can refuse: when the return page's factory throws (it reads the store), it shows a notice and keeps the ITEM PAGE.

The USER is then back on a page that still shows the "discarded" edits, including LINKs to files that no longer exist. Save stays enabled and would persist those broken LINKs. A page Undo can also restore them. `ShowDiscardLeftovers` still reports "Your changes were discarded."

**Fix:** Make Discard take effect in the page itself before leaving:
```csharp
private bool DiscardCreatedFiles()
{
    _discardLeftovers = _files.DeleteFiles(_createdFiles);
    _createdFiles.Clear();
    _keptCreatedFiles.Clear();

    ContentsDirty = false;
    RebaseTextEdit(_baseline);
    _pageHistory.Clear();
    Draft = _baseline;
    DraftRestored?.Invoke(this, EventArgs.Empty); // the editor reloads the saved Contents
    return true;
}
```
Add a test with a throwing return-page factory.

### WR-02: A Save rejected by Core validation reports "The path is not a valid folder path."

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.cs:168-173`; `src/Todo2026.Core/Backlog/ItemEditService.cs:33-92`; `src/Todo2026.Core/Storage/StoreFailure.cs:39`

**Issue:** `ItemEditService.Save` rejects invalid drafts with `ArgumentException` (Title, interval, TAG names, LINK caption or target, Contents allowlist). `TrySave` passes every exception to `StoreFailure.Describe`, which maps `ArgumentException` to `InvalidPath`. The notice therefore reads "The ITEM could not be saved / The path is not a valid folder path. Your data is unchanged."

The real reason, for example "The Contents cannot be saved: <reason>" or a TAG name rule, is lost. The USER is sent to look at the Data Path and cannot fix the draft. This is reachable whenever the Contents fail the allowlist or a stored TAG or LINK no longer passes validation.

**Fix:** Throw a dedicated exception (or keep `ArgumentException`) and show its message for validation failures:
```csharp
catch (Exception ex) when (ex is not OutOfMemoryException)
{
    var cause = ex is ItemValidationException ? ex.Message : StoreFailure.Describe(ex);
    _notifications.ShowError("The ITEM could not be saved", cause + " Your data is unchanged.");
    return false;
}
```
A dedicated type also avoids the " (Parameter 'draft')" suffix that `ArgumentException.Message` appends.

### WR-03: Closing a minimized window with unsaved changes appears to do nothing

**File:** `src/Todo2026.App/Views/MainWindow.xaml.cs:127-142`

**Issue:** `OnClosing` cancels the close and opens the unsaved-changes dialog inside the window, but never restores or activates the window. "Close window" from the taskbar on a minimized application leaves it minimized with an invisible dialog. Further close attempts are deliberately ignored while that dialog is open (`ConfirmLeaveAsync`), so the application seems unable to close until the USER happens to restore it.

**Fix:** Bring the window up before asking:
```csharp
e.Cancel = true;
if (WindowState == WindowState.Minimized)
{
    SystemCommands.RestoreWindow(this); // keeps a previously maximized window maximized
}

Activate();
_ = ConfirmThenCloseAsync(page);
```

## Info

### IN-01: The window-close flow is fire-and-forget, so its failures are silent

**File:** `src/Todo2026.App/Views/MainWindow.xaml.cs:128-142`

**Issue:** `_ = ConfirmThenCloseAsync(page)` discards the task. An exception after `TrySave`'s own `try` (the post-commit file cleanup, a `Saved` subscriber) or from `ShowAsync` never reaches `DispatcherUnhandledException`: the window stays open and no notice appears. The same code run through `CloseCommand` would produce a notice.

**Fix:** Wrap the body in `try/catch` and show a notice, or make it `async void` so the global handler sees the failure.

### IN-02: Refresh availability is not re-evaluated when an action runs without changing the draft

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs:48-51`, `:138-151` and `:166-183`

**Issue:** *Set ITEM Reminder* and D-12 say expiry and Refresh availability "are evaluated when the draft changes and when an action runs". `RaisePropertiesChanged` runs only on a draft change (or a Contents sync). After midnight, a no-op action (same Priority, cancelled Reminder editor) does not make the Refresh icon appear. `RefreshReminder` returning early also does not hide a stale icon.

**Fix:** Raise `IsRefreshAvailable` and `RefreshReminderCommand.NotifyCanExecuteChanged()` from the `Edit` and `EditReminderAsync` exit paths.

### IN-03: The CloseCommand re-entrancy comment does not hold for the Esc proxy

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs:35-37`; `src/Todo2026.App/ViewModels/DashboardViewModel.cs:113-117`

**Issue:** The comment says the `AsyncRelayCommand` "refuses a second execution while one is running". It only reports `CanExecute = false`; the proxy calls `Execute` directly, which does not check it. A second `Esc` while a pending operation is awaited starts a second flow. The later guards make this harmless today, but the stated protection is not there.

**Fix:** Check `CloseCommand.CanExecute(null)` in the proxy, or correct the comment.

### IN-04: Calendar day-focus logic is duplicated

**File:** `src/Todo2026.App/Views/Dialogs/ReminderEditorDialogView.xaml.cs:40-72`; `src/Todo2026.App/Views/DateSelectorView.xaml.cs:89-102` and `:217-234`

**Issue:** The choice of the day to focus (selection, today, display date, first) and the `DayButtons` tree walk are copied almost line for line.

**Fix:** Move both into one helper taking a `Calendar`.

---

_Reviewed: 2026-12-04T08:53:53Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
