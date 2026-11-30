---
phase: 06-archive-settings-completion
plan: 03
subsystem: ui
tags: [wpf, mvvm, item-page, archive, read-only, navigation]

requires:
  - phase: 06-01
    provides: ARCHIVE PAGE with ArchiveCardViewModel / ArchiveCardView and ArchiveService ordering
  - phase: 06-02
    provides: Icon.Lock (Heroicons lock-closed)
provides:
  - ItemPageMode { Editable, Viewing }, PageNavigator.ViewItem / ItemViewRequested
  - DashboardViewModel optional trailing viewPageFactory and ShowItemPage(Guid, ItemPageMode)
  - CompositionRoot CreateItemPage(id, readOnly) shared by the editable and the view-page factory
  - ArchiveCardViewModel.OpenCommand (double-click on the card body), ArchivePageViewModel.OpenItem with the IN-06 notice
  - ItemPageViewModel Viewing mode: ReadOnlyIndicatorText, IsReadOnlyIndicatorVisible, Save/Undo/Redo disabled, change flags false, Close without asking
  - Top-bar pill (automation id ItemPage.ReadOnly) and read-only Title/Description in ItemPageView
affects: [06-04, 06-05, 06-06, ui-07-keyboard-audit, tab-stop-tests]

actuals:
  tokens: 13273
  tasks: 2
  commits: 4
plan_head_before: 16c0be0211425b9953a190bae5d64144fdbd4671
plan_head_after: 827a1fc85b11fef242c38a232436234875cdd193

tech-stack:
  added: []
  patterns:
    - "One page type, two factories: the mode is set by the factory (init-only IsReadOnly), never passed through the BACKLOG path"
    - "IsReadOnly init accessor also sets History.IsAvailable = false, so the page Undo/Redo buttons disable through the existing SessionHistoryCommands gate"
    - "Viewing-mode guards sit at the entry points (CloseAsync, ConfirmLeaveAsync, UndoFromShortcut, RedoFromShortcut) and in the flags (HasChanges, HasPendingOperations, HasUnlinkedCreatedFiles, CanSave)"

key-files:
  created:
    - tests/Todo2026.Tests/ItemPageViewingTests.cs
  modified:
    - src/Todo2026.App/Services/PageNavigator.cs
    - src/Todo2026.App/CompositionRoot.cs
    - src/Todo2026.App/ViewModels/DashboardViewModel.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs
    - src/Todo2026.App/ViewModels/ArchiveCardViewModel.cs
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
    - src/Todo2026.App/Views/ArchiveCardView.xaml
    - src/Todo2026.App/Views/ItemPageView.xaml
    - tests/Todo2026.Tests/DashboardViewModelTests.cs
    - tests/Todo2026.Tests/CompositionRootTests.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs

key-decisions:
  - "Viewing mode with no view-page factory throws the same InvalidOperationException; it never falls back to the editable factory"
  - "ConfirmLeaveAsync also returns true at once in Viewing mode, so the window close is safe even if a flag were ever true"
  - "The pill uses Brush.Pastel.Lavender (the spec's neutral pastel, §1.2) with Radius.Card and Inset.Pill (the existing peach-pill tokens)"
  - "A record without an ArchivedDate still shows the pill, reading 'Read only'"
  - "The automation id ItemPage.ReadOnly sits on the pill's TextBlock (it has a UIA peer and carries the text); the Border carries the visibility"

patterns-established:
  - "View-page factory: Func<Guid, ObservableObject> registered next to the editable one in CompositionRoot and passed as the optional last DashboardViewModel argument"
  - "BacklogFixture.NewViewPage(id): the one place tests build a Viewing-mode ITEM PAGE"

requirements-completed: [ARCH-02]

coverage:
  - id: D1
    description: "Double-clicking an archive card opens that ITEM on the ITEM PAGE in Viewing mode with the DASHBOARD menu hidden; Esc/Close returns to a fresh ARCHIVE PAGE without any dialog and writes nothing"
    requirement: ARCH-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#Tracer_DoubleClickAnArchiveCard_OpensItForViewing_EscReturnsToAFreshArchive_WithoutADialog"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#DoubleClickOnOneCard_OpensExactlyThatItem"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#AfterClose_TheArchiveShowsTheFullListInArchiveOrder"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#Close_InViewingMode_ClosesAtOnce_WithoutADialog"
        status: pass
    human_judgment: false
  - id: D2
    description: "Navigation carries the mode: PageNavigator.ViewItem reaches a separate view-page factory that sets IsReadOnly; the BACKLOG OpenItem path stays editable; a missing view factory throws"
    requirement: ARCH-02
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DashboardViewModelTests.cs#ViewItem_ReachesTheViewPageFactory_HidesTheMenu_AndCloseReturnsToAFreshArchive"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DashboardViewModelTests.cs#OpenItem_StillReachesTheEditableFactory_WhenAViewFactoryExists"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DashboardViewModelTests.cs#ShowItemPage_Viewing_WithoutAViewFactory_Throws_AndChangesNothing"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/CompositionRootTests.cs#Ready_DashboardCanShowAndCloseAViewedItem"
        status: pass
    human_judgment: false
  - id: D3
    description: "A view-page factory failure (the ITEM vanished) shows 'The ITEM could not be opened' and leaves the ARCHIVE PAGE active"
    requirement: ARCH-02
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewFactoryFailure_ShowsTheNotice_AndLeavesTheArchiveActive"
        status: pass
    human_judgment: false
  - id: D4
    description: "Viewing mode page actions: Save, page Undo and Redo disabled, Ctrl+S/Z/Y inert, change flags false, read-only but focusable Title and Description, Ctrl+T focuses the Title, the window closes at once"
    requirement: ARCH-02
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewingPage_CannotSave_AndReportsNothingToLose"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewingPage_PageUndoAndRedo_AreDisabled_AndTheShortcutsChangeNothing"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ViewedPage_InTheWindow_ShowsThePill_ReadOnlyFields_AndDisabledPageActions"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ClosingTheWindow_FromAViewedItem_ClosesAtOnce"
        status: pass
    human_judgment: false
  - id: D5
    description: "The read-only pill reads 'Read only · archived <short date>' in Viewing mode only, also for an ITEM with empty Description, Contents, Tags and Links"
    requirement: ARCH-02
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#ReadOnlyIndicator_ShowsTheArchivedDate_InViewingModeOnly"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#EmptyArchivedItem_OpensForViewing_AndThePillShowsItsDate"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewingTests.cs#EditablePage_InTheWindow_HasNoPill_AndEditableFields"
        status: pass
    human_judgment: false
  - id: D6
    description: "Visual look of the pill (lock icon, Lavender pastel, secondary text), greyed Save/Undo/Redo, and selecting and copying the read-only Title on the Debug build"
    requirement: ARCH-02
    verification: []
    human_judgment: true
    rationale: "The plan's <human-check>: the visual result and real mouse text selection and copying need a human look at the running app at the end of the phase"

duration: 16min
completed: 2026-11-30
status: complete
---

# Phase 6 Plan 03: Open ITEM for Viewing Summary

**A double-click on an archive card opens the ITEM on the same ITEM PAGE in Viewing mode. The page comes from a separate view-page factory that sets `IsReadOnly`. The top bar shows a Lavender lock pill "Read only · archived <date>". Save, page Undo and page Redo are disabled. Title and Description are read-only. Close or Esc returns to a fresh ARCHIVE PAGE without asking and without writing anything.**

## Performance

- **Duration:** 16 min
- **Started:** 2026-11-30T15:36:22Z
- **Completed:** 2026-11-30T15:52:22Z
- **Tasks:** 2 (both TDD: RED then GREEN)
- **Files modified:** 14 (1 test file created, 13 modified)

## Accomplishments

- `ItemPageMode { Editable, Viewing }`, `PageNavigator.ViewItem(Guid)` / `ItemViewRequested`. The BACKLOG keeps `OpenItem` and `ItemOpenRequested` unchanged.
- `DashboardViewModel` gains an optional trailing `viewPageFactory` and `ShowItemPage(Guid, ItemPageMode = Editable)`. Close is unchanged: it already builds a fresh page of the return entry, so filter and sort reset (D-12).
- `CompositionRoot` has one local `CreateItemPage(id, readOnly)`, with the object initializer `IsReadOnly = readOnly`, used by both factories (Pitfall 8).
- Archive card: a `MouseBinding LeftDoubleClick` on the card body calls `OpenCommand`, which calls `ArchivePageViewModel.OpenItem`. That method guards the navigator call (IN-06 pattern: "The ITEM could not be opened", `StoreFailure.Describe`, "Your data is unchanged.").
- Viewing mode on `ItemPageViewModel`:
  - `CloseAsync` and `ConfirmLeaveAsync` return at once: no sync, no dialog, no save.
  - `CanSave`, `HasChanges`, `HasPendingOperations` and `HasUnlinkedCreatedFiles` are false.
  - The `IsReadOnly` init accessor sets `History.IsAvailable = false`, so the page Undo and Redo buttons are disabled and are not Tab stops.
  - `UndoFromShortcut` and `RedoFromShortcut` return at once.
- `ItemPageView`: the pill sits after the Reminder controls: `Icon.Lock`, `Style.Text.Secondary`, `Brush.Pastel.Lavender`, `Radius.Card`, `Inset.Pill`, automation id `ItemPage.ReadOnly`. Title and Description bind `IsReadOnly` with `Mode=OneTime`, so they keep the normal text colour and stay focusable and selectable.

## Task Commits

1. **Task 1 (tracer): double-click an archive card, read the ITEM, close back to a fresh ARCHIVE.** RED `9f99b0b` (test), GREEN `8d3dec3` (feat)
2. **Task 2: the read-only top bar (pill, disabled Save/Undo/Redo, read-only Title and Description, inert shortcuts, window close).** RED `d6b0822` (test), GREEN `827a1fc` (feat)

## TDD Gate Compliance

- **Task 1 RED (`9f99b0b`):** the tests compiled against skeletons:
  - `ItemPageMode`;
  - `ViewItem` raising its event, with no DASHBOARD subscriber yet;
  - `ShowItemPage` accepting a mode it ignored;
  - the card `Open` reaching `OpenItem`, which called the navigator unguarded.

  All 8 new tests failed because the planned behavior was missing:
  - no page opened (`Assert.IsNotNull(page)`, `IsInstanceOfType`, and one `InvalidCastException` on the still-active ARCHIVE page);
  - the view factory was never asked;
  - Viewing mode did not throw without a view factory;
  - the composition root's page was not read-only;
  - no notice was shown (`Sequence contains no elements`);
  - Close asked a dialog (`Assert.IsFalse(asked)`).

  There were no build, load or fixture faults. The 90 existing tests in the filter, including the BACKLOG open and close tests, passed. **GREEN (`8d3dec3`):** 98 of 98 on the plan's Task 1 filter.
- **Task 2 RED (`d6b0822`):** 5 target tests failed on their assertions: `SaveCommand.CanExecute`, `History.UndoCommand.CanExecute`, `IsReadOnlyIndicatorVisible`, and the missing `ItemPage.ReadOnly` element (two window tests). `ClosingTheWindow_FromAViewedItem_ClosesAtOnce` and `EditablePage_InTheWindow_HasNoPill_AndEditableFields` already passed. The first passes because Task 1's early return in `ConfirmLeaveAsync` already covers the window close; the second pins the editable page. Both pin behavior rather than drive it. **GREEN (`827a1fc`):** 119 of 119 on the plan's Task 2 filter, then `scripts/verify.ps1` printed `VERIFY PASSED`: 1925 passed, 0 failed, 2 ignored (skips that were already there).
- `gsd_run check tdd-red-evidence` was not run because MSTest console and TRX output are not formats the classifier supports (same as 06-01 and 06-02). The plan is `type: execute` with task-level TDD. The semantic assessment above comes from the actual test output.
- Tracer gate (Task 1): interactive run, `human_verify_mode: end-of-phase`, automated-only `<verify>`. The verify was re-run after GREEN and passed, so the plan expanded to Task 2 without a checkpoint.

## Files Created/Modified

- `src/Todo2026.App/Services/PageNavigator.cs`: `ItemPageMode`, `ItemViewRequested`, `ViewItem`.
- `src/Todo2026.App/ViewModels/DashboardViewModel.cs`: view-page factory, mode-aware `ShowItemPage`, `ItemViewRequested` subscription.
- `src/Todo2026.App/CompositionRoot.cs`: `CreateItemPage(id, readOnly)`; editable and view factories.
- `src/Todo2026.App/ViewModels/ArchiveCardViewModel.cs`: `OpenCommand`.
- `src/Todo2026.App/ViewModels/ArchivePageViewModel.cs`: guarded `OpenItem(Guid)`.
- `src/Todo2026.App/Views/ArchiveCardView.xaml`: double-click `MouseBinding` on the card.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.cs`: `IsReadOnly` init accessor (also disables the page history), `ReadOnlyIndicatorText`, `IsReadOnlyIndicatorVisible`, `HasChanges` / `CanSave` guards.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs`: Close and the leave check return at once; `HasPendingOperations` / `HasUnlinkedCreatedFiles` are false in Viewing mode.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs`: inert undo and redo shortcuts in Viewing mode.
- `src/Todo2026.App/Views/ItemPageView.xaml`: the read-only pill; `IsReadOnly` on Title and Description.
- `tests/Todo2026.Tests/ItemPageViewingTests.cs`: 15 tests (view model and real window).
- `tests/Todo2026.Tests/DashboardViewModelTests.cs`: 3 rows (view factory, editable path unchanged, missing view factory).
- `tests/Todo2026.Tests/CompositionRootTests.cs`: `Ready_DashboardCanShowAndCloseAViewedItem`.
- `tests/Todo2026.Tests/Support/BacklogFixture.cs`: `NewViewPage(id)`.

## Decisions Made

- **No fallback to the editable factory:** `ShowItemPage(id, Viewing)` with no view-page factory throws the same `InvalidOperationException` as the editable path. An ARCHIVED ITEM is never opened editable by accident.
- **Defence in depth on leave:** `ConfirmLeaveAsync` also returns `true` at once in Viewing mode. The window close is then safe even if a flag were ever set by a future change.
- **The page history is switched off, not filtered:** the `IsReadOnly` init accessor sets the page `History.IsAvailable = false`. The existing `SessionHistoryCommands` gate then disables both buttons and their commands. The commands were not changed.
- **Pill tokens:** I used `Brush.Pastel.Lavender`, the neutral pastel of ui-ux-specs §1.2, with the radius and padding tokens of the existing peach pill under the Title (`Radius.Card`, `Inset.Pill`). The pill is not a control, so it is not a Tab stop. The automation id is on the pill's TextBlock, which has a UIA peer and carries the text.
- **No ArchivedDate:** a record without an ArchivedDate still shows the pill, reading "Read only", mirroring the archive card's "Archived" fallback.
- **`MainWindow.xaml.cs` was not touched.** The plan allowed this: the three flags are false in Viewing mode, and a real-window test shows that the window closes at once.

## Decisions needing spec write-back

These carry over from the plan and need the USER's confirmation in the end-of-phase batch (plan 06-26). `.specs/` was not edited.

1. **`.specs/ui-ux-specs.md` §1.11, new bullet "ITEM PAGE (read-only)"** (D-10, D-11): "In Viewing mode the top bar shows, after the properties, a pill with the `lock-closed` icon and 'Read only · archived <short date>' in secondary text on the neutral pastel (`Color.Pastel.Lavender`). The modifying controls stay in place, disabled (muted, not Tab stops). Title and Description are read-only text that can be focused, selected and copied, in the normal text colour." Refinement from this plan: if the record has no ArchivedDate, the pill reads "Read only".
2. **`.specs/system-use-cases.md` *Close ITEM PAGE*** (D-12): "From a page opened for viewing, Close never asks (nothing can change), writes nothing, and returns to a fresh ARCHIVE PAGE (filter and sort reset). Closing the application from such a page closes it at once."

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] A test-support helper outside the plan's file list**
- **Found during:** Task 1 RED.
- **Issue:** `BacklogFixture` is "the one place that constructs the ITEM PAGE in tests". The Viewing-mode view-model tests needed a read-only page built the way the composition root builds it.
- **Fix:** I added `BacklogFixture.NewViewPage(Guid id)` (object initializer `IsReadOnly = true`).
- **Files modified:** `tests/Todo2026.Tests/Support/BacklogFixture.cs`.
- **Committed in:** `9f99b0b`.

**2. [Rule 1 - Bug, test] The first RED run hung on a never-answered dialog**
- **Found during:** Task 1 RED.
- **Issue:** `Close_InViewingMode_ClosesAtOnce_WithoutADialog` awaited `CloseCommand`. Against the skeleton, Close opened the unsaved-changes dialog and waited forever, so the test host never finished. I stopped my own test host (PID in my worktree only).
- **Fix:** the test now records whether a dialog opened, cancels it if so, and then awaits. A failing run now ends on the assertion `Assert.IsFalse(asked)`.
- **Files modified:** `tests/Todo2026.Tests/ItemPageViewingTests.cs`.
- **Committed in:** `9f99b0b`.

**3. [Rule 1 - Acceptance criterion] A comment repeated the indicator literal**
- **Found during:** Task 2 acceptance check.
- **Issue:** `grep -c "Read only · archived" ItemPageViewModel.cs` returned 2; the criterion is 1.
- **Fix:** I reworded the comment. The grep now returns 1.
- **Committed in:** `827a1fc`.

---

**Total deviations:** 3 auto-fixed (1 blocking, 2 bugs).
**Impact on plan:** none on scope. All three were needed to run the RED step and to meet the stated criteria.

## Issues Encountered

- The worktree sandbox does not allow writing under `.git/worktrees/...`, so the plan ledger and start time were kept in the session scratchpad. The base commit `16c0be0` is the base the orchestrator gave. `commits: 4` was measured with `git rev-list --count 16c0be0..HEAD` before this SUMMARY commit.
- No WPF focus flake showed up. The Ctrl+T focus assertion and the full `verify.ps1` suite passed on their first run.

## Known Stubs

None. The RED skeletons were all replaced in the GREEN commits.

## Threat Flags

None. No new network, file or trust-boundary surface. T-06-06 and T-06-07 are mitigated and tested: `CanSave` is false, `HasChanges` is false, Close returns before any sync or save, and the shortcut entry points return early. T-06-SC: no package added.

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- Plan 06-05 can disable the remaining field controls with the same `IsReadOnly` flag: Priority, Deadline, Reminder, the tag entry and badge "×", the Contents toolbar, and the Links grip, pencil, "×" and "New document".
- The plan's end-of-phase human check stays open: on the Debug build, double-click an archived ITEM, check the lock pill and the greyed Save/Undo/Redo, check that the Title can be selected and copied but not changed, and check that Esc returns to the ARCHIVE at once.
- The keyboard path to Archive.OpenItem (`Enter` on a focused card, D-08) belongs to a later plan. This plan adds the double-click only.

## Self-Check: PASSED

- FOUND: `tests/Todo2026.Tests/ItemPageViewingTests.cs`, `src/Todo2026.App/Services/PageNavigator.cs`.
- FOUND on this branch: `9f99b0b`, `8d3dec3`, `d6b0822`, `827a1fc` (`git log 16c0be0..HEAD`).
- Acceptance criteria:
  - Task 1: `ItemPageMode` 1, `ItemViewRequested` 1, `IsReadOnly = readOnly` 1.
  - Task 2: `ItemPage.ReadOnly` 1, `Read only · archived` 1.
  - `scripts/verify.ps1`: `VERIFY PASSED`.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-11-30*
