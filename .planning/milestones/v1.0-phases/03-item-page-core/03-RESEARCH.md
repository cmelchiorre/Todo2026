# Phase 3: ITEM Page Core - Research

**Researched:** 2026-11-15
**Domain:** WPF (net10.0-windows) MVVM editing page over LiteDB: unsaved-draft model, page-level undo/redo next to native text undo, popup/dialog property editors (Priority, Deadline, Reminder), Save/Close semantics
**Confidence:** HIGH for the codebase seams, the Reminder rule and the culture/undo behaviours (read or spiked this session); MEDIUM for Popup/Calendar mouse and UI Automation details (training knowledge, marked `[ASSUMED]`, to be settled by a first spike task)

<user_constraints>
## User Constraints (from CONTEXT.md)

There is **no CONTEXT.md** for this phase. The USER chose to plan from the specs, this research and the requirements only (no `/gsd-discuss-phase`). Therefore there are no locked decisions, no discretion list and no deferred list from a discussion. The constraints that bind the plan are the normative specs, `CLAUDE.md` and ROADMAP "Cross-Cutting Conventions", summarised here so the planner treats them as locked:

### Locked (normative specs, `consolidated`; CLAUDE.md says code contradicting them is a defect)
- `ui-ux-specs.md` v1.19 §1.11: top bar order is "close, Priority (icon), Deadline (icon, plus date when set), Reminder (icon, plus date when set), Undo, Redo, Save"; the column below holds "Title, Description, Tags, Contents and Links" (Phase 3 builds Title and Description only); no field labels, placeholders name the field ("Title", "Add a description…"); full width, single column.
- `ui-ux-specs.md` §2.1: "On the ITEM PAGE, while a text field has focus, `Ctrl+Z` and `Ctrl+Y` / `Ctrl+Shift+Z` perform the field's native text undo and redo. The page-history action applies when no text field has focus, and always when the button is clicked."
- `ui-ux-specs.md` §2.4 rows for `EditItem.*` (ids, triggers, shortcuts, labels); `ActionRegistryConformanceTests` enforces that every registered id exists in the spec with identical backticked shortcuts.
- `system-use-cases.md` v1.54: *Edit ITEM Title / Description / Priority*, *Set ITEM Deadline*, *Set ITEM Reminder*, *Save ITEM*, *Close ITEM PAGE*, *Undo Last Change* and *Redo Last Undone Change* (page history), *Open ITEM for Editing*.
- ROADMAP Cross-Cutting: Save must empty BOTH histories, with a test; design tokens only (UI-01); every write transactional (STORE-02); every `<Action:...>` ships with the registry trigger/shortcut/label; use cases are the acceptance criteria; decisions the specs leave open are raised as decision requests with a spec diff and recorded in `.specs/` only after the USER confirms (root CLAUDE.md).
- Specs and `.specs/` are read-only for this research and for planning tasks that do not carry a confirmed spec diff.

### Claude's Discretion
Everything the specs leave open (section "Open decisions / spec gaps" below). Each gap has a recommendation; none may be resolved silently.

### Deferred Ideas (OUT OF SCOPE)
Tags, Contents, Links and file staging on the ITEM PAGE (Phases 4 and 5), the BACKLOG filter (Phase 4), the ARCHIVE read-only mode (Phase 6), Up/Down focus movement between fields (ITEM-23, Phase 4).
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| ITEM-01 | Edit the Title; a blank Title is accepted in the draft but disables Save | Draft model (Pattern 1), live-binding + focus-session history steps (Pattern 3), Title-required signal gap G1 |
| ITEM-02 | Edit the single-line Description, may be empty | Same draft/text-session machinery; whitespace-only valid |
| ITEM-07 | Change Priority among Highest/High/Medium/Low | Priority popup (Pattern 6), equal value is a no-op without step |
| ITEM-08 | Set or clear Deadline with a date selector or the "×" | Deadline popup + Calendar (Pattern 6), culture finding, same-date click |
| ITEM-09 | Set, clear or edit a Reminder (date + optional whole-day interval), independent of Deadline | Reminder editor on the existing `DialogHost` (Pattern 7), interval parser, independence test |
| ITEM-10 | Refresh an expired recurring Reminder to the first `date + k x interval` strictly after today | `ReminderRules.NextOccurrenceAfter` (spike-verified table), injected `TimeProvider` |
| ITEM-19 | `Ctrl+S` saves all fields, sets LastModifiedDate, failed save keeps the draft | `ItemEditService.Save` in one transaction (Pattern 2), empties both histories, window-level proxy |
| ITEM-20 | Close with unsaved changes offers Save/Discard/Cancel; Discard leaves the persisted ITEM untouched | Close flow in the page view model + `UnsavedChangesDialogViewModel` (Pattern 5); Phase 5 adds file deletion |
| ITEM-21 | Undo/Redo through the page history; focused text field uses native undo | Second `ChangeHistory` + routing of the window shortcut (Pattern 4) |
| ITEM-22 | Compact top bar above a single full-width column, no labels | `ItemPageView` rewrite (Pattern 8), styles/tokens, TabStop and token tests |
</phase_requirements>

## Project Constraints (from CLAUDE.md)

- Specs in `.specs/` are normative; two documents that disagree are flagged (cite both, impact, resolution), never silently picked. Section "Open decisions / spec gaps" lists the gaps and the two cross-document inconsistencies found.
- Spec-first: decisions made while implementing are presented as a decision request plus a spec diff and recorded (with `version` bump) only after the USER confirms; `frozen` documents never change. This research proposes no spec edit itself.
- `.specs_raw/` is not authority. YOLO mode memory: minor things are decided alone and documented, significant ones documented, spec edits still need a diff.
- Build rules from `Directory.Build.props` [VERIFIED: Directory.Build.props]: `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>`, `<AnalysisLevel>latest-recommended</AnalysisLevel>`, nullable enabled, C# 14. New code must build warning-free.
- No project skills exist (`.claude/skills`, `.agents/skills` absent).

## Summary

Phase 3 is the first phase where the app holds **unsaved state**, and almost everything it needs already exists: `ChangeHistory` (generic, per-instance, bounded 50, `Applied` event), `SessionHistoryCommands` (Undo/Redo commands, tooltips, error notice; it can be reused unchanged for the page history because page steps carry no `OriginPage` and no `UndoRemoves`, so `HistoryConfirmation.IsRequired` is false), `DialogHost` with typed `DialogViewModel<T>` (the Reminder editor and the unsaved-changes dialog plug into it), the circular-button, text-input and card styles, the Action Registry with `WindowLevel` proxies in `DashboardViewModel`, `TimeProvider` injection, and a mature test host (`WpfTestHost`, `BacklogFixture`, `MainWindowHost`, `FixedTimeProvider`). The BACKLOG refresh after Save/Close needs **no new mechanism**: closing the ITEM PAGE builds a fresh `BacklogPageViewModel` that re-reads LiteDB (`DashboardViewModel.CloseItemPage`), so the card shows the saved Title/Description/expiry pill by construction.

The draft model should be a pure, immutable Core record (`ItemDraft`: Title, Description, Priority, Deadline, Reminder) compared by value against a baseline snapshot: "has changes" is `Draft != Baseline`, never a dirty flag, so undoing back to the baseline disables Save again and "choosing the same value" is a free no-op (use cases 3a/3c). Page-history steps are whole-draft before/after snapshots on a second `ChangeHistory` instance owned by the page (same proven pattern as `BacklogService` snapshots). Text fields bind live (`UpdateSourceTrigger=PropertyChanged`, so Save enables and the Title-required signal appears while typing) and record **one step per focus session** (focus in to focus out, or before any other command, Save, Close, Undo); this is also what makes "native undo while a field has focus, page history otherwise" coherent.

Four findings from this session drive the design and are not obvious from the specs. (1) **TextBox native undo is polluted by programmatic loads**: a `TextBox` whose `Text` is set by binding at page open reports `CanUndo=True`, so a first `Ctrl+Z` in the Title field would blank the Title; toggling `IsUndoEnabled` off and on clears the stack [VERIFIED: spike this session]. The same holds after every page-history Undo/Redo and after Save, so the view must reset native undo at those moments. (2) **Date culture**: `Calendar`/`DatePicker` render in the current culture (it-IT: "novembre 2026", Monday first) without any override, but `FrameworkElement.Language` is `en-us`, so `Binding StringFormat` would format en-US; format dates in the view model with `CultureInfo.CurrentCulture` exactly as `BacklogCardViewModel.Format` does [VERIFIED: spike]. (3) A disabled `KeyBinding` swallows its key (Phase 2 finding, still true), and whether `Ctrl+Z` reaches the window when the focused TextBox has nothing to undo cannot be proven headless; the design therefore routes the window `Undo`/`Redo` command to "native text undo/redo on the focused text box, else page history", which is correct either way and also gives `Ctrl+Shift+Z` its native redo. (4) Existing tests pin the old read-only page: `ItemPage.Title` is found as a `TextBlock` in two flow tests, `ItemPageViewModel(item, navigator)` is constructed at about eight call sites, `TabStopTests.IsInteractiveControl` only knows five control types, and `ExpectedWindowLevelIds` is a fixed list; all are Wave 0 edits.

**Primary recommendation:** Build in this order: (1) Core: `ItemDraft`, `ReminderRules` (pure, table tests), `ItemEditService.Save` (one transaction, no reorder, clears the session history, failure-injection test); (2) registry rows + `Ctrl+S`/`Ctrl+T`/Undo-Redo routing in `DashboardViewModel`; (3) `ItemPageViewModel` draft/history/close flow with the two new dialogs; (4) views (top bar, popups, restyled Calendar, Reminder dialog, Title/Description fields) with tokens, TabStop and token tests; (5) flow tests on the real composition and a new smoke scenario `ItemEdit`. Start with a half-day spike of the Popup + Calendar mechanics (Pitfalls 4-7), because that is the only area with real unknowns.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Draft value, equality, validity, `FromItem`/apply | Core (`ItemDraft`, pure) | — | No WPF; arch §1.3 business logic in services; unit-testable with plain values |
| Reminder interval parsing, expiry of the draft Reminder, next occurrence | Core (`ReminderRules`, pure) | `Expiry.IsExpired` (exists) | Date arithmetic with injected "today" (arch §1.3: no `DateTime.Now`); table tests |
| Save: write fields, LastModifiedDate, clear session history | Core service (`ItemEditService`) | `DataStore`, `ItemRepository`, session `ChangeHistory` | One transaction (STORE-02); same shape as `BacklogService` |
| Page history (draft steps) | Core `ChangeHistory` instance per page | App `SessionHistoryCommands` instance for commands/tooltips | Reuse; page steps have no origin page or removed entity |
| Draft state, `HasChanges`, text-edit sessions, Close/Save orchestration | App ViewModel (`ItemPageViewModel`) | `DialogHost`, `NotificationCenter`, `PageNavigator` | MVVM; collaborators by constructor only |
| Which undo applies (native text vs page vs session), window shortcuts | App (`DashboardViewModel` proxies + view event for native undo) | `ActionKeyBindings` | Keyboard focus is a view fact; the VM only raises a request |
| Priority/Deadline popups, Calendar, Reminder editor, unsaved dialog | App Views + dialog VMs | `DialogHost` for the two dialogs | Popups are view concerns; dialogs reuse the modal host |
| Native-undo reset, focus-session begin/end, Esc in popups | App View code-behind (`ItemPageView.xaml.cs`) | — | Pure WPF behaviour, no business rule |
| Card refresh after Save/Close | Existing `DashboardViewModel.CloseItemPage` (fresh page) | `BacklogPageViewModel.Refresh` | Nothing to build |
| Date text (it-IT), tooltips, microcopy | App ViewModel helper (shared with the card) | — | `StringFormat` would use `en-us`; one formatter, no duplicate |

## Standard Stack

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| CommunityToolkit.Mvvm | 8.4.2 | `[ObservableProperty] partial`, `[RelayCommand]`, `AsyncRelayCommand` | Already pinned [VERIFIED: Directory.Packages.props `<PackageVersion Include="CommunityToolkit.Mvvm" Version="8.4.2" />`] |
| LiteDB | 5.0.21 | Item update in one transaction | Already pinned [VERIFIED: Directory.Packages.props] |
| Microsoft.Extensions.DependencyInjection | 10.0.14 | Composition root (`ItemEditService` registration, item-page factory) | Already pinned |
| MSTest | 4.5.2 | `[TestMethod]`, `[STATestMethod]`, categories `Unit` and `Wpf` | Already pinned; last recorded baseline 447 passed / 2 skipped [CITED: 02-15-SUMMARY.md "GREEN run"] |
| BCL `TimeProvider`, `DateOnly` | .NET 10 | Injected clock, date arithmetic | `BacklogService.Today()` is `public DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);` [VERIFIED: BacklogService.cs:20] |
| WPF in-box: `Popup`, `Calendar`, `ToggleButton`, `TextBox` | net10.0-windows | Property editors | No third-party control library is allowed to be needed; arch §1.2 lists none |

### Supporting
| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| Heroicons v2.2.0 outline (embedded geometry) | pinned | New icons `flag` (Priority), `arrow-path` (Refresh reminder) | Both exist in the pinned tag [VERIFIED: raw.githubusercontent.com/tailwindlabs/heroicons/v2.2.0/src/24/outline/flag.svg and arrow-path.svg]; `d` strings in Code Examples; record them in `Icons.README.md` (IconTests requires every `| Icon.` row and key to match) |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| Popups for Priority and Deadline | `DialogHost` for both | Dialog gives modality, Esc, focus trap, UI Automation inside the main window, and avoids Popup/Calendar mouse-capture quirks, but a scrim for a one-click property is heavy. Prescribed: Popup, with the dialog as the documented fallback if the first spike (Pitfalls 4-7) fails |
| New `PageHistoryCommands` class | Second instance of `SessionHistoryCommands` | Reuse wins: no duplicated Undo/Redo/tooltip/error logic (arch §1.3). Only the class name says "Session"; keep the name, add a doc comment, optional rename later |
| `DatePicker` | Custom Popup + `Calendar` | `DatePicker` is a text box plus drop-down and cannot show "icon + date" with a "×" and an inside "Clear" button without a full retemplate that still needs a (collapsed) `PART_TextBox`; the custom popup is simpler |
| Per-keystroke history steps | One step per focus session | Per-keystroke floods the 50-step history; focus-session matches native undo scope |

**Installation:** none. **No new package is recommended.**

## Package Legitimacy Audit

No external packages are added in this phase; nothing to check.

**Packages removed due to [SLOP] verdict:** none
**Packages flagged as suspicious [SUS]:** none

## Architecture Patterns

### System Architecture Diagram

```
 keyboard / mouse
   |
   |  Ctrl+S  Ctrl+T  Esc  Ctrl+Z  Ctrl+Y  Ctrl+Shift+Z   (MainWindow.InputBindings from ActionRegistry.WindowLevel)
   v
 DashboardViewModel.CommandsByActionId  (proxies; CanExecute gated by ActivePage is ItemPageViewModel && !Dialogs.IsOpen)
   |  EditItem.Save ------> ItemPageViewModel.SaveCommand
   |  EditItem.Close -----> ItemPageViewModel.CloseCommand (async)  [was: DashboardViewModel.CloseItemPage directly]
   |  EditItem.EditTitle -> ItemPageViewModel.FocusRequested(Title)  -> view focuses + selects
   |  Undo / Redo --------> router: focused TextBoxBase? -> native ApplicationCommands.Undo/Redo (view)
   |                                else ITEM PAGE -> page History.UndoCommand ; else session history
   v
 ItemPageViewModel (owns: Draft, Baseline, text-edit session, page ChangeHistory, History = SessionHistoryCommands(pageHistory))
   |  Draft edits ----------------------------------> Edit(stepName, change) --> pageHistory.Push(snapshot step)
   |  Priority / Deadline popups (view) -> SetPriority / SetDeadline / ClearDeadline commands
   |  Reminder control -> DialogHost.ShowAsync(ReminderEditorDialogViewModel) -> SetReminder / ClearReminder / Refresh
   |  Save --> ItemEditService.Save(id, Draft) --[DataStore.InTransaction: read item, apply fields, LastModifiedDate=Today, Update]--> LiteDB
   |             on commit: session ChangeHistory.Clear(); page History cleared; Baseline = From(saved); text session re-based
   |             on failure: NotificationCenter.ShowError(...); Draft, Baseline, both histories unchanged
   |  Close --> no changes: PageNavigator.CloseItem()
   |            changes: DialogHost.ShowAsync(UnsavedChangesDialogViewModel) -> Save (then close) | Discard (close) | Cancel (stay)
   v
 PageNavigator.ItemCloseRequested -> DashboardViewModel.CloseItemPage(): fresh BacklogPageViewModel re-reads LiteDB
   -> cards show saved Title/Description/expiry pill; ordering untouched (Save never writes the ordering)
```

### Recommended Project Structure
```
src/Todo2026.Core/
├── Backlog/ItemDraft.cs            # record ItemDraft + ReminderDraft, From(Item), ApplyTo(Item)   (new)
├── Backlog/ReminderRules.cs        # TryParseInterval, NextOccurrenceAfter, IsRefreshable           (new, pure)
├── Backlog/ItemEditService.cs      # Save(id, draft), Today()                                       (new)
├── Actions/ActionRegistry.cs       # + EditItem rows, WindowLevel += EditItem.Save, EditItem.EditTitle
src/Todo2026.App/
├── ViewModels/ItemPageViewModel.cs # rewritten
├── ViewModels/Dialogs/ReminderEditorDialogViewModel.cs, UnsavedChangesDialogViewModel.cs   (new)
├── Services/DateText.cs            # shared it-IT short-date formatter (BacklogCardViewModel.Format delegates)
├── Views/ItemPageView.xaml(.cs)    # rewritten: top bar + Title/Description
├── Views/Dialogs/ReminderEditorDialogView.xaml(.cs), UnsavedChangesDialogView.xaml(.cs)   (new)
├── Resources/Styles/Calendar.xaml, Popup.xaml (new), Inputs.xaml (+Title style), Buttons.xaml (+small circular)
├── Resources/Tokens/Tokens.xaml (+Size.IconButtonSmall etc.), Icons.xaml (+Icon.Flag, Icon.Refresh), Icons.README.md
```

### Pattern 1: Immutable draft, baseline by value (ITEM-01, 02, 07, 08, 09, 19)
**What:** `ItemDraft` is a sealed record of the editable fields; `Baseline` is the draft of the persisted ITEM at open or last Save; `HasChanges => Draft != Baseline`; Title is valid when `!string.IsNullOrWhiteSpace(Title)`. All edits go through one method that computes `after`, returns when `after == before`, sets `Draft`, pushes a snapshot step.
**Why:** use cases 3a/3c (same value: "the action does not mark the draft as changed") and "Save disabled when the draft has no changes since the last save or since the page was opened" (`system-use-cases.md` line 1068) are both exactly value equality; undoing back to the baseline disables Save again with no extra code.
**Phase 4/5 growth:** Tags/Links are lists, so a record's default equality compares references; implement `IEquatable<ItemDraft>` with sequence equality when those fields arrive and add a test. Phase 3 has only value types and strings, so the plain record is correct now.
**Save must apply only the draft's fields to the freshly loaded persisted ITEM** (Title, Description, Priority, Deadline, Reminder) so Tags, Contents, Links, Status, CreatedDate, ArchivedDate are never overwritten (Phase 4/5 add their own fields to `ApplyTo`).

### Pattern 2: `ItemEditService.Save` (ITEM-19; criterion 3)
One `DataStore.InTransaction`: `FindById` (throw `InvalidOperationException("The ITEM no longer exists.")` when missing), validate (Title not blank, interval ≥ 1, Reminder has a date), if the draft equals `From(persisted)` return without writing (LastModifiedDate is "the date of the last edit of the ITEM's own data", `entity-model.md` line 54), else apply fields, `LastModifiedDate = Today()`, `items.Update(...)` must return true (else throw, the transaction rolls back). **No ordering call at all** ("Saving never reorders", `system-use-cases.md` line 1069); do not call `SaveCurrentOrdering`. After the commit: `sessionHistory.Clear()` (ROADMAP: Save empties both; the page clears its own). A failed save leaves both histories because `Clear` is after the commit. Keep the new file free of the text `.Delete(` (see Pitfall 11).
Failure injection for tests without a seam: delete the ITEM record behind the service (`ItemRepository.Delete`) then call `Save`; `Update` returns false; assert store snapshot unchanged and both histories intact. This is the technique Phase 2 used [CITED: 02-VALIDATION.md row APP-08].
Return the saved `Item` so the page can re-base on `From(saved)`.

### Pattern 3: Page history = second `ChangeHistory`, steps are whole-draft snapshots (ITEM-21)
- `ItemPageViewModel` owns `new ChangeHistory()` (capacity 50, spec default) and `History = new SessionHistoryCommands(pageHistory, dialogs, notifications)`. The ITEM PAGE header binds `HistoryButtonsView` with `DataContext="{Binding History}"` exactly like the BACKLOG header does [VERIFIED: BacklogPageView.xaml line 25 `<views:HistoryButtonsView DataContext="{Binding History}" VerticalAlignment="Center" />`]. Buttons always act on the page history (spec: "always when the button is clicked").
- Step: `new HistoryStep(name, () => Restore(before), () => Restore(after))` using the real record shape `public sealed record HistoryStep(string Description, Action Undo, Action Redo, Guid? AffectedItemId = null)` [VERIFIED: HistoryStep.cs:22]. Leave `OriginPage` and `UndoRemoves` null so `HistoryConfirmation.IsRequired` is false [VERIFIED: HistoryConfirmation.cs:11-16 "if (step.OriginPage is { } origin && activePage is { } active && origin != active)" and "return (isUndo ? step.UndoRemoves : step.RedoRemoves) is not null;"], which is the spec rule "the confirmation applies to the session history only".
- `Restore(snapshot)` assigns `Draft` without pushing (guard flag) and raises `DraftRestored`; it cannot fail (nothing persists), so `ChangeHistory.Undo` never throws here.
- **Text fields: one step per focus session.** View raises `BeginTextEdit(field)` on `GotKeyboardFocus` and `EndTextEdit()` on `LostKeyboardFocus`; the VM stores `(field, Draft)` at begin and, at end (or before Priority/Deadline/Reminder edits, Save, Close, Undo, Redo, i.e. `FlushTextEdit()` at the start of each), pushes one step if `Draft != sessionBefore`. Live binding keeps `HasChanges` and the Title-required signal current while typing. After Save, re-base an open session on the new `Draft`, otherwise leaving the field would push a bogus step right after the histories were emptied.
- Redo of the page history is discarded by a new edit because `ChangeHistory.Push` already does `_redo.Clear()` [VERIFIED: ChangeHistory.cs:42-52].

### Pattern 4: Which Undo applies (ITEM-21, criterion 5)
`CommandsByActionId["Undo"]` is today `sessionHistory.UndoCommand` [VERIFIED: DashboardViewModel.cs:90 `commands[ActionRegistry.Undo.Id] = sessionHistory.UndoCommand;`] and the session history is made unavailable on the ITEM PAGE [VERIFIED: DashboardViewModel.cs:191 `SessionHistory.IsAvailable = value is not ItemPageViewModel;`]. Replace the two entries by router commands (RelayCommand built in the dashboard, same gating style as the other proxies):
- ITEM PAGE active and no dialog: `Execute` asks the page `RequestUndoFromShortcut()`; the page raises a view event `NativeTextUndoRequested` when the view reported `IsTextFieldFocused` (set from `GotKeyboardFocus/LostKeyboardFocus` with `Keyboard.FocusedElement is TextBoxBase`), and the view runs `ApplicationCommands.Undo` (or `Redo`) on the focused box; otherwise `page.History.UndoCommand.Execute`. `CanExecute` is simply "ITEM PAGE active and no dialog" so `Ctrl+Shift+Z` (not a native TextBox gesture) still reaches the native redo.
- Other pages: delegate to `sessionHistory.UndoCommand` with its own `CanExecute`.
This is correct whether or not WPF lets the key through when the TextBox's native stack is empty (see Assumption A1). It implements the literal spec: a focused field with an empty native stack does nothing on `Ctrl+Z` (gap G4).

### Pattern 5: Close and Save orchestration (ITEM-19, 20; criterion 4)
- `CloseCommand` is an `AsyncRelayCommand` on the page VM (re-entrancy blocked). `EditItem.Close` proxy becomes `(ActivePage as ItemPageViewModel)?.CloseCommand.Execute(null)` with CanExecute `IsItemPageOpen && !Dialogs.IsOpen` (unchanged gating) instead of the current direct `CloseItemPage` [VERIFIED: DashboardViewModel.cs:82-86]. `PageNavigator.CloseItem()` stays the unconditional "really close" signal, called by the page after the decision.
- Flow: `FlushTextEdit()`; `!HasChanges` -> `navigator.CloseItem()`. Else `await dialogs.ShowAsync(new UnsavedChangesDialogViewModel(titleValid))` -> `Cancel` (default, every dismissal) stay; `Discard` close (persisted ITEM untouched, no service call, session history untouched); `Save` -> `TrySave()`; on success close, on failure notice and stay open with the draft. No store transaction ever spans the `await` (the dialog is awaited first), the same rule `BacklogPageViewModel.ArchiveOrDeleteAsync` follows.
- `UnsavedChangesDialogViewModel : DialogViewModel<UnsavedChangesChoice>` with `enum { Cancel, Save, Discard }` (Cancel first so `default` is the safe value, the precedent of `ArchiveDeleteChoice`), `SaveCommand` with `CanExecute = titleValid`, `IsTitleRequiredVisible = !titleValid`. Esc = Cancel is bound in the dialog view from a registry row with its own surface `EditItem.CloseDialog` (`EditItem.Close:Cancel` Esc must not collide with `EditItem.Close` Esc on surface `EditItem`: `Shortcuts_AreUniqueWithinASurface` keys on `Surface|shortcut` [VERIFIED: ActionRegistryConformanceTests.cs:203-213]).
- Also dispose the page VM when replaced (the dashboard already does `DisposeIfDisposable(replaced)` [VERIFIED: DashboardViewModel.cs:161]); `ItemPageViewModel : IDisposable` unsubscribes its history events.

### Pattern 6: Priority and Deadline popups (ITEM-07, 08)
- Priority: `ToggleButton` (icon + value text, always set) + `Popup` (`StaysOpen=false`, `PlacementTarget` the button) holding four `Button`s with `CommandParameter` = the `Priority`, panel with `KeyboardNavigation.DirectionalNavigation="Cycle"` (arrows move between buttons, the pattern of the dialog panel [VERIFIED: DialogOverlay.xaml line 25]). Picking one runs `SetPriorityCommand` then closes the popup; picking the current value changes nothing and adds no step.
- Deadline control: a button (calendar icon, plus date text when set) that opens a popup with a styled `Calendar` and a "Clear" button; beside it the small circular "×" (`EditItem.ClearDeadline`), `Visibility` only when set. Handle `Calendar.SelectedDatesChanged` in code-behind (view logic only) to call `SetDeadlineCommand(DateOnly)` and close. Pre-set `Calendar.DisplayDate` to the draft Deadline or today; mark the current selection with `SelectedDate` (see Pitfall 5 for the re-click issue).
- Popup rules that apply to both: Esc closes the popup and is marked handled so the window `EditItem.Close` Esc binding does not also fire (Pitfall 6); when it opens, move focus into it (first button / calendar) via `Dispatcher.BeginInvoke(DispatcherPriority.Input, ...)` as the dialogs do, and on close return focus to the invoking button; do not close the popup inside the mouse-down that selected the date (Pitfall 4).
- Culture: `Calendar` follows `CultureInfo.CurrentCulture`; format the control text with the shared `DateText.Format` (Pitfall 3).

### Pattern 7: Reminder editor on the existing dialog host (ITEM-09, 10)
- `ReminderEditorDialogViewModel : DialogViewModel<ReminderEditorResult>` with `ReminderEditorResult` a small record or discriminated result: `Set(ReminderDraft)` and `Clear`; Cancel = default `null`. Inputs: `DateTime? SelectedDate` (an inline styled `Calendar`, so the dialog is self-contained), `string IntervalText`. `ConfirmCommand.CanExecute = SelectedDate is not null && ReminderRules.TryParseInterval(IntervalText, out _)`; an inline hint states the rule when the text is invalid. Empty text = one-time. "Clear reminder" button completes with `Clear` (`EditItem.SetReminder.ReminderEditor:ClearReminder`), shown only when the draft has a Reminder. Confirm with the unchanged date and interval returns a result equal to the draft and the page makes no change and pushes no step (use case 3c).
- Seed: the draft Reminder (date and interval) when set; otherwise no date selected, empty interval, `DisplayDate` = today.
- Interval grammar (spike-verified): trim, then `int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out n)` and `n >= 1`. Accepts "7", " 7 "; rejects "0", "-1", "+3", "1.5", "1e3", Arabic-Indic digits, "", "99999999999", "1 000" (`0` parses, so the `>= 1` test is separate).
- Refresh (ITEM-10, use case 2c) is a page command, not a dialog: `Refresh = Draft with Reminder.Date = ReminderRules.NextOccurrenceAfter(date, interval, Today())`, interval unchanged, no editor opens. Exposed only when `Expiry.IsExpired(date, today) && interval is not null` evaluated on the **draft** ("so a Reminder changed to an expired date in the draft can be refreshed before saving", `system-use-cases.md` line 713).

### Pattern 8: ITEM PAGE view (ITEM-22)
`ItemPageView.xaml` rewritten: row 0 top bar (close ×, Priority, Deadline [+ ×], Reminder [+ refresh, ×], star spacer, Undo, Redo, Save primary), row 1 the single full-width column: `TextBox` Title (large style, placeholder "Title", AutomationId `ItemPage.Title`), `TextBox` Description (placeholder "Add a description…", `ItemPage.Description`), and under the Title a Title-required message (`ItemPage.TitleRequired`, collapsed unless blank). Keep the existing ids `Page.Item`, `ItemPage.Close`, `ItemPage.Title`, `ItemPage.Description` [VERIFIED: ItemPageView.xaml lines 4, 13, 24, 29]; add `ItemPage.Priority`, `ItemPage.Deadline`, `ItemPage.Deadline.Clear`, `ItemPage.Reminder`, `ItemPage.Reminder.Clear`, `ItemPage.Reminder.Refresh`, `ItemPage.Save`. Title style: new `Style.Input.Title` based on `Style.Input.Text` with the `FontSize.Title` / `FontWeight.Title` tokens (the placeholder `TextBlock` inherits the control font). No `Border`/`Grid` carries an AutomationId (they get no UIA peer) [CITED: 02-RESEARCH.md Pattern 6/Anti-Patterns].

### Anti-Patterns to Avoid
- **A dirty flag instead of value equality**: breaks "undo back to baseline disables Save" and use cases 3a/3c.
- **`UpdateSourceTrigger=LostFocus` for Title/Description**: Save would not enable while typing and `Ctrl+S` would miss the text; use `PropertyChanged` plus focus-session steps.
- **Recording a history step per keystroke**: floods the 50-step history; contradicts native-undo scope.
- **`StringFormat` for dates in XAML**: formats with `Language` = en-us (Pitfall 3).
- **Calling `CloseItemPage()` from the Esc proxy directly**: bypasses the unsaved-changes flow (the exact bug waiting in the Phase 2 wiring).
- **Hardcoding colors, radii, margins, font sizes in the new XAML**: `Views_AndStyles_HardcodeNoStyleValues` accepts only `{...}` or `0` [VERIFIED: DesignTokenTests.cs:275-279 `Assert.IsTrue(trimmed.StartsWith('{') || trimmed == "0", ...)`].

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Page undo/redo stacks | A custom draft undo stack | `ChangeHistory` (second instance) + `SessionHistoryCommands` for the commands and tooltips | Capacity, redo clearing, failure semantics, tooltips and notices are already built and tested |
| Modal editors/confirmation | New overlay or window | `DialogHost` + `DialogViewModel<T>` + `DialogOverlay` templates | Focus trap, Esc, focus restore, scrim already done (Phase 2 gap plans 02-08/02-12) |
| Transactions | `try/Begin/Commit` | `DataStore.InTransaction` | Handles nesting and rollback |
| Error display | New toast | `NotificationCenter.ShowError(title, detail)` with the §1.11 three-part wording | Single mechanism (DC-09) |
| Clock | `DateTime.Today` | Injected `TimeProvider`, `FixedTimeProvider` in tests | Arch §1.3 |
| Native text undo | Reimplementing Ctrl+Z for text boxes | `TextBox` undo (`ApplicationCommands.Undo/Redo`), reset with `IsUndoEnabled` toggle | Spec requires native undo for focused fields |
| Gesture parsing/bindings | Hand-written `KeyBinding`s in XAML | `ActionKeyBindings` from the registry; `CreateScoped` for dialog keys | DC-10; arch §1.3 forbids XAML key bindings |
| Next recurring date | Loops adding the interval | Closed-form `k = elapsed / interval + 1` in `ReminderRules` | Verified table below; loops are slow for 1-day intervals years back |
| Calendar widget | A hand-built month grid | `System.Windows.Controls.Calendar` restyled with tokens | Keyboard navigation, culture, accessibility are built in; only styling is custom |

**Key insight:** the genuinely new logic is small and pure: the `ItemDraft` equality model, `ReminderRules`, the focus-session step recorder and the undo router. Everything else is composition of existing seams; the real risk is WPF behaviour at the edges (focus, popups, native undo), not business logic.

## Runtime State Inventory

Not a rename/refactor/migration phase. Omitted. (Data-format note: Save writes only the existing `Item` fields; no schema change, no migration. `Item.Reminder`/`Deadline` already map via `StoreMapper`.)

## Common Pitfalls

### Pitfall 1: Native undo of a freshly loaded TextBox blanks the Title
**What goes wrong:** the page opens, the Title `TextBox` gets its text from the binding, the USER presses `Ctrl+Z` in the field and the Title disappears.
**Why:** a programmatic `Text` assignment is an undo unit: spike on a fresh `TextBox`: `tb.Text = "A"` then `CanUndo=True`; after typing and a second programmatic set, `tb.Undo()` returns to the typed text [VERIFIED: spike this session, output "After programmatic Text='A': CanUndo=True" and "after IsUndoEnabled toggle CanUndo=False Text='A'"].
**How to avoid:** in the view, after the data context is applied and after every `DraftRestored` and `Saved`, run `box.IsUndoEnabled = false; box.IsUndoEnabled = true;` for the Title and Description boxes, and also on `LostKeyboardFocus` after the step was recorded, so native undo is strictly per focus session. Do it outside text-change events (`ChangeUndoEnabled` throws if a change block is open [CITED: dotnet/wpf TextBoxBase.cs via WebFetch]).
**Warning signs:** `CanUndo` true right after page open; first `Ctrl+Z` changes the Title.

### Pitfall 2: A disabled window `KeyBinding` still swallows its key; native-undo routing uncertainty
**What goes wrong:** assuming a disabled `Ctrl+Z`/`Ctrl+S` binding lets the key reach the focused control, or assuming a TextBox with an empty undo stack lets `Ctrl+Z` pass to the window.
**Why:** `CommandManager.TranslateInput` ends with `inputEventArgs.Handled = !continueRouting` whether or not the command ran [CITED: dotnet/wpf CommandManager.cs via WebFetch, comment "handle the input event - regardless of whether the command"]; for routed commands `continueRouting` comes from the CanExecute handlers and the TextBox query handlers I could read do not set it, so the empty-stack case could go either way [ASSUMED, A1]. Modified gestures cannot be raised in-process (`KeyGesture.Matches` reads the physical modifier state) [CITED: KeyboardFlowTests.cs header comment].
**How to avoid:** the router of Pattern 4 is correct under both outcomes; tests locate the window binding and execute its command (the `WindowBindingFor` helper in `KeyboardFlowTests`), never simulate Ctrl+key.

### Pitfall 3: Dates formatted in the wrong culture
**What goes wrong:** `{Binding Deadline, StringFormat=d}` shows "11/15/2026" on an Italian machine while the BACKLOG card shows "15/11/2026".
**Why:** `FrameworkElement.Language` defaults to `en-us` while `CurrentCulture` is it-IT [VERIFIED: spike output "Default Language=en-us", "CurrentCulture=it-IT"]. `Calendar` and `DatePicker` were measured to use the current culture without any override: header "novembre 2026", day letters "L M M G V S D", first day Monday, `DatePicker.Text` "15/11/2026" [VERIFIED: spike, mode `plain`].
**How to avoid:** all date strings come from one VM helper `DateText.Format(DateOnly) => date.ToString("d", CultureInfo.CurrentCulture)`, the same call as `BacklogCardViewModel.Format` [VERIFIED: BacklogCardViewModel.cs:86 `private static string Format(DateOnly date) => date.ToString("d", CultureInfo.CurrentCulture);`]; make the card delegate to it. Do not add a `Language` override (it works only before any element type is used and is not needed). Tests that assert text must format with `CultureInfo.CurrentCulture`.

### Pitfall 4: Calendar mouse capture when the popup closes on selection
**What goes wrong:** after picking a day the next click outside is swallowed ("two clicks needed"), or the popup does not close.
**Why:** `Calendar` takes mouse capture on the day button's mouse-down and releases it on mouse-up; closing the popup from `SelectedDatesChanged` (raised on mouse-down) can leave capture on the calendar [ASSUMED from training, A3].
**How to avoid:** close the popup from a dispatcher callback after the click completes (`BeginInvoke(DispatcherPriority.Input)`) and call `Mouse.Capture(null)` if `Mouse.Captured` is inside the calendar. Prove with a real-mouse smoke click (the smoke harness has `Invoke-MouseClick`) and a manual UAT item; an in-process test cannot prove it.

### Pitfall 5: Choosing the already-selected day raises no event
**What goes wrong:** with the current Deadline preselected, clicking that same day leaves the popup open (no `SelectedDatesChanged`), though use case 3a says the choice is a no-op.
**How to avoid:** also handle `PreviewMouseLeftButtonUp` on the calendar: when the original source is within a `CalendarDayButton` whose date equals the selected date, close the popup. Day buttons carry a `DateTime` data context [ASSUMED, A6]. Alternative: leave `SelectedDate` null and show the current Deadline only through `DisplayDate`, so every click is a change event and equality in the draft makes it a no-op (loses the visible selection, which use case step 2 asks for).

### Pitfall 6: Esc in a popup also fires the window `EditItem.Close` binding
**What goes wrong:** Esc pressed inside the open Priority/Deadline popup closes the popup and opens the unsaved-changes dialog (or closes the page).
**Why:** key events from popup content bubble through the logical parent into the owner window, where the registry binding sits [ASSUMED, A8]; `Popup` has no built-in Esc handling.
**How to avoid:** `PreviewKeyDown` on the popup content: Esc -> close, `e.Handled = true` (the drag "first Esc is consumed" precedent [CITED: ui-ux-specs.md §1.10]). Test by raising `PreviewKeyDown` on the popup child and asserting the page stays open and `Dialogs.IsOpen` is false.

### Pitfall 7: ToggleButton + `StaysOpen=false` popup reopens when clicked to close
**What goes wrong:** clicking the Priority button while its popup is open closes it (outside click) and the click reopens it.
**How to avoid:** bind `Popup.IsOpen` to a VM/view flag and set `IsHitTestVisible` of the toggle to false while open, or ignore the toggle click that closed the popup within the same input event [ASSUMED standard pattern, A4].

### Pitfall 8: Popup content is not in the window's visual tree (tests and UI Automation)
**What goes wrong:** `WpfTestHost.Find`/`Exists` walk `VisualTreeHelper` from the window and never see popup content [VERIFIED: WpfTestHost.cs:123-146 walks only `VisualTreeHelper.GetChild`]; the smoke `Find-ByAutomationId` searches `Descendants` of the main window handle [VERIFIED: smoke-phase1.ps1 lines 87-92], and whether popup content appears there is [ASSUMED, A5].
**How to avoid:** extend `WpfTestHost.Walk` to descend into `Popup.Child` when `IsOpen`; run the first spike on the real exe to see whether UIA finds `ItemPage.Priority.Option.*`; if not, drive popups with keyboard in smoke, or use the dialog fallback (Alternatives).

### Pitfall 9: Existing tests encode the read-only page
`ItemPage.Title` is read as a `TextBlock` in `CreateItemFlowTests.cs:39` and `KeyboardFlowTests.cs:35` (`WpfTestHost.Find<TextBlock>(window, "ItemPage.Title").Text`): change to `TextBox`. `new ItemPageViewModel(item, navigator)` is constructed in `BacklogPageViewModelTests.cs:155`, `DashboardViewModelTests.cs:164,407`, `SessionHistoryCommandsTests.cs:390,452,596`, `ItemPageViewModelTests.cs` (rewrite) and through the real composition in `CompositionRootTests.cs:76`: add a `BacklogFixture.NewItemPage(id)` helper (and the `ItemEditService` to the fixture) instead of touching each constructor call twice. `ActionRegistryConformanceTests.ExpectedWindowLevelIds` (lines 30-39) is a fixed list: add `EditItem.Save`, `EditItem.EditTitle`. `TabStopTests.IsInteractiveControl` is `element is Button or RadioButton or ToggleButton or CheckBox or TextBox;` [VERIFIED: TabStopTests.cs:175-176]: add `Calendar` (and its day buttons) only if a calendar is reachable in an audited state, and add the ITEM PAGE editors, the Reminder dialog and the unsaved dialog to `AuditEveryState` (02-15 asks for exactly this [CITED: 02-15-SUMMARY.md "Next Phase Readiness"]).

### Pitfall 10: Calendar default look violates the design system
The stock `Calendar` template uses framework colors and a dotted/default focus visual; `TabStopTests` treats any `FocusVisualStyle` that is not a project `Style.FocusVisual.*` as the framework default [CITED: 02-15-SUMMARY.md Deviations 2]. Plan a dedicated restyle task (`Calendar`, `CalendarItem`, `CalendarDayButton`, `CalendarButton` via `Calendar.CalendarItemStyle` etc.) with tokens only; budget it as the largest single UI task (A7). Fallback if it overruns: keep the stock template but set the focus-visual properties and accept framework colors for Phase 3, recorded as a known visual debt for Phase 6 polish (needs a USER decision because §1.2 forbids saturated colors).

### Pitfall 11: Architecture tests guard deletion and constructors
`ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` fails if any source file other than `BacklogService.cs` and `ItemRepository.cs` contains both "ItemRepository" and ".Delete(" [VERIFIED: ArchitectureTests.cs:14 `ExpectedRepositoryDeleters = ["BacklogService.cs", "ItemRepository.cs"]` and :44 condition]. `ItemEditService` references `ItemRepository`, so it must contain no `.Delete(` text (not even in comments). Phase 5's managed-file deletion must live in a different file or extend that test deliberately. `ViewModels_DoNotUseAServiceLocator` bans `IServiceProvider` in view model constructors/members [VERIFIED: ArchitectureTests.cs:77-96].

### Pitfall 12: Save wipes the BACKLOG's undo history
By spec (`system-use-cases.md` line 89: "*Save ITEM* empties both histories"). A USER who archived a card, opened another ITEM and saved will find Undo disabled on return. This is intended; make sure the acceptance test asserts it and the UAT notes it (G13).

### Pitfall 13: Re-basing after Save with an open text session, and Undo/Redo while typing
See Pattern 3. Two concrete test cases: (a) type in Title, `Ctrl+S`, leave the field: `History.UndoCommand.CanExecute` stays false; (b) type in Title and invoke Undo through UI Automation (no focus change): the pending text edit is flushed into a step first, then undone.

### Pitfall 14: Closing the application with a dirty draft
`MainWindow` close and `Alt+F4` are not part of the Close flow; the draft is lost silently (G8). The smoke `Stop-Todo2026` uses `CloseMainWindow` and expects exit within 15 s [VERIFIED: smoke-phase1.ps1 lines 101-111]: if G8 is resolved by intercepting `Closing`, every smoke scenario must leave the ITEM PAGE clean.

### Pitfall 15: WPF test flakiness on an in-use desktop (STATE.md concern)
Four Phase 2 tests that depend on real keyboard focus/foreground flaked on a used desktop [CITED: STATE.md "[Phase 2, tests, open]"]. Mitigation rules for Phase 3 tests: assert behaviour on view models first (`Unit` category); in view tests use `FocusManager.GetFocusedElement(window)` (logical focus) like `TabStopTests`, never rely on the real pointer or foreground; invoke buttons through UI Automation peers (`WpfTestHost.Click`); raise `GotKeyboardFocus`/`LostKeyboardFocus` by calling `Focus()` plus `DoEvents()` and assert on the VM; mark everything that needs the desktop `TestCategory("Wpf")` so the `Unit` filter stays deterministic.

## Code Examples

### `ReminderRules` (pure, spike-verified table)
```csharp
// Next occurrence strictly after today: smallest date + k * interval, k >= 1 (use case Set ITEM Reminder 2c).
public static DateOnly? NextOccurrenceAfter(DateOnly date, int intervalDays, DateOnly today)
{
    var elapsed = today.DayNumber - date.DayNumber;                 // >= 0 for an expired Reminder
    var k = elapsed < 0 ? 1L : (elapsed / intervalDays) + 1L;
    var next = (long)date.DayNumber + k * intervalDays;
    return next > DateOnly.MaxValue.DayNumber ? null : DateOnly.FromDayNumber((int)next);  // null = overflow
}
public static bool TryParseInterval(string text, out int? intervalDays) { /* "" -> true, null (one-time); else NumberStyles.None invariant, >= 1 */ }
```
Spike output [VERIFIED: spike this session] with `date = 2026-01-01`, interval 7: today = date -> 2026-01-08; today = date+6 -> 2026-01-08; today = date+7 -> 2026-01-15 (strictly after: Jan 8 is not allowed); today = date+8 -> 2026-01-15; today before the date -> 2026-01-08; interval 1 with today 2026-04-11 -> 2026-04-12; interval `int.MaxValue` -> overflow (null). `DateOnly.MaxValue.DayNumber` = 3652058. The refresh command must treat `null` as "not available" (and the editor may accept any interval 1..int.MaxValue; see G6).

### Draft and Save shape
```csharp
public sealed record ReminderDraft(DateOnly Date, int? IntervalDays);
public sealed record ItemDraft(string Title, string Description, Priority Priority, DateOnly? Deadline, ReminderDraft? Reminder)
{
    public bool IsTitleValid => !string.IsNullOrWhiteSpace(Title);
    public static ItemDraft From(Item item) => new(item.Title, item.Description, item.Priority, item.Deadline,
        item.Reminder is null ? null : new ReminderDraft(item.Reminder.Date, item.Reminder.IntervalDays));
}
// Domain shapes used above [VERIFIED: Item.cs:10-16 "public enum Priority { Highest, High, Medium, Low, }" (one per line),
//  Reminder.cs:5-7 "public DateOnly Date { get; set; }" / "public int? IntervalDays { get; set; }",
//  Item.cs:38-44 "public DateOnly LastModifiedDate", "public DateOnly? Deadline", "public Reminder? Reminder"].
```
```csharp
// ItemEditService.Save, skeleton (arch §1.3: TimeProvider injected, DataStore transaction):
public Item Save(Guid id, ItemDraft draft)
{
    if (!draft.IsTitleValid) throw new ArgumentException("The Title must contain at least one visible character.", nameof(draft));
    var saved = data.InTransaction(() =>
    {
        var current = items.FindById(id) ?? throw new InvalidOperationException("The ITEM no longer exists.");
        if (ItemDraft.From(current) == draft) return current;         // nothing to write, LastModifiedDate untouched
        draft.ApplyTo(current);                                        // only the draft's fields
        current.LastModifiedDate = Today();
        if (!items.Update(current)) throw new InvalidOperationException("The ITEM no longer exists.");
        return current;                                                // no ordering call: saving never reorders
    });
    sessionHistory.Clear();                                            // after the commit only
    return saved;
}
```
(The no-op branch must still not clear histories incorrectly: the page only calls Save when `HasChanges`; keep `Clear()` inside the "wrote something" path or accept clearing on a no-op, and test the chosen behaviour.)

### Title-required and Save state
```csharp
public bool IsTitleRequiredVisible => !Draft.IsTitleValid;
private bool CanSave() => HasChanges && Draft.IsTitleValid;
// [RelayCommand(CanExecute = nameof(CanSave))] private void Save() { FlushTextEdit(); TrySave(); }
```

### Icon geometries to add (Heroicons v2.2.0 outline, `d` joined with one space, normalization as in Icons.README.md)
```
Icon.Flag (flag):      M3 3V4.5M3 21V15M3 15L5.77009 14.3075C7.85435 13.7864 10.0562 14.0281 11.9778 14.9889L12.0856 15.0428C13.9687 15.9844 16.1224 16.2359 18.1718 15.7537L21.2861 15.0209C21.097 13.2899 21 11.5313 21 9.75C21 7.98343 21.0954 6.23914 21.2814 4.52202L18.1718 5.25369C16.1224 5.73591 13.9687 5.48435 12.0856 4.54278L11.9778 4.48892C10.0562 3.52812 7.85435 3.28641 5.77009 3.80748L3 4.5M3 15V4.5
Icon.Refresh (arrow-path): M16.0228 9.34841H21.0154V9.34663M2.98413 19.6444V14.6517M2.98413 14.6517L7.97677 14.6517M2.98413 14.6517L6.16502 17.8347C7.15555 18.8271 8.41261 19.58 9.86436 19.969C14.2654 21.1483 18.7892 18.5364 19.9685 14.1353M4.03073 9.86484C5.21 5.46374 9.73377 2.85194 14.1349 4.03121C15.5866 4.4202 16.8437 5.17312 17.8342 6.1655L21.0154 9.34663M21.0154 4.3558V9.34663
```
[VERIFIED: the two SVGs fetched from the pinned tag this session]. The Priority icon choice (`flag`) and refresh icon are discretion (G10); `Icon.Calendar`, `Icon.Bell`, `Icon.Close`, `Icon.Undo`, `Icon.Redo` exist [VERIFIED: Icons.xaml lines 9-15].

### Registry rows to add (ids and shortcuts equal the spec rows)
Spec rows [VERIFIED: ui-ux-specs.md lines 192, 201-208, 215-219]: `EditItem.EditTitle` (`Ctrl+T`), `EditItem.EditDescription`, `EditItem.EditPriority`, `EditItem.SetDeadline`, `EditItem.SetDeadline:ClearDeadline`, `EditItem.ClearDeadline`, `EditItem.SetReminder`, `EditItem.SetReminder.ReminderEditor:ClearReminder`, `EditItem.ClearReminder`, `EditItem.RefreshReminder`, `EditItem.Save` (`Ctrl+S`), `EditItem.Close` (`Esc`, exists), `EditItem.Close:Save`, `EditItem.Close:Discard`, `EditItem.Close:Cancel` (`Esc`). Surfaces: `EditItem` for the page rows, `EditItem.CloseDialog` for the three `Close:*` rows. `WindowLevel` gains `EditItem.Save` and `EditItem.EditTitle`; every `WindowLevel` id needs a command in `CommandsByActionId` or `ActionKeyBindings.Create` throws "No command is registered for the action ..." [VERIFIED: ActionKeyBindings.cs:14-17], so `DashboardViewModel` supplies proxies that are disabled when the ITEM PAGE is not active.

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| Read-only ITEM PAGE host (D-11) | Editable draft page with page history | This phase | `ItemPageViewModel` constructor, view and 8 test call sites change |
| `EditItem.Close` calls `CloseItemPage` directly | Close goes through the unsaved-changes flow | This phase | `DashboardViewModel` proxy rewired |
| `Undo`/`Redo` window commands = session history only | Router: native text / page history / session history | This phase | `CommandsByActionId` entries become router commands |

**Deprecated/outdated:** `SessionHistory.IsAvailable = false` on the ITEM PAGE stays correct for the session history; do not remove it. The Phase 2 statement "no Undo or Redo here" in `ItemPageViewModel`'s header comment is obsolete.

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | When the focused TextBox has nothing to undo, `Ctrl+Z` reaches (or is swallowed before) the window binding; unknown which | Pattern 4, Pitfall 2 | Low: the router is correct either way; only the literal "does nothing" case would differ in feel |
| A2 | Pasting multi-line text into a single-line `TextBox` keeps the line breaks (only programmatic `Text` was tested; the multi-line programmatic value was kept) | G9 | Medium: a Title with a hidden line break appears on the card; mitigated by normalizing at commit |
| A3 | `Calendar` inside a popup can keep mouse capture when the popup closes during the selecting click | Pitfall 4 | Medium: UX defect (double click); caught by a real-mouse smoke click and UAT |
| A4 | Standard fix for the ToggleButton + popup reopen problem works as described | Pitfall 7 | Low |
| A5 | Popup content appears under the main window in UI Automation `Descendants` | Pitfall 8 | Medium: smoke scenario for popups may need keyboard-only driving or the dialog fallback |
| A6 | `CalendarDayButton` has a `DateTime` data context and clicking the selected day raises no `SelectedDatesChanged` | Pitfall 5 | Low-medium: popup would not close on a same-date click |
| A7 | Restyling `Calendar` to tokens needs full `CalendarItem`/day-button templates (largest UI task) | Pitfall 10 | Medium: schedule risk |
| A8 | Esc from popup content bubbles to the window-level `EditItem.Close` binding unless handled | Pitfall 6 | Medium: accidental close; cheap to guard and test |
| A9 | Mouse-clicking a focusable button raises `LostKeyboardFocus` on the focused TextBox before the click executes; UI Automation `Invoke` does not move focus | Pattern 3 | Low: `FlushTextEdit()` at the start of every command makes it independent |
| A10 | Toggling `IsUndoEnabled` inside `LostKeyboardFocus` (outside a change block) is safe | Pitfall 1 | Low: spike toggled it outside events only |
| A11 | Closing the page with the TextBox focused leaves no stray step: `LostKeyboardFocus` fires while the page is being replaced | Pattern 5 | Low: `FlushTextEdit()` is also called at the start of `CloseCommand` |

## Open decisions / spec gaps (raise as decision requests; do not resolve silently)

Two **cross-document inconsistencies** (CLAUDE.md: cite both, impact, resolution):

- **X1. "Title is required" signal is defined nowhere.** `system-use-cases.md` line 428: "How the UI signals that the Title is required is defined in the UI/UX specification." `ui-ux-specs.md` v1.19 contains no such definition (§1.11 and §2.4 are silent; the only "required" in that file is its own purpose paragraph). Impact: ITEM-01 / success criterion 1 cannot be implemented to spec. *Recommendation:* inline message under the Title field ("A title is required to save.") on a `Color.Pastel.Peach` pill (no saturated color, §1.2), plus the Save tooltip with the same text and the same sentence in the unsaved-changes dialog (line 1090 "states that the Title is required"); add one bullet to §1.11.
- **X2. "persisted Deadline" vs the draft.** *Set ITEM Deadline* step 2 says the date selector shows "the ITEM's persisted Deadline as the current selection", while the Deadline control and use cases 3a/3b speak of the draft, and *Set ITEM Reminder* step 2 says "the ITEM's current Reminder". Impact: after an unsaved Deadline change the selector would contradict the control. *Recommendation:* the selector shows the **draft** value; fix the wording of step 2 in the use case.

Spec gaps (the plan needs a decision; recommendation in italics):

| # | Gap | Recommendation |
|---|-----|----------------|
| G1 | = X1 | see above |
| G2 | **Page-history step names** for tooltips (`Undo: <step>`): the spec names session steps only ("verbs are Create, Archive, Move, Default order, Schedule and Unschedule") | `Edit title`, `Edit description`, `Set priority 'High'`, `Set deadline`, `Clear deadline`, `Set reminder`, `Clear reminder`, `Refresh reminder`; add to §2.1 rules |
| G3 | **Text step granularity and native undo scope** | One step per focus session; native undo is per focus session (reset on blur, after page Undo/Redo and after Save) so the two mechanisms never interleave; record in §2.1 |
| G4 | **Focused text field with an empty native stack** on `Ctrl+Z`/`Ctrl+Y`, and `Ctrl+Shift+Z` (not a native TextBox gesture) | Literal spec: nothing happens (native only); `Ctrl+Shift+Z` performs the field's native redo; page history only when no text field has focus or via the buttons |
| G5 | **Unsaved-changes dialog**: heading, message, button order, initial focus | Heading "Unsaved changes", body "Save your changes before closing?"; buttons left to right Cancel (secondary), Discard (neutral), Save (primary, rightmost) like the Archive/Delete dialog; initial focus on Save, or Cancel while Save is disabled |
| G6 | **Reminder editor dialog**: heading, labels, confirm label, keys (`Esc`/`Enter` have no registry row and no rule assigns them), rejected-vs-disabled confirm, interval upper bound, display text of a recurring Reminder | Heading "Reminder"; buttons Cancel, "Clear reminder" (only when set), "Set reminder" (primary); keys bound in the dialog view like `ConfirmationDialogView` (Esc cancel, Enter confirm when valid); Confirm disabled plus inline hint satisfies "rejects the confirmation"; accept 1..`int.MaxValue` and make Refresh overflow-safe; control text "15/11/2026" or "15/11/2026, every 7 days" ("every day" for 1) |
| G7 | **Date selector form**: popup vs dialog (the spec says "opens a date selection control" for Deadline and "dialog" only for Reminder) | Popup anchored to the control (compact top bar), dialog host as fallback |
| G8 | **Application close with a dirty draft** (STORE-05 / requirements §1.4 "never silently loses data"; *Close ITEM PAGE* says it is "the only way out" but the window can still be closed) | Intercept `MainWindow.Closing` while the ITEM PAGE has changes and run the same Save/Discard/Cancel flow; needs a spec sentence; otherwise document the loss as accepted |
| G9 | **Line breaks** pasted into Title/Description on the page (the capture dialog converts them to spaces at confirmation, *Create New ITEM* step 3) | Same rule at focus-session commit and at Save |
| G10 | **Top bar details**: spacer between Reminder and Undo, Priority icon, refresh icon, small "×" size, expired styling of the Reminder control | Star spacer so Undo/Redo/Save are right-aligned (spec order kept); `flag`, `arrow-path`; token `Size.IconButtonSmall`; no special expired style beyond the Refresh icon |
| G11 | **Initial focus on page open / after Create** | None (first Tab stop is Close; `Ctrl+T` focuses Title, select all); keeps `Esc`/`Ctrl+Z` semantics predictable |
| G12 | **Midnight rollover while the page is open** (expiry/Refresh visibility evaluated at edit time) | Same as card D-24: evaluated on draft change and at command execution, no timer |
| G13 | **Save wipes the BACKLOG undo history** | Already spec-mandated (line 89); keep, test, mention in UAT |
| G14 | **`EditItem.EditTitle` `Ctrl+T` meaning** | Focus the Title field and select all |
| G15 | **Esc while a popup is open** | First Esc closes the popup only (consistent with the drag rule) |

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | build, tests, spike | Yes | 10.0.403 (`dotnet --list-sdks`); `global.json` pins 10.0.100 with `rollForward: latestFeature` [VERIFIED: global.json] | — |
| Interactive Windows desktop (WPF test host, smoke) | `Wpf` tests, `smoke-phase1.ps1` | Yes on the USER's machine (flaky when in use, STATE.md) | Windows 11 Home 10.0.26300 | `Unit` category runs headless of focus |
| PowerShell + UI Automation | smoke script | Yes (existing, 13 scenarios) | — | — |
| Network / new tools | — | not needed | — | — |

**Missing dependencies with no fallback:** none. The smoke script must be run by the USER with hands off keyboard and mouse [CITED: STATE.md "Smoke script" note]; this research did not run it.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | MSTest 4.5.2 (`[TestMethod]`, `[STATestMethod]`), categories `Unit` and `Wpf`, assembly-wide `[assembly: DoNotParallelize]` [VERIFIED: MSTestSettings.cs `[assembly: DoNotParallelize]`] |
| Config file | `tests/Todo2026.Tests/Todo2026.Tests.csproj` (net10.0-windows, UseWPF), `MSTestSettings.cs` |
| Quick run command | `dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "TestCategory=Unit"` (add `--filter "FullyQualifiedName~<Class>"` for one class) [CITED: 02-VALIDATION.md] |
| Full suite command | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` (build with warnings as errors, then all tests) |
| UI smoke (USER-run) | `scripts/publish.ps1`, then `scripts/smoke-phase1.ps1 -Scenario ItemEdit` (new) or `All` |

### Phase Requirements -> Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| ITEM-01 | Blank/whitespace Title accepted in draft, Save disabled, Title-required flag visible, signal shown | unit (VM) + in-process view | `... --filter "FullyQualifiedName~ItemPageViewModelTests\|ItemPageViewTests"` | VM test file exists (rewrite), view test Wave 0 |
| ITEM-02 | Description edit, empty and whitespace valid, Save enabled | unit | same | Wave 0 cases |
| ITEM-07 | Four values; same value = no step, no change; Save writes Priority; Default order afterwards uses it, Save itself does not reorder | unit (`ItemEditServiceTests`) + flow | `... --filter "FullyQualifiedName~ItemEditServiceTests\|ItemPageViewModelTests"` | Wave 0 |
| ITEM-08 | Set/clear Deadline, same date no-op, independent of Reminder; popup picks and closes; "×" only when set | unit + in-process view | `... --filter "FullyQualifiedName~ItemPageViewModelTests\|ItemPageViewTests"` | Wave 0 |
| ITEM-09 | Reminder editor: date required, interval grammar table, one-time vs recurring, clear, same values no-op, cancel; Deadline untouched | unit (dialog VM + `ReminderRulesTests`) | `... --filter "FullyQualifiedName~ReminderEditorDialogViewModelTests\|ReminderRulesTests"` | Wave 0 |
| ITEM-10 | `NextOccurrenceAfter` table (today = date, interval-1, date+6/+7/+8, before date, overflow); Refresh only when expired and recurring on the draft; refresh keeps interval, draft only (persisted unchanged until Save) | unit | `... --filter "FullyQualifiedName~ReminderRulesTests\|ItemPageViewModelTests"` | Wave 0 |
| ITEM-19 | All fields saved; LastModifiedDate = injected today; Status, CreatedDate, ArchivedDate, ordering snapshot identical; Save disabled when unchanged; failed save (record deleted behind the service) keeps store, draft, both histories and shows the error; **successful Save empties page history and session history (ROADMAP-required test)**; `Ctrl+S` proxy executes Save and is disabled behind a dialog | unit + flow | `... --filter "FullyQualifiedName~ItemEditServiceTests\|ItemPageViewModelTests\|DashboardViewModelTests"` | Wave 0 |
| ITEM-20 | No changes: silent close, no dialog; changes: dialog with Save/Discard/Cancel; Save disabled + message when Title blank; Discard leaves record and LastModifiedDate byte-equal and session history untouched; Cancel stays with draft; failed Save from the dialog stays open; after close the new BACKLOG page card shows saved Title/Description/expiry pill | unit (dashboard rig) + `MainWindowHost` flow | `... --filter "FullyQualifiedName~ItemPageViewModelTests\|UnsavedChangesDialogViewModelTests\|ItemPageFlowTests"` | Wave 0 |
| ITEM-21 | Undo/Redo steps for each edit kind; buttons act on page history even with a text field focused; `UndoCommand` disabled when empty with tooltip names; text-focused router sends native undo; new edit clears redo; capacity 50; Save and Close end it; native undo reset after load, restore and Save | unit + in-process view | `... --filter "FullyQualifiedName~ItemPageViewModelTests\|ItemPageViewTests\|DashboardViewModelTests"` | Wave 0 |
| ITEM-22 | Top bar control order is close, Priority, Deadline, Reminder, Undo, Redo, Save; placeholders "Title" and "Add a description…", no labels; full width; no hardcoded style values; Tab visits only interactive controls with one focus indicator | in-process view + `DesignTokenTests` + `TabStopTests` | `... --filter "FullyQualifiedName~ItemPageViewTests\|DesignTokenTests\|TabStopTests\|IconTests"` | Wave 0 / extend |
| Registry (UI-06 slice) | New rows equal the spec; `EditItem.Close:Cancel` Esc on its own surface; window-level list updated | unit | `... --filter "FullyQualifiedName~ActionRegistryConformanceTests\|ActionKeyBindingsTests"` | exists, edit |

### Sampling Rate
- **Per task commit:** the quick `Unit` command plus the class filter of the touched area.
- **Per wave merge:** `scripts/verify.ps1`.
- **Phase gate:** `verify.ps1` green, `publish.ps1` green, USER-run smoke `-Scenario All` including `ItemEdit`, then `/gsd-verify-work`.

### Wave 0 Gaps
- [ ] `tests/Todo2026.Tests/ReminderRulesTests.cs` — interval grammar and next-occurrence tables (ITEM-09, 10); no WPF.
- [ ] `tests/Todo2026.Tests/ItemEditServiceTests.cs` — fields, LastModifiedDate, no reorder (ordering snapshot), failure injection, session history cleared (ITEM-19).
- [ ] `tests/Todo2026.Tests/ItemDraftTests.cs` — value equality, `From`/`ApplyTo` leave other fields alone.
- [ ] `tests/Todo2026.Tests/ItemPageViewModelTests.cs` — rewrite (old tests assert read-only getters at lines 23-24).
- [ ] `tests/Todo2026.Tests/ReminderEditorDialogViewModelTests.cs`, `UnsavedChangesDialogViewModelTests.cs`.
- [ ] `tests/Todo2026.Tests/ItemPageViewTests.cs` (in-process, `Wpf`) and `ItemPageFlowTests.cs` (real composition via `MainWindowHost`, Close/Save/Discard through UI Automation peers and the located window bindings).
- [ ] `Support/BacklogFixture.cs`: add `ItemEditService` and `NewItemPage(id)`; `Support/WpfTestHost.cs`: descend into open `Popup.Child` in `Walk`, helper to open a popup.
- [ ] Edit existing: `KeyboardFlowTests.cs:35`, `CreateItemFlowTests.cs:39` (TextBlock to TextBox), `ActionRegistryConformanceTests.ExpectedWindowLevelIds`, `DashboardViewModelTests` proxy tests for `EditItem.Close`, `TabStopTests` (`IsInteractiveControl`, `AuditEveryState`), the eight `ItemPageViewModel` constructor call sites, `IconTests` via README rows only.
- [ ] Smoke: new scenario `ItemEdit` appended to `scripts/smoke-phase1.ps1` (see below); the file is the harness for all phases despite its name.
- [ ] No new framework install.

**Smoke scenario `ItemEdit` should cover** (real keyboard/mouse, USER-run, sandboxed data): create an ITEM via the existing `New-ItemViaUi`, reopen it by double-click; Tab/click into Title, type, observe `ItemPage.Save` enabled and `ItemPage.TitleRequired` appear when the Title is cleared and disappear when retyped; `Ctrl+S`, Save becomes disabled, Undo stays disabled; change Priority through the popup with the keyboard and with one real mouse click; set a Deadline with a real mouse click on a day in the popup and check the **next outside click is not swallowed** (Pitfall 4); open the Reminder dialog, enter interval `7`, confirm, check the "×" and Refresh affordances; press `Ctrl+Z` with focus on a non-text control (page undo) and with focus in the Title (native undo); `Esc` with changes shows Save/Discard/Cancel, Cancel keeps the page, Discard returns to the BACKLOG with the persisted Title; `Esc` with the Save choice returns with the updated card; leave the ITEM PAGE clean before `Stop-Todo2026` (Pitfall 14).

**Manual-only items (human check at end of phase, `human_verify_mode: end-of-phase`):** appearance of the top bar, popups and the restyled Calendar against §1.2-1.4 (no saturated colors, no dotted focus rectangle, one ring); popup placement and click-through behaviour on the USER's 200 % dual-monitor setup; real-mouse Calendar behaviour (Pitfall 4/5); feel of `Ctrl+Z` inside versus outside a text field; reading the Italian date format on the control against the card.

## Security Domain

`security_enforcement` is enabled (absent/true), ASVS level 1 [VERIFIED: .planning/config.json `"security_enforcement": true, "security_asvs_level": 1`].

### Applicable ASVS Categories

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | no | single-user offline app (arch §1.6) |
| V3 Session Management | no | — |
| V4 Access Control | no | — |
| V5 Input Validation | yes | Title non-blank, interval `NumberStyles.None` invariant parse with `>= 1`, Reminder requires a date, date range from `DateOnly`, validation in Core (`ItemEditService`) so a view bug cannot persist invalid data |
| V6 Cryptography | no | — |
| V8 Data Protection / integrity | yes (integrity) | one `DataStore` transaction; draft never persisted partially; Discard writes nothing |
| V12 Files | no new file access in this phase | Phase 5 owns managed files |

### Known Threat Patterns for this stack

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Invalid interval text ("1e3", negative, huge, non-ASCII digits) corrupting a Reminder or overflowing `DateOnly` | Tampering | strict parse + `>= 1`; closed-form refresh returns null on overflow (spike-verified) |
| Silent data loss: draft discarded without a choice (Esc, window close) | Repudiation/Denial | Close flow (ITEM-20); window-close gap G8 |
| Half-saved ITEM or reordered BACKLOG after a failed Save | Tampering | single transaction; no ordering write; histories cleared only after commit |
| Raw exception text in the error notice | Information disclosure | use `StoreFailure.Describe(ex)` plus "Your data is unchanged." as Phase 2 does [CITED: 02-RESEARCH.md Pattern 3]; the accepted risk AR-4 concerns only the global handler |
| Undo applying across a Save (overwriting saved work) | Tampering | both histories cleared on Save (spec) |

## Sources

### Primary (HIGH confidence)
- Repository files read this session: `src/Todo2026.Core` (`Item.cs`, `Reminder.cs`, `BacklogService.cs`, `ChangeHistory.cs`, `HistoryStep.cs`, `HistoryConfirmation.cs`, `Expiry.cs`, `ActionRegistry.cs`, `ItemRepository.cs`, `DataStore.cs`), `src/Todo2026.App` (`ItemPageViewModel.cs`, `DashboardViewModel.cs`, `BacklogPageViewModel.cs`, `BacklogCardViewModel.cs`, `CompositionRoot.cs`, `ActionKeyBindings.cs`, `SessionHistoryCommands.cs`, `DialogHost.cs`, `PageNavigator.cs`, dialog VMs/views, `DialogOverlay`, `HistoryButtonsView`, `ItemPageView.xaml`, styles `Buttons`/`Inputs`/`Dialog`, `Tokens.xaml`, `Icons.xaml`, `Icons.README.md`), tests (`ActionRegistryConformanceTests`, `DesignTokenTests`, `IconTests`, `ArchitectureTests`, `SafetyScanTests`, `KeyboardFlowTests`, `TabStopTests`, `DashboardViewModelTests`, `ItemPageViewModelTests`, support classes), `scripts/smoke-phase1.ps1`, `scripts/verify.ps1`, `Directory.Build.props`, `Directory.Packages.props`, `global.json`.
- Specs: `.specs/system-use-cases.md` v1.54 (Undo/Redo, Open ITEM, Edit Title/Description/Priority, Set Deadline/Reminder, Save, Close), `.specs/ui-ux-specs.md` v1.19 (§1.2-1.4, 1.7, 1.10, 1.11, 2.1, 2.4), `.specs/entity-model.md` (Expired, LastModifiedDate, Reminder), `.specs/architectural-decisions.md` §1.3-1.4.
- Planning: REQUIREMENTS.md, STATE.md, ROADMAP.md Phase 3 and Cross-Cutting Conventions, `02-RESEARCH.md`, `02-PATTERNS.md`, `02-15-SUMMARY.md`, `02-14-SUMMARY.md`, `02-VALIDATION.md`.
- Spike (throw-away console WPF app in the session scratchpad, no repository file touched): default `Language`, `Calendar`/`DatePicker` culture, TextBox `CanUndo` after programmatic `Text`, `IsUndoEnabled` toggle, `DateOnly` next-occurrence table, interval parser table.

### Secondary (MEDIUM confidence)
- dotnet/wpf source via WebFetch: `CommandManager.cs` (`Handled = !continueRouting` comment), `TextBoxBase.cs` (`ChangeUndoEnabled` clears the stack and throws inside a change block). Heroicons v2.2.0 `flag.svg`, `arrow-path.svg` (raw GitHub, pinned tag).

### Tertiary (LOW confidence)
- Training-knowledge items A2-A8, A10, A11 above; each is flagged and has a test or spike that settles it.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH, no new packages, every library already pinned and in use.
- Architecture: HIGH for draft/history/Save/Close (patterns proven in Phase 2 and spike-checked); MEDIUM for the undo router and popup behaviour (A1, A3-A8).
- Pitfalls: HIGH for 1, 3, 9, 11 (verified); MEDIUM for 4-8, 10 (assumed, test or spike named).

**Research date:** 2026-11-15
**Valid until:** 2026-12-15 (stable stack; the specs may gain a version before planning, re-read `.specs/` versions then)
