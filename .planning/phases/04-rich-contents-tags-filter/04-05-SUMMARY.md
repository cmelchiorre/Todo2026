---
phase: 04-rich-contents-tags-filter
plan: 05
subsystem: ui
tags: [wpf, settings, tag-management, dialog, undo-redo, swatches, ctrl-n-router]

requires:
  - phase: 04-rich-contents-tags-filter
    provides: "04-03 TagService (CreateOrRecolor, Edit, CountActiveCarriers, Delete, Find, GetAllSorted) with undoable steps; 04-04 Style.TagBadge, TagColors palette, Settings registry rows, Icon.Pencil"
provides:
  - SETTINGS PAGE TAG section (alphabetical colored badges, empty state, New TAG, pencil and x on each badge)
  - TagEditorDialogViewModel / TagEditorDialogView (create and edit modes, swatches, #RRGGBB field) mapped in DialogOverlay
  - Style.Swatch (round RadioButton swatch)
  - Ctrl+N router in DashboardViewModel (BACKLOG creates an ITEM, SETTINGS opens the TAG dialog)
  - SettingsPageViewModel as a disposable page with History.Applied refresh
affects: [04-10]

tech-stack:
  added: []
  patterns:
    - "Disposable page created by ActivatorUtilities with an optional service (TagService null while the store is unavailable)"
    - "Dialog view model validates for display, the service validates again; swatch IsChecked is two-way so click, Space and UI Automation all choose"
    - "One window command per gesture routes by the active page (Ctrl+N)"

key-files:
  created:
    - src/Todo2026.App/ViewModels/SettingsTagItem.cs
    - src/Todo2026.App/ViewModels/Dialogs/TagEditorDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/TagEditorDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/TagEditorDialogView.xaml.cs
    - tests/Todo2026.Tests/SettingsTagListTests.cs
    - tests/Todo2026.Tests/TagEditorDialogViewModelTests.cs
    - tests/Todo2026.Tests/SettingsTagViewTests.cs
  modified:
    - src/Todo2026.App/ViewModels/SettingsPageViewModel.cs
    - src/Todo2026.App/Views/SettingsPageView.xaml
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - src/Todo2026.App/ViewModels/DashboardViewModel.cs
    - src/Todo2026.App/CompositionRoot.cs
    - tests/Todo2026.Tests/DashboardViewModelTests.cs

key-decisions:
  - "TAG badges on SETTINGS keep the circular buttons' own TextPrimary icon on the raised disc, not the badge text color, so the icon stays legible on deep badges"
  - "At most one custom swatch: the non-palette current color of an edited TAG, replaced by the last valid typed #RRGGBB"
  - "Dialog message priority: name rule, then color format, then collision (Create: recolor hint, Edit: refusal)"

patterns-established:
  - "Page commands that open a dialog are disabled behind any open dialog and re-evaluated on DialogHost.IsOpen"
  - "A store failure on a TAG write gives one notice ending with 'Your data is unchanged.' and the list is re-read as stored"

requirements-completed: [SETT-01, SETT-05, SETT-06, SETT-07, UI-05]

coverage:
  - id: D1
    description: "The SETTINGS PAGE lists every TAG as a colored badge in alphabetical order ignoring case, or 'No TAGs yet.'; the section is hidden while the store is unavailable"
    requirement: SETT-01
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/SettingsTagListTests.cs#Tags_AreAlphabeticalIgnoringCase_EachWithIdNameAndColor"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/SettingsTagListTests.cs#View_ShowsOneColoredBadgePerTag_InOrder"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/SettingsTagListTests.cs#View_WithNoTag_ShowsTheEmptyState"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/SettingsTagListTests.cs#View_WhileTheDataPathIsUnavailable_HidesTheTagSection"
        status: pass
    human_judgment: false
  - id: D2
    description: "New TAG (button and Ctrl+N) opens the TAG dialog with an unused palette color; create, recolor-by-existing-name, cancel and store failure behave as specified"
    requirement: SETT-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/TagEditorDialogViewModelTests.cs"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/SettingsTagListTests.cs#NewTag_Confirmed_AddsTheBadgeInItsPlace_AndTheNextUndoIsNamed"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/SettingsTagViewTests.cs#CtrlN_OnTheSettingsPage_OpensTheTagDialog_AndOnTheBacklogTheCaptureDialog"
        status: pass
    human_judgment: false
  - id: D3
    description: "Edit TAG renames and recolors, updating every OPEN or SCHEDULED ITEM; collision, blank, spaces and no change disable the confirmation"
    requirement: SETT-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/SettingsTagListTests.cs#EditTag_RenamedAndRecolored_UpdatesTheBadgeAndEveryActiveCarrier"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/SettingsTagListTests.cs#EditTag_TheNameOfAnotherTag_CannotBeConfirmed"
        status: pass
    human_judgment: false
  - id: D4
    description: "Delete TAG at once when no active ITEM carries it, else the shared confirmation naming the ITEM count; Cancel changes nothing"
    requirement: SETT-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/SettingsTagListTests.cs#DeleteTag_CarriedByActiveItems_AsksFirst_NamingHowManyItems"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/SettingsTagViewTests.cs#TheCrossOnACarriedTag_AsksFirst_AndCancelChangesNothing"
        status: pass
    human_judgment: false
  - id: D5
    description: "Each TAG change is undoable on the SETTINGS PAGE; Undo of a created TAG and Redo of a deletion ask first; the list refreshes after every Undo and Redo"
    requirement: SETT-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/SettingsTagListTests.cs#Undo_OfACreatedTag_AsksFirst_CancelKeepsIt_ConfirmRemovesItsBadge"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/SettingsTagListTests.cs#Redo_OfADeletedTag_AsksFirst_AndTheListFollowsEveryUndoAndRedo"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/SettingsTagViewTests.cs#TheCrossOnABadge_DeletesAnUncarriedTagAtOnce_AndTheHeaderUndoBringsItBack"
        status: pass
    human_judgment: false
  - id: D6
    description: "How the TAG section, the TAG dialog, the swatches and the badge buttons look"
    requirement: UI-05
    verification: []
    human_judgment: true
    rationale: "Visual judgement (badge text contrast, swatch ring, spacing); the human-check list below and smoke scenario SettingsTags (04-10) cover it"

actuals:
  tokens: 36000
  tasks: 3
  commits: 5
plan_head_before: 78802d97cacaac20ab007c378a150f786d4b66cd
plan_head_after: 3ad18061ecce5564b2c5825e3c6c6e1d72c4ba26

duration: 75 min
completed: 2026-11-20
status: complete
---

# Phase 4 Plan 05: SETTINGS TAG list, TAG dialog, delete and undo Summary

**The SETTINGS PAGE shows the global TAG set as colored alphabetical badges with New TAG (button and Ctrl+N), a create/edit TAG dialog with palette swatches and a #RRGGBB field, pencil and cross buttons on each badge, and a delete that asks only when active ITEMs carry the TAG; every change is undoable on the page with the list refreshed after each Undo and Redo.**

## Performance

- **Duration:** about 75 min
- **Completed:** 2026-11-20
- **Tasks:** 3 (1 tracer, 2 TDD)
- **Files modified:** 14 (7 created, 7 modified)

## Accomplishments

- Tracer: `SettingsPageViewModel` is now a disposable page (`Tags`, `HasTagList`, `IsTagListEmpty`, refresh on `History.Applied`); the view lists one `Style.TagBadge` per TAG (`Settings.TagName` with the TAG name as automation name and its color as `ItemStatus`) or the empty state; the page content scrolls. The composition creates the page with `ActivatorUtilities` (TagService optional, absent while the store is unavailable).
- `TagEditorDialogViewModel` / `TagEditorDialogView`: heading New TAG or Edit TAG, name field, 16 round palette swatches (one Tab stop, arrow keys inside), `#RRGGBB` field, one message line (spaces, color format, "A TAG with this name already exists.", in Create "A TAG named 'Work' exists: its color will change."), Cancel and Create/Save; Esc cancels, Enter in either field confirms when enabled. Typing a palette hex checks its swatch, another valid hex adds one custom swatch.
- Page commands: `NewTagCommand` (random unused palette color preselected, `CreateOrRecolor`), `EditTagCommand` (`Edit`, prefilled), `DeleteTagCommand` (`CountActiveCarriers`; at once at 0, else the shared confirmation "Delete TAG?" naming "n ITEM(s) on the BACKLOG"); every service call runs after the dialog completed; every failure gives one notice ending "Your data is unchanged."; the commands are disabled behind an open dialog.
- Ctrl+N router in `DashboardViewModel`: the one window command of `Backlog.CreateItem` runs `NewItemCommand` on the BACKLOG, `NewTagCommand` on the SETTINGS PAGE, nothing elsewhere or behind a dialog or while the store is unavailable.
- Undo/Redo of TAG steps on SETTINGS proven end to end with no new Undo/Redo code: the confirmations ("TAG will be removed" for Undo of Create and Redo of Delete, the origin-page sentence) come from `SessionHistoryCommands`; the list follows through `History.Applied`.

## Task Commits

1. **Task 1 (tracer): TAG list** - `b9165f6` (feat; tests and implementation in one commit, the RED was a failing build, as in 04-03)
2. **Task 2: New TAG / Edit TAG / dialog / router** - RED `cab972d` (test), GREEN `23de244` (feat)
3. **Task 3: Delete TAG and Undo/Redo on SETTINGS** - RED `eb762c8` (test), GREEN `3ad1806` (feat)

**Plan metadata:** the `docs(04-05)` commit that adds this file. STATE.md and ROADMAP.md are left to the orchestrator (parallel worktree mode).

## RED / GREEN runs

Executed with `dotnet test` (MSTest). Its console output is not one of the report formats `gsd_run check tdd-red-evidence` accepts and no logger package may be added, so the machine check was not run; the semantic assessment is the evidence. RED commits carry compile-only stubs (wrong but compiling values, never `NotImplementedException`), so each failure is an assertion on the planned behavior.

| Task | RED run | Semantic assessment | GREEN run |
|------|---------|---------------------|-----------|
| 1 | test project did not compile: `SettingsPageViewModel` had no `Tags`, `Dispose`, 5-argument constructor (CS1061/CS1729/CS1674) | Target members missing, planned reason; no commit | SettingsTagListTests, DashboardViewModelTests, CompositionRootTests, TabStopTests, DesignTokenTests: 62 passed, 0 failed |
| 2 | TagEditorDialogViewModelTests, SettingsTagListTests, SettingsTagViewTests, DashboardViewModelTests: 33 failed, 37 passed. Failures: empty `Heading`/`Message`, `NullReferenceException` on the missing TAG dialog, `No Button with automation id 'Settings.NewTag'`, router test `the TAG dialog is available` | Target tests executed and failed on the planned assertions; the 37 passes are existing behavior and checks the stub satisfies (for example Cancel) | same classes plus DialogOverlayTests, DesignTokenTests: 99 passed, 0 failed |
| 3 | SettingsTagListTests, SettingsTagViewTests: 8 failed (all Delete cases: no dialog, no removal, no notice), 29 passed | The Undo/Redo and origin-page cases pass at once by design: the plan adds no Undo/Redo code, the cases prove it end to end | SettingsTagListTests, SettingsTagViewTests, SessionHistoryCommandsTests, UndoRedoFlowTests: 77 passed, 0 failed |

Full suite after Task 3 (Release configuration, see Issues Encountered): 862 passed, 2 skipped (the baseline skips), 0 failed; build 0 warnings, 0 errors. Debug build of `Todo2026.App`: 0 warnings, 0 errors.

## Files Created/Modified

- `src/Todo2026.App/ViewModels/SettingsPageViewModel.cs` - TAG list, New/Edit/Delete commands, refresh, IDisposable
- `src/Todo2026.App/ViewModels/SettingsTagItem.cs` - the listed TAG (Id, Name, Color)
- `src/Todo2026.App/ViewModels/Dialogs/TagEditorDialogViewModel.cs` - dialog rules, swatches, result record, mode enum
- `src/Todo2026.App/Views/Dialogs/TagEditorDialogView.xaml(.cs)` - the dialog view, Esc/Enter bindings, initial focus
- `src/Todo2026.App/Views/SettingsPageView.xaml` - header row, empty state, badge template with pencil and cross, scrolling
- `src/Todo2026.App/Views/DialogOverlay.xaml` - template for the TAG dialog
- `src/Todo2026.App/Resources/Styles/Buttons.xaml` - `Style.Swatch`
- `src/Todo2026.App/ViewModels/DashboardViewModel.cs` - Ctrl+N router
- `src/Todo2026.App/CompositionRoot.cs` - page factory with ActivatorUtilities
- `tests/Todo2026.Tests/{SettingsTagListTests,TagEditorDialogViewModelTests,SettingsTagViewTests}.cs`, `DashboardViewModelTests.cs`

## Decisions Made

- Swatch selection through a two-way `IsChecked` on the swatch view model (setter chooses, `Apply` only reflects): a click, Space and UI Automation `Select` all reach the dialog without a command bound to a RadioButton.
- One custom swatch at most; a palette color typed or chosen leaves the custom swatch in place, unchecked.
- A failed TAG-list read in the page constructor shows the standard refresh notice instead of throwing, so the Data Path part of the page always opens.

## Deviations from Plan

**1. [Rule 1 - Legibility] Badge buttons keep their own icon color**
- **Found during:** Task 2/3 (badge template)
- **Issue:** The plan says the pencil and "x" take the badge's text color through the inherited foreground. `Style.IconButton.CircularSmall` draws a raised white disc and sets its own `TextPrimary` foreground; a white icon (deep badge text) on that white disc would be invisible.
- **Fix:** Left the existing style as is: dark icon on the raised disc, readable on every badge color.
- **Files modified:** none beyond the plan (SettingsPageView.xaml uses the style as it is)
- **Verification:** structure tests; the look is part of the human check.

**2. [Rule 2 - Robustness] Constructor read failure does not throw**
- **Found during:** Task 1
- **Issue:** Following `BacklogPageViewModel` literally, a failing first TAG read would make the DASHBOARD factory throw and the SETTINGS PAGE (the page that shows the Data Path) would not open.
- **Fix:** the constructor uses `TryRefresh`, which shows the standard "The list could not be refreshed" notice; the history subscription still happens after the read.
- **Commit:** b9165f6

**3. [Rule 3 - Blocker] Local name shortener in the delete message**
- **Issue:** `StepNames` (Core) is internal, the delete confirmation needs the same 40-character rule for long TAG names.
- **Fix:** a private 3-line `Shorten` in `SettingsPageViewModel` with the same rule (P2-07).
- **Commit:** 3ad1806

**4. [Rule 3 - Test hygiene] RED commits carry stubs; tracer has one commit**
- Tasks 2 and 3 are `tdd="true"`: their RED commits include compile-only stubs; Task 1 (tracer) landed tests and implementation in one commit because its RED was a failing build.

**Total deviations:** 4 (1 legibility, 1 robustness, 2 workflow-level). **Impact:** no behavior change against the plan's must_haves.

## Issues Encountered

- **Debug `scripts/verify.ps1` could not run to completion in this session.** My first RED run of Task 2 hung: `TagEditorDialogViewModelTests.Edit_ConfirmCompletesWithTheNewNameAndColor` read `Task.Result` of a dialog that the compile-only stub never completed (a bug in my test, fixed: it now asserts `IsCompletedSuccessfully` first). The orphaned `testhost.exe` (PID 38508, started from this worktree) kept `tests\Todo2026.Tests\bin\Debug\...` locked and the permission system denied killing it, so `verify.ps1` ended with `VERIFY FAILED: build` (MSB3027, file locked by testhost 38508). Everything else ran in the Release configuration, which has the same warnings-as-errors and analyzers: build 0 warnings, 0 errors; full suite 862 passed, 2 skipped, 0 failed. **The orchestrator should run `scripts/verify.ps1` once after the merge (and may need to end the stray testhost process 38508 if it is still alive).** No test failure and no flake was seen.
- The one `<human-check>` of Task 3 was not performed (visual); the list below is for the USER.

## Human-check list (Task 3, for the USER)

Debug build, SETTINGS PAGE: the TAG list sits under the Data Path with a "TAGs" subtitle and a "New TAG" accent button on the right; badges wrap; pastel badges have dark text and deep ones white text; the pencil and "x" are small round buttons on each badge; the TAG dialog is the 480-DIP panel with the name field, round swatches (the checked one ringed in the accent), the #RRGGBB field and Cancel / Create; Delete of a carried TAG asks "Delete TAG?"; Ctrl+Z after a delete brings the badge back; Ctrl+N on the SETTINGS PAGE opens "New TAG", on the BACKLOG "New item".

## Decisions needing spec write-back

Never applied by this plan (`.specs/` untouched); for the USER's confirmation (CLAUDE.md: spec changes only after confirmation, a `frozen` document is never changed). Carried over from the plan, with the facts as built:

1. **P4-09 (TAG dialog and delete confirmation texts), `ui-ux-specs.md` 1.20 -> 1.21, section 1.11 Dialogs, new sentences:** "The TAG dialog has the heading "New TAG" or "Edit TAG", a name field with the prompt "TAG name", a row of round color swatches (the TAG palette) and a "#RRGGBB" field, and the buttons Cancel and Create (Save when editing); Esc cancels and Enter in a field confirms; while the confirmation is not available a hint under the fields says why ("Spaces are not allowed.", "A TAG with this name already exists.", "Enter a color as #RRGGBB."); in "New TAG", a name that exists shows "A TAG named '<name>' exists: its color will change." Delete TAG asks with the confirmation dialog: heading "Delete TAG?", text "The TAG '<name>' will be removed from <n> ITEM(s) on the BACKLOG. Undo can bring it back until your next change.", buttons Cancel and Delete."
2. **D-OPEN-2 (color selection control):** `system-use-cases.md` 1.55 -> 1.56, *Create new TAG* step 2 and *Edit TAG* step 2: "selects a TAG color from the palette or enters it as #RRGGBB".
3. **SETTINGS layout:** `ui-ux-specs.md` section 1.11 (or 2.6 Rules): "The TAG list follows the Data Path: a 'TAGs' subtitle with the "New TAG" button on the right, then the badges wrapped in rows; with no TAG it shows "No TAGs yet." and "TAGs you create here or on an ITEM appear here.""
4. **SC-13 / Phase 3 C2:** the pencil and "x" on SETTINGS badges are 28-DIP circular buttons, the exception already accepted for the ITEM PAGE top bar; record them in the same section 1.11 exception sentence. Add that they keep the standard icon color on their raised disc (deviation 1), not the badge text color.
5. **Ctrl+N (already P4-01 of plan 04-04):** the note that `Settings.CreateNewTag` and `Backlog.CreateItem` share `Ctrl+N` on different pages is now implemented as a router; no further text needed beyond P4-01.

No conflict between normative documents was found while implementing this plan.

## Known Stubs

None. The compile-only RED stubs were all replaced in the GREEN commits.

## Threat Flags

None. T-4-14 (service calls only after the dialog completed; commands disabled behind an open dialog; Delete of a carried TAG needs the explicit confirmation) and T-4-16 (TagRules in the dialog for display, again in TagService before any write) are mitigated and covered by tests; T-4-15 accepted as planned; no package added (T-4-SC).

## TDD Gate Compliance

Task 2 and Task 3 each have a `test(04-05)` commit followed by a `feat(04-05)` commit; Task 1 (tracer) is one `feat(04-05)` commit as agreed in the deviation above. No REFACTOR commit was needed.

## Next Phase Readiness

- Plan 04-10 can drive the SETTINGS TAG section by automation ids: `Settings.NewTag`, `Settings.Tags`, `Settings.TagName` (name in `AutomationProperties.Name`, color in `ItemStatus`), `Settings.EditTag`, `Settings.DeleteTag`, `Settings.TagsEmpty`, `TagDialog.Name`, `TagDialog.Swatch`, `TagDialog.Hex`, `TagDialog.Message`, `TagDialog.Cancel`, `TagDialog.Confirm`, and the confirmation ids `ConfirmDialog.*`.
- `Style.Swatch` and `TagEditorDialogViewModel` are reusable by the ITEM PAGE tag bar if it ever needs a color choice.

## Self-Check: PASSED

- All created files exist: `SettingsTagItem.cs`, `TagEditorDialogViewModel.cs`, `TagEditorDialogView.xaml(.cs)`, the three new test files.
- Commits `b9165f6`, `cab972d`, `23de244`, `eb762c8`, `3ad1806` are ancestors of HEAD.
- Acceptance greps: `Settings.TagName|Settings.TagsEmpty` 2, `ActivatorUtilities.CreateInstance<SettingsPageViewModel>` 1, `IDisposable` 1, `TagEditorDialogViewModel` in DialogOverlay.xaml 1, `Style.Swatch` in Buttons.xaml 1, `NewTagCommand` in DashboardViewModel.cs 2, `Settings.NewTag|Settings.EditTag` 2, `Delete TAG?` 1, `CountActiveCarriers` 1.
- Debug `scripts/verify.ps1`: FAILED at build because of the orphaned testhost lock (see Issues Encountered); Release build and full Release suite passed. STATE.md and ROADMAP.md untouched (orchestrator-owned).

---
*Phase: 04-rich-contents-tags-filter*
*Completed: 2026-11-20*
