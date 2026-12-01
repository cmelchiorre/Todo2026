---
phase: 06-archive-settings-completion
plan: 14
subsystem: settings
tags: [wpf, mvvm, litedb, data-path, move, rollback, fault-injection]

requires:
  - phase: 06-10
    provides: AppReloader.MoveDataPathAsync with the 5a rollback, DataPathMover (Copy, Verify, Rollback, DeleteOld, AfterCopyForTests), DataPathChange.CheckTarget, the Move confirmation
provides:
  - DataPathChange.HoldsData(int itemCount, int tagCount, string dataPath) (D-26)
  - AppReloader.CurrentHoldsData() and AppReloader.ChangeToEmptyLocation(DataPathTarget) (3a)
  - DataPathMover.RemoveEmptyStore(string) (best-effort removal of the empty old store)
  - The 3a branch of SettingsPageViewModel.ChangeDataPathAsync (no confirmation for a Data Path without data)
  - The leftovers notice of old-data deletion ("Some files were left in the old folder")
  - DataPathMover.Rollback now returns the created files still on disk; the 5a notice names them
  - The fault matrix of the move as tests (settings write, old-data lock, rollback lock, parent target, no-Files store)
affects: [06-26 spec write-back batch, end-of-phase UAT of Change Data Path]

actuals:
  tokens: 8500
  tasks: 2
  commits: 6
plan_head_before: 79e9c826e9cb34420ec4a4e8ac50c2128b87a451
plan_head_after: dd2d40f72e975f6da6171666330526b28a20225a

tech-stack:
  added: []
  patterns:
    - "Fault injection on settings.yaml with a FileAccess.Read/FileShare.Read handle: the atomic replace (needs delete access) fails while the reload can still read the file"
    - "Faults that must hit only a later step of the move are armed from DataPathMover.AfterCopyForTests (after the copy, before verification and deletion)"
    - "Best-effort deletions return the full paths still on disk (DeleteOld, Rollback); the reloader turns a non-empty list into a notice on the new root"

key-files:
  created: []
  modified:
    - src/Todo2026.Core/Settings/DataPathChange.cs
    - src/Todo2026.App/Services/DataPathMover.cs
    - src/Todo2026.App/AppReloader.cs
    - src/Todo2026.App/ViewModels/SettingsPageViewModel.cs
    - tests/Todo2026.Tests/DataPathChangeTests.cs
    - tests/Todo2026.Tests/DataPathMoverTests.cs
    - tests/Todo2026.Tests/DataPathMoveFlowTests.cs

key-decisions:
  - "3a is ChangeToEmptyLocation (synchronous, returns SettingsWriteResult), not ChangeToEmptyLocationAsync posting its own failure notice: nothing in 3a awaits, and the view model already reports a failed settings write for the 3b switch with the same notice and created-folder cleanup, so the 3a failure goes through the same code."
  - "CurrentHoldsData answers 'yes' when the store cannot be read or is not open. The change then takes the confirmed, all-or-nothing move, never the branch that deletes the old store."
  - "The empty old store is removed after the reload whatever the new store's state; by definition it holds nothing of value (D-26), so the removal is silent."
  - "A copied file that the 5a rollback cannot delete (another program holds it) is named in the 5a notice: '<Cause>. Some copied files were left in the new folder: <paths> Your data is unchanged.' Without it a stray Todo2026.db in the target would make every retry meet 2c with no explanation."
  - "Leftover paths are joined with spaces and the closing sentence follows without a separating period, as in the leftovers notice the plan specifies, so a path is never followed by a period that looks like part of it."
  - "settings.yaml write failure is injected with a read-only shared handle (FileShare.Read), not FileShare.None: with FileShare.None the reload could not read settings.yaml and would degrade to the unavailable flow, which is a different scenario than the planned 'reloads on the old Data Path'."

patterns-established:
  - "Every outcome of Change Data Path on an available Data Path ends either fully on the old folder (5a, with the notice naming anything the rollback could not remove) or fully on the new one (with a notice naming anything left in the old folder)"

requirements-completed: [SETT-02]

coverage:
  - id: D1
    description: "Tracer 3a: on an available Data Path with no ITEM, no TAG and only empty folders under Files, Change asks nothing and copies nothing; settings.yaml names the new folder, the app reloads in the same window with SETTINGS active, the BACKLOG enabled and empty, an empty session history; Todo2026.db, its log and the empty Files folders at the old location are removed without a notice; the USER's own file there stays"
    requirement: SETT-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#Tracer_NoData_Change_AsksNothing_ReloadsOnAnEmptyStoreInTheNewFolder_AndRemovesTheOldEmptyStore"
        status: pass
    human_judgment: false
  - id: D2
    description: "D-26 'no data': zero ITEMs of any Status, zero TAGs and no file under Files (empty folders do not count); one TAG or one ARCHIVED ITEM goes through the Move confirmation"
    requirement: SETT-02
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DataPathChangeTests.cs#HoldsData_* (5 rows)"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#Change_WithOneTagAndNoItem_AsksMoveData, Change_WithOneArchivedItemOnly_AsksMoveData"
        status: pass
    human_judgment: false
  - id: D3
    description: "D-27 5a settings write: settings.yaml cannot be replaced after a verified copy; copies deleted, the folder created by 2a inside an existing target removed (the target and its unrelated file kept), settings.yaml byte-identical, reload on the old Data Path, 'The data could not be moved' with the settings-file cause and 'Your data is unchanged.'"
    requirement: SETT-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#Move_WhenSettingsYamlCannotBeWritten_RollsBack_RemovesTheCreatedFolder_AndReloadsOnTheOldDataPath"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#NoData_Change_WhenSettingsYamlCannotBeWritten_ChangesNothing_AndSaysTheDataPathWasNotChanged"
        status: pass
    human_judgment: false
  - id: D4
    description: "D-27 step 5 failure: a held file of the old Files tree cannot be deleted; the move stands (settings.yaml names the new folder, all ITEMs there) and the new root shows 'Some files were left in the old folder' with the file's full path and 'Your data is in the new folder.'"
    requirement: SETT-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#Move_WhenOldDataCannotBeDeleted_KeepsTheMove_AndListsTheFilesLeftInTheOldFolder"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DataPathMoverTests.cs#DeleteOld_OfALockedManagedFile_ReturnsItsFullPath_AndDeletesTheRest"
        status: pass
    human_judgment: false
  - id: D5
    description: "Pitfall 22: the parent of the current Data Path as target; the store and Files tree move up, the old folder keeps the USER's file and loses only Todo2026.db, the log and the Files tree"
    requirement: SETT-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#Move_ToTheParentOfTheCurrentDataPath_MovesTheDataUp_AndKeepsEveryOtherFile"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DataPathMoverTests.cs#DeleteOld_WhenTheNewDataPathIsTheParent_RemovesOnlyTheOldStoreAndFilesTree"
        status: pass
    human_judgment: false
  - id: D6
    description: "SETT-02 empty edge: a store with data and a missing or empty Files folder copies only Todo2026.db and creates no Files folder in the target; RemoveEmptyStore never deletes a file under Files"
    requirement: SETT-02
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DataPathMoverTests.cs#Copy_OfAStoreWithoutManagedFiles_* (2 rows), RemoveEmptyStore_RemovesTheStoreAndEmptyFolders_ButNeverAFileUnderFiles"
        status: pass
    human_judgment: false
  - id: D7
    description: "5a when the rollback meets a held copied file: the rest is removed, the old data and settings.yaml are unchanged, and the 5a notice names the file left in the new folder"
    requirement: SETT-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathMoveFlowTests.cs#Move_WhenACopiedFileCannotBeRemovedByTheRollback_NamesItInTheNotice"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DataPathMoverTests.cs#Rollback_OfAHeldCopiedFile_ReturnsItsFullPath_AndDeletesTheRest"
        status: pass
    human_judgment: false
  - id: D8
    description: "Real-app check (end of phase, optional, D-27 copy-always path): move the Data Path to a USB stick and back on the Debug build with a sandbox APPDATA; both moves end on SETTINGS with all ITEMs"
    verification: []
    human_judgment: true
    rationale: "Human-check of Task 2. A cross-volume move to removable media needs a person and real hardware."

duration: 10min
completed: 2026-12-01
status: complete
---

# Phase 6 Plan 14: Change Data Path 3a and the 5a Fault Matrix Summary

**A Data Path that holds no ITEM, no TAG and no managed file now changes in one step, without a question or a copy, and its empty store is removed silently. Every way the move can fail now ends either fully on the old folder or fully on the new one, and the USER is told which. That covers a settings.yaml write failure, old data that cannot be deleted, a copied file the rollback cannot remove, and a parent-folder target.**

## Performance

- **Duration:** about 10 min
- **Started:** 2026-12-01T17:26:52Z
- **Completed:** 2026-12-01T17:37:03Z
- **Tasks:** 2 (both complete)
- **Files modified:** 7 (4 source, 3 test; none created)

## Accomplishments

- **3a (D-26):**
  - `DataPathChange.HoldsData` counts an ITEM of any Status, a TAG, or any file under `<DataPath>\Files`. Empty folders do not count.
  - `AppReloader.CurrentHoldsData` reads both repositories of the current root. An unreadable store counts as data, so that path takes the confirmed move.
  - `AppReloader.ChangeToEmptyLocation` runs in this order:
    1. Writes `settings.yaml`.
    2. Reloads in the same window with SETTINGS active. The reload disposes the old store first.
    3. Calls `DataPathMover.RemoveEmptyStore` on the old location: the store, the log, and the empty `Files` folders deepest first. It never deletes a file.
  - `SettingsPageViewModel` sends an available Data Path without data to 3a. A failed write there shows the same "The Data Path was not changed" notice as the 3b switch and removes the folder that 2a created.
- **D-27 step 5:** `DeleteOld`'s leftovers become "Some files were left in the old folder" on the new root, listing each file's full path, followed by "Your data is in the new folder." The move is not undone.
- **5a (settings write):** this was already rolled back by 06-10. It is now proven end to end:
  - The copies are deleted, and the folder that 2a created inside an existing target is removed.
  - `settings.yaml` is byte-identical.
  - The app reloads on the old Data Path with the settings-file cause.
- **5a (rollback lock):** `Rollback` returns the created files still on disk. The 5a notice now names them: "Some copied files were left in the new folder: <paths>". This closes the gap that 06-10 left for "the fault matrix of plan 06-14".
- **Pitfall 22 (parent target)** and the **no-Files edge** (only `Todo2026.db` moves, and no `Files` folder is created in the target) are proven in the real window and at unit level.

## Task Commits

1. **Task 1 (tracer): an empty Data Path changes without a question:** `88fce7e` (test, RED), `2acbdcd` (feat, GREEN)
2. **Task 2: the rest of 5a:** `211f2f1` (test, RED), `d13b68d` (feat, GREEN), plus the Rule 2 rollback-lock pair `8c25c60` (test, RED), `dd2d40f` (feat, GREEN)

## TDD Gate Compliance

- **Task 1, RED (`88fce7e`):** 4 target tests failed on their planned assertions against the compile-only skeleton `HoldsData => false`.
  - The `HoldsData_IsTrue_*` rows (3) failed on `Assert.IsTrue`.
  - The 3a tracer failed on `Assert.AreEqual(0, seen.Count)`, because the Move confirmation was still shown.
  - The `HoldsData_IsFalse_*` rows and the two "asks Move data?" rows passed against the skeleton. That is expected: they describe behavior that already existed.
  - The MSTest console output (Italian locale) is not a format that `tdd-red-evidence` classifies, so this assessment is semantic only.
- **Task 2, RED (`211f2f1`):** `Move_WhenOldDataCannotBeDeleted_*` failed on `Assert.AreEqual(1, Notifications.Count)`.
  - The first run failed on `Last()` of an empty sequence, which is not an assertion, so I tightened the test before committing.
  - The other 8 new rows passed from the start: the settings-write rollback, the parent target, the no-Files copy, `DeleteOld` leftovers, `RemoveEmptyStore` and the 3a write failure. 06-10 and Task 1 had already built that behavior, so these rows are regression evidence, not RED.
- **Rule 2 pair, RED (`8c25c60`):** `Rollback_OfAHeldCopiedFile_*` failed on `CollectionAssert.AreEqual` (count), and `Move_WhenACopiedFileCannotBeRemovedByTheRollback_*` failed on `Assert.AreEqual` of the detail (214 vs 55 characters). The skeleton was a `Rollback` that returned `[]`.
- **GREEN:** every `feat` commit follows its `test` commit. There are no refactor commits; the shared `RemoveEmptyFilesFolders` helper was extracted inside the Task 1 GREEN commit.
- **Tracer gate:** the run is interactive with `human_verify_mode` set to end-of-phase, and the tracer `<verify>` is automated only. The filtered run was green (56/56) before expansion.

## Files Created/Modified

- `src/Todo2026.Core/Settings/DataPathChange.cs`: `HoldsData`.
- `src/Todo2026.App/Services/DataPathMover.cs`: `RemoveEmptyStore`, `Rollback` returning the files left, and the shared `RemoveEmptyFilesFolders` used by `DeleteOld` and `RemoveEmptyStore`.
- `src/Todo2026.App/AppReloader.cs`: `CurrentHoldsData`, `ChangeToEmptyLocation`, the leftovers notice after `DeleteOld`, and the rollback leftovers in the 5a detail.
- `src/Todo2026.App/ViewModels/SettingsPageViewModel.cs`: the 3a branch.
- Tests:
  - `DataPathChangeTests`: +5 `HoldsData` rows.
  - `DataPathMoverTests`: +6 rows. The existing locked-copy row now also asserts that `Rollback` returns nothing.
  - `DataPathMoveFlowTests`: +8 window rows. `RunFailingMove` gained `createdSubfolder` and `detailStart`. The 06-10 row `Cancel_OnMoveData_KeepsATargetFolderThatExistedBefore` now seeds data, because an empty store takes 3a.

## Decisions Made

See `key-decisions` in the front matter. The plan's two discretion items were applied as written: the removal of the empty store is silent, and leftover paths are joined with spaces in deletion order (store files first, then the Files tree).

## Decisions needing spec write-back

These go to the 06-26 batch. The exact wording is proposed; the specs were not edited.

1. **system-use-cases *Change Data Path* 3a:** replace with "3a. The current Data Path contains no data — no ITEM of any Status, no TAG, and no file under the folder of the files the application manages (empty folders do not count): the SYSTEM skips the confirmation and the move, and goes to step 6, which stores the new Data Path, starts an empty data store in the new folder and removes the empty data store from the old location (silently, as far as possible)." (D-26)
2. **system-use-cases *Change Data Path* Additional Information:** the line "Deleting the old data, or preparing an empty folder, is done by the USER directly on the file system; the application offers no such option" needs a qualifier, because the move (step 6) and 3a do remove the application's own files from the old location. Proposed: "Apart from the removal of its own data in step 6, deleting data or preparing an empty folder is done by the USER directly on the file system; the application offers no such option."
3. **system-use-cases *Change Data Path* 6a (new alternate flow, D-27):** "6a. Some of the old data cannot be removed (e.g. a file is in use): the move is not undone; the SYSTEM uses the new Data Path and displays a notification listing the full path of each file left in the old folder."
4. **system-use-cases *Change Data Path* 5a, addition:** "The failure may also occur while storing the new Data Path in `settings.yaml`; the copied data is then removed as well. A copied file that cannot be removed from the new location (e.g. in use by another program) is named in the notification."
5. **ui-ux-specs 1.11 Failure notices:**
   - Add "Some files were left in the old folder" — "<full paths, separated by spaces> Your data is in the new folder."
   - Extend "The data could not be moved" with the optional middle sentence "Some copied files were left in the new folder: <full paths>", placed before "Your data is unchanged."
   - A failed `settings.yaml` write during 3a uses the existing "The Data Path was not changed" notice with the settings-file cause.
6. **(Informational, USER mandate A4, already recorded by 06-10):** notices on screen at a 3a change are dropped with the old root, like those of the switch and the move.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] A copied file the rollback cannot remove is reported**
- **Found during:** Task 2
- **Issue:**
  - `DataPathMover.Rollback` silently skipped a created file it could not delete, and its 06-10 comment deferred the reporting to this plan's fault matrix.
  - The 5a notice then claimed "Your data is unchanged" while a stray copy, possibly `Todo2026.db`, stayed in the target.
  - Because of that stray store, every retry was refused by 2c with no explanation.
- **Fix:**
  - `Rollback` returns the full paths still on disk.
  - `UnchangedDetail` inserts "Some copied files were left in the new folder: <paths>" before "Your data is unchanged."
- **Files modified:** `src/Todo2026.App/Services/DataPathMover.cs`, `src/Todo2026.App/AppReloader.cs`, `tests/Todo2026.Tests/DataPathMoverTests.cs`, `tests/Todo2026.Tests/DataPathMoveFlowTests.cs`
- **Verification:** `Rollback_OfAHeldCopiedFile_*` (unit) and `Move_WhenACopiedFileCannotBeRemovedByTheRollback_*` (window) are green, after RED.
- **Committed in:** `8c25c60` (RED), `dd2d40f` (GREEN)

**2. [Design] `ChangeToEmptyLocation` is synchronous and its caller reports a failed write**
- **Found during:** Task 1
- **Issue:** The plan names `ChangeToEmptyLocationAsync` and says the reloader posts the failure notice itself. Nothing in 3a awaits, and the view model already reports a failed `settings.yaml` write for the 3b switch with the identical notice and created-folder cleanup.
- **Fix:** `SettingsWriteResult ChangeToEmptyLocation(DataPathTarget)` mirrors `SwitchDataPath`, and the view model handles both failures with the same code. The behavior the USER sees is the one the plan specifies. The acceptance grep `ChangeToEmptyLocation` matches.
- **Committed in:** `2acbdcd`

**3. [Test design] The settings.yaml fault is a FileShare.Read handle, not FileShare.None**
- **Issue:** A FileShare.None handle also blocks the reload's own read of `settings.yaml`. The app would then reload into the unavailable flow instead of "on the old Data Path with the BACKLOG enabled", as the plan's truth requires. The fault cannot be released between the write and the reload, because no seam exists there.
- **Fix:** The handle is opened with `FileAccess.Read, FileShare.Read`. The atomic replace (`File.Move` with overwrite needs delete access) fails, and the reload still reads the file. This is still a handle the test opens and closes, with no attributes or ACLs, so `SafetyScanTests` passes.
- **Committed in:** `211f2f1`

**4. [Test design] The 06-10 row `Cancel_OnMoveData_KeepsATargetFolderThatExistedBefore` seeds data**
- **Issue:** That row typed a target on a first-run store with no data, which now takes 3a and never shows the dialog it cancels.
- **Fix:** It calls `SeedItemsTagAndFile` first; what it asserts is unchanged.
- **Committed in:** `88fce7e`

**Total deviations:** 1 auto-fixed (missing critical), 1 design adjustment, 2 test-design notes.
**Impact on plan:** Every change stays inside the plan's `files_modified`, and no package was added.

## Issues Encountered

None. The full gate `scripts/verify.ps1` printed `VERIFY PASSED` on the first run: 2102 passed, 0 failed, 2 ignored. No focus or foreground flake appeared in this run, even with 06-11 running in parallel.

## User Setup Required

None.

## Next Phase Readiness

- *Change Data Path* is complete for SETT-02: 3a, 3b/7a, the move, 4a and every 5a/6a failure path are covered by tests with real stores in temp folders.
- The spec write-backs above are for the 06-26 batch.
- The optional USB-stick round trip (D8) is for the end-of-phase UAT.

## Self-Check: PASSED

- All 7 modified files exist on disk. No file was created.
- The six commits `88fce7e`, `2acbdcd`, `211f2f1`, `d13b68d`, `8c25c60` and `dd2d40f` are ancestors of HEAD (`git rev-list --count 79e9c82..HEAD` = 6 before this SUMMARY commit).
- Acceptance greps:
  - `public static bool HoldsData`: 1
  - `ChangeToEmptyLocation` in AppReloader: 1
  - `CurrentHoldsData` in SettingsPageViewModel: 1
  - `RemoveEmptyStore` in AppReloader: 1
  - "Some files were left in the old folder": 1
  - "Your data is in the new folder.": 1
- Filtered verify runs: Task 1 56/0; Task 2 94/0. `scripts/verify.ps1` printed `VERIFY PASSED`.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-12-01*
