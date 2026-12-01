---
phase: 06-archive-settings-completion
plan: 12
subsystem: ui
tags: [wpf, mvvm, export, busy-state, dialogs, file-io, archive]

requires:
  - phase: 06-archive-settings-completion
    provides: "06-11 ArchiveExporter (temp file beside the target, File.Move overwrite), ExportDialogViewModel/View, ArchivePageViewModel.Export.cs; 06-10 BusyDialogViewModel pattern and the MainWindow.OnClosing busy guard"
provides:
  - "ExportDialogViewModel busy state: IsBusy (init), IsEditable, StatusText ('Exporting…' or the count line), Finish(), never-executable Cancel while busy, seeded constructor parameter `ExportRequest? previous`"
  - "ExportDialogView: From, To, format group and both buttons bound to IsEditable; status line; Esc and Enter swallowed while busy; the panel takes the focus in the busy state"
  - "ArchivePageViewModel.Export.cs: busy dialog shown unawaited after Save As, finished in finally, notice posted after it closed; Save As initial folder = LastFolder ?? Documents; 6a cause via ArchiveExporter.DescribeFailure"
  - "ArchiveExporter: LastFolder (session memory), ExportTargetInUseException + InUseCause, DescribeFailure, test seam BeforeMoveForTests"
  - "MainWindow.OnClosing refuses closing while the export dialog is busy"
affects: [06-13, 06-24, 06-26, ARCHIVE export, MainWindow close guard]

actuals:
  tokens: 13600
  tasks: 2
  commits: 4
plan_head_before: b2769e96efd67d59be825f7484258092f1c34e51
plan_head_after: 56d77f1ab01519afb2b2cc01a8af87a4bfa2dc76

tech-stack:
  added: []
  patterns:
    - "Busy state of an input dialog: a new instance of the same dialog seeded with the confirmed request and IsBusy = true, shown unawaited, finished in finally; the notice is posted only after it closed"
    - "Locked-target classification: a replace that fails with access denied is re-checked with an exclusive open of the target; a sharing violation there means 'open in another program'"

key-files:
  created:
    - tests/Todo2026.Tests/ArchiveExporterTests.cs
  modified:
    - src/Todo2026.App/ViewModels/Dialogs/ExportDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml.cs
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs
    - src/Todo2026.App/Services/Export/ArchiveExporter.cs
    - src/Todo2026.App/Views/MainWindow.xaml.cs
    - tests/Todo2026.Tests/ArchiveExportFlowTests.cs
    - tests/Todo2026.Tests/ExportDialogViewModelTests.cs

key-decisions:
  - "A target held open by another program gets its own 6a cause, 'The file is open in another program. Close it and export again.': Windows reports a locked replace as access denied, which StoreFailure would call 'no permission', and StoreFailure.InUse speaks of the data file and another Todo2026"
  - "While busy, the export dialog's CancelCommand is a never-executable command (as BusyDialogViewModel), because RelayCommand.Execute ignores CanExecute and generic dismissal paths call Current.CancelCommand.Execute"
  - "The busy view takes the keyboard focus itself (focusable, not a Tab stop, no focus rectangle) and swallows Esc and Enter, so nothing behind the scrim reacts to them"
  - "Finish completes the busy dialog with the seeded request (not null); the caller ignores the result"
  - "LastFolder moves only after a successful replace; a failed export keeps the previous folder"
  - "BeforeMoveForTests is public, like DataPathMover.AfterCopyForTests: the solution has no InternalsVisibleTo"

patterns-established:
  - "Seeded dialog instance: `new ExportDialogViewModel(oldest, newest, count, previous: request)`, the mechanism plan 06-13 reuses to return to the dialog with its inputs kept"

requirements-completed: [ARCH-05]

coverage:
  - id: D1
    description: "Busy export dialog view model: seeded with the confirmed request, 'Exporting…' in place of the count line, nothing editable, Confirm and Cancel disabled and inert, only Finish closes it"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ExportDialogViewModelTests.cs#Busy_ShowsExporting_WithTheConfirmedRequest_AndEnablesNothing, Busy_IgnoresConfirmAndCancel_OnlyFinishCompletesIt, NotBusy_ShowsTheCountLine_AndASeededDialogKeepsTheInputs, NotBusy_StatusTextFollowsTheCount"
        status: pass
    human_judgment: false
  - id: D2
    description: "Page flow with a paused writer: after Save As the busy dialog is open, Export cannot run, nothing closes it, no file at the target yet; it closes before 'Export complete' or the 6a notice is posted"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportFlowTests.cs#WhileTheFileIsWritten_TheBusyExportDialogIsShown_AndNothingCanRun, TheBusyDialog_ClosesBeforeExportCompleteIsPosted, AFailingWrite_ClosesTheBusyDialog_BeforeTheFailureNotice"
        status: pass
    human_judgment: false
  - id: D3
    description: "Busy dialog in the real overlay: every control disabled, Esc and Enter change nothing; the real MainWindow refuses to close while the export dialog is busy"
    requirement: ARCH-05
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveExportFlowTests.cs#DialogView_Busy_ShowsExporting_DisablesEveryControl_AndIgnoresEscAndEnter, MainWindow_WhileTheExportDialogIsBusy_CannotBeClosed"
        status: pass
    human_judgment: false
  - id: D4
    description: "6a failure matrix of the write: target held open (throws ExportTargetInUseException, bytes kept), missing folder (nothing created), writer failure before the move (existing target kept); no '.tmp' left in any case"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExporterTests.cs#WriteAsync_ToATargetHeldOpen_*, WriteAsync_IntoAFolderThatDoesNotExist_*, WriteAsync_WhenTheWriteFailsBeforeTheMove_*, DescribeFailure_*"
        status: pass
    human_judgment: false
  - id: D5
    description: "6a on the page: one notice 'The archive could not be exported' ending 'Your data is unchanged.', with the store, the Data Path files and both histories unchanged, for each failure kind"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportFlowTests.cs#ExportToAFileOpenInAnotherProgram_SaysSo_AndChangesNothing, ExportIntoAFolderThatNoLongerExists_SaysSo_AndCreatesNothing, AWriterFailure_KeepsTheExistingFile_AndChangesNothing"
        status: pass
    human_judgment: false
  - id: D6
    description: "Session folder: Save As opens in the folder of the last successful export, a failed export keeps it, a new exporter (restart, reload) starts in Documents"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExporterTests.cs#LastFolder_*; tests/Todo2026.Tests/ArchiveExportFlowTests.cs#SaveAs_OpensInTheFolderOfTheLastExport_AndANewRootStartsInDocuments, AFailedExport_KeepsTheRememberedFolder"
        status: pass
    human_judgment: false
  - id: D7
    description: "Idempotency: the same range exported twice to the same file leaves one file with the same ITEMs in the same order, only exportedAt differs; data and histories unchanged"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExporterTests.cs#WriteAsync_Twice_ToTheSameFile_LeavesOneFile_WithTheSameItems; tests/Todo2026.Tests/ArchiveExportFlowTests.cs#ExportingTheSameRangeTwice_ToTheSameFile_KeepsTheSameItems_AndChangesNoData"
        status: pass
    human_judgment: false
  - id: D8
    description: "Real-desktop check: export to a file open in Word shows 'Exporting…' with everything greyed, then the in-use notice, and the Word file is untouched; the next Save As opens in the last folder"
    requirement: ARCH-05
    verification: []
    human_judgment: true
    rationale: "The plan's end-of-phase human-check: a real Word lock, the real Save As dialog and the visual greyed state are not reproducible in unit tests"
  - id: D9
    description: "Process killed during the write: the target keeps its content and at most one '<name>.<guid>.tmp' remains"
    requirement: ARCH-05
    verification: []
    human_judgment: true
    rationale: "Must-have marked backstop: follows from the temp-then-move design (the target is replaced only by File.Move); killing the process mid-write is not automated"

duration: 11min
completed: 2026-12-01
status: complete
---

# Phase 6 Plan 12: Export busy state, 6a failure matrix and session folder Summary

**While the file is written, the export dialog comes back in a locked "Exporting…" state that nothing can dismiss and the window cannot be closed under. A failed write names the cause, including a target open in Word, and never damages an existing file. Save As opens in the folder of the last successful export of the session.**

## Performance

- **Duration:** about 11 min
- **Started:** 2026-12-01T17:45:02Z
- **Completed:** 2026-12-01T17:56Z
- **Tasks:** 2 of 2
- **Files modified:** 9 (1 created, 8 modified)

## Accomplishments

- **Busy export dialog (D-22, Pitfall 13).** After Save As, the page shows a new `ExportDialogViewModel` seeded with the confirmed request and with `IsBusy = true`. It is not awaited. The line "Exporting…" replaces the count line, and From, To, the format group and both buttons are disabled. Esc and Enter are swallowed. Neither Cancel nor any generic dismissal can close the dialog. It closes in `finally` when the write ends, and only then is "Export complete" or the 6a notice posted.
- **Close guard (Pitfall 18).** `MainWindow.OnClosing` cancels the close while `Dialogs.Current` is a busy `ExportDialogViewModel`, as it already did for the Data Path move's `BusyDialogViewModel`.
- **6a matrix.** All three failures leave the target as it was and no `.tmp` file in the folder:
  - a target held open by another handle;
  - a target folder that does not exist (nothing is created);
  - a writer failure after the temp file and before the move.
  
  On the page, each failure posts one notice, and the store, the Data Path files and both histories are unchanged.
- **Plain cause for a locked target.** Windows reports a replace of a file held open elsewhere as "access denied". After such a failure the exporter tries an exclusive open of the target. If that open hits a sharing violation, the exporter throws `ExportTargetInUseException`, and the notice reads "The file is open in another program. Close it and export again." Every other cause still uses `StoreFailure.Describe`.
- **Session folder.** `ArchiveExporter.LastFolder` is set only after a successful replace. Save As opens in that folder, or in Documents when it is not set. The exporter is a singleton of the composition root, so a restart or a Data Path reload starts with no folder again.
- **Exporting twice:** the same range written twice to the same file leaves one file with identical `items`. Only `exportedAt` differs.

## Task Commits

1. **Task 1 (tracer): busy export dialog, close guard**
   - `0398bbe` (test, RED)
   - `812dd71` (feat, GREEN)
2. **Task 2: 6a matrix, in-use cause, session folder, export twice**
   - `aa45b45` (test, RED)
   - `56d77f1` (feat, GREEN)

**Plan metadata:** committed with this SUMMARY.

## TDD Gate Compliance

- **Task 1, RED (`0398bbe`):** all 9 new rows failed on their planned assertions against compile-only stubs. The stubs were `StatusText => CountText`, a no-op `Finish`, a constructor that ignored `previous`, and a seam that was never awaited. The failures were:
  - a null busy dialog;
  - "Exporting…" expected but the count line found;
  - the busy dialog cancelled by Cancel or Esc;
  - the MainWindow closing.
- **Task 2, RED (`aa45b45`):** 6 rows failed on their planned assertions:
  - `UnauthorizedAccessException` instead of `ExportTargetInUseException`;
  - `LastFolder` null;
  - the in-use cause missing in `DescribeFailure` and on the page;
  - Save As opening in Documents instead of the last folder (two rows).
- **Regression evidence:** 5 Task 2 rows were green from the start, because 06-11's temp-then-move write and Task 1's seam already provided them:
  - missing folder (exporter and page rows);
  - writer failure before the move (exporter and page rows);
  - export twice.
- MSTest console output is not a format `tdd-red-evidence` classifies, so the RED assessment above is semantic only.
- **GREEN:** `812dd71` and `56d77f1` each follow their RED commit. No REFACTOR commit was needed.
- **Tracer gate:** the run is interactive and `human_verify_mode` is end-of-phase. The tracer's `<verify>` is automated only. Before expansion it was re-run together with the TabStop, DialogOverlay and ArchivePage suites, and passed 165/165.

## Files Created/Modified

- `src/Todo2026.App/ViewModels/Dialogs/ExportDialogViewModel.cs`: IsBusy, IsEditable, StatusText, Finish, the busy `CancelCommand` override, and the `previous` constructor parameter.
- `src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml`: `IsEnabled` bound to IsEditable on From, To, the format group and both buttons; the count line bound to StatusText.
- `src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml.cs`: Esc and Enter swallowed while busy, the arrows ignored, and the busy view focusable. It takes the focus on Loaded, or on DataContextChanged when the overlay reuses the view.
- `src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs`: the busy dialog around the write, the notice after it closes, `LastFolder` as the Save As folder, and the 6a cause from `DescribeFailure`.
- `src/Todo2026.App/Services/Export/ArchiveExporter.cs`: LastFolder, InUseCause, DescribeFailure, ReplaceTarget with the in-use probe, `ExportTargetInUseException`, and BeforeMoveForTests.
- `src/Todo2026.App/Views/MainWindow.xaml.cs`: the busy-export clause of the close guard.
- `tests/Todo2026.Tests/ArchiveExporterTests.cs` (new, 6 rows), `ArchiveExportFlowTests.cs` (+11 rows), `ExportDialogViewModelTests.cs` (+4 rows).

## Decisions Made

See `key-decisions` in the front matter. The decisions that refine the specs are listed below.

## Decisions needing spec write-back

These are for the USER at plan 06-26. Proposed text:

1. **ui-ux-specs 1.11 Dialogs, export dialog bullet (D-22; extends 06-11 write-back item 1):**
   > + While the file is written, the export dialog stays on screen with the confirmed values: "Exporting…" replaces the count line, From, To, the format (and the delete option) and both buttons are disabled, `Esc` and `Enter` do nothing, and the dialog cannot be cancelled. It closes when the write ends, before the completion or failure notice appears. Closing the main window meanwhile is refused, as during a Data Path move.
2. **system-use-cases *Export ARCHIVE* 6a (D-22; the same point as 06-11 write-back item 4):**
   > * 6a. Writing the file fails (no permission, disk full, file locked): the SYSTEM shows an error; nothing is deleted and all ITEMs are unchanged. + The file is written to a temporary file in the target folder that replaces the target only when complete, so a failure leaves no partial file and an existing file unchanged.
3. **ui-ux-specs 1.11 notices, export failure cause (refines 06-11 write-back item 2):**
   > + The cause of an export failure is a plain sentence. A target file open in another program reads "The file is open in another program. Close it and export again."; a missing folder, a missing permission or a full disk use the plain causes of the data-file errors.
4. **system-use-cases *Export ARCHIVE*, Additional Information (D-22):**
   > - The last folder used for an export is remembered for the session only, not persisted.
   > + The Save As dialog opens in the folder of the last successful export of the session (a failed export does not change it), otherwise in the USER's Documents folder. The folder is remembered for the session only, not persisted; it is forgotten when the application restarts or the Data Path changes.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] `BeforeMoveForTests` is public, not internal**
- **Found during:** Task 1 RED.
- **Issue:** The App assembly has no `InternalsVisibleTo`, so the tests could not see an internal seam.
- **Fix:** The seam is public, following the existing `DataPathMover.AfterCopyForTests` convention. It is documented as test-only, and the app never sets it.
- **Files modified:** `src/Todo2026.App/Services/Export/ArchiveExporter.cs`.
- **Committed in:** `0398bbe`, `812dd71`.

**2. [Rule 1 - Bug] A locked target was reported as "no permission" or as "another Todo2026"**
- **Found during:** Task 2. A scratch probe showed that `File.Move(overwrite: true)` over a file held open, under any share mode, throws `UnauthorizedAccessException` (0x80070005).
- **Issue:**
  - `StoreFailure.Describe` would turn this into "Todo2026 has no permission to read and write this folder or its data file."
  - Its own in-use text names "the data file" and "another Todo2026".
  - Both contradict the plan's human-check, "the notice says the file is open in another program".
- **Fix:**
  - `ReplaceTarget` re-checks the target with an exclusive open. A sharing violation there throws `ExportTargetInUseException`.
  - `ArchiveExporter.DescribeFailure` maps that exception, or any sharing or lock violation, to `InUseCause`. Every other failure still goes through `StoreFailure.Describe`.
  - A store read failure (`ArchivedDateRange`) keeps `StoreFailure.Describe`.
- **Files modified:** `src/Todo2026.App/Services/Export/ArchiveExporter.cs`, `src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs`.
- **Verification:** `WriteAsync_ToATargetHeldOpen_*`, `ExportToAFileOpenInAnotherProgram_SaysSo_AndChangesNothing`, `DescribeFailure_*`.
- **Committed in:** `56d77f1`.

**3. [Rule 2 - Missing Critical] The busy dialog has no executable Cancel, even through a direct Execute**
- **Found during:** Task 1.
- **Issue:** `RelayCommand.Execute` does not check `CanExecute`. `ItemPageViewModel.Close` and the view's Esc handler call `CancelCommand.Execute` directly, so a disabled Cancel alone would still close the busy dialog.
- **Fix:** While busy, `CancelCommand` returns a static never-executable no-op command, as `BusyDialogViewModel` does. `Confirm` also checks `!IsBusy`.
- **Verification:** `Busy_IgnoresConfirmAndCancel_OnlyFinishCompletesIt`, and the Cancel and Confirm calls in the page tracer row.
- **Committed in:** `812dd71`.

**4. [Rule 2 - Missing Critical] The keyboard focus in the busy state**
- **Found during:** Task 1.
- **Issue:** With every control disabled, the view's initial focus (Export or From) fails. The keyboard could then stay on an element behind the scrim, and Esc or Enter would reach the window instead of the dialog.
- **Fix:**
  - The view is focusable for programmatic focus only (not a Tab stop, no focus rectangle), as `BusyDialogView` is, and it takes the focus in the busy state.
  - The focus is also taken when the overlay reuses the view instance for the busy dialog (DataContextChanged, no Loaded).
  - Esc and Enter are marked handled while busy.
- **Verification:**
  - `DialogView_Busy_ShowsExporting_DisablesEveryControl_AndIgnoresEscAndEnter`.
  - The TabStop and DialogOverlay suites are green, so the Tab cycle of the normal dialog is unchanged.
- **Committed in:** `812dd71`.

---

**Total deviations:** 4 auto-fixed (1 blocking, 1 bug, 2 missing critical).
**Impact on plan:** No scope change. Every file is in the plan's `files_modified`.

## Issues Encountered

- None blocking.
- No focus or foreground flakes in this run: the full gate passed 2164 tests with 0 failures on the first run.

## Known Stubs

None.

## Threat Flags

| Flag | File | Description |
|------|------|-------------|
| threat_flag: file-access | src/Todo2026.App/Services/Export/ArchiveExporter.cs | After a failed replace, `IsHeldOpen` opens the existing target file with ReadWrite and FileShare.None, then closes it at once. Nothing is read or written. The probe runs only on the failure path, on the file the USER chose in Save As (the same trust boundary as T-06-29). |

## User Setup Required

None.

## Next Phase Readiness

- **Plan 06-13:**
  - The seeded constructor `ExportDialogViewModel(oldest, newest, count, previous: request)` is in place for returning to the dialog with its inputs kept.
  - The busy state should also disable the delete option once it exists: bind it to `IsEditable`.
  - The 6b deletion must happen after `busy.Finish()` and only on success.
- **Requirements:** `REQUIREMENTS.md` was not changed. ARCH-05 is also declared by 06-24 and 06-26, which have no SUMMARY yet, so the shared-ID gate (#2388) keeps it open. The orchestrator handoff asked to mark ARCH-05/ARCH-06 complete; that call is left to the orchestrator.
- **End-of-phase human-check:** coverage D8 (Word lock, greyed busy dialog, Save As folder).

## Verification

- **Task 1 filter** (`ArchiveExportFlow|ExportDialogViewModel|DataPathMoveFlow|ItemPageClose`): 93/93 passed.
- **Tracer re-run** with the TabStop, DialogOverlay and ArchivePage suites: 165/165 passed.
- **Task 2 filter** (`ArchiveExporter|ArchiveExportFlow|SafetyScan`): 50/50 passed.
- **`scripts/verify.ps1`:** VERIFY PASSED (2164 passed, 0 failed, 2 skipped by design).
- **Acceptance greps:**
  - "Exporting…" in `ExportDialogViewModel.cs`: 1.
  - "IsBusy = true" in `ArchivePageViewModel.Export.cs`: 1.
  - "busy.Finish()" in `ArchivePageViewModel.Export.cs`: 1.
  - "IsBusy" in `MainWindow.xaml.cs`: 1.
  - "LastFolder" in `ArchiveExporter.cs`: 2.
  - "LastFolder" in `ArchivePageViewModel.Export.cs`: 1.

## Self-Check: PASSED

- Created files exist on disk: `tests/Todo2026.Tests/ArchiveExporterTests.cs`, this SUMMARY.
- All plan commits are ancestors of HEAD on this branch: `0398bbe`, `812dd71`, `aa45b45`, `56d77f1`, `2a16bab`.
- The acceptance greps and `scripts/verify.ps1` passed (see Verification).

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-12-01*
