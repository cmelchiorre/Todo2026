---
phase: 02-backlog-core
plan: 13
subsystem: history
tags: [undo, redo, confirmation, cross-page, wpf, core]
requires: [02-12]
provides:
  - BacklogService.Record stamps OriginPage = SessionPage.Backlog on every BACKLOG step
  - SessionHistoryCommands.ActivePage (observable SessionPage?) fed to HistoryConfirmation.IsRequired
  - cross-page sentence in the confirmation message (BACKLOG / ARCHIVE / SETTINGS)
  - DashboardViewModel sets the active page from the active view (none on the ITEM PAGE)
  - Execute-time guards and the named-step (ReferenceEquals) check in ExecuteUndoAsync / ExecuteRedoAsync
affects: [02-14, phase-04-tags, phase-06-reopen]
tech-stack:
  added: []
  patterns: [re-check CanExecute conditions inside an async command because Execute bypasses CanExecute, run a confirmed step only if it is still the next one]
key-files:
  created: []
  modified:
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - src/Todo2026.App/Services/SessionHistoryCommands.cs
    - src/Todo2026.App/ViewModels/DashboardViewModel.cs
    - tests/Todo2026.Tests/BacklogServiceTests.cs
    - tests/Todo2026.Tests/DashboardViewModelTests.cs
    - tests/Todo2026.Tests/SessionHistoryCommandsTests.cs
    - tests/Todo2026.Tests/UndoRedoFlowTests.cs
key-decisions:
  - 'Cross-page message: {Verb} "{step}"? This change was made on the {BACKLOG|ARCHIVE|SETTINGS} page. [removal sentence of 02-12]'
  - 'A confirmed Undo or Redo runs only if the named step is still the next one (ReferenceEquals); Undo/Redo do nothing on the ITEM PAGE or behind another dialog even when executed directly'
requirements-completed: [APP-05, APP-06, APP-07]
duration: about 35 min (start time not recorded)
completed: 2026-11-15
status: complete
commits: 2
plan_head_before: f7afa3261b09650951ac3eac11a5485cee88b8a1
plan_head_after: ffeddbf44ce8dd2e141754503b8bfd902195c355
actuals:
  tokens: 10000
  tasks: 2
  commits: 2
---

# Phase 2 Plan 13: Cross-page Undo/Redo confirmation and a safe confirm path Summary

Undo and Redo of a step made on another page now ask first and name that page ("... This change was made on the BACKLOG page."), the session history stays shared across BACKLOG, ARCHIVE and SETTINGS, a confirmed step runs only if it is still the one the dialog named, and nothing runs on the ITEM PAGE or behind another dialog even when the command is executed directly.

## What was built

- **Core:** `BacklogService.Record` sets `OriginPage = SessionPage.Backlog` on every step it pushes (Create, ToggleStatus, Archive, ApplyDefaultOrder, MoveItem); `Create` keeps its `UndoRemoves`.
- **App:** `SessionHistoryCommands.ActivePage` is passed to `HistoryConfirmation.IsRequired` in both paths; the private message builder inserts the page sentence when origin and active page are both known and differ, then the 02-12 removal sentence; `ExecuteUndoAsync` / `ExecuteRedoAsync` return at once when `IsAvailable` is false or a dialog is open, and after a confirmed answer run the step only if `_history.NextUndo` / `NextRedo` is still the same instance (`ReferenceEquals`); failure notices are unchanged. `DashboardViewModel.OnActivePageChanged` sets `SessionHistory.ActivePage` (Backlog, Archive, Settings, null for the ITEM PAGE) and never touches the history.
- **Tests:** `EveryBacklogStep_RecordsTheBacklogPage`; `UndoOfAStepMadeOnAnotherPage_AsksFirst_NamingThatPage`, `UndoOnTheSamePage_DoesNotAsk`, `RedoOfAStepMadeOnAnotherPage_AsksFirst`, `UndoOfACreateMadeOnAnotherPage_NamesThePageAndTheItem`; `SessionHistoryActivePage_FollowsTheActiveView` (real BACKLOG/ARCHIVE/SETTINGS page view models, ITEM PAGE, history never cleared); Wpf `UndoOnSettingsOfABacklogArchive_AsksAndNamesTheBacklogPage`; Task 2: `HistoryChangedWhileTheDialogWasOpen_ConfirmChangesNothing`, `HistoryEmptiedWhileTheDialogWasOpen_ConfirmChangesNothing`, `RedoChangedWhileTheDialogWasOpen_ConfirmChangesNothing`, `OnTheItemPage_UndoAndRedoCannotExecute_AndOpenNoDialog`, `UndoBehindAnOpenDialog_DoesNothing`.

The step-verb conflict ("Toggle status" vs "Schedule/Unschedule") was resolved by the USER before this run (system-use-cases 1.53 lists Schedule and Unschedule); the code keeps "Schedule 'T'" / "Unschedule 'T'". Nothing to change or record.

## Tasks and commits

| Task | Commit | Notes |
| ---- | ------ | ----- |
| 1 Tracer: an Undo on SETTINGS of a BACKLOG Archive asks first and names the BACKLOG page | a0e3440 | RED then GREEN, then `verify.ps1` VERIFY PASSED (438 passed, 2 skipped) |
| 2 Only the confirmed step runs; nothing on the ITEM PAGE or behind another dialog | ffeddbf | RED then GREEN, then `verify.ps1` VERIFY PASSED (443 passed, 2 skipped) |

Tracer gate: the tracer `<verify>` carries no human check, so its filter run and `verify.ps1` were run end to end (green) before expanding to Task 2.

## TDD record

**Task 1 RED.** To make the tests compile (they use `SessionHistoryCommands.ActivePage`), the bare observable property `ActivePage` was added first with no behavior; so the RED is on assertions, not on a build failure. Filter `SessionHistoryCommandsTests|BacklogServiceTests|DashboardViewModelTests|UndoRedoFlowTests`: 6 failed, 103 passed of 109, all failing on the planned assertion:
- `EveryBacklogStep_RecordsTheBacklogPage` (OriginPage was null),
- `SessionHistoryActivePage_FollowsTheActiveView` (expected Backlog, actual null),
- `UndoOfAStepMadeOnAnotherPage_AsksFirst_NamingThatPage` and `RedoOfAStepMadeOnAnotherPage_AsksFirst` (no dialog),
- `UndoOfACreateMadeOnAnotherPage_NamesThePageAndTheItem` (message lacked the page sentence),
- `UndoOnSettingsOfABacklogArchive_AsksAndNamesTheBacklogPage` (no ConfirmDialog.Heading in the visual tree).
`UndoOnTheSamePage_DoesNotAsk` passed already, as a guard: with no origin comparison nothing ever asks for a Backlog step. **GREEN:** the Task 1 filter (adding ArchiveDeleteFlowTests and DefaultOrderFlowTests): 115 of 115; `verify.ps1` VERIFY PASSED. No existing test needed a confirm step added: the fixture's session history has no active page, and the real window starts on the BACKLOG, so no existing test hit a cross-page dialog. Adapted tests: none.

**Task 2 RED.** Filter `SessionHistoryCommandsTests|DashboardViewModelTests|ActionKeyBindingsTests`: 4 failed, 55 passed of 59:
- `HistoryChangedWhileTheDialogWasOpen_ConfirmChangesNothing` (the toggle behind the dialog was undone: Status Scheduled became Open),
- `RedoChangedWhileTheDialogWasOpen_ConfirmChangesNothing` (step B was redone although the dialog named A: `redoneB` 1),
- `OnTheItemPage_UndoAndRedoCannotExecute_AndOpenNoDialog` (the direct `Execute` opened the confirmation on the ITEM PAGE),
- `UndoBehindAnOpenDialog_DoesNothing` (the Undo ran behind the capture dialog).
`HistoryEmptiedWhileTheDialogWasOpen_ConfirmChangesNothing` already passed, as the plan predicted (`ChangeHistory.Undo` returns false on an empty stack); it stays as the guard of probe row 7 (APP-07 edge). **GREEN:** 59 of 59, then `verify.ps1` VERIFY PASSED (443 passed, 2 skipped, 0 failed).

## Deviations from Plan

**1. [Rule 1 - Test design] Two of my own first test drafts proved nothing and were fixed before the GREEN commit**
- **Found during:** Task 2 RED run.
- **Issue:** `UndoBehindAnOpenDialog_DoesNothing` first executed Undo and Redo back to back; at HEAD the Undo ran and the Redo redid it, so the test passed vacuously. `OnTheItemPage_...` first executed Redo straight after an Undo had opened a dialog, which crashed the test host with "A dialog is already open".
- **Fix:** the Undo and the Redo are asserted one after the other (the Redo behind the dialog uses its own undone step), and the ITEM PAGE test asserts that no dialog is open after each command. File: `tests/Todo2026.Tests/SessionHistoryCommandsTests.cs`. Included in the Task 2 commit; the RED run above is the one made after the fix.

**2. [Rule 3 - Blocking] Scaffold property in the RED step of Task 1**
- The tests could not compile without `SessionHistoryCommands.ActivePage`, so the property was added before the RED run (no behavior attached) so that the RED reflects the assertions, as described above. Not a scope change: the property is part of the planned production change.

**Total deviations:** 2 (test setup and a scaffold). No file outside the plan's `files_modified` list was touched; `ActionRegistry.cs` and `.specs/` are unchanged.

## Decisions needing spec update

Not applied: `.specs/` was not edited. Intended diffs for the USER's confirmation:

1. **Cross-page confirmation text** (addition to the example list proposed by plan 02-12 under `ui-ux-specs.md` §2.1 Confirmation): the message is `{Verb} "{step description}"?`, then ` This change was made on the {PAGE} page.` when the step's origin page and the active page are both known and differ, then the removal sentence of 02-12 when the step removes an entity. PAGE is BACKLOG, ARCHIVE or SETTINGS. Examples: `Undo "Archive 'Pay rent'"? This change was made on the BACKLOG page.` and `Undo "Create 'Pay rent'"? This change was made on the BACKLOG page. The ITEM 'Pay rent' will be removed. Redo can bring it back until your next change.` (Redo: heading "Redo?", button "Redo".)
2. **Named step and direct triggers** (proposed sentence for *Undo Last Change* 1b and *Redo Last Undone Change* 1b): "A confirmed Undo (Redo) runs only if the step named in the confirmation is still the next one; if the history changed or was emptied while the confirmation was open, confirming changes nothing and shows no message. Undo and Redo do nothing, and open no confirmation, while the ITEM PAGE is the active view or another dialog is open, however they are triggered."
3. The step-verb conflict is resolved (system-use-cases 1.53: Schedule and Unschedule); nothing to record.

## Carried forward

The Phase 4 TAG steps must set `OriginPage` = `SessionPage.Settings` (the page they are made on) as well as `UndoRemoves` / `RedoRemoves`; the cross-page rule then covers them with no further change. Settings and Archive pages need nothing: the history is shared and the DASHBOARD already feeds the active page.

## Human checks (end of phase)

Not performed here (the verifier collects them; plan 02-14 re-runs them on the published build): in a Debug build archive an ITEM, press Ctrl+3 then Ctrl+Z: the "Undo?" dialog says the change was made on the BACKLOG page; Confirm, then Ctrl+1: the ITEM is back on the BACKLOG. Open an ITEM: Ctrl+Z does nothing and no dialog appears.

## Known Stubs

None.

## Threat Flags

None. T-2-33 mitigated (`HistoryChangedWhileTheDialogWasOpen_ConfirmChangesNothing`, `HistoryEmptiedWhileTheDialogWasOpen_ConfirmChangesNothing`, `RedoChangedWhileTheDialogWasOpen_ConfirmChangesNothing`); T-2-35 mitigated (`OnTheItemPage_UndoAndRedoCannotExecute_AndOpenNoDialog`, `UndoBehindAnOpenDialog_DoesNothing`); T-2-SC: no package added.

## Verification

- `scripts/verify.ps1` in the worktree: `VERIFY PASSED` (443 passed, 2 skipped, 0 failed), `ActionRegistry.cs` unchanged.
- Both task filters green; acceptance greps: `SessionPage.Backlog` in BacklogService 1, `ActivePage` in SessionHistoryCommands 4, `SessionHistory.ActivePage` in DashboardViewModel 1, "This change was made on the" 1, `ReferenceEquals` 2, new test names 3 + 1 + 5 as required.
- No keyboard-test flake occurred.

## Self-Check: PASSED

Modified files exist; commits a0e3440 and ffeddbf are on the branch.
