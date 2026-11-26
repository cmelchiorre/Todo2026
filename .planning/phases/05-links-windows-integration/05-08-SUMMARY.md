---
phase: 05-links-windows-integration
plan: 08
subsystem: ui
tags: [wpf, mvvm, links, communitytoolkit-mvvm, page-history]

requires:
  - phase: 05-links-windows-integration
    provides: "LinkList (05-03, 05-06), the Links control rows with pencil, caption button and grip (05-03, 05-04, 05-06), the DropTarget border (05-07)"
provides:
  - "LinkList.RemoveAt(int): removal by position, bad index throws, the last entry gives Empty"
  - "ItemPageViewModel.RemoveLinkCommand with the private helper ConfirmOrdinaryRemovalAsync (the seam for plan 05-17)"
  - "ItemPageViewModel.IsRowCurrent(row): the stale-row guard shared by Edit LINK and Remove LINK"
  - "LinkRowViewModel.RemoveAutomationName; the row's circular small x (AutomationId ItemPage.Link.Remove)"
  - "LinksView.HandleRowPreviewMouseDown(page, row, modifiers, source) and LinksView.RemoveButtonId"
affects: [05-17, 05-09, 05-14]

actuals:
  tokens: 9700
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "A row command takes the row and checks it is still the LINK at its position before asking and again after the answer"
    - "The row's Ctrl+Click handler gets the press source and leaves presses on the x alone"

key-files:
  created:
    - tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs
  modified:
    - src/Todo2026.Core/Links/LinkList.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs
    - src/Todo2026.App/ViewModels/LinkRowViewModel.cs
    - src/Todo2026.App/Views/LinksView.xaml
    - src/Todo2026.App/Views/LinksView.xaml.cs
    - tests/Todo2026.Tests/LinkListTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs

key-decisions:
  - "The x uses Style.IconButton.CircularSmall (the same look as the pencil next to it and the other small x buttons of the page), not Style.TagBadge.RemoveButton, which takes its color from a TAG badge"
  - "RemoveLinkCommand.CanExecute is CanEditLinkRow (a row and CanModifyLinks), like the pencil, so a null row cannot execute"
  - "A stale row (not the LINK at its position in the draft) opens no dialog and removes nothing; it is checked before asking and again after the answer (T-5-43)"
  - "The x is a Tab stop in every row; TabStopTests now expect three stops per row (caption, pencil, x)"

patterns-established:
  - "ConfirmOrdinaryRemovalAsync is the one place that asks; plan 05-17 branches to its three-choice dialog for managed files in front of it"

requirements-completed: [ITEM-16]

coverage:
  - id: D1
    description: "The row x asks \"Remove link?\" (Cancel, \"Remove link\"); \"Remove link\" removes that LINK as the step \"Remove LINK '<caption>'\"; Save stores the shorter list; Cancel/Esc changes nothing"
    requirement: ITEM-16
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs#Tracer_RemovingALink_AsksOnce_RemovesThatRowAsOneStep_AndSaveStoresTheShorterList"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs#CancellingTheConfirmation_ChangesNothing_AndRecordsNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs#UndoAfterARemoval_PutsTheLinkBackAtItsPlace"
        status: pass
    human_judgment: false
  - id: D2
    description: "Edges: one of two identical LINKs, the last LINK (empty list saves), the middle of three (order kept), the 60-character step name, off behind a dialog and on a read-only page, stale rows"
    requirement: ITEM-16
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs (RemovingOneOfTwoIdenticalLinks_RemovesOnlyThatRow, RemovingTheLastLink_LeavesAnEmptyList_ThatSaveStores, RemovingTheMiddleLink_KeepsTheFirstAndTheThirdInOrder, TheStepName_CutsACaptionOfSixtyCharacters, TheRemoveCommand_IsOffWhileADialogIsOpen, AReadOnlyPage_CannotRemoveALink, AStaleRow_AsksNothing_AndRemovesNothing)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/LinkListTests.cs (RemoveAt_*)"
        status: pass
    human_judgment: false
  - id: D3
    description: "A managed-file LINK uses the same two-choice confirmation and the file stays on disk"
    requirement: ITEM-16
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs#RemovingAManagedFileLink_UsesTheSameConfirmation_AndLeavesTheFileOnDisk"
        status: pass
    human_judgment: false
  - id: D4
    description: "The real x: circular small 28 DIP after the pencil, Icon.Close, name \"Remove LINK '<caption>'\", Tab stop with the focus ring, a click asks and starts no drag; a Ctrl+Click on it is not the row's Edit"
    requirement: ITEM-16
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs#TheX_IsASmallCircularButtonAfterThePencil_ItsClickAsks_AndStartsNoDrag"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs#ACtrlClickOnTheX_IsNotTheRowsEditGesture"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnAnItemPageWithTwoLinks_VisitsOnlyInteractiveControls"
        status: pass
    human_judgment: false
  - id: D5
    description: "The look of the x next to the pencil on a real ITEM PAGE (spacing, hover tint)"
    verification: []
    human_judgment: true
    rationale: "Visual balance of the row with the extra 28 DIP button is a visual judgment no test asserts; belongs to the Links smoke scenario (05-14) and the end-of-phase UAT"

duration: 15min
completed: 2026-11-26
status: complete
plan_head_before: bcd87f5ededae7b511bbd47016567bb81b2cadae
plan_head_after: f29ef55b34336ad361fb85884db9d8d59cc343fc
---

# Phase 5 Plan 08: Remove LINK from ITEM Summary

**Each LINK row has a circular small "x". It asks "Remove link?" (Cancel, "Remove link") and then removes exactly that row by position, as the page step "Remove LINK '<caption>'". A stale row opens nothing and removes nothing. A Ctrl+Click on the "x" is not the row's Edit gesture.**

## Performance

- **Duration:** about 15 min
- **Started:** 2026-11-26T10:01:04Z
- **Completed:** 2026-11-26T10:15:39Z
- **Tasks:** 2 (both TDD: RED, then GREEN)
- **Files modified:** 8 (1 created, 7 modified)

## Accomplishments

- `LinkList.RemoveAt(int)` removes the entry by position. With two identical LINKs, only the chosen one goes. Removing the last entry gives `LinkList.Empty`, and a bad index throws `ArgumentOutOfRangeException`.
- `RemoveLinkCommand` works in this order:
  1. It flushes the text being typed.
  2. It awaits `ConfirmOrdinaryRemovalAsync`, which shows `ConfirmationDialogViewModel("Remove link?", "The link '<caption>' will be removed from this ITEM.", "Remove link")`.
  3. If the answer is "Remove link", it runs `Edit("Remove LINK '<short caption>'", draft => draft with { Links = draft.Links.RemoveAt(row.Index) })`.
  - The step name is cut like a TAG name: 39 characters plus an ellipsis beyond 40.
  - Cancel and Esc (the confirmation binds Esc to Cancel) change nothing and record nothing. A page Undo puts the LINK back at its old place.
- The command is off on a read-only page, while any dialog is open, and for a null row. `NotifyLinkCommandsChanged` (called from `OnDialogsChanged`) refreshes it.
- The new `IsRowCurrent` checks that a row still shows the LINK at its position. Remove LINK checks it before asking and again after the answer, and Edit LINK now uses it too (T-5-43).
- A managed-file LINK (`Files\...`) gets the same two-choice confirmation in this plan, and the file stays on disk. Plan 05-17 puts its three-choice dialog in front of `ConfirmOrdinaryRemovalAsync`.
- The "x" in the real view:
  - It sits in its own column after the pencil, in the row template inside the `DropTarget` Border from 05-07, which was kept intact.
  - Style `Style.IconButton.CircularSmall` (28 DIP), icon `Icon.Close`, ToolTip "Remove link".
  - Automation name "Remove LINK '<caption>'", AutomationId `ItemPage.Link.Remove`.
  - It is a Tab stop with the accent focus ring. The row container is not a Tab stop.
- `LinksView.HandleRowPreviewMouseDown` now takes the press source. A Ctrl+Click whose source is the "x" (or its icon) is not treated as the row's Edit gesture. The caption and the pencil keep the behaviour they already had.

## Task Commits

1. **Task 1 (tracer): remove an ordinary LINK.** RED `47366b0` (test), GREEN `6035894` (feat).
   - Tracer gate (interactive, end-of-phase, `<verify>` is automated only): the verify was re-run and passed (46/46, then 70/70 with TabStop and LinkReorderController). Expansion went ahead.
2. **Task 2: every removal edge.** RED `7c89468` (test), GREEN `f29ef55` (feat).

**Plan metadata:** this SUMMARY commit (docs)

## Files Created/Modified

- `src/Todo2026.Core/Links/LinkList.cs`: adds `RemoveAt`.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs`: adds `RemoveLinkCommand`, `ConfirmOrdinaryRemovalAsync` and `IsRowCurrent`, and the notification of the new command.
- `src/Todo2026.App/ViewModels/LinkRowViewModel.cs`: adds `RemoveAutomationName`.
- `src/Todo2026.App/Views/LinksView.xaml`: adds a fifth column with the "x".
- `src/Todo2026.App/Views/LinksView.xaml.cs`: adds `RemoveButtonId`, the source parameter of `HandleRowPreviewMouseDown`, and `IsInsideRemoveButton`.
- `tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs` (new): 15 Unit rows and 2 Wpf tests.
- `tests/Todo2026.Tests/LinkListTests.cs`: adds 6 `RemoveAt` rows.
- `tests/Todo2026.Tests/TabStopTests.cs`: three Tab stops per LINK row.

## Decisions Made

- **Look of the "x".** It uses `Style.IconButton.CircularSmall`, the pencil's style, with `Icon.Close`. This matches the small "x" buttons of the Deadline and Reminder and sits next to the pencil without a mismatch. `Style.TagBadge.RemoveButton` takes the TAG badge's foreground and has no disc, so it would read differently inside a LINK row.
- **CanExecute.** It is `CanEditLinkRow` (a row is given, and `CanModifyLinks`) rather than the bare `CanModifyLinks` the plan named. The behaviour the plan asks for is unchanged (off behind a dialog and on a read-only page), and a null parameter is also refused.
- **Stale rows.** A row that is not the LINK at its position in the draft asks nothing and removes nothing. The check runs before the dialog and again after the answer, so a removal can never take another LINK.
- **No change to `ItemPageViewModel.cs`.** `OnDialogsChanged` already calls `NotifyLinkCommandsChanged()`, and the new command is notified there.

## Decisions needing spec write-back

These come from the plan. Each needs your confirmation and a version bump. I did not edit `.specs/`.

1. **ui-ux-specs 1.11 Dialogs.** Add the confirmation for an ordinary LINK:
   ```diff
   + | Remove link? | Heading "Remove link?"; message "The link '<caption>' will be removed from this ITEM."; buttons Cancel and "Remove link" (primary); Esc = Cancel. Shown by EditItem.RemoveLink for a LINK whose Target is not a managed file. |
   ```
   Plan 05-17 lists the managed-file dialog.
2. **ui-ux-specs 2.1 page-history step names.** Add `Remove LINK '<caption>'` (D-08). The caption is cut like a TAG name: 39 characters plus "…" beyond 40.
   ```diff
   + | Remove LINK | Remove LINK '<caption>' |
   ```
3. **ui-ux-specs 2.4 EditItem.EditLink, refinement.** "Ctrl-click on the row" excludes a Ctrl+Click on the row's "×" (EditItem.RemoveLink), which keeps its own meaning. Proposed wording: "Also, Ctrl-click on the row of the link list (not on its "×")."
4. **ui-ux-specs 1.10 / D-05, for information.** Each LINK row has three Tab stops: the caption, the pencil and the "×". This follows from the existing rule that every interactive control is a Tab stop. No spec text changes unless you want the Links section to list them.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] TabStopTests expected two Tab stops per LINK row**
- **Found during:** Task 1 (GREEN)
- **Issue:** the new "x" is an interactive control, so the `LinksStopsWithTwoRows` equivalence in `TabStopTests` would fail. The file was not in the plan's `files_modified`, but Task 2's verify runs the TabStop filter.
- **Fix:** expect caption, pencil and "x" per row, plus a count assertion that each row's "x" is a Tab stop.
- **Files modified:** `tests/Todo2026.Tests/TabStopTests.cs`
- **Verification:** the TabStop filter passes, and so does the full `verify.ps1`.
- **Committed in:** `6035894`

**2. [Rule 2 - Missing Critical] Stale-row guard for removal (T-5-43)**
- **Found during:** Task 2
- **Issue:** the threat register requires removal by the captured index only. Without a check, a stale row could remove a different LINK at the same position.
- **Fix:** `IsRowCurrent` runs before the dialog and after the answer, and Edit LINK uses it too.
- **Files modified:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs`
- **Committed in:** `f29ef55`

---

**Total deviations:** 2 auto-fixed (1 blocking, 1 missing critical). **Impact:** no scope creep. Both are needed for a correct suite and the threat mitigation.

## TDD Gate Compliance

Each task has a `test(05-08)` RED commit followed by a `feat(05-08)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED (`47366b0`).** The RED commit carried compile-only skeletons: `RemoveAt` returned the same list, `RemoveLinkCommand` did nothing, and `RemoveAutomationName` returned the caption. 9 target tests failed on their planned assertions:
  - "The confirmation is not open." in 5 page tests;
  - the automation-name string;
  - the RemoveAt order;
  - 2 cases of "no exception was thrown".
- **Task 2 RED (`7c89468`).** The skeleton `source` parameter was ignored. 3 target tests failed on their planned assertions: the stale row opened the dialog (2 cases), and a Ctrl+Click on the "x" returned true. The other edge tests already passed on the Task 1 code, by design: duplicates, empty list, order, step name, disabled states, and the real-view look of the "x".
- **GREEN.** `6035894`: 46/46 in the filter, then 70/70 with TabStop and LinkReorderController. `f29ef55`: 88/88 in the Task 2 filter, including ArchitectureTests.
- **RED-evidence classifier:** not run. MSTest console output (Italian locale) is not a supported format, and a JUnit logger would need a NuGet install, which is excluded. I checked by hand that each target test ran and failed on its planned assertion, as listed above. This is the same practice as 05-06 and 05-07.

## Issues Encountered

- The first four `scripts/verify.ps1` runs failed on WPF tests that depend on real focus. That is the known flake class in STATE.md, and the failing set changed from run to run (TagReorder, TabCycle setup, Esc/Enter dialogs, ItemPage arrow navigation, BacklogFilterView). The cause was the sibling executor (05-10) running its full suite at the same time; a `testhost.exe` from its worktree was seen.
  - After waiting for the desktop to be idle, one more flake remained (`BacklogFilterViewTests.HashAndLetters...`, unrelated code).
  - The next run printed **VERIFY PASSED**: 1566 passed, 2 ignored (both pre-existing), 0 failed.
  - The failing tests also all passed when run alone (28/28).

## Verification

- `scripts/verify.ps1`: **VERIFY PASSED** (1566 passed, 2 ignored, 0 failed).
- Acceptance criteria:
  - `grep -c "Remove LINK '"` in `ItemPageViewModel.Links.cs` returns 2.
  - `grep -c "ItemPage.Link.Remove"` in `LinksView.xaml` returns 1.
  - `grep -c "RemoveAutomationName"` in `LinkRowViewModel.cs` returns 1.
  - `grep -c "RemoveAt"` in `LinkListTests.cs` returns 11.
  - `grep -c "IsReadOnly"` in `ItemPageRemoveLinkTests.cs` returns 2.
- No dialog or view of this plan contains the permanent ITEM deletion text (ArchitectureTests pass). Nothing here deletes a file. No package was added (T-5-SC).

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plan 05-17 can put `RemoveLinkDialogViewModel` (three choices) and `StagedDeletions` in front of `ConfirmOrdinaryRemovalAsync` inside the same `RemoveLinkCommand`.
- Plan 05-09 performs the staged deletion at Save.

## Self-Check: PASSED

- The key files exist on disk: `ItemPageRemoveLinkTests.cs`, `LinkList.cs`, `LinksView.xaml.cs` and this SUMMARY.
- The task commits `47366b0`, `6035894`, `7c89468` and `f29ef55` are all ancestors of HEAD on this branch.
- The working tree is clean apart from the pre-existing `.claude/settings.local.json`, which is not part of this plan.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-26*
