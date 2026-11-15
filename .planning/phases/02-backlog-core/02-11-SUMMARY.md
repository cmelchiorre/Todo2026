---
phase: 02-backlog-core
plan: 11
subsystem: ui
tags: [wpf, drag-reorder, thumb, mouse-capture, dialog-overlay, gap-closure]

requires:
  - phase: 02-backlog-core
    provides: "02-07 CardReorderController, 02-08 DialogOverlay focus rules and WpfTestHost.DoIdle, 02-10 BacklogPageViewModel TryRefresh"
provides:
  - "CardReorderController ends a drag at once, without moving, when the card list changes (Undo, Redo, refresh)"
  - "A dropped card is placed from its current index, found from its id at drop time, never from the start of the drag"
  - "DialogOverlay releases a mouse capture held behind it when a dialog opens (the grip Thumb then cancels its own drag)"
  - "BacklogPageViewModel.MoveItem writes nothing while a dialog is open (safety net)"
  - "Exception-safe drag start, feedback and timer: every failure ends the drag through the single EndDrag cleanup"
affects: [02-12, 02-13, 02-14]

actuals:
  tokens: 15000
  tasks: 3
  commits: 6
plan_head_before: 569ccf8e70cf664f7ba7710345f107b75298b8df
plan_head_after: ec7b493727a2d44591ec983265801532813ba800

tech-stack:
  added: []
  patterns:
    - "Drag object is assigned before any global state is applied; each piece is recorded on it as applied, so one cleanup undoes exactly what is in place"
    - "A modal dialog ends any mouse gesture running behind it by releasing a foreign mouse capture"

key-files:
  created: []
  modified:
    - src/Todo2026.App/Views/Reorder/CardReorderController.cs
    - src/Todo2026.App/Views/DialogOverlay.xaml.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - tests/Todo2026.Tests/CardReorderControllerTests.cs
    - tests/Todo2026.Tests/DialogOverlayTests.cs

key-decisions:
  - "A list change cancels the drag (controller), the drop reads the source index from the card id, and a dialog opening ends a captured drag through a general modal rule in DialogOverlay; the controller adds no lost-capture handler of its own"
  - "MoveItem returns without a notice and without a refresh while a dialog is open; it is a safety net, not the Undo/Redo confirmation mechanism of 02-12/02-13"

requirements-completed: [BKLG-10, STORE-05]

duration: 25min
completed: 2026-11-15
status: complete
---

# Phase 2 Plan 11: Drag safety against list changes, dialogs and feedback failures Summary

**Manual card dragging now ends cleanly, without moving anything, when the list changes under it (Undo, Redo, refresh) or a dialog opens, drops are placed from the card's current index, and a failure while starting, drawing or ticking a drag leaves no cursor override, dimmed card, adorner, key hook or running timer behind (review WR-03, WR-04).**

## Performance

- **Duration:** about 25 min
- **Tasks:** 3 (1 tracer, 2 auto), all TDD
- **Files modified:** 5 (3 source, 2 test)
- **Commits:** 6 task commits (test then fix per task), plus the SUMMARY commit

## Accomplishments

- WR-03, list change: `CardReorderController` subscribes to the `ItemCollection`'s `CollectionChanged` for the length of a drag; any change calls the new single `CancelActiveDrag()` (also used by Esc). A refresh that changes nothing raises no `CollectionChanged` and keeps the drag. The unsubscription is in `EndDrag`, which runs before `_onMove`, so the controller's own move never cancels itself.
- WR-03, stale index: the start index is gone (`Drag.SourceIndex` removed). `OnDragCompleted`, `TargetIndex` and `UpdateFeedback` read the card's current index from `drag.CardId` among the listed cards; a card that is no longer listed produces no move.
- WR-03, dialogs: opening a dialog calls `Mouse.Capture(null)` when the captured element is not inside the overlay, so a grip Thumb whose capture is taken cancels its own drag (handled by the controller as a cancel). `MoveItem` returns at once while `_dialogs.IsOpen`, so a drop that completes behind a dialog writes nothing, adds no step and shows no notice.
- WR-04: `OnDragStarted` creates the `Drag` and assigns `_drag` BEFORE applying state; `ApplyDragState` applies cursor, list subscription, container opacity, adorner, window key hook and timer one by one, each recorded on the drag (a `CursorOverridden` flag was added so a failure before the cursor is set does not touch the cursor). The first `UpdateFeedback`, every `DragDelta` and every timer tick run inside a `try`/`catch` that calls `CancelActiveDrag()` and rethrows; `EndDrag` stops the timer, so a failing tick surfaces once.

## RED/GREEN record (TDD)

Tests are run with `dotnet test ... --filter ...` on the Debug build; the runner prints in Italian, the quoted assertion messages are the test's own.

**Task 1 (RED at HEAD `569ccf8`, commit `ef69562`):** `CardReorderControllerTests`: 11 passed, 2 failed.
- `UndoDuringADrag_EndsTheDragWithoutMoving` failed on `Assert.IsFalse(rig.Controller.IsDragging)` ("the drag has ended", actual true).
- `ListChangeDuringADrag_EndsTheDragWithoutMoving` failed on the same assertion.
- `AnUnchangedRefreshDuringADrag_KeepsTheDrag` passed at HEAD (it guards against over-cancelling and is expected green before and after).
- Semantic assessment: both failures are on the planned behavior (the drag was still active after the list changed), not on setup or compile errors.
- GREEN (commit `1677a20`): `CardReorderControllerTests|InsertionSlotTests|BacklogCardViewTests`: 65 passed, 0 failed, 0 skipped.

**Task 2 (RED, commit `bc0210a`):**
- `DropWhileADialogIsOpen_MovesNothing` failed on `Assert.AreEqual(before, fixture.StoreSnapshot())` ("nothing was written behind the dialog"): the stored ordering became two, three, one.
- `OpeningADialog_ReleasesAMouseCaptureHeldBehindIt` failed on `Assert.IsNull(Mouse.Captured)` ("the dialog released the capture held behind it", actual: `Button: Holder`). Its two precondition assertions (`CaptureMouse()` returned true, `Mouse.Captured` is the holder) PASSED, so the capture can be taken in this test host and the test proves the release, as the acceptance criteria require.
- GREEN (commit `f4c8683`): `CardReorderControllerTests|DialogOverlayTests|BacklogPageViewModelTests`: 70 passed, 0 failed, 0 skipped (the new capture test is among the passed ones).

**Task 3 (RED, commit `d58e496`):** `CardReorderControllerTests`: 14 passed, 3 failed.
- `FailureWhileStartingADrag_LeavesNothingBehind` failed on the container opacity (`container 0 is not dimmed`, expected 1, actual 0.4): the dimmed card stays at HEAD.
- `FailureInTheFirstFeedback_EndsTheDrag` failed on `Assert.IsFalse(IsDragging)` (actual true).
- `FailureInATimerTick_EndsTheDragOnce` failed on `Assert.IsFalse(IsDragging)` (actual true) after the first tick exception surfaced from the dispatcher loop. At HEAD the "only once" pump (`PumpUntilFailure(200)`) happened to find no second exception before that assertion, so the "once" half of this test is guarded by the GREEN run (a single surfaced exception and a ended drag), not proven red.
- GREEN (commit `ec7b493`): `CardReorderControllerTests`: 17 passed, 0 failed. `scripts/verify.ps1`: 0 warnings, 0 errors, 414 passed, 0 failed, 2 ignored (the pre-existing `Theme_LoadsAndInterResolves` and `IconStroke_FollowsInheritedForeground`, not touched by this plan), final line `VERIFY PASSED`.

## Task Commits

1. **Task 1: Tracer - list change during a drag ends it without moving** - `ef69562` (test), `1677a20` (fix)
2. **Task 2: A dialog opening ends a captured drag; nothing written behind a dialog** - `bc0210a` (test), `f4c8683` (fix)
3. **Task 3: Exception-safe drag start, feedback and timer** - `d58e496` (test), `ec7b493` (fix)

Tracer gate: the Task 1 verify (`CardReorderControllerTests|InsertionSlotTests|BacklogCardViewTests`) was re-run end to end after the fix before Task 2 started (65 passed); no expansion started on a broken foundation.

## Files Created/Modified

- `src/Todo2026.App/Views/Reorder/CardReorderController.cs` - `CancelActiveDrag`, list subscription on `Drag.Items`, id-based `IndexOfCard`, `ApplyDragState`, `UpdateFeedbackOrCancel`; `Drag.SourceIndex` removed; class comment updated
- `src/Todo2026.App/Views/DialogOverlay.xaml.cs` - releases a foreign mouse capture when a dialog opens (`Mouse.Capture(null)`), with a small `IsInsideThis`/`ParentOf` helper; the focus logic of 02-08 is untouched
- `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs` - `MoveItem` guard on `_dialogs.IsOpen`
- `tests/Todo2026.Tests/CardReorderControllerTests.cs` - 6 new tests, `AssertDragEnded`, `AssertNoTimerRuns`, `PumpUntilFailure`; `Rig` gets `Reads` and `FailFromRead`
- `tests/Todo2026.Tests/DialogOverlayTests.cs` - `OpeningADialog_ReleasesAMouseCaptureHeldBehindIt`

## Decisions Made

- Both halves of the review's "and/or" are implemented as the plan records: list change cancels in the controller, dialog opening cancels through the overlay's capture release, and `MoveItem` is only a safety net (02-13's `ReferenceEquals` check is the real guarantee for Undo/Redo confirmation).
- `DialogOverlay` treats a capture held by an element inside the overlay as its own and leaves it alone.
- `catch { CancelActiveDrag(); throw; }` is used (not a filtered catch) so every failure kind ends the drag and still reaches the global handler once.

## Deviations from Plan

**1. [Acceptance count] `CancelActiveDrag` appears 5 times, the plan's Task 3 criterion says at least 6**
- **Found during:** Task 3 acceptance check
- **Issue:** the criterion lists definition, Esc, list change, start, delta and tick as six uses. Delta and tick share one helper (`UpdateFeedbackOrCancel`) that holds the single `try`/`catch`, so the literal count is 5.
- **Fix:** none; the behavior is identical (both paths cancel through `CancelActiveDrag`) and both are covered by the failure tests. Duplicating the `try`/`catch` only to reach the count would add noise.
- **Files modified:** none beyond the plan
- **Commit:** `ec7b493`

No other deviations: no Rule 1-4 fixes were needed, no file outside `files_modified` was touched, nothing under `.specs/` was edited.

**Total deviations:** 1 (acceptance-count wording, no behavior impact).

## Decisions needing spec update

Per CLAUDE.md these are NOT applied; `.specs/` is untouched. Proposed diffs, to be confirmed by the user:

1. `.specs/system-use-cases.md`, *Order BACKLOG, Manual Ordering*, alternate flows (bump `version`):
   ```diff
   + - If the BACKLOG changes during the drag (Undo, Redo) or a dialog opens, the drag ends without moving the ITEM and no step is added.
   ```
2. `.specs/ui-ux-specs.md` §1.10 (bump `version`; v1.15 is the version the plan cites):
   ```diff
   + A dialog that opens ends any drag in progress.
   ```

## Human checks (end of phase)

Not performed (autonomous plan); for the verifier. The test host cannot produce a real mouse drag, and the Thumb's own reaction to a lost capture is the platform behavior the capture rule relies on (research Pattern 8). They belong to plan 02-14's `Reorder` smoke scenario and the UAT:

1. Drag a card with the mouse, press Esc while holding the button: the dimming, copy, insertion line and move cursor vanish, the card stays where it was, no history step.
2. Drag a card, then press Ctrl+N while holding the button: the dialog opens, the drag feedback disappears at once, and after releasing the button and closing the dialog the card is where it was.
3. Drag a card, then press Ctrl+Z (with something to undo): the drag ends without moving, the undone list is shown, and dropping later does not move a card.
4. Normal drop still moves the card as exactly one history step (Undo puts it back).

## Issues Encountered

None. No flaky keyboard test occurred in the final `verify.ps1` run.

## Known Stubs

None.

## Threat Flags

None. The only new surface is the capture release in `DialogOverlay`, which is covered by T-2-31 of the plan's threat model.

## Threat model status

- T-2-30 (stale-index tampering): mitigated, `UndoDuringADrag_*`, `ListChangeDuringADrag_*`, id-based source index.
- T-2-31 (write behind a dialog): mitigated, `OpeningADialog_ReleasesAMouseCaptureHeldBehindIt` and `DropWhileADialogIsOpen_MovesNothing`.
- T-2-32 (feedback failure DoS): mitigated, the three Task 3 tests.

## Next Phase Readiness

Plans 02-12 and 02-13 can rely on the drag already ending when a dialog opens; 02-13 must not rely on the `MoveItem` guard. Plan 02-14's `Reorder` smoke scenario should cover the real mouse cases listed above. Requirement checkboxes (BKLG-10, STORE-05) were not touched here; the orchestrator owns shared tracking files after the merge.

## Self-Check: PASSED

- All 5 modified files exist; all 6 task commits (`ef69562`, `1677a20`, `bc0210a`, `f4c8683`, `d58e496`, `ec7b493`) are ancestors of HEAD.
- Acceptance greps: `CollectionChanged` 6 (>=2), `CancelActiveDrag` 5 (see deviation), `\.SourceIndex` 0, `Mouse.Capture(null)` 1, `_dialogs.IsOpen` 1, test-name greps 3 / 1 / 1 / 3.
- `scripts/verify.ps1` printed `VERIFY PASSED` in this worktree.
