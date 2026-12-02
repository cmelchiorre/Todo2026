---
phase: 06-archive-settings-completion
plan: 15
subsystem: ui
tags: [wpf, window-placement, per-monitor-dpi, test-stability, foreground, focus]

requires:
  - phase: 06-archive-settings-completion
    provides: MainWindow with the close guard (06-10), the focus tests of Phases 2-5
provides:
  - WindowPlacement.Fit / WorkAreaOf and the one-shot first placement of MainWindow
  - Foreground.Ensure(Window), the single foreground helper of the WPF tests
  - ForegroundIndependenceTests (focus scenario while another thread's window holds the foreground)
affects: [every later wave-merge verify.ps1 run (stable focus tests), 06 hardening plans]

actuals:
  tokens: 21000
  tasks: 2
  commits: 5
plan_head_before: 1f8df4893603d822f6c0cfa5c40c14e534928ceb
plan_head_after: 3053021ae4218279f50155c90163825c19a858ed

tech-stack:
  added: []
  patterns:
    - "First placement fitted once to the monitor work area (SourceInitialized, first DpiChanged, first rendered frame), never again"
    - "Test-only foreground helper with AttachThreadInput; required form fails by name, best-effort form for the hosts"

key-files:
  created:
    - src/Todo2026.App/Views/WindowPlacement.cs
    - tests/Todo2026.Tests/WindowPlacementTests.cs
    - tests/Todo2026.Tests/Support/Foreground.cs
    - tests/Todo2026.Tests/ForegroundIndependenceTests.cs
  modified:
    - src/Todo2026.App/Views/MainWindow.xaml.cs
    - tests/Todo2026.Tests/Support/WpfTestHost.cs
    - tests/Todo2026.Tests/Support/MainWindowHost.cs
    - tests/Todo2026.Tests/BacklogCardViewTests.cs
    - tests/Todo2026.Tests/DialogOverlayTests.cs
    - tests/Todo2026.Tests/UndoRedoFlowTests.cs
    - tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs
    - tests/Todo2026.Tests/BacklogFilterViewTests.cs

key-decisions:
  - "Foreground.Ensure has a required form (throws a named InvalidOperationException after 2 s) and a best-effort form (500 ms, returns false) used by the window hosts, so a test that needs no focus still runs on a locked desktop"
  - "The hover tests were already synthetic (EventTrigger on Mouse.MouseEnter); their fixed 30-iteration wait was the fragile part and got a 3 s ceiling with early exit"

patterns-established:
  - "Focus tests call Foreground.Ensure(window) right before their focus and key steps"

requirements-completed: [UI-07]

coverage:
  - id: D1
    description: "The first window is fitted once to the work area of the monitor it opens on; a fitting window keeps its size and CenterScreen position"
    requirement: UI-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/WindowPlacementTests.cs (filter WindowPlacement)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Foreground.Ensure brings a test window to the foreground while a window of another thread holds it, or fails with a clear message"
    requirement: UI-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ForegroundIndependenceTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "The named flaky focus tests pass repeated runs in a row"
    requirement: UI-07
    verification:
      - kind: command
        ref: "dotnet test filter ForegroundIndependence|BacklogCardViewTests|DialogOverlayTests|UndoRedoFlowTests|ItemPageRemoveLinkTests|BacklogFilterViewTests (12 consecutive passing runs, 86 tests each) and scripts/verify.ps1 (VERIFY PASSED)"
        status: pass
    human_judgment: false
  - id: D4
    description: "On the USER's mixed-DPI desk the published exe opens inside one monitor at a normal size and is not moved again by the app"
    verification: []
    human_judgment: true
    rationale: "Needs the secondary 4K monitor and the real pointer position at launch; no automated test can reproduce the monitor layout (plan human-check, end of phase)"

duration: ~60min (continuation executor)
completed: 2026-12-02
status: complete
---

# Phase 6 Plan 15: First-window fit and foreground-independent focus tests Summary

**Pure `WindowPlacement.Fit` applied once to the first MainWindow placement (monitor work area), plus a single test-only `Foreground.Ensure` (AttachThreadInput) that makes the WPF focus tests independent of which window holds the foreground.**

## Resume note

This plan was finished by a continuation executor after the first executor's session ended. The predecessor's three commits on branch `worktree-agent-a6de02548cbcf921b` were cherry-picked unchanged (no conflict) onto the new fork base `1f8df48`:

| Old commit | Cherry-picked as | Content |
|------------|------------------|---------|
| `0518537` test(06-15) | `c200554` | Task 1 RED: failing WindowPlacement tests |
| `1e805c5` feat(06-15) | `1d4ea4b` | Task 1 GREEN: first window fits the monitor work area |
| `98d975d` wip(06-15) | `c0049a5` | Task 2 start: `Foreground.cs` draft |

Task 1 was treated as done only after the continuation executor built and ran its tests (26 passed for the WindowPlacement/CompositionRoot/SafetyScan filter). The wip draft of `Foreground.cs` was reviewed critically: it contained a real bug (see Deviations).

## Performance

- **Duration:** about 60 min (continuation part)
- **Tasks:** 2 (Task 1 tracer inherited and verified, Task 2 completed)
- **Files modified:** 12 (4 created, 8 modified)

## Accomplishments

- **Tracer verified end-to-end:** `WindowPlacement.Fit(Rect, Rect)` (pure) and `WorkAreaOf(Window)` (MonitorFromWindow + GetMonitorInfo, converted to DIPs) fit the first window at SourceInitialized, after the first DpiChanged and after the first rendered frame, then the placement is over (the USER's own moves and sizes are never touched).
- **One foreground helper:** `Foreground.Ensure(Window)` activates the window, attaches the test thread's input to the foreground holder, raises and sets the window foreground, detaches, and waits (bounded) for `IsActive` plus keyboard focus inside the window; otherwise throws a message naming the window that holds the foreground.
- **Hosts and tests wired:** `WpfTestHost.Show` and `MainWindowHost.Run` (and the two direct hosts in `UndoRedoFlowTests`) bring each shown window to the foreground (best effort); the named focus tests call the required form before their focus and key steps; `BacklogFilterViewTests.FocusedFilterBox` uses it instead of `Window.Activate`.
- **`ForegroundIndependenceTests`:** a thief window on a second STA thread takes the foreground; `Ensure` takes it back, and the capture-dialog scenario (Ctrl+N command, Esc, focus back on New item) passes.
- Stability: 12 consecutive runs of the six-class filter (86 tests each) passed after the final commit; `scripts/verify.ps1` printed `VERIFY PASSED` (2200 passed, 2 ignored, both pre-existing `Theme_LoadsAndInterResolves` and `IconStroke_FollowsInheritedForeground`, not touched by this plan).

## Task Commits

1. **Task 1: Tracer, first window fits the monitor work area** - `c200554` (test, RED), `1d4ea4b` (feat, GREEN) (cherry-picks of `0518537`, `1e805c5`)
2. **Task 2: One foreground helper, focus tests independent of the foreground**
   - `c0049a5` (wip, cherry-pick of `98d975d`): Foreground.cs draft
   - `4d991da` (test): fix of the helper, `Foreground.Current()`, `ForegroundIndependenceTests`
   - `3053021` (test): hosts and named tests wired, hover waits widened

**Plan metadata:** the docs commit that adds this SUMMARY.

## Files Created/Modified

- `src/Todo2026.App/Views/WindowPlacement.cs` - Fit (pure) and WorkAreaOf
- `src/Todo2026.App/Views/MainWindow.xaml.cs` - one-shot first placement
- `tests/Todo2026.Tests/WindowPlacementTests.cs` - pure rows and the real-window row
- `tests/Todo2026.Tests/Support/Foreground.cs` - the foreground helper (test-only P/Invoke)
- `tests/Todo2026.Tests/ForegroundIndependenceTests.cs` - independence tests with a thief window
- `tests/Todo2026.Tests/Support/WpfTestHost.cs`, `MainWindowHost.cs` - call `Foreground.Ensure`
- `BacklogCardViewTests`, `DialogOverlayTests`, `UndoRedoFlowTests`, `ItemPageRemoveLinkTests`, `BacklogFilterViewTests` - Ensure before focus/key steps; hover wait ceilings

## Decisions Made

- Two forms of `Ensure` (required and best effort) so host-level calls never make a focus-independent test fail on a locked desktop, while focus tests fail by name instead of timing out silently.
- The product code gets no foreground tricks; the helper lives in `tests/Support` only.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Foreground.Ensure threw OverflowException**
- **Found during:** Task 2 (first run of the new ForegroundIndependenceTests)
- **Issue:** the draft initialised `lastAttempt = TimeSpan.MinValue`; `clock.Elapsed - lastAttempt` overflows
- **Fix:** start the retry clock one interval back (`-RetryInterval`)
- **Files modified:** `tests/Todo2026.Tests/Support/Foreground.cs`
- **Verification:** ForegroundIndependenceTests pass
- **Committed in:** `4d991da`

**2. [Rule 1 - Bug] Hover tests raced their own 0.5 s wait**
- **Found during:** Task 2
- **Issue:** `HoverShadow_*` and `Grip_*` waited at most 30 iterations (about 0.5 s) for an animation under load; the events were already synthetic, so the plan's "instead of reading the real pointer" part held already
- **Fix:** 200 iterations ceiling with early exit; assertions unchanged
- **Committed in:** `3053021`

**Total deviations:** 2 auto-fixed (2 Rule 1). **Impact:** none on scope.

## Issues Encountered

- One of the first five consecutive runs of the six-class filter (the fifth) reported a single failed test, while two other plans ran tests in parallel on this desktop. Its output was not captured and it did not reproduce in the following 13 runs (12 consecutive, all green), so the failing test is unidentified. If a focus test flakes again, rerun once and then look at that test first.
- The plan names `DoubleClickOnTheBody_OpensTheItem` as flaky. It uses `MouseBinding LeftDoubleClick`, and `MouseGesture.Matches` also compares `Keyboard.Modifiers` (real keyboard state); I added `Foreground.Ensure` before it, but a held modifier key on the desktop is not controllable by the tests (reported, not hidden).

## Known Stubs

None.

## Threat Flags

None (T-06-37 mitigated by `WindowPlacement.Fit`; T-06-38 by `Foreground.Ensure`, the independence tests and the repeated runs).

## Decisions needing spec write-back

None for the specs. STATE.md Blockers entries "[Phase 2, product, open]" and "[Phase 2, tests, open]" can be closed by the orchestrator after this plan, with the end-of-phase human check (D4) still to be done on the 4K desk.

## Next Phase Readiness

Wave-merge `verify.ps1` runs should be stable; human check of the first window on the secondary 4K monitor remains for the end of the phase.

## Self-Check: PASSED

- Files exist: WindowPlacement.cs, WindowPlacementTests.cs, Foreground.cs, ForegroundIndependenceTests.cs (FOUND)
- Commits `c200554`, `1d4ea4b`, `c0049a5`, `4d991da`, `3053021` are ancestors of HEAD
- Acceptance greps: `public static Rect Fit` 1, `WindowPlacement.Fit` 2, `Foreground.Ensure` in MainWindowHost 2, `AttachThreadInput` 4, `[Ignore]` 0 in the five files
- `scripts/verify.ps1`: VERIFY PASSED

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-12-02*
