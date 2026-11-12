---
phase: 02-backlog-core
plan: 06
subsystem: ui
tags: [wpf, mvvm, default-ordering, stable-sort, snapshot-history, action-registry, heroicons]

requires:
  - phase: 02-backlog-core
    provides: "02-01 BacklogService, BacklogRepository.GetOrderedBacklog, Expiry; 02-03 snapshot history (BacklogSnapshot, Restore, Record); 02-05 Archive/Delete and the current BACKLOG page"
provides:
  - DefaultOrdering.Apply, a pure stable five-criteria sort (SCHEDULED, expired Deadline, expired Reminder, Priority, current order)
  - BacklogService.ApplyDefaultOrder as the snapshot step "Default order", returning false and writing nothing when the BACKLOG is already in default order (D-21)
  - BacklogPageViewModel.ApplyDefaultOrderCommand, always enabled, with the calm notice "The order could not be changed"
  - Toolbar row beneath the BACKLOG header with the Backlog.DefaultOrder button (Style.Button.Toolbar, Icon.Sort)
  - Registry row Backlog.ApplyDefaultOrder (Surface Backlog, label "Default order", no shortcut)
affects: [02-07, 02-08]

actuals:
  tokens: 14000
  tasks: 2
  commits: 3

tech-stack:
  added: []
  patterns:
    - "A reorder is a BacklogSnapshot pair with no ITEM changes and different ordering lists; Restore writes it, Record pushes it after the commit"
    - "A no-op is decided inside the transaction by comparing id sequences, before any write, so neither the store nor the history sees it"
    - "Stability of OrderBy/ThenBy is the fifth sort criterion: no explicit index key"

key-files:
  created:
    - src/Todo2026.Core/Backlog/DefaultOrdering.cs
    - tests/Todo2026.Tests/DefaultOrderingTests.cs
    - tests/Todo2026.Tests/DefaultOrderFlowTests.cs
  modified:
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.App/Views/BacklogPageView.xaml
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - src/Todo2026.App/Resources/Tokens/Icons.xaml
    - src/Todo2026.App/Resources/Icons.README.md
    - tests/Todo2026.Tests/BacklogServiceTests.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs

key-decisions:
  - "ApplyDefaultOrder reads the resolved current ordering (GetOrderedBacklog), sorts it, and compares the two id lists inside the same transaction that would write, so a no-op leaves store and history untouched"
  - "The history step has no affected ITEM (null), so Undo and Redo reveal no card"
  - "The Phase 2 button is always enabled; the page command has no CanExecute (Phase 4 disables it while filtered results are shown)"

patterns-established:
  - "Toolbar row: Grid with a star column reserved on the left for the Phase 4 filter field and an Auto column on the right for actions"

requirements-completed: [BKLG-09]

coverage:
  - id: D1
    description: "The Default order button in the toolbar row beneath the BACKLOG header reorders the BACKLOG by SCHEDULED, expired Deadline, expired Reminder, Priority (Highest first), then the current relative order, and the result survives a restart"
    requirement: BKLG-09
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DefaultOrderingTests.cs#AllCriteriaTogether"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DefaultOrderingTests.cs#TheCriteriaRankInOrder_ScheduledBeatsExpiredBeatsPriority"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DefaultOrderingTests.cs#TiesKeepTheCurrentOrder"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#ApplyDefaultOrder_PersistsTheSortedOrdering_AndPushesOneStep"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#ApplyDefaultOrderCommand_MovesTheExistingCards"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DefaultOrderFlowTests.cs#DefaultOrderButton_PutsTheScheduledItemFirst_AndItPersists"
        status: pass
    human_judgment: true
    rationale: "The tests prove the order and its persistence through the real composition; whether the toolbar row, the raised-surface button and the sort icon look right under the Backlog title is visual and not asserted"
  - id: D2
    description: "Expired is judged with the local date of the injected clock when Default order runs: a date of today or earlier is expired, tomorrow is not; a recurring Reminder in the past is expired; no dates means not expired"
    requirement: BKLG-09
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DefaultOrderingTests.cs#TodayCountsAsExpired_TomorrowDoesNot"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DefaultOrderingTests.cs#RecurringReminderInThePast_CountsAsExpired"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DefaultOrderingTests.cs#NoDeadlineAndNoReminder_AreNotExpired"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#ApplyDefaultOrder_UsesTheDayOfTheClock"
        status: pass
    human_judgment: false
  - id: D3
    description: "Default order is one session-history step that Undo reverts to the exact previous ordering and Redo re-applies, and it changes no ITEM field"
    requirement: BKLG-09
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#UndoAndRedoDefaultOrder_RestoreAndReapplyTheOrdering"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#ApplyDefaultOrder_ChangesNoItemField"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DefaultOrderFlowTests.cs#UndoButton_RestoresThePreviousOrder_AfterDefaultOrder"
        status: pass
    human_judgment: false
  - id: D4
    description: "On a BACKLOG already in default order (or empty) pressing Default order writes nothing, adds no history step and creates no ordering document, and the button stays enabled"
    requirement: BKLG-09
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#ApplyDefaultOrder_AlreadySorted_WritesNothing_AndAddsNoStep"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#ApplyDefaultOrder_Twice_SecondIsANoOp"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#ApplyDefaultOrder_EmptyBacklog_ReturnsFalse_AndCreatesNoOrdering"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#DefaultOrderCommand_StaysEnabled_WhenAlreadySorted"
        status: pass
    human_judgment: false
  - id: D5
    description: "A failed Default order shows the calm notice and leaves the ordering and the history unchanged"
    requirement: BKLG-09
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#FailedDefaultOrder_LeavesStoreAndHistoryUnchanged"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#FailedDefaultOrder_ShowsACalmNotice"
        status: pass
    human_judgment: false

duration: 20min
completed: 2026-11-12
status: complete
plan_head_before: 8159693d04eb34a42eeeaee88e80baa30efad286
plan_head_after: 444fa8d
commits: 3
---

# Phase 2 Plan 6: Default order Summary

**A "Default order" button in a new toolbar row beneath the BACKLOG header runs a pure stable sort (SCHEDULED, expired Deadline, expired Reminder, Priority, current order), persists the result as one undoable "Default order" step, and does nothing at all (no write, no step) when the BACKLOG is already sorted.**

## Performance

- **Duration:** about 20 min
- **Tasks:** 2 (Task 1 tracer, Task 2 TDD)
- **Commits:** 3 task commits (measured from the base `8159693`; `plan_head_after` is the short hash of the last task commit)
- **Files:** 12 changed by Task 1, 3 more tests by Task 2 RED, 1 by Task 2 GREEN
- **Final test count:** 319 passed, 2 ignored (baseline 296 passed, 2 ignored; +23 tests). `scripts/verify.ps1` prints `VERIFY PASSED`; the build has 0 warnings.

## Accomplishments

- **Sort (Task 1):** `DefaultOrdering.Apply(current, today)` is `OrderBy(Scheduled first).ThenBy(expired Deadline).ThenBy(expired Reminder).ThenBy((int)Priority)`; both expiry criteria go through `Expiry.IsExpired`. The fifth criterion (ties keep the current order) is the stability of `OrderBy`/`ThenBy`.
- **Service (Tasks 1 and 2):** `BacklogService.ApplyDefaultOrder()` reads `GetOrderedBacklog()` inside one transaction, sorts it against `Today()` (local date of the injected `TimeProvider`), and returns false before any write when the id sequence is unchanged (`SequenceEqual`, D-21). Otherwise it writes with `Restore(after, before)` (a `BacklogSnapshot` pair with no ITEM changes) and records the step `Default order` after the commit, with no affected ITEM. LastModifiedDate and every other ITEM field are untouched.
- **Page and toolbar (Task 1):** `ApplyDefaultOrderCommand` calls the service in `try`/`catch`, shows "The order could not be changed ... Your data is unchanged." on failure, then `Refresh()` so the existing card view models are moved, not rebuilt. `BacklogPageView.xaml` gets a new Auto row (row 1) between the header and the list: a two-column Grid whose left star column is empty (reserved for the Phase 4 filter field) and whose right Auto column holds `Backlog.DefaultOrder`, content = `Icon.Sort` (`Style.Icon.Small`) + "Default order", `ToolTip` and `AutomationProperties.Name` "Default order". All existing automation ids are kept; the list moved to row 2.
- **Style and icon:** `Style.Button.Toolbar` (rounded template, `Brush.SurfaceRaised` fill, `Brush.TextPrimary`, `Size.ButtonHeight`, `Inset.Control`); `Icon.Sort` = Heroicons v2.2.0 `bars-arrow-down` (path data joined from the SVG, README row added).
- **Registry:** `Backlog.ApplyDefaultOrder` (Surface Backlog, label "Default order", no shortcut, trigger text from the spec row) appended to `All`; the existing spec conformance test passes unchanged.

## Task Commits

1. **Task 1: Tracer, Default order button, sort, service step** - `e68cac5` (feat). Tracer gate: the task `<verify>` passed (107 tests) and the full `scripts/verify.ps1` passed (309 tests) before commit; automated-only verify, so no human checkpoint.
2. **Task 2: No-op rule, expiry boundary, failure** (TDD)
   - RED - `7bbb82c` (test)
   - GREEN - `444fa8d` (feat)

**Plan metadata:** the `docs(02-06)` commit that adds this SUMMARY follows.

## TDD Gate Compliance

- **Task 2 RED (`7bbb82c`):** 5 target tests failed (81 passed) in `BacklogServiceTests` and `BacklogPageViewModelTests`: `ApplyDefaultOrder_AlreadySorted_WritesNothing_AndAddsNoStep`, `ApplyDefaultOrder_Twice_SecondIsANoOp`, `ApplyDefaultOrder_EmptyBacklog_ReturnsFalse_AndCreatesNoOrdering`, `ApplyDefaultOrder_UsesTheDayOfTheClock`, `DefaultOrderCommand_StaysEnabled_WhenAlreadySorted`. Command: `dotnet test --filter "DefaultOrderingTests|BacklogServiceTests|BacklogPageViewModelTests"`, exit code non-zero. `semanticAssessment`: each failure was an `Assert` on the planned behavior (`IsFalse(changed)` got true; `UndoCount` 0 expected, 1 actual), not a build, discovery or fixture fault. `gsd_run check tdd-red-evidence` was not run (no adapter for the MSTest console report, as in earlier plans); evidence assessed by hand.
- **Passing at RED, by design:** `TodayCountsAsExpired_TomorrowDoesNot`, `RecurringReminderInThePast_CountsAsExpired`, `NoDeadlineAndNoReminder_AreNotExpired` (the expiry rule was already in Task 1 and `Expiry`; they pin the boundary), `FailedDefaultOrder_LeavesStoreAndHistoryUnchanged` and `FailedDefaultOrder_ShowsACalmNotice` (Task 1 already rolled back and caught; they pin it, and their ITEM set is deliberately not in default order so the no-op check cannot hide the failure).
- **Task 2 GREEN (`444fa8d`):** all tests pass (319). No REFACTOR commit.
- Task 1 is a `tracer` task (not TDD): tests and implementation were committed together after the gate.

## Decisions Made

- The no-op comparison runs inside the transaction and before `Restore`, so an already sorted or empty BACKLOG never opens a write (no ordering document is created for an empty BACKLOG).
- Step description is exactly `Default order` (no quoted Title, there is no single ITEM).
- The two failure tests seed an ITEM set that actually needs reordering (C SCHEDULED stored last); with an already sorted set the no-op rule would return before the write and the failure would never occur.

## Decisions needing spec update

For the orchestrator to present as spec diffs after confirmation (nothing under `.specs/` was edited):

1. **P2-14 Toolbar layout and no-op rule.** The sort button sits in a toolbar row beneath the BACKLOG header, on the right, label "Default order" with a `bars-arrow-down` icon (Heroicons) on a `Brush.SurfaceRaised` button; the left side is reserved for the Phase 4 filter field. When the BACKLOG is already in default order (or empty), the command writes nothing and records no history step, and stays enabled. Touches `ui-ux-specs.md` §2.3 row `Backlog.ApplyDefaultOrder` (location is only "in the filtering area") and `system-use-cases.md` *Order BACKLOG, Default Ordering* (no alternate flow for an already sorted BACKLOG).
2. **Step description and no reveal.** The history step reads `Default order` and reveals no card on Undo or Redo. Touches `system-use-cases.md` *Undo Last Change* where steps are named.
3. **Expiry on the local date at execution time.** "Expired" is evaluated against the local calendar date of the clock at the moment Default order runs, not the date the page was built; a recurring Reminder whose date has passed counts as expired until it is refreshed (Phase 3). Touches `entity-model.md` §1 Expired (line 34), which does not state the evaluation moment.
4. **Carried unchanged from 02-01..02-05:** P2-02..P2-13, D-17..D-20, D-23, `TimeProvider`.

No conflict between normative documents was found.

## Deviations from Plan

None - plan executed exactly as written. Small adaptations inside the plan's latitude:

- Tests added beyond the plan's list: `DefaultOrderingTests.TheCriteriaRankInOrder_ScheduledBeatsExpiredBeatsPriority` (pins the ranking between criteria) and `DefaultOrderFlowTests.UndoButton_RestoresThePreviousOrder_AfterDefaultOrder` (Undo through the real window).
- `ApplyDefaultOrder` ends in a nullable-pair pattern (`before`/`after` assigned inside the transaction closure) so the transaction can return early on the no-op without recording.
- The per-plan commit ledger file under the worktree git dir could not be written by the agent sandbox; the base `8159693d04eb34a42eeeaee88e80baa30efad286` was taken from the dispatch prompt and `git rev-list --count 8159693..HEAD` returns 3 before this SUMMARY commit.

## Issues Encountered

- The test runner is localized (Italian): the success line reads `Superato!`; `VERIFY PASSED` is the locale-independent signal.
- Bash commands that combined `cd` or `$(...)` with git were refused by the sandbox as too complex; plain separate commands worked.
- One test of mine had a wrong expectation (`AllCriteriaTogether` listed M1 before M2 although the input order puts M2 first); corrected before the Task 1 commit.

## Interactive desktop

The Wpf tests ran in-process on the shared STA host and passed: the click on `Backlog.DefaultOrder`, the card order afterwards, Undo, and the order after a restart on the same folders. They do not prove real OS input or how the toolbar row, the raised-surface button and the sort icon look. The plan's `human-check` (Debug build with three ITEMs, one SCHEDULED and not first; press the button; hover Undo for "Undo: Default order"; press again and see nothing move) was not performed by the executor and stays open for UAT and the plan 02-08 smoke.

## User Setup Required

None - no external service configuration required.

## Known Stubs

None.

## Threat Flags

None. Register items are mitigated as planned: T-2-20 by `BacklogService.Today()` (local date of the `TimeProvider`) and the boundary tests with `FixedTimeProvider` (`TodayCountsAsExpired_TomorrowDoesNot`, `ApplyDefaultOrder_UsesTheDayOfTheClock`); T-2-21 by the sequence check before any write (`ApplyDefaultOrder_AlreadySorted_WritesNothing_AndAddsNoStep`); T-2-SC: no package was added.

## Next Phase Readiness

- Ready for 02-07 (grip) and 02-08: the toolbar row exists with a free left column for the Phase 4 filter field; `Style.Button.Toolbar` and `Icon.Sort` are available. Phase 4 must add `CanExecute` to `ApplyDefaultOrderCommand` (disabled while filtered results are shown); no CanExecute exists today.
- `scripts/smoke-phase1.ps1` was not touched (plan 02-08). REQUIREMENTS.md, STATE.md and ROADMAP.md were not touched (the orchestrator owns them).

## Self-Check: PASSED

- Created files verified on disk: DefaultOrdering.cs, DefaultOrderingTests.cs, DefaultOrderFlowTests.cs.
- Commits `e68cac5`, `7bbb82c`, `444fa8d` are on the branch.
- Acceptance greps pass: `ThenBy` 4 in DefaultOrdering.cs, `public bool ApplyDefaultOrder` 1, `Backlog.DefaultOrder` 1 in the page view, `Backlog.ApplyDefaultOrder` 1 in the registry, `Icon.Sort` 1 in the README, `SequenceEqual` 1 in the service. `scripts/verify.ps1` prints `VERIFY PASSED` (319 passed, 2 ignored).

---
*Phase: 02-backlog-core*
*Completed: 2026-11-12*
