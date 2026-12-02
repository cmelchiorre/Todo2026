---
phase: 06-archive-settings-completion
plan: 18
subsystem: item-page-contents-and-filter
tags: [wpf, richtextbox, xamlwriter, fuzzy-search, unicode, rune, undo, hardening]

requires:
  - phase: 06-archive-settings-completion
    provides: "plan 06-08 ARCHIVE filter (the ClearFilter pattern mirrored here), plan 06-15"
provides:
  - "SyncContents and the link dialog guard the Contents serialization: one notice, ContentsDirty stays true"
  - "TrySave refuses (returns false, writes nothing) while the Contents is still dirty"
  - "IPendingEdit.Flush reports failure, so page Undo and Redo never run over unsynchronized typing"
  - "BACKLOG ClearFilter restores the field text when its refresh fails (WR-03)"
  - "FuzzyScorer.Tokenize iterates code points (Rune): letters outside the BMP are word characters (IN-05)"
affects: [phase-06-verification]

actuals:
  tokens: 6326
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "A serializer failure is one calm notice plus a dirty flag that stays set; the draft and the editor keep the typing"
    - "IPendingEdit.Flush returns false to veto the Undo or Redo that would replace pending typing"

key-files:
  created: []
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs
    - src/Todo2026.App/Services/SessionHistoryCommands.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.Filter.cs
    - src/Todo2026.Core/Search/FuzzyScorer.cs
    - tests/Todo2026.Tests/ItemPageContentsTests.cs
    - tests/Todo2026.Tests/SessionHistoryCommandsTests.cs
    - tests/Todo2026.Tests/BacklogFilterViewModelTests.cs
    - tests/Todo2026.Tests/FuzzyScorerTests.cs
    - tests/Todo2026.Tests/ArchiveFilterTests.cs

key-decisions:
  - "The serialization notice carries the exception's own message as its cause (not StoreFailure.Describe): the failure is not a storage failure, and Describe would print 'The path is not a valid folder path.' for an ArgumentException"
  - "IPendingEdit.Flush now returns bool; SessionHistoryCommands skips the Undo or Redo when it returns false, so the typing the serializer could not read is never replaced by a restore"
  - "ClearFilter restores FilterText from a previousText captured before the clear (the plan's approach), keeping the clear-then-refresh order"

requirements-completed: [ARCH-04]

duration: 75min
completed: 2026-12-02
status: complete
commits: 4
plan_head_before: d8faa57b40a2675d409b42f1a4571d7afbcbd38f
plan_head_after: 6cff1cd99f506281834619ff065d41c1013322e0
---

# Phase 6 Plan 18: Contents serialization guard, honest Clear and code-point search Summary

**A Contents the XamlWriter cannot serialize now gives one "The Contents could not be saved" notice and keeps the typing (Save, Close, Undo, Redo, debounce, link dialog), the BACKLOG Clear no longer hides an applied filter when its refresh fails, and FuzzyScorer tokenizes by Rune so "𝐀𝐁𝐂 report" is found on the BACKLOG and the ARCHIVE.**

## Performance

- **Duration:** about 75 min
- **Tasks:** 2 (tracer + auto, both TDD)
- **Files modified:** 11

## Accomplishments

- WR-04 (tracer): `SyncContents` and `EditLinkAsync` catch a serializer failure, show one notice (title "The Contents could not be saved", the cause, "Your data is unchanged."), and leave `ContentsDirty` true. `TrySave` returns false before any store write while the Contents is dirty. The link failure marks the Contents dirty (the editor holds a link the draft does not) and pushes no "Set link" step. A later successful sync lets Save succeed and adds no notice.
- WR-03: BACKLOG `ClearFilter` puts the previous text back when `RefreshFiltered` keeps the previous filter, so text, filter and list agree (the "The list could not be refreshed" notice is shown once).
- IN-05: `FuzzyScorer.Tokenize` iterates `EnumerateRunes()` with `Rune.IsLetterOrDigit` and `Rune.GetUnicodeCategory`; BMP output is unchanged, an unpaired surrogate reads as U+FFFD (a separator), the existing invalid-Unicode row stays green.
- SC-10 closed as built: no code or spec change (architectural-decisions 1.4a already records the constants).

## Task Commits

1. **Task 1 (tracer): unserializable Contents** - RED `c55804c` (test), GREEN `7c0828c` (feat)
2. **Task 2: honest Clear and Rune tokenization** - RED `747051c` (test), GREEN `6cff1cd` (feat)

**Plan metadata:** the SUMMARY commit follows (docs).

## TDD Gate Compliance

- Task 1 RED: four new tests in `ItemPageContentsTests` (Save, Close, Undo, EditLink). Observed: the test host crashed with `Unhandled exception. System.InvalidOperationException: cannot write` from `ItemPageViewModel.SyncContents` (via `ConfirmLeaveAsync`, and via `Flush` from the Undo command), which is exactly the planned failure (the exception reaching the global handler). Semantic assessment: the target tests executed and failed for the planned reason; the dotnet console/TRX output is not a format `gsd_run check tdd-red-evidence` supports, so the classifier was not run.
- Task 1 GREEN: 138 tests of the plan filter plus 15 `ContentsLink` tests pass.
- Task 2 RED: four target tests failed on their assertions (Tokenize returned 1 token instead of 2, the BACKLOG and ARCHIVE searches returned the wrong count, Clear left `FilterText` empty instead of "pay rent"). Semantic assessment: all four fail on the planned assertion.
- Task 2 GREEN: 116 filter tests pass. REFACTOR: none needed.
- RED precedes GREEN for both tasks.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing critical] Undo and Redo must not run over typing the serializer could not read**
- **Found during:** Task 1 (the prohibition "MUST NOT drop or overwrite the USER's typed Contents")
- **Issue:** after a failed flush, `SessionHistoryCommands` would still run the Undo or Redo, whose restore sets `ContentsDirty = false` and reloads the editor, dropping the typing.
- **Fix:** `IPendingEdit.Flush` returns `bool`; `ItemPageViewModel.Flush` retries the Contents sync even when no visit is open and returns `!ContentsDirty`; `SessionHistoryCommands.ExecuteUndoAsync` and `ExecuteRedoAsync` return when it is false.
- **Files modified:** `SessionHistoryCommands.cs`, `ItemPageViewModel.History.cs`, `SessionHistoryCommandsTests.cs` (the fake pending edit returns true)
- **Verification:** `Undo_WhenTheContentsCannotBeSerialized_...` and the 138-test filter
- **Committed in:** `7c0828c`

**2. [Rule 1 - Bug] Notice cause text**
- **Found during:** Task 1
- **Issue:** the plan names `StoreFailure.Describe(ex)`, which maps `ArgumentException` to "The path is not a valid folder path." and unknown exceptions to "The system reported: ...", wrong for a serializer failure.
- **Fix:** the cause is the exception's own message (a full stop added when missing), then "Your data is unchanged."
- **Committed in:** `7c0828c`

**3. [Rule 2 - Missing critical] The link dialog is not opened when the typing before it could not be serialized**
- **Found during:** Task 1
- **Issue:** `FlushTextEdit` failing would otherwise let the dialog open and the final `Serialize` fail a second time with a second notice.
- **Fix:** `EditLinkAsync` returns after the flush when `ContentsDirty` is still true.
- **Committed in:** `7c0828c`

**Total deviations:** 3 auto-fixed (2 missing critical, 1 bug). **Impact:** all within the plan's intent (the prohibition and "one notice"); one extra source file (`SessionHistoryCommands.cs`) and one extra test file (`SessionHistoryCommandsTests.cs`, a one-line fake change) were touched.

## Issues Encountered

- `scripts/verify.ps1` did not print `VERIFY PASSED`: the build and format steps passed, the test step reported 11 and then 12 failed tests, all WPF keyboard-focus or popup tests (`Focus_ReturnsToNewItem_...`, `Tab_AfterTextThatAddsNothing_...`, `Typing_OpensTheSharedPopup_...`, `DeadlineChosenInTheSelector_...`, ...), while two other plans were running tests on the same desktop. Re-running those 12 once left 3 failing; a second re-run left 2 (`Tab_AfterTextThatAddsNothing_...`, `Typing_OpensTheSharedPopup_...`). Those two fail identically on the plan's base commit `d8faa57` (checked with `git archive` into a scratch directory), so they are pre-existing and unrelated to this plan (not fixed, out of scope). Captured outputs: `...\scratchpad\verify2.txt` and `rerun.txt` in the session scratchpad.
- One focus test (`BacklogFilterViewTests.TextWithNoTokenAtTheCaret_ClosesTheList`) failed once in the Task 2 filter run and passed on the rerun.
- Every non-focus test of the full suite passed (2237 of 2251 in the last run, 2 skipped, 12 focus failures above).

## Decisions needing spec write-back (for the orchestrator and USER, not applied: `.specs/` is never edited by this plan)

1. `ui-ux-specs.md` 1.11 Failure notices: add "The Contents could not be saved", the cause, "Your data is unchanged." (D-30, WR-04). The cause is the exception's own message.
2. Optional wording, `architectural-decisions.md` 1.4a Normalization: "split on every code point that is not a letter or a digit" (the as-built Rune tokenization; the edit distance still counts UTF-16 units, so a token of astral letters is measured by its UTF-16 length).
3. None for SC-10 (1.4a already describes the as-built scoring).

## Known Stubs

None.

## Threat Flags

None. T-06-43 (unserializable Contents blocking Save, Close and Undo) and T-06-44 (field hiding an applied filter) are mitigated; T-06-SC: no package was added.

## Self-Check: PASSED

- `ItemPageViewModel.Contents.cs` contains "The Contents could not be saved" (1 match); `FuzzyScorer.cs` contains `EnumerateRunes` (1 match); `BacklogPageViewModel.Filter.cs` contains `previousText` (2 matches).
- Commits `c55804c`, `7c0828c`, `747051c`, `6cff1cd` are ancestors of HEAD.
- Plan filters: Task 1 filter 138 passed, 0 failed; Task 2 filter 116 passed, 0 failed. `scripts/verify.ps1`: build and format steps passed; test step blocked only by the pre-existing focus failures described above (VERIFY PASSED not printed).
