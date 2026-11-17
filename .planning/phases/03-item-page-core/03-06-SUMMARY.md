---
phase: 03-item-page-core
plan: 06
subsystem: ui
tags: [wpf, mvvm, undo-redo, page-history, native-undo, keyboard-shortcuts, tdd]

requires:
  - phase: 03-item-page-core
    provides: ItemDraft, ItemEditService (clears the session history after its commit), editable ItemPageViewModel with Draft/baseline/TrySave and the Saved event, native-undo reset in ItemPageView (plans 03-01, 03-03)
  - phase: 02-backlog-core
    provides: ChangeHistory, HistoryStep, SessionHistoryCommands, HistoryButtonsView, DashboardViewModel proxies and window bindings
provides:
  - Page history of the ITEM PAGE (second ChangeHistory, capacity 50, whole-draft snapshot steps without confirmation metadata)
  - One page-history step per text focus visit of Title or Description ("Edit title", "Edit description"), with D-09 line-break normalization at commit
  - IPendingEdit seam on SessionHistoryCommands (Undo enabled and named while a visit holds uncommitted typing, Redo disabled, flush before Undo/Redo)
  - Circular Undo and Redo buttons (HistoryButtonsView) in the ITEM PAGE top bar, before Save
  - Save empties both histories (ROADMAP-required test)
  - Native TextBox undo scoped to one focus visit (reset on leaving a field, after a page Undo or Redo, after Save)
  - Undo/Redo window shortcut routers in DashboardViewModel (native text undo, page history or session history)
affects: [03-07 priority, 03-08 deadline and reminder (push steps via PushStep), 03-05 close flow (FlushTextEdit/IsTextFieldFocused available), 03-09 smoke, Phases 4-5 (Tags, Contents, Links steps)]

actuals:
  tokens: 12000
  tasks: 3
  commits: 5

tech-stack:
  added: []
  patterns:
    - "Page history is a second ChangeHistory driven through the same SessionHistoryCommands as the session one"
    - "A pending-edit seam (IPendingEdit) lets uncommitted typing count as the top step without recording per keystroke"
    - "Window Undo/Redo are routers built with AddProxy: ITEM PAGE enabled whenever no dialog is open, other pages follow the session commands"
    - "View raises focus visits (GotKeyboardFocus/LostKeyboardFocus) and performs the focused TextBox's own Undo/Redo on request"

key-files:
  created:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs
    - tests/Todo2026.Tests/ItemPageHistoryTests.cs
    - tests/Todo2026.Tests/ItemPageViewTests.cs
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/Services/SessionHistoryCommands.cs
    - src/Todo2026.App/ViewModels/DashboardViewModel.cs
    - src/Todo2026.App/Views/ItemPageView.xaml
    - src/Todo2026.App/Views/ItemPageView.xaml.cs
    - tests/Todo2026.Tests/SessionHistoryCommandsTests.cs
    - tests/Todo2026.Tests/DashboardViewModelTests.cs
    - tests/Todo2026.Tests/ActionKeyBindingsTests.cs
    - tests/Todo2026.Tests/CompositionRootTests.cs

key-decisions:
  - "The page exposes PageUndoCount and PageRedoCount (public, read-only) because tests have no InternalsVisibleTo access to the private page ChangeHistory"
  - "SessionHistoryCommands became IDisposable so a page detaches its dialog-host subscription; the singleton DialogHost would otherwise keep every closed page history alive"
  - "A text visit is open exactly while a page text box has the keyboard focus, so IsTextFieldFocused is simply 'a visit is open'; the router and the view both rely on it"
  - "Restore and Save re-base an open visit BEFORE assigning the draft, so no transient pending edit flashes in the Undo tooltip"

patterns-established:
  - "PushStep(name, before, after) is the one way plans 03-07 and 03-08 record property steps; call FlushTextEdit() first"
  - "Tests simulate a keystroke with TextBox.AppendText, never with a bound Text assignment (not a native undo unit on this runtime)"

requirements-completed: [ITEM-21, ITEM-19]

coverage:
  - id: D1
    description: "The USER types a new Title, leaves the field, clicks the circular Undo (tooltip 'Undo: Edit title') and the Title is back; Redo (tooltip 'Redo: Edit title') brings it again"
    requirement: "ITEM-21"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewTests.cs#EditTitle_LeaveTheField_UndoButtonRestoresIt_RedoButtonReappliesIt"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageHistoryTests.cs#TextVisit_IsOneStep_UndoAndRedoRestoreTheDraft"
        status: pass
    human_judgment: false
  - id: D2
    description: "One page step per focus visit; a visit without a change adds none; no page Undo or Redo ever opens a confirmation; untouched page has 'Nothing to undo' / 'Nothing to redo'"
    requirement: "ITEM-21"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageHistoryTests.cs#AVisitWithoutAChange_AddsNoStep and #PageUndo_NeverAsks and #AnUntouchedPage_HasNothingToUndoOrRedo"
        status: pass
    human_judgment: false
  - id: D3
    description: "A pending (uncommitted) edit enables and names Undo and disables Redo; Undo through UI Automation commits it first and then undoes it; Save while typing leaves no step behind"
    requirement: "ITEM-21"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/SessionHistoryCommandsTests.cs#APendingEdit_EnablesUndo_NamesIt_DisablesRedo_AndIsFlushedFirst"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageHistoryTests.cs#TypingEnablesUndo_BeforeTheFieldIsLeft and #SaveWhileTyping_LeavesNoStepBehind"
        status: pass
    human_judgment: false
  - id: D4
    description: "A successful Save empties BOTH histories (page and session); a failed Save leaves both as they were"
    requirement: "ITEM-19"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageHistoryTests.cs#SuccessfulSave_EmptiesBothHistories"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageHistoryTests.cs#FailedSave_KeepsBothHistories"
        status: pass
    human_judgment: false
  - id: D5
    description: "A new edit after an Undo discards the redo steps; at most 50 page steps are kept; a step is recorded only when the draft differs by ordinal value; line breaks become one space at commit"
    requirement: "ITEM-21"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageHistoryTests.cs#NewEditAfterUndo_DiscardsRedo, #TheHistoryKeepsFiftySteps, #AStepIsRecordedOnlyWhenTheDraftDiffersByOrdinalValue, #LineBreaks_BecomeSpacesWhenTheVisitIsCommitted, #LineBreaksInTheDescription_BecomeSpacesToo"
        status: pass
    human_judgment: false
  - id: D6
    description: "Native undo of the Title and Description boxes is empty after leaving a field, after a page Undo or Redo and after Save"
    requirement: "ITEM-21"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewTests.cs#NativeUndo_IsEmptyAfterLeaving_AfterPageUndo_AndAfterSave"
        status: pass
    human_judgment: false
  - id: D7
    description: "Ctrl+Z, Ctrl+Y, Ctrl+Shift+Z: native text undo/redo when a text field has focus (nothing when empty), page history otherwise on the ITEM PAGE, session history (with Phase 2 confirmations) on the other pages, nothing behind a dialog"
    requirement: "ITEM-21"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DashboardViewModelTests.cs#UndoAndRedo_OnSessionPages_RunTheSessionHistory, #UndoAndRedo_OnTheItemPage_RunThePageHistory, #UndoOnTheItemPage_WithATextFieldFocused_AsksForNativeUndo"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewTests.cs#CtrlZ_InTheFocusedTitle_IsNativeOnly_OutsideItIsThePageHistory, #CtrlShiftZ_InTheFocusedTitle_IsNativeRedo"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/SessionHistoryCommandsTests.cs#ShortcutBindings_OpenTheSameConfirmation (session confirmations through the router)"
        status: pass
    human_judgment: false
  - id: D8
    description: "Real key presses (Ctrl+Z inside the focused Title, Tab out, Ctrl+Z, Ctrl+Y, Save) feel right: native undo only inside the field, one whole-edit step outside it, Undo and Redo disabled after Save"
    verification: []
    human_judgment: true
    rationale: "Modified gestures cannot be raised in-process (KeyGesture.Matches reads the physical modifier state) and the WPF TextBox's own handling of a key with an empty native stack is a runtime behaviour (research Assumption A1); the plan's human-check covers it"

plan_head_before: 40d43d7e71b4ad432c19581c44119253a08b8f09
plan_head_after: 302d61f359951c8bb2f0e83c2783bb83da27d6a8
commits: 5

duration: 45min
completed: 2026-11-17
status: complete
---

# Phase 3 Plan 06: ITEM PAGE Page History Summary

**The ITEM PAGE has its own Undo/Redo: a second ChangeHistory of whole-draft snapshot steps (one per Title or Description focus visit, counted while the USER is still typing), circular buttons in the top bar, a Save that empties both histories, native text undo confined to one focus visit, and Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z routers that pick native undo, the page history or the session history.**

## Performance

- **Duration:** about 45 min (the start time was not captured at the first command; estimate)
- **Completed:** 2026-11-17
- **Tasks:** 3 (1 tracer, 2 TDD)
- **Files modified:** 12 (3 created, 9 modified), plus this SUMMARY

## Accomplishments

- `ItemPageViewModel.History.cs`: `BeginTextEdit`/`EndTextEdit`/`FlushTextEdit`, `PushStep`, `Restore`, `PendingDescription`/`Flush` (`IPendingEdit`), `IsTextFieldFocused`, `UndoFromShortcut`/`RedoFromShortcut`, events `DraftRestored`, `NativeUndoRequested`, `NativeRedoRequested`. Steps are `new HistoryStep(name, () => Restore(before), () => Restore(after))` with no origin page and no removed entity, so no page Undo or Redo opens a confirmation (D-14).
- `SessionHistoryCommands`: optional `PendingEdit` seam, `NotifyPendingChanged()`; with no pending edit every path is as before (all Phase 2 `SessionHistoryCommandsTests` and `UndoRedoFlowTests` stay green).
- `TrySave` commits the open visit, saves, empties the page history and re-bases the open visit, so leaving the field after Ctrl+S records nothing (Pitfall 13a).
- `ItemPageView`: focus events drive the visits; leaving a field commits and resets its native undo; `DraftRestored` and `Saved` reset both boxes; native undo/redo requests run the focused box's own `Undo()`/`Redo()` only when it has something to undo or redo.
- `DashboardViewModel`: `Undo` and `Redo` window commands are `AddProxy` routers (ITEM PAGE: enabled whenever no dialog is open; other pages: the session command's own `CanExecute`/`Execute`).

## Task Commits

1. **Task 1 (tracer): Title edit, leave the field, Undo button restores, Redo reapplies** - `dc569ec` (feat)
2. **Task 2 RED: pending edit, Save emptying both histories, native undo scope** - `bad07c3` (test)
3. **Task 2 GREEN** - `3ca2177` (feat)
4. **Task 3 RED: router tests** - `35ae5b8` (test)
5. **Task 3 GREEN: shortcut routers and native undo/redo handling** - `302d61f` (feat)

**Plan metadata:** the `docs(03-06)` commit that adds this SUMMARY (not counted in `commits`).

## TDD Evidence

**Tracer (Task 1)**: tests and implementation together; the tracer gate re-ran `scripts/verify.ps1` end to end (576 passed, 2 skipped, `VERIFY PASSED`): tracer verified end to end, expansion continued.

**Task 2 RED** (`bad07c3`, filter `SessionHistoryCommandsTests|ItemPageHistoryTests|ItemPageViewTests|UndoRedoFlowTests|BacklogPageViewModelTests`): 8 failed. The summary line was cut off by my output filter, so only the failing list is recorded: `TypingEnablesUndo_BeforeTheFieldIsLeft` (Undo not enabled: "the typing already offers Undo"), `SuccessfulSave_EmptiesBothHistories` (page UndoCount 1, expected 0), `SaveWhileTyping_LeavesNoStepBehind` (1, expected 0), `LineBreaks_BecomeSpacesWhenTheVisitIsCommitted` and `LineBreaksInTheDescription_BecomeSpacesToo` (text kept its line breaks), `NativeUndo_IsEmptyAfterLeaving_AfterPageUndo_AndAfterSave` (Redo did not bring the typing back, the Undo did not flush), `APendingEdit_EnablesUndo_NamesIt_DisablesRedo_AndIsFlushedFirst` and `APendingEdit_DisablesRedo_EvenWithARedoStep` (seam not wired). `semanticAssessment`: every failing target executed and failed on its planned assertion, not on compile, setup or fixture faults (the shell was only the `IPendingEdit` interface, the `PendingEdit` property and a `NotifyPendingChanged` that refreshes). `FailedSave_KeepsBothHistories`, `NewEditAfterUndo_DiscardsRedo`, `TheHistoryKeepsFiftySteps`, `AStepIsRecordedOnlyWhenTheDraftDiffersByOrdinalValue`, `WithoutAPendingEdit_NothingChanges` and `AVisitWithoutAChange_AddsNoStep` passed on arrival: the tracer already delivered those behaviours, so they are regression pins, not RED (recorded honestly, nothing fabricated). `gsd check tdd-red-evidence` was not run: the localised (Italian) MSTest console output is none of its supported report formats; the assessment is manual.
**Task 2 GREEN** (`3ca2177`): the same filter 97/97 passed, then `verify.ps1` 589 passed, 2 skipped, `VERIFY PASSED`. Quoted: `SuccessfulSave_EmptiesBothHistories` GREEN (ROADMAP Cross-Cutting Conventions, D-13): after `TrySave()` the page `PageUndoCount` and `PageRedoCount` are 0, `History.UndoCommand` and `RedoCommand` cannot execute, and `fixture.History.UndoCount` is 0 (it was 1 before).

**Task 3 RED** (`35ae5b8`, filter `DashboardViewModelTests|ActionKeyBindingsTests|CompositionRootTests|SessionHistoryCommandsTests|ItemPageViewTests|UndoRedoFlowTests|KeyboardFlowTests`): 4 failed, 90 passed, 94 total. Failing: `UndoAndRedo_OnTheItemPage_RunThePageHistory` and `UndoOnTheItemPage_WithATextFieldFocused_AsksForNativeUndo` (the shortcut command was the session command, unavailable on the ITEM PAGE: `CanExecute` false), `CtrlZ_InTheFocusedTitle_IsNativeOnly_...` (`CanExecute` false while a field has focus) and `CtrlShiftZ_InTheFocusedTitle_IsNativeRedo` (the native undo never ran: Title stayed "Pay rentx"). `semanticAssessment`: each ran and failed on the planned assertion. The router tests of the session pages and the renamed binding test passed on arrival: while the router is not there the window command IS the session command, so they pin "same behaviour on session pages" as regression (planned: they replace identity assertions). The shell of this RED was the VM methods `UndoFromShortcut`/`RedoFromShortcut` and the two events (they are final).
**Task 3 GREEN** (`302d61f`): same filter 94/94 passed, then `verify.ps1` 593 passed, 2 skipped, `VERIFY PASSED`; `UndoRedoFlowTests`, `HistoryConfirmationTests` and the Phase 2 confirmation tests stay green.

## Adapted tests (D-04 / D-15)

- `DashboardViewModelTests.UndoAndRedo_AreTheSessionHistoryCommandObjects` removed and replaced by `UndoAndRedo_OnSessionPages_RunTheSessionHistory`, `UndoAndRedo_OnTheItemPage_RunThePageHistory`, `UndoOnTheItemPage_WithATextFieldFocused_AsksForNativeUndo`: it asserted an implementation detail (window Undo/Redo is the session command object) that D-04 changes on purpose; the behaviour it protected (same enablement and effect on session pages) is asserted by the first replacement.
- `ActionKeyBindingsTests.WindowLevel_BindsCtrlZ_CtrlY_AndCtrlShiftZ_ToTheSessionHistoryCommands` renamed `..._ToTheUndoAndRedoCommands`: it looks the bound commands up through `CommandsByActionId["Undo"]`/`["Redo"]`; every gesture assertion kept.
- `SessionHistoryCommandsTests.ShortcutBindings_OpenTheSameConfirmation`: only the binding lookup changed (`CommandsByActionId["Undo"]`/`["Redo"]`); every assertion kept, and it proves the router still opens the Phase 2 confirmations on a session page.
- `CompositionRootTests.Ready_ArchiveAndSettingsPagesShareTheDashboardSessionHistory`: the one identity line became "CommandsByActionId["Undo"] cannot execute on a fresh BACKLOG, like SessionHistory.UndoCommand"; the four shared-history `AreSame(shared, ...)` stay.
- No test was weakened or deleted otherwise.

## Decisions Made

- `PageUndoCount`/`PageRedoCount` are public read-only members of the page (the tests of this plan and later plans read them); there is no `InternalsVisibleTo` and exposing the `ChangeHistory` itself would let callers mutate it.
- `SessionHistoryCommands` implements `IDisposable` (Rule 2, memory): each page builds one over the singleton `DialogHost` and the old code subscribed an unremovable lambda to it, so every closed page history would have been kept alive. `ItemPageViewModel.Dispose` calls `History.Dispose()`.
- `IsTextFieldFocused` is "a visit is open", which the view keeps in step with the real keyboard focus through `GotKeyboardFocus`/`LostKeyboardFocus`. It also commits when the window is deactivated (focus leaves the box).
- `FlushTextEdit` normalizes line breaks of the visited field before comparing, so a visit whose only change was removed by D-09 records nothing.

## Decisions needing spec write-back

No spec file was edited. The orchestrator writes these back after the USER confirms.

**D-03 (page-history step names; gap G2)** - `ui-ux-specs.md` (v1.19 -> 1.20) §2.1 Rules, after "A step is named ...":

```diff
 - A step is named "<verb> '<Title>'" (Title cut to 39 characters plus an ellipsis beyond 40).
+- A step of the page history is named for the edit it reverts: "Edit title", "Edit description", "Set priority '<value>'" (the new value), "Set deadline", "Clear deadline", "Set reminder", "Clear reminder", "Refresh reminder".
```

**D-04 (text step granularity, native undo scope, focused field with nothing to undo; gaps G3, G4)** - `ui-ux-specs.md` §2.1 Rules, the ITEM PAGE bullet:

```diff
-- On the ITEM PAGE, while a text field has focus, `Ctrl+Z` and `Ctrl+Y` / `Ctrl+Shift+Z` perform the field's native text undo and redo. The page-history action applies when no text field has focus, and always when the button is clicked.
+- On the ITEM PAGE, while a text field has focus, `Ctrl+Z` and `Ctrl+Y` / `Ctrl+Shift+Z` perform only the field's native text undo and redo (nothing happens when the field has nothing to undo or redo). The page-history action applies when no text field has focus, and always when the button is clicked. All the typing of one focus visit of a text field is one page-history step, recorded when focus leaves the field or another action runs; the Undo button already offers it while the USER types. The native undo of a field covers only the current focus visit: it is empty when the page opens, when the field gains focus, and after a page-history Undo or Redo or a Save.
```

D-09's diff is carried by plan 03-01; D-13 is already specified; D-14 and D-15 need no spec change.

## Probe coverage

- **ITEM-21 empty:** an untouched page has Undo and Redo disabled with "Nothing to undo" / "Nothing to redo" (`AnUntouchedPage_HasNothingToUndoOrRedo`); a focused field with nothing to undo ignores Ctrl+Z (`CtrlZ_InTheFocusedTitle_IsNativeOnly_OutsideItIsThePageHistory`, second Ctrl+Z).
- **ITEM-21 encoding:** a step is recorded only when the draft differs by ordinal value, no trimming and no normalization (`AStepIsRecordedOnlyWhenTheDraftDiffersByOrdinalValue`).
- **Assumption (flagged, unchanged):** the granularity of a field's native undo inside one focus visit (per word, per paste) is WPF's TextBox behaviour and is neither specified nor tested further.
- **Runtime finding carried from 03-03, used here:** a bound programmatic `Text =` assignment is not a native undo unit on this runtime (contradicts research Pitfall 1), so every native-undo test simulates a keystroke with `TextBox.AppendText`. The scoping design (reset on leaving a field, after a restore, after Save) is kept as defence and is proven by `CanUndo` false after each, with a `CanUndo` true check before it so the assertion is meaningful. The research Assumption A1 (whether a key reaches the window when the TextBox's native stack is empty) is covered by routing, not relied on: the router is enabled on the ITEM PAGE and the view ignores an empty native stack.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] `SessionHistoryCommands` leaked the page history through the singleton dialog host**
- **Found during:** Task 2 (the plan says `Dispose()` "also detaches what the history part subscribed")
- **Issue:** the constructor subscribed an anonymous handler to `DialogHost.PropertyChanged` that could never be removed, and a page builds its own `SessionHistoryCommands` for each opened ITEM.
- **Fix:** the handler is a field; `SessionHistoryCommands` is `IDisposable`; the page disposes it.
- **Files modified:** `src/Todo2026.App/Services/SessionHistoryCommands.cs`, `src/Todo2026.App/ViewModels/ItemPageViewModel.cs`
- **Verification:** all `SessionHistoryCommandsTests` and `UndoRedoFlowTests` unchanged and green.
- **Committed in:** `3ca2177`

**2. [Rule 1 - Test] Tests that type use `AppendText`, and the Ctrl+Z test was restructured**
- **Found during:** Task 2 and Task 3 test design
- **Issue:** the plan sketches "set its Text" and then expects a native undo; per the 03-03 finding a bound `Text` assignment is not a native undo unit, and the plan's Task 3 view test cannot page-undo after a native undo (the draft is back at its baseline, so there is no page step).
- **Fix:** the tests type with `AppendText`, then type again and leave the field to create the page step before the page Undo; the Redo of the page history while typing is not enabled (a pending edit disables it), so that check happens after the focus moved.
- **Files modified:** `tests/Todo2026.Tests/ItemPageViewTests.cs`
- **Committed in:** `bad07c3`, `35ae5b8`

**3. [Process] Several new tests passed on arrival**
- **Found during:** the RED runs of Tasks 2 and 3 (listed under TDD Evidence). The tracer already delivered those behaviours, and on session pages the router is observably the session command before the router exists. They remain as regression pins; the RED of each task is the set of failing tests named above.

**4. [Process] `PageUndoCount`/`PageRedoCount` added to the page's public surface** (not in the plan's artifact list; see Decisions Made).

---

**Total deviations:** 2 auto-fixed (1 missing critical, 1 test correction), 2 process notes. **Impact on plan:** no scope creep; all changes are inside the plan's `files_modified`.

## Issues Encountered

- The machine locale is Italian: `dotnet test` prints `Superato!`/`Non superato`, so the plan's `Passed!` text cannot match literally; `VERIFY PASSED` and the numeric summary were used.
- The worktree guard refuses git commands combined with `&&` or `$(...)`, so git calls were issued as plain separate commands; the per-plan ledger `gsd-plan-head-before-03-06` was written with the verified spawn HEAD.
- No WPF focus flake occurred in the five full or filtered runs of the focus-dependent tests (the Got/LostKeyboardFocus events fire in the test host window). `.claude/settings.local.json` shows modified (line-ending artifact) and was never staged.

## Known Stubs

None.

## Threat Flags

None. T-3-17 (Undo across a Save: `SuccessfulSave_EmptiesBothHistories`, `SaveWhileTyping_LeavesNoStepBehind`), T-3-18 (shortcut routing: `UndoAndRedo_OnTheItemPage_RunThePageHistory`, `UndoAndRedo_OnSessionPages_RunTheSessionHistory`, `ShortcutBindings_OpenTheSameConfirmation`, session history stays unavailable on the ITEM PAGE) and T-3-19 (native undo reaching across a focus change, a page Undo or a Save: `NativeUndo_IsEmptyAfterLeaving_AfterPageUndo_AndAfterSave`) are mitigated and tested. T-3-SC: no package added.

## User Setup Required

None - no external service configuration required.

## Human check (end of phase)

Debug build: open an ITEM, type in the Title and press Ctrl+Z: only the typing in the field is undone; press Tab to leave the field and Ctrl+Z: the whole Title edit is undone at once; Ctrl+Y redoes it; Save: Undo and Redo are disabled, and back on the BACKLOG Undo is disabled too.

## Next Phase Readiness

Plans 03-07 and 03-08 push their property steps with `FlushTextEdit()` then `PushStep("Set priority 'High'", before, after)` (the `Draft` setter is already the way edits happen, `Restore` handles undo and redo). Plan 03-05's close flow can call `FlushTextEdit()` (private, same class) and read `IsTextFieldFocused`. No blockers.

## Self-Check: PASSED

- Created files exist: `ItemPageViewModel.History.cs`, `ItemPageHistoryTests.cs`, `ItemPageViewTests.cs`.
- Commits `dc569ec`, `bad07c3`, `3ca2177`, `35ae5b8`, `302d61f` are ancestors of HEAD (`git rev-list --count 40d43d7..HEAD` = 5 before this SUMMARY).
- All acceptance greps returned the planned counts (Task 1: 2, 2, 0, 1; Task 2: 1 and 9, 1, 7; Task 3: 0 and 2, 0 and 3, 0 and 0, 0 and 4, 2); `scripts/verify.ps1` printed `VERIFY PASSED` (593 passed, 0 failed, 2 pre-existing skips).

---
*Phase: 03-item-page-core*
*Completed: 2026-11-17*
