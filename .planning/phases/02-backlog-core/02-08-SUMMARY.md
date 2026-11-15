---
phase: 02-backlog-core
plan: 08
subsystem: ui
tags: [wpf, dialog, focus, keyboard-navigation, dispatcher, gap-closure]

requires:
  - phase: 02-backlog-core
    provides: DialogHost/DialogOverlay modal host (D-08), capture and Archive/Delete dialogs
provides:
  - Dialog content host and page host that are no Tab stops
  - One deferred (ContextIdle) focus restore with the page fallback
  - WpfTestHost.DoIdle and eight new focus/Tab tests
affects: [02-10, 02-11, 02-12, 02-13, 02-14]

actuals:
  tokens: 9000
  tasks: 2
  commits: 4

plan_head_before: 0004b643c465099b9bf99e1eb2000d5f21531c1e
plan_head_after: 8db9f7af46a16f322c296bcd77e6f205957a81dd

tech-stack:
  added: []
  patterns:
    - "Containers that only host content (dialog ContentControl, page ContentControl) are Focusable=False so Tab and MoveFocus(First) reach real controls"
    - "Dialog focus restore: remember a focusable Tab-stop Control on open, restore once at ContextIdle, drop when a dialog is open again, fall back to the first control of the page"

key-files:
  created: []
  modified:
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - src/Todo2026.App/Views/DialogOverlay.xaml.cs
    - src/Todo2026.App/Views/DashboardView.xaml
    - tests/Todo2026.Tests/Support/WpfTestHost.cs
    - tests/Todo2026.Tests/DialogOverlayTests.cs

key-decisions:
  - "Restore at DispatcherPriority.ContextIdle instead of a bounded Input-priority retry: it runs after every Normal/Background operation, so an async invoker command has finished and re-enabled its button"
  - "A remembered invoker that is still disabled at restore time is skipped, not waited for; focus falls back to the first focusable control of the active page"

requirements-completed: [BKLG-04, BKLG-17]

coverage:
  - id: D1
    description: "Tab inside the capture and Archive/Delete dialogs visits only the dialog's controls (no container stop); the disabled Create is skipped"
    requirement: BKLG-04
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DialogOverlayTests.cs#TabWithATitle_CyclesTitleDescriptionCancelCreate, TabWithABlankTitle_SkipsTheDisabledCreate, ArchiveDialog_TabCyclesCancelDeleteArchive"
        status: pass
    human_judgment: false
  - id: D2
    description: "After Esc or Cancel, focus returns to the invoking New item button even when its async command finishes after the dialog closed; two rounds work; a stale restore never moves focus behind a new dialog"
    requirement: BKLG-04
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DialogOverlayTests.cs#Focus_ReturnsToTheInvoker_WhenItsAsyncCommandFinishesAfterTheDialogClosed, Focus_ReturnsToNewItem_AfterTwoOpenCancelRounds, ANewDialogOpenedBeforeTheRestore_KeepsItsInitialFocus"
        status: pass
    human_judgment: false
  - id: D3
    description: "With no invoking element (Ctrl+N with nothing focused, or the invoker gone after Create) focus lands on the first control of the active page, never a container"
    requirement: BKLG-17
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DialogOverlayTests.cs#CtrlNWithNothingFocused_EscFocusesTheFirstControlOfThePage, EnterCreate_FocusLandsOnTheItemPageClose, Focus_FallsBackToThePage_WhenTheInvokerIsGone"
        status: pass
    human_judgment: false
  - id: D4
    description: "The focus ring and Tab feel with a real keyboard on the Debug build"
    verification: []
    human_judgment: true
    rationale: "In-process tests cannot raise Ctrl+N or draw the focus ring; see Human checks"

duration: 35min
completed: 2026-11-15
status: complete
---

# Phase 2 Plan 08: Dialog keyboard focus gap closure Summary

**Dialogs now Tab only over their own controls and hand focus back once, at ContextIdle, to the invoking button (or the first control of the active page), whatever the invoker's async command timing.**

## Performance

- **Duration:** about 35 min
- **Tasks:** 2 (tracer + auto, both TDD)
- **Files modified:** 5 (3 production, 2 test)
- **Commits:** 4 task commits (RED + GREEN per task) plus this SUMMARY commit

## Accomplishments

- UAT gap 1: `ContentControl Content="{Binding Current}"` in `DialogOverlay.xaml` is `Focusable="False"`; with a Title Tab cycles Title, Description, Cancel, Create, Title; with a blank Title Create is skipped; the Archive/Delete dialog cycles Cancel, Delete, Archive.
- UAT gap 2: `DialogOverlay` remembers the invoker only when it is a focusable Tab-stop `Control` (not a `Window`), schedules ONE `ContextIdle` restore on close, drops it while a dialog is visible again, and otherwise falls back to `FallbackFocusTarget.MoveFocus(First)`. The retry loop and its parameter are gone.
- The page `ContentControl` in `DashboardView.xaml` is `Focusable="False"`, so the fallback reaches a real control (New item on an empty BACKLOG, Close on the ITEM PAGE).
- `WpfTestHost.DoIdle()` (pump to ApplicationIdle) added; five new focus tests and three Tab tests; two existing tests updated to pump with `DoIdle` (the fallback test also asserts a `Button`, never a container).

## Task Commits

| Task | Commit | Description |
| --- | --- | --- |
| 1 RED | 3643b76 | Tab-order tests for both dialogs |
| 1 GREEN | 651ff73 | `Focusable="False"` on the dialog content host |
| 2 RED | 6e9ccf4 | `DoIdle` plus the five focus tests and the updated two |
| 2 GREEN | 8db9f7a | ContextIdle restore, page host not focusable |

## RED runs (at HEAD before each fix)

Task 1 (class filter, 13 tests: 3 failed, 10 passed): all three new tests failed on the extra container stop.
- `TabWithATitle_CyclesTitleDescriptionCancelCreate`: step 3, "focus is on ContentControl with id ''" (expected Capture.Title).
- `TabWithABlankTitle_SkipsTheDisabledCreate`: step 2, same ContentControl stop.
- `ArchiveDialog_TabCyclesCancelDeleteArchive`: step 0, ContentControl with empty id (expected ArchiveDialog.Cancel).

Task 2 (18 tests: 4 failed, 14 passed):
- `Focus_ReturnsToTheInvoker_WhenItsAsyncCommandFinishesAfterTheDialogClosed`: focus ended on `First`, not the invoker (the three Input-priority turns ran before the Background-priority completion).
- `CtrlNWithNothingFocused_EscFocusesTheFirstControlOfThePage`: focus ended on the page `ContentControl` (BacklogPageViewModel), not New item.
- `EnterCreate_FocusLandsOnTheItemPageClose`: focus ended on the page `ContentControl` (ItemPageViewModel), not ItemPage.Close.
- `Focus_FallsBackToThePage_WhenTheInvokerIsGone` (tightened): focus was a `ContentControl`, not a `Button`.
- `Focus_ReturnsToNewItem_AfterTwoOpenCancelRounds` and `ANewDialogOpenedBeforeTheRestore_KeepsItsInitialFocus` already passed at HEAD (regression guards for the new design).

GREEN: 18/18 for `DialogOverlayTests|KeyboardFlowTests`; `scripts/verify.ps1` printed `VERIFY PASSED` (389 passed, 2 skipped, warnings as errors).

## Files Created/Modified

- `src/Todo2026.App/Views/DialogOverlay.xaml` - `Focusable="False"` on the dialog content host.
- `src/Todo2026.App/Views/DialogOverlay.xaml.cs` - invoker filter, single ContextIdle restore, visible-again guard, page fallback.
- `src/Todo2026.App/Views/DashboardView.xaml` - `Focusable="False"` on the page `ContentControl`.
- `tests/Todo2026.Tests/Support/WpfTestHost.cs` - `DoIdle`.
- `tests/Todo2026.Tests/DialogOverlayTests.cs` - eight new tests, two updated, `AssertTabOrder` helper.

## Decisions Made

- ContextIdle restore with a skip-if-disabled rule instead of waiting (plan decision, implemented as written).
- No new public member; `FallbackFocusTarget` kept.

## Decisions needing spec update

Proposed addition to `.specs/ui-ux-specs.md` §1.11 "Dialogs" (not applied: `.specs/` was not edited; needs the USER's confirmation and a `version` bump):

```diff
 ### Dialogs
 ...
+The element that invoked a dialog is the control that had keyboard focus when it opened; a dialog opened by a keyboard
+shortcut with no focused control has none. The return of focus happens once the dialog's action has finished; an invoking
+control that is then disabled or gone is skipped and focus goes to the first focusable element of the active page.
```

## Deviations from Plan

None - plan executed exactly as written. Two small additions inside the planned files: the `Window` exclusion and `Focusable`/Tab-stop filter on the remembered element are implemented as the plan's step 4 describes; the `EnterCreate` assertion message prints the overlay/backlog/card state to diagnose the flake below.

## Issues Encountered

- Intermittent test-run flake (not reproduced in 6 later runs, including the final `verify.ps1`): twice, in a run that had just rebuilt, the Enter or Esc handled through `PressKey` did not close the dialog (`CtrlN_Enter_Esc_CreateOpenAndCloseTheItem`, `EscInTheDialog_CancelsTheDialog_AndStaysOnTheBacklog`, `ANewDialogOpenedBeforeTheRestore_KeepsItsInitialFocus` "A dialog is already open", `EnterCreate_FocusLandsOnTheItemPageClose` once with Page.Item absent). Two sibling executor agents ran WPF tests on the same desktop at the same time; the unmodified key gesture reads the physical keyboard modifier state (`KeyGesture.Matches`), so cross-process interference is the likely cause. Existing, unmodified tests (`KeyboardFlowTests`) flaked the same way, so it is pre-existing and environmental, not caused by this plan. Out of scope; recorded here for the verifier.

## Human checks (end of phase)

Debug build, empty BACKLOG:
1. Press Ctrl+N, then Esc: the "New item" button shows its focus ring, nothing else is outlined.
2. Click "New item", then Esc: same.
3. Type a Title and press Tab four times: Title, Description, Cancel, Create, then Title again (re-checked by the plan 02-14 smoke scenario CreateItem).

## Known Stubs

None.

## Threat Flags

None. T-2-24 (no focus behind an open dialog) is mitigated by the visible-again guard and covered by `ANewDialogOpenedBeforeTheRestore_KeepsItsInitialFocus`; T-2-25 (focus never left nowhere) by the page fallback and `Focus_FallsBackToThePage_WhenTheInvokerIsGone`.

## Next Phase Readiness

Coupling with 02-10: `EnterCreate_FocusLandsOnTheItemPageClose` passes here (the ITEM PAGE is already shown when the ContextIdle restore runs) and must re-run green after 02-10 merges (full `scripts/verify.ps1` of the wave 2 plans).

## Self-Check: PASSED

- Files exist: DialogOverlay.xaml, DialogOverlay.xaml.cs, DashboardView.xaml, WpfTestHost.cs, DialogOverlayTests.cs (all modified, verified in `git status`/diff).
- Commits 3643b76, 651ff73, 6e9ccf4, 8db9f7a are ancestors of HEAD.
- Acceptance greps: ContextIdle 2, DashboardView Focusable="False" 1, DialogOverlay Focusable="False" 1, DoIdle 1, new Task 2 tests 5, new Task 1 tests 3.
- `scripts/verify.ps1` printed VERIFY PASSED.
