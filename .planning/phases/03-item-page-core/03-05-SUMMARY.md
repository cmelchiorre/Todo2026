---
phase: 03-item-page-core
plan: 05
subsystem: ui
tags: [wpf, mvvm, close-flow, unsaved-changes, window-closing, tdd]

requires:
  - phase: 03-item-page-core
    provides: ItemPageViewModel with Draft, HasChanges, TrySave and the Close partial (plan 03-03); UnsavedChangesDialogViewModel and its view (plan 03-04)
provides:
  - Async CloseCommand and ConfirmLeaveAsync on ItemPageViewModel (the Save / Discard / Cancel flow of Close ITEM PAGE)
  - MainWindow.Closing intercept while the ITEM PAGE has unsaved changes (D-08)
  - BacklogFixture.UnsavedChangesDialog and AnswerUnsavedChanges; MainWindowHost overload exposing the services and discarding a dirty page at the end of a test
affects: [03-06 page history, 03-09 smoke and end-of-phase check]

actuals:
  tokens: 9500
  tasks: 3
  commits: 5

tech-stack:
  added: []
  patterns:
    - "Await the dialog first, then a synchronous TrySave: no store transaction spans an await"
    - "Window Closing cancelled, async confirm, then re-close from the dispatcher behind a _closeConfirmed flag"
    - "Test host closes a dirty window by answering Discard, and never closes an already closed window"

key-files:
  created:
    - tests/Todo2026.Tests/ItemPageCloseTests.cs
    - tests/Todo2026.Tests/ItemPageFlowTests.cs
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs
    - src/Todo2026.App/Views/MainWindow.xaml.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/Support/MainWindowHost.cs

key-decisions:
  - "The one-dialog rule lives in ConfirmLeaveAsync (return false while an UnsavedChangesDialogViewModel is open), not in the command: AsyncRelayCommand.Execute did NOT block a second run in this toolkit version"
  - "ConfirmLeaveAsync cancels any other open dialog before asking, for every caller (Esc, the x button, the window)"
  - "MainWindowHost.Run gained an Action<MainWindow, IServiceProvider> overload so flow tests read the store (ItemRepository) instead of inferring from the card"

requirements-completed: [ITEM-20, ITEM-19]

coverage:
  - id: D1
    description: "Esc or the x button with unsaved changes asks Save / Discard / Cancel; Discard returns to the BACKLOG with the persisted Title and nothing written"
    requirement: "ITEM-20"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs#Discard_ClosesAndWritesNothing"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageFlowTests.cs#EscWithChanges_AsksFirst_DiscardReturnsToTheBacklogWithThePersistedTitle"
        status: pass
    human_judgment: false
  - id: D2
    description: "Save in the dialog saves then closes; Cancel and the dialog's Esc keep the page and the draft; no choice reorders the BACKLOG"
    requirement: "ITEM-20"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs#Save_SavesThenCloses and #Cancel_StaysWithTheDraft and #NoChoiceChangesTheOrdering"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageFlowTests.cs#CloseButtonWithChanges_SaveChoice_ReturnsWithTheUpdatedCard and #EscWithChanges_CancelKeepsThePageAndTheDraft"
        status: pass
    human_judgment: false
  - id: D3
    description: "Blank Title: Save disabled with the Title-required sentence, Discard and Cancel work; a failed Save from the dialog keeps the page and the draft with one notice"
    requirement: "ITEM-19"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs#BlankTitle_DialogHasSaveDisabled_DiscardAndCancelWork and #FailedSaveFromTheDialog_StaysOpen_KeepsTheDraft_AndShowsOneNotice"
        status: pass
    human_judgment: false
  - id: D4
    description: "No unsaved changes (including edits typed back) closes at once with no dialog; a second close request opens no second dialog"
    requirement: "ITEM-20"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs#NoChanges_ClosesAtOnce_WithoutADialog and #EditsTypedBackToThePersistedValues_CloseAtOnce and #CloseAgainWhileTheDialogIsOpen_OpensNoSecondDialog"
        status: pass
    human_judgment: false
  - id: D5
    description: "Closing the application window with unsaved changes is cancelled and asks first (Save or Discard closes, Cancel keeps the window); another open dialog is cancelled first; a clean page closes at once"
    requirement: "ITEM-20"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs#ConfirmLeave_WithAnotherDialogOpen_CancelsItFirst and #ConfirmLeave_WhileTheUnsavedDialogIsOpen_ReturnsFalseAtOnce"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageFlowTests.cs#ClosingTheWindowWithChanges_* and #ClosingTheWindowWithoutChanges_ClosesAtOnce"
        status: pass
    human_judgment: false
  - id: D6
    description: "A real title-bar close or Alt+F4 on a dirty ITEM PAGE in the running app (window.Close in-process stands in for it), and a Windows logoff or shutdown"
    verification: []
    human_judgment: true
    rationale: "The title-bar click, Alt+F4 and session end go through the OS message loop, not window.Close(); carried to the Task 3 human-check and the plan 03-09 smoke"

plan_head_before: 40d43d7e71b4ad432c19581c44119253a08b8f09
plan_head_after: 531f6ccd9a5e20fa58dc3e19f998f09c8f627894
commits: 5

duration: 22min
completed: 2026-11-17
status: complete
---

# Phase 3 Plan 05: Close ITEM PAGE flow Summary

**Esc, the "×" button and the application window now ask Save / Discard / Cancel before leaving an ITEM PAGE with unsaved changes; Discard and Cancel write nothing, a failed Save keeps the draft, and a clean page still closes at once.**

## Performance

- **Duration:** about 22 min
- **Started:** 2026-11-17T14:38:22Z
- **Completed:** 2026-11-17T15:00Z
- **Tasks:** 3 (1 tracer, 2 TDD)
- **Files modified:** 6 (2 created, 4 modified; no `.specs/`, STATE.md or ROADMAP.md change)

## Accomplishments

- `CloseCommand` is the async *Close ITEM PAGE* flow: `ConfirmLeaveAsync()` returns true at once when `!HasChanges`, otherwise awaits `UnsavedChangesDialogViewModel(Draft.IsTitleValid)` before any write and returns true for Discard, the result of `TrySave()` for Save and false for Cancel and every dismissal. `PageNavigator.CloseItem` stays the unconditional close called after the decision (D-15).
- One dialog at a time: a close request while the unsaved-changes dialog is open returns false at once; any other open dialog is cancelled first (its Cancel changes nothing), then the question is asked.
- D-08: `MainWindow.Closing` is cancelled while `ActivePage` is an `ItemPageViewModel` with `HasChanges`; `ConfirmThenCloseAsync` awaits `ConfirmLeaveAsync` and, on true, sets `_closeConfirmed` and closes again through `Dispatcher.BeginInvoke(Normal, Close)` (never from inside Closing). A clean page or the BACKLOG closes at once, so the smoke's `CloseMainWindow` is unaffected.
- Test support: `BacklogFixture.UnsavedChangesDialog` / `AnswerUnsavedChanges(choice)`; `MainWindowHost.Run` overload with the service provider; its `finally` closes the window only if still open and answers Discard if a dirty page raised the dialog, so no test leaks a window.

## Task Commits

1. **Task 1 (tracer): Esc with unsaved changes asks first, Discard returns to the BACKLOG** - `7b903b0` (feat)
2. **Task 2: Save / Cancel / blank Title / failed Save / no changes / one dialog** - RED `85813ed` (test), GREEN `54d9e77` (feat)
3. **Task 3: window close with unsaved changes (D-08)** - RED `d2d0230` (test), GREEN `531f6cc` (feat)

**Plan metadata:** the `docs(03-05)` commit that adds this SUMMARY (not counted in `commits`).

## TDD Evidence

**Task 1 (tracer):** tests and implementation together; the tracer feedback gate (re-run of the tracer filter, 48/48, then full `scripts/verify.ps1`, 573 passed, 2 skipped, `VERIFY PASSED`) passed before expansion: tracer verified end to end.

**Task 2 RED** (`85813ed`, filter `ItemPageCloseTests|ItemPageFlowTests`): the run aborted, the test host crashed with `System.InvalidOperationException: A dialog is already open.` thrown from `DialogHost.ShowAsync` inside `ConfirmLeaveAsync` (rethrown by `AsyncRelayCommand.AwaitAndThrowIfFailed` on the thread pool). Cause: `CloseAgainWhileTheDialogIsOpen_OpensNoSecondDialog` executed `CloseCommand` a second time; in this CommunityToolkit.Mvvm version `Execute` did not refuse the second run, contrary to the plan's assumption. Run again without that test: 11/11 pass (the tracer already covered Save, Cancel, blank Title, failed Save, no changes, typed-back edits and ordering, as the plan predicted). `semanticAssessment`: the target test executed and failed on the planned behaviour (a second dialog was attempted); the other nine target tests passed on the tracer implementation, which is expected and is stated here rather than disguised. `gsd check tdd-red-evidence` not run: `workflow.tdd_mode` is off and the localised MSTest console report is not a supported format; the assessment is manual.
**Task 2 GREEN** (`54d9e77`): `ConfirmLeaveAsync` returns false while an `UnsavedChangesDialogViewModel` is open. Filter 12/12, then `verify.ps1` 583 passed, 2 skipped, `VERIFY PASSED`.

**Task 3 RED** (`d2d0230`, same filter): 4 failed, 14 passed. `ConfirmLeave_WithAnotherDialogOpen_CancelsItFirst` failed on `Assert.IsTrue(capture.IsCompleted)` ("the open dialog was cancelled first"); `ClosingTheWindowWithChanges_AsksFirst_CancelKeepsItOpen`, `_DiscardClosesIt_AndWritesNothing` and `_SaveSavesThenCloses` failed on `Assert.IsTrue(IsOpen(window))` (the window closed at once without asking). `ConfirmLeave_WhileTheUnsavedDialogIsOpen_ReturnsFalseAtOnce` and `ClosingTheWindowWithoutChanges_ClosesAtOnce` passed (already true after Task 2 / current behaviour, expected). `semanticAssessment`: the failures are the planned assertions, not setup or compile faults.
**Task 3 GREEN** (`531f6cc`): filter `ItemPageCloseTests|ItemPageFlowTests|KeyboardFlowTests|CreateItemFlowTests|UndoRedoFlowTests` 38/38, then `verify.ps1` 589 passed, 2 skipped, `VERIFY PASSED`.

## Files Created/Modified

- `src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs` - async `CloseCommand`, `ConfirmLeaveAsync`
- `src/Todo2026.App/Views/MainWindow.xaml.cs` - `Closing` intercept, `_closeConfirmed`, `ConfirmThenCloseAsync`
- `tests/Todo2026.Tests/Support/BacklogFixture.cs` - `UnsavedChangesDialog`, `AnswerUnsavedChanges`
- `tests/Todo2026.Tests/Support/MainWindowHost.cs` - service-provider overload, dirty-window discard
- `tests/Todo2026.Tests/ItemPageCloseTests.cs` (11 Unit tests), `tests/Todo2026.Tests/ItemPageFlowTests.cs` (7 Wpf tests)

## Decisions Made

- The second-close guard sits in `ConfirmLeaveAsync` (see key-decisions); the plan expected the `AsyncRelayCommand` to do it, the RED run showed it does not.
- Window-close tests drive `window.Close()`, the same path as the title bar, Alt+F4 and `CloseMainWindow` as far as WPF is concerned; the OS-level gestures are in the human check.

## Decisions needing spec write-back

No spec file was edited. The orchestrator writes this back after the USER confirms.

**D-08 (application close with unsaved changes; gap G8)** - `system-use-cases.md` (v1.54 -> 1.55) *Close ITEM PAGE*, Additional Information, a new bullet after the one on the hidden menu:

```diff
 * While the ITEM PAGE is open, the DASHBOARD navigation menu is hidden: this UC is the only way out of the ITEM PAGE (see *Open ITEM for Editing*, *Open ITEM for Viewing*).
+* Closing the application window while the ITEM PAGE has unsaved changes runs the same check and dialog (alternate flow 2b): Save or Discard then closes the application, Cancel (or a failed save) keeps it open with the draft. A dialog already open is cancelled first; while the unsaved-changes dialog is open, a further close request changes nothing. With no unsaved changes the application closes at once.
```

D-05 is carried by plan 03-04's diff; D-15 is an implementation decision (no spec change).

**Probe assumption (flagged, ITEM-20 concurrency):** a Windows logoff or shutdown reaches the app only through the window's Closing event like any close; whether Windows waits for the dialog during session end is not tested and no session-end handling was added.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A second CloseCommand execution ran while the dialog was open**
- **Found during:** Task 2 RED
- **Issue:** the plan relied on `AsyncRelayCommand` refusing a concurrent run; `Execute` started a second `ConfirmLeaveAsync`, whose `ShowAsync` threw "A dialog is already open" and crashed the host through the unobserved rethrow.
- **Fix:** guard inside `ConfirmLeaveAsync` (plan step 2 already named this guard as the second line of defence); Task 3 additionally cancels other dialogs first, so `ShowAsync` can no longer throw from this flow.
- **Files modified:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs`
- **Committed in:** `54d9e77`

**2. [Rule 3 - Blocking] MainWindowHost needed a service-provider overload and an "already closed" guard**
- **Found during:** Task 1 (store assertions) and Task 3 (a test that closes the window itself would make the `finally` call `Close` on a closed window, which throws)
- **Fix:** `Run(Action<MainWindow, IServiceProvider>)` plus `CloseWindow` as planned in step 4. `MainWindowHost.cs` was already in `files_modified`.
- **Committed in:** `7b903b0`, `d2d0230`

---

**Total deviations:** 2 auto-fixed (1 bug, 1 blocking). **Impact on plan:** none on scope; all inside the declared files.

## Issues Encountered

- `BacklogCardViewTests.HoverShadow_IsHiddenUntilTheCardIsHovered_AndFadesInOverTheFastDuration` failed twice in full `verify.ps1` runs of Task 1 while a sibling executor was using the desktop (pointer-state flake, unrelated to this plan); it passed alone (16/16 in its class) and in the next full run (573 passed). No test was changed.
- The machine locale is Italian: `dotnet test` prints `Superato!`, so the plan's `Passed!` text cannot match literally; `VERIFY PASSED` and the numeric summary were used.
- `.claude/settings.local.json` shows modified (line-ending artifact) and was never staged.

## Human check (end of phase)

Debug build: open an ITEM, change the Title, click the window's title-bar close: the "Unsaved changes" dialog appears and the window stays; Cancel keeps everything; close again and choose Discard: the app exits; relaunch: the old Title is on the card. Also Alt+F4 with a dialog (e.g. Reminder editor, plan 03-08) open: it is cancelled and the unsaved-changes dialog appears.

## Known Stubs

None. No `.planning/WINDOWS.md` entry needed.

## Threat Flags

None. T-3-13 and T-3-14 (silent loss on Esc, "×", window close) are mitigated and covered by `EscWithChanges_AsksFirst_...`, `CloseButtonWithChanges_...` and `ClosingTheWindowWithChanges_*`; T-3-15 (Discard or Cancel writing) by `Discard_ClosesAndWritesNothing`, `Cancel_StaysWithTheDraft`, `NoChoiceChangesTheOrdering`; T-3-16 (re-entrancy, window that cannot close) by the one-dialog guard, the dispatcher re-close, and the `MainWindowHost` discard. T-3-SC: no package added.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

Plan 03-06 (page history) and 03-09 (smoke) can rely on `ConfirmLeaveAsync` and the window guard. Any later test that ends with a dirty ITEM PAGE inside `MainWindowHost.Run` is closed through Discard automatically. No blockers.

## Self-Check: PASSED

- Created files exist: `ItemPageCloseTests.cs`, `ItemPageFlowTests.cs`.
- Commits `7b903b0`, `85813ed`, `54d9e77`, `d2d0230`, `531f6cc` are ancestors of HEAD (`git rev-list --count` from the plan base: 5).
- Acceptance greps returned the planned counts (Closing 4, ConfirmLeaveAsync 1 in MainWindow; UnsavedChangesDialogViewModel 1 in MainWindowHost; 2 and 4 and 8 test-name matches); `scripts/verify.ps1` printed `VERIFY PASSED` (589 passed, 2 pre-existing skips).

---
*Phase: 03-item-page-core*
*Completed: 2026-11-17*
