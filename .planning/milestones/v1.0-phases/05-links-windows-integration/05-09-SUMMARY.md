---
phase: 05-links-windows-integration
plan: 09
subsystem: ui
tags: [wpf, mvvm, links, managed-files, save, file-deletion, junction-safety]

requires:
  - phase: 05-links-windows-integration
    provides: "StagedDeletions in the draft, ManagedPath.Normalize/KeyComparer, the three-choice Remove LINK dialog (05-17); ManagedPath.TryResolve (05-02); FinalPath (05-04)"
provides:
  - "ManagedFileStore (App/Services/Links): Resolve(relativeTarget) and DeleteFiles(relativeTargets) -> IReadOnlyList<FileLeftOnDisk>; never throws"
  - "record FileLeftOnDisk(string FileName, string Cause); cause constants OutsideFilesFolder, FileInUse, FileReadOnly, NoPermission"
  - "ItemPageViewModel ctor parameter ManagedFileStore files; TrySave deletes the staged files after the commit and shows one 'A file was left on disk' / 'Files were left on disk' notice"
  - "BacklogFixture.FileStore; ManagedFileStore singleton in CompositionRoot (ready block)"
affects: [05-14, 05-10]

actuals:
  tokens: 11000
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "A side effect that must not touch the record runs in the page after the commit, through a store that knows nothing about ITEM storage (D-26)"
    - "Best-effort file operations return a list of leftovers with plain causes instead of throwing"

key-files:
  created:
    - src/Todo2026.App/Services/Links/ManagedFileStore.cs
    - tests/Todo2026.Tests/ManagedFileStoreTests.cs
    - tests/Todo2026.Tests/ItemPageSaveFilesTests.cs
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/CompositionRoot.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/ItemPageDropTests.cs
    - tests/Todo2026.Tests/ItemPageLinksTests.cs
    - tests/Todo2026.Tests/ItemPageOpenLinkTests.cs
    - tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs
    - tests/Todo2026.Tests/LinkReorderControllerTests.cs

key-decisions:
  - "File-specific cause texts instead of StoreFailure.Describe: 'The file is open in another program.', 'The file is read-only.', 'Todo2026 has no permission to delete the file.'; other failures fall back to StoreFailure.Describe"
  - "The notice detail is '<name>: <cause> ... The ITEM was saved.', names in the order the files were staged, file name only (no Files\\yyyy\\MM folder)"
  - "Deletion runs after the rebase and before the Saved event, so a Save-and-close sees the notice already raised"
  - "A file that disappears between File.Exists and the final-path check is ignored (gone is no problem), not reported as outside"

patterns-established:
  - "Delete-after-commit: capture Draft.StagedDeletions before Save, delete only keys no saved LINK references (ManagedPath.Normalize + KeyComparer)"

requirements-completed: [ITEM-19]

coverage:
  - id: D1
    description: "Tracer: after 'Delete file and remove link', Save writes the ITEM (LastModifiedDate today) and then deletes the staged file; the staging is gone from the baseline and Save is off"
    requirement: ITEM-19
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageSaveFilesTests.cs#Tracer_SaveWritesTheItemThenDeletesTheStagedFile"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ManagedFileStoreTests.cs (Resolve_GivesTheFullPathInsideFiles_AndNullForAnythingElse, DeleteFiles_DeletesAnExistingManagedFile_AndReportsNothing)"
        status: pass
    human_judgment: false
  - id: D2
    description: "A failed Save (ITEM gone) deletes nothing, keeps the staging and shows the save notice"
    requirement: ITEM-19
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageSaveFilesTests.cs#AFailedSave_DeletesNoStagedFile_AndKeepsTheStaging"
        status: pass
    human_judgment: false
  - id: D3
    description: "Locked (FileShare.None) and read-only staged files are left on disk and reported in one notice ending 'The ITEM was saved.'; the Save stands; read-only attributes are unchanged; one failure does not stop the others"
    requirement: ITEM-19
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageSaveFilesTests.cs (AStagedFileHeldOpen_IsLeftOnDisk_TheSaveStands_AndOneNoticeNamesIt, TwoStagedFilesLeftOnDisk_AreNamedInOneNotice_InTheOrderTheyWereStaged)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ManagedFileStoreTests.cs (DeleteFiles_AFileHeldOpenByAnotherProgram_*, DeleteFiles_AReadOnlyFile_*, DeleteFiles_OneFailure_DoesNotStopTheOthers_*)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Missing file or folder ignored; traversal, rooted, ADS, the Files folder and a junction leading outside are never deleted and are reported (T-5-24); a LINK to the USER's own file never causes a deletion"
    requirement: ITEM-19
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ManagedFileStoreTests.cs (DeleteFiles_AMissingFileOrFolder_IsIgnored, DeleteFiles_WhenTheFilesFolderDoesNotExist_ReportsNothing, DeleteFiles_TextOutsideTheManagedFolder_*, DeleteFiles_ARootedPath_*, DeleteFiles_AFileReachedThroughAJunctionOutsideFiles_*)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageSaveFilesTests.cs (AStagedFileThatIsAlreadyGone_ProducesNoNotice, RemovingALinkToTheUsersOwnFile_NeverDeletesIt)"
        status: pass
    human_judgment: false
  - id: D5
    description: "A staged file that a LINK of the saved ITEM still references (any spelling) is kept; Save is off after success until the next change"
    requirement: ITEM-19
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageSaveFilesTests.cs (AStagedFileThatASavedLinkStillReferences_IsKept, AfterASuccessfulSave_SaveIsOffUntilTheNextChange)"
        status: pass
    human_judgment: false
  - id: D6
    description: "D-26 guards: ManagedFileStore never mentions the item repository; no forbidden attribute/permission API in src; ItemDeletion_HasExactlyOneUserPath green"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchitectureTests.cs#ItemDeletion_HasExactlyOneUserPath"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/SafetyScanTests.cs#Source_NeverChangesPermissionsOrAttributes"
        status: pass
    human_judgment: false
  - id: D7
    description: "The 'A file was left on disk' notice in the running app, with a file held open by Word"
    verification: []
    human_judgment: true
    rationale: "Real Word holding a document and the look of the notice in the window are not exercised by the unit tests (they use FileShare.None streams); belongs to the Links smoke scenario (05-14) and the end-of-phase UAT"

duration: 9min
completed: 2026-11-26
status: complete
plan_head_before: b3e1d8fccc2f9281fab18aea2bca3413afb1f408
plan_head_after: 0f0e7d5899b1b61feb33d672f9a15a8fd34acc71
---

# Phase 5 Plan 09: Save deletes the staged managed files Summary

**Save now deletes the managed files the USER chose to delete ("Delete file and remove link"). It does so only after the ITEM was committed, in the order they were staged, and only for files inside the final path of `<DataPath>\Files\`. A file it cannot delete (held open, read-only, behind a junction) never fails the Save. One notice names each such file with its cause and says "The ITEM was saved."**

## Performance

- **Duration:** about 9 min
- **Started:** 2026-11-26T11:30:19Z
- **Completed:** 2026-11-26T11:39:21Z
- **Tasks:** 2 (tracer + edges, both TDD: RED, then GREEN)
- **Files modified:** 11 (3 created, 8 modified)

## Accomplishments

- `ManagedFileStore` (`Todo2026.App.Services.Links`):
  - `Resolve` goes through `ManagedPath.TryResolve`. It returns null for traversal, rooted text, `:` and the Files folder itself.
  - `DeleteFiles` works through the targets in the order given:
    - text that is not a managed file is reported as "It is outside the managed files folder.";
    - a missing file or folder is skipped;
    - the final path of the file (`FinalPath.TryGet`) must lie inside the final path of the Files folder, or the file is reported and left alone (T-5-24);
    - then `File.Delete`.
  - Each failure becomes a `FileLeftOnDisk(FileName, Cause)`. The method never throws.
  - The header comment explains why deletion lives here and not near the record (D-13, D-26), and why read-only files are reported, never changed.
- `ItemPageViewModel.TrySave`:
  - It captures `Draft.StagedDeletions` before `_editService.Save`.
  - A failed Save returns before any file work.
  - On success it rebases, then calls `_files.DeleteFiles` with only the keys that no LINK of the saved ITEM still references (`ManagedPath.Normalize` + `KeyComparer`).
  - It shows one notice: "A file was left on disk" or "Files were left on disk", with the detail "<name>: <cause> ... The ITEM was saved."
  - A deletion problem never makes `TrySave` return false.
- Wiring:
  - a `ManagedFileStore` singleton over `startup.DataPath` in the ready block of `CompositionRoot`, passed to the ITEM PAGE factory;
  - `BacklogFixture.FileStore`;
  - the 6 direct test constructions of the page pass `fixture.FileStore`.

## Task Commits

1. **Task 1 (tracer): Save deletes the staged file after the commit.** RED `6af1ad7` (test), GREEN `c7e6506` (feat).
   - Tracer gate: interactive run, `human_verify_mode` end-of-phase, and the `<verify>` is automated only. It passed (52/52) on the committed code, so I went on to Task 2.
2. **Task 2: every Save-and-files edge.** RED `aa820b7` (test), GREEN `0f0e7d5` (feat).

**Plan metadata:** this SUMMARY commit (docs)

## Files Created/Modified

- `src/Todo2026.App/Services/Links/ManagedFileStore.cs` (new): resolve and best-effort delete of managed LINK files.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.cs`:
  - the new ctor parameter;
  - the staged-deletions capture;
  - `DeleteStagedFiles` after the commit.
- `src/Todo2026.App/CompositionRoot.cs`: registers the `ManagedFileStore` singleton and passes it to the itemPage factory. It has no deletion call.
- `tests/Todo2026.Tests/Support/BacklogFixture.cs`: adds `FileStore` and passes it in `NewItemPage`.
- `tests/Todo2026.Tests/ManagedFileStoreTests.cs` (new): 11 test methods on real files (locked, read-only, missing, outside, rooted, junction, ordering).
- `tests/Todo2026.Tests/ItemPageSaveFilesTests.cs` (new): the tracer, the failed Save, locked, two leftovers, already gone, still referenced, the USER's own file, and Save off after success.
- `ItemPageDropTests`, `ItemPageLinksTests`, `ItemPageOpenLinkTests`, `ItemPageRemoveLinkTests`, `LinkReorderControllerTests`: the new constructor argument.

## Decisions Made

- **File-specific cause texts (instead of `StoreFailure.Describe`).** The plan says to use `StoreFailure.Describe(ex)`. Its texts are about the Data Path. For a locked file it says "The data file is in use by another program. Another Todo2026 may already be running.", and for a read-only file "Todo2026 has no permission to read and write this folder or its data file." Both are wrong for a Word document left on disk. `ManagedFileStore` therefore uses:
  - "The file is open in another program." (sharing or lock violation 32/33);
  - "The file is read-only." (UnauthorizedAccess and the ReadOnly attribute is set; the attribute is only read);
  - "Todo2026 has no permission to delete the file." (other access denials);
  - "It is outside the managed files folder." (the plan's text);
  - `StoreFailure.Describe(ex)` for anything else ("The system reported: ...").
- **Notice format.**
  - Title: "A file was left on disk" for one file, "Files were left on disk" for more.
  - Detail: "<file name>: <cause>" for each file, joined by spaces, in staging order, then " The ITEM was saved."
  - It shows the file name only. The Files\yyyy\MM folder is not shown, matching the 05-17 dialog.
- **Where the deletion runs.** It runs after the baseline rebase and `RaiseDraftChanged`, and before the `Saved` event. That way a Save-and-close (unsaved-changes dialog) has already raised the notice when the page goes away.
- **The race between the check and the deletion.** If a file disappears after `File.Exists` and before its final path is read, it counts as gone (ignored), not as outside. A junction swapped between the final-path check and `File.Delete` would need a local attacker writing inside the Data Path. That is out of scope for a single-user desktop app, so there is no handle-based delete.
- **`Resolve` is inside the try.** A Data Path that is not fully qualified (a configuration error) becomes a leftover with the cause "The path is not a valid folder path.". It never becomes an exception after the commit.

## Decisions needing spec write-back

These need your confirmation and a version bump. I did not edit `.specs/`.

1. **system-use-cases, *Save ITEM* 3a (wording):**
   ```diff
   - <current 3a text about a staged file that cannot be deleted>
   + 3a. A staged file cannot be deleted (it is open in another program, read-only, or not inside the managed files folder):
   +     the Save is not failed or rolled back. One notice names each file left on disk with its cause and says the ITEM was
   +     saved. A staged file that no longer exists, or whose folder is gone, is ignored.
   ```
2. **system-use-cases, *Save ITEM* 3 (precision, adjacency edge):**
   ```diff
   + A staged file that a LINK of the saved ITEM still references (the same file, however its relative path is spelled) is kept.
   ```
3. **ui-ux-specs 1.11, Failure notices (an example, because "Your data is unchanged." would be false here):**
   ```diff
   + A file left on disk after a Save: the title "A file was left on disk" ("Files were left on disk" for more than one), the
   + text "<file name>: <cause>" for each file in the order they were marked, then "The ITEM was saved." The causes are
   + "The file is open in another program.", "The file is read-only.", "Todo2026 has no permission to delete the file." and
   + "It is outside the managed files folder."
   ```
4. **Plan-text note.** The plan prescribed `StoreFailure.Describe` for the cause. The texts above replace it (see Decisions Made). Please confirm the four cause texts.

Each accepted change bumps the `version` of its document (system-use-cases and ui-ux-specs, minor bump each).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The causes from `StoreFailure.Describe` were wrong for a managed file**
- **Found during:** Task 2 (RED)
- **Issue:** a document held open by Word was reported as "The data file is in use by another program. Another Todo2026 may already be running.", and a read-only file as having no permission to "this folder or its data file".
- **Fix:** added file-specific cause constants and `CauseOf`. Unknown failures still use `StoreFailure.Describe`.
- **Files modified:** `src/Todo2026.App/Services/Links/ManagedFileStore.cs`
- **Verification:** `ManagedFileStoreTests` and `ItemPageSaveFilesTests` assert the exact texts.
- **Committed in:** `0f0e7d5`

**2. [Rule 2 - Missing Critical] `DeleteFiles` never throws, whatever the failure (T-5-25)**
- **Found during:** Task 2
- **Issue:** the plan catches only `UnauthorizedAccessException` and `IOException`. Anything else, including an `ArgumentException` from `ManagedPath.TryResolve` for a Data Path that is not fully qualified, would have escaped from `TrySave` after the commit.
- **Fix:**
  - `Resolve` now runs inside the try;
  - a catch-all (except `OutOfMemoryException`) turns any failure into a leftover;
  - the read-only probe catches its own failures.
- **Files modified:** `src/Todo2026.App/Services/Links/ManagedFileStore.cs`
- **Committed in:** `0f0e7d5`

---

**Total deviations:** 2 auto-fixed (1 bug in the planned cause texts, 1 missing critical).
**Impact on plan:** none on scope. Every acceptance criterion holds.

## Issues Encountered

- The first RED skeleton failed the build on CA1822 ("can be static"). I made the skeleton members read the data path field. No production impact.
- `sed -i` left LF line endings in the 5 test files where I only changed the constructor argument. Git normalises them on commit (the CRLF warnings), and the committed diffs are one line each.
- No flaky WPF tests. The full `verify.ps1` passed on the first attempt.

## TDD Gate Compliance

Each task has a `test(05-09)` RED commit followed by a `feat(05-09)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED (`6af1ad7`).** Compile-only skeleton: `Resolve` returned null, `DeleteFiles` deleted nothing, and `TrySave` did not call it yet. 3 target tests failed on their planned assertions:
  - Resolve: expected the full path, got null;
  - DeleteFiles: "the file is deleted", actual true;
  - the tracer: "the staged file is deleted after the commit", actual true.
- **Task 2 RED (`aa820b7`).** 5 target tests failed on the cause-text assertions (the StoreFailure texts quoted above):
  - store-level locked, read-only and ordering;
  - page-level locked and two-leftovers.

  The other 20 rows (missing, outside, rooted, junction, failed Save, still referenced, Save off) passed on the Task 1 code by design, because Task 1 had already implemented that behaviour.
- **GREEN.**
  - `c7e6506`: 52/52 in the Task 1 filter (ManagedFileStore, ItemPageSaveFiles, ArchitectureTests, SafetyScan, CompositionRoot, ItemPageRemoveLink).
  - `0f0e7d5`: 50/50 in the Task 2 filter (ManagedFileStore, ItemPageSaveFiles, ItemPageClose, ItemPageHistory). The junction test really ran; it was not Inconclusive.
  - Then `verify.ps1`: 1652 passed, 2 ignored, VERIFY PASSED.
- **RED-evidence classifier:** not run. MSTest console output (Italian locale) is not a supported format, and a JUnit logger would need a NuGet install, which is excluded. I checked by hand that each target test ran and failed on its planned assertion, as listed above. 05-06, 05-07, 05-08 and 05-17 did the same.

## Threat Flags

None. The only new surface is `File.Delete` on staged managed targets, which the plan's threat model covers:
- T-5-24 is mitigated by `TryResolve` plus the final-path check, with the junction test;
- T-5-25 is mitigated because deletion runs after the commit and never throws;
- T-5-26 is mitigated because the app only reads attributes, and SafetyScan stays green.

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- ROADMAP Phase 5 success criterion 5, first half, is met: Save deletes the files staged for removal and reports any it cannot delete.
- `ManagedFileStore.DeleteFiles` can be reused for "Delete ITEM and files" and for discarding draft-created files (05-10), which need the same containment and leftover reporting.

## Self-Check: PASSED

- Created files exist: `ManagedFileStore.cs`, `ManagedFileStoreTests.cs`, `ItemPageSaveFilesTests.cs`.
- Commits `6af1ad7`, `c7e6506`, `aa820b7` and `0f0e7d5` are on HEAD (`git rev-list --count b3e1d8f..HEAD` = 4).
- Acceptance greps:
  - `ItemRepository` in ManagedFileStore.cs: 0
  - `_files.DeleteFiles` in ItemPageViewModel.cs: 1
  - `ManagedFileStore` in CompositionRoot.cs: 2
  - `FileShare.None` in the two test files: 2 + 2
  - `IsReadOnly|ReadOnly` in ManagedFileStoreTests.cs: 8
  - forbidden APIs in the changed src: 0
- `verify.ps1` printed VERIFY PASSED.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-26*
