---
phase: 05-links-windows-integration
plan: 18
subsystem: ui
tags: [wpf, mvvm, links, managed-files, discard, close-item-page, async, tdd]

requires:
  - phase: 05-links-windows-integration (05-12)
    provides: "NewDocumentCommand, _createdFiles / CreatedFiles, TrySave empties the set"
  - phase: 05-links-windows-integration (05-09)
    provides: "ManagedFileStore.DeleteFiles -> FileLeftOnDisk(FileName, Cause), cause constants, the 'A file was left on disk' notice pattern"
provides:
  - "ConfirmLeaveAsync Discard branch deletes the page's created files through ManagedFileStore.DeleteFiles and empties the set (D-13, Close ITEM PAGE 2b.3)"
  - "Leftover notice after the page closed: 'A file was left on disk' / 'Files were left on disk', '<name>: <cause>' per file, then 'Your changes were discarded.' (2b.3a)"
  - "Pending page operations in ItemPageViewModel.Close.cs: TrackPendingOperation(Task), HasPendingOperations, WaitForPendingOperationsAsync; ConfirmLeaveAsync awaits them first"
  - "NewDocument.cs: steps 4-7 run as a tracked CreateAndLinkAsync(caption) after the caption dialog"
  - "MainWindow.OnClosing runs the leave flow when the page HasChanges OR HasPendingOperations"
affects: [05-13, 05-14, phase-5-verification]

actuals:
  tokens: 7500
  tasks: 3
  commits: 6

tech-stack:
  added: []
  patterns:
    - "A leave (page Close, window close) awaits the page's in-flight operations before evaluating unsaved changes, with ConfigureAwaitOptions.SuppressThrowing | ContinueOnCapturedContext (no UI-thread block, failures stay the operation's own)"
    - "A notice about a page that is closing is raised after the navigation, so it lands on the page the USER returns to"
    - "Tests drive an in-flight launch with a gated fake ITargetLauncher (TaskCompletionSource gates, 30 s cap); nothing is launched"

key-files:
  created: []
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.NewDocument.cs
    - src/Todo2026.App/Views/MainWindow.xaml.cs
    - tests/Todo2026.Tests/ItemPageCloseTests.cs

key-decisions:
  - "Discard deletes exactly _createdFiles (emptied by every successful Save), through ManagedFileStore.DeleteFiles; Close.cs deletes nothing itself and staged deletions are just dropped with the draft"
  - "The leftover notice is raised by CloseAsync after _navigator.CloseItem(); on the application close there is no page to return to, so it is not shown (open question below)"
  - "Orchestrator decision implemented: ConfirmLeaveAsync first awaits the in-flight New document (only the part after the caption dialog is tracked, so a leave never waits on a dialog the USER has open)"
  - "MainWindow also intercepts the window close when the page has a pending operation and no changes yet, otherwise the window path would bypass the wait"

patterns-established:
  - "Pending page operations: an async page operation that changes the draft after an await registers itself with TrackPendingOperation; 05-13's .eml Confirm can join the same list"

requirements-completed: [ITEM-20]

coverage:
  - id: D1
    description: "Tracer: after New document, Close then Discard deletes the created .docx, closes the page, writes nothing to the store and empties CreatedFiles"
    requirement: ITEM-20
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs#Tracer_NewDocumentThenDiscard_DeletesTheCreatedFile_ClosesAndWritesNothing"
        status: pass
    human_judgment: false
  - id: D2
    description: "2b.3a: a created file held open (FileShare.None) is left on disk; the page closes first, then one notice 'A file was left on disk' / 'Files were left on disk' names each file and ends 'Your changes were discarded.'"
    requirement: ITEM-20
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs#Discard_ACreatedFileHeldOpen_IsLeftOnDisk_ThePageCloses_AndTheNoticeNamesIt"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs#Discard_TwoCreatedFilesHeldOpen_AreNamedInOneNotice"
        status: pass
    human_judgment: false
  - id: D3
    description: "Edges: a file already gone gives no notice; a document saved with the ITEM is kept; empty set and no-changes close delete nothing; Cancel keeps file, draft and set; Undo deletes nothing; staged deletions are dropped and their files stay"
    requirement: ITEM-20
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs (Discard_ACreatedFileAlreadyGone_ProducesNoNotice, Discard_AfterASuccessfulSave_KeepsTheSavedDocument, Discard_WithNoCreatedFile_AndCloseWithoutChanges_DeleteNothing, Cancel_KeepsTheCreatedFile_AndTheDraft, Undo_NeverDeletesACreatedFile, Discard_DropsTheStagedDeletions_AndTheirFilesStayOnDisk)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Window-close path: ConfirmLeaveAsync with Discard deletes the created file the same way"
    requirement: ITEM-20
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs#TheWindowClosePath_Discard_DeletesTheCreatedFile"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageFlowTests.cs (ClosingTheWindow* rows, unchanged, still green)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Orchestrator decision: Close (page or window) while New document is still opening the note waits for it, then asks; Discard deletes the note; a failed launch closes without a dialog and leaves nothing"
    requirement: ITEM-20
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageCloseTests.cs (CloseWhileANewDocumentIsOpening_WaitsForIt_ThenDiscardDeletesIt, TheWindowClosePath_WhileANewDocumentIsOpening_WaitsForIt_ThenAsks, CloseWhileANewDocumentFailsToOpen_ClosesWithoutADialog_AndLeavesNothing)"
        status: pass
    human_judgment: false
  - id: D6
    description: "MainWindow.OnClosing intercepts the close for a page with a pending operation and no changes yet"
    requirement: ITEM-20
    verification: []
    human_judgment: true
    rationale: "A window-level test would need the real composition, whose launcher really starts Word; the condition is covered only by the VM-level HasPendingOperations test and code review. UAT: close the window right after 'New document' is confirmed"
  - id: D7
    description: "In the Debug build, New document, then Close with Discard removes the note from the Files folder; with the document still open in Word the page closes and the notice names the file"
    requirement: ITEM-20
    verification: []
    human_judgment: true
    rationale: "Plan human-check (end-of-phase UAT): tests never launch Word and use FileShare.None streams instead"

duration: 8min
completed: 2026-11-26
status: complete
plan_head_before: 6f778afa521408e36217895de6a620891ae3c02e
plan_head_after: 35a9144c374a5155c6cec0b24781def1f598106d
---

# Phase 5 Plan 18: Discard deletes the files created since the last save Summary

**Close ITEM PAGE with Discard now deletes the managed files the page created since the last successful Save (the New document notes), through `ManagedFileStore.DeleteFiles`, best effort. A file it cannot delete (Word holds it open) is named, after the page has closed, in one notice ending "Your changes were discarded.". A Close or window close while a New document is still being opened now waits for it first, so the note is linked and covered by the Save / Discard decision instead of being orphaned.**

## Performance

- **Duration:** about 8 min
- **Started:** 2026-11-26T13:18:38Z
- **Completed:** 2026-11-26T13:26:28Z
- **Tasks:** 3 (tracer, edges, and the orchestrator-decision row; all TDD: RED, then GREEN)
- **Files modified:** 4

## Accomplishments

- `ConfirmLeaveAsync`, Discard branch: `DiscardCreatedFiles()` calls `_files.DeleteFiles(_createdFiles)`, keeps the leftovers and empties the set. The comment explains why Discard deletes these files and nothing else:
  - a Save empties the set, so a file that a saved LINK references is never in it;
  - a USER's own file is never in it;
  - staged deletions are dropped with the draft (D-24);
  - `ManagedFileStore` re-checks containment and the final path (D-26).
- `CloseAsync` closes the page, then `ShowDiscardLeftovers()` shows one notice:
  - title "A file was left on disk", or "Files were left on disk" for more than one;
  - one "<name>: <cause>" per file, in creation order, then " Your changes were discarded.";
  - a missing file is not a leftover, so it gets no notice.
- Pending page operations (in `Close.cs`, generic for 05-13):
  - `TrackPendingOperation(Task)` registers an operation, and `HasPendingOperations` reports one in flight;
  - `WaitForPendingOperationsAsync` awaits them all without blocking the UI thread and without rethrowing (each operation shows its own notice);
  - `ConfirmLeaveAsync` awaits them first, only when there is one, so the existing synchronous behaviour is unchanged.
- `NewDocument.cs`: after the caption dialog, steps 4 to 7 run as `CreateAndLinkAsync(caption)`, wrapped in `TrackPendingOperation`. The dialog itself is not tracked, so a leave never waits on a dialog the USER has open.
- `MainWindow.OnClosing` now also intercepts the window close when the page has a pending operation (and maybe no change yet). The window path then goes through the same wait.

## Task Commits

1. **Task 1 (tracer): New document, then Discard, deletes the .docx.** RED `50c923c` (test), GREEN `2f66585` (feat).
   - Tracer feedback gate: interactive run, `human_verify_mode` end-of-phase, `<verify>` automated only. The verify filter passed on the committed code (29/30 plus one WPF focus flake, `DialogOverlayTests.EnterCreate_FocusLandsOnTheItemPageClose`, which passed alone and in the next run), so I went on.
2. **Task 2: leftovers and every Discard edge.** RED `3e9f1b5` (test), GREEN `cf2de76` (feat).
3. **Orchestrator row: a leave waits for a New document in flight.** RED `2c63711` (test + compile-only skeleton), GREEN `35a9144` (feat).

**Plan metadata:** this SUMMARY commit (docs).

## Files Created/Modified

- `src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs`:
  - the Discard cleanup;
  - the leftover notice after the close;
  - the pending-operations helper and the wait in `ConfirmLeaveAsync`.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.NewDocument.cs` (orchestrator-authorized): the post-dialog steps are extracted into a tracked `CreateAndLinkAsync`, with no change of behaviour.
- `src/Todo2026.App/Views/MainWindow.xaml.cs` (deviation 1): the close condition is now `HasChanges || HasPendingOperations`.
- `tests/Todo2026.Tests/ItemPageCloseTests.cs`: 13 new rows, a `CreateDocumentAsync` helper, a `GatedLauncher` fake and a page factory over a custom opener.

## Decisions Made

- **What Discard deletes.** Exactly `_createdFiles`, the set of 05-12 that every successful Save empties. That is the plan's prohibition: no other file is ever deleted. Staged deletions are not processed on Discard; they disappear with the draft.
- **When the notice appears.** After `_navigator.CloseItem()`, so it is on the page the USER returns to (ordering edge). The notification center is global, so the notice survives the navigation.
- **No notice on the application close.** `MainWindow` calls `ConfirmLeaveAsync` and then the application exits, so there is no page to show a notice on. The files are still deleted the same way. A file held open at that moment stays on disk without a notice. This is open question 3 below.
- **Only the post-dialog part is waited for.** If the wait included the caption dialog, a leave would wait on a dialog the USER has open. Closing with the caption dialog open keeps its existing behaviour: the dialog is cancelled, and nothing has been created yet.
- **The wait helper is generic.** It is a list of tasks, not a flag tied to New document, so 05-13's `.eml` Confirm can call `TrackPendingOperation` too. I did not edit any 05-13 file.

## Decisions needing spec write-back

These need your confirmation and a version bump. I did not edit `.specs/`.

1. **system-use-cases, *Close ITEM PAGE* (orchestrator decision, new precondition step):**
   ```diff
     1. The USER asks to close the ITEM PAGE (or the application).
   + 1a. If the SYSTEM is still creating a document for the ITEM (New document: the file is being written or opened), it
   +     finishes that first. The document is then linked in the draft and counts as created since the last save; if
   +     creating it failed, nothing was added. The flow then continues with the check for unsaved changes.
   ```
   The bump is system-use-cases, minor.
2. **system-use-cases, *Close ITEM PAGE* 2b.3 (precision):**
   ```diff
   - <current 2b.3 text: Discard deletes the managed files created since the last save>
   + 2b.3. Discard: the SYSTEM deletes the managed files created on the ITEM PAGE since the last save (a file already gone
   +       is ignored), then closes the page without saving. Files marked for deletion with "Delete file and remove link"
   +       are not deleted: the marking is discarded with the other changes.
   ```
3. **ui-ux-specs 1.11, Failure notices (the plan's write-back item; Claude's discretion on wording):**
   ```diff
   + A created file left on disk after Discard: the title "A file was left on disk" ("Files were left on disk" for more
   + than one), the text "<file name>: <cause>" for each file in the order they were created, then "Your changes were
   + discarded." It appears after the ITEM PAGE has closed, on the page the USER returns to. The causes are those of the
   + Save notice ("The file is open in another program.", "The file is read-only.", "Todo2026 has no permission to delete
   + the file.", "It is outside the managed files folder.").
   ```
   The bump is ui-ux-specs, minor.
4. **Question (application close, 2b.3a):** when the USER closes the whole application with Discard and a created file is held open, the file stays on disk and no notice is shown, because the window is gone. Options:
   - accept this, and add a sentence to 2b.3a ("When the application is closing, the file is left on disk without a notice.");
   - or keep the window open and show the notice. This contradicts the USER's close request, and I do not recommend it.

## Deviations from Plan

### Orchestrator-authorized scope

**A. Close waits for an in-flight New document** (it resolves the open concern of 05-12-SUMMARY).
- It is implemented as the orchestrator described: an extra RED, then GREEN, row in `ItemPageCloseTests`, and the helper in `Close.cs`.
- `ItemPageViewModel.NewDocument.cs` was edited, as authorized, to track the operation.
- Commits: `2c63711`, `35a9144`.

### Auto-fixed Issues

**1. [Rule 2 - Missing Critical] The window close bypassed the wait when the page had no change yet**
- **Found during:** the orchestrator row.
- **Issue:** `MainWindow.OnClosing` intercepted the close only for `HasChanges: true`. While the first New document of a page is opening, the draft has no change yet, so the application would close at once. The note would then be created, and possibly opened, with no LINK: the orphan the orchestrator decision is meant to prevent. The decision said "works for both the page Close and the window-close path because both go through ConfirmLeaveAsync", but the window path only reaches `ConfirmLeaveAsync` when there are changes.
- **Fix:** the condition is now `page.HasChanges || page.HasPendingOperations`, with the comment updated. `MainWindow.xaml.cs` is in neither this plan's file list nor 05-13's.
- **Files modified:** `src/Todo2026.App/Views/MainWindow.xaml.cs`
- **Verification:** the VM-level `TheWindowClosePath_WhileANewDocumentIsOpening_WaitsForIt_ThenAsks` asserts `HasPendingOperations` during the launch. The existing `ItemPageFlowTests` `ClosingTheWindow*` rows still pass. A window-level test is not possible without a real launch (coverage D6, UAT).
- **Committed in:** `35a9144`

**2. [Rule 3 - Blocking] The RED skeleton tripped CA1822**
- **Found during:** the orchestrator row (RED).
- **Issue:** `HasPendingOperations => false` was "can be static", which is a build error.
- **Fix:** the skeleton read an instance field. GREEN replaced it.
- **Committed in:** `2c63711`

---

**Total deviations:** 1 orchestrator-authorized scope addition, 2 auto-fixed (1 missing critical, 1 blocking).
**Impact on plan:** every acceptance criterion holds. The only file touched outside the declared list is `MainWindow.xaml.cs`, with a one-line condition change.

## Issues Encountered

- **WPF focus flakes (known class).**
  - The first RED and GREEN runs of the Task 1 filter included `DialogOverlayTests.EnterCreate_FocusLandsOnTheItemPageClose`, because "ItemPageClose" also matches it. It failed once and passed when run alone.
  - The first `verify.ps1` run had 3 failures in WPF keyboard/focus tests (for example `KeyboardFlowTests.LoadedAndSavedText_HasNoNativeUndo`: "Page.Item" not found after a keyboard create). None of them touch this plan's code, and the parallel 05-13 executor shared the desktop.
  - The immediate rerun printed **VERIFY PASSED** (1712 passed, 2 ignored, 0 failed).
- **Bash tool restriction.** One heredoc-driven edit was refused by the worktree guard, so I made the same edits with the Edit tool. One `sed` that added a count assertion also matched an existing test; I removed that line again before the RED commit.
- **Stability of the threaded rows.** I ran `ItemPageCloseTests` 5 times in a row: 24/24 each time.

## TDD Gate Compliance

Each task has a `test(05-18)` RED commit followed by a `feat(05-18)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED (`50c923c`).** The tracer failed on its planned assertion: "Discard deletes the document created since the last save", `File.Exists` was true.
- **Task 2 RED (`3e9f1b5`).** The two leftover rows failed on "one notice names the files left on disk" (0 notices).
  - The other 7 rows passed on the Task 1 code by design; they are characterisation tests: already gone, saved kept, empty set, Cancel, window path, Undo, staged deletions.
- **Orchestrator row RED (`2c63711`).** All 3 rows failed on their planned assertions:
  - "the page does not close while the document is being created" (it closed at once);
  - "the window close must not let the page go now" (`HasPendingOperations` false);
  - "the page waits for the document".
- **GREEN.**
  - `2f66585`: plan filter passed.
  - `cf2de76`: Task 2 filter 51/51.
  - `35a9144`: 62/62 (the Task 2 filter plus `ItemPageFlowTests`).
  - Then `verify.ps1` printed VERIFY PASSED.
- **RED-evidence classifier:** not run. MSTest console output (Italian locale) is not a supported format, and a JUnit logger would need a NuGet install, which is excluded. I checked by hand that each target test ran and failed on its planned assertion, as 05-09 and 05-12 did.

## Known Stubs

None.

## Threat Flags

None beyond the plan's threat model:
- T-5-44 is mitigated: only `_createdFiles` is deleted, `DeleteFiles` re-checks containment, and `Discard_AfterASuccessfulSave_KeepsTheSavedDocument` passes.
- T-5-45 is mitigated: the page closes anyway, and the notice names the file.
- T-5-SC: no package was added.

The wait adds no new surface. It awaits the page's own tasks and changes no file.

## User Setup Required

None.

## Next Phase Readiness

- ROADMAP Phase 5 success criterion 5, first part, is met in code: discarding on close deletes the managed files created since the last save, and a file that cannot be deleted is reported. The Word check is a UAT item (D7).
- **Plan 05-13 / its merge:** an `.eml` Confirm that changes the draft after an await should run as `await TrackPendingOperation(...)`, so a leave waits for it as well. Its created `.eml` files join `_createdFiles` and are deleted on Discard with no further change.
- **UAT addition (D6):** confirm New document and close the application window at once. The window should stay open until the note is linked, then ask; Discard removes the note.

## Self-Check: PASSED

- Modified files exist: `ItemPageViewModel.Close.cs`, `ItemPageViewModel.NewDocument.cs`, `MainWindow.xaml.cs`, `ItemPageCloseTests.cs`.
- Commits `50c923c`, `2f66585`, `3e9f1b5`, `cf2de76`, `2c63711` and `35a9144` are on HEAD (`git rev-list --count 6f778af..HEAD` = 6).
- Task 1 acceptance in `Close.cs`:
  - `_createdFiles`: 3;
  - `DeleteFiles`: 1;
  - `ItemRepository`: 0;
  - the filtered run passed.
- Task 2 acceptance:
  - `Your changes were discarded.` in `Close.cs`: 1;
  - `FileShare.None` in `ItemPageCloseTests.cs`: 3;
  - `verify.ps1` printed VERIFY PASSED.
- `SafetyScanTests.ForbiddenApis` names in `Close.cs`: 0.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-26*
