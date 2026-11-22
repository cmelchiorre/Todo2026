---
phase: 04-rich-contents-tags-filter
plan: 09
subsystem: ui
tags: [wpf, drag-and-drop, keyboard-navigation, richtextbox, tags]

requires:
  - phase: 04-rich-contents-tags-filter
    provides: tag bar with badges and entry (04-07), Contents editor (04-08), badge "x" and RemoveTagCommand (04-13), TagList.Move (04-01)
provides:
  - TagSlot, the pure row-aware slot and insertion-line geometry for badges that wrap
  - TagReorderController and TagDragAdorner, the press-capture badge drag with one EndDrag cleanup
  - ItemPageViewModel.MoveTag, one page step "Move tag '<name>'"
  - ItemPageViewModel.IsDialogOpen, so the tag bar can end a drag when a dialog opens
  - Up/Down focus map Title - Description - Tags - Contents in ItemPageView
  - ContentsEditorView caret rules (first/last visual line, caret to start on keyboard entry only) and an editor-level Ctrl+T
affects: [04-11 smoke scenario, ui-ux-specs 1.10 and 2.4 write-back]

actuals:
  tokens: 23000
  tasks: 3
  commits: 6
plan_head_before: 097a08e72228df590cf6d91b7d90d726b4957f2b
plan_head_after: d2237a245f479a07aa162e1c6ee9b6b969103d6f

tech-stack:
  added: []
  patterns:
    - "Drag mirrors CardReorderController: every piece of feedback recorded on a Drag object as applied, removed by one EndDrag"
    - "Mouse drag tested by raising the general tunnelling/bubbling mouse events (Mouse.PreviewMouseDownEvent, Mouse.MouseUpEvent) with a scripted pointer"
    - "Page-level key rules (not registry rows) handled in PreviewKeyDown with explicit Focus() on named controls"

key-files:
  created:
    - src/Todo2026.App/Views/Reorder/TagSlot.cs
    - src/Todo2026.App/Views/Reorder/TagReorderController.cs
    - tests/Todo2026.Tests/TagSlotTests.cs
    - tests/Todo2026.Tests/TagReorderControllerTests.cs
    - tests/Todo2026.Tests/ItemPageFocusTests.cs
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/Views/TagBarView.xaml
    - src/Todo2026.App/Views/TagBarView.xaml.cs
    - src/Todo2026.App/Views/ItemPageView.xaml
    - src/Todo2026.App/Views/ItemPageView.xaml.cs
    - src/Todo2026.App/Views/ContentsEditorView.xaml.cs
    - tests/Todo2026.Tests/ItemPageTagBarViewTests.cs

key-decisions:
  - "TagDragAdorner is its own class: the card DragAdorner is built around a ScrollViewer and a horizontal line"
  - "The controller takes the ItemPageViewModel as an optional ctor argument and watches DraftRestored and IsDialogOpen for the lifetime of a press or drag, so the view needs no cancel hook and tests can drive the real behavior"
  - "Ctrl+T inside Contents is an instance KeyBinding on the RichTextBox (made from the registry row EditItem.EditTitle), not a CommandBinding on IncreaseIndentation"
  - "The caret goes to the start only when the focus comes from another element of the page; a window that is activated again has no previous element and keeps the caret"

requirements-completed: [ITEM-05, ITEM-23]

duration: about 1h 30m
completed: 2026-11-22
status: complete
---

# Phase 4 Plan 09: Tag badge reorder, Up/Down focus map, Contents caret rules Summary

**Dragging a TAG badge reorders the ITEM's TAGs as one "Move tag" step (row-aware, Esc/dialog/Undo/outside-release all cancel cleanly), and Up/Down walk Title, Description, Tags and Contents with first/last-line caret rules and a Ctrl+T that Contents' own indent command can no longer swallow.**

## What was built

**Task 1 (tracer): drag a badge.**
- `TagSlot` is pure geometry (no WPF types). Badges are grouped into rows by `Top`; the pointer picks the row (above the first row means the first row, below the last the last, a gap belongs to the row above); the slot is the first badge of that row whose midpoint is right of the pointer, or the index after the row's last badge. `TargetIndex = slot > source ? slot - 1 : slot`. `Line` returns x/top/height of the insertion line on the pointer's row, so a slot that is both "after c" and "before d" is drawn where the pointer is.
- `TagReorderController` presses on a badge body (a press inside a `ButtonBase`, the "x", is ignored), takes the mouse capture on the tag bar, and starts the drag beyond `SystemParameters.MinimumHorizontalDragDistance/MinimumVerticalDragDistance`. Feedback: source dimmed with `Opacity.Dragged`, translucent ghost at `Opacity.Ghost`, a `Size.InsertionLine` line in `Brush.Accent`, `Cursors.SizeAll`. The line is hidden while the pointer is outside the bar (a drop there cancels). A drop inside calls `onMove(name, target)` once, only when the target differs from the source.
- `ItemPageViewModel.MoveTag(name, target)` is `Edit("Move tag '<name>'", d => d with { Tags = d.Tags.Move(...) })`; an equal result is no change and no step (Order TAGs 1a).
- `TagBarView` creates the controller in `Attach(page)` with `page.MoveTag` and detaches it in `Release()`.

**Task 2: the drag ends cleanly.** One `EndDrag` removes everything for every exit: drop, release outside the bar, Esc (window `PreviewKeyDown`, consumed so the page's Close never sees it), lost mouse capture, the bar unloading, any change of the badge list, a restored draft (`DraftRestored`, an Undo/Redo that leaves the badges as they are) and a dialog opening (`ItemPageViewModel.IsDialogOpen`). Subscriptions to the page and the list live only as long as a press or drag. The "x" never starts a drag and its click still removes the TAG.

**Task 3: keyboard map and caret rules.**
- `ItemPageView.OnPreviewKeyDown`: Up/Down without modifiers, only for keys whose `OriginalSource` is the Title, Description, tag entry or Contents editor. Title: Down to Description, Up consumed. Description: Up to Title, Down to tag entry. Tag entry: Up to Description, Down to Contents, but untouched while the suggestion list is open (the tag bar moves the highlight). Contents: Up to the tag entry only from the first visual line, Down consumed (does nothing) on the last visual line; otherwise the editor keeps its own arrows. All moves are explicit `Focus()` calls, never `MoveFocus`.
- `ContentsEditorView`: `IsCaretOnFirstLine()` / `IsCaretOnLastLine()` use `CaretPosition.GetLineStartPosition(-1 / +1, out moved)` with an empty selection and a layout refresh first. `ShouldMoveCaretToStart(leftButtonPressed, cameFromDialog, cameFromAnotherElement)` decides P4-04 on `GotKeyboardFocus`.
- Ctrl+T: an instance `KeyBinding` on the RichTextBox, created from the registry row `EditItem.EditTitle` (DC-10), runs the page's `FocusTitle`.

## Test evidence

RED runs (each failed on assertions of the planned behavior, not on compile errors; skeleton stubs carried the API):

| Commit | RED scope | Result |
|--------|-----------|--------|
| bfba6fb | TagSlotTests + TagReorderControllerTests | 11 failed, 3 passed |
| de468ab | dialog opening and page Undo during a drag | 2 failed (dialog, Undo), 12 passed |
| cf22941 | ItemPageFocusTests | 9 failed, 3 passed |

GREEN: `TagSlotTests` 10, `TagReorderControllerTests` 14, `ItemPageFocusTests` 12, plus the 04-07 and Phase 2 classes in the plan filters, all passing.

Notes on the RED runs: the Task 2 tests for Esc, release outside, same slot, lost capture, removal, unload and the "x" passed immediately, because the Task 1 controller was written with the single `EndDrag` design from the start; only the page-aware cases (dialog, Undo) were RED. In Task 3, three tests passed already in RED for trivial reasons (non-empty selection and dialog-return tests hold while nothing moves the caret, the open-list test covers existing tag bar behavior); they remain as regression pins.

Final run of `scripts/verify.ps1`: **VERIFY PASSED, 1118 passed, 0 failed, 2 skipped** (baseline 1082/0/2; +36 tests). Build: 0 warnings, 0 errors. No flaky WPF test needed a rerun.

## Deviations from Plan

**1. [Rule 1/3 - Bug/blocking] Ctrl+T is an editor-level KeyBinding, not a CommandBinding on `IncreaseIndentation`.**
- The plan's instance `CommandBinding` for `IncreaseIndentation` would not reliably let Ctrl+T bubble: the RichTextBox's class handler handles `CanExecute` first, and an unhandled-by-instance outcome is not testable in-process. WPF looks at instance `InputBindings` before class bindings, so a `KeyBinding` for the registry's own `Ctrl+T` on the editor always wins, also inside a list. The word `IncreaseIndentation` appears only in the explanatory comment, so the grep acceptance criterion (at least 1) is met by the comment, not by a binding. The key itself cannot be raised with Ctrl in-process, so the test locates the binding on `Editor.InputBindings` and executes its command inside a list.
- Files: `ContentsEditorView.xaml.cs`. Commit d2237a2.

**2. [Rule 3 - Blocking] The controller depends on the page.** `TagReorderController(bar, badges, onMove, readPointer = null, page = null)`; the plan listed the dialog and draft-restored subscriptions in the controller but not the page as an input. `ItemPageViewModel.IsDialogOpen` (new, raised from the existing `OnDialogsChanged`) exposes the dialog state without handing the view the `DialogHost`. Commit 2a127dc.

**3. [Rule 3 - Blocking] `TagDragAdorner` instead of `DragAdorner`.** `DragAdorner` is constructed over a `ScrollViewer` and draws a horizontal line; the badge drag needs a vertical line and the tag bar as adorned element. Own class in `TagReorderController.cs`. Commit 14ff5af.

**4. [Rule 3 - Blocking] Files outside the plan's `files_modified`:** `ItemPageView.xaml` (x:Name `TagBar` and `ContentsEditor` for the map), `ItemPageViewModel.cs` (`IsDialogOpen`), `ItemPageTagBarViewTests.cs` (below). The badge Border needed no extra transparent hit-test background: `Style.TagBadge` already sets a converter-driven brush.

**5. [Rule 1 - Bug] An existing test contradicted the plan.** `ItemPageTagBarViewTests.UpAndDown_AreLeftAloneWhileNoListIsOpen` (plan 04-07) asserted that Up/Down are not handled with the list closed. With the page map they are handled by design. Rewritten as `UpAndDown_WithNoListOpen_AreNotTheTagBarsOwn_TheyBelongToThePageFocusMap`. Commit d2237a2.

**6. `ShouldMoveCaretToStart` has three parameters and is public.** Plan: `(leftButtonPressed, cameFromDialog)` internal static. The tests project has no `InternalsVisibleTo`, so it is public (like `FilterToPlainText`). The third parameter, `cameFromAnotherElement`, keeps the caret when a window is re-activated (the focus has no previous element), which the two-parameter form would have reset to the start.

## Known limitations

- The real mouse capture and real mouse drag cannot be produced in the test host; behavior is proven by raised mouse events with a scripted pointer. The human check below and the 04-11 smoke remain the proof for the real mouse.
- A key with Ctrl or Shift held cannot be raised in-process, so "modifiers keep the editor meaning" rests on the `Keyboard.Modifiers != None` guard and the decision helpers, not on a test with a held modifier; the non-empty-selection case is tested.
- `_leftForADialog` (return from a dialog) is cleared on the next focus entry; if a dialog closes and the focus is not given back to the editor, the next keyboard entry keeps the caret once instead of moving it to the start. Cosmetic.
- No stubs, no TODO/FIXME left in the changed files.

## Human check (Task 3, `human-check`) - to be done by the USER, not run here

Debug build, ITEM PAGE with three TAGs and two paragraphs of Contents:
1. Drag a badge with the real mouse to another place, including onto a second row: dimmed source, ghost and accent line look like the BACKLOG card drag.
2. Esc in the middle of a drag cancels it and the page stays open.
3. Up/Down walk Title, Description, tag entry and Contents.
4. A click in the middle of the Contents keeps the caret there.
5. Ctrl+T inside Contents (also in a list) selects the Title.

## Decisions needing spec update (proposals; `.specs/` was NOT edited)

**1. P4-04 (SC-5), `ui-ux-specs.md` 1.20 -> 1.21, section 2.4 Rules.**
```diff
-When focus enters Contents, the caret goes to its start.
+When focus enters Contents by keyboard from another element of the page, the caret goes to its start; a click places the caret where clicked, and focus returning from a dialog, or a window that is activated again, keeps the caret where it was.
```

**2. SW-3 (D-OPEN-5), `ui-ux-specs.md` section 2.1 page-history names:** add `Move tag '<name>'` (listed with plan 04-07's names `Add tag '<name>'`, `Remove tag '<name>'`).

**3. Tag drag feedback, `ui-ux-specs.md` section 1.10:**
```diff
+Dragging a TAG badge uses the card drag feedback (dimmed source, translucent copy, a 2-DIP accent line, here vertical, between badges, following reading order across wrapped rows); the line is hidden while the pointer is outside the tag bar. `Esc` cancels and is consumed; a release outside the tag bar, a dialog that opens, an Undo or Redo cancel with no change.
```

**4. Up/Down on the ITEM PAGE column, `ui-ux-specs.md` section 2.4 Rules (clarification of the existing rule):** state that Up in the Title and Down on the last visual line of Contents do nothing, that Up/Down move the suggestion highlight while the tag suggestion list is open, and that Shift/Ctrl+arrows and non-empty selections keep their editor meaning.

**5. Ctrl+T from inside Contents, `ui-ux-specs.md` section 2.4 `EditItem.EditTitle`:** note that Ctrl+T also applies while the Contents editor has the focus, including inside a list (the editor's own indent shortcut yields to it). Assumption A2 of the research is thereby resolved by construction, not by observation.

## Threat Flags

None: no new endpoint, auth path, file access or schema. T-4-24 mitigated as planned (one `EndDrag` for every exit; a drag changes the draft only, Save writes).

## Self-Check: PASSED

- Created files exist: `TagSlot.cs`, `TagReorderController.cs`, `TagSlotTests.cs`, `TagReorderControllerTests.cs`, `ItemPageFocusTests.cs` (all committed).
- Commits present in history: bfba6fb, 14ff5af, de468ab, 2a127dc, cf22941, d2237a2.
- `scripts/verify.ps1`: VERIFY PASSED (1118 passed, 0 failed, 2 skipped).
- Acceptance greps: `Move tag '` = 1 in `ItemPageViewModel.Tags.cs`; `TagReorderController` in `TagBarView.xaml.cs` = 2; `using System.Windows` in `TagSlot.cs` = 0; `Key.Escape` in the controller = 1; `IsCaretOnFirstLine` = 1; `IncreaseIndentation` = 1 (comment only, see deviation 1).
- STATE.md and ROADMAP.md were not touched.
