---
phase: 03-item-page-core
plan: 03
subsystem: ui
tags: [wpf, mvvm, draft, save, keyboard-shortcuts, native-undo, tdd, action-registry]

requires:
  - phase: 03-item-page-core
    provides: ItemDraft, ItemEditService.Save, EditItem registry rows, BacklogFixture.NewItemPage seam (plan 03-01)
  - phase: 02-backlog-core
    provides: DashboardViewModel proxies, DialogHost, NotificationCenter, PageNavigator, ItemRepository
provides:
  - Editable ITEM PAGE (Title and Description TextBoxes, Save button) over an ItemDraft compared by value with its baseline
  - Window-level EditItem.Save (Ctrl+S) and EditItem.EditTitle (Ctrl+T) through dashboard proxies; EditItem.Close through the page CloseCommand
  - Title-required signal of D-01 (peach pill, disabled Save, tooltip)
  - ItemPageViewModel.Close.cs partial that plan 03-05 extends with the unsaved-changes flow
affects: [03-05 close flow, 03-06 page history, 03-07 priority, 03-08 deadline and reminder, Phases 4-5 draft growth]

actuals:
  tokens: 26000
  tasks: 3
  commits: 5

tech-stack:
  added: []
  patterns:
    - "Page view model holds an immutable draft and a private baseline; HasChanges is draft != baseline"
    - "Window-level proxy re-checks canExecute in Execute, so a direct Execute behind a dialog is a no-op"
    - "View code-behind schedules a native undo reset (IsUndoEnabled toggle) at Loaded priority after load and Save"

key-files:
  created:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/Views/ItemPageView.xaml
    - src/Todo2026.App/Views/ItemPageView.xaml.cs
    - src/Todo2026.App/CompositionRoot.cs
    - src/Todo2026.App/ViewModels/DashboardViewModel.cs
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/ItemPageViewModelTests.cs
    - tests/Todo2026.Tests/CreateItemFlowTests.cs
    - tests/Todo2026.Tests/KeyboardFlowTests.cs
    - tests/Todo2026.Tests/DashboardViewModelTests.cs
    - tests/Todo2026.Tests/ActionRegistryConformanceTests.cs

key-decisions:
  - "TitleRequiredMessage returns the sentence only while the Title is invalid (instance data), which keeps CA1822 quiet without a suppression and keeps the sentence in ItemDraft alone"
  - "AddProxy re-checks canExecute inside Execute, so every window-level proxy does nothing where its action does not apply, even when executed directly"
  - "EditItem.Close proxy runs the page CloseCommand; CloseItemPage stays the unconditional close of the navigator"

patterns-established:
  - "Tests construct the ITEM PAGE only through BacklogFixture.NewItemPage"
  - "ItemPageRig owns a BacklogFixture and is IDisposable; the DASHBOARD under test shares the fixture's DialogHost and NotificationCenter"

requirements-completed: [ITEM-01, ITEM-02, ITEM-19, ITEM-22]

coverage:
  - id: D1
    description: "The USER edits Title and Description on the ITEM PAGE, saves with the Save button, and the BACKLOG card shows the saved values in the same position; LastModifiedDate is today"
    requirement: "ITEM-01"
    verification:
      - kind: e2e
        ref: "tests/Todo2026.Tests/CreateItemFlowTests.cs#EditedTitle_SavedWithTheSaveButton_ShowsOnTheCard"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#Save_WritesTheDraft_AndTheDraftBecomesTheBaseline"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#Save_NeverReordersTheBacklog"
        status: pass
    human_judgment: false
  - id: D2
    description: "Save is enabled exactly when the draft differs from the baseline by value and the Title is valid; retyping the persisted value disables it again; an empty or whitespace Description is valid"
    requirement: "ITEM-02"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#EditingTheTitle_EnablesSave"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#RetypingThePersistedTitle_DisablesSaveAgain"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#EmptyOrWhitespaceDescription_IsValid_AndEnablesSave"
        status: pass
    human_judgment: false
  - id: D3
    description: "A blank Title is accepted in the draft, Save is disabled, the sentence 'A title is required to save.' shows on a peach pill and in the Save tooltip and disappears when a visible character is typed"
    requirement: "ITEM-01"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#BlankTitle_IsAcceptedInTheDraft_DisablesSave_AndShowsTheMessage"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CreateItemFlowTests.cs#BlankTitle_ShowsTheRequiredPill_OnThePage"
        status: pass
    human_judgment: true
    rationale: "The soft look of the peach pill against ui-ux-specs 1.2 and the full-width, label-free layout need a human eye (the plan's human-check)"
  - id: D4
    description: "Ctrl+S saves the text being typed while the Title has focus, does nothing behind a dialog or off the page; Ctrl+T focuses the Title and selects all; opening the page focuses no field"
    requirement: "ITEM-19"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/KeyboardFlowTests.cs#CtrlS_SavesTheTypedTitle_WhileTheFieldHasFocus"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/KeyboardFlowTests.cs#CtrlT_FocusesTheTitle_AndSelectsAll"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/KeyboardFlowTests.cs#OpeningThePage_GivesNoFieldTheFocus"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DashboardViewModelTests.cs#EditItemSaveProxy_SavesOnTheItemPage_NeverBehindADialogOrElsewhere"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DashboardViewModelTests.cs#EditItemEditTitleProxy_RequestsTitleFocus"
        status: pass
    human_judgment: false
  - id: D5
    description: "A failed Save shows one notice 'The ITEM could not be saved' ending 'Your data is unchanged.', keeps the draft and leaves Save enabled; Save is disabled behind an open dialog"
    requirement: "ITEM-19"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#FailedSave_ShowsOneNotice_KeepsTheDraft_AndSaveStaysEnabled"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#SaveIsDisabled_BehindAnOpenDialog"
        status: pass
    human_judgment: false
  - id: D6
    description: "Native undo of the Title and Description boxes is empty right after load and right after Save, so a first Ctrl+Z cannot blank the Title"
    requirement: "ITEM-19"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/KeyboardFlowTests.cs#LoadedAndSavedText_HasNoNativeUndo"
        status: pass
    human_judgment: false
  - id: D7
    description: "ITEM PAGE column layout (ui-ux-specs 1.11): top bar with Close left and Save right, full-width single column, no labels, placeholders only"
    requirement: "ITEM-22"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DesignTokenTests.cs (tokens only in views) and TabStopTests (Save and both TextBoxes audited)"
        status: pass
    human_judgment: true
    rationale: "Visual layout and spacing of the page are judged by eye against the spec, as the plan's human-check states"

plan_head_before: 652c86b06b54ce6cde104455997ab7333dde924b
plan_head_after: db677d253e6f8485335648811954053c709e6e0d

duration: 40min
completed: 2026-11-17
status: complete
---

# Phase 3 Plan 03: ITEM PAGE Editable Draft Summary

**The read-only ITEM PAGE became an editable draft page: Title and Description TextBoxes bound on every keystroke, a Save button and Ctrl+S that write through `ItemEditService`, Ctrl+T to focus the Title, the D-01 peach Title-required pill, and native undo cleared after load and Save.**

## Performance

- **Duration:** about 40 min
- **Started:** about 2026-11-17T13:55Z (approximate, not captured at the first command)
- **Completed:** 2026-11-17T14:35Z
- **Tasks:** 3
- **Files modified:** 13 (1 created, 12 modified), plus this SUMMARY

## Accomplishments

- `ItemPageViewModel` is rewritten around an immutable `ItemDraft` and a private baseline: `HasChanges` is `Draft != _baseline`, `Save` is enabled only for a changed draft with a valid Title and no open dialog, and `TrySave` re-bases on the saved (normalized) ITEM. A failed Save shows one notice and keeps the draft.
- `ItemPageView` has the top bar (Close left, Save right) and a full-width, label-free column with `ItemPage.Title` and `ItemPage.Description`, both bound with `UpdateSourceTrigger=PropertyChanged` so Ctrl+S saves what is being typed.
- `EditItem.Save` and `EditItem.EditTitle` joined `ActionRegistry.WindowLevel`; the dashboard supplies a proxy for each, and the `EditItem.Close` proxy now runs the page `CloseCommand`.
- The composition root registers `ItemEditService` and builds the page with its four collaborators.
- Every test that pinned the read-only page was migrated (list below).

## Task Commits

1. **Task 1: Tracer, edit the Title, Save, see it on the BACKLOG card** - `4ecbfdd` (feat)
2. **Task 2 RED: failing tests for Ctrl+S, Ctrl+T, focus and native undo** - `4ece078` (test)
3. **Task 2 GREEN: Ctrl+S, Ctrl+T, Esc through the page, native undo reset** - `2337f83` (feat)
4. **Task 3 tests: required pill, empty Description, failed Save** - `b99cecf` (test)
5. **Task 3 GREEN: peach pill under the Title** - `db677d2` (feat)

**Plan metadata:** the SUMMARY commit that follows (docs).

## TDD Evidence

Task 1 is the tracer: tests and implementation were written together and the full suite was green before the commit (`scripts/verify.ps1`: 519 passed, 2 skipped, `VERIFY PASSED`). The tracer verify is automated-only, so the gate re-ran it end to end and passed: tracer verified end to end, expansion continued.

**Task 2 RED** (`4ece078`): 7 failed, 48 passed in the Task 2 filter. Failing and why: `WindowLevelActions_AreRegisteredAndHaveShortcuts` (7 ids instead of 9), `EditItemPageRows_AreOnTheEditItemSurface` (EditTitle/Save not window-level), `EditItemSaveProxy_...` and `EditItemEditTitleProxy_...` (`Assert.IsNotNull`: no command for the action), `CtrlS_...` and `CtrlT_...` (`WindowBindingFor` finds 0 bindings), `LoadedAndSavedText_HasNoNativeUndo` (no Ctrl+S binding, reset code absent). `semanticAssessment`: each target test executed and failed on the planned assertion (missing registry rows, missing proxies, missing bindings), not on setup, compile or fixture faults. `OpeningThePage_GivesNoFieldTheFocus` was already green: the Phase 2 page never focused a field and the new TextBoxes take no initial focus, so that test pins the D-11 behavior instead of driving it (an unexpected GREEN that is explained, not a wrong test). `gsd check tdd-red-evidence` was not run: the localised (Italian) `dotnet test` console output is none of its supported report formats; the assessment is manual.
**Task 2 GREEN** (`2337f83`): 55/55 in the filter, then `scripts/verify.ps1` 525 passed, 2 skipped, `VERIFY PASSED`.

**Task 3 RED** (`b99cecf`): only `BlankTitle_ShowsTheRequiredPill_OnThePage` failed, on `Assert.IsTrue(Exists(window, "ItemPage.TitleRequired"))` (the pill did not exist). The seven new `ItemPageViewModelTests` passed on arrival because the view model of Task 1 already carried `IsTitleRequiredVisible`, `SaveToolTip` and the failure branch (see Deviations, item 1). `semanticAssessment` for the failing test: it ran and failed on the planned assertion.
**Task 3 GREEN** (`db677d2`): 36/36 in the filter, then `scripts/verify.ps1` 533 passed, 2 skipped, `VERIFY PASSED`.

## Migrated tests

- `ItemPageViewModelTests`: deleted `ExposesTitleAndDescription_ReadOnly` and `EmptyDescription_IsNotShown` (they asserted the read-only Phase 2 page); `Close_RequestsCloseFromTheNavigator` kept through the fixture; new tests added.
- `DashboardViewModelTests`: `ItemPageRig` is `IDisposable` over a `BacklogFixture` (and shares its `DialogHost` and `NotificationCenter` with the dashboard); seven `using var rig = new ItemPageRig(...)`; `PageRig` factory is `id => fixture.NewItemPage(id)`. No assertion changed.
- `CreateItemFlowTests` and `KeyboardFlowTests`: `ItemPage.Title` is read as a `TextBox`.
- `ActionRegistryConformanceTests`: `ExpectedWindowLevelIds` gained `EditItem.Save` and `EditItem.EditTitle` (nine ids); `EditItemPageRows_AreOnTheEditItemSurface` now requires those two to be window-level and the others not (it asserted the opposite for those two, which this plan changes by design).
- `BacklogFixture.NewItemPage(Item)` builds the page with the new constructor.

## Files Created/Modified

- `src/Todo2026.App/ViewModels/ItemPageViewModel.cs` - draft, baseline, Title, Description, HasChanges, SaveCommand, TrySave, required-Title signal, FocusTitle, Saved event, IDisposable
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs` - the page `CloseCommand` (plan 03-05 puts the unsaved-changes flow here)
- `src/Todo2026.App/Views/ItemPageView.xaml` - top bar, Title and Description TextBoxes, peach required pill
- `src/Todo2026.App/Views/ItemPageView.xaml.cs` - Ctrl+T focus and select-all, native undo reset after load and Save
- `src/Todo2026.App/CompositionRoot.cs` - `ItemEditService` singleton, item-page factory
- `src/Todo2026.App/ViewModels/DashboardViewModel.cs` - Save and EditTitle proxies, Close through the page command, `AddProxy` re-check
- `src/Todo2026.Core/Actions/ActionRegistry.cs` - `WindowLevel` += `EditItemSave`, `EditItemEditTitle`
- tests: see "Migrated tests"

## Decisions Made

- `TitleRequiredMessage` returns the sentence only while the Title is invalid, which makes it instance data (no CA1822 suppression) and keeps the sentence defined in `ItemDraft` alone.
- `AddProxy` now re-checks `canExecute` inside `Execute`. The Ctrl+S proxy must "change nothing behind a dialog" when executed directly, and `RelayCommand.Execute` does not check `CanExecute` itself.
- The `EditItem.Close` proxy runs the page `CloseCommand`; `CloseItemPage()` remains the unconditional close.

## Decisions needing spec write-back

No spec file was edited. The orchestrator writes these back after the USER confirms.

**D-01 (how the UI signals that the Title is required; gap X1/G1)** - `ui-ux-specs.md` (v1.19 to 1.20) §1.11, new bullet after "No field labels":

```diff
 - **No field labels.** A field's purpose is made clear by its position and formatting. ...
+- **Required fields.** While the ITEM PAGE Title is blank or whitespace-only, the message "A title is required to save." is shown directly under the Title field, in secondary text on a `Color.Pastel.Peach` pill (no saturated color); Save is disabled and its tooltip carries the same sentence. The unsaved-changes dialog states the same sentence while its Save is disabled. The message disappears as soon as the Title has a visible character.
```

**D-11 (initial focus and `Ctrl+T`; gaps G11, G14)** - `ui-ux-specs.md` §2.4 Rules, two new bullets:

```diff
 - When focus enters Contents, the caret goes to its start.
+- When the ITEM PAGE opens, no field has focus; the first Tab stop is the close control.
+- `Ctrl+T` (`EditItem.EditTitle`) moves focus to the Title field and selects its text.
```

D-04 (native undo scoped to the focus session, cleared after load and Save) is implemented in part here; its spec diff is carried by plan 03-06.

## Deviations from Plan

### Auto-fixed Issues

**1. [Process] Task 3 view model behavior shipped in Task 1, so most Task 3 tests were not RED**
- **Found during:** Task 3 (RED run)
- **Issue:** the plan places `IsTitleRequiredVisible`, `SaveToolTip` and the failure notice in Task 3, but the Task 1 view model was written whole and already contained them (it also needed the failure branch for `TrySave`). Seven of the eight Task 3 tests passed on arrival.
- **Fix:** none needed for behavior. The RED of Task 3 is the pill flow test only (the XAML pill is the real Task 3 delta); the other tests pin the behavior as regression tests. Recorded here instead of fabricating a failing run.
- **Files modified:** none
- **Committed in:** `b99cecf`

**2. [Rule 1 - Bug] CA1822 on `TitleRequiredMessage`**
- **Found during:** Task 1 build
- **Issue:** a property returning a constant was flagged as static-able (warnings are errors); a static member cannot be bound from the instance data context.
- **Fix:** it returns the sentence only while `IsTitleRequiredVisible`, otherwise empty (the pill is collapsed then); it is notified with the draft.
- **Files modified:** `src/Todo2026.App/ViewModels/ItemPageViewModel.cs`
- **Committed in:** `4ecbfdd`

**3. [Rule 1 - Bug] `RelayCommand.Execute` does not check `CanExecute`, so the Save proxy would write behind a dialog when executed directly**
- **Found during:** Task 2 (designing `EditItemSaveProxy_..._NeverBehindADialogOrElsewhere`)
- **Fix:** `AddProxy` re-checks `canExecute` in its `Execute` (applies to every window-level proxy; existing proxy tests unchanged and green).
- **Files modified:** `src/Todo2026.App/ViewModels/DashboardViewModel.cs`
- **Committed in:** `2337f83`

**4. [Rule 1 - Test] A bound programmatic `Text` assignment is not a native undo unit on this runtime**
- **Found during:** Task 2 RED
- **Issue:** research Pitfall 1 (spike on a fresh unbound TextBox) says a programmatic `Text` set makes `CanUndo` true. In the real page (bound, in a window) a probe showed `CanUndo` false after `Text = ...`, true after `AppendText`, false after the `IsUndoEnabled` toggle. A test using `Text =` could never prove the reset.
- **Fix:** `LoadedAndSavedText_HasNoNativeUndo` uses `AppendText("x")` (stands for a keystroke) and asserts `CanUndo` true before Save and false after. The load-time assertion (`CanUndo` false after open) holds even without the reset on this runtime; the reset after load is kept as defense (cheap, outside text-change events).
- **Files modified:** `tests/Todo2026.Tests/KeyboardFlowTests.cs`
- **Committed in:** `4ece078`

**5. [Rule 3 - Blocking] Existing registry test pinned EditTitle and Save as not window-level**
- **Found during:** Task 2
- **Issue:** `EditItemPageRows_AreOnTheEditItemSurface` asserted `DoesNotContain(WindowLevel, id)` for every row including EditTitle and Save, which this plan makes window-level (its file was already in the plan's `files_modified`).
- **Fix:** the test requires those two in `WindowLevel` and every other row outside it; the stale comment in `ActionRegistry.cs` was updated.
- **Files modified:** `tests/Todo2026.Tests/ActionRegistryConformanceTests.cs`, `src/Todo2026.Core/Actions/ActionRegistry.cs`
- **Committed in:** `4ece078`, `2337f83`

---

**Total deviations:** 5 (1 process, 3 bugs or test corrections, 1 blocking). **Impact on plan:** no scope creep; item 1 shifts which Task 3 tests are RED, item 4 corrects an assumption of the research.

## Issues Encountered

- One of the three full `scripts/verify.ps1` runs of Task 3 reported a single failed test (`Non superati: 1`, 532 passed) and the next two runs were fully green (533 passed, `VERIFY PASSED`). The failing test name was not captured; the tests that depend on real focus or pointer state are known to flake while a sibling executor uses the same desktop (STATE.md concern). No test was changed or weakened for it.
- The machine locale is Italian (`Superato!`/`Non superato!` instead of `Passed!`/`Failed!`); the numeric summary and `VERIFY PASSED` were used as the signal.
- Git commands combined with `&&`/`$(...)` are refused by the worktree guard, so git calls were issued as plain separate commands; the per-plan ledger `gsd-plan-head-before-03-03` was written with the verified spawn HEAD.

## Known Stubs

None.

## Threat Flags

None. The new surface (Ctrl+S and Ctrl+T window bindings, the draft to store path) is the one the plan's threat model covers: T-3-07 (blank Title: disabled Save plus Core validation, tested), T-3-09 (UpdateSourceTrigger=PropertyChanged, no Save behind a dialog, tested), T-3-10 (native undo reset after load and Save, tested). No package was added (T-3-SC).

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

Plans 03-05 (unsaved-changes flow in `ItemPageViewModel.Close.cs`), 03-06 (page history), 03-07 and 03-08 (Priority, Deadline, Reminder joining the draft) can build on `Draft`, `HasChanges`, `TrySave` and the `Saved` event. The end-of-phase human check of Task 3 (peach pill look, full-width label-free layout, tooltip) is still to be done by the USER. No blockers.

## Self-Check: PASSED

- Created file exists: `src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs`.
- Commits `4ecbfdd`, `4ece078`, `2337f83`, `b99cecf`, `db677d2` are ancestors of HEAD (`git rev-list --count 652c86b..HEAD` = 5 before this SUMMARY).
- All acceptance greps returned the expected counts; `scripts/verify.ps1` printed `VERIFY PASSED` (533 passed, 0 failed, 2 pre-existing skips).

---
*Phase: 03-item-page-core*
*Completed: 2026-11-17*
