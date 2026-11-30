---
phase: 06-archive-settings-completion
plan: 01
subsystem: ui
tags: [wpf, mvvm, litedb, virtualization, action-registry, archive]

requires:
  - phase: 02-backlog
    provides: BacklogService archive step, card style, TAG badge style, session history
  - phase: 04-tags-filter
    provides: TagService, Tag.KeyOf, TagBackground/TagForeground converters with the Lavender neutral
provides:
  - ArchiveService.GetArchive (ARCHIVED ITEMs in ARCHIVE order, copies, one read) and Today()
  - ArchiveOrdering.Order (ArchivedDate desc, CreatedDate desc, Id)
  - ArchiveCardViewModel / ArchiveCardView (Archive.Card, Archive.Card.Title, Archive.Card.ArchivedDate)
  - ArchivePageViewModel (IDisposable; Items, TotalCount, IsEmpty, Refresh; re-read on History.Applied)
  - ArchivePageView (Archive.Cards virtualized list, Archive.Empty empty state)
  - Ten Action Registry rows (ui-ux-specs 2.5 and the Change Data Path rows of 2.6)
  - BacklogFixture.ArchiveService and BacklogFixture.NewArchivePage() for later test code
affects: [06-03, 06-06, 06-07, 06-08, 06-10, archive, settings]

actuals:
  tokens: 16700
  tasks: 3
  commits: 6
plan_head_before: 018861a168224127e8adaebb0eac96b5206d988d
plan_head_after: 760334e272d90b5fe7a5e98f2510503f3b32ab9c

tech-stack:
  added: []
  patterns:
    - "Virtualized ItemsControl: own ScrollViewer (CanContentScroll) in the template, recycling VirtualizingStackPanel, pixel scroll, page root is a Grid"
    - "Hover lift on a recycled card through a property DataTrigger (IsMouseOver) with Enter/Exit storyboards, not mouse event triggers"
    - "Disposable page created with ActivatorUtilities inside the ready block, never registered at the root"

key-files:
  created:
    - src/Todo2026.Core/Archive/ArchiveService.cs
    - src/Todo2026.Core/Archive/ArchiveOrdering.cs
    - src/Todo2026.App/ViewModels/ArchiveCardViewModel.cs
    - src/Todo2026.App/Views/ArchiveCardView.xaml
    - src/Todo2026.App/Views/ArchiveCardView.xaml.cs
    - tests/Todo2026.Tests/ArchiveServiceTests.cs
    - tests/Todo2026.Tests/ArchivePageViewModelTests.cs
    - tests/Todo2026.Tests/ArchivePageViewTests.cs
    - tests/Todo2026.Tests/Phase6ActionRowsTests.cs
  modified:
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
    - src/Todo2026.App/Views/ArchivePageView.xaml
    - src/Todo2026.App/CompositionRoot.cs
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - tests/Todo2026.Tests/TagBadgeRenderingTests.cs
    - tests/Todo2026.Tests/CompositionRootTests.cs
    - tests/Todo2026.Tests/DashboardViewModelTests.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs

key-decisions:
  - "The ARCHIVE card list is reconciled by id (move/insert/remove, Update on survivors), like the BACKLOG, so scroll position and recycled containers survive a re-read"
  - "The archive card uses the plain Style.Card (neutral SurfaceRaised), not Style.Card.Backlog, so no Status background can appear"
  - "An ARCHIVED ITEM without an ArchivedDate (foreign record) still shows a card, with the date line reading just 'Archived'; it sorts after every dated ITEM"
  - "ArchiveService keeps DataStore, BacklogRepository, TagRepository and ChangeHistory as private fields now (CS9113 forbids unread primary-ctor parameters under warnings-as-errors), so the planned constructor stays stable for 06-03/06-06"

patterns-established:
  - "Archive list virtualization: copy ArchivePageView's ItemsControl template for any list that only grows"

requirements-completed: [ARCH-01, ARCH-08, UI-06]

coverage:
  - id: D1
    description: "ARCHIVE order in Core: ArchivedDate desc, CreatedDate desc, Id; ARCHIVED only; copies; no write"
    requirement: ARCH-01
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveServiceTests.cs#Order_IsArchivedDateDescending_ThenCreatedDateDescending"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveServiceTests.cs#Order_SameDays_FollowsTheId_WhateverTheInputOrder"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveServiceTests.cs#GetArchive_ListsOnlyArchivedItems_NeverOpenOrScheduled"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveServiceTests.cs#GetArchive_ReturnsCopies_AndWritesNothing"
        status: pass
    human_judgment: false
  - id: D2
    description: "ARCHIVE PAGE lists one card per ARCHIVED ITEM with 'Archived <short date>', re-reads after Undo/Redo, shows the refresh notice on a failed re-read, page created per activation and disposed"
    requirement: ARCH-01
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchivePageViewModelTests.cs#Cards_FollowTheArchiveOrder_AndShowTheArchivedDate"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchivePageViewModelTests.cs#UndoAndRedo_ReReadTheArchive"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchivePageViewModelTests.cs#FailingReReadAfterUndo_ShowsTheRefreshNotice"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/CompositionRootTests.cs#Ready_ArchivePage_IsCreatedPerActivation_NeverResolvedFromTheRoot"
        status: pass
    human_judgment: false
  - id: D3
    description: "Empty ARCHIVE shows the two-line empty state in place of the list; the list is a recycling VirtualizingStackPanel in its own ScrollViewer with no outer one"
    requirement: ARCH-01
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchivePageViewTests.cs#EmptyArchive_ShowsTheTwoLineEmptyState_InPlaceOfTheList"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchivePageViewTests.cs#CardList_IsVirtualized_WithItsOwnScrollViewer_AndNoOuterOne"
        status: pass
    human_judgment: false
  - id: D4
    description: "Archive card badge of a missing TAG renders neutral Lavender; a case-different TAG takes its color; no new token"
    requirement: ARCH-08
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TagBadgeRenderingTests.cs#ArchiveCard_BadgeOfAMissingTag_RendersTheNeutralLavenderBadge"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TagBadgeRenderingTests.cs#ArchiveCard_BadgeOfACaseDifferentTag_TakesThatTagColor_AndKeepsTheCarriedName"
        status: pass
    human_judgment: false
  - id: D5
    description: "Ten ARCHIVE and Change Data Path registry rows with the spec labels and shortcuts; conformance stays green"
    requirement: UI-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/Phase6ActionRowsTests.cs#EveryPhase6Row_IsRegisteredOnce_WithTheSpecLabelShortcutsAndItsSurface"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionRegistryConformanceTests.cs#EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts"
        status: pass
    human_judgment: false
  - id: D6
    description: "Visual check on the Debug build: Ctrl+2 shows calm neutral cards with 'Archived <date>', most recent first; an empty ARCHIVE shows the two-line message"
    verification: []
    human_judgment: true
    rationale: "The plan's <human-check> (end of phase): look and calm of the cards cannot be asserted by a test"

duration: 15min
completed: 2026-11-30
status: complete
---

# Phase 6 Plan 01: ARCHIVE PAGE list Summary

**The ARCHIVE PAGE now lists every ARCHIVED ITEM as a neutral card ("Archived <short date>" with the archive-box icon, TAG badges with Lavender for a missing TAG), ordered in Core by ArchivedDate desc, CreatedDate desc, Id. The list is virtualized, the empty ARCHIVE shows a two-line message, and the ten ARCHIVE and Change Data Path rows are in the Action Registry.**

## Performance

- **Duration:** about 15 min
- **Started:** 2026-11-30T15:14:25Z
- **Completed:** 2026-11-30T15:28:59Z
- **Tasks:** 3
- **Files modified:** 17 (9 created, 8 modified)

## Accomplishments

- `ArchiveService.GetArchive()` reads the store once and returns copies of the ARCHIVED ITEMs in ARCHIVE order (`ArchiveOrdering.Order`). The view model does no ordering (D-06).
- `ArchivePageViewModel` is disposable. It reconciles its cards by id, re-reads after every Undo/Redo and shows "The list could not be refreshed" when a re-read fails. The DASHBOARD creates it with `ActivatorUtilities` inside the ready block (Pitfall 7).
- `ArchiveCardView` reuses the BACKLOG card, badge and text styles on a neutral surface. It has no Status, expiry, grip or buttons (D-03), and it handles hover with a property trigger so recycled containers never keep a stale hover.
- `ArchivePageView` has a Grid root and an `Archive.Cards` ItemsControl that holds its own ScrollViewer around a recycling `VirtualizingStackPanel` (Pitfall 6). With 300 ITEMs only the visible cards are realized. The page also has the `Archive.Empty` two-line empty state (D-05).
- The registry has ten new rows (Archive.OpenItem through Settings.ChangeDataPath:Move), each on its own surface; none is window-level.

## Task Commits

1. **Task 1 (tracer): archived ITEMs as cards, most recent first.** RED `39b340d` (test), GREEN `6ef8139` (feat)
2. **Task 2: empty state, virtualized list, neutral badge.** RED `bc983c6` (test), GREEN `e84c3ec` (feat)
3. **Task 3: ARCHIVE and Change Data Path registry rows.** RED `7927034` (test), GREEN `760334e` (feat)

## TDD notes

- **Task 1 RED:** 14 target tests failed on their assertions, because the Core and view-model stubs returned an empty, unordered archive ("count differs", "Sequence contains no elements" from `.Single()` on the empty list). There were no build, load or fixture faults, and the CompositionRoot and Dashboard tests stayed green. **GREEN:** 59/59 on the plan filter.
- **Task 2 RED:** `EmptyArchive_ShowsTheTwoLineEmptyState_InPlaceOfTheList` failed on "the empty state is shown". The virtualization and badge rows passed already, because Task 1 built the list virtualized and the card on the shared badge style, as the plan asks ("build it virtualized from the start"). Those rows pin behavior rather than drive it. **GREEN:** all pass.
- **Task 3 RED:** the four Phase6ActionRows tests failed because the rows were missing. **GREEN:** 25/25 including `EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts`.
- The RED evidence classifier (`check tdd-red-evidence`) has no adapter for MSTest console or TRX output, so I checked RED by reading the failure messages instead. The plan is `type: execute` with task-level TDD, so no plan-level gate applies.

## Decisions Made

- I reconciled the card list instead of rebuilding it (the BACKLOG pattern), so scroll position survives a re-read.
- `Style.Card` (neutral) is used instead of `Style.Card.Backlog`, so no Status color can reach an archive card.
- If a foreign record has `ArchivedDate` null, its card still shows, the date line reads "Archived", and it sorts after every dated ITEM.
- `ArchiveService` stores its write-side dependencies as private fields now. Under warnings-as-errors, CS9113 rejects unread primary-constructor parameters, and this keeps the constructor in the plan's artifact list stable for later plans.
- The list is hidden with a `DataTrigger` on `IsEmpty`. I did not add a `HasItems` property or an inverse converter.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The old tests used the old ArchivePageViewModel constructor and the root registration**
- **Found during:** Task 1
- **Issue:** `CompositionRootTests.Ready_ArchiveAndSettingsPagesShareTheDashboardSessionHistory` resolved `ArchivePageViewModel` from the root provider, and `DashboardViewModelTests.PageRig` called `new ArchivePageViewModel(history)`. After the constructor change and the removal of the root registration, neither compiles or passes.
- **Fix:** Both now create the page through the DASHBOARD entry factory or `BacklogFixture.NewArchivePage()`. `BacklogFixture` (not in `files_modified`) gained `ArchiveService` and `NewArchivePage()`, the single place tests build the page. I also added two CompositionRoot tests: the page is created per activation and never resolved from the root, and an unavailable store gives no `ArchiveService` and no factory.
- **Files modified:** tests/Todo2026.Tests/CompositionRootTests.cs, tests/Todo2026.Tests/DashboardViewModelTests.cs, tests/Todo2026.Tests/Support/BacklogFixture.cs
- **Committed in:** 39b340d

**2. [Rule 1 - Bug] A StackPanel page root would defeat the virtualization**
- **Found during:** Task 1
- **Issue:** The stub `ArchivePageView` root was a `StackPanel`, which gives the list infinite height, so every card would be realized.
- **Fix:** The root is now a Grid with rows Auto / Auto / * (as Task 2 describes). A test pins that fewer than 60 of 300 cards are realized.
- **Committed in:** 6ef8139

---

**Total deviations:** 2 auto-fixed (1 blocking, 1 bug). **Impact:** both were needed for the planned constructor and the virtualization to work. No scope creep.

## Issues Encountered

- **The full gate `scripts/verify.ps1` never printed `VERIFY PASSED` in this worktree.** The build succeeded every time. On each of three full runs, 1843/1851 tests passed, and 6 to 10 focus or keyboard tests failed (TabCycle_*, CtrlS_/CtrlT_, Esc*, OpeningThePage_*, DownThenEnter_*, LoadedAndSavedText_*, ArrowKeys_*, ClickingASuggestion_*, and others). The failing set was different each run. Every failed test then passed when re-run alone; two needed a second solo run. None of these tests touches code this plan changed: they cover the BACKLOG filter, the ITEM PAGE, dialogs and the date selector. This matches the known flake class (STATE.md) while another executor shares the desktop. **The orchestrator should re-run `scripts/verify.ps1` on an idle desktop after the merge.**

## Known Stubs

None that block the plan goal. These are deliberate interface-first members that later plans wire:

- `ArchivePageViewModel._dialogs` / `_navigator`, `ArchiveCardViewModel._owner`: used by View and Reopen (06-03, 06-06).
- `ArchiveService._data` / `_backlog` / `_tags` / `_history`: used by Reopen and the deletion after an export.
- ArchivePageView grid row 1 is reserved and empty until the filtering area (06-08).

## Decisions needing spec write-back

(For the USER's batch confirmation in plan 06-26. I made no `.specs/` edit.)

1. **ui-ux-specs §1.11 (and/or §2.5 context), empty ARCHIVE (D-05):** add "With no ARCHIVED ITEM the ARCHIVE PAGE shows 'No archived items.' and 'ITEMs you archive on the BACKLOG appear here.' in place of the list (the SETTINGS empty-state pattern)."
2. **ui-ux-specs §2.5 `Archive.ReopenItem` trigger (C-4, D-03):** "archive-restore icon" becomes "arrow-uturn-left icon". The registry row already reads "Circular icon button on the card (arrow-uturn-left icon). Opens the confirmation dialog".
3. **ui-ux-specs §2.5 `Archive.SortBy` trigger (D-02):** "Sort control in the filtering area, with the choices Archive date and Relevance" becomes "Two-segment toggle in the filtering area: Archive date, Relevance". The registry row already uses the new wording.
4. **system-use-cases *Show ARCHIVE PAGE* ordering (optional refinement, assumption A5):** after "ArchivedDate most recent first, then CreatedDate most recent first", add "ITEMs equal on both keep a stable order (by internal id)". This is low impact; any deterministic key meets the current text.
5. **No change for the neutral badge:** ui-ux-specs §1.2 already fixes `Color.Pastel.Lavender` (C-1 resolved by the USER: keep the spec).

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- 06-03 (View / read-only ITEM PAGE) and 06-06 (Reopen) can add card commands through `ArchiveCardViewModel._owner` and the page's `_dialogs` / `_navigator`. They can extend `ArchiveService` without changing its constructor. Tests build the page with `BacklogFixture.NewArchivePage()`.
- 06-08 (filter and sort) fills grid row 1 of `ArchivePageView` and can reuse the reconcile in `ArchivePageViewModel.Refresh`.
- The registry rows for every Phase 6 ARCHIVE and Change Data Path action exist; the later plans only bind them.
- I did not mark REQUIREMENTS.md, STATE.md or ROADMAP.md (worktree mode); the orchestrator owns those writes.

## Self-Check: PASSED

- All 9 created files exist on disk.
- All 6 task commits (39b340d, 6ef8139, bc983c6, e84c3ec, 7927034, 760334e) are on this branch.
- Acceptance greps: CompositionRoot has `ActivatorUtilities.CreateInstance<ArchivePageViewModel>` 1 time and `AddTransient<ArchivePageViewModel>` 0 times. ArchiveService has `GetArchive` (count 1 or more). ArchivePageView has `VirtualizingStackPanel` 2 times and "No archived items." 1 time. Tokens.xaml has `Color.Tag.Neutral` 0 times. ActionRegistry has `"Archive.` / `"Settings.ChangeDataPath` 14 times.
- Gate: the build passed. The full test suite was green except confirmed focus flakes (see Issues Encountered).

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-11-30*
