---
phase: 03-item-page-core
plan: 01
subsystem: core
tags: [csharp, dotnet, litedb, mstest, action-registry, tdd, reminder, draft]

requires:
  - phase: 02-backlog-core
    provides: BacklogService transaction pattern, ChangeHistory, ItemRepository, BacklogFixture, ActionRegistry rows
provides:
  - ItemDraft and ReminderDraft immutable Core records (value equality, From, ApplyTo, Normalized, SingleLine, TitleRequiredMessage)
  - ItemEditService.Save(Guid, ItemDraft) in one DataStore transaction, session history emptied after the commit
  - ReminderRules (TryParseInterval, NextOccurrenceAfter, IsRefreshable), pure and overflow-safe
  - Fourteen ITEM PAGE rows of ui-ux-specs 2.4 in the Action Registry (not window-level)
  - BacklogFixture.EditService and BacklogFixture.NewItemPage(Guid|Item)
affects: [03-03 ITEM PAGE view model, 03-04 dialogs, 03-06 page history, Phases 4-5 (Tags, Contents, Links join the draft)]

actuals:
  tokens: 21000
  tasks: 3
  commits: 5

tech-stack:
  added: []
  patterns:
    - "Immutable draft record compared by value against a baseline (draft != baseline = has changes)"
    - "Service transaction with an early no-op return, history cleared only after the commit"
    - "Closed-form long arithmetic for date recurrence (no loop, overflow to null)"
    - "One fixture helper constructs the ITEM PAGE in tests"

key-files:
  created:
    - src/Todo2026.Core/Backlog/ItemDraft.cs
    - src/Todo2026.Core/Backlog/ItemEditService.cs
    - src/Todo2026.Core/Backlog/ReminderRules.cs
    - tests/Todo2026.Tests/ItemDraftTests.cs
    - tests/Todo2026.Tests/ItemEditServiceTests.cs
    - tests/Todo2026.Tests/ReminderRulesTests.cs
  modified:
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - src/Todo2026.App/ViewModels/Dialogs/CaptureItemDialogViewModel.cs
    - tests/Todo2026.Tests/ActionRegistryConformanceTests.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
    - tests/Todo2026.Tests/SessionHistoryCommandsTests.cs

key-decisions:
  - "ItemEditService.Save returns the stored Item and treats a draft equal to the stored ITEM as a no-op (no write, LastModifiedDate and history kept)"
  - "Reminder interval below 1 is rejected in Core Save with ArgumentException, independent of the UI (ASVS V5)"
  - "IsRefreshable returns false (never throws) for a recurring Reminder whose interval is below 1"

patterns-established:
  - "ItemDraft.SingleLine is the one line-break rule for Title and Description (capture dialog and Save)"
  - "Dialog action rows get their own Surface: EditItem.CloseDialog, EditItem.ReminderDialog"

requirements-completed: [ITEM-01, ITEM-02, ITEM-07, ITEM-08, ITEM-09, ITEM-10, ITEM-19]

coverage:
  - id: D1
    description: "ItemEditService.Save writes Title, Description, Priority, Deadline and Reminder in one transaction, sets LastModifiedDate, leaves Status, dates and the BACKLOG ordering untouched"
    requirement: "ITEM-19"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs#Save_WritesTheDraftFields_SetsLastModifiedDate_AndKeepsTheRest"
        status: pass
    human_judgment: false
  - id: D2
    description: "A successful Save empties the session history after the commit; a failed Save rolls back and keeps it; an equal draft writes nothing"
    requirement: "ITEM-19"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs#Save_EmptiesTheSessionHistory_AfterTheCommit"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs#FailedSave_RollsBack_AndKeepsTheSessionHistory"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs#SavingAnEqualDraft_WritesNothing_AndKeepsTheHistory"
        status: pass
    human_judgment: false
  - id: D3
    description: "Blank Title and invalid Reminder interval are rejected by Save with nothing written; line breaks become single spaces; Save never reorders and Default order applies the saved Priority"
    requirement: "ITEM-01"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs#BlankTitle_IsRejected_AndNothingIsWritten"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs#ReminderWithIntervalZero_IsRejected_AndNothingIsWritten"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs#DefaultOrder_AfterSave_AppliesTheSavedPriority"
        status: pass
    human_judgment: false
  - id: D4
    description: "ItemDraft value equality, From/ApplyTo touching only the draft fields, shared SingleLine rule"
    requirement: "ITEM-02"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemDraftTests.cs#From_ThenApplyTo_ChangesOnlyTheDraftFields"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemDraftTests.cs#SingleLine_TurnsEachRunOfLineBreaksIntoOneSpace"
        status: pass
    human_judgment: false
  - id: D5
    description: "Reminder interval grammar (1..int.MaxValue, ASCII digits, empty is one-time) and next occurrence strictly after today, overflow-safe, with refresh availability"
    requirement: "ITEM-09, ITEM-10"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ReminderRulesTests.cs#TryParseInterval_RejectsEverythingElse"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ReminderRulesTests.cs#NextOccurrenceAfter_IsTheSmallestStepStrictlyAfterToday"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ReminderRulesTests.cs#IsRefreshable_IsFalseWhenTheNextOccurrenceOverflows"
        status: pass
    human_judgment: false
  - id: D6
    description: "Action Registry holds the EditItem rows of ui-ux-specs 2.4 with spec ids, labels and shortcuts; unsaved-changes dialog on its own surface; WindowLevel unchanged"
    requirement: "ITEM-07, ITEM-08"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionRegistryConformanceTests.cs#EditItemPageRows_AreOnTheEditItemSurface"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionRegistryConformanceTests.cs#EditItemCloseDialogRows_UseTheirOwnSurface"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionRegistryConformanceTests.cs#EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts"
        status: pass
    human_judgment: false

plan_head_before: abc30dd918f33babd45a2d949395ae321c06b5cd
plan_head_after: d6bc87706cccfb2744facbb5dbfa18eff347377a

duration: 25min
completed: 2026-11-17
status: complete
---

# Phase 3 Plan 01: ITEM PAGE Core Summary

**Transactional `ItemEditService.Save` over an immutable value-equal `ItemDraft`, pure overflow-safe `ReminderRules`, the ITEM PAGE rows of the Action Registry, and a single `NewItemPage` test seam, all in Core with no WPF dependency.**

## Performance

- **Duration:** about 25 min
- **Started:** 2026-11-17T13:40Z (approximate; the start time was not captured before the first commit)
- **Completed:** 2026-11-17T14:30Z
- **Tasks:** 3
- **Files modified:** 12 (6 created, 6 modified)

## Accomplishments

- `ItemEditService.Save` writes the five draft fields in one `DataStore.InTransaction`, sets `LastModifiedDate` to the injected today only when the data changed, never touches the BACKLOG ordering, and empties the session history after the commit. A failed Save (ITEM removed behind the service) rolls back byte-equal and keeps every history step.
- `ReminderRules` implements the D-06 interval grammar and the spike-verified next-occurrence table in closed form (`long` arithmetic, null past `DateOnly.MaxValue`, no loop).
- The registry carries all fourteen ITEM PAGE rows of ui-ux-specs 2.4 realized this phase; the unsaved-changes dialog (`EditItem.CloseDialog`) and Reminder editor (`EditItem.ReminderDialog`) sit on their own surfaces, so their Esc never collides with `EditItem.Close`. `WindowLevel` is unchanged.
- `BacklogFixture.NewItemPage` is now the only place tests construct the ITEM PAGE view model for the BACKLOG and session-history tests, so plan 03-03's constructor change touches one helper.

## Task Commits

1. **Task 1: Tracer, Save through ItemEditService into LiteDB** - `407292b` (feat)
2. **Task 2 RED: failing Reminder rule tests** - `2708ea9` (test)
3. **Task 2 GREEN: Reminder rules and Save interval validation** - `8243cec` (feat)
4. **Task 3 RED: failing registry conformance tests** - `e94282f` (test)
5. **Task 3 GREEN: registry rows and NewItemPage seam** - `d6bc877` (feat)

**Plan metadata:** committed with this SUMMARY (docs).

## TDD Evidence

Task 1 is the tracer: tests and implementation were written together and committed green (the full suite was green before the commit; the tracer feedback gate re-ran `scripts/verify.ps1`, `VERIFY PASSED`, then expansion continued: tracer verified end to end).

**Task 2 RED** (`2708ea9`): `ReminderRules` shell returning wrong constants (`false`/`null`) so tests compile and fail on assertions. Run: 20 failed, 32 passed, 0 build errors, in `ReminderRulesTests` (every `TryParseInterval_Accepts...` row, all `NextOccurrenceAfter` accept rows, `ReachesTheLastDateExactly`, both `RejectsAnIntervalBelowOne` rows, the two `IsRefreshable_IsTrue...` tests) and `ItemEditServiceTests.ReminderWithIntervalZero_IsRejected_AndNothingIsWritten` (2 rows). `semanticAssessment`: the target tests executed and failed on their planned behaviour assertions (expected value/exception vs the shell's constant), not on setup, discovery or compile faults. The rows that already pass on the shell are the rejection and false-by-default rows, which is expected for a wrong-constant shell. `gsd check tdd-red-evidence` was not run: it supports TAP, JUnit XML, swift-testing, unittest and go output, and this project's `dotnet test` console report (localised, Italian) is none of those; the assessment above is manual.
**Task 2 GREEN** (`8243cec`): 52/52 in the filter, then full `scripts/verify.ps1` 505 passed, `VERIFY PASSED`.

**Task 3 RED** (`e94282f`): `EditItemPageRows_AreOnTheEditItemSurface` and `EditItemCloseDialogRows_UseTheirOwnSurface` failed on `Assert.IsNotNull(action)` (rows not registered); the other 11 registry tests passed. Same classifier caveat as above; semantic assessment: failure is the planned assertion.
**Task 3 GREEN** (`d6bc877`): 94/94 in the filter, then `scripts/verify.ps1` 507 passed, 2 skipped (pre-existing), `VERIFY PASSED`.

## Files Created/Modified

- `src/Todo2026.Core/Backlog/ItemDraft.cs` - `ReminderDraft` and `ItemDraft` records, `From`, `ApplyTo`, `Normalized`, `SingleLine`, `IsTitleValid`, `TitleRequiredMessage`
- `src/Todo2026.Core/Backlog/ItemEditService.cs` - transactional `Save`, `Today()`
- `src/Todo2026.Core/Backlog/ReminderRules.cs` - interval grammar, next occurrence, refresh availability
- `src/Todo2026.Core/Actions/ActionRegistry.cs` - fourteen EditItem rows (17 to 31 definitions)
- `src/Todo2026.App/ViewModels/Dialogs/CaptureItemDialogViewModel.cs` - uses `ItemDraft.SingleLine`, private regex removed
- `tests/Todo2026.Tests/ItemDraftTests.cs`, `ItemEditServiceTests.cs`, `ReminderRulesTests.cs` - new Unit tests
- `tests/Todo2026.Tests/ActionRegistryConformanceTests.cs` - two new conformance tests
- `tests/Todo2026.Tests/Support/BacklogFixture.cs` - `EditService`, `NewItemPage(Guid)`, `NewItemPage(Item)`
- `tests/Todo2026.Tests/BacklogPageViewModelTests.cs`, `SessionHistoryCommandsTests.cs` - four call sites routed through the seam

## Decisions Made

- A draft equal to the stored ITEM is a no-op Save (no write, `LastModifiedDate` and history kept), implementing "LastModifiedDate is the date of the last edit of the ITEM's own data".
- The Reminder interval validation lives in Core `Save` (before the transaction), so a view bug cannot persist an invalid Reminder; `IsRefreshable` treats an interval below 1 as not refreshable instead of throwing.
- Task 1 shipped without the interval check so Task 2's RED test for it was a genuine failing test (the plan places that check in Task 2).

## Decisions needing spec write-back

No spec file was edited. The orchestrator writes this back after the USER confirms.

**D-09 (line breaks in Title and Description on the ITEM PAGE)** - `system-use-cases.md` (v1.54 -> 1.55), *Edit ITEM Title* and *Edit ITEM Description*, Additional Information:

```diff
-* Title is a single line of text.
+* Title is a single line of text. Line breaks in pasted text become single spaces when the edit is committed (the field loses focus or another action runs) and again at *Save ITEM*, as in *Create New ITEM*.
```

```diff
-* Description is a single line of text.
+* Description is a single line of text. Line breaks in pasted text become single spaces when the edit is committed and again at *Save ITEM*.
```

D-06 (interval grammar 1..int.MaxValue, overflow-safe Refresh) is implemented here; its spec diff is carried by plan 03-04. D-13 is already specified (*Undo Last Change* Additional Information); D-14 and D-15 are implementation decisions: no spec change.

## Probe assumption (single-process writes)

ITEM-19 concurrency: one process and one thread write the store (the Phase 1 file lock refuses a second Todo2026; every write runs on the UI thread), so no concurrent Save is modelled. A failed Save from the ITEM removed behind the service is covered (rollback, byte-equal snapshot, history intact).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] CA1861 on inline constant arrays in the new conformance test**
- **Found during:** Task 3 (RED test authoring)
- **Issue:** `new[] { "Ctrl+T" }` passed as an argument failed the build (warnings are errors).
- **Fix:** Added `static readonly string[] CtrlTOnly` and `CtrlSOnly` fields, matching the file's existing style.
- **Files modified:** tests/Todo2026.Tests/ActionRegistryConformanceTests.cs
- **Verification:** build and tests green
- **Committed in:** `e94282f`

---

**Total deviations:** 1 auto-fixed (1 blocking). **Impact on plan:** none; a style fix in new test code.

## Issues Encountered

- The machine locale is Italian, so the test summary reads `Superato!`/`Non superati` instead of `Passed!`/`Failed!`. The plan's `<fails_when>` text for `Passed!` therefore cannot match literally; the locale-independent `VERIFY PASSED` signal and the numeric summary were used. No WPF focus flakes occurred in any of the four full `verify.ps1` runs.
- `git` calls combined with `$(...)`/`&&` in one Bash command are refused by the worktree guard, so git commands were issued as separate plain calls (the per-plan ledger file `gsd-plan-head-before-03-01` was written with the known base SHA, which equals the verified spawn HEAD).

## Known Stubs

None.

## Threat Flags

None. All new surface is in-process Core logic covered by the plan's threat register (T-3-01 to T-3-04 mitigated and tested: interval parse and overflow tables, transactional Save with byte-equal rollback, history cleared after commit only, Core validation of Title and interval).

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

Plans 03-03 (ITEM PAGE view model, which changes the window-level list and the `BacklogFixture.NewItemPage` constructor call) and 03-04 (dialogs using `ItemDraft.TitleRequiredMessage`, `ReminderRules` and the `EditItem.CloseDialog`/`EditItem.ReminderDialog` rows) can proceed. No blockers.

## Self-Check: PASSED

- Created files exist: ItemDraft.cs, ItemEditService.cs, ReminderRules.cs, ItemDraftTests.cs, ItemEditServiceTests.cs, ReminderRulesTests.cs (verified by `git status` before each commit and by the passing build).
- Commits 407292b, 2708ea9, 8243cec, e94282f, d6bc877 are ancestors of HEAD.
- All acceptance_criteria greps returned the expected counts; `scripts/verify.ps1` printed `VERIFY PASSED` (507 passed, 0 failed, 2 pre-existing skips).

---
*Phase: 03-item-page-core*
*Completed: 2026-11-17*
