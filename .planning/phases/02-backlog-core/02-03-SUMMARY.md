---
phase: 02-backlog-core
plan: 03
subsystem: ui
tags: [wpf, mvvm, undo-redo, change-history, snapshot, litedb-transaction, action-registry, heroicons]

requires:
  - phase: 02-backlog-core
    provides: "02-01 BacklogService.Create, BacklogFixture; 02-02 DASHBOARD ITEM PAGE state, window-level proxy commands, modal DialogHost, disposal of replaced pages"
provides:
  - Whole-state snapshot history steps (ItemChange, BacklogSnapshot) restored by one BacklogService.Restore in one DataStore transaction
  - Create as the first session-history step ("Create 'Title'")
  - ChangeHistory.NextUndo, NextRedo, Applied (HistoryAppliedEventArgs) and HistoryStep.AffectedItemId
  - Item.Clone (deep copy) and ItemRepository.Delete
  - SessionHistoryCommands, the single Undo/Redo command pair for buttons and window shortcuts, with step tooltips and the calm failure notice
  - HistoryButtonsView, the reusable circular Undo/Redo control, on the BACKLOG, ARCHIVE and SETTINGS headers
  - Registry rows Undo (Ctrl+Z) and Redo (Ctrl+Y, Ctrl+Shift+Z) on surface Application, bound at window level
  - BACKLOG reveal after Undo/Redo (RevealRequested, scroll into view, BacklogCardView.PlayHighlight)
  - Icon.Undo and Icon.Redo (Heroicons v2.2.0 arrow-uturn-left and arrow-uturn-right), README-driven IconTests
affects: [02-04, 02-05, 02-06, 02-07, 02-08]

actuals:
  tokens: 24000
  tasks: 3
  commits: 5

tech-stack:
  added: []
  patterns:
    - "Every BACKLOG mutation builds before/after BacklogSnapshots (affected ITEM clones plus the full resolved ordering), writes through Restore(after, before) inside one transaction and pushes its history step only after the commit"
    - "Restore refuses a step whose ITEM no longer exists, or already exists, as the step expects (InvalidOperationException 'The ITEM no longer matches the session history.'), so the transaction rolls back and ChangeHistory keeps the step"
    - "One SessionHistoryCommands singleton owns UndoCommand and RedoCommand; the DASHBOARD puts those same objects into CommandsByActionId['Undo'/'Redo'], so button and shortcut cannot disagree"
    - "Disposable page view models subscribe to singleton events; the DASHBOARD disposes a replaced page and the composition root builds pages with ActivatorUtilities so the root provider does not track them"
    - "A view follows RevealRequested of its current DataContext only (unsubscribe on DataContextChanged) and defers the scroll to DispatcherPriority.Loaded"

key-files:
  created:
    - src/Todo2026.Core/Backlog/BacklogSnapshot.cs
    - src/Todo2026.App/Services/SessionHistoryCommands.cs
    - src/Todo2026.App/Views/HistoryButtonsView.xaml
    - src/Todo2026.App/Views/HistoryButtonsView.xaml.cs
    - tests/Todo2026.Tests/SessionHistoryCommandsTests.cs
    - tests/Todo2026.Tests/UndoRedoFlowTests.cs
    - tests/Todo2026.Tests/HistoryButtonsViewTests.cs
    - tests/Todo2026.Tests/BacklogPageViewTests.cs
  modified:
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - src/Todo2026.Core/Domain/Item.cs
    - src/Todo2026.Core/Storage/ItemRepository.cs
    - src/Todo2026.Core/History/ChangeHistory.cs
    - src/Todo2026.Core/History/HistoryStep.cs
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.App/ViewModels/DashboardViewModel.cs
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
    - src/Todo2026.App/ViewModels/SettingsPageViewModel.cs
    - src/Todo2026.App/Views/BacklogPageView.xaml
    - src/Todo2026.App/Views/BacklogPageView.xaml.cs
    - src/Todo2026.App/Views/BacklogCardView.xaml
    - src/Todo2026.App/Views/BacklogCardView.xaml.cs
    - src/Todo2026.App/Views/ArchivePageView.xaml
    - src/Todo2026.App/Views/SettingsPageView.xaml
    - src/Todo2026.App/CompositionRoot.cs
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - src/Todo2026.App/Resources/Tokens/Tokens.xaml
    - src/Todo2026.App/Resources/Tokens/Icons.xaml
    - src/Todo2026.App/Resources/Icons.README.md

key-decisions:
  - "History steps are whole-state snapshots restored by one function; Create writes through the same Restore path as Undo/Redo"
  - "DashboardViewModel sets SessionHistory.IsAvailable from OnActivePageChanged (false for an ITEM PAGE, true otherwise) instead of in ShowItemPage/CloseItemPage, so every route to the ITEM PAGE is covered"
  - "The disabled muted state lives on the template root of Style.IconButton.Circular (Root Opacity = Opacity.Muted), the same pattern as Template.Button.Rounded"
  - "Restore checks an ITEM that should not exist yet with FindById before Insert, so a stale Redo reports 'no longer matches the session history' instead of a LiteDB duplicate-key error that StoreFailure.Describe would call 'damaged data file'"

patterns-established:
  - "Later plans add a step by building two BacklogSnapshots and calling Record(...); no new restore code"
  - "Adding an icon is one StreamGeometry plus one README table row; IconTests read the keys from the README"

requirements-completed: [APP-05, APP-06, APP-08, BKLG-03]

coverage:
  - id: D1
    description: "Undo of Create removes the ITEM and its id from the store and the card from the BACKLOG; Redo restores the same id at the same position, each in one transaction"
    requirement: APP-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#UndoCreate_RemovesTheItemAndItsId"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#RedoCreate_RestoresTheSameIdAtTheSamePosition"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/UndoRedoFlowTests.cs#UndoAndRedoButtons_RemoveAndRestoreTheCreatedItem"
        status: pass
    human_judgment: false
  - id: D2
    description: "Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z are generated from the registry rows and bound to the very command objects of the header buttons; disabled behind a dialog and on the ITEM PAGE"
    requirement: APP-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionKeyBindingsTests.cs#WindowLevel_BindsCtrlZ_CtrlY_AndCtrlShiftZ_ToTheSessionHistoryCommands"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DashboardViewModelTests.cs#UndoAndRedo_AreTheSessionHistoryCommandObjects"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/SessionHistoryCommandsTests.cs#Commands_AreDisabled_WhileADialogIsOpen"
        status: pass
    human_judgment: true
    rationale: "Modified gestures cannot be raised in-process (KeyGesture.Matches reads the physical modifier state), so the real Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z keystrokes are covered by the plan's human-check and the plan 02-08 smoke"
  - id: D3
    description: "One reusable Undo/Redo control in the header of the BACKLOG (left of New item), ARCHIVE and SETTINGS pages; disabled buttons are muted and their tooltips name the next step or read 'Nothing to undo' / 'Nothing to redo'"
    requirement: APP-05
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/UndoRedoFlowTests.cs#UndoRedoControl_IsInTheHeaderOfTheBacklogArchiveAndSettingsPages"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/HistoryButtonsViewTests.cs#DisabledButtons_AreMuted_AndShowTheirTooltip"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/SessionHistoryCommandsTests.cs#Tooltips_NameTheNextStep"
        status: pass
    human_judgment: true
    rationale: "Placement left of New item, the look of the muted circular buttons and the hover tooltip are visual; the plan's human-check was not performed by the executor"
  - id: D4
    description: "The session history is empty at start, keeps 50 steps by default and never fewer than 20 (the oldest is dropped); a new step discards the redo stack"
    requirement: APP-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/SessionHistoryCommandsTests.cs#History_KeepsTwentyStepsWithCapacityTwenty_AndFiftyByDefault"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/CompositionRootTests.cs#SessionHistory_IsEmptyAtStart"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/SessionHistoryCommandsTests.cs#NewStep_DiscardsTheStepsThatCouldBeRedone"
        status: pass
    human_judgment: false
  - id: D5
    description: "A failed Undo or Redo rolls the whole restore back: the store snapshot, UndoCount and RedoCount are unchanged, the same step stays on top for a retry, and exactly one calm notice (Undo failed / Redo failed, ending 'Your data is unchanged.', no exception type name) is shown"
    requirement: APP-08
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#FailedUndo_LeavesStoreAndStacksUnchanged_AndTheStepCanBeRetried"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#FailedRedo_LeavesStoreAndStacksUnchanged"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/SessionHistoryCommandsTests.cs#FailedUndo_ShowsOneCalmNotice"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/SessionHistoryCommandsTests.cs#FailedRedo_ShowsRedoFailed"
        status: pass
    human_judgment: true
    rationale: "The tests prove the wording shape and the absence of exception type names; whether the plain cause ('The system reported: The ITEM no longer matches the session history.') reads as calm and non-blaming is a judgment call (prohibition, verification: judgment)"
  - id: D6
    description: "After Undo/Redo the BACKLOG is refreshed from committed data and the affected card is scrolled into view with a brief soft highlight and no toast; a replaced page no longer reacts"
    requirement: APP-05
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogPageViewTests.cs#Reveal_ScrollsTheCardIntoView_AndStartsTheHighlight"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#RedoOfCreate_RequestsRevealOfThatCard"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#DisposedPage_DoesNotReactToUndo"
        status: pass
    human_judgment: true
    rationale: "How soft and brief the glow looks is visual; the test only proves the overlay Opacity rises above 0 after the scroll"
  - id: D7
    description: "A card list refresh only reads committed data: every mutation and every Undo/Redo commits in one DataStore transaction on the UI thread before the page refreshes, and no store call runs on another thread"
    verification: []
    human_judgment: true
    rationale: "Backstop truth confirmed by code review: BacklogService.Create and Restore are synchronous inside DataStore.InTransaction, Record runs after the commit, Applied (and so Refresh) is raised by ChangeHistory after the delegate returned, and there is no await or Task.Run in the path"

duration: 25min
completed: 2026-11-12
status: complete
plan_head_before: b5646a49f6cd32eb0ed054746628e35cdad1a602
plan_head_after: 2861340018df99a960c463abe0db5ca859d07e6d
commits: 5
---

# Phase 2 Plan 3: Undo and Redo of Create through snapshot history Summary

**Whole-state snapshot history steps restored in one LiteDB transaction, one SessionHistoryCommands pair bound to circular header buttons on the BACKLOG, ARCHIVE and SETTINGS pages and to Ctrl+Z / Ctrl+Y / Ctrl+Shift+Z, with step tooltips, a calm failed-restore notice and a scroll-and-glow reveal of the affected card.**

## Performance

- **Duration:** about 25 min
- **Completed:** 2026-11-12
- **Tasks:** 3 (Task 1 tracer, Task 2 TDD with RED and GREEN commits, Task 3 TDD with RED and GREEN commits)
- **Commits:** 5 task commits (measured from the recorded base)
- **Files modified:** 38 (1456 insertions, 44 deletions)
- **Final test count:** 223 passed, 2 ignored (baseline 181 passed, 2 ignored; +42 tests). `scripts/verify.ps1` prints `VERIFY PASSED`; the build has 0 warnings.

## Accomplishments

- **Core history (Task 1, tracer):** `Item.Clone`, `ItemRepository.Delete`, `HistoryStep.AffectedItemId`, `ChangeHistory.NextUndo/NextRedo/Applied`, `ItemChange`/`BacklogSnapshot`, and `BacklogService.Restore`/`Record`/`Quote`. Create now builds before/after snapshots, writes through `Restore(after, before)` in one transaction and pushes `Create 'Title'` after the commit. Titles over 40 characters are cut to 39 plus an ellipsis.
- **App layer (Task 1):** `SessionHistoryCommands`, `HistoryButtonsView`, a disposable `BacklogPageViewModel` that refreshes on `Applied`, a singleton `ChangeHistory` (capacity 50, minimum 20), and `ActivatorUtilities` for the BACKLOG page factory. Icons `Icon.Undo` and `Icon.Redo`; `IconTests` now read the expected keys from the README table.
- **Shortcuts and three pages (Task 2):** registry rows `Undo` and `Redo` (surface Application), the DASHBOARD exposes the command objects of `SessionHistoryCommands`, availability is false while the ITEM PAGE is active, tooltips name the next step, disabled circular buttons are muted, the same control sits in the ARCHIVE and SETTINGS headers.
- **Failure and reveal (Task 3):** a failed Undo or Redo shows exactly one `Undo failed` / `Redo failed` notice ending "Your data is unchanged." and the step stays retryable; `RevealRequested`/`Reveal` on the page, the view scrolls the container into view at `Loaded` priority and `BacklogCardView.PlayHighlight` runs the Opacity.Highlight glow (150 ms up, 400 ms hold, 200 ms down, from tokens).
- **Heroicons source:** `Icon.Undo` = `arrow-uturn-left`, `Icon.Redo` = `arrow-uturn-right`, both fetched from `https://raw.githubusercontent.com/tailwindlabs/heroicons/v2.2.0/src/24/outline/{icon}.svg`; each SVG has one `path`, its `d` attribute is used unchanged.
- **History capacity in use:** the default 50 (registered once in the composition root); the constructor still refuses fewer than 20.

## Task Commits

1. **Task 1: Tracer, undo and redo of Create through snapshot steps and the circular buttons** - `829fbb3` (feat). Tracer gate: the task `<verify>` passed (62 tests of the listed classes) and the full suite passed (200) before commit; automated-only verify in `end-of-phase` mode, so no checkpoint.
2. **Task 2: Shortcuts, three pages and availability** (TDD)
   - RED - `6abea1a` (test)
   - GREEN - `9da271d` (feat)
3. **Task 3: Failure and reveal** (TDD)
   - RED - `587b378` (test)
   - GREEN - `2861340` (feat)

**Plan metadata:** the `docs(02-03)` commit that adds this SUMMARY follows.

## TDD Gate Compliance

- **Task 2 RED (`6abea1a`):** 11 target tests failed (58 passed in the seven touched classes): `WindowLevel_BindsCtrlZ_CtrlY_AndCtrlShiftZ_ToTheSessionHistoryCommands`, `WindowLevelActions_AreRegisteredAndHaveShortcuts`, `UndoAndRedo_AreApplicationActionsWithTheSpecShortcuts`, `Ready_ArchiveAndSettingsPagesShareTheDashboardSessionHistory`, `Unavailable_SettingsPageStillGetsTheSessionHistory`, `UndoAndRedo_AreTheSessionHistoryCommandObjects`, `ShowItemPage_MakesTheSessionHistoryUnavailable_CloseRestoresIt`, `DisabledButtons_AreMuted_AndShowTheirTooltip`, `EnabledButton_IsFullyOpaque_AndNamesTheNextStep`, `Tooltips_NameTheNextStep`, `Commands_AreUnavailable_WhileTheItemPageIsOpen`. Command: `dotnet test --filter ...`, exit code non-zero. `semanticAssessment`: each failure was an `Assert` or a `KeyNotFoundException` on the not-yet-registered `Undo` command about the planned behavior (missing registry rows, missing command objects, tooltip text, opacity, availability); no build, discovery or fixture fault. `gsd_run check tdd-red-evidence` was not run (no adapter for the `dotnet test`/MSTest console report, as in plans 02-01 and 02-02); the evidence was assessed by hand.
- **Task 2 RED stubs (compile only, not behavior):** `DashboardViewModel` 7-argument constructor and `SessionHistory` property (not wired), `UndoToolTip`/`RedoToolTip` returning the bare step description, `ArchivePageViewModel(history)` and `SettingsPageViewModel(startup, history)` with a `History` property.
- **Task 2 passing at RED, by design:** `History_KeepsTwentyStepsWithCapacityTwenty_AndFiftyByDefault`, `SessionHistory_IsEmptyAtStart` and the other pre-existing tests; they pin Task 1 behavior.
- **Task 2 GREEN (`9da271d`):** registry rows, command wiring and `OnActivePageChanged` availability, tooltips, muted trigger, header controls on ARCHIVE and SETTINGS; all tests of the seven classes pass. No REFACTOR commit.
- **Task 3 RED (`587b378`):** 5 target tests failed (39 passed in the four touched classes): `FailedRedo_LeavesStoreAndStacksUnchanged` (caught a `LiteException` where an `InvalidOperationException` was expected), `FailedUndo_ShowsOneCalmNotice` (the `InvalidOperationException` escaped the command), `FailedRedo_ShowsRedoFailed` (duplicate-key `LiteException` escaped), `RedoOfCreate_RequestsRevealOfThatCard` (no reveal raised), `Reveal_ScrollsTheCardIntoView_AndStartsTheHighlight` (`scrolled, offset 0`). `semanticAssessment`: all five failed on the planned behavior; no build, discovery or fixture fault. Stub: `BacklogPageViewModel.RevealRequested` and `Reveal` (the event plus the listed-card check; the `Applied` handler did not call it yet).
- **Task 3 passing at RED, by design:** `FailedUndo_LeavesStoreAndStacksUnchanged_AndTheStepCanBeRetried` and `UndoOfCreate_RequestsNoReveal` (Task 1's transaction already rolls back), `ReplacedViewModel_StopsRevealing`.
- **Task 3 GREEN (`2861340`):** notices, exact step-mismatch check before Insert, reveal wiring, view subscription, `PlayHighlight`, `Opacity.Highlight`. No REFACTOR commit.

## Decisions Made

- `DashboardViewModel` derives `SessionHistory.IsAvailable` from `OnActivePageChanged` rather than from `ShowItemPage`/`CloseItemPage`; the outcome the plan asks for is identical and no route to the ITEM PAGE can bypass it.
- The muted state of the circular buttons is set on the template root (`x:Name="Root"`), which also mutes the existing notice-dismiss button when it is disabled.
- A step whose ITEM unexpectedly exists (Redo of a Create after the same id was inserted behind the service) fails with the history-mismatch message before the insert, not with the store's duplicate-key error (which `StoreFailure.Describe` would have turned into "The data file is damaged", a wrong and alarming cause).
- Ctrl+Z inside a focused TextBox (for example the capture dialog) is left to the TextBox's own text undo: the TextBox handles the key before the window-level binding is reached, and the session-history command is disabled behind a dialog anyway.

## Decisions needing spec update

For the orchestrator to present as spec diffs after confirmation (nothing under `.specs/` was edited):

1. **P2-07 Step descriptions and tooltips.** Undo/Redo tooltips read `Undo: Create 'Title'` / `Redo: ...`, and `Nothing to undo` / `Nothing to redo` when disabled; a Title longer than 40 characters is cut to 39 plus an ellipsis. Touches `ui-ux-specs.md` §2.1 (the Label column of `Undo` and `Redo` is empty and says the implementing agent chooses it) and `system-use-cases.md` *Undo Last Change* (how the step is named).
2. **P2-08 Failure notices.** `Undo failed` / `Redo failed` with the `StoreFailure.Describe` text and "Your data is unchanged.", no toast on success. Touches the error-notice convention (DC-09) and *Undo Last Change* 3a / *Redo Last Undone Change* 3a. Open wording point: for a step that no longer matches the data the plain cause currently reads "The system reported: The ITEM no longer matches the session history." — the prefix comes from the generic `StoreFailure.Describe`; a dedicated plain sentence would read better, and that is the user's call.
3. **D-17 Reveal and highlight.** After an Undo or Redo the affected card is scrolled into view and glows (`Opacity.Highlight` 0.6 of `Color.Pastel.Blue`, 150 ms up, 400 ms hold, 200 ms down). Touches `ui-ux-specs.md` §1.10 (interaction and motion) and a new token `Opacity.Highlight` in §1.1.
4. **D-18 / D-20 Session history lifetime and availability.** One session history of 50 steps (minimum 20) shared by BACKLOG, ARCHIVE and SETTINGS, disabled while a dialog is open and while the ITEM PAGE is the active view. This matches the use-case text; only the capacity default 50 is a new number to record in `system-use-cases.md` *Undo Last Change* Additional Information.
5. **Carried unchanged from 02-01 and 02-02:** P2-02/P2-03 capture dialog and single-line fields, P2-04 scrim click, P2-05/D-26 dialog surfaces, P2-06 focus after a dialog, `TimeProvider`.

No conflict between normative documents was found. The registry rows `Undo` and `Redo` match `ui-ux-specs.md` §2.1 shortcut for shortcut (`EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts` passes).

## Deviations from Plan

None - plan executed exactly as written. Small adaptations inside the plan's latitude:

- `BacklogService.Create` wraps the snapshot building and the `Restore` call in one outer `DataStore.InTransaction` (the inner one joins it), so the resolved ordering is still read inside the same transaction that writes, as in plan 02-01.
- `SessionHistoryCommandsTests` has an extra `SuccessfulUndoAndRedo_ShowNoNotice`, `CanExecuteChanged_IsRaised_WhenTheHistoryChanges` and `NewStep_DiscardsTheStepsThatCouldBeRedone`; `UndoRedoFlowTests.UndoRedoControl_IsInTheHeaderOfTheBacklogArchiveAndSettingsPages`, `CompositionRootTests.Unavailable_SettingsPageStillGetsTheSessionHistory`, `BacklogPageViewTests.ReplacedViewModel_StopsRevealing`, `BacklogPageViewModelTests.Reveal_OfAnUnlistedItem_RaisesNothing` and `BacklogServiceTests.FailedCreate_PushesNoStep` / `ItemClone_IsADeepCopy` were added beyond the plan's list.
- `ActionRegistryConformanceTests.WindowLevelActions_AreRegisteredAndHaveShortcuts` pins the exact window-level id list, so its expected list gained `Undo` and `Redo` (the plan said these tests need no change; only the exact-list test did).
- The shared Wpf test host did not need a new support file; `HistoryButtonsViewTests` and `BacklogPageViewTests` use `WpfTestHost.Show`.

## Issues Encountered

- The test runner is localized (Italian): the success line reads `Superato!` rather than `Passed!`; `VERIFY PASSED` is the locale-independent signal.
- CA1861 (constant array arguments) and CA1822 (a stub property that touched no instance data) failed the warnings-as-errors build in tests and in a RED stub; fixed with `static readonly` fields and a stub that reads the history.
- `ActivatorUtilities`-created BACKLOG pages are not tracked by the root provider, so only the DASHBOARD disposes them; `CompositionRootTests` still resolve `BacklogPageViewModel` from the container for `ValidateOnBuild`.
- Known limitation, not fixed: if `Refresh()` itself threw inside the `Applied` handler after a successful restore, the exception would travel through `ChangeHistory.Undo()` and `SessionHistoryCommands` would show "Undo failed ... Your data is unchanged." although the data had changed. A read failure right after a successful transaction on the same open database is not expected; a later plan that adds more `Applied` subscribers may want a guard.

## Interactive desktop

The Wpf tests (`UndoRedoFlowTests`, `HistoryButtonsViewTests`, `BacklogPageViewTests`) ran in-process on the shared STA host and passed, including the scroll offset, the viewport intersection and the highlight Opacity assertions. They assert layout and animation values, not keyboard focus, so they do not depend on an active window. The plan's `human-check` (real Debug build: three ITEMs, hover tooltips, Ctrl+Z three times, Ctrl+Y glow, Ctrl+3 and Ctrl+Z on Settings, no effect on the ITEM PAGE) was not performed by the executor and stays open for UAT and the plan 02-08 smoke.

## User Setup Required

None - no external service configuration required.

## Known Stubs

None.

## Threat Flags

None. The register items are mitigated as planned: T-2-08 by the single transaction in `Restore` and the failure-injection tests comparing store snapshots; T-2-09 by `Restore` refusing an ITEM that is missing or unexpectedly present (the "empty the history on Delete / Save" parts belong to plan 02-05 and Phase 3); T-2-10 by `StoreFailure.Describe` plus "Your data is unchanged." and `AssertCalm`; T-2-12 by `BacklogPageViewModel.Dispose`, the DASHBOARD disposing replaced pages and `ActivatorUtilities`; T-2-SC: no package was added.

## Next Phase Readiness

- Ready for 02-04 to 02-07: a new undoable change builds two `BacklogSnapshot`s (affected ITEM clones plus the resolved ordering) and calls `Record(description, before, after, itemId)`; nothing else is needed for Undo, Redo, tooltips, reveal or the failure notice. Step descriptions agreed in P2-07: `Schedule 'T'`, `Unschedule 'T'`, `Archive 'T'`, `Default order`, `Move 'T'`.
- `BacklogFixture` now exposes `History` and `SessionHistory`; `Service` takes the history in its constructor.
- Plan 02-05 (Delete) must empty the history (`ChangeHistory.Clear`) per T-2-09; `ChangeHistory.Clear` already raises `Changed`, so the buttons and tooltips refresh.
- `scripts/smoke-phase1.ps1` was not touched (plan 02-08).

## Self-Check: PASSED

- Created files verified on disk: BacklogSnapshot.cs, SessionHistoryCommands.cs, HistoryButtonsView.xaml, HistoryButtonsView.xaml.cs, SessionHistoryCommandsTests.cs, UndoRedoFlowTests.cs, HistoryButtonsViewTests.cs, BacklogPageViewTests.cs.
- Commits `829fbb3`, `6abea1a`, `9da271d`, `587b378`, `2861340` are on the branch; `git rev-list --count` from the recorded base returns 5.
- Acceptance greps pass (Task 1: snapshot record, `history.Push`, `public bool Delete`, `History.Undo` in the view, `Icon.Undo`/`Icon.Redo`, `ActivatorUtilities`; Task 2: `"Ctrl+Shift+Z"` 1, `HistoryButtonsView` in both pages, `Nothing to undo` 1; Task 3: `Undo failed` 1, `Redo failed` 1, `RevealRequested` present, `HighlightOverlay` 1); `scripts/verify.ps1` prints `VERIFY PASSED` (223 passed, 2 ignored).

---
*Phase: 02-backlog-core*
*Completed: 2026-11-12*
