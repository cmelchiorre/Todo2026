---
phase: 06-archive-settings-completion
plan: 10
subsystem: settings
tags: [wpf, mvvm, litedb, data-path, move, rollback, busy-dialog]

requires:
  - phase: 06-07
    provides: AppReloader (Reload, SwitchDataPath), DataPathChange.TryPrepareTarget / RemoveCreatedFolder, SettingsFile.Replace, Settings.ChangeDataPath field binding
provides:
  - StoreFile.LogFileName, StoreFile.IsReadableCopy(string)
  - DataPathChange.CheckTarget(current, target, currentAvailable) with SameFolderCause, InsideCause, HoldsDataCause
  - Services/DataPathMover (Copy, Verify, Rollback, DeleteOld, MoveCopy, DataPathMoveException, AfterCopyForTests)
  - AppReloader.MoveDataPathAsync(DataPathTarget) with the 5a rollback
  - BusyDialogViewModel + BusyDialogView (automation ids BusyDialog.Heading, BusyDialog.Message) in the DialogOverlay
  - The Move / Cancel confirmation in SettingsPageViewModel (ChangeDataPathCommand is now async and enabled in both states)
  - MainWindow.OnClosing busy guard
affects: [06-12 export busy state and close guard, 06-14 no-data branch 3a, settings-write failure, leftovers notice, fault matrix]

actuals:
  tokens: 16000
  tasks: 3
  commits: 7
plan_head_before: a0a63aa1ee9393e4ac8dc28eceaeb61695069109
plan_head_after: db7e642b4096ef56f9f341afc263e342256b3c2c

tech-stack:
  added: []
  patterns:
    - "Move = copy with a read stream into a FileMode.CreateNew target, record each created file after its open succeeded and each created folder after it was created; rollback deletes exactly that list"
    - "Long work behind a non-cancellable BusyDialogViewModel on the current root, shown without awaiting and finished in finally"
    - "Window tests of async commands pump the WPF dispatcher until a completion flag (PumpUntil)"

key-files:
  created:
    - src/Todo2026.App/Services/DataPathMover.cs
    - src/Todo2026.App/ViewModels/Dialogs/BusyDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/BusyDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/BusyDialogView.xaml.cs
    - tests/Todo2026.Tests/DataPathMoverTests.cs
    - tests/Todo2026.Tests/DataPathMoveFlowTests.cs
  modified:
    - src/Todo2026.Core/Storage/StoreFile.cs
    - src/Todo2026.Core/Settings/DataPathChange.cs
    - src/Todo2026.App/AppReloader.cs
    - src/Todo2026.App/ViewModels/SettingsPageViewModel.cs
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - src/Todo2026.App/Views/MainWindow.xaml.cs
    - tests/Todo2026.Tests/DataPathChangeTests.cs
    - tests/Todo2026.Tests/StoreFileTests.cs

key-decisions:
  - "A created target file is recorded only after its FileMode.CreateNew open succeeded, not before. If it were recorded first, a CreateNew that fails because the file already exists would put a file the move did not create on the rollback list."
  - "MoveDataPathAsync catches every failure of copy, verification and the settings write (not only DataPathMoveException) and rolls back. A settings.yaml write failure is therefore already all-or-nothing here; plan 06-14 still owns its notice wording and the fault matrix."
  - "The 5a detail is '<Cause>. Your data is unchanged.' with a period added only when the cause does not end with one, because StoreFailure texts are full sentences."
  - "BusyDialogViewModel overrides CancelCommand with a never-executable command, so even the generic 'cancel the open dialog' path of the ITEM PAGE close cannot end it."
  - "The busy dialog view takes programmatic focus but is not a Tab stop and draws no focus rectangle (ui-ux-specs 1.10)."
  - "AfterCopyForTests is a public static settable seam, documented as test-only. The plan asked for an internal one, but the App assembly has no InternalsVisibleTo, and adding one would mean editing the csproj, which is outside files_modified."
  - "Notices on screen at the moment of a move are dropped with the old root (RESEARCH A4, USER mandate); only the move's own notice is posted to the new root."

patterns-established:
  - "MoveDataPathAsync is the only runtime path that moves data; plan 06-14 extends it (3a, leftovers notice from DeleteOld's return value)"

requirements-completed: [SETT-02, SETT-03]

coverage:
  - id: D1
    description: "Tracer: on an available Data Path holding ITEMs, a TAG and a managed file, the USER types an empty folder and clicks Change. The dialog 'Move data?' appears; Move shows 'Move data' / 'Moving data…'. The app then reloads in the same window with SETTINGS active, settings.yaml names the new folder, BACKLOG order, TAG and managed file are read from the new folder, the old store and Files tree are gone, and the session history is empty."
    requirement: SETT-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#Tracer_AvailableDataPath_ChangeThenMove_MovesTheData_AndReloadsInTheSameWindow"
        status: pass
    human_judgment: false
  - id: D2
    description: "D-27 copy/verify/delete: the copy uses streams into CreateNew targets and tracks what it creates, the verification compares file set and sizes and opens the copied store read-only, DeleteOld removes only the store, log and Files tree"
    requirement: SETT-02
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DataPathMoverTests.cs (4 rows)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/StoreFileTests.cs#IsReadableCopy_* (3 rows)"
        status: pass
    human_judgment: false
  - id: D3
    description: "D-25 2b/2c: same folder (case, trailing separator), inside, store/log/Files in the target are refused; parent and prefix sibling are accepted; 2b also in the unavailable state; the refusal notice is shown, settings.yaml is byte-identical, and a created folder is removed"
    requirement: SETT-03
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DataPathChangeTests.cs#CheckTarget_* (10 rows)"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#Change_ToTheCurrentDataPath_IsRefused_AndChangesNothing, Change_ToAFolderInsideTheCurrentDataPath_*, Change_ToAFolderWithDataOfTodo2026_*, Switch_OfAnUnavailableDataPath_ToTheSameFolder_*"
        status: pass
    human_judgment: false
  - id: D4
    description: "4a Cancel: nothing moves, the field shows the current path again, and the folder is removed only if this run created it"
    requirement: SETT-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#Cancel_OnMoveData_* (2 rows)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Pitfalls 13/18: Esc does not dismiss the busy dialog, and the window close is cancelled while it is open"
    requirement: SETT-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#WhileTheBusyDialogIsOpen_TheWindowCannotBeClosed_AndEscapeDoesNothing"
        status: pass
    human_judgment: false
  - id: D6
    description: "5a: a locked managed file or a failed verification rolls back the target to its snapshot, keeps settings.yaml and the old data, reloads on the old path and shows 'The data could not be moved' … 'Your data is unchanged.'"
    requirement: SETT-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#Move_WhenAFileIsLocked_*, Move_WhenTheVerificationFails_*"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DataPathMoverTests.cs#Copy_OfALockedFile_Throws_WithThePartialCopy_AndRollbackRestoresTheTarget"
        status: pass
    human_judgment: false
  - id: D7
    description: "Real-app check (end of phase, Debug build, sandbox APPDATA): type a new folder, press Enter, read 'Move data?', choose Move. 'Moving data…' shows, the window stays in place, SETTINGS stays active, the BACKLOG lists the ITEMs, and settings.yaml names the new folder."
    verification: []
    human_judgment: true
    rationale: "Human-check of Task 3. The visual busy state and the real window position need a person on the real app."

duration: 20min
completed: 2026-12-01
status: complete
---

# Phase 6 Plan 10: Data Path Move Summary

**The USER can move an available Data Path that holds data to an empty folder in one confirmed step: "Move data?" leads to a busy dialog, then a stream copy into `CreateNew` targets, verification of file set, sizes and a read-only open of the copied store, `settings.yaml`, a reload in the same window, and deletion of the old data by explicit paths. A target that is the same folder, a folder inside it, or a folder that already holds Todo2026 data is refused. A failed copy or verification is rolled back to exactly the state before the move.**

## Performance

- **Duration:** about 20 min
- **Started:** 2026-12-01T17:00:54Z
- **Completed:** 2026-12-01T17:20:55Z
- **Tasks:** 3 (all complete)
- **Files modified:** 14 (6 created, 8 modified; 4 of them tests)

## Accomplishments

- `DataPathMover` (D-27):
  - `Copy` reads `Todo2026.db`, `Todo2026-log.db` (when present) and the `Files` tree through `File.OpenRead` → `FileMode.CreateNew` streams. It records each created file and folder, so a failure at any point gives a `Partial` that lists exactly what the move created.
  - `Verify` checks that the copy has the same relative file set as the source, with equal sizes, and that `StoreFile.IsReadableCopy` accepts the copied store.
  - `Rollback` deletes the created files, then the created folders deepest first, and only while they are empty.
  - `DeleteOld` deletes only the store, its log and the Files tree, then the emptied folders of that tree. It returns the files it could not delete; 06-14 turns that list into the leftovers notice.
- `StoreFile.LogFileName` and `StoreFile.IsReadableCopy`: a read-only Direct open with the store's own collation and mapper that checks the schema version and counts the items. The file timestamp stays the same, and `StoreFile.cs` remains the only place that constructs a `LiteDatabase`.
- `AppReloader.MoveDataPathAsync`, in order:
  1. Shows the busy dialog on the current root.
  2. Disposes the provider, then the database.
  3. Runs `Copy` and `Verify` on the thread pool.
  4. Writes `settings.yaml`.
  5. Reloads with SETTINGS active.
  6. Runs `DeleteOld`.

  Any failure in steps 3-4 rolls back, removes the folder the 2a preparation created, and reloads on the unchanged `settings.yaml` with the notice "The data could not be moved", "<cause>. Your data is unchanged.". That notice goes to the new root.
- `DataPathChange.CheckTarget` (D-25):
  - 2b applies in both states: full paths, ordinal ignoring case, trailing separators trimmed, and "inside" requires a separator after the current path.
  - 2c applies only while the Data Path is available: a target holding the store, the log sidecar or a `Files` folder is refused.
- `SettingsPageViewModel`:
  - Change is enabled in both states (D-24).
  - `CheckTarget` runs after `TryPrepareTarget` for the move and for the switch.
  - "Move data?" / "Todo2026 will move all its data from <old> to <new>." / Cancel, Move (primary, initial focus).
  - Cancel removes only the folder this run created and puts the current path back into the field.
- `BusyDialogViewModel` / `BusyDialogView`: no buttons, no key bindings, a never-executable `CancelCommand`, completed only by `Finish()`. While it is open, `MainWindow.OnClosing` cancels any close.

## Task Commits

1. **Task 1 (tracer): move an available Data Path, reload in the same window**: `e4fcc23` (test, RED), `bd24c08` (feat, GREEN)
2. **Task 2: 2b/2c refusals, Cancel, close guard**: `36ac589` (test, RED), `aabf35b` (feat, GREEN), `09cc427` (refactor: comment rewording so "Move data?" appears once, as the acceptance criterion requires)
3. **Task 3: all-or-nothing rollback of copy and verification failures**: `77b79d9` (test, RED), `db7e642` (feat, GREEN)

## TDD Gate Compliance

- **Task 1, RED (`e4fcc23`):** 5 tests failed on their planned assertions against compile-only skeletons.
  - The tracer failed on `Assert.IsTrue(change.IsEnabled)`.
  - The mover rows failed on the count and existence assertions.
  - `IsReadableCopy` failed on `Assert.IsTrue`.
  - The MSTest console output is not a format `tdd-red-evidence` classifies, so this assessment is semantic only.
- **Task 2, RED (`36ac589`):** all 14 new rows failed on assertions: `CheckTarget` returned null, no refusal was shown (`Dialogs.IsOpen`), the field was not reset, and the close was not cancelled (`PresentationSource` was null).
- **Task 3, RED (`77b79d9`):** both window rows failed on `Assert.IsNull(escaped)`, because the move failure escaped unhandled.
  - The mover row `Copy_OfALockedFile_*` was green from the start. Copy and Rollback were already built in Task 1, as the plan placed them, so that row is regression evidence, not RED.
- **GREEN:** every `feat` commit follows its `test` commit. There is one `refactor` commit.
- **Tracer gate:** the run is interactive with `human_verify_mode` set to end-of-phase, and the tracer's `<verify>` is automated only. The filtered run was green (29/29) before expansion.

## Files Created/Modified

- `src/Todo2026.App/Services/DataPathMover.cs`: copy, verify, rollback, old-data deletion, `MoveCopy`, `DataPathMoveException`, `AfterCopyForTests`.
- `src/Todo2026.Core/Storage/StoreFile.cs`: `LogFileName`, `IsReadableCopy`.
- `src/Todo2026.Core/Settings/DataPathChange.cs`: `CheckTarget` and its three causes.
- `src/Todo2026.App/AppReloader.cs`: `MoveDataPathAsync` with the 5a rollback.
- `src/Todo2026.App/ViewModels/SettingsPageViewModel.cs`: async `ChangeDataPath`, the confirmation, Cancel (4a), 2b/2c refusals.
- `src/Todo2026.App/ViewModels/Dialogs/BusyDialogViewModel.cs`, `Views/Dialogs/BusyDialogView.xaml(.cs)`, `Views/DialogOverlay.xaml`: the busy dialog.
- `src/Todo2026.App/Views/MainWindow.xaml.cs`: the busy close guard.
- Tests: `DataPathMoverTests` (4), `DataPathMoveFlowTests` (10), and new rows in `DataPathChangeTests` (10) and `StoreFileTests` (3).

## Decisions Made

See the `key-decisions` list in the front matter. The planned discretion items were applied as written:
- The busy state is a dialog on the current root's host.
- The three refusal causes are used.
- 2b applies in the unavailable state too.

## Decisions needing spec write-back

These go to the 06-26 batch; the exact wording is proposed.

1. **system-use-cases *Change Data Path* 2c:** after "The new folder already contains data of the application", add: "(a `Todo2026.db`, its `Todo2026-log.db` or a `Files` folder; other files do not count and are never touched)". This is RESEARCH candidate 5.
2. **system-use-cases *Change Data Path* 4a:** replace with "4a. The USER selects Cancel or dismisses the dialog: the SYSTEM closes the dialog, moves nothing, and keeps the current Data Path; the field shows the current path again. A folder that step 2 created for the new path is removed again while it is empty." This is RESEARCH candidate 7.
3. **system-use-cases *Change Data Path* 2b:** add "Paths are compared in full, ignoring letter case and trailing separators; 2b applies also when the current Data Path is unavailable (3b)."
4. **system-use-cases *Change Data Path* 5a:** add "The failure may occur while copying or while verifying the copy; the new Data Path is written to `settings.yaml` only after the copy is verified."
5. **ui-ux-specs 1.11 Dialogs:**
   - Add "Move data?" — "Todo2026 will move all its data from <old> to <new>." — Cancel, Move (primary, initial focus).
   - Add the busy dialog "Move data" / "Moving data…": no buttons, Esc does nothing, closing the window is refused while it is shown (D-27).
6. **ui-ux-specs 1.11 Failure notices:**
   - Add "The Data Path was not changed" with the causes "The new folder is the current Data Path.", "The new folder is inside the current Data Path.", "The new folder already contains data of Todo2026." (D-25).
   - Add "The data could not be moved" + cause + "Your data is unchanged." (D-27).
7. **(Informational, USER mandate A4)** Notices on screen when a move starts are dropped with the old root.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A target file is recorded after its CreateNew open, not before**
- **Found during:** Task 1
- **Issue:** The plan says "recording the target before writing". Recording it before the `CreateNew` open would put a pre-existing file on the rollback list whenever `CreateNew` fails on it, and the rollback would then delete it. That breaks the prohibition "MUST NOT delete a file the move did not create".
- **Fix:** The file is recorded right after the open succeeds and before any byte is written.
- **Files modified:** `src/Todo2026.App/Services/DataPathMover.cs`
- **Committed in:** `bd24c08`

**2. [Rule 3 - Blocking] The test seam is public**
- **Found during:** Task 3
- **Issue:** The App assembly has no `InternalsVisibleTo`, so an `internal` hook is unreachable from the tests. The plan allowed "an equivalent seam".
- **Fix:** `public static Action<MoveCopy>? AfterCopyForTests { get; set; }`, documented as test-only and null in production. Tests reset it in `finally`, and the suite does not run in parallel (`DoNotParallelize`).
- **Committed in:** `bd24c08`

**3. [Rule 2 - Missing critical] No double period in the 5a detail**
- **Found during:** Task 3
- **Issue:** `Capitalized(cause) + ". Your data is unchanged."` would print ".." after `StoreFailure` sentences.
- **Fix:** `UnchangedDetail` adds the period only when the cause lacks one. A test asserts there is no "..".
- **Committed in:** `db7e642`

**4. [Test design] The old-folder snapshot in the 5a window rows excludes the two store files**
- **Issue:** Closing and reopening the old store (dispose, then the rollback reload) checkpoints LiteDB, so `Todo2026.db` and its log change size and time even though no data changed.
- **Fix:** The snapshot excludes these two files. The rows compare the store's content instead (BACKLOG titles and order through the reopened store), plus the managed file's bytes.

**5. [Test design] The Verify row of DataPathMoverTests uses a folder without a log**
- **Issue:** The copy row includes a stray 5-byte `Todo2026-log.db` to prove it is copied. That file is not a valid LiteDB log, and a verification open next to it is not a meaningful check.
- **Fix:** The verification row seeds a store whose log has been checkpointed, which is the state the move produces after disposing the database.

**Total deviations:** 3 auto-fixed (1 bug, 1 blocking, 1 missing critical) plus 2 test-design notes.
**Impact on plan:** All changes stay inside files_modified, and none adds scope.

## Issues Encountered

- **The full gate did not print `VERIFY PASSED` in this environment.** I ran `scripts/verify.ps1` three times while the parallel executors of 06-08 and 06-09 were running suites. The build and the earlier stages passed each time. Each run failed 2-7 different keyboard/focus tests and passed the other ~2035. Every failed test passed when rerun alone:
  - Run 1: `EscInTheDialog_CancelsTheDialog_AndStaysOnTheBacklog`, `Esc_CancelsTheDialog_AndChangesNothing`, `ANonMatchingFilter_*`, `EnterInTheNameField_*`
  - Run 2: `WhileFiltered_*`, `EnterCreate_FocusLandsOnTheItemPageClose`, `ClosingTheWindow_FromAViewedItem_ClosesAtOnce`, `ViewedPage_UpAndDown_*`, `CtrlS_*`, `CtrlT_*`, `NoFocusableElement_*`
  - Run 3: `Esc_WithTheListOpen_*`, `Reopening_ShowsTheGivenSelectionAgain`

  None of these tests touches a file of this plan. This is the known focus/foreground flake class. The orchestrator should rerun `scripts/verify.ps1` after the wave merges, on an idle desktop.

## User Setup Required

None.

## Next Phase Readiness

- 06-12 can extend the `OnClosing` busy guard to the export's busy state.
- 06-14 can add, on top of `MoveDataPathAsync`:
  - 3a: skip the confirmation for a Data Path with no data.
  - The leftovers notice, from `DeleteOld`'s return value.
  - Its own settings-write failure notice; the rollback is already in place.
  - The fault matrix.

## Self-Check: PASSED

- All six created files exist on disk.
- The seven commits `e4fcc23`, `bd24c08`, `36ac589`, `aabf35b`, `09cc427`, `77b79d9` and `db7e642` are ancestors of HEAD (`git rev-list --count a0a63aa..HEAD` = 7).
- Acceptance greps: `IsReadableCopy` 1, `FileMode.CreateNew` 2, `Directory.Move`/`File.Copy(` in code lines 0, `BusyDialogViewModel` in DialogOverlay 1, `public static string? CheckTarget` 1, `BusyDialogViewModel` in MainWindow 1, "Move data?" 1, "The data could not be moved" 1, `Rollback` in AppReloader 1.
- Filtered verify runs of all three tasks: 0 failed (29, 71 and 14 tests). The full gate is as described under Issues Encountered.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-12-01*
