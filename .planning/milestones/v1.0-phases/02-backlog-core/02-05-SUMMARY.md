---
phase: 02-backlog-core
plan: 05
subsystem: ui
tags: [wpf, mvvm, archive, delete, dialog, snapshot-history, litedb-transaction, action-registry, architecture-test]

requires:
  - phase: 02-backlog-core
    provides: "02-01 BacklogService, DialogHost; 02-02 dialog-scoped keys (ActionKeyBindings.CreateScoped); 02-03 snapshot history (BacklogSnapshot, Restore, Record, Quote, ChangeHistory.Clear); 02-04 the card actions StackPanel and Card.Toggle"
provides:
  - BacklogService.Archive as a snapshot step ("Archive 'T'"): Status ARCHIVED, ArchivedDate today, LastModifiedDate untouched, ITEM leaves the ordering, Undo restores index and previous Status
  - BacklogService.DeletePermanently: record and id removed in one transaction, session history emptied after the commit, not an undoable step
  - ArchiveDeleteChoice (Cancel is the zero value) and ArchiveDeleteDialogView(Model) on the D-08 dialog host: row Cancel, Delete, Archive; Archive accent with initial focus, Delete neutral, Esc cancels
  - Card.ArchiveDelete circular archive-box button and BacklogPageViewModel.ArchiveOrDeleteAsync (dialog awaited before any write)
  - Style.Button.Neutral
  - Registry rows Backlog.ArchiveOrDelete and :Archive / :Delete / :Cancel, the dialog rows on Surface Backlog.ArchiveDialog
  - ArchitectureTests.ItemDeletion_HasExactlyOneUserPath (STORE-05)
affects: [02-06, 02-07, 02-08]

actuals:
  tokens: 12000
  tasks: 2
  commits: 3

tech-stack:
  added: []
  patterns:
    - "A permanent removal is a plain transaction followed by ChangeHistory.Clear after the commit; an undoable change is two BacklogSnapshots plus Record"
    - "A choice dialog completes with an enum whose zero value is the safe choice, so default and every dismissal are Cancel"
    - "Dialog Surface per dialog (Backlog.CaptureDialog, Backlog.ArchiveDialog) keeps Esc unique within a surface"
    - "A source-scanning ArchitectureTest pins the set of files that may call a destructive API"

key-files:
  created:
    - src/Todo2026.App/ViewModels/Dialogs/ArchiveDeleteDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/ArchiveDeleteDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/ArchiveDeleteDialogView.xaml.cs
    - tests/Todo2026.Tests/ArchiveDeleteDialogViewModelTests.cs
    - tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs
  modified:
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - src/Todo2026.App/ViewModels/BacklogCardViewModel.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.App/Views/BacklogCardView.xaml
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - tests/Todo2026.Tests/BacklogServiceTests.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
    - tests/Todo2026.Tests/ArchitectureTests.cs
    - tests/Todo2026.Tests/ActionRegistryConformanceTests.cs

key-decisions:
  - "Archive and DeletePermanently both read the ITEM inside the transaction that writes and refuse a missing ITEM (and, for Archive, an already ARCHIVED one) before writing anything"
  - "Archive returns nothing; the step description comes from the Title read in the same transaction"
  - "DeletePermanently clears the history only after the commit, so a failed Delete (read-only store, missing ITEM) keeps every step; the order commit, Clear, refresh is asserted by a test that reads the store from the history Changed event"
  - "BacklogPageViewModel contains the text DeletePermanently( exactly once (code, no comment spelling it), because the architecture test counts it"

patterns-established:
  - "The dialog is awaited before any service call; the page switches on the returned enum, with Cancel and the default arm doing nothing"
  - "Registry rows with an own dialog Surface: the dialog view adds the Esc binding through ActionKeyBindings.CreateScoped, never IsDefault or IsCancel"

requirements-completed: [BKLG-01, BKLG-06, BKLG-07, APP-07, STORE-05]

coverage:
  - id: D1
    description: "The circular archive-box button on a card opens an in-window dialog with Cancel, Delete (neutral) and Archive (accent, initial focus) and one line explaining Archive versus Delete"
    requirement: BKLG-01
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs#ArchiveHasInitialFocus_DeleteIsNotTheAccent"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs#ArchiveButton_ArchivesTheMiddleItem_AndUndoBringsItBack"
        status: pass
    human_judgment: true
    rationale: "The tests assert the order, the accent versus neutral background and logical focus; whether the neutral grey Delete and the one line read calmly and clearly is visual, and real keyboard focus needs an active window"
  - id: D2
    description: "Archive sets Status ARCHIVED and ArchivedDate today, keeps LastModifiedDate, removes the card without re-sorting the others, keeps the ITEM in the store, is one undoable step, and Undo restores index, previous Status (OPEN or SCHEDULED) and clears ArchivedDate"
    requirement: BKLG-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Archive_SetsStatusAndArchivedDate_KeepsLastModifiedDate"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Archive_MiddleItem_LeavesTheOthersInTheirOrder"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Archive_LastItem_LeavesAnEmptyOrdering"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#UndoArchive_RestoresIndexStatusAndClearsArchivedDate"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Archive_AlreadyArchived_Throws_AndChangesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#FailedArchive_LeavesStoreAndHistoryUnchanged"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Archive_DoesNotEmptyTheHistory_AndPushesOneStep"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#ArchiveChoice_RemovesTheCard_OthersKeepTheirOrder"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#ArchiveThenUndo_PutsTheCardBackAtItsIndex"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#FailedArchive_ShowsACalmNotice_AndChangesNothing"
        status: pass
    human_judgment: false
  - id: D3
    description: "Delete removes the ITEM record and its id from the ordering in one transaction with no further confirmation, appears on neither list, applies once, and then empties both history stacks (also right after an Undo, also when already empty); a failed Delete changes nothing and keeps every step; the commit happens before the history is emptied"
    requirement: BKLG-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Delete_RemovesTheItemAndItsId_OthersKeepTheirOrder"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Delete_OneOfTwoSameTitles_DeletesOnlyThatId"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Delete_LastItem_LeavesTheItemsCollectionEmpty"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Delete_EmptiesBothStacks_AlsoRightAfterAnUndo"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Delete_WithAnEmptyHistory_RaisesNoError"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Delete_CommitsBeforeTheHistoryIsEmptied"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Delete_MissingItem_Throws_AndChangesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#FailedDelete_KeepsStoreAndHistory"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#DeleteChoice_RemovesTheCard_AndEmptiesTheHistory"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#FailedDelete_ShowsACalmNotice"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs#DeleteButton_DeletesWithoutFurtherConfirmation_AndUndoIsDisabled"
        status: pass
    human_judgment: false
  - id: D4
    description: "Cancel, Esc, the default choice and the dialog being open delete and archive nothing; the store is unchanged while the dialog is open (no transaction spans the await)"
    requirement: BKLG-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#CancelChoice_ChangesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#DefaultChoice_DeletesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#WhileTheDialogIsOpen_TheStoreIsUnchanged"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveDeleteDialogViewModelTests.cs#DefaultResult_IsCancel"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs#Esc_CancelsTheDialog_AndChangesNothing"
        status: pass
    human_judgment: true
    rationale: "Dismissal by the application closing while the dialog is open is covered by design (nothing is written before the choice returns) rather than by a test that closes the window mid-dialog"
  - id: D5
    description: "Permanent deletion has exactly one path: only BacklogService calls ItemRepository.Delete, only the Delete branch of the page calls DeletePermanently (once); the Delete action has no shortcut and is not window-level; Esc uses a distinct Surface per dialog"
    requirement: STORE-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchitectureTests.cs#ItemDeletion_HasExactlyOneUserPath"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionRegistryConformanceTests.cs#DeleteChoice_HasNoShortcut_AndIsNotWindowLevel"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionRegistryConformanceTests.cs#DialogScopedEsc_UsesADistinctSurfacePerDialog"
        status: pass
    human_judgment: false
  - id: D6
    description: "Delete empties the session history so no Undo or Redo can overwrite later work; Archive never does"
    requirement: APP-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Delete_EmptiesBothStacks_AlsoRightAfterAnUndo"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Archive_DoesNotEmptyTheHistory_AndPushesOneStep"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs#DeleteButton_DeletesWithoutFurtherConfirmation_AndUndoIsDisabled"
        status: pass
    human_judgment: false

duration: 25min
completed: 2026-11-12
status: complete
plan_head_before: b4d9e4f0d2f91375a96a029a304fffa04c9b4228
plan_head_after: 3950a0fa27b34eb265cad68d3f62db323fc09fea
commits: 3
---

# Phase 2 Plan 5: Archive and Delete from the card through a three-choice dialog Summary

**A circular archive-box button on each card opens a Cancel / Delete / Archive dialog on the D-08 host: Archive (accent, initial focus) is one undoable snapshot step that keeps the ITEM as ARCHIVED, Delete (neutral) removes the record and its id in one transaction with no second question and then empties the session history, and a source-scanning architecture test pins deletion to that single path.**

## Performance

- **Duration:** about 25 min
- **Tasks:** 2 (Task 1 tracer, Task 2 TDD)
- **Commits:** 3 task commits (measured from the recorded base `b4d9e4f`)
- **Files modified:** 16 (1009 insertions)
- **Final test count:** 296 passed, 2 ignored (baseline 261 passed, 2 ignored; +35 tests). `scripts/verify.ps1` prints `VERIFY PASSED`; the build has 0 warnings.

## Accomplishments

- **Archive (Task 1, tracer):** `BacklogService.Archive(id)` reads the ITEM and the resolved ordering inside one transaction, refuses a missing or already ARCHIVED ITEM, writes `Restore(after, before)` (Status ARCHIVED, ArchivedDate today from the `TimeProvider`, ordering without the id, LastModifiedDate unchanged) and records `Archive 'T'` after the commit. Undo restores the whole `before` snapshot, so the card returns at its original index with its previous Status (OPEN or SCHEDULED) and ArchivedDate cleared.
- **Dialog and wiring (Task 1):** `ArchiveDeleteChoice { Cancel, Archive, Delete }` with Cancel as the zero value; `ArchiveDeleteDialogViewModel(itemTitle)`; the view (heading "Archive or delete?", the ITEM Title, the line "Archive keeps the ITEM on the ARCHIVE page. Delete removes it for good."); a typed template in `DialogOverlay.xaml`; `Card.ArchiveDelete` next to `Card.Toggle`; `BacklogPageViewModel.ArchiveOrDeleteAsync` awaits the dialog before any service call. No toast after Archive (D-17); a failure shows "The ITEM could not be archived ... Your data is unchanged."
- **Delete (Task 2):** `BacklogService.DeletePermanently(id)` removes the ITEM and its id from the ordering in one transaction, and only after the commit calls `history.Clear()`. The page handles the Delete choice (its only call site) with "The ITEM could not be deleted ... Your data is unchanged." on failure; a failed Delete keeps every history step.
- **D-10 hierarchy and keys (Task 2):** `Style.Button.Neutral` (`Brush.Separator` background, `Brush.TextPrimary` text, same metrics and rounded template as the other buttons); the row reads Cancel, Delete, Archive; the view focuses `ArchiveButton` on `Loaded` through a deferred `DispatcherPriority.Input` call; Esc is bound to `CancelCommand` through `ActionKeyBindings.CreateScoped(ActionRegistry.BacklogArchiveOrDeleteCancel, ...)`. No `IsDefault` or `IsCancel`.
- **Registry:** `Backlog.ArchiveOrDelete` (surface Backlog) and `:Archive`, `:Delete`, `:Cancel` on the own surface `Backlog.ArchiveDialog` (D-26); only Cancel has a shortcut (Esc); none is window-level. The §2.3 spec rows already exist, so `EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts` passes unchanged.
- **STORE-05:** `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` asserts that the files mentioning `ItemRepository` and calling `.Delete(` are exactly `BacklogService.cs` and `ItemRepository.cs`, and that `DeletePermanently(` appears only in `BacklogService.cs` and `BacklogPageViewModel.cs`, once in the latter.
- **Icon:** the existing `Icon.Archive` (Heroicons `archive-box`, already in `Icons.xaml` and `Icons.README.md` since the navigation menu) is reused; no new icon was added.

## Task Commits

1. **Task 1: Tracer, Archive from the card button and dialog as one undoable step** - `9d10d15` (feat). Tracer gate: the task `<verify>` passed (83 tests of the listed classes) and the full `scripts/verify.ps1` passed (279 tests) before commit; automated-only verify, so no human checkpoint.
2. **Task 2: Delete, history emptying, Cancel/Esc, D-10 hierarchy, STORE-05** (TDD)
   - RED - `d79a00f` (test)
   - GREEN - `3950a0f` (feat)

**Plan metadata:** the `docs(02-05)` commit that adds this SUMMARY follows.

## TDD Gate Compliance

- **Task 2 RED (`d79a00f`):** 14 target tests failed (84 passed) in `BacklogServiceTests`, `BacklogPageViewModelTests`, `ArchiveDeleteFlowTests`, `ArchitectureTests`: `Delete_RemovesTheItemAndItsId_OthersKeepTheirOrder`, `Delete_OneOfTwoSameTitles_DeletesOnlyThatId`, `Delete_LastItem_LeavesTheItemsCollectionEmpty`, `Delete_EmptiesBothStacks_AlsoRightAfterAnUndo`, `Delete_WithAnEmptyHistory_RaisesNoError`, `Delete_CommitsBeforeTheHistoryIsEmptied`, `Delete_MissingItem_Throws_AndChangesNothing`, `FailedDelete_KeepsStoreAndHistory`, `DeleteChoice_RemovesTheCard_AndEmptiesTheHistory`, `FailedDelete_ShowsACalmNotice`, `ArchiveHasInitialFocus_DeleteIsNotTheAccent`, `Esc_CancelsTheDialog_AndChangesNothing`, `DeleteButton_DeletesWithoutFurtherConfirmation_AndUndoIsDisabled`, `ItemDeletion_HasExactlyOneUserPath`. Command: `dotnet test --filter ...`, exit code non-zero. `semanticAssessment`: each failure was an `Assert` on the planned behavior (the ITEM still stored, the history not emptied, no notice raised, `DeletePermanently(` missing from the page) or a "No Button with automation id 'ArchiveDialog.Delete'" / focus-not-on-Archive failure for the not-yet-built Delete button, Esc binding and focus; no build, discovery or fixture fault. `gsd_run check tdd-red-evidence` was not run (no adapter for the MSTest console report, as in earlier plans); evidence assessed by hand.
- **Task 2 RED stub (compile only):** `BacklogService.DeletePermanently` that deleted nothing.
- **Task 2 passing at RED, by design:** `DefaultChoice_DeletesNothing`, `DeleteChoice_HasNoShortcut_AndIsNotWindowLevel`, `DialogScopedEsc_UsesADistinctSurfacePerDialog` (the registry and the safe default already existed from Task 1; they pin it and guard the GREEN change).
- **Task 2 GREEN (`3950a0f`):** all tests pass (296). No REFACTOR commit.
- Task 1 is a `tracer` task (not TDD): tests and implementation were committed together after the gate.

## Decisions Made

- `Archive` and `DeletePermanently` refuse a missing ITEM before writing, so a second Delete of the same id, or a Delete after the ITEM vanished behind the service, throws and changes nothing, history included.
- `Archive` returns `void` (the plan signature); the history description is built from the Title read in the same transaction.
- The Esc test presses the key on the focused element (the Archive button) and relies on the dialog view's registry-generated binding, matching how the capture dialog is tested.
- The real-composition tests create their ITEMs through `BacklogService` before the main window is resolved, so the BACKLOG page is built over the seeded store; the three Create steps stay in the history, which also lets the Delete test show Undo going from enabled to disabled.

## Decisions needing spec update

For the orchestrator to present as spec diffs after confirmation (nothing under `.specs/` was edited):

1. **D-26 / dialog surface (spec observation, minor).** The capture dialog and the Archive/Delete dialog both bind `Esc` for a `:Cancel` action whose id starts with the `Backlog.` prefix. The registry gives each dialog its own Surface (`Backlog.CaptureDialog`, `Backlog.ArchiveDialog`) so `Shortcuts_AreUniqueWithinASurface` holds; `ui-ux-specs.md` §2.3 lists both rows without a surface column, so the surface split is not stated there. Proposed: a sentence in §2 or §2.3 that dialog-scoped actions form their own surface per dialog. This was **not raised to the USER during execution** (no interactive channel); it is reported here.
2. **P2-12 Dialog texts and button order.** Heading "Archive or delete?", the ITEM Title, the line "Archive keeps the ITEM on the ARCHIVE page. Delete removes it for good.", and the row Cancel, Delete, Archive (left to right), Archive rightmost, accent, with initial focus. Touches `ui-ux-specs.md` §2.3 rows `Backlog.ArchiveOrDelete*` (Label cells are only Archive, Delete, Cancel) and `system-use-cases.md` *Delete or Archive ITEM* step 3.
3. **P2-13 `Style.Button.Neutral`.** `Color.Separator` background with `Color.TextPrimary` text, otherwise the metrics of the other buttons. Touches `ui-ux-specs.md` §1.7 (button styles; §2.3 only says "neutral (non-saturated)").
4. **Step description.** The Archive history step reads `Archive 'Title'` (same shape as P2-07). Touches `system-use-cases.md` *Undo Last Change* where steps are named.
5. **Archive on an already ARCHIVED ITEM is rejected** and Delete on a vanished ITEM is rejected, each with the calm notice "The ITEM could not be archived / deleted ... Your data is unchanged." Touches `system-use-cases.md` *Delete or Archive ITEM* (no alternate flow names this case). Wording of the two notices is new.
6. **Carried unchanged from 02-01..02-04:** P2-02..P2-11, D-17..D-20, D-23, `TimeProvider`.

No conflict between normative documents was found.

## Deviations from Plan

None - plan executed exactly as written. Small adaptations inside the plan's latitude:

- Tests added beyond the plan's list: `BacklogServiceTests.Delete_CommitsBeforeTheHistoryIsEmptied` (pins the commit, then Clear order of effects), `BacklogPageViewModelTests.FailedArchive_ShowsACalmNotice_AndChangesNothing`, and an assertion in `ArchiveHasInitialFocus_DeleteIsNotTheAccent` for the row order and the explaining line.
- `FailedDelete_KeepsStoreAndHistory` and `FailedDelete_ShowsACalmNotice` use a read-only store (as the failed-Create test does) with a pushed history step; the service test expects any `Exception` from the store rather than a specific LiteDB type.
- The Task 2 RED commit also changes `BacklogService.cs` (the compile-only stub), which the plan lists under Task 2 files.

## Issues Encountered

- The test runner is localized (Italian): the success line reads `Superato!` rather than `Passed!`; `VERIFY PASSED` is the locale-independent signal.
- `MSTEST0032` (always-true assertion) failed the first build on a `default(ArchiveDeleteChoice)` equality check; replaced by `Activator.CreateInstance` and `Enum.GetValues` reads. CA1861 was avoided with `static readonly` arrays.
- Bash commands that combined `cd` with git or `$(...)` were refused by the sandbox as too complex; plain separate commands worked.

## Interactive desktop

The Wpf tests ran in-process on the shared STA host and passed: dialog open from the card button, Archive and Undo, logical focus on Archive (keyboard focus is asserted only when the window is active), the accent versus neutral backgrounds, Esc, and Delete with Undo muted afterwards. They do not prove real OS input, the look of the neutral grey Delete beside the indigo Archive, or that the Archive button visibly shows its focus ring. The plan's `human-check` (Debug build with three ITEMs: dialog wording, Esc, Archive the middle card with no toast and Ctrl+Z, Delete with Undo muted) was not performed by the executor and stays open for UAT and the plan 02-08 smoke. The ARCHIVE page is not part of this plan, so an archived ITEM is visible only in the store until that page lists it.

## User Setup Required

None - no external service configuration required.

## Known Stubs

None. The RED-phase `DeletePermanently` stub was replaced in the GREEN commit.

## Threat Flags

None. Register items are mitigated as planned: T-2-16 by `DeletePermanently` having one call site (the Delete branch), the Cancel-first enum, no shortcut and no window-level binding (`ItemDeletion_HasExactlyOneUserPath`, `DefaultChoice_DeletesNothing`, `DeleteChoice_HasNoShortcut_AndIsNotWindowLevel`); T-2-17 by Archive being the accent primary with initial focus and Delete using `Style.Button.Neutral` (`ArchiveHasInitialFocus_DeleteIsNotTheAccent`); T-2-18 by `history.Clear()` right after the Delete commit and a failed Delete keeping the history (`Delete_EmptiesBothStacks_AlsoRightAfterAnUndo`, `FailedDelete_KeepsStoreAndHistory`); T-2-19 accepted; T-2-SC: no package was added.

## Next Phase Readiness

- Ready for 02-06 (Default order) and 02-07 (grip): the card actions `StackPanel` now holds two Buttons (Status, Archive/Delete); a grip `Thumb` must mark left-button-down handled like them. A history step built from two `BacklogSnapshot`s plus `Record(...)` remains the way to add an undoable change.
- The ARCHIVE page (a later plan or phase) will list ITEMs with Status ARCHIVED and `ArchivedDate`; Archive here only guarantees the data is kept. Phase 5 adds the managed-files choice (BKLG-08) in front of `DeletePermanently`; no guard code was added here.
- `scripts/smoke-phase1.ps1` was not touched (plan 02-08). REQUIREMENTS.md, STATE.md and ROADMAP.md were not touched (the orchestrator owns them; BKLG-01 is shared with other plans of the phase).

## Self-Check: PASSED

- Created files verified on disk: ArchiveDeleteDialogViewModel.cs, ArchiveDeleteDialogView.xaml, ArchiveDeleteDialogView.xaml.cs, ArchiveDeleteDialogViewModelTests.cs, ArchiveDeleteFlowTests.cs.
- Commits `9d10d15`, `d79a00f`, `3950a0f` are on the branch; `git rev-list --count` from the recorded base returns 3.
- Acceptance greps pass: `public void Archive` 1, `Backlog.ArchiveDialog` 3, `enum ArchiveDeleteChoice` 1, `Card.ArchiveDelete` 1, `ArchiveDeleteDialogViewModel` in DialogOverlay 1, `public void DeletePermanently` 1, `history.Clear()` 1, `DeletePermanently(` in the page 1, `Style.Button.Neutral` 1 in the dialog view and 1 in Buttons.xaml. `scripts/verify.ps1` prints `VERIFY PASSED` (296 passed, 2 ignored).

---
*Phase: 02-backlog-core*
*Completed: 2026-11-12*
