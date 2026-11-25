---
phase: 05-links-windows-integration
plan: 06
subsystem: item-page-links
status: complete
tags: [links, reorder, drag, wpf, item-17, d-07, d-08]
requires:
  - 05-03 (Links control, LinkList, LinkRows)
  - 05-15 (ScrollViewer "Scroller" / ItemPage.LinkScroller, EditItem.MoveLink registry row with Esc)
  - 05-04 (caption button, row template)
provides:
  - "LinkList.Move(int from, int target)"
  - "ItemPageViewModel.MoveLink(int from, int target), step \"Move LINK '<caption>'\""
  - "LinkReorderController (Views/Reorder) with ctor (ScrollViewer, ItemsControl, Action<int,int>, Func<Point>?, ItemPageViewModel?) and Detach"
  - "LinkDragAdorner (ghost + hideable 2 DIP accent line)"
  - "LinksView.Reorder (public, test can detach it)"
  - "Automation id ItemPage.Link.Grip"
affects:
  - 05-14 (Links smoke scenario drives the real grip drag)
  - 05-08 (the row template gains the remove x after the pencil; column indices now grip 0, icon 1, caption 2, pencil 3)
tech-stack:
  added: []
  patterns:
    - "Reorder controller over Thumb drag events (CardReorderController) plus the page watch of TagReorderController (DraftRestored, IsDialogOpen)"
key-files:
  created:
    - src/Todo2026.App/Views/Reorder/LinkReorderController.cs
    - tests/Todo2026.Tests/LinkReorderControllerTests.cs
  modified:
    - src/Todo2026.Core/Links/LinkList.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs
    - src/Todo2026.App/Views/LinksView.xaml
    - src/Todo2026.App/Views/LinksView.xaml.cs
    - tests/Todo2026.Tests/LinkListTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs
decisions:
  - "A release outside the Links list cancels the drag, and the insertion line is hidden while the pointer is outside (same rule as the tag bar), so the LINK drag has its own LinkDragAdorner with a hideable line; the shared card DragAdorner is untouched"
  - "The source row is identified by its LinkRowViewModel (record with Index); any change of LinkRows, a DraftRestored or a dialog that opens ends the drag, so a stale index never reaches MoveLink (T-5-18), and MoveLink checks the range and CanModifyLinks again"
  - "Read-only page: the grip is disabled by a DataTrigger on IsReadOnly, and the controller also refuses to start a drag on a read-only page or behind an open dialog (defence in depth)"
metrics:
  duration: "about 20 min"
  completed: 2026-11-25
  tasks: 2
  files: 8
actuals:
  tokens: 12000
  tasks: 2
  commits: 4
plan_head_before: f355fb655b608d9b8f3697edc347f44b05f35e51
plan_head_after: 6fb97b5e30563455b3b1ff2d971a65a2848ee30b
---

# Phase 5 Plan 06: Order LINKS by dragging the grip Summary

You can now drag a LINK row by the grip on its left to a new place in the Links list. The drag looks and behaves like the card and tag drags. Each drop is one page step, "Move LINK '<caption>'". Esc, a release outside the list, a dialog, Undo or Redo, a change to the list, and the view unloading all cancel the drag and change nothing.

## What was built

- **`LinkList.Move(from, target)`** (Core). Picks the LINK by its index and places it at `target` in the resulting list, clamped to the list (the same rule as `TagList.Move`). If the result is equal to the current list, it returns the same instance. A `from` outside the list throws `ArgumentOutOfRangeException`.
- **`ItemPageViewModel.MoveLink(from, target)`**. Does nothing on a read-only page, behind an open dialog, or when `from` is out of range. Otherwise it calls `Edit("Move LINK '<ShortCaption>'", …)`. Because `Edit` ignores an equal draft, dropping a LINK where it already was records no step and does not mark the draft (Order LINKS 1a).
- **`LinkReorderController`** (Views/Reorder):
  - Built on `CardReorderController`. The grip Thumb's DragStarted, DragDelta and DragCompleted events are registered with `AddHandler` on the rows.
  - `InsertionSlot.Compute` and `InsertionSlot.LineY` work on the rows' Grid rectangles in scroller coordinates.
  - Feedback during a drag: the source row dims to `Opacity.Dragged`, and `LinkDragAdorner` shows a ghost at `Opacity.Ghost` and a `Brush.Accent` line of `Size.InsertionLine` on the scroller's adorner layer. The cursor is `SizeAll`, and a 16 ms timer auto-scrolls the list using `InsertionSlot.AutoScrollStep` with `Size.AutoScrollBand` and `Size.AutoScrollMaxStep`.
  - Every exit goes through one `EndDrag`: drop, release outside, Esc (consumed in the window's PreviewKeyDown), cancelled completion (lost capture), `Unloaded`, a `LinkRows` change, `page.DraftRestored`, and `IsDialogOpen` turning true.
- **`LinksView`**:
  - Each row now has a grip Thumb on the left: `Style.Card.Grip` look, `ItemPage.Link.Grip`, "Grip handle", tooltip "Drag to reorder", `Focusable="False"`, disabled while `IsReadOnly`.
  - The kind icon got `Margin.IconGap` so it sits apart from the grip.
  - `Attach` creates `new LinkReorderController(Scroller, Rows, page.MoveLink, page: page)`, and `Release` detaches it. `Reorder` is public so tests can swap in a scripted controller.

## Verification

- Task 1 filter (`LinkList|LinkReorderController|ItemPageLinks|InsertionSlot`): 76 passed, 0 failed.
- Task 2 filter (`LinkReorderController|TagReorderController|CardReorderController|DesignToken|TabStop` plus `LinkList|ItemPageLinks`): 107 passed, 0 failed.
- `scripts/verify.ps1`: **VERIFY PASSED** (1460 passed, 2 ignored, both pre-existing, 0 failed).
  - The first full run had 2 failures in the tag-suggestion tests: `ClickingASuggestion_CompletesTheTokenTheSameWay_AndTheFieldKeepsTheFocus` and `AHashAlone_ListsEveryTag_AndACSharpWordListsNothing`. These are focus-dependent and belong to the known flake class on an in-use desktop. Both passed in isolation and in the full rerun. They have nothing to do with this plan.
- Tracer feedback gate: after the Task 1 GREEN commit, the Task 1 `<verify>` was rerun end to end and passed before the cancel paths were added.
- Acceptance greps:
  - `"Move LINK '"` in ItemPageViewModel.Links.cs: 1
  - `ItemPage.Link.Grip` in LinksView.xaml: 1
  - `DraftRestored` in the controller: 4
  - `IsDialogOpen` in the controller: 2
  - `Esc|Key.Escape` in the tests: 9
- Human check (end of phase, also covered by the 05-14 Links smoke scenario): drag a LINK with the real mouse in the Debug build. You should see the dimmed row, the translucent copy and the accent line, and Esc partway through should cancel without closing the page.

## Commits

1. `153ec22` test(05-06): add failing LINK reorder tracer tests (LinkList.Move, grip drag, Move LINK step)
2. `c1b3a0c` feat(05-06): drag a LINK by its grip to reorder as one Move LINK step (ITEM-17, D-07, D-08)
3. `e697fdf` test(05-06): add failing LINK drag cancel-path and feedback tests (D-07)
4. `6fb97b5` feat(05-06): end a LINK drag on every cancel path with no change (D-07, T-5-18)

## TDD Gate Compliance

Each task has a `test(05-06)` RED commit followed by a `feat(05-06)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED (`153ec22`):** compile-only skeletons. `LinkList.Move` returned `this`, `MoveLink` did nothing, and the controller never dragged. The grip and the `LinksView.Reorder` wiring were already in place so the rig could find the grip. 9 target tests failed on their planned assertions:
  - the Move rows (element mismatch, or no throw for an invalid `from`);
  - the tracer (`Assert.IsTrue(rig.Controller.IsDragging)`);
  - "first below last" (order mismatch);
  - the long-caption step name (UndoToolTip mismatch).

  The "same place returns the same instance" rows passed against the skeleton, as expected.
- **Task 2 RED (`e697fdf`):** 7 target tests failed on their planned assertions:
  - read-only (`IsDragging` was true);
  - Esc (`EscapeHandled` was false);
  - release outside, both directions (`Line.IsEmpty` was false);
  - dialog (`IsDragging` was true);
  - Undo (`IsDragging` was true);
  - Redo (`IsDragging` was true).

  The other 12 passed already, because the feedback, list change, unload, own-slot drop, cancelled completion and auto-scroll came with the Task 1 controller.
- **RED-evidence classifier:** not run. MSTest console output (Italian locale) is not a supported format, and a JUnit logger would need a NuGet install, which is excluded. I checked by hand that each target test ran and failed on the planned assertion, as listed above.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical functionality] Hide the insertion line outside the list, with its own adorner**
- **Found during:** Task 2.
- **Issue:** The plan's cancel path "release outside the list" needs the line to disappear while the pointer is outside, as the tag bar does (ui-ux-specs 1.10). Otherwise the line offers a slot that a drop would not honour. The shared card `DragAdorner` always draws its line.
- **Fix:** Added `LinkDragAdorner` inside `LinkReorderController.cs`, following `TagDragAdorner` in `TagReorderController.cs`. It has the same ghost and line as `DragAdorner`, plus `Line` set to `Rect.Empty` when hidden. `DragAdorner` is unchanged.
- **Files modified:** src/Todo2026.App/Views/Reorder/LinkReorderController.cs.
- **Commits:** c1b3a0c, 6fb97b5.

**2. [Rule 3 - Shared file, minimal] TabStopTests lists the grip as a non-stop**
- **Found during:** Task 2.
- **Fix:** Added `"ItemPage.Link.Grip"` to `LinksNonStops` in `tests/Todo2026.Tests/TabStopTests.cs` (one line). The file is outside this plan's list and is shared with the parallel executors, so merge it carefully.
- **Commit:** 6fb97b5.

**3. [Rule 2] The controller refuses to start a drag on a read-only page or behind an open dialog**
- The disabled grip already blocks the real mouse. The controller check is defence in depth, because a routed DragStarted can still reach it. The test raises the Thumb event directly to prove this.

None of these is an architectural change.

## Decisions needing spec write-back

1. **ui-ux-specs 1.10**, new bullet after the TAG-badge bullet (D-07):
   ```diff
     - Dragging a TAG badge uses the same feedback (...); `Esc` cancels and is consumed; a release outside the tag bar, a dialog that opens, an Undo or a Redo cancel with no change.
   + - Dragging a LINK row by its grip uses the card feedback (dimmed source, translucent copy, a 2 DIP accent line between rows, scrolling inside the Links list); the line is hidden while the pointer is outside the list. `Esc` cancels and is consumed; a release outside the list, a dialog that opens, an Undo or a Redo cancel with no change. On a page opened for viewing the grip is disabled.
     - A dialog that opens ends any drag in progress.
   ```
2. **ui-ux-specs 2.1**, page-history step names (D-08): add `"Move LINK '<caption>'"` (caption cut to 39 characters plus an ellipsis beyond 40) next to "Add LINK", "Edit LINK" and "Remove LINK".
3. **ui-ux-specs 1.11** (Links control layout, D-05; already on the phase write-back list from 05-03): the row order is grip, kind icon, caption, pencil (and the remove "x" from plan 05-08). The grip has the card grip's look (rests at the grip opacity, brightens on hover) and is never a Tab stop.

No new conflicts between normative documents were found. The known ones (ui-ux-specs 1.11 old link hint vs D-02, ui-ux-specs 2.1 39 vs 40) were not reported again.

## Flagged assumptions

- **ITEM-17 edge row (unclassified by the probe):** covered by explicit tests:
  - a drop on its own slot is no change;
  - every cancel path leaves the draft as it was;
  - moves go by index, so duplicates are unambiguous (`Move_WithDuplicates_MovesByIndex`, including two identical LINKs swapping being no change).
- **"Inside the list"** means the scroller's visible viewport. With few LINKs the scroller is only as tall as its rows, so a release just below the last row counts as outside and cancels. To drop at the end, release over the lower half of the last row. This matches the tag bar ("only inside the bar") and the card list's InsertionSlot rule.

## Threat model

- **T-5-18 (stale index):** mitigated as planned. The drag ends on a `LinkRows` change, `DraftRestored` and a dialog opening. On drop, the source index is read again from the current rows. `MoveLink` re-checks the range and `CanModifyLinks`. Covered by `TheRowsChangingDuringADrag_EndTheDrag_WithNoMove`, the Undo and Redo tests and the dialog test.
- **T-5-SC:** no package added.

## Known Stubs

None.

## Self-Check: PASSED

- FOUND: src/Todo2026.App/Views/Reorder/LinkReorderController.cs
- FOUND: tests/Todo2026.Tests/LinkReorderControllerTests.cs
- FOUND commits: 153ec22, c1b3a0c, e697fdf, 6fb97b5 (ancestors of HEAD)
