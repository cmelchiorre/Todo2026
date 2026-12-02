---
phase: 06-archive-settings-completion
plan: 16
subsystem: navigation-and-history-hardening
tags: [d-30, wr-06, in-06, in-07, change-history, navigation]
requires: [06-09, 06-13, 06-14]
provides:
  - Guarded DashboardViewModel.ActivateCore and CloseItemPage
  - Guarded BacklogPageViewModel.OpenItem
  - ChangeHistory per-subscriber Changed/Applied with SubscriberFailed
affects: [DashboardViewModel, BacklogPageViewModel, ChangeHistory, SessionHistoryCommands]
key-files:
  modified:
    - src/Todo2026.App/ViewModels/DashboardViewModel.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.App/Services/SessionHistoryCommands.cs
    - src/Todo2026.Core/History/ChangeHistory.cs
    - tests/Todo2026.Tests/DashboardViewModelTests.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
    - tests/Todo2026.Tests/ChangeHistoryTests.cs
    - tests/Todo2026.Tests/SessionHistoryCommandsTests.cs
decisions:
  - Applied is isolated per subscriber like Changed (same failure class, covered by a test), not only Changed as the plan names
  - A throwing SubscriberFailed handler is dropped so the reporter cannot fail a committed change
status: complete
actuals:
  tokens: 20000
  tasks: 2
  commits: 5
plan_head_before: 1f8df4893603d822f6c0cfa5c40c14e534928ceb
plan_head_after: 3945eb1cb2c9aa389b91560301027b99ad05dd06
---

# Phase 6 Plan 16: Navigation and History Hardening Summary

A page factory that throws on a menu selection, on Close ITEM PAGE or on a card open now gives one calm notice and leaves the screen consistent, and a throwing history subscriber is isolated and reported as a refresh failure instead of "Undo failed ... Your data is unchanged.".

## Tasks

| Task | Name | Commits |
| --- | --- | --- |
| 1 (tracer) | Guarded menu selection, Close ITEM PAGE, card open (WR-06, IN-06) | efdc902 (RED), 1264651 (GREEN) |
| 2 | Per-subscriber ChangeHistory events, SubscriberFailed, refresh notice (IN-07) | 88e8e0c (WIP RED), 3dc3dd8 (RED fix), 3945eb1 (GREEN) |

- Task 1: `ActivateCore` creates the page inside try/catch, re-synchronizes every entry's IsActive from the current page and shows "The page could not be opened" + cause + "Your data is unchanged."; `CloseItemPage` keeps the ITEM PAGE open and shows "...The ITEM PAGE stays open; close it again to try once more."; `BacklogPageViewModel.OpenItem` shows "The ITEM could not be opened".
- Task 2: `ChangeHistory.RaiseChanged` / `RaiseApplied` invoke each delegate in its own try; `SubscriberFailed` is raised once per exception; `SessionHistoryCommands` forwards it to `ShowRefreshFailed`.

## Verification

- Task 1 filter run (re-run by the continuation executor after the cherry-pick): passed.
- Task 2 plus Task 1 filters (192 tests): 0 failed.
- `scripts/verify.ps1`: 2205 passed, 2 skipped (pre-existing), 0 failed, `VERIFY PASSED`.

## Resume note

This plan was finished by a continuation executor after the first executor was interrupted. The predecessor's commits were cherry-picked onto the fork base 1f8df48:

| Old commit | Cherry-picked commit |
| --- | --- |
| 92779e2 test(06-16) RED of Task 1 | efdc902 |
| 7280209 feat(06-16) GREEN of Task 1 | 1264651 |
| 832c7d6 wip(06-16) RED start of Task 2 | 88e8e0c |

The WIP tests did not compile (SessionHistoryCommandsTests lacked `using Todo2026.Core.Domain;` for `ItemStatus`); 3dc3dd8 fixes that. They were otherwise valid and failed for the right reason (`ChangeHistory.SubscriberFailed` did not exist). No picked commit was amended.

## Deviations from Plan

**1. [Rule 2 - Missing critical functionality] ChangeHistory.Applied also isolated per subscriber.** The WIP tests (and the existing comment on Applied) cover a throwing Applied subscriber; leaving it unguarded would let it escape Undo/Redo and be reported as "Undo failed". Same file, same contract; covered by `ThrowingAppliedSubscriber_IsIsolated_AndReported`.

## Decisions needing spec write-back

- ui-ux-specs 1.11 Failure notices: "The page could not be opened" with the cause and "Your data is unchanged." (menu selection), or "The ITEM PAGE stays open; close it again to try once more." (Close ITEM PAGE); "The ITEM could not be opened" (card open) (D-30, WR-06, IN-06). Not written to `.specs/`; needs the USER's confirmation.

## Known Stubs

None.

## Threat Flags

None. T-06-39 and T-06-40 are mitigated as planned.

## Self-Check: PASSED

Commits efdc902, 1264651, 88e8e0c, 3dc3dd8, 3945eb1 are on the branch; `grep -c "SubscriberFailed"` is at least 1 in both ChangeHistory.cs and SessionHistoryCommands.cs; `VERIFY PASSED`.
