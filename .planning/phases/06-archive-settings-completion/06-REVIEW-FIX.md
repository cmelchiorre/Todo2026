---
phase: 06-archive-settings-completion
fixed_at: 2026-12-03T15:39:29+01:00
review_path: .planning/phases/06-archive-settings-completion/06-REVIEW.md
iteration: 1
findings_in_scope: 7
fixed: 7
skipped: 0
status: all_fixed
---

# Phase 06: Code Review Fix Report

**Fixed at:** 2026-12-03T15:39:29+01:00
**Source review:** .planning/phases/06-archive-settings-completion/06-REVIEW.md
**Iteration:** 1

**Summary:**
- Findings in scope: 7 (CR-01, CR-02, WR-01 to WR-05; Info findings out of scope)
- Fixed: 7
- Skipped: 0

**Verification:** `scripts/verify.ps1` passed in the isolated worktree and again in the main checkout after the fast-forward
(2353 passed, 0 failed, 2 skipped; build with 0 warnings). `scripts/smoke-phase1.ps1`, `scripts/publish.ps1` and the
application were not run.

**Pending:** the `.specs/` changes proposed below are not applied. They need your confirmation.

## Fixed Issues

### CR-01: The Data Path move follows junctions under Files

**Status:** fixed: requires human verification
**Commit:** 33403a8
**Files modified:** `src/Todo2026.Core/Links/ManagedFilesTree.cs` (new), `src/Todo2026.Core/Settings/DataPathChange.cs`,
`src/Todo2026.App/Services/DataPathMover.cs`, `src/Todo2026.App/AppReloader.cs`,
`src/Todo2026.App/ViewModels/SettingsPageViewModel.cs`, `tests/Todo2026.Tests/DataPathMoverTests.cs`,
`tests/Todo2026.Tests/DataPathMoveFlowTests.cs`
**Applied fix:** One link-aware walk of `Files` (decided by `LinkTarget`) serves the copy, the verification, the deletion,
the 3a removal and `HoldsData`. Change Data Path is refused before any dialog when `Files` or anything under it is a link;
the copy and the deletion refuse again if a link appears later, outside the catch of `DeleteOld`. Tests use junctions inside
temp sandboxes only.

### CR-02: publish.ps1 deletes a Data folder

**Status:** fixed
**Commit:** 044a367
**Files modified:** `scripts/publish.ps1`
**Applied fix:** The script stops with a message, before any deletion, when `artifacts\publish\win-x64\Data` exists. Checked
with a Windows PowerShell 5.1 parse and by running only the guard statements against a scratch folder.

### WR-01: DeleteOld deletes whatever it finds at delete time

**Status:** fixed: requires human verification
**Commit:** 87c0eb0
**Files modified:** `src/Todo2026.App/Services/DataPathMover.cs`, `src/Todo2026.App/AppReloader.cs`,
`src/Todo2026.Core/Links/ManagedFilesTree.cs`, `tests/Todo2026.Tests/DataPathMoverTests.cs`,
`tests/Todo2026.Tests/Support/HoldExclusively.cs` (new)
**Applied fix:** Only the copied files are deleted. Everything still in the old store and `Files` tree is listed as left; when
the tree cannot be listed, the `Files` folder is listed.

### WR-02: Old data is deleted without checking that the application runs on the new Data Path

**Status:** fixed: requires human verification
**Commit:** 7699803
**Files modified:** `src/Todo2026.App/AppReloader.cs`, `src/Todo2026.App/Services/DataPathMover.cs`,
`src/Todo2026.Core/Storage/StoreFile.cs`, `tests/Todo2026.Tests/DataPathMoveFlowTests.cs`,
`tests/Todo2026.Tests/DataPathMoverTests.cs`, `tests/Todo2026.Tests/StoreFileTests.cs`
**Applied fix:** The move and 3a remove old data only when the reload opened a ready store at the new path. The move keeps it
with the notice "The old data was kept". `Verify` compares SHA-256 of every file, and `IsReadableCopy` reads every document.
One existing test now holds the old file with read sharing, because the verification reads the source again.

### WR-03: Other archived cards keep a neutral badge after Reopen

**Status:** fixed
**Commit:** 80bbe58
**Files modified:** `src/Todo2026.App/ViewModels/ArchivePageViewModel.cs`,
`src/Todo2026.App/ViewModels/ArchivePageViewModel.Filter.cs`, `tests/Todo2026.Tests/ArchivePageViewModelTests.cs`
**Applied fix:** After a Reopen that created TAGs, the colors and "#" suggestion names are read again and the remaining cards
are updated in place, without re-ordering. No spec change: this implements *Edit TAG*.

### WR-04: The export can overwrite a managed file

**Status:** fixed: requires human verification
**Commit:** 8ea8b8b
**Files modified:** `src/Todo2026.App/Services/Export/ArchiveExporter.cs`, `tests/Todo2026.Tests/ArchiveExporterTests.cs`,
`tests/Todo2026.Tests/ArchiveExportDeleteTests.cs`
**Applied fix:** A target that is `Todo2026.db`, `Todo2026-log.db` or anything under `Files` (as written or as resolved) is
refused before anything is written. Narrower than the review suggestion (whole Data Path): the Data Path can be a folder such
as Documents, which is also the default Save As folder.

### WR-05: The keyboard audit only prints a note

**Status:** fixed
**Commit:** fc8e9b4
**Files modified:** `scripts/smoke-phase1.ps1`, `tests/Todo2026.Tests/SettingsTagViewTests.cs`
**Applied fix:** The mismatch now throws. A WPF test checks that Enter on an unchosen swatch creates the TAG in that color;
it fails when the DI-03 fix is removed. The smoke script was parsed, not run.

## Proposed spec changes (not applied)

### `.specs/system-use-cases.md` (version 1.59 to 1.60)

*Change Data Path*, Main Flow step 2:

```diff
-2. The SYSTEM validates the new path (see Alternate Flows 2a–2c).
+2. The SYSTEM validates the new path (see Alternate Flows 2a–2d).
```

*Change Data Path*, Alternate Flows, new item after 2c:

```diff
+* 2d. The current Data Path is available and its `Files` folder, or anything under it, is a junction or a symbolic link (to a folder or a file): the SYSTEM displays an error notification naming the first such link by its full path and changes nothing; a target folder created by step 2 is removed again while empty. The SYSTEM never follows, copies or deletes through such a link, in the move or in 3a. A link that appears while the move copies or verifies makes the move fail (5a); one that appears later is handled as in 6c. A folder or file that only carries a cloud-storage attribute (e.g. OneDrive) is not a link.
```

*Change Data Path*, Alternate Flows, 6a and new items:

```diff
-* 6a. Some of the old data cannot be removed (e.g. a file is in use): the move is not undone; the SYSTEM uses the new Data Path and displays a notification listing the full path of each file left in the old folder.
+* 6a. Some files are left in the old folder, because they cannot be removed (e.g. a file is in use) or because they appeared there after the copy was verified (only copied and verified files are removed): the move is not undone; the SYSTEM uses the new Data Path and displays a notification listing the full path of each file left of the old data (the store files and everything under `Files`). When the `Files` folder cannot be listed, the notification names that folder.
+* 6b. The SYSTEM cannot open the new Data Path after storing it (its data cannot be read, or the application started on another path): nothing is removed from the old location, and the SYSTEM displays a notification saying that the old data was kept. The new Data Path stays in `settings.yaml`. In 3a the empty data store at the old location is likewise left in place, without a further notification.
+* 6c. A junction or symbolic link is found under the old `Files` folder when the old data is about to be removed: nothing is removed; the move is not undone, and a notification names the link and says that the old data was kept.
```

*Change Data Path*, Postconditions:

```diff
-* *Move*: all the data is in the new location, none remains in the old one, and `settings.yaml` holds the new Data Path.
+* *Move*: all the data is in the new location, none remains in the old one (except as in 6a–6c), and `settings.yaml` holds the new Data Path.
```

*Change Data Path*, Additional Information, new item:

```diff
+* The copy is verified before `settings.yaml` is written: the same set of files, each with the same content, and a data store whose records can be read.
```

*Export ARCHIVE*, Alternate Flows, new item after 5b:

```diff
+* 5c. The chosen file is data of the application in the Data Path (`Todo2026.db`, `Todo2026-log.db` or anything under `Files`, also when reached through a junction, a symbolic link or another spelling of the path): the SYSTEM shows an error; nothing is written or deleted, and all ITEMs are unchanged. Other locations, including others inside the Data Path, are accepted.
```

### `.specs/ui-ux-specs.md` (version 1.24 to 1.25), "Other failure notices"

```diff
-  - Export failure: "The archive could not be exported", the cause as a plain sentence, "Your data is unchanged." A target file open in another program reads "The file is open in another program. Close it and export again."; a missing folder, a missing permission or a full disk use the plain causes of the data-file errors.
+  - Export failure: "The archive could not be exported", the cause as a plain sentence, "Your data is unchanged." A target file open in another program reads "The file is open in another program. Close it and export again."; a target that is data of the application reads "Todo2026 keeps its own data there. Choose another place for the export."; a missing folder, a missing permission or a full disk use the plain causes of the data-file errors.
```

```diff
-  - Data Path: "The Data Path was not changed", the cause, "Your data is unchanged." Causes include "The new folder is the current Data Path.", "The new folder is inside the current Data Path.", "The new folder already contains data of Todo2026."; a failed `settings.yaml` write uses the settings-file cause.
+  - Data Path: "The Data Path was not changed", the cause, "Your data is unchanged." Causes include "The new folder is the current Data Path.", "The new folder is inside the current Data Path.", "The new folder already contains data of Todo2026.", "<full path> is a link to another folder or file. Todo2026 does not move or delete through links." (also a cause of "The data could not be moved"); a failed `settings.yaml` write uses the settings-file cause.
```

After the "Some files were left in the old folder" item:

```diff
+  - "The old data was kept": when the new folder could not be opened, "The new folder <new path> could not be opened. Nothing was removed from <old path>."; when a link is found at removal time, "<full path> is a link to another folder or file. Todo2026 does not move or delete through links. Your data is in the new folder, and nothing was removed from <old path>."
```

## Residual limits and observations

- `Todo2026.db` or `Todo2026-log.db` being itself a file symlink is not refused (the decision covers `Files`). Deletion
  removes such a link, not its target.
- Only junctions are tested; directory and file symlinks and OneDrive folders were not exercised.
- A copied file that is modified (not added) in the old folder after the verification is still deleted.
- The publish guard looks only for `Data`. A published copy whose Data Path was set to another folder inside
  `artifacts\publish\win-x64` is still deleted.
- `DataPathReloadTests.Switch_ToAFolderWhoseDataCannotBeRead_KeepsTheNewPath_AndStaysUnavailable_WithTheCause` failed once
  during the WR-02 work and passed in 18 reruns and both full verifications. The failure message was not captured.
- Observed while writing a test, outside this scope and not investigated: a `Todo2026.db` holding a few bytes of plain text
  was opened as a ready store instead of being reported as damaged (*Start Application* 3b).
- `06-REVIEW-DISPOSITION.md` was not updated.

---

_Fixed: 2026-12-03T15:39:29+01:00_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_

## Follow-up (orchestrator, 2026-12-03): data file that is not a store

Found while fixing, reproduced by test: a `Todo2026.db` under 8 KB that is not a LiteDB file opened as a new empty store, and
a longer one was cut to whole pages while being reported unreadable (Start APPLICATION 3b forbids both). `StoreFile.OpenOrCreate`
now checks the header before LiteDB opens an existing file; a 0-byte file is still initialized. No spec change.
`scripts/verify.ps1` afterwards: 2358 passed, 0 failed, 2 skipped. The proposed spec diffs above were confirmed by the USER and
applied (system-use-cases 1.60, ui-ux-specs 1.25).
