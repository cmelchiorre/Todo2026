---
phase: 02-backlog-core
plan: 07
subsystem: ui
tags: [wpf, thumb, drag-reorder, adorner, dispatcher-timer, manual-ordering, snapshot-history, action-registry]

requires:
  - phase: 02-backlog-core
    provides: "02-01 BacklogService, BacklogRepository.GetOrderedBacklog and the non-virtualizing card list; 02-03 snapshot history (BacklogSnapshot, Restore, Record); 02-04 the card view and its double-click binding; 02-06 the toolbar row and the no-op pattern"
provides:
  - BacklogService.MoveItem(id, targetIndex), a range-checked snapshot step "Move 'Title'" that returns false and writes nothing when the ITEM is dropped at its own index
  - BacklogPageViewModel.MoveItemCommand with the MoveRequest(ItemId, TargetIndex) record and the calm notice "The ITEM could not be moved"
  - Card.Grip, a Thumb on each card's left edge (Style.Card.Grip, Icon.Grip, move cursor, not focusable, faint at rest, brightens on hover)
  - InsertionSlot, the pure drag maths (Compute, LineY, AutoScrollStep)
  - CardReorderController, one Thumb-event controller over the card list, with DragAdorner (ghost copy and accent line), edge auto-scroll, Esc cancel and a single cleanup path
  - Registry row Backlog.MoveItem (Surface Backlog, label "Grip handle (drag)", no shortcut)
affects: [02-08]

actuals:
  tokens: 18000
  tasks: 2
  commits: 3

tech-stack:
  added: []
  patterns:
    - "Drag by Thumb: DragStarted, DragDelta and DragCompleted bubble to the ItemsControl, where one controller handles them; no DragDrop.DoDragDrop"
    - "All geometry is a pure static class over plain numbers; the controller only reads layout and passes (itemId, targetIndex) up through a callback"
    - "A drag has exactly one exit, EndDrag, used by drop, cancel, Esc, lost capture, Detach and Unloaded"
    - "Controller tests raise the Thumb routed events themselves with a scripted pointer (Func<Point>) because a real mouse capture cannot be produced in the test host"

key-files:
  created:
    - src/Todo2026.App/Views/Reorder/InsertionSlot.cs
    - src/Todo2026.App/Views/Reorder/CardReorderController.cs
    - src/Todo2026.App/Views/Reorder/DragAdorner.cs
    - tests/Todo2026.Tests/InsertionSlotTests.cs
    - tests/Todo2026.Tests/CardReorderControllerTests.cs
  modified:
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.App/Views/BacklogCardView.xaml
    - src/Todo2026.App/Views/BacklogPageView.xaml
    - src/Todo2026.App/Views/BacklogPageView.xaml.cs
    - src/Todo2026.App/Resources/Styles/Card.xaml
    - src/Todo2026.App/Resources/Tokens/Tokens.xaml
    - src/Todo2026.App/Resources/Tokens/Icons.xaml
    - src/Todo2026.App/Resources/Icons.README.md
    - tests/Todo2026.Tests/BacklogServiceTests.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
    - tests/Todo2026.Tests/BacklogCardViewTests.cs
    - tests/Todo2026.Tests/ActionRegistryConformanceTests.cs

key-decisions:
  - "Drag technique: a Thumb grip with its own mouse capture plus an Adorner on the ScrollViewer, a 16 ms DispatcherTimer for auto-scroll and Window.PreviewKeyDown for Esc (P2-14); not DragDrop.DoDragDrop"
  - "MoveItem checks the range first (0 to N-1), then the ITEM, then the no-op, all inside the transaction and before any write; the history step is pushed only after the commit"
  - "The controller measures the card view inside each container, not the container, so the 16 DIP gap is not part of a card and the midpoints are the visual midpoints; the line gap is read from the layout instead of repeating the spacing token"
  - "Esc is consumed (Handled) only while a drag is active, and the Thumb is then told CancelDrag and ReleaseMouseCapture; the DragCompleted(cancelled) that follows finds no drag and is ignored"

patterns-established:
  - "Pure geometry in a static class, a view-layer controller that reads layout and reports plain values, and a service that owns the write"
  - "Card.Grip on the left edge of the card; the page view exposes its controller as BacklogPageView.Reorder so a test can swap in a scripted pointer"

requirements-completed: [BKLG-10]

coverage:
  - id: D1
    description: "Dragging a card by its grip to a new position stores the new order (the ITEMs between the old and new position shift by one), the order survives in the store, and each completed move is one session-history step 'Move Title' that Undo reverts and Redo re-applies"
    requirement: BKLG-10
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Move_Down_ShiftsTheItemsBetweenUp"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Move_Up_ShiftsTheItemsBetweenDown"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#UndoMove_RestoresTheOrdering"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Move_PushesAMoveStepNamedAfterTheTitle"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#MoveItemCommand_MovesTheExistingCard"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CardReorderControllerTests.cs#DraggingTheFirstCardBelowTheThirdMidpoint_MovesItThere_AsOneStep"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CardReorderControllerTests.cs#DraggingACardUp_MovesItAboveTheOthers_AndUndoPutsItBack"
        status: pass
    human_judgment: true
    rationale: "The tests raise the Thumb events with a scripted pointer; a real mouse drag with OS capture is not produced in the test host. The real drag runs in the plan 02-08 Reorder smoke scenario and the UAT."
  - id: D2
    description: "MoveItem rejects a target index outside 0 to N-1 and an unknown ITEM and leaves the ordering and the history unchanged; a drop at the same index writes nothing and records no step; a failed move shows a calm notice"
    requirement: BKLG-10
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Move_OutOfRange_Throws_AndChangesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Move_UnknownItem_Throws_AndChangesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Move_ToTheSameIndex_WritesNothing_AndAddsNoStep"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#FailedMove_LeavesStoreAndHistoryUnchanged"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#MoveItemCommand_OutOfRange_ShowsACalmNotice_AndChangesNothing"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CardReorderControllerTests.cs#DropOnTheSameSlot_DoesNothing"
        status: pass
    human_judgment: false
  - id: D3
    description: "The pure slot, target index, insertion line and auto-scroll maths: slot is the number of card midpoints above the pointer, target is the index in the resulting list, the slots source and source+1 are a no-op, the scroll step grows with depth in the edge band and never exceeds the maximum"
    requirement: BKLG-10
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/InsertionSlotTests.cs#Slot_IsTheNumberOfCardsWhoseMidpointIsAboveThePointer"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/InsertionSlotTests.cs#Target_IsTheIndexInTheResultingList"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/InsertionSlotTests.cs#TheSlotsSourceAndSourcePlusOne_AreTheSamePlace"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/InsertionSlotTests.cs#LineY_IsHalfAGapAboveTheCardOfTheSlot_OrBelowTheLastCard"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/InsertionSlotTests.cs#AutoScrollStep_IsProportionalToTheDepthInTheBand"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/InsertionSlotTests.cs#AutoScrollStep_GrowsAsThePointerApproachesTheEdge_AndNeverExceedsMaxStep"
        status: pass
    human_judgment: false
  - id: D4
    description: "While dragging the source card is dimmed, a translucent copy follows the pointer with an accent insertion line, the cursor is the move cursor, and the list scrolls when the pointer is in the top or bottom band"
    requirement: BKLG-10
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CardReorderControllerTests.cs#DuringADrag_SourceIsDimmed_AdornerShown_CursorIsMove"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CardReorderControllerTests.cs#PointerNearTheBottom_ScrollsTheList"
        status: pass
    human_judgment: true
    rationale: "The tests prove the opacity, the adorner, the cursor override and the scrolling; whether the ghost, the 2 DIP indigo line and the move cursor look and feel right under a real mouse (including assumption A4, the cursor staying SizeAll over other elements) needs a person at the real window."
  - id: D5
    description: "Esc cancels a drag with no change and no history step; whatever ends a drag (drop, Esc, cancel, the page unloading) removes the dimming, the adorner and the cursor override and stops the timer"
    requirement: BKLG-10
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CardReorderControllerTests.cs#Esc_CancelsTheDrag_WithNoChangeAndNoStep"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CardReorderControllerTests.cs#AfterCompletionOrCancel_EverythingIsRestored"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CardReorderControllerTests.cs#Unloaded_DuringADrag_CleansUp"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CardReorderControllerTests.cs#Esc_WithoutADrag_IsNotHandledByTheController"
        status: pass
    human_judgment: false
  - id: D6
    description: "The grip handle is always visible at low contrast, brightens on hover, shows the move cursor, is not focusable, and a double-click on it never opens the ITEM PAGE; Backlog.MoveItem has no shortcut"
    requirement: BKLG-10
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#Grip_RestsAtLowContrast_AndBrightensOnHover"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#Grip_IsNotFocusable_AndShowsTheMoveCursor"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#DoubleClickOnTheGrip_DoesNotOpenTheItem"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionRegistryConformanceTests.cs#MoveItem_HasNoShortcut"
        status: pass
    human_judgment: true
    rationale: "The six-dot glyph (original geometry, stroke 1.5 on radius 0.75) and its faint-to-bright change are visual; the tests assert opacity values, not how it looks."

duration: 55min
completed: 2026-11-12
status: complete
plan_head_before: 59ee79a02f501d9f85108f9fcf804a694578bdb2
plan_head_after: c88f6d3025ec8a4e9b41e44df3fa801609f3f306
commits: 3
---

# Phase 2 Plan 7: Manual ordering by grip drag Summary

**A six-dot Thumb grip on each card's left edge drags a card to a new position: pure InsertionSlot maths turn the pointer into a target index, BacklogService.MoveItem stores it as one undoable "Move 'Title'" step (range-checked, same-index is a no-op), and the drag shows a dimmed source, a translucent copy, a 2 DIP accent line, edge auto-scroll and the move cursor, with Esc cancel and one cleanup path for every way a drag can end.**

## Performance

- **Duration:** about 55 min
- **Completed:** 2026-11-12
- **Tasks:** 2 (Task 1 tracer, Task 2 TDD)
- **Commits:** 3 task commits, measured from the base `59ee79a` (`git rev-list --count` returns 3 before this SUMMARY commit)
- **Files:** 19 changed (5 created)
- **Final test count:** 381 passed, 2 ignored (baseline 319 passed, 2 ignored; +62 tests). `scripts/verify.ps1` prints `VERIFY PASSED`; the build has 0 warnings.

## Accomplishments

- **Service (Task 1):** `BacklogService.MoveItem(id, targetIndex)` reads the resolved ordering inside one transaction, throws `ArgumentOutOfRangeException` for a target outside 0 to N-1 (use case 1a) and `InvalidOperationException("The ITEM is not on the BACKLOG.")` for an unknown id, returns false before any write when the ITEM already sits at the target (D-13), otherwise removes it at the old index and inserts it at the target, writes with `Restore(after, before)` (no ITEM change) and records `Move 'Title'` with the ITEM as the affected card, so Undo and Redo reveal it. LastModifiedDate and every ITEM field are untouched.
- **Page command (Task 1):** `MoveItemCommand(MoveRequest)` calls the service in `try`/`catch`, shows "The ITEM could not be moved ... Your data is unchanged." on failure, then `Refresh()` so the existing card view model is moved, not rebuilt. `MoveRequest` is in the same file.
- **Pure maths (Tasks 1 and 2):** `InsertionSlot.Compute` (slot = number of card midpoints above the pointer; target = slot-1 when the slot is after the source, else slot), `LineY` (half a gap above card `slot`, or below the last card) and `AutoScrollStep` (negative inside the top band, positive inside the bottom band, proportional to depth, never above the maximum).
- **Grip (Task 1, styled in Task 2):** `Card.Grip` is a `Thumb` in a new leftmost Auto column of the card, `Style.Card.Grip` (transparent hit area, `Icon.Grip` six dots, `Cursor` SizeAll, `Focusable` false). In Task 2 it rests at `Opacity.GripRest` 0.4 and animates to 1 on `Mouse.MouseEnter` and back on `MouseLeave` over `Duration.Fast`. `Icon.Grip` is original geometry (six closed circles of radius 0.75 at x 9 and 15, y 6, 12 and 18), recorded in `Icons.README.md`.
- **Controller (Tasks 1 and 2):** `CardReorderController(scroller, list, onMove, readPointer?)` handles `Thumb.DragStarted`, `DragDelta` and `DragCompleted` on the list. It reports `onMove(cardId, target)` only when the target differs from the source. While dragging it sets `Mouse.OverrideCursor = SizeAll`, dims the source container to `Opacity.Dragged` 0.4, adds a `DragAdorner` to the scroller's adorner layer, runs a 16 ms `DispatcherTimer` that re-reads the pointer (a still mouse in a scroll band keeps scrolling) and scrolls with `AutoScrollStep` (band 40 DIPs, at most 20 DIPs per tick). `EndDrag` is the only exit.
- **Adorner (Task 2):** `DragAdorner` draws a `VisualBrush` of the source card at `Opacity.Ghost` 0.6 at pointer minus the grab offset and a rounded `Size.InsertionLine` (2 DIP) line in `Brush.Accent` at `InsertionSlot.LineY`; not hit-testable and clipped to the scroller.
- **Registry:** `Backlog.MoveItem` (Surface Backlog, label "Grip handle (drag)", no shortcut, trigger text from the spec row) appended to `All`; the existing spec conformance test passes unchanged and `MoveItem_HasNoShortcut` pins D-14.

## Task Commits

1. **Task 1: Tracer, drag a card by its grip, MoveItem as one undoable step** - `7d9ebd3` (feat). Tracer gate: the task `<verify>` passed (160 of 163, then 162 passed, 1 ignored on re-run, see Issues Encountered) and the full `scripts/verify.ps1` passed (363 tests) before commit; the verify is automated-only, so no human checkpoint and the tracer was re-verified before expansion.
2. **Task 2: Drag feedback and safety** (TDD)
   - RED - `f7077dc` (test)
   - GREEN - `c88f6d3` (feat)

**Plan metadata:** the `docs(02-07)` commit that adds this SUMMARY follows.

## TDD Gate Compliance

- **Task 2 RED (`f7077dc`):** 13 target tests failed (64 passed) in `InsertionSlotTests`, `CardReorderControllerTests` and `BacklogCardViewTests`: `Grip_RestsAtLowContrast_AndBrightensOnHover`, `DuringADrag_SourceIsDimmed_AdornerShown_CursorIsMove`, `AfterCompletionOrCancel_EverythingIsRestored`, `Esc_CancelsTheDrag_WithNoChangeAndNoStep`, `PointerNearTheBottom_ScrollsTheList`, `Unloaded_DuringADrag_CleansUp`, and the `AutoScrollStep` rows (20, 0, -30, 480, 500, 560) plus `AutoScrollStep_GrowsAsThePointerApproachesTheEdge_AndNeverExceedsMaxStep`. Command: `dotnet test --filter "InsertionSlotTests|CardReorderControllerTests|BacklogCardViewTests|DesignTokenTests"`, exit code non-zero. `semanticAssessment`: each failure was an `Assert` on the planned behavior (Opacity 1 instead of 0.4, no adorner, `IsDragging` still true after Esc, `VerticalOffset` 0, `OverrideCursor` null, `AutoScrollStep` 0), not a build, discovery or fixture fault. `gsd_run check tdd-red-evidence` was not run (no adapter for the MSTest console report, as in earlier plans); evidence assessed by hand.
- **RED scaffolding:** the RED commit also carries the six drag tokens, empty `DragAdorner` and `AutoScrollStep` stubs (so the tests compile and fail on assertions, not on a build error) and the read-only `IsDragging` property. No behavior is in them.
- **Passing at RED, by design:** `Esc_WithoutADrag_IsNotHandledByTheController` (a regression guard: with no drag the controller has no key handler) and the `Slot`/`Target`/`LineY` tables of Task 1.
- **Task 2 GREEN (`c88f6d3`):** all tests pass (381). No REFACTOR commit.
- Task 1 is a `tracer` task (not TDD): tests and implementation were committed together after the gate.

## Decisions Made

- The target index is the zero-based index in the resulting list (use case Additional Information); the pointer is judged against the visual midpoints of the card views, so dropping in the lower half of the card below means "after it".
- The card list stays a plain non-virtualizing `StackPanel`; the controller needs every container for slot maths and returns "no target" (nothing moves) if any container is missing.
- Token values: `Opacity.GripRest` 0.4, `Opacity.Dragged` 0.4, `Opacity.Ghost` 0.6, `Size.InsertionLine` 2, `Size.AutoScrollBand` 40, `Size.AutoScrollMaxStep` 20.
- `Style.Card.Grip` brightens with `EventTrigger`s on `Mouse.MouseEnter`/`MouseLeave` (the pattern of the card's hover lift), not an `IsMouseOver` trigger, so the test host can raise the events.
- The parameter of the controller is `readPointer` (not `pointer`): analyzer CA1720 rejects an identifier that contains a type name and warnings are errors.
- `BacklogPageView.Reorder` is public so a view test can detach the page's own controller and attach one with a scripted pointer. There is no `InternalsVisibleTo` in the repo.
- The assumption A4 (the move cursor stays for the whole drag, also over other elements) could not be checked headless: the override is set and reset in code and asserted, but how the real cursor behaves over buttons or the scroll bar is for the human check.

## Decisions needing spec update

For the orchestrator to present as spec diffs after confirmation (nothing under `.specs/` was edited):

1. **P2-14 Manual-ordering feedback and cancel.** The drag is a mouse drag on the grip only; the source card dims to 40 percent, a 60 percent translucent copy follows the pointer, a 2 DIP accent line shows the drop slot, the list scrolls when the pointer is within 40 DIPs of the top or bottom edge (up to 20 DIPs per 16 ms tick, proportional to depth), the cursor is the move cursor for the whole drag, Esc cancels with no change and no history step, and dropping at the same position writes nothing and records no step. The grip rests at 40 percent opacity and brightens to 100 percent on hover. Touches `ui-ux-specs.md` §2.3 row `Backlog.MoveItem` (which only says "Drag the card by its grip handle ... to the target position") and `system-use-cases.md` *Order BACKLOG, Manual Ordering* (no alternate flow for an Esc cancel or a drop at the same position).
2. **New design tokens.** `Opacity.GripRest` 0.4, `Opacity.Dragged` 0.4, `Opacity.Ghost` 0.6, `Size.InsertionLine` 2, `Size.AutoScrollBand` 40, `Size.AutoScrollMaxStep` 20. Touches `ui-ux-specs.md` §1.1 (token list) if it is meant to be exhaustive.
3. **Icon set.** `Icon.Grip` is not a Heroicons glyph but original geometry (six dots). Touches `ui-ux-specs.md` §1.6 (icons are Heroicons outline).
4. **Step description.** `Move 'Title'` (already agreed in P2-07), with the moved ITEM as the revealed card on Undo and Redo. Touches `system-use-cases.md` *Undo Last Change* where steps are named.
5. **Esc during a drag.** The first Esc is consumed by the drag (the key does nothing else), as the plan required; every other Esc meaning is unchanged when nothing is dragged. Touches `ui-ux-specs.md` §2.1/§2.4 only if Esc priorities are listed.
6. **Carried unchanged from 02-01..02-06:** P2-02..P2-13, D-17..D-24, `TimeProvider`.

No conflict between normative documents was found.

## Deviations from Plan

None - plan executed exactly as written. Small adaptations inside the plan's latitude:

- Tests added beyond the plan's list: `InsertionSlotTests` `Compute_OnNoCards_IsSlotZero`, `LineY_OnNoCards_IsZero` and `AutoScrollStep_InAViewportSmallerThanTwoBands_NeverExceedsMaxStep`; `BacklogServiceTests` `Move_ToTheFirstAndLastIndex_Works`, `Move_UnknownItem_Throws_AndChangesNothing`, `Move_ChangesNoItemField` and `FailedMove_LeavesStoreAndHistoryUnchanged`; `BacklogPageViewModelTests.MoveItemCommand_OutOfRange_ShowsACalmNotice_AndChangesNothing`; `CardReorderControllerTests` `DraggingACardUp_MovesItAboveTheOthers_AndUndoPutsItBack` and `Esc_WithoutADrag_IsNotHandledByTheController`; `BacklogCardViewTests.Grip_RestsAtLowContrast_AndBrightensOnHover`.
- `Style.Card.Grip` merges `Icons.xaml` and `Styles/Icon.xaml` (the repo's `StyleDictionaries_DefineOrMergeWhatTheyUse` test requires a style file to merge what it uses); the plan did not mention this.
- The grip is `VerticalAlignment` Stretch with a transparent border, so the whole left strip is the grab area, not only the six dots.

## Issues Encountered

- The first run of the Task 1 verify filter failed two existing, unrelated tests (`DoubleClickOnTheBody_OpensTheItem` and `DoubleClickOnTheTitleOfACardWithoutDescription_OpensTheItem`, "Sequence contains no elements" on the `opened` list). They pass in isolation, alone with the new card tests, and in three further runs of the same filter and in the two full `verify.ps1` runs. The cause was not found; the double-click gesture is matched against the physical modifier state (`MouseGesture`), so a key held on the real keyboard during that first run is the likely trigger. Not reproduced, not fixed; if it recurs it is a pre-existing flake of those two tests, not of the grip.
- The test runner is localized (Italian): the success line reads `Superato!`; `VERIFY PASSED` is the locale-independent signal.
- A multi-line Python heredoc containing single quotes was rejected by the sandbox shell once; the edits were redone with the Edit tool.
- Analyzer rules that bit (warnings are errors): CA1720 (parameter named `pointer`), CA1822 (a stub member that touched no instance data), CA1861 (a constant array argument in a test).

## Interactive desktop

The Wpf tests ran in-process on the shared STA host and passed: they raise `DragStarted`, `DragDelta` and `DragCompleted` on the real `Card.Grip` Thumbs of a real `BacklogPageView` with a scripted pointer, and prove the stored order, the history step, the dimming, the adorner, the cursor override, the timer-driven scrolling, Esc and the Unloaded cleanup. They do not prove a real OS mouse capture, how the grip, the translucent copy and the indigo line look, or assumption A4. The plan's `human-check` (Debug build with about 15 ITEMs: faint grip that brightens with the move cursor; drag with dimmed card, translucent copy and indigo line; scroll near the bottom edge; drop and Ctrl+Z; Esc cancel; drop at the same place; double-click the grip) was not performed by the executor and stays open for UAT and the plan 02-08 `Reorder` scenario.

## User Setup Required

None - no external service configuration required.

## Known Stubs

None.

## Threat Flags

None. Register items are mitigated as planned: T-2-22 by the range check, the unknown-id check and the same-index no-op before any write (`Move_OutOfRange_Throws_AndChangesNothing`, `Move_UnknownItem_Throws_AndChangesNothing`, `Move_ToTheSameIndex_WritesNothing_AndAddsNoStep`); T-2-23 by the single `EndDrag` path (`AfterCompletionOrCancel_EverythingIsRestored`, `Unloaded_DuringADrag_CleansUp`, `Esc_CancelsTheDrag_WithNoChangeAndNoStep`); T-2-SC: no package was added.

## Next Phase Readiness

- Ready for 02-08 (smoke and Phase 2 close-out): the `Reorder` scenario can find each grip as UIA control type Thumb by `AutomationId` `Card.Grip` (name "Grip handle"), read its `BoundingRectangle`, and drag with injected mouse input (several intermediate moves and short sleeps). The process must be DPI-aware before reading UIA rectangles (assumption A3, still open). The scroll viewer is `Backlog.Scroll` (x:Name `Scroller`); the drop slot is decided at mouse-up from `Mouse.GetPosition(Scroller)` against the card midpoints, so the script should end the drag with the pointer inside the target card's lower half to land after it. Esc during the drag is handled at the window (`PreviewKeyDown`), so the script can send Esc while the button is held. A completed move is one step named `Move '<Title>'` on the Undo button tooltip.
- Phase 4 must hide `Card.Grip` and disable the move while a filter is active (the spec row says so); nothing was added for it here, the grip is always shown (D-12).
- `scripts/smoke-phase1.ps1` was not touched (plan 02-08). REQUIREMENTS.md, STATE.md and ROADMAP.md were not touched (the orchestrator owns them).

## Self-Check: PASSED

- Created files verified on disk: InsertionSlot.cs, CardReorderController.cs, DragAdorner.cs, InsertionSlotTests.cs, CardReorderControllerTests.cs.
- Commits `7d9ebd3`, `f7077dc`, `c88f6d3` are on the branch; `git rev-list --count 59ee79a..HEAD` returns 3.
- Acceptance greps pass: `public bool MoveItem` 1, `Card.Grip` 1 in the card view, `InsertionSlot.Compute` 1 in the controller, `Icon.Grip` 1 in the README, `Backlog.MoveItem` 1 in the registry, `class DragAdorner` 1, `AutoScrollStep` 1 in `InsertionSlot.cs`, `OverrideCursor` 3 in the controller, `Opacity.GripRest` 1 in `Tokens.xaml`. `scripts/verify.ps1` prints `VERIFY PASSED` (381 passed, 2 ignored).

---
*Phase: 02-backlog-core*
*Completed: 2026-11-12*
