---
phase: 02-backlog-core
plan: 10
subsystem: ui
tags: [wpf, mvvm, failure-notices, session-history, review-gap-closure]

requires:
  - phase: 02-backlog-core
    provides: "02-03 SessionHistoryCommands, ChangeHistory.Applied; BacklogPageViewModel and page commands"
provides:
  - NotificationCenter.ShowRefreshFailed, the one place of the "The list could not be refreshed" text
  - SessionHistoryCommands forwards Applied subscriber by subscriber, each failure reported as a refresh failure
  - BacklogPageViewModel.TryRefresh used by every post-write and post-Undo/Redo refresh
  - Guarded ITEM PAGE opening after Create ("The ITEM could not be opened")
  - BacklogPageViewModel constructor subscribes to the session history after the first refresh
affects: [02-12, 02-13]

actuals:
  tokens: 15000
  tasks: 2
  commits: 4
plan_head_before: 0004b643c465099b9bf99e1eb2000d5f21531c1e
plan_head_after: 7da2e9146e6b044c349bcaf83c3514968a977490
commits: 4

key-files:
  created: []
  modified:
    - src/Todo2026.App/Services/NotificationCenter.cs
    - src/Todo2026.App/Services/SessionHistoryCommands.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.Core/History/ChangeHistory.cs
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - tests/Todo2026.Tests/SessionHistoryCommandsTests.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs

key-decisions:
  - "A refresh that fails after a committed change is reported as 'The list could not be refreshed' (cause plus 'Reopen the page to reload it.'), never as 'Your data is unchanged.'"
  - "After a failed write the page shows only the write's own notice: TryRefresh(dataChanged: false) swallows a failing refresh silently"
  - "A failed ITEM PAGE opening after Create keeps the ITEM first and undoable; one notice, no rollback"

requirements-completed: [APP-05, APP-08, BKLG-03, BKLG-05, BKLG-06, BKLG-07, BKLG-09, BKLG-10]

duration: 20 min
completed: 2026-11-15
status: complete
---

# Phase 2 Plan 10: Honest, contained failure paths on the BACKLOG page Summary

A failing list refresh after a committed Undo/Redo or after any BACKLOG write now yields exactly one true notice ("The list could not be refreshed") instead of "Undo failed ... Your data is unchanged." or a raw global-handler banner; a failing ITEM PAGE after Create leaves the new ITEM first with one notice; a throwing page constructor leaves no ghost subscriber on the singleton history.

## Accomplishments

- WR-02: `SessionHistoryCommands` no longer forwards `ChangeHistory.Applied` through a lambda inside the `Undo`/`Redo` call. `ForwardApplied` walks `Applied.GetInvocationList()`, runs each subscriber in its own try and reports a failure through `NotificationCenter.ShowRefreshFailed`; the other subscribers still run. `ExecuteUndo`/`ExecuteRedo` now catch only real restore failures.
- WR-05: `BacklogPageViewModel.TryRefresh(dataChanged)` replaces every bare `Refresh()` after a write (Create, ToggleStatus, ApplyDefaultOrder, MoveItem, Archive, Delete) and in `OnHistoryApplied`. After a failed write the refresh failure is swallowed (the write's calm notice stays the only one); after a successful write it shows the refresh notice. `OnHistoryApplied` reveals a card only from a list that was re-read.
- WR-05 / BKLG-03: `NewItemAsync` opens the ITEM PAGE inside its own try; on failure it shows "The ITEM could not be opened ... The new ITEM is first on the BACKLOG." and completes normally.
- WR-01: the constructor now runs `Refresh()` before `History.Applied += OnHistoryApplied`.
- IN-01: comment above `BacklogService.ToggleStatus` corrected ("LastModifiedDate stays as it is"); comment-only extension in `ChangeHistory` about Applied being raised after the step moved.

## TDD record

RED runs at HEAD (before the fix), localized runner (`Non superato` = failed):

Task 1 (`--filter "BacklogPageViewModelTests|SessionHistoryCommandsTests"`, 3 target tests failed):
- `BacklogPageViewModelTests.FailingRefreshAfterACommittedUndo_ShowsTheRefreshNotice_NotUndoFailed` - notice title was "Undo failed" instead of "The list could not be refreshed".
- `SessionHistoryCommandsTests.ThrowingAppliedSubscriber_DoesNotReportAFailedUndo` - Assert.AreEqual title: expected "The list could not be refreshed", actual "Undo failed".
- `SessionHistoryCommandsTests.ThrowingAppliedSubscriber_DoesNotReportAFailedRedo` - expected "The list could not be refreshed", actual "Redo failed".
- Semantic assessment: each failed on the planned assertion for the intended reason (the wrong notice is shown); tests compile and execute.

Task 2 (same filter, 9 target test cases failed):
- `FailedWriteWithAFailingRefresh_ShowsOnlyTheWriteNotice` for toggle, defaultOrder, move, archive, delete, create - `System.ObjectDisposedException` escaped the command from `Refresh()` (BacklogPageViewModel.cs, the bare `Refresh()` after the write).
- `SuccessfulWriteWithAFailingRefresh_ShowsTheRefreshNotice` - `ObjectDisposedException` escaped `ToggleStatus`.
- `FailingItemPageAfterCreate_KeepsTheItemFirst_AndShowsOneNotice` - the throwing navigator handler's `InvalidOperationException` escaped `NewItemAsync` (task faulted).
- `ConstructorFailure_LeavesNoSubscriberOnTheSessionHistory` - expected 0 notices after Undo, actual 1 (the ghost page of the failed constructor reacted).
- Semantic assessment: all targets executed and failed on the planned behavior. The constructor-order awk gate is RED at HEAD per the plan (Refresh line 44 after subscription line 43); GREEN now: `constructor Refresh() line=43, History.Applied subscription line=46, subscriptions=1`, exit 0.

GREEN: `--filter "BacklogPageViewModelTests|SessionHistoryCommandsTests|ChangeHistoryTests"` 58 passed after Task 1; `--filter "BacklogPageViewModelTests|SessionHistoryCommandsTests|ArchitectureTests|CreateItemFlowTests"` 64 passed after Task 2; `scripts/verify.ps1` printed `VERIFY PASSED` (393 passed, 2 skipped, 0 failed; build 0 warnings, 0 errors).

Failure injection: `BacklogFixture.Database.Dispose()` makes LiteDB 5.0.21 reads and writes throw `ObjectDisposedException` (ReaderWriterLockSlim), so the plan's injection method worked unchanged. The test fixtures dispose an already-disposed database at teardown without error.

## Task commits

| Task | Commit | Type | Description |
| --- | --- | --- | --- |
| 1 RED | 18dc1e8 | test | Failing tests for a failing refresh after Undo/Redo |
| 1 GREEN | 40a0aa1 | fix | ShowRefreshFailed, per-subscriber Applied forwarding, TryRefresh in OnHistoryApplied, ChangeHistory comment |
| 2 RED | 035a079 | test | Failing tests for guarded refresh, ITEM PAGE opening, constructor order |
| 2 GREEN | 7da2e91 | fix | TryRefresh after every write, guarded OpenItem, constructor order, IN-01 comment |

## Acceptance criteria

All PASS: ShowRefreshFailed 1; GetInvocationList 1; `private bool TryRefresh` 1; "Reopen the page to reload it." only in NotificationCenter.cs; constructor-order gate exit 0; "The ITEM could not be opened" 1; `TryRefresh(` 9 (at least 6); bare `Refresh();` lines 2 (constructor and TryRefresh body); `DeletePermanently(` 1 and `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` passes; "LastModifiedDate stays as it is" 1.

## Deviations from Plan

None - plan executed exactly as written. The Archive and Delete switch sections gained braces (`case ...: { ... }`) so each can declare its own local; behavior and the single `DeletePermanently(` occurrence are unchanged.

## Decisions needing spec update

Proposed addition to `.specs/ui-ux-specs.md` §1.11 "Failure notices" (specs not edited here; apply after confirmation, bump `version`):

```diff
 ### Failure notices
 ...
+When a change was saved but the list cannot be re-read, the notice is "The list could not be refreshed", the plain cause
+and "Reopen the page to reload it." (the data did change, so "Your data is unchanged." would be false).
+
+When the ITEM PAGE cannot be opened after Create, the notice is "The ITEM could not be opened", the plain cause and
+"The new ITEM is first on the BACKLOG."
+
+After a failed change, a failing list refresh adds no second notice.
```

## Human checks (end of phase)

None for this plan (no `<human-check>` items). Behavioral judgment worth a glance in the running app: the prohibition "MUST NOT tell the USER that the data is unchanged after a change was committed" is covered by the tests above but is a `judgment` verification in the plan.

## Known Stubs

None.

## Threat Flags

None. Mitigations T-2-27 (notice texts via `StoreFailure.Describe`, no type names or stack traces; guarded paths keep the exception away from the global handler), T-2-28 (no "Undo failed ... unchanged" after a committed restore) and T-2-29 (subscription after the first successful refresh) are implemented and tested.

## Notes for later plans

02-12 and 02-13 will modify `SessionHistoryCommands.cs` and `BacklogService.cs` again; this plan touched `BacklogService.cs` by one comment only and `SessionHistoryCommands.cs` only in the `Applied` forwarding.

## Self-Check: PASSED

Modified files exist; commits 18dc1e8, 40a0aa1, 035a079, 7da2e91 are ancestors of HEAD; `scripts/verify.ps1` prints VERIFY PASSED in the worktree.
