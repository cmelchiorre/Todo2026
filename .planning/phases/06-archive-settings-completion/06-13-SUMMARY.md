---
phase: 06-archive-settings-completion
plan: 13
subsystem: ui
tags: [wpf, mvvm, export, deletion, managed-files, dialogs, archive, store-05]

requires:
  - phase: 06-archive-settings-completion
    provides: "06-11 export dialog, ExportRequest and the page export flow; 06-12 the busy export dialog, the seeded constructor `previous`, BeforeMoveForTests; 06-06 the ARCHIVE page and ArchitectureTests; Phase 5 ManagedFileReferences, ManagedFileStore.DeleteFiles/IsFolder, DeleteItemFilesDialogViewModel"
provides:
  - "ArchiveService.DeleteExported(IReadOnlyCollection<Guid>): the second sanctioned ITEM deletion path (STORE-05), one transaction, refuses an ITEM that is no longer ARCHIVED, empties the session history after the commit"
  - "ArchiveService.ManagedFilesToDeleteWithExport(IReadOnlyList<Guid>): the managed files of the exported ITEMs in export order and LINK order, each once, minus the files any ITEM outside the export references"
  - "ManagedFileReferences.ReferencedByItemsOutside(items, excludedIds, keys); ReferencedByOtherItems delegates to it"
  - "ConfirmationDialogViewModel.IsConfirmNeutral (neutral confirm button)"
  - "DeleteItemFilesDialogViewModel: init-only Heading, Message, ItemAndFilesLabel, ItemOnlyLabel with the BACKLOG defaults"
  - "ExportRequest.DeleteAfterExport; ExportDialogViewModel.DeleteAfterExport, DeleteLabel, DocxWarning, IsDocxWarningVisible; automation ids ExportDialog.Delete, ExportDialog.DocxWarning"
  - "ArchivePageViewModel: optional trailing `ManagedFileStore? files`; the delete branch of the export flow (3b loop, 6b deletion, leftovers notice)"
affects: [06-24, 06-26, ARCHIVE export, STORE-05 architecture guard, Delete ITEM dialog]

actuals:
  tokens: 21800
  tasks: 3
  commits: 6
plan_head_before: 9a409b2237b557e3546ad509c544dfc79bcb700e
plan_head_after: bf805070ddaa13c53e1d23d5495ced0ef6e93b93

tech-stack:
  added: []
  patterns:
    - "Dialog loop for a second confirmation: show the input dialog seeded with the previous request, confirm, and on Cancel loop back with `previous = answer` (a dialog completes only once)"
    - "Shared three-choice dialog with init-only texts: one view and key handling for two flows, the old texts as defaults"
    - "Deletion after an export: records in one transaction after File.Move, files after the commit through ManagedFileStore, leftovers reported, never undoing the record deletion"

key-files:
  created:
    - tests/Todo2026.Tests/ArchiveExportDeleteTests.cs
  modified:
    - src/Todo2026.Core/Archive/ArchiveService.cs
    - src/Todo2026.Core/Links/ManagedFileReferences.cs
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs
    - src/Todo2026.App/ViewModels/Dialogs/ConfirmationDialogViewModel.cs
    - src/Todo2026.App/ViewModels/Dialogs/DeleteItemFilesDialogViewModel.cs
    - src/Todo2026.App/ViewModels/Dialogs/ExportDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/DeleteItemFilesDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml.cs
    - tests/Todo2026.Tests/ArchitectureTests.cs
    - tests/Todo2026.Tests/ArchiveExportFlowTests.cs
    - tests/Todo2026.Tests/ExportDialogViewModelTests.cs

key-decisions:
  - "The confirmation (3b) comes after the export dialog and before Save As (spec step order 3 -> 3b -> 4), so a Cancel goes back to the export dialog before any file choice"
  - "The ITEMs deleted are exactly the ITEMs written to the file (the clones read before the write), not a re-read of the range"
  - "With managed files, the extra confirmation is the Delete ITEM managed-files dialog with export texts; the two-choice confirmation is used only when no managed file is left after the reference check and the folder filter"
  - "After a deleting export with 'Delete ITEMs and files', the 'Export complete' notice is posted first, then the leftovers error notice if a file stayed on disk"
  - "The delete option is a CheckBox with an in-view style in the app's icon language (rounded square outline, accent check, accent focus Ring, hover overlay, muted when disabled): the app had no check box style yet"
  - "The neutral confirm button is the primary style with the Style.Button.Neutral colours applied by a DataTrigger, so every existing confirmation keeps its look"
  - "DeleteExported skips duplicate ids (Distinct) and refuses missing or no-longer-ARCHIVED ids with InvalidOperationException, rolling the whole transaction back"

patterns-established:
  - "Second sanctioned deletion path guarded in ArchitectureTests: repository deleters ArchiveService.cs, BacklogService.cs, ItemRepository.cs; DeleteExported( only in ArchiveService.cs and once in ArchivePageViewModel.Export.cs"

requirements-completed: [ARCH-07]

coverage:
  - id: D1
    description: "DeleteExported: every exported ITEM leaves the store in one transaction, the BACKLOG ordering is unchanged, the session history is emptied; an ITEM reopened meanwhile or an unknown id makes it throw and delete nothing"
    requirement: ARCH-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportDeleteTests.cs#DeleteExported_RemovesEveryExportedItem_KeepsTheBacklog_AndEmptiesTheSessionHistory, DeleteExported_WithAnItemNoLongerArchived_ThrowsAndDeletesNothing, DeleteExported_WithAnUnknownId_ThrowsAndDeletesNothing"
        status: pass
    human_judgment: false
  - id: D2
    description: "Page tracer: option on, no managed file: 'Delete 2 ITEM(s)?' with Cancel focused and a neutral Delete; after Delete, Save As and the write the ITEMs are gone, their cards leave the ARCHIVE, CanUndo is false, notice '... They were deleted from Todo2026.'"
    requirement: ARCH-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportDeleteTests.cs#Tracer_DeleteAfterExport_ConfirmsWritesThenDeletes"
        status: pass
    human_judgment: false
  - id: D3
    description: "Order and failure rules: a failed write deletes nothing; a failed record deletion after a written file shows 'The exported ITEMs could not be deleted' ending 'The export file was written. Your data is unchanged.'; without the option nothing changes; after a deleting export the same range is empty"
    requirement: ARCH-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportDeleteTests.cs#AFailedWrite_DeletesNothing, AFailedDeletion_AfterASuccessfulWrite_KeepsEveryItem_AndSaysTheFileWasWritten, WithoutTheOption_NoConfirmation_AndNothingIsDeleted, AfterADeletingExport_TheSameRangeIsEmpty"
        status: pass
    human_judgment: false
  - id: D4
    description: "Cancel or dismissal of either confirmation shows a NEW export dialog seeded with From, To, format and the option; nothing is written or deleted"
    requirement: ARCH-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportDeleteTests.cs#CancelOnTheConfirmation_ReturnsToASeededExportDialog, CancelOnTheFilesDialog_ReturnsToTheSeededExportDialog"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveExportDeleteTests.cs#Confirmation_HasCancelFocused_AndEscReturnsToTheSeededExportDialog"
        status: pass
    human_judgment: false
  - id: D5
    description: "Managed files: store-wide reference rule over several ITEMs; files listed in export order, each once with its first caption; files linked or embedded by ITEMs outside the export kept; a managed folder never listed"
    requirement: ARCH-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportDeleteTests.cs#ReferencedByItemsOutside_CountsTheLinksAndEmbeddedLinksOfEveryOtherItem, ManagedFilesToDeleteWithExport_*, AManagedFolder_IsNeverListed_SoTheTwoChoiceConfirmationIsShown"
        status: pass
    human_judgment: false
  - id: D6
    description: "Managed-files dialog with the export texts; 'Delete ITEMs and files' deletes the listed files after the records; 'Delete ITEMs only' deletes none; a file held open is reported 'A file was left on disk' ... 'The ITEMs were deleted.'; the BACKLOG dialog keeps its texts; 'Delete ITEMs only' has the initial focus"
    requirement: ARCH-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportDeleteTests.cs#DeleteItemsAndFiles_DeletesTheRecordsThenTheListedFiles_AndKeepsTheOthers, DeleteItemsOnly_DeletesNoFile, AFileHeldOpen_IsLeftOnDisk_TheItemsAreDeleted_AndOneNoticeNamesIt, TheDeleteItemFilesDialog_KeepsItsBacklogTexts_ByDefault; tests/Todo2026.Tests/BacklogDeleteFilesTests.cs"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveExportDeleteTests.cs#FilesDialog_ShowsTheExportLabels_AndFocusesDeleteItemsOnly"
        status: pass
    human_judgment: false
  - id: D7
    description: "Export dialog: the option off by default, carried by ExportRequest, seeded, disabled while busy, a Tab stop after the format (Space toggles, Enter confirms); the DOCX warning only for DOCX with the option"
    requirement: ARCH-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ExportDialogViewModelTests.cs#DocxWarning_*, ASeededDocxDialog_WithTheOption_ShowsTheWarningAtOnce; tests/Todo2026.Tests/ArchiveExportDeleteTests.cs#TheDeleteOption_IsOffByDefault_AndExportReturnsIt, ASeededDialog_KeepsTheDeleteOption"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveExportDeleteTests.cs#DialogView_DocxWarning_ShowsOnlyForDocxWithTheOption, DialogView_SpaceTogglesTheOption_AndEnterOnItConfirms; tests/Todo2026.Tests/ArchiveExportFlowTests.cs#DialogView_TabCycle_IsFromToFormatDeleteCancelExport, DialogView_Busy_ShowsExporting_DisablesEveryControl_AndIgnoresEscAndEnter"
        status: pass
    human_judgment: false
  - id: D8
    description: "Architecture guard: ArchiveService is the second repository deleter; DeleteExported( only in ArchiveService.cs and once in ArchivePageViewModel.Export.cs; the BACKLOG path unchanged"
    requirement: ARCH-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchitectureTests.cs#ItemDeletion_HasExactlyOneUserPath"
        status: pass
    human_judgment: false
  - id: D9
    description: "Debug-build look and feel: the check box in the dialog, the DOCX warning pill, the neutral Delete, the files dialog listing a note, the note left on disk after 'Delete ITEMs only'"
    requirement: ARCH-07
    verification: []
    human_judgment: true
    rationale: "The plan's end-of-phase human-check: the visual style of the new check box and of the neutral button, and the real file on disk after the real flow, are judged on the running app"

duration: 14min
completed: 2026-12-01
status: complete
---

# Phase 6 Plan 13: Delete the exported ITEMs after export Summary

**The export dialog gets a "Delete the exported ITEMs from the system after export" option. With the option on, Export asks a second confirmation: "Delete <n> ITEM(s)?", or the managed-files dialog when the ITEMs have files no other ITEM uses. Cancel goes back to the dialog with its inputs kept. The ITEMs are deleted in one transaction only after the file is complete at its place. With DOCX chosen, the dialog warns that the ITEMs' data is lost.**

## Performance

- **Duration:** about 14 min
- **Started:** 2026-12-01T18:00:14Z
- **Completed:** 2026-12-01T18:14Z
- **Tasks:** 3 of 3
- **Files modified:** 15 (1 created, 14 modified)

## Accomplishments

- **Second deletion path (STORE-05, entity-model 3.1).** `ArchiveService.DeleteExported` deletes every exported ITEM in one `DataStore.InTransaction`, or none of them. A missing id, or an ITEM that is no longer ARCHIVED, throws and rolls back. After the commit the session history is emptied. `ArchitectureTests` now lists `ArchiveService.cs` as a repository deleter and allows `DeleteExported(` only in `ArchiveService.cs` and once in `ArchivePageViewModel.Export.cs`. The BACKLOG rules are unchanged.
- **Export flow (D-21, D-22, D-23).** The export dialog runs in a loop:
  - Without the option, the export runs exactly as in 06-11 and 06-12.
  - With it, the extra confirmation opens after the dialog and before Save As. Cancel or a dismissal shows a new export dialog seeded with the previous request (Pitfall 13).
  - After Save As and a successful write, the ITEMs written to the file are deleted and the list is refreshed. The notice reads "<n> ITEM(s) exported to <path>. They were deleted from Todo2026."
  - A failed write deletes nothing.
  - A failed record deletion shows "The exported ITEMs could not be deleted", the cause, and "The export file was written. Your data is unchanged."
- **Managed files (D-21, WR-07, IN-05).** `ManagedFileReferences.ReferencedByItemsOutside` is the multi-ITEM form of the reference rule; `ReferencedByOtherItems` now delegates to it. `ArchiveService.ManagedFilesToDeleteWithExport` lists the files of the exported ITEMs:
  - in export order, then LINK order, each file once with the caption of its first LINK;
  - minus every file that an ITEM outside the export links to or embeds, archived or not.

  The page also drops folder targets. When files remain, the confirmation is the Delete ITEM managed-files dialog with these export texts:
  - "Delete <n> ITEM(s)?";
  - the D-21 line ending "They have files the app manages:";
  - "Delete ITEMs and files" and "Delete ITEMs only" (initial focus).

  The files are deleted only after the records are committed, through `ManagedFileStore.DeleteFiles`. A file left on disk is reported with "<file>: <cause>" and "The ITEMs were deleted."
- **Dialog details.**
  - Neutral confirm button (`IsConfirmNeutral`).
  - The managed-files dialog's texts are init-only, with the BACKLOG texts as defaults, which stay byte for byte.
  - The check box is disabled while the export is busy. It is a Tab stop after the format group. Space toggles it, and Enter on it confirms.
  - The DOCX warning appears on the peach pill when DOCX is chosen and the option is on.

## Task Commits

1. **Task 1 (tracer): delete after export, confirmation, Cancel back, architecture guard**
   - `e71b269` (test, RED)
   - `29e1cbe` (feat, GREEN)
2. **Task 2: managed files of the export, store-wide reference rule**
   - `933c44a` (test, RED)
   - `0b30b57` (feat, GREEN)
3. **Task 3: DOCX warning, keyboard path**
   - `acf9fd0` (test, RED)
   - `bf80507` (feat, GREEN)

**Plan metadata:** committed with this SUMMARY.

## TDD Gate Compliance

- **Task 1, RED (`e71b269`):** 11 rows failed on their planned assertions against compile-only stubs. The stubs were a no-op `DeleteExported`, an empty `DeleteLabel`, and a constructor and `Confirm` that ignored the option. The failures were:
  - ITEMs still present;
  - no exception thrown;
  - no confirmation dialog;
  - `CollectionAssert` on the repository deleters.

  `WithoutTheOption_NoConfirmation_AndNothingIsDeleted` passed from the start: it is regression evidence for the 06-11 path.
- **Task 2, RED (`933c44a`):** 6 rows failed. Two failed on Core assertions (empty result instead of 2 or 3 files) and four on "The managed-files dialog is not open." Three rows were green from the start:
  - the BACKLOG default texts (unchanged by design);
  - the empty result without files;
  - the folder row, because the plain confirmation was already the fallback.
- **Task 3, RED (`acf9fd0`):** 4 rows failed: the three view-model warning rows and the warning pill row, because the stub was always false and the pill did not exist yet. The Space/Enter, confirmation-focus and files-dialog-focus rows passed from the start, because Tasks 1 and 2 had built those parts. They are regression evidence.
- MSTest console output is not a format `tdd-red-evidence` classifies, so the RED assessment is semantic only.
- **GREEN:** each `feat` commit follows its `test` commit. No REFACTOR commit was needed.
- **Tracer gate:** the run is interactive and `human_verify_mode` is end-of-phase. The tracer's `<verify>` is automated only. Before expansion it was re-run with the DesignToken, DialogOverlay and TabStop suites, and passed 111/111.

## Files Created/Modified

- `src/Todo2026.Core/Archive/ArchiveService.cs`: `DeleteExported`, `ManagedFilesToDeleteWithExport`, class comment.
- `src/Todo2026.Core/Links/ManagedFileReferences.cs`: `ReferencedByItemsOutside`; `ReferencedByOtherItems` delegates to it.
- `src/Todo2026.App/ViewModels/ArchivePageViewModel.cs`: optional `ManagedFileStore? files`.
- `src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs`: the 3b loop, `ConfirmDeletionAsync`, `DeleteExportedItems`, `ReportFilesLeftOnDisk`, the 6b order.
- `src/Todo2026.App/ViewModels/Dialogs/ConfirmationDialogViewModel.cs` and `Views/Dialogs/ConfirmationDialogView.xaml`: `IsConfirmNeutral` and the neutral trigger.
- `src/Todo2026.App/ViewModels/Dialogs/DeleteItemFilesDialogViewModel.cs` and `Views/Dialogs/DeleteItemFilesDialogView.xaml`: init-only texts and bound button labels.
- `src/Todo2026.App/ViewModels/Dialogs/ExportDialogViewModel.cs`: `ExportRequest.DeleteAfterExport`, the option, its label, the DOCX warning, seeding.
- `src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml(.cs)`: the check box with its style, the warning pill, Enter on the check box confirms.
- `tests/Todo2026.Tests/ArchiveExportDeleteTests.cs` (new, 28 rows), `ArchitectureTests.cs`, `ArchiveExportFlowTests.cs` (Tab cycle, busy check box), `ExportDialogViewModelTests.cs` (+3 rows).

## Decisions Made

See `key-decisions` in the front matter. The decisions that refine the specs are listed below.

## Decisions needing spec write-back

These are for the USER at plan 06-26. Proposed text:

1. **ui-ux-specs 1.11 Dialogs, export dialog bullet (D-20; extends the 06-11 and 06-12 write-back items):**
   > + Under the format, the check box "Delete the exported ITEMs from the system after export", off by default, a Tab stop after the format (`Space` toggles it, `Enter` on it confirms like the format). While it is on and the format is DOCX, the warning "A DOCX file is a document for reading: it does not keep the ITEMs' data in structured form, so that data is lost once the ITEMs are deleted. Choose JSON to keep it." shows under it on the `Color.Pastel.Peach` pill. Tab order: From, To, format, delete option, Cancel, Export.
2. **ui-ux-specs 1.11 Dialogs, the confirmation of Export ARCHIVE 3b (D-21):**
   > + Export ARCHIVE 3b: without managed files, the confirmation "Delete <n> ITEM(s)?" / "After the export, the <n> exported ITEM(s) will be deleted permanently. This cannot be undone." with Cancel (initial focus) and Delete (neutral button). With managed files, the managed-files dialog of Delete ITEM with the heading "Delete <n> ITEM(s)?", the same sentence followed by "They have files the app manages:", one row "<file name> - <LINK Caption>" per file, and the buttons Cancel, "Delete ITEMs and files" (neutral) and "Delete ITEMs only" (primary, rightmost, initial focus); `Esc` is Cancel.
3. **ui-ux-specs 1.11 notices (D-23, D-21):**
   > + After a deleting export: "Export complete", "<n> ITEM(s) exported to <full path>. They were deleted from Todo2026.". A failed deletion after a written file: "The exported ITEMs could not be deleted", the cause, "The export file was written. Your data is unchanged.". Files left on disk: "A file was left on disk" / "Files were left on disk", "<file name>: <cause>" for each, then "The ITEMs were deleted.".
4. **system-use-cases *Export ARCHIVE* 3b (D-21):**
   > * 3b. ... On Cancel, or if the USER declines or dismisses it, the SYSTEM returns to the export dialog without changing anything.
   > + ... the SYSTEM returns to the export dialog, with the dates, the format and the option as the USER left them, without changing anything. The confirmation comes before the Save As dialog. The managed files are listed in the order of the exported ITEMs (as in the file) and of their LINKs, each file once; a file that a LINK or an embedded link of an ITEM outside the export still references is neither listed nor deleted (the store-wide rule of *Delete or Archive ITEM*).
5. **system-use-cases *Export ARCHIVE* 6b (informational, D-22):**
   > + The ITEMs deleted are exactly the ITEMs written to the file. They are deleted together in one step, or none is (for example when one was reopened meanwhile; then the SYSTEM reports the failure and the file stays). The deletion empties the session history, as Delete ITEM does (*Undo Last Change*).
6. **ui-ux-specs 1.7 / 1.11 (component, informational):** the app's first check box: a rounded-square outline in the icon style, accent check mark and outline when ticked, the shared hover overlay, the accent focus Ring and the muted disabled state.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The existing Tab-cycle and busy-dialog view tests had to learn the new check box**
- **Found during:** Task 1. The check box is a new Tab stop between the format group and Cancel.
- **Issue:** `DialogView_TabCycle_IsFromToFormatCancelExport` in `ArchiveExportFlowTests.cs`, a file outside the plan's `files_modified`, asserted Cancel right after the format group.
- **Fix:**
  - The test is renamed `DialogView_TabCycle_IsFromToFormatDeleteCancelExport` and asserts the new order, which is the plan's Task 3 behavior.
  - The busy-dialog view test also asserts that the check box is disabled (06-12 handoff).
- **Files modified:** `tests/Todo2026.Tests/ArchiveExportFlowTests.cs`.
- **Committed in:** `29e1cbe`.

**2. [Rule 2 - Missing Critical] The app had no check box style**
- **Found during:** Task 1.
- **Issue:** A default WPF CheckBox would show the system look and the dotted focus rectangle, against the design tokens and the single accent focus Ring (ui-ux-specs 1.10).
- **Fix:** An in-view style `Style.ExportDialog.Option` built from existing tokens and the icon language. It stays in `ExportDialogView.xaml`, a planned file, so no shared style dictionary changed.
- **Verification:** `DesignTokenTests` (no hard-coded style values) and the view rows.
- **Committed in:** `29e1cbe`.

**3. [Rule 2 - Missing Critical] A failed record deletion must not post "Export complete … deleted"**
- **Fix:** `DeleteExportedItems` returns false on failure. The page then shows only the failure notice and deletes no file.
- **Verification:** `AFailedDeletion_AfterASuccessfulWrite_KeepsEveryItem_AndSaysTheFileWasWritten`.
- **Committed in:** `29e1cbe`, `0b30b57`.

---

**Total deviations:** 3 auto-fixed (1 blocking, 2 missing critical).
**Impact on plan:** No scope change. One test file outside `files_modified` was adjusted because the new Tab stop changes its asserted order.

## Issues Encountered

- None blocking.
- No focus or foreground flakes: the full gate passed 2191 tests with 0 failures on the first run.

## Known Stubs

None.

## Threat Flags

None beyond the plan's threat model:
- T-06-31: the extra confirmation, with Cancel or "Delete ITEMs only" focused, and the deletion only after `File.Move`.
- T-06-32: `ReferencedByItemsOutside` over every ITEM outside the export; folders are excluded.
- T-06-33: one transaction, and files only after the commit.
- T-06-SC: no package was added.

## User Setup Required

None.

## Next Phase Readiness

- **Plan 06-26:** spec write-back items 1-6 above.
- **Composition root:** `ArchivePageViewModel` is created with `ActivatorUtilities`, which resolves the registered `ManagedFileStore` singleton for the new optional parameter. No change to `CompositionRoot.cs` was needed.
- **Requirements:** `REQUIREMENTS.md` was not changed by this executor. The orchestrator owns the shared-file writes; ARCH-07 is declared by this plan.
- **End-of-phase human-check:** coverage D9.

## Verification

- **Task 1 filter** (`ArchiveExportDelete|ArchitectureTests|ArchiveExportFlow|ConfirmationDialog|ArchiveReopen`): 73/73 passed. Re-run with DesignToken, DialogOverlay and TabStop: 111/111.
- **Task 2 filter** (with BacklogDeleteFiles, ManagedFileSharedReference, ArchitectureTests and ArchiveExportFlow added): 210/210 passed.
- **Task 3 filter** (`ExportDialogViewModel|ArchiveExportDelete|TabStop|ArchiveExportFlow|DesignToken`): 107/107 passed.
- **`scripts/verify.ps1`:** VERIFY PASSED (2191 passed, 0 failed, 2 skipped by design).
- **Acceptance greps:**
  - `public void DeleteExported`: 1.
  - `ArchiveService.cs` in ArchitectureTests: 2.
  - `IsConfirmNeutral` in the view model: 1.
  - "They were deleted from Todo2026.": 1.
  - `ReferencedByItemsOutside`: 2.
  - "Delete ITEMs and files" in the export partial: 1.
  - "Delete ITEM and its files?": 1.
  - `ExportDialog.DocxWarning`: 1.
  - "Choose JSON to keep it.": 1.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-12-01*

## Self-Check: PASSED

- Created files exist on disk: `tests/Todo2026.Tests/ArchiveExportDeleteTests.cs`, this SUMMARY.
- All plan commits are ancestors of HEAD on this branch: `e71b269`, `29e1cbe`, `933c44a`, `0b30b57`, `acf9fd0`, `bf80507`, `7821953`.
- The acceptance greps and `scripts/verify.ps1` passed (see Verification).
