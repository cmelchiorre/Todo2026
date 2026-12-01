---
phase: 06-archive-settings-completion
plan: 11
subsystem: ui
tags: [wpf, mvvm, export, json, docx, openxml, archive, notifications]

requires:
  - phase: 06-archive-settings-completion
    provides: "06-01 ArchiveService/ArchivePageViewModel, 06-02 JsonArchiveWriter, 06-04 DocxArchiveWriter, 06-07 IFileDialogs + FakeFileDialogs, 06-08 ARCHIVE toolbar row, 06-10 DialogHost/busy patterns"
provides:
  - "ArchiveService.ArchivedDateRange / ItemsInRange (inclusive, ARCHIVE order, clones) / CountInRange / LocalNow"
  - "Services/Export/ArchiveExporter: ArchiveExportFormat {Json, Docx}, SuggestedFileName (ISO, invariant), Extension, FileFilter, WriteAsync (temp file beside the target, File.Move overwrite), DI singleton"
  - "NotificationKind {Error, Info}, Notification.Kind, NotificationCenter.ShowInfo; pastel-blue banner without icon for Info"
  - "ExportDialogViewModel (+ ExportRequest) and ExportDialogView: From/To calendar fields, format radio group, count line, range hint, Cancel/Export, Esc/Enter rules"
  - "ArchivePageViewModel.Export.cs: ExportCommand; header button Archive.Export"
affects: [06-12, 06-13, 06-26, ARCHIVE export, notices]

actuals:
  tokens: 20500
  tasks: 2
  commits: 4
plan_head_before: 79e9c826e9cb34420ec4a4e8ac50c2128b87a451
plan_head_after: 9c77f9cbedfe80179b9fa8ea59ca7ee7577bf234

tech-stack:
  added: []
  patterns:
    - "Export write: Task.Run over clones read on the UI thread; '<file>.<guid>.tmp' in the target folder, File.Move(overwrite: true), temp deleted best effort and the exception rethrown"
    - "Dialog-local Enter in PreviewKeyDown: skipped for a ButtonBase that is not a RadioButton and while a date popup is open"
    - "Optional trailing constructor parameters for new page services (ActivatorUtilities resolves them; the old constructor stays callable)"

key-files:
  created:
    - src/Todo2026.App/Services/Export/ArchiveExporter.cs
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs
    - src/Todo2026.App/ViewModels/Dialogs/ExportDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml.cs
    - tests/Todo2026.Tests/ArchiveExportFlowTests.cs
    - tests/Todo2026.Tests/ExportDialogViewModelTests.cs
  modified:
    - src/Todo2026.Core/Archive/ArchiveService.cs
    - src/Todo2026.App/Services/NotificationCenter.cs
    - src/Todo2026.App/Views/DashboardView.xaml
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
    - src/Todo2026.App/Views/ArchivePageView.xaml
    - src/Todo2026.App/CompositionRoot.cs

key-decisions:
  - "Initial focus of the export dialog is the Export button when the pre-filled range can be exported, else From (the confirmation-dialog pattern: the primary action)"
  - "From and To show only their value (no field labels, ui-ux-specs 1.11), separated by an en dash; 'From' and 'To' are the tooltips and automation names"
  - "The format radio buttons are the Style.Segment segments stacked vertically in a Style.Segments container: side by side the two D-20 labels are wider than the 480 px dialog"
  - "With From later than To the count line reads the empty-range text and the count is not read; the hint explains the disabled Export"
  - "Count is read once per date change (and once at open), never per binding read; a failing count read shows 0 instead of an error"
  - "ExportCommand is also disabled while it runs (AsyncRelayCommand), so an export cannot start twice before plan 06-12 adds the busy state"

patterns-established:
  - "Informational notice: NotificationCenter.ShowInfo + DataTrigger on Notification.Kind in the DASHBOARD banner template"

requirements-completed: [ARCH-05, ARCH-06]

coverage:
  - id: D1
    description: "The inclusive date range of the whole ARCHIVE: oldest/newest ArchivedDate, ITEMs on From and To included, ARCHIVE order, clones, From = To valid"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportFlowTests.cs#ArchivedDateRange_*, ItemsInRange_*"
        status: pass
    human_judgment: false
  - id: D2
    description: "Suggested name Todo2026-archive-<From>_<To>.<ext> in ISO dates under any culture; Save As filter per format; Documents as initial folder"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportFlowTests.cs#SuggestedFileName_UsesIsoDates_WhateverTheCulture, FileFilter_AndExtension_FollowTheFormat, Export_WritesTheWholeRange_ShowsExportComplete_AndChangesNoData"
        status: pass
    human_judgment: false
  - id: D3
    description: "Temp-file-then-move write: an existing target is replaced, no .tmp is left, a failed write deletes the temp file and shows 'The archive could not be exported'"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportFlowTests.cs#WriteAsync_Json_ReplacesAnExistingTarget_AndLeavesNoTempFile, WriteAsync_ThatFails_DeletesTheTempFile_AndThrows, AFailedWrite_ShowsTheExportFailure_AndLeavesNoTempFile"
        status: pass
    human_judgment: false
  - id: D4
    description: "Page flow: Export opens the pre-filled dialog, Save As, file written with every ITEM of the range, 'Export complete' Info notice; dialog or Save As cancel writes nothing; the page filter is ignored; histories and store unchanged; Export disabled on an empty ARCHIVE, while a dialog is open, without the services"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportFlowTests.cs#Export_*, Cancel*, OneArchivedItem_OpensTheDialogOnThatDay"
        status: pass
    human_judgment: false
  - id: D5
    description: "JSON and DOCX writers wired: JSON parses with itemCount and the range; DOCX opens with WordprocessingDocument and has zero OpenXmlValidator errors"
    requirement: ARCH-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveExportFlowTests.cs#WriteAsync_Json_*, Export_AsDocx_UsesTheDocxSaveAs_AndWritesAValidDocument"
        status: pass
    human_judgment: false
  - id: D6
    description: "Export dialog view model: count line, 2a empty range and From-after-To hint disable Export, JSON/DOCX choice"
    requirement: ARCH-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ExportDialogViewModelTests.cs"
        status: pass
    human_judgment: false
  - id: D7
    description: "Export dialog keyboard: Tab cycle From, To, format, Cancel, Export; arrows switch the format; Enter on a radio confirms, on Cancel cancels, swallowed while disabled; Esc closes an open popup first, then cancels"
    requirement: ARCH-05
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveExportFlowTests.cs#DialogView_*"
        status: pass
    human_judgment: false
  - id: D8
    description: "Look and feel on the Debug build: date fields in the USER's short date, calendar popups, count follows the dates, Export greyed for an empty range, the pastel-blue 'Export complete' banner, both files open (Word shows no unreadable content)"
    requirement: ARCH-05
    verification: []
    human_judgment: true
    rationale: "Visual style, real calendar popups under real input, and opening the files in Word cannot be proven by unit tests (the plan's end-of-phase human-check)"

duration: 15min
completed: 2026-12-01
status: complete
---

# Phase 6 Plan 11: Export ARCHIVE (JSON and DOCX) Summary

**Export button on the ARCHIVE header, a D-20 export dialog (calendar From/To, JSON/DOCX radio group, live count, range hint), Save As with the ISO suggested name, a temp-file-then-move write through JsonArchiveWriter or DocxArchiveWriter, and a pastel-blue "Export complete" notice.**

## Performance

- **Duration:** about 15 min
- **Started:** 2026-12-01T17:26:19Z
- **Completed:** 2026-12-01T17:41Z
- **Tasks:** 2 of 2
- **Files modified:** 14 (7 created, 7 modified)

## Accomplishments

- Core range reads on `ArchiveService`: oldest/newest ArchivedDate, inclusive `ItemsInRange` in ARCHIVE order as clones, `CountInRange`.
- `ArchiveExporter`: ISO invariant file name (checked under de-DE, en-US, th-TH, ar-SA), the filter per format, and a background write. The write goes to `<name>.<guid>.tmp` beside the target, is flushed, then replaces the target with `File.Move(overwrite: true)`. On any failure the temp file is deleted and the exception reaches the page.
- `NotificationCenter` has an informational kind. The DASHBOARD banner turns pastel blue and drops the error icon for it. Existing callers are unchanged.
- The export dialog has:
  - From and To date fields with the `DateSelectorView` popup (no Clear).
  - A stacked JSON/DOCX radio group: one Tab stop, the arrow keys switch the choice.
  - The count line "<n> ITEM(s) in this range" or "No items in this range.".
  - The peach hint for a range whose start is after its end.
  - The D-20 Esc and Enter rules.
- The page's `ExportCommand` is disabled while the ARCHIVE is empty, while any dialog is open, and while an export runs. It ignores the page's filter and sort. A cancel on the dialog or on Save As writes nothing. An export changes no data and leaves both histories as they were.

## Task Commits

1. **Task 1 (tracer): Export button, dialog, Save As, JSON written, "Export complete"**: `6778dcf` (test, RED), `515a9b4` (feat, GREEN)
2. **Task 2: count, range hint, DOCX choice, keys, Tab order**: `1cbd88c` (test, RED), `9c77f9c` (feat, GREEN)

**Plan metadata:** committed with this SUMMARY.

## TDD Gate Compliance

- **Task 1, RED (`6778dcf`):** 21 of the 22 new rows failed on their planned assertions against compile-only skeletons (empty strings, null ranges, a no-op `ShowInfo` and `ExportCommand`).
  - `ArchivedDateRange_IsNull_OnAnEmptyArchive` passed against the stub. The stub returns null, so that row is an edge check, not RED evidence.
  - The MSTest console output is not a format `tdd-red-evidence` classifies, so this assessment is semantic only.
- **Task 2, RED (`1cbd88c`):** 15 new rows failed. The view-model rows failed on assertions. The view rows threw because `ExportDialog.Count`, `.RangeHint`, `.Json` and `.Docx` did not exist yet.
  - The Esc, Enter-on-Cancel, day-pick and Cancel rows were green from the start. Task 1 had already built those parts, so they are regression evidence.
- **GREEN:** `515a9b4` and `9c77f9c` follow their RED commits. No REFACTOR commit was needed.
- **Tracer gate:** the run is interactive and `human_verify_mode` is end-of-phase. The tracer's `<verify>` is automated only, and its re-run was green (74/74) before expansion.

## Files Created/Modified

- `src/Todo2026.Core/Archive/ArchiveService.cs`: ArchivedDateRange, ItemsInRange, CountInRange, LocalNow.
- `src/Todo2026.App/Services/Export/ArchiveExporter.cs`: format enum, file name, filter, temp-file write.
- `src/Todo2026.App/Services/NotificationCenter.cs`: NotificationKind, Kind, ShowInfo.
- `src/Todo2026.App/Views/DashboardView.xaml`: the banner style switches on Kind (Info = pastel blue, no icon).
- `src/Todo2026.App/ViewModels/Dialogs/ExportDialogViewModel.cs`: the D-20 dialog state and ExportRequest.
- `src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml(.cs)`: the dialog panel, popups, keys.
- `src/Todo2026.App/Views/DialogOverlay.xaml`: DataTemplate for the export dialog.
- `src/Todo2026.App/ViewModels/ArchivePageViewModel.cs`: optional `IFileDialogs`/`ArchiveExporter` parameters, ExportCommand re-evaluation (TotalCount, dialog state), Dispose unsubscribes.
- `src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs`: the Export ARCHIVE flow.
- `src/Todo2026.App/Views/ArchivePageView.xaml`: `Archive.Export` in the header, right of Undo/Redo.
- `src/Todo2026.App/CompositionRoot.cs`: `AddSingleton<ArchiveExporter>()` in the ready block.
- `tests/Todo2026.Tests/ArchiveExportFlowTests.cs`, `tests/Todo2026.Tests/ExportDialogViewModelTests.cs`: 41 rows.

## Decisions Made

See `key-decisions` in the front matter. The ones that refine the specs are listed under "Decisions needing spec write-back" below.

## Decisions needing spec write-back

For the USER at plan 06-26. Proposed text:

1. **ui-ux-specs 1.11 Dialogs, new bullet "Export dialog" (D-20, without the delete option, which plan 06-13 adds):**
   > + **Export dialog** (*Export ARCHIVE*): heading "Export archive". From and To are date fields showing only their value (the USER's short date), side by side as "<From> – <To>", each opening the calendar popup of the Deadline (no Clear: both dates are required); "From" and "To" are their tooltips. The format is two radio buttons, "JSON - all data, structured" (default) and "DOCX - a document to read", one Tab stop, the arrow keys switch. Under them the count line "<n> ITEM(s) in this range" or "No items in this range." in secondary text, re-counted as a date changes. While From is later than To, "The start date must not be later than the end date." shows under the dates on the `Color.Pastel.Peach` pill. Buttons Cancel and Export (primary); Export is disabled while the range is empty or invalid and has the initial focus when enabled (otherwise From). Tab order: From, To, format, Cancel, Export. `Esc` cancels (a first `Esc` only closes an open calendar); `Enter` confirms while Export is enabled, except on a focused button (its own action) and inside an open calendar (`Enter` picks the day).
2. **ui-ux-specs 1.11 notices (D-23):**
   > + An informational notice reports a completed action: a `Color.Pastel.Blue` banner without an icon, dismissed like every notice. Export: "Export complete", "<n> ITEM(s) exported to <full path>.". The export failure is an error notice: "The archive could not be exported", the cause, "Your data is unchanged.".
3. **ui-ux-specs 2.5 `<Action:Archive.Export>` (D-01):**
   > - Button "Export" on the ARCHIVE PAGE, outside the filtering area.
   > + Button "Export" in the ARCHIVE PAGE header, right of Undo/Redo, outside the filtering area: secondary style, `arrow-up-tray` icon plus the text "Export". Disabled while the ARCHIVE is empty or a dialog is open. Opens the export dialog.
4. **system-use-cases *Export ARCHIVE*, Additional Information (D-22, informational):**
   > + The file is written to a temporary file in the target folder and then moved over the target, so a failed write leaves no partial file and an existing file unchanged.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing Critical] ExportCommand follows the dialog state through DialogHost.PropertyChanged**
- **Found during:** Task 1.
- **Issue:** The plan asks that `CanExport` be re-evaluated when the dialog state changes, but nothing raised that.
- **Fix:** The page subscribes to `DialogHost.PropertyChanged` (IsOpen) after its first refresh and unsubscribes in `Dispose`. `TotalCount` notifies `ExportCommand`.
- **Files modified:** `src/Todo2026.App/ViewModels/ArchivePageViewModel.cs`, `src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs`.
- **Verification:** `Export_IsDisabled_WhileADialogIsOpen` and `Export_IsDisabled_OnceTheLastArchivedItemIsReopened`.
- **Committed in:** `515a9b4`.

**2. [Rule 2 - Missing Critical] A failing range or count read never escapes as a raw error**
- **Found during:** Task 1.
- **Issue:** A store read failure in `ArchivedDateRange` or `CountInRange` would reach the global handler.
- **Fix:** `ArchivedDateRange` failing shows the 6a export-failure notice. A failing count shows 0, so Export stays disabled.
- **Files modified:** `src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs`.
- **Verification:** code review; the happy-path tests are unchanged.
- **Committed in:** `515a9b4`.

**3. [Rule 3 - Blocking] The code analyzers (CA1822, CA1861, warnings as errors) rejected the compile-only RED stubs and inline test arrays**
- **Fix:** The stubs read instance state, and the test arrays became `static readonly` fields.
- **Committed in:** `6778dcf`, `1cbd88c`.

---

**Total deviations:** 3 auto-fixed (2 missing critical, 1 blocking).
**Impact on plan:** No scope change. All files are inside the plan's `files_modified`.

## Issues Encountered

- None blocking.
- No focus or foreground flakes in this run: the full gate passed 2124/0 while executor 06-14 ran in parallel.

## Known Stubs

None.

## Threat Flags

None beyond the plan's threat model:
- T-06-27: the overwrite prompt plus the temp-then-move write.
- T-06-28: clones read on the UI thread, with no store access in `Task.Run`.

## User Setup Required

None.

## Next Phase Readiness

- **Plan 06-12:**
  - Can wrap `ExportAsync` with the busy state ("Exporting…"), the full failure matrix and the session folder memory.
  - The initial folder is passed in a single place: the `SaveAs` call in `ArchivePageViewModel.Export.cs`.
  - The window-close guard is not touched here.
- **Plan 06-13:** Can add the delete checkbox and the 3b confirmation. `ExportRequest` is the natural carrier for a `DeleteAfterExport` flag.
- **End-of-phase human-check:** the plan's Debug-build check of both formats (coverage D8).

## Verification

- Task 1 filter (`ArchiveExportFlow|ArchivePageViewModel|NotificationCenter|CompositionRoot|DesignToken`): 74/74 passed.
- Broader Archive, TabStop, DialogOverlay and Dashboard suites: 250/250 passed.
- Task 2 filter (`ExportDialogViewModel|ArchiveExportFlow|DocxArchiveWriter|TabStop|DesignToken`): 84/84 passed.
- `scripts/verify.ps1`: VERIFY PASSED (2124 passed, 0 failed, 2 skipped by design).
- Acceptance greps:
  - `AddSingleton<ArchiveExporter>`: 1.
  - `public void ShowInfo`: 1.
  - `ExportDialogViewModel` in DialogOverlay: 1.
  - `Archive.Export` in ArchivePageView: 2.
  - "No items in this range.": 1.
  - The range-hint sentence: 1.
  - `ExportDialog.Docx`: 1.

## Requirements Tracking

- `REQUIREMENTS.md` is not updated by this plan. ARCH-05 and ARCH-06 are also declared by 06-12, which has no SUMMARY yet, so the shared-ID gate (#2388) keeps them open until 06-12 completes.

## Self-Check: PASSED

- All 7 created files exist on disk.
- All plan commits are ancestors of HEAD on this branch: `6778dcf`, `515a9b4`, `1cbd88c`, `9c77f9c`, `62e5f8b`.
- The acceptance greps and `scripts/verify.ps1` passed (see Verification).

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-12-01*
