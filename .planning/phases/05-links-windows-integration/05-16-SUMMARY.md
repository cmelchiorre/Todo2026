---
phase: 05-links-windows-integration
plan: 16
subsystem: ui
tags: [wpf, links, target-opener, confirmation-dialog, focus, security, tdd]

# Dependency graph
requires:
  - phase: 05-links-windows-integration (05-04)
    provides: TargetOpener with the marked slot between the existence checks and the association query; FakeTargetLauncher / FakeFileAssociation
  - phase: 05-links-windows-integration (05-02)
    provides: ExecutableTypes.RunsCode
provides:
  - "TargetOpener asks \"Open this file?\" (Open LINK 3d) for a file whose type runs code, returning OpenOutcome.Cancelled on Cancel/Esc/dismissal"
  - "ConfirmationDialogViewModel.FocusCancelFirst (init, default false)"
  - "ConfirmationDialogView CancelButton and its initial-focus rule"
affects: [05-links-windows-integration verification, UAT of Open LINK]

actuals:
  tokens: 10000
  tasks: 2
  commits: 4
plan_head_before: f355fb655b608d9b8f3697edc347f44b05f35e51
plan_head_after: e7351d7

tech-stack:
  added: []
  patterns:
    - "Confirmation whose safe answer is Cancel sets FocusCancelFirst; the view focuses CancelButton instead of ConfirmButton"
    - "Async UI-thread race tests: a queue SynchronizationContext stands in for the UI thread so a test can act exactly between a worker step and its continuation"

key-files:
  created: []
  modified:
    - src/Todo2026.App/Services/Links/TargetOpener.cs
    - src/Todo2026.App/ViewModels/Dialogs/ConfirmationDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml.cs
    - tests/Todo2026.Tests/TargetOpenerTests.cs
    - tests/Todo2026.Tests/ItemPageOpenLinkTests.cs
    - tests/Todo2026.Tests/ItemDialogsViewTests.cs

key-decisions:
  - "Confirmation message text: \"<file name> can run programs on this computer. Open it only if you trust it.\" (plan wording, file name only, not the full path)"
  - "The dialog-open re-check happens right before ShowAsync (after the worker checks), so a dialog opened meanwhile is never stacked on: Cancelled, no notice"
  - "Cancelled shows no notice (a USER choice is not a failure), consistent with the 05-04 outcome handling"

patterns-established:
  - "FocusCancelFirst: opt-in Cancel-first initial focus for confirmations, keeping ui-ux-specs 2.1 primary-button focus as the default"

requirements-completed: [ITEM-18]

coverage:
  - id: D1
    description: "A LINK to an existing file that runs code (setup.EXE) asks \"Open this file?\" naming the file, with Cancel and Open, before any association query or launch; Cancel starts nothing, Open starts it once"
    requirement: ITEM-18
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetOpenerTests.cs#AFileThatRunsCode_AsksFirst_NamingTheFile_WithCancelFocused"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetOpenerTests.cs#AFileThatRunsCode_Cancelled_StartsNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetOpenerTests.cs#AFileThatRunsCode_Confirmed_IsStartedOnce"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageOpenLinkTests.cs#OpeningALinkToAProgram_AsksFirst_AndCancelStartsNothing"
        status: pass
    human_judgment: false
  - id: D2
    description: "Existence check before the confirmation; folders (also tools.exe) and non-code files (a.exe.txt) never ask; a dialog opened during the worker checks is never stacked on"
    requirement: ITEM-18
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetOpenerTests.cs#AMissingFileThatWouldRunCode_IsMissing_WithoutAsking"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetOpenerTests.cs#AFolderNamedLikeAProgram_OpensWithoutAsking"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetOpenerTests.cs#AFileWhoseLastExtensionDoesNotRunCode_OpensWithoutAsking"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetOpenerTests.cs#ADialogOpenedDuringTheChecks_IsNotStackedOn_AndNothingStarts"
        status: pass
    human_judgment: false
  - id: D3
    description: "The confirmation view focuses Cancel when FocusCancelFirst is true (Esc is Cancel); every other confirmation keeps focus on Confirm"
    requirement: ITEM-18
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemDialogsViewTests.cs#ConfirmationDialog_WithFocusCancelFirst_FocusesCancel"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemDialogsViewTests.cs#ConfirmationDialog_ByDefault_FocusesConfirm"
        status: pass
    human_judgment: false
  - id: D4
    description: "D-04: Launched, Refused, Missing, NoApplication, Cancelled and Failed leave the page's Draft, HasChanges and PageUndoCount unchanged"
    requirement: ITEM-18
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageOpenLinkTests.cs#EveryOpenOutcome_LeavesTheDraftTheMarkAndTheStepsAlone"
        status: pass
    human_judgment: false
  - id: D5
    description: "In the Debug build a LINK to a .cmd file asks \"Open this file?\" with Cancel focused; Enter or Esc on the fresh dialog starts nothing"
    requirement: ITEM-18
    verification: []
    human_judgment: true
    rationale: "Plan human-check (end-of-phase UAT): real shell and real keyboard in the running app; tests never launch a real file"

duration: 9min
completed: 2026-11-25
status: complete
---

# Phase 5 Plan 16: "Open this file?" confirmation for code-running LINK targets Summary

**TargetOpener now asks "Open this file?" (Cancel focused, Open as the confirm button) before the association query for any existing file that ExecutableTypes.RunsCode accepts; Cancel/Esc/dismissal return Cancelled and launch nothing, and no open outcome touches the ITEM draft.**

## Performance

- **Duration:** about 9 min
- **Started:** 2026-11-25T15:38:46Z
- **Completed:** 2026-11-25T15:47:35Z
- **Tasks:** 2 (both TDD, RED then GREEN)
- **Files modified:** 7

## Accomplishments

- Open LINK 3d (D-01, D-17): a file that runs code asks first, after the exists / containment checks and before the association query, on the caller's (UI) thread. Folders never ask, not even one named `tools.exe`.
- When a dialog is already open by the time the worker checks finish, the opener adds no second dialog and returns `Cancelled` (ITEM-18 concurrency edge).
- `ConfirmationDialogViewModel.FocusCancelFirst` plus `ConfirmationDialogView.CancelButton`: a reflex Enter on a fresh "Open this file?" dialog cancels. Every existing confirmation (Undo/Redo, tag delete, ...) still focuses Confirm.
- D-04 is proven for all six outcomes on the page: Draft, HasChanges and PageUndoCount stay as they were.

## Task Commits

1. **Task 1 (tracer): "Open this file?" before a code-running file starts**
   - RED `27ec21f` (test): opener and page rows, plus the inert `FocusCancelFirst` init property so the tests compile
   - GREEN `397a42a` (feat): the confirmation step in `TargetOpener.OpenPathAsync`
   - Tracer feedback gate: reran the `<verify>` filter (57 passed, 0 failed) before expanding
2. **Task 2: Cancel gets the initial focus; six outcomes leave the draft alone**
   - RED `7567b1b` (test): real-window focus tests and the six-outcome page row
   - GREEN `e7351d7` (feat): `CancelButton` and its focus rule in `ConfirmationDialogView`

## TDD Gate Compliance

- **Task 1 RED:** 5 target tests failed for the intended reason. The 4 dialog rows timed out while waiting for a `ConfirmationDialogViewModel` that was never shown, because the opener did not ask yet. `ADialogOpenedDuringTheChecks...` failed its assertion `expected Cancelled, actual Launched`. The build compiled cleanly, and the guard rows (missing program, folder named `tools.exe`, `a.exe.txt`) already passed because that behaviour existed before.
- **Task 1 GREEN:** 57/57 passed.
- **Task 2 RED:** `ConfirmationDialog_WithFocusCancelFirst_FocusesCancel` failed on `Assert.AreSame(cancel, FocusedElement)` because Confirm had the focus. The six-outcome row and the default-focus row passed already: they are D-04 / 2.1 regression guards.
- **Task 2 GREEN:** 78/78 passed on the plan filter.
- **Classifier:** the MSTest console output is not a format the `tdd-red-evidence` classifier supports, so the RED evidence above was judged by reading the output, not machine-validated.
- **Commit order:** a `test(05-16)` commit comes before each `feat(05-16)` commit.

## Files Created/Modified

- `src/Todo2026.App/Services/Links/TargetOpener.cs`: the confirmation step (`ConfirmRunsCodeAsync`) through `ExecutableTypes.RunsCode`, plus the re-check that refuses to stack a second dialog.
- `src/Todo2026.App/ViewModels/Dialogs/ConfirmationDialogViewModel.cs`: `FocusCancelFirst { get; init; }`.
- `src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml(.cs)`: `x:Name="CancelButton"`; `OnLoaded` focuses Cancel when `FocusCancelFirst`, else Confirm. Both use the same input-priority dispatch.
- `tests/Todo2026.Tests/TargetOpenerTests.cs`: 7 new rows and a `QueueContext` UI-thread stand-in.
- `tests/Todo2026.Tests/ItemPageOpenLinkTests.cs`: the page tracer row and the six-outcome D-04 row.
- `tests/Todo2026.Tests/ItemDialogsViewTests.cs`: two real-window focus tests.

## Decisions Made

- **Message text:** follows the plan: `"{file name} can run programs on this computer. Open it only if you trust it."` It shows only the file name; the full path is already the caption tooltip.
- **No notice on Cancelled:** a cancel is the USER's own choice, not a failure. This matches what 05-04 already does with `Cancelled`.
- **Concurrency test without a production seam:** the race test installs a queue `SynchronizationContext` instead of adding a test-only hook to `TargetOpener`. The App project has no `InternalsVisibleTo`.

## Decisions needing spec write-back

These need the user's confirmation, then go into the spec with a `version` bump. Nothing in `.specs/` was edited.

- **Target:** `.specs/ui-ux-specs.md` section 1.11 Dialogs (and a cross-reference in 2.1 Confirmation, where the "primary button has the initial focus" rule needs this exception).
  ```diff
  + The "Open this file?" confirmation (Open LINK 3d) names the file, has the buttons Cancel and Open, and gives the
  + initial focus to Cancel, so Enter on an unread dialog opens nothing; Esc and every dismissal are Cancel.
  ```
  In 2.1 Confirmation:
  ```diff
  - The primary button has the initial focus.
  + The primary button has the initial focus, except in a confirmation whose safe answer is Cancel
  + ("Open this file?", Open LINK 3d), where Cancel has it.
  ```
  (D-17. The exact wording of the existing 2.1 sentence should be checked when it is applied.)
- **Target:** `.specs/system-use-cases.md` Open LINK 3d. If the spec gives no wording, record the message text: "Open this file?" / "<file name> can run programs on this computer. Open it only if you trust it." / buttons Cancel, Open.

## Conflicts between normative documents

- ui-ux-specs 2.1 Confirmation says the primary button has the initial focus. D-17 and this plan give the focus to Cancel for "Open this file?". This plan resolves it as an opt-in exception, `FocusCancelFirst`, with the default unchanged. The spec text needs the write-back above so the two stop disagreeing.

## Deviations from Plan

**1. [Rule 3 - Blocking] `FocusCancelFirst` landed in the RED commit of Task 1.**
- **Why:** the RED tests reference the property, and without it the test build fails, which is invalid RED evidence.
- **What was committed:** the inert `init` property only. Nothing reads it until the GREEN commits.

**Total deviations:** 1 (blocking, ordering only). No scope change.

## Issues Encountered

- **Flaky WPF test in the first full `verify.ps1` run:** `BacklogFilterViewTests.Esc_WithTheListOpen_ClosesOnlyThePopup_AndTheNextEscClearsTheFilter` failed on a popup/focus count. It passed alone and in the full rerun (`VERIFY PASSED`, 1448 passed, 2 ignored). This is the known focus/foreground flake class, likely triggered because the two parallel executors share the desktop. This plan does not touch that test or its code.
- **Line endings:** `sed` edits turned `TargetOpenerTests.cs` and `TargetOpener.cs` into LF in the working copy. Both were converted back to CRLF; git normalises line endings, so the diffs contain content changes only.

## Threat Flags

None. No new surface: the change narrows the existing open path. T-5-14 is mitigated (confirmation with Cancel focus); T-5-42 is accepted as planned; no packages were added.

## Parallel-execution notes

- Edited only files declared in the plan. Did not touch `ItemPageViewModel.Links.cs` (plan 05-06) or `ContentsEditorView.xaml.cs` (plan 05-05).
- The page test adds two private helpers (`PageWithLinks`, `CreateFile`) inside `ItemPageOpenLinkTests.cs`. Plan 05-06 does not own that file.

## User Setup Required

None.

## Next Phase Readiness

- The Open LINK alternate flows 2a, 3a, 3b, 3c and 3d are all in the one open policy.
- **UAT:** check the .cmd confirmation in the Debug build (D5).
- **Spec write-back:** pending as listed above.

## Self-Check: PASSED

- **Modified files:** all 7 present.
- **Commits:** 27ec21f, 397a42a, 7567b1b and e7351d7 are all on HEAD.
- **Acceptance greps:**
  - `FocusCancelFirst` in the VM: 1
  - "Open this file?" in TargetOpener: 1
  - `ExecutableTypes.RunsCode`: 1
  - `CancelButton` in the xaml: 1
  - `FocusCancelFirst` in the xaml.cs: 2
  - the test name: 1
- **Full gate:** `VERIFY PASSED`.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-25*
