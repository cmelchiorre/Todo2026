---
phase: 03-item-page-core
plan: 04
subsystem: ui
tags: [wpf, dialogs, calendar, mvvm, keyboard, tdd, reminder]

requires:
  - phase: 03-item-page-core
    provides: ItemDraft, ReminderDraft, TitleRequiredMessage, ReminderRules, registry rows EditItem.CloseDialog (plan 03-01); Style.Calendar (plan 03-02)
  - phase: 02-backlog-core
    provides: DialogHost, DialogViewModel<TResult>, DialogOverlay, ArchiveDelete and Capture dialog patterns
provides:
  - UnsavedChangesChoice (Cancel, Save, Discard) and UnsavedChangesDialogViewModel(bool isTitleValid), with its view and overlay template
  - ReminderEditorResult(ReminderDraft?) and ReminderEditorDialogViewModel(ReminderDraft?, DateOnly), with its view and overlay template
  - Automation ids UnsavedDialog.* and ReminderDialog.*
  - TabStopTests audit of ten states (three new dialog states)
affects: [03-05 close flow (unsaved-changes dialog), 03-08 Reminder control (Reminder editor), 03-09 smoke and end-of-phase check]

actuals:
  tokens: 14500
  tasks: 3
  commits: 5

tech-stack:
  added: []
  patterns:
    - "Cancel-first result enum so default(T), Esc and every dismissal are the safe value"
    - "Dialog view model returns a record whose null Reminder means Clear and whose null result means Cancel"
    - "Calendar hosted in a dialog: day button takes the initial focus, mouse capture released on PreviewMouseUp"
    - "Dialog keys without registry rows bound in the view (Esc on the view, Enter on the field)"

key-files:
  created:
    - src/Todo2026.App/ViewModels/Dialogs/UnsavedChangesDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/UnsavedChangesDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/UnsavedChangesDialogView.xaml.cs
    - src/Todo2026.App/ViewModels/Dialogs/ReminderEditorDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/ReminderEditorDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/ReminderEditorDialogView.xaml.cs
    - tests/Todo2026.Tests/UnsavedChangesDialogViewModelTests.cs
    - tests/Todo2026.Tests/ReminderEditorDialogViewModelTests.cs
    - tests/Todo2026.Tests/ItemDialogsViewTests.cs
  modified:
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - tests/Todo2026.Tests/TabStopTests.cs

key-decisions:
  - "Save of the unsaved-changes dialog is also guarded inside the command, because RelayCommand.Execute does not re-check CanExecute"
  - "ReminderEditorDialogViewModel.Confirm re-parses through ReminderRules and returns nothing when the values are invalid (same reason)"
  - "Calendar was NOT added to IsInteractiveControl: the Calendar is Focusable=False (plan 03-02), the day and month buttons are Buttons"
  - "The audit asserts that each dialog state really contains the dialog's own controls, so an unrendered template cannot pass"

requirements-completed: [ITEM-09, ITEM-20]

coverage:
  - id: D1
    description: "Unsaved-changes dialog: heading, message, Cancel/Discard/Save left to right, Save focused, Esc from EditItem.Close:Cancel cancels, Discard and Save complete with their choice"
    requirement: "ITEM-20"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemDialogsViewTests.cs#UnsavedDialog_InTheRealWindow_ShowsItsTexts_FocusesSave_AndEscCancels"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemDialogsViewTests.cs#UnsavedDialog_ClickingDiscardOrSave_CompletesWithThatChoice"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/UnsavedChangesDialogViewModelTests.cs#Cancel_IsTheResultOfEveryDismissal"
        status: pass
    human_judgment: false
  - id: D2
    description: "Blank Title: Save disabled, 'A title is required to save.' shown, Cancel focused, Discard and Cancel available"
    requirement: "ITEM-20"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemDialogsViewTests.cs#UnsavedDialog_WithABlankTitle_DisablesSave_StatesWhy_AndFocusesCancel"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/UnsavedChangesDialogViewModelTests.cs#WithABlankTitle_SaveIsDisabled_AndTheSentenceIsShown"
        status: pass
    human_judgment: false
  - id: D3
    description: "Reminder editor state: seeded from the given Reminder (or empty with today's month), date required, the one interval grammar at both bounds, one-time when empty, same values give an equal ReminderDraft, Clear only when set, Cancel gives null"
    requirement: "ITEM-09"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ReminderEditorDialogViewModelTests.cs (all cases)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Reminder editor in the real window: calendar focus, Enter confirms only when valid, Esc cancels, Clear button only with a Reminder, hints follow the values"
    requirement: "ITEM-09"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemDialogsViewTests.cs#ReminderDialog_StartsWithFocusInTheCalendar"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemDialogsViewTests.cs#ReminderDialog_EnterInTheInterval_ConfirmsOnlyWhenValid"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemDialogsViewTests.cs#ReminderDialog_EscCancels"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemDialogsViewTests.cs#ReminderDialog_ClearButton_IsShownOnlyWhenAReminderIsSet"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemDialogsViewTests.cs#ReminderDialog_HintsFollowTheValues"
        status: pass
    human_judgment: false
  - id: D5
    description: "Tab stops of both dialogs: only interactive controls, exactly one project focus indicator each (unsaved-changes valid and blank Title, Reminder editor)"
    requirement: "ITEM-20"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#NoFocusableElement_KeepsTheDefaultFocusVisual and #EveryTabStop_StillShowsAnIndicator"
        status: pass
    human_judgment: false
  - id: D6
    description: "Look of the Reminder dialog (centered 480-DIP panel, calendar matching the Deadline one, hints) and a real mouse click on a day followed by one click on 'Set reminder'"
    verification: []
    human_judgment: true
    rationale: "Visual match and real pointer capture behaviour cannot be asserted in-process; carried to the plan 03-09 smoke and the end-of-phase human check"

plan_head_before: 652c86b06b54ce6cde104455997ab7333dde924b
plan_head_after: 321b017beea89d50a31c68d6e974081424d6cc70
commits: 5

duration: 9min
completed: 2026-11-17
status: complete
---

# Phase 3 Plan 04: Item page dialogs Summary

**The unsaved-changes dialog (Cancel-first result, Save or Cancel focused, Esc from the registry) and the Reminder editor (restyled Calendar, one Core interval grammar, Esc and Enter bound in the view) on the Phase 2 dialog host, both in the Tab-stop audit.**

## Performance

- **Duration:** about 9 min
- **Started:** 2026-11-17T14:24:05Z
- **Completed:** 2026-11-17T14:33Z
- **Tasks:** 3 (1 tracer, 2 TDD)
- **Files modified:** 11 (9 created, 2 modified; no `.specs/`, STATE.md or ROADMAP.md change)

## Accomplishments

- `UnsavedChangesDialogViewModel(bool isTitleValid)` and its view: heading "Unsaved changes", message "Save your changes before closing?", buttons Cancel (secondary), Discard (neutral), Save (primary, rightmost). Save has the initial focus; with a blank Title Save is disabled, "A title is required to save." is shown and Cancel has the initial focus. Esc comes from `EditItem.Close:Cancel` (surface `EditItem.CloseDialog`) and `UnsavedChangesChoice.Cancel` is `default`, so every dismissal is Cancel. Discard is never default or focused.
- `ReminderEditorDialogViewModel(ReminderDraft?, DateOnly)` and its view: seeded with the given (draft) Reminder or empty on the month of today; "Set reminder" is enabled only with a date and an interval that `ReminderRules.TryParseInterval` accepts; inline hints "Choose a date." and "Enter a whole number of days, 1 or more."; Clear reminder only when a Reminder is set. Confirm returns a `ReminderDraft` equal to the given one for unchanged values (use case 3c), a one-time Reminder for an empty interval (2b), `ReminderEditorResult(null)` for Clear (2a) and null for Cancel (3d).
- Both dialogs are mapped in `DialogOverlay.xaml` (five typed templates) and join `TabStopTests` (ten audited states).

## Task Commits

1. **Task 1: Tracer, unsaved-changes dialog in the real window** - `f0b81b8` (feat)
2. **Task 2: Reminder editor view model** - RED `5c455aa` (test), GREEN `dff9e04` (feat)
3. **Task 3: Reminder editor view and Tab-stop audit** - RED `085ba34` (test), GREEN `321b017` (feat)

**Plan metadata:** the `docs(03-04)` commit that adds this SUMMARY (not counted in `commits`).

## TDD Evidence

**Task 1 (tracer):** tests and implementation together; the tracer feedback gate re-ran the full `scripts/verify.ps1` (525 passed, 2 skipped, `VERIFY PASSED`) before expansion: tracer verified end to end.

**Task 2 RED** (`5c455aa`, `dotnet test --filter ReminderEditorDialogViewModelTests|ReminderRulesTests`): 22 failed, 35 passed. A compiling shell view model returned wrong constants, so the targets failed on their behaviour assertions: `Seeded_WithAReminder` (SelectedDate), `Seeded_WithoutAReminder` (DisplayDate), `Texts_AreTheDecidedOnes` (Heading), every `IntervalGrammar_*` row (ConfirmCommand.CanExecute / IsIntervalHintVisible), `ChoosingADate_...`, `TypingAnInvalidInterval_...`, the four Confirm/Clear result tests. `Cancel_GivesNull` and `ReminderRulesTests` passed on the shell (expected). `semanticAssessment`: the target tests executed and failed on the planned assertions, not on setup, discovery or compile faults. `gsd check tdd-red-evidence` was not run: `workflow.tdd_mode` is off and the localised MSTest console report is none of its supported formats; the assessment is manual.
**Task 2 GREEN** (`dff9e04`): 62/62 in the filter (with `UnsavedChangesDialogViewModelTests`), then `verify.ps1` 548 passed, 2 skipped, `VERIFY PASSED`.

**Task 3 RED** (`085ba34`, filter `ItemDialogsViewTests|TabStopTests`): 9 failed. The 7 `ReminderDialog_*` view tests failed with `No Calendar/TextBox/Button with automation id 'ReminderDialog.*' in the visual tree` (no template yet); `NoFocusableElement_KeepsTheDefaultFocusVisual` and `EveryTabStop_StillShowsAnIndicator` failed on the new assertion "REMINDER dialog: the dialog's own controls ('ReminderDialog.*') are among the audited Tab stops". `semanticAssessment`: failures are the planned assertions. Honest note: the three new audit states alone would have passed before the view existed, because the window behind the overlay still has Tab stops; the extra assertion added to `AuditEveryState` (each dialog state must contain its own controls) is what gives the audit teeth.
**Task 3 GREEN** (`321b017`): filter `ItemDialogsViewTests|TabStopTests|DialogOverlayTests|DesignTokenTests|ActionKeyBindingsTests` 50/50, then `verify.ps1` 555 passed, 2 skipped, `VERIFY PASSED`.

`Calendar` was NOT added to `TabStopTests.IsInteractiveControl`: that predicate is used only by the Tab-cycle walks, the Calendar is `Focusable=False` since plan 03-02, and the focusable parts (day and month buttons) are `Button`s. The audit found no Calendar part with a framework focus visual, so `Resources/Styles/Calendar.xaml` is unchanged.

## Files Created/Modified

- `src/Todo2026.App/ViewModels/Dialogs/UnsavedChangesDialogViewModel.cs`, `Views/Dialogs/UnsavedChangesDialogView.xaml(.cs)` - the unsaved-changes dialog
- `src/Todo2026.App/ViewModels/Dialogs/ReminderEditorDialogViewModel.cs`, `Views/Dialogs/ReminderEditorDialogView.xaml(.cs)` - the Reminder editor
- `src/Todo2026.App/Views/DialogOverlay.xaml` - two new typed templates
- `tests/Todo2026.Tests/UnsavedChangesDialogViewModelTests.cs`, `ReminderEditorDialogViewModelTests.cs`, `ItemDialogsViewTests.cs` - new unit and real-window tests
- `tests/Todo2026.Tests/TabStopTests.cs` - three new audited states and the "own controls present" assertion

## Decisions Made

- Both commands that gate a result also guard in their body (`Save`, `Confirm`): `RelayCommand.Execute` does not re-check `CanExecute`, so a direct call with a blank Title or an invalid interval must not complete the dialog (threat T-3-12, defence in depth; Core `Save` re-validates anyway).
- The Calendar of the Reminder editor is a bare restyled `Calendar` with a two-way `SelectedDate` binding, not the `DateSelectorView` of plan 03-02: the editor selects first and confirms with a button, whereas the selector commits on a click.
- The initial focus goes to the day button (the Calendar is not focusable), with the same selection, today, month-first-day fallback as `DateSelectorView.FocusSelection`; the logic is repeated in the view (about 15 lines) because `DateSelectorView` is outside this plan's files.
- The Calendar's mouse capture is released on `PreviewMouseUp` (the known WPF Calendar behaviour that swallows the next click on another control). Not provable in-process; see the human check below.

## Decisions needing spec write-back

No spec file was edited. The orchestrator writes these back after the USER confirms.

**D-05 / D-06 (unsaved-changes dialog and Reminder editor)** - `ui-ux-specs.md` (v1.19 -> 1.20) section 1.11 "Dialogs", appended to the bullet:

```diff
-... The Archive/Delete dialog has the heading "Archive or delete?", the ITEM Title, and the buttons Cancel, Delete (neutral), Archive (primary, rightmost, initial focus). `Tab` cycles only over the dialog's controls. ...
+... The Archive/Delete dialog has the heading "Archive or delete?", the ITEM Title, and the buttons Cancel, Delete (neutral), Archive (primary, rightmost, initial focus). The unsaved-changes dialog has the heading "Unsaved changes", the text "Save your changes before closing?" and the buttons Cancel (secondary), Discard (neutral) and Save (primary, rightmost); Save has the initial focus, or Cancel while Save is disabled because the Title is blank, in which case the dialog also states "A title is required to save." The Reminder editor has the heading "Reminder", a date selection (required), a recurring-interval field with the placeholder "Repeat every … days (optional)" that accepts a whole number from 1 to 2147483647, and the buttons Cancel, "Clear reminder" (neutral, only when a Reminder is set) and "Set reminder" (primary); while no date is chosen or the interval is not valid, "Set reminder" is disabled and a hint under the field says "Choose a date." or "Enter a whole number of days, 1 or more."; `Esc` cancels and `Enter` in the interval field confirms. `Tab` cycles only over the dialog's controls. ...
```

**D-06 (keys without registry rows)** - `ui-ux-specs.md` section 2.1 Rules:

```diff
-- Keys that a rule of this section assigns to a dialog (e.g. `Esc` in the Undo/Redo confirmation) are bound in that dialog's view and need no Action Registry row.
+- Keys that a rule of this document assigns to a dialog (e.g. `Esc` in the Undo/Redo confirmation, `Esc` and `Enter` in the Reminder editor, §1.11) are bound in that dialog's view and need no Action Registry row.
```

**D-06 (Reminder control text and overflow-safe Refresh)** - `ui-ux-specs.md` section 1.11 "Compact properties in the top bar", appended: "The Reminder control shows its date, followed by ", every N days" for a recurring Reminder (", every day" for an interval of 1). Dates use the short date format of the USER's regional settings." and `system-use-cases.md` (v1.54 -> 1.55) *Set ITEM Reminder* Additional Information, appended to the RefreshReminder bullet: "When the next occurrence would fall after the last representable date, Refresh is not exposed."

D-02 (the editor is seeded from the draft) is carried by plan 03-07's D-02 diff, which also fixes *Set ITEM Reminder* step 2 wording ("current" means the draft).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] CA1822 and CA1805 analyzer errors on the first builds**
- **Found during:** Task 1 and Task 2 (RED shell)
- **Issue:** constant expression-bodied properties (`Heading => "..."`) are flagged CA1822 (warnings are errors); the RED shell's `= false` initialisers CA1805.
- **Fix:** constant texts are get-only auto-properties with initialisers; shell properties without redundant initialisers.
- **Files modified:** the two view model files (before their commits)
- **Verification:** build and tests green

**2. [Rule 1 - Bug] A direct `Save` or `Confirm` execute could complete a dialog that the UI disables**
- **Found during:** Task 1 test authoring (`SaveCommand.Execute` on a blank-Title dialog completed it)
- **Issue:** CommunityToolkit `RelayCommand.Execute` does not re-check `CanExecute`.
- **Fix:** body guards in `UnsavedChangesDialogViewModel.Save` and `ReminderEditorDialogViewModel.Confirm`; a test (`WithABlankTitle_SaveIsDisabled_...`) asserts a direct Execute completes nothing.
- **Committed in:** `dff9e04`

**3. [Rule 2 - Missing critical] TabStopTests audit extended with an "own controls present" assertion**
- **Found during:** Task 3 RED
- **Issue:** the new audited states passed even without a view, because the page behind the overlay still has Tab stops.
- **Fix:** `AuditEveryState` asserts each of the three new states contains Tab stops with its dialog's automation-id prefix.
- **Files modified:** `tests/Todo2026.Tests/TabStopTests.cs` (already in files_modified)
- **Committed in:** `085ba34`

---

**Total deviations:** 3 auto-fixed (1 blocking, 1 bug, 1 missing critical). **Impact on plan:** none on scope; all inside the planned files.

## Issues Encountered

- The machine locale is Italian: `dotnet test` prints `Superato!` / `Non superati`, so the plan's `fails_when` text for `Passed!` cannot match literally; `VERIFY PASSED` and the numeric summary were used.
- `git` calls combined with `$(...)`, `&&` chains or here-docs in one Bash command are refused by the worktree guard, so git commands were issued as plain calls.
- No WPF focus flake occurred in the four full `verify.ps1` runs. `.claude/settings.local.json` shows modified (line-ending artifact) and was never staged.

## Human check (end of phase, plan 03-09)

Once the Reminder control opens the editor: the "Reminder" dialog is a centered panel; the calendar matches the Deadline one; the placeholder reads "Repeat every … days (optional)"; typing "0" greys "Set reminder" and shows the hint; Esc closes it; Enter in the interval field confirms; with a real mouse, one click on a day followed by ONE click on "Set reminder" confirms (the capture release on `PreviewMouseUp` is not provable in-process).

## Known Stubs

None. The RED shell of `ReminderEditorDialogViewModel` was replaced in the next commit. No `.planning/WINDOWS.md` entry needed.

## Threat Flags

None. T-3-11 (Cancel default and focus, never Discard) and T-3-12 (one Core grammar gates Confirm, Enter on invalid values does nothing) are mitigated and covered by `Cancel_IsTheResultOfEveryDismissal`, `UnsavedDialog_InTheRealWindow_..._EscCancels`, `UnsavedDialog_WithABlankTitle_...`, `IntervalGrammar_*` and `ReminderDialog_EnterInTheInterval_ConfirmsOnlyWhenValid`. T-3-SC: no package added.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

Plan 03-05 can show `new UnsavedChangesDialogViewModel(draft.IsTitleValid)` and act on `UnsavedChangesChoice`; plan 03-08 can show `new ReminderEditorDialogViewModel(draftReminder, today)` and compare the returned `ReminderEditorResult.Reminder` with its draft (null dialog result = cancelled, `Reminder` null = clear). No blockers.

## Self-Check: PASSED

- Created files exist: UnsavedChangesDialogViewModel.cs, UnsavedChangesDialogView.xaml(.cs), ReminderEditorDialogViewModel.cs, ReminderEditorDialogView.xaml(.cs), the three new test files.
- Commits f0b81b8, 5c455aa, dff9e04, 085ba34, 321b017 are ancestors of HEAD (`git rev-list --count` from the plan base: 5).
- Acceptance greps returned the planned counts (3, 4, 2, 5, 10, 5 and the Task 1 and Task 2 greps); `scripts/verify.ps1` printed `VERIFY PASSED` (555 passed, 2 pre-existing skips).

---
*Phase: 03-item-page-core*
*Completed: 2026-11-17*
