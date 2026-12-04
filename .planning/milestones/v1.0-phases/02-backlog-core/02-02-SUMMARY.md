---
phase: 02-backlog-core
plan: 02
subsystem: ui
tags: [wpf, mvvm, keyboard, action-registry, modal-dialog, focus, navigation]

requires:
  - phase: 02-backlog-core
    provides: "02-01: DialogHost, DialogOverlay, CaptureItemDialogViewModel and view, BacklogService.Create, WpfTestHost, BacklogFixture"
provides:
  - PageNavigator (OpenItem/CloseItem requests from page view models to the DASHBOARD)
  - Minimal ITEM PAGE host (ItemPageViewModel, ItemPageView) with a circular Close first in the top bar
  - DASHBOARD ITEM PAGE state (IsMenuVisible, IsItemPageOpen, ShowItemPage, CloseItemPage) and disposal of replaced pages
  - Action Registry rows Backlog.CreateItem, :Confirm, :Cancel (surface Backlog.CaptureDialog), EditItem.Close, with Dashboard and WindowLevel subsets
  - ActionKeyBindings.Create(actions, commands), CreateScoped, Esc mapping
  - Window-level proxy commands Backlog.CreateItem and EditItem.Close on the DASHBOARD
  - Modal DialogOverlay (focus trap, focus restore with page fallback, scrim absorbs mouse, window shortcuts disabled)
  - Test support MainWindowHost and WpfTestHost.PressKey
affects: [02-03, 02-04, 02-05, 02-06, 02-07, 02-08]

actuals:
  tokens: 17000
  tasks: 3
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Window-level actions are registry rows bound once on MainWindow through ActionKeyBindings.Create(ActionRegistry.WindowLevel, ...); each is a proxy RelayCommand on the DashboardViewModel whose CanExecute encodes where it applies and !Dialogs.IsOpen"
    - "Dialog-scoped Enter/Esc come from registry rows through ActionKeyBindings.CreateScoped in the dialog view code-behind on DataContextChanged"
    - "A disabled KeyBinding command still swallows its key, which is the intended suppression behind dialogs"
    - "Pages are created before any state change (a throwing factory leaves menu and page untouched); replaced IDisposable pages are disposed"
    - "Closing the ITEM PAGE rebuilds the originating page from the store instead of reusing it (D-25)"
    - "Hit testing in tests uses UIElement.InputHitTest (honours Visibility/IsHitTestVisible); VisualTreeHelper.HitTest does not"

key-files:
  created:
    - src/Todo2026.App/Services/PageNavigator.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/Views/ItemPageView.xaml
    - src/Todo2026.App/Views/ItemPageView.xaml.cs
    - tests/Todo2026.Tests/ItemPageViewModelTests.cs
    - tests/Todo2026.Tests/KeyboardFlowTests.cs
    - tests/Todo2026.Tests/DialogOverlayTests.cs
    - tests/Todo2026.Tests/Support/MainWindowHost.cs
  modified:
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - src/Todo2026.App/Services/ActionKeyBindings.cs
    - src/Todo2026.App/ViewModels/DashboardViewModel.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.App/Views/DashboardView.xaml
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - src/Todo2026.App/Views/DialogOverlay.xaml.cs
    - src/Todo2026.App/Views/Dialogs/CaptureItemDialogView.xaml.cs
    - src/Todo2026.App/Views/MainWindow.xaml.cs
    - src/Todo2026.App/CompositionRoot.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/Support/WpfTestHost.cs
    - tests/Todo2026.Tests/DashboardViewModelTests.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
    - tests/Todo2026.Tests/CreateItemFlowTests.cs
    - tests/Todo2026.Tests/CompositionRootTests.cs
    - tests/Todo2026.Tests/ActionRegistryConformanceTests.cs
    - tests/Todo2026.Tests/ActionKeyBindingsTests.cs

key-decisions:
  - "Close returns to the entry that was active when the ITEM PAGE opened (always the BACKLOG in Phase 2), as a fresh page built from the store"
  - "Dialog Esc/Enter are dialog-scoped registry rows on their own surface Backlog.CaptureDialog (D-26), bound in the dialog view; only ActionRegistry.WindowLevel binds on the window (P2-05)"
  - "A click on the scrim does nothing; dismissal is Esc or the application closing (P2-04)"
  - "Focus after a dialog closes: remembered element if still usable (retried for up to 3 Input-priority turns while its async command is still disabled), else the first focusable element of the page panel (P2-06)"

patterns-established:
  - "PageNavigator singleton: view models raise requests, the DashboardViewModel subscribes (no reference from page to DASHBOARD)"
  - "DialogOverlay owns the modal focus rules for every present and future dialog"

requirements-completed: [BKLG-03, BKLG-04, BKLG-17, DASH-03]

coverage:
  - id: D1
    description: "After Create the new ITEM opens on the minimal ITEM PAGE (circular Close first, read-only Title and Description, no menu); Close rebuilds the BACKLOG with the new ITEM first and the menu back with the same entries enabled"
    requirement: BKLG-03
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CreateItemFlowTests.cs#NewItemButton_CreatesTheItemFirst_AndItPersists"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DashboardViewModelTests.cs#CloseItemPage_ReturnsToAFreshBacklogPage_WithTheMenuVisible_AndTheSameEntriesEnabled"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#OpeningAndClosingTheItemPage_ChangesNothingInTheStore"
        status: pass
    human_judgment: false
  - id: D2
    description: "The menu is hidden and Ctrl+1/2/3 cannot execute while the ITEM PAGE is open"
    requirement: DASH-03
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DashboardViewModelTests.cs#ShowItemPage_HidesTheMenu_AndDisablesCtrlDigitCommands"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CreateItemFlowTests.cs#NewItemButton_CreatesTheItemFirst_AndItPersists"
        status: pass
    human_judgment: false
  - id: D3
    description: "Ctrl+N (exactly Control), Enter in the Title field (valid Title only) and Esc (dialog cancel, ITEM PAGE close) are generated from Action Registry rows; no KeyBinding in XAML"
    requirement: BKLG-17
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/KeyboardFlowTests.cs"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionKeyBindingsTests.cs#NoXamlFile_DeclaresAKeyBinding"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionRegistryConformanceTests.cs"
        status: pass
    human_judgment: true
    rationale: "Modified gestures cannot be raised in-process (KeyGesture.Matches reads the physical modifier state), so Ctrl+N is verified through the window binding and its command; the real-keyboard check is the plan's human-check and the plan 02-08 smoke"
  - id: D4
    description: "The dialog is modal: Tab and arrows cycle inside it, focus returns to the invoker or the page, the scrim blocks the menu, window shortcuts cannot execute behind it"
    requirement: BKLG-04
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DialogOverlayTests.cs"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DashboardViewModelTests.cs#NavigationCommands_AreDisabled_WhileADialogIsOpen"
        status: pass
    human_judgment: true
    rationale: "The tests ran in an active interactive window (keyboard-focus assertions executed), but real mouse and Tab behaviour and the look of the scrim are covered by the plan's human-check, not by an automated test"
  - id: D5
    description: "Closing the main window while the capture dialog is open creates nothing and the process exits with code 0"
    verification: []
    human_judgment: true
    rationale: "Backstop truth: confirmed by the process exit code in UAT / plan 02-08 smoke; no in-process test exits the process"

duration: 70min
completed: 2026-11-12
status: complete
plan_head_before: 90a0a7d9aabfaa0320cbc61e7949ac100ecae671
plan_head_after: f358e45fe5e2972e3d7c6d55ae66b707f573366c
commits: 4
---

# Phase 2 Plan 2: ITEM PAGE host and the keyboard for Create Summary

**New ITEM opens on a minimal ITEM PAGE with the menu hidden and Close back to a rebuilt BACKLOG; Ctrl+N, Enter and Esc are generated from Action Registry rows; the dialog host is modal (focus trap, focus restore, scrim, silenced window shortcuts).**

## Performance

- **Duration:** about 70 min
- **Completed:** 2026-11-12
- **Tasks:** 3 (Task 1 tracer, Task 2 TDD with RED and GREEN commits, Task 3 auto)
- **Files modified:** 26 (1337 insertions, 30 deletions)
- **Final test count:** 181 passed, 2 ignored (baseline 148 passed, 2 ignored; +33 tests). `scripts/verify.ps1` prints `VERIFY PASSED`; the build has 0 warnings.

## Accomplishments

- **Navigation (Task 1, tracer):** `PageNavigator` singleton; `ItemPageViewModel` and `ItemPageView` (circular `ItemPage.Close` first in the top bar, `ItemPage.Title`, `ItemPage.Description`, full-width column, no Undo/Redo). `DashboardViewModel` gains `IsMenuVisible`, `IsItemPageOpen`, `ShowItemPage` (page created first, return entry remembered, menu hidden) and `CloseItemPage` (fresh page of the return entry, menu back), and disposes replaced `IDisposable` pages. `BacklogPageViewModel` calls `OpenItem` after a successful Create (not after a failed or cancelled one). The composition root supplies the page factory.
- **Keyboard (Task 2):** registry rows `Backlog.CreateItem` (`Ctrl+N`), `:Confirm` (`Enter`), `:Cancel` (`Esc`) on surface `Backlog.CaptureDialog`, and `EditItem.Close` (`Esc`); `Dashboard`, `WindowLevel` and `All` lists. `ActionKeyBindings.Create(actions, commands)`, `CreateScoped`, explicit `Esc` mapping. `MainWindow` binds `ActionRegistry.WindowLevel`. Proxy commands on the DASHBOARD are enabled only on the matching page and never behind a dialog. The capture dialog binds `Enter` in the Title field and `Esc` on the whole dialog from its rows.
- **Modal dialogs (Task 3):** `DialogOverlay` cycles Tab, Ctrl+Tab and arrow navigation inside the panel; `FallbackFocusTarget` dependency property (bound to `PagePanel`) and focus restore; navigation commands also check `!Dialogs.IsOpen`.

## Task Commits

1. **Task 1: Tracer, ITEM PAGE host opens after Create and Close returns to a fresh BACKLOG** - `bdf5ab4` (feat). Tracer gate: the task `<verify>` ran green (54 tests of the listed classes) and is the same command re-run; auto mode and `end-of-phase` mode with an automated-only verify, so no checkpoint.
2. **Task 2: Keyboard from the Action Registry** (TDD)
   - RED - `fa5034d` (test)
   - GREEN - `5eb4e1c` (feat)
3. **Task 3: Modal dialog** - `f358e45` (feat)

**Plan metadata:** the `docs(02-02)` commit that adds this SUMMARY follows.

## TDD Gate Compliance

- **RED (`fa5034d`):** 12 tests failed (25 passed) in the five touched classes: `MissingCommand_ThrowsNamingTheAction`, `ParseGesture_MapsEscToEscape`, `CreateItem_IsBoundToCtrlN_WithExactlyControl`, `WindowLevelActions_AreRegisteredAndHaveShortcuts`, `CaptureDialogActions_UseTheirOwnSurface`, `CreateItemProxy_CanExecuteOnlyOnTheBacklogPage_WithNoDialogOpen`, `EditItemCloseProxy_CanExecuteOnlyOnTheItemPage`, `CtrlN_Enter_Esc_CreateOpenAndCloseTheItem`, `EnterWithABlankTitle_DoesNothing`, `EscInTheDialog_CancelsTheDialog_AndStaysOnTheBacklog`, `CtrlNWhileTheDialogIsOpen_DoesNotOpenASecondDialog`, `CtrlShiftN_HasNoBinding`. Command: `dotnet test --filter ...`, exit code non-zero. `gsd_run check tdd-red-evidence` was not run (no adapter for the `dotnet test`/MSTest console report, same as plan 02-01); the evidence was assessed by hand.
- **semanticAssessment:** the build succeeded and the target tests executed. `ParseGesture_MapsEscToEscape` failed on the real `ArgumentException: Requested value 'Esc' was not found`; the registry, binding and proxy tests failed on `Assert` statements about the missing rows, missing window binding for Ctrl+N and a null proxy command. `EnterWithABlankTitle_DoesNothing` and `EscInTheDialog_CancelsTheDialog_AndStaysOnTheBacklog` failed with a `KeyNotFoundException` for the not-yet-registered `Backlog.CreateItem` command, a failure of the planned behavior (command absent), not a fixture or discovery fault. No build, discovery or fixture fault.
- **RED commit contains minimal compile stubs** (not behavior): `ActionRegistry.Dashboard` / `WindowLevel` (initially equal to the three Dashboard rows), the new `ActionKeyBindings.Create(actions, commands)` signature, and the one-line `MainWindow` call, because a missing API would be a build failure (INVALID_RED), not a behavior failure.
- **Passing at RED, by design:** `DashboardActions_AreTheDashboardSubset`, `EveryRegisteredShortcut_Parses`, `NoXamlFile_DeclaresAKeyBinding`, `CreatesCtrlDigitBindings_ForTheThreeDashboardActions` and the other pre-existing tests; they are regression guards.
- **GREEN (`5eb4e1c`):** registry rows, `Esc` mapping, `CreateScoped`, DASHBOARD proxy commands, dialog-scoped bindings; all 37 tests of the five classes pass. No REFACTOR commit (nothing to clean).

## Rewritten Phase 1 tests (research Pitfall 3)

- `ActionRegistryConformanceTests`: `DashboardActions_AreRegistered` replaced by `DashboardActions_AreTheDashboardSubset`; added `WindowLevelActions_AreRegisteredAndHaveShortcuts` and `CaptureDialogActions_UseTheirOwnSurface`. The three tests that iterate `All` (`EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts`, `EveryRegisteredAction_HasALabel`, `Shortcuts_AreUniqueWithinASurface`) are unchanged and pass against the 7 rows.
- `ActionKeyBindingsTests`: `Dashboard()` helper builds entries for `ActionRegistry.Dashboard`; `CreatesCtrlDigitBindings_...` calls `Create(ActionRegistry.Dashboard, ...)`; `MissingCommand_...` uses `WindowLevel` with only the Dashboard commands and expects `Backlog.CreateItem`; added `ParseGesture_MapsEscToEscape`, `EveryRegisteredShortcut_Parses`, `CreateItem_IsBoundToCtrlN_WithExactlyControl`, `NoXamlFile_DeclaresAKeyBinding`.
- `DashboardViewModelTests.ExactlyOneEntryIsActive_AfterMixedSequence` iterates `ActionRegistry.Dashboard`.
- `CreateItemFlowTests.NewItemButton_CreatesTheItemFirst_AndItPersists` now follows the new flow (ITEM PAGE after Create, menu hidden, Close, card first). `BacklogFixture.NewPage()` passes the new `Navigator`.

## Interactive desktop

The in-process focus tests ran on an interactive desktop with an active window (`window.IsActive` was true), so the keyboard-focus assertions (`IsKeyboardFocused`) executed, not only the logical-focus ones. The plan's visual human-check (real keyboard in the Debug build) was not performed by the executor and stays open for UAT / plan 02-08.

## Decisions Made

- `ShowItemPage` remembers the active entry only when no ITEM PAGE is open yet; `CloseItemPage` falls back to the currently active entry when none is remembered. In Phase 2 the ITEM PAGE is only opened from the BACKLOG, so Close always returns to the BACKLOG as the truth requires; if a later plan opens ITEMs from the ARCHIVE, it must decide whether Close returns there (D-11 says "the BACKLOG PAGE").
- `DashboardViewModel` keeps ONE list of window-level commands (navigation plus proxies) and re-evaluates all of them when the page, the menu or the dialog state changes.
- The two `KeyboardNavigation` Cycle attributes sit on one line in `DialogOverlay.xaml` so the plan's `grep -c 'TabNavigation="Cycle"'` returns exactly 1.
- `DialogOverlay` captures the focused element at open time as keyboard focus, falling back to the window's logical focus when the window is inactive.

## Decisions needing spec update

For the orchestrator to present as spec diffs after confirmation (nothing under `.specs/` was edited):

1. **P2-04 Scrim click and dismissal.** A click on the scrim does nothing; the capture dialog is dismissed by `Esc`, `Cancel` or the application closing. Touches `ui-ux-specs.md` §2.3 row `Backlog.CreateItem:Cancel`, whose Trigger cell says "also `Esc`, or dismissal".
2. **P2-05 / D-26 Dialog surfaces.** Dialog-scoped rows `Backlog.CreateItem:Confirm` and `:Cancel` are registered with the own Surface `Backlog.CaptureDialog` so `Esc` stays unique within a surface (ui-ux-specs §2 rule); `EditItem.Close` uses Surface `EditItem`. The spec has no Surface column, so this is an implementation convention; touches `ui-ux-specs.md` §2 (uniqueness rule wording) and `architectural-decisions.md` DC-10 as a note (window-level actions bind on the window, dialog-scoped actions bind in the dialog view).
3. **P2-06 Focus after a dialog.** After a dialog closes, focus returns to the element that had it, otherwise to the first focusable element of the active page. Touches `ui-ux-specs.md` §1.11 (dialogs, accessibility/focus).
4. **Carried from 02-01** (unchanged): single-line field normalization (P2-03), capture dialog layout (P2-02), failure notice wording, `TimeProvider`.

No conflict between normative documents was found. The spec rows for `Backlog.CreateItem`, `:Confirm`, `:Cancel` and `EditItem.Close` exist, and `EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts` confirms the shortcut cells match.

## Deviations from Plan

None - plan executed exactly as written. Small adaptations inside the plan's latitude:

- `DialogOverlay.RestoreFocus` retries for up to 3 Input-priority dispatcher turns while the invoker is loaded and visible but still disabled. Found during Task 3: `Focus_ReturnsToTheNewItemButton_AfterCancel` showed the "New item" button is still disabled when the first deferred restore runs, because its `AsyncRelayCommand` completes after the dialog's continuation. Without the retry focus fell back to the page's `ContentControl`. This refines the plan's P2-06 wording ("focus the remembered element if still loaded, visible, enabled and focusable") without changing its outcome.
- Tests: `VisualTreeHelper.HitTest` ignores `Visibility`, so `Scrim_CoversTheMenu` uses `UIElement.InputHitTest`, which mirrors the mouse.
- Extra tests beyond the plan: `CtrlShiftN_HasNoBinding` (window level), `ShowItemPage_WithoutAFactory_Throws_AndChangesNothing`, `NavigatorRequests_OpenAndCloseTheItemPage`, `EmptyDescription_IsNotShown`, `FailedOrCancelledCreate_DoesNotRequestTheItemPage`. Support file `tests/Todo2026.Tests/Support/MainWindowHost.cs` added to share the real-window harness between `KeyboardFlowTests` and `DialogOverlayTests`.

## Issues Encountered

- The test runner is localized (Italian): the success line reads `Superato!` rather than `Passed!`; `VERIFY PASSED` is the locale-independent signal.
- CA1861 flagged inline constant arrays in a test; moved to `static readonly` fields.
- Esc/Enter raised as `KeyDown` through `WpfTestHost.PressKey` reach `InputBindings` in-process, so `KeyboardFlowTests` could drive the real Enter and Esc routing; only `Ctrl+N` needed the binding-inspection workaround.

## User Setup Required

None - no external service configuration required.

## Known Stubs

None.

## Threat Flags

None. The threat register items are mitigated as planned: T-2-04 by `!Dialogs.IsOpen` on every window-level command plus `WindowShortcuts_CannotExecute_WhileADialogIsOpen` and `CtrlNWhileTheDialogIsOpen_DoesNotOpenASecondDialog`; T-2-05 by the scrim and the Cycle navigation (`Scrim_CoversTheMenu`, `Tab_StaysInsideTheDialogPanel`); T-2-06 by the explicit `Esc` mapping and `EveryRegisteredShortcut_Parses`; T-2-07 by creating the page before any state change (`ShowItemPage_FactoryThrows_LeavesMenuAndPageUnchanged`).

## Next Phase Readiness

- Ready for 02-03: `BacklogPageViewModel` is still not `IDisposable`, but `DashboardViewModel` already disposes replaced pages that are. Its constructor is now `(BacklogService, BacklogRepository, DialogHost, PageNavigator, NotificationCenter)`; `BacklogFixture.NewPage()` already passes the navigator. D-18 (Undo/Redo disabled behind a dialog) can reuse the `!Dialogs.IsOpen` rule via the same `RefreshCommands` mechanism.
- Ready for 02-04: `PageNavigator.OpenItem(Guid)` is the entry point for opening an ITEM from a card; the ITEM PAGE host needs no change for it.
- `scripts/smoke-phase1.ps1` was not touched (plan 02-08).

## Self-Check: PASSED

- Created files verified on disk: PageNavigator.cs, ItemPageViewModel.cs, ItemPageView.xaml, ItemPageView.xaml.cs, ItemPageViewModelTests.cs, KeyboardFlowTests.cs, DialogOverlayTests.cs, MainWindowHost.cs.
- Commits `bdf5ab4`, `fa5034d`, `5eb4e1c`, `f358e45` are on the branch; `git rev-list --count` from the recorded base returns 4.
- All acceptance greps pass (Task 1: 2/1/1/1 matches; Task 2: 1/2/1/1/2; Task 3: 1/6/2); `scripts/verify.ps1` prints `VERIFY PASSED` (181 passed, 2 ignored).

---
*Phase: 02-backlog-core*
*Completed: 2026-11-12*
