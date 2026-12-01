---
phase: 06-archive-settings-completion
plan: 09
subsystem: ui
tags: [wpf, keyboard, focus, tab-order, accessibility, action-registry]

# Dependency graph
requires:
  - phase: 06-archive-settings-completion (06-05, 06-06)
    provides: ArchiveCardView with OpenCommand (double-click) and the Reopen button; the ARCHIVE page list
provides:
  - Focusable ArchiveCardView and BacklogCardView roots (Tab stops before their own buttons) with Enter activation
  - Style.FocusVisual.Card (keyboard-only accent ring on the card bounds, existing tokens only)
  - Registry trigger texts of Backlog.OpenEditItem and Archive.OpenItem name "also Enter on the focused card"
  - TabStopTests.IsInteractiveControl admits the two card types (C-2 option a)
affects: [06-15, 06-17, 06-20, 06-21, 06-22, 06-23, 06-25, 06-26, UI-07 keyboard reachability, spec write-back batch]

# Actuals (#2632)
actuals:
  tokens: 6400
  tasks: 2
  commits: 4
plan_head_before: a0a63aa1ee9393e4ac8dc28eceaeb61695069109
plan_head_after: 21c6e8bce886deec55485600f8525d0ad1e52506

# Tech tracking
tech-stack:
  added: []
  patterns:
    - "Card activation key: a UserControl card overrides OnKeyDown and runs its OpenCommand on Enter only when e.OriginalSource is the card itself and no modifier is held; a child control keeps its own Enter"
    - "A focusable card uses FocusVisualStyle=Style.FocusVisual.Card (adorner ring, keyboard-only, no layout change), never a template focus trigger"

key-files:
  created: []
  modified:
    - src/Todo2026.App/Views/ArchiveCardView.xaml
    - src/Todo2026.App/Views/ArchiveCardView.xaml.cs
    - src/Todo2026.App/Views/BacklogCardView.xaml
    - src/Todo2026.App/Views/BacklogCardView.xaml.cs
    - src/Todo2026.App/Resources/Styles/Card.xaml
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - tests/Todo2026.Tests/KeyboardFlowTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs

key-decisions:
  - "Card focus ring is a new Style.FocusVisual.Card in Card.xaml (same tokens as Style.FocusVisual.NavItem: Radius.Card, Border.Focus, Brush.Accent), not a reuse of the NavItem key, so the card owns its focus visual"
  - "Enter opens the card only with no modifier held (Ctrl/Shift/Alt+Enter do nothing on a card)"
  - "Enter handled in an OnKeyDown override (class handler) rather than an XAML KeyDown handler; behaviour is the same"

patterns-established:
  - "Admitted-card Tab stop (C-2): only a card that is the keyboard path to its open action may be a non-control Tab stop; TabStopTests.IsAdmittedCard lists them"

requirements-completed: []  # UI-07 is shared with 06-15..06-26, which have no SUMMARY yet (shared-ID gate #2388); not marked here

coverage:
  - id: D1
    description: "ARCHIVE: Tab reaches a card (first card in list order first), Enter opens that ITEM for viewing"
    requirement: UI-07
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/KeyboardFlowTests.cs#Archive_TabToACard_ThenEnter_OpensThatItemForViewing"
        status: pass
    human_judgment: false
  - id: D2
    description: "ARCHIVE adjacency edge: Enter on the focused Reopen button asks to reopen and does not open the ITEM"
    requirement: UI-07
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/KeyboardFlowTests.cs#Archive_EnterOnTheReopenButton_AsksToReopen_AndDoesNotOpenTheItem"
        status: pass
    human_judgment: false
  - id: D3
    description: "ARCHIVE Tab cycle: card then its Reopen button, next card, in list order; only interactive controls or admitted cards; no card stop on an empty page"
    requirement: UI-07
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnTheArchiveWithCards_VisitsEachCardThenItsReopenButton_InListOrder"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnTheArchiveAndSettingsPages_VisitsOnlyInteractiveControls"
        status: pass
    human_judgment: false
  - id: D4
    description: "BACKLOG: Tab reaches a card, Enter opens it for editing; Enter on the Status button toggles the Status only"
    requirement: UI-07
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/KeyboardFlowTests.cs#Backlog_TabToACard_ThenEnter_OpensThatItemForEditing"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/KeyboardFlowTests.cs#Backlog_EnterOnTheStatusButton_TogglesTheStatusOnly"
        status: pass
    human_judgment: false
  - id: D5
    description: "BACKLOG Tab cycle: header and filter controls, then per card in list order the card, its Status button, its Archive/Delete button; the grip never a stop"
    requirement: UI-07
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnTheBacklogWithCards_VisitsOnlyInteractiveControls"
        status: pass
    human_judgment: false
  - id: D6
    description: "Registry: Backlog.OpenEditItem and Archive.OpenItem keep no shortcut and name 'also Enter on the focused card'; conformance stays green"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/KeyboardFlowTests.cs#OpenActions_NameEnterOnTheFocusedCard_AndKeepNoShortcut"
        status: pass
      - kind: unit
        ref: "filter ActionRegistryConformance|Phase6ActionRows"
        status: pass
    human_judgment: false
  - id: D7
    description: "The card focus ring is visible on keyboard focus, sits on the card bounds and nothing jumps (end-of-phase human-check)"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#EveryTabStop_StillShowsAnIndicator, #NoFocusableElement_KeepsTheDefaultFocusVisual"
        status: pass
    human_judgment: true
    rationale: "The plan's <human-check>: visual quality of the ring and absence of jump on a real keyboard session can only be judged by eye"

# Metrics
duration: 19min
completed: 2026-12-01
status: complete
---

# Phase 6 Plan 09: Keyboard path to open a card Summary

**ARCHIVE and BACKLOG cards are now Tab stops with a keyboard-only accent ring on their own bounds. Enter on a focused card opens its ITEM: read-only from the ARCHIVE, editable from the BACKLOG. Enter on a button inside a card still runs only that button.**

## Performance

- **Duration:** about 19 min
- **Started:** 2026-12-01T17:00:20Z
- **Completed:** 2026-12-01T17:19:01Z
- **Tasks:** 2 (Task 1 was a tracer)
- **Files modified:** 8

## Accomplishments

- Both card roots are now `Focusable`, `IsTabStop` and `KeyboardNavigation.TabNavigation="Local"`. Each card comes before its own buttons in the Tab order, and cards follow list order.
- A new `Style.FocusVisual.Card` draws the focus ring. It uses only the existing tokens (`Radius.Card`, `Border.Focus`, `Brush.Accent`), shows only for keyboard focus as a WPF focus visual, and changes no layout (§1.10).
- Enter is the card's activation key. It runs `OpenCommand` only when the card itself is the event's original source, no modifier is held and the command can execute. Enter on Reopen, Status or Archive/Delete stays that button's action.
- The `ActionRegistry` trigger texts of `Backlog.OpenEditItem` and `Archive.OpenItem` now end with "; also Enter on the focused card". Both shortcut lists stay empty, so the conformance tests stay green.
- `TabStopTests.IsInteractiveControl` now admits `ArchiveCardView` and `BacklogCardView` through `IsAdmittedCard`, per C-2 option a. Pages, lists, hosts and the grip are still refused.

## Task Commits

1. **Task 1 (tracer): Tab to an archive card, Enter opens it for viewing**
   - RED `229a099` (test): new KeyboardFlow and TabStop rows; admits ArchiveCardView
   - GREEN `f372380` (feat): focusable archive card, `Style.FocusVisual.Card`, Enter handling
2. **Task 2: the same keyboard path on the BACKLOG card, and the registry trigger texts**
   - RED `cf21e21` (test): BACKLOG rows, registry-text row, BACKLOG cycle order, admits BacklogCardView
   - GREEN `21c6e8b` (feat): focusable BACKLOG card with Enter handling; trigger texts

No REFACTOR commit was needed.

## TDD evidence

- **Task 1 RED:** `Archive_TabToACard_ThenEnter_OpensThatItemForViewing` failed on its planned assertion, "Tab never reached a ArchiveCardView" (the cycle went Nav, then Reopen, then Reopen). `TabCycle_OnTheArchiveWithCards_...` failed with "each card is a Tab stop once", expected 2 and got 0. 2 failed, 43 passed. The Reopen-adjacency row passed already, as expected: it guards an existing behaviour. Semantic assessment: both target tests ran and failed for the intended reason, with no build, load or fixture fault.
- **Task 2 RED:** `Backlog_TabToACard_...` failed with "Tab never reached a BacklogCardView" (the Tab cycle reached only the cards' buttons). `TabCycle_OnTheBacklogWithCards_...` failed with expected 3 and got 0. `OpenActions_NameEnterOnTheFocusedCard_...` failed because the trigger text lacked the substring. Semantic assessment: valid RED. The same run had two `BacklogCardViewTests` double-click failures. They passed 16/16 alone and are the environment flake described below.
- The RED-evidence classifier (`check tdd-red-evidence`) has no MSTest/VSTest console adapter, so the RED assessment above is semantic and taken from the real runner output. This is a `type: execute` plan with task-level `tdd="true"`. The RED-then-GREEN commit order holds for both tasks.

## Files Created/Modified

- `src/Todo2026.App/Views/ArchiveCardView.xaml`: makes the root a Tab stop with the card focus visual.
- `src/Todo2026.App/Views/ArchiveCardView.xaml.cs`: `OnKeyDown` runs `OpenCommand` on Enter (viewing).
- `src/Todo2026.App/Views/BacklogCardView.xaml`: makes the root a Tab stop with the card focus visual.
- `src/Todo2026.App/Views/BacklogCardView.xaml.cs`: `OnKeyDown` runs `OpenCommand` on Enter (editing). Drag, grip and hover behaviour are untouched.
- `src/Todo2026.App/Resources/Styles/Card.xaml`: adds `Style.FocusVisual.Card`. This file is outside `files_modified` (see Deviations).
- `src/Todo2026.Core/Actions/ActionRegistry.cs`: the two trigger texts.
- `tests/Todo2026.Tests/KeyboardFlowTests.cs`: 5 new rows plus the helpers `ShowArchiveWith`, `TabUntil<T>` and `CreateCards`.
- `tests/Todo2026.Tests/TabStopTests.cs`: a new ARCHIVE-with-cards cycle row, the BACKLOG order assertions, an empty-page assertion, and `IsAdmittedCard`.

## Decisions Made

- **Card focus visual key.** I added `Style.FocusVisual.Card` to Card.xaml instead of reusing `Style.FocusVisual.NavItem`. The visual is identical, but the card should own its focus style next to `Style.Card`. The `TabStopTests` audit recognizes any `Style.FocusVisual.*` key as a project style.
- **No modifier.** Enter opens a card only when no modifier is held. This keeps Ctrl/Shift/Alt+Enter free and avoids accidental opens.
- **Handler form.** I used an `OnKeyDown` override (a class handler) instead of an XAML `KeyDown="..."` attribute. Both run at the same routing point. The override keeps the guard logic in one place.
- **Dialog safety (T-06-21).** The card checks `OpenCommand.CanExecute`, and the dialog overlay already cycles Tab focus inside itself (`KeyboardNavigation.TabNavigation="Cycle"`). A card behind an open dialog therefore cannot have keyboard focus to receive Enter.

## Decisions needing spec write-back

The `ui-ux-specs.md` front matter is `status: consolidated`, `version: 1.23`. Batch these for the USER at plan 06-26.

1. **ui-ux-specs §1.10, Tab-stop rule (C-2, USER-resolved 2026-11-27, option a).** Line 113:
   ```diff
   - ... It is the only focus mark: the Windows default dotted focus rectangle is never shown. Only interactive controls (buttons, menu entries, inputs) are Tab stops; pages, cards, lists and hosts never are.
   + ... It is the only focus mark: the Windows default dotted focus rectangle is never shown. Only interactive controls (buttons, menu entries, inputs) are Tab stops; pages, lists and hosts never are. A card is a Tab stop when it is the keyboard path to its open action (the BACKLOG and ARCHIVE cards): it comes before its own buttons, shows the same ring on the card's own bounds, and `Enter` on the focused card opens its ITEM; `Enter` on a button inside the card is that button's action only.
   ```
2. **ui-ux-specs §2.3, `Backlog.OpenEditItem` trigger (D-08).** Line 201:
   ```diff
   - | `<Action:Backlog.OpenEditItem>` | Double-click on the card body. Clicks on the card's own controls (Status, Archive/Delete, TAG badges) do not open the ITEM PAGE. A TAG badge on a card has no action: clicking it does nothing. | | Edit |
   + | `<Action:Backlog.OpenEditItem>` | Double-click on the card body; also `Enter` on the focused card. Clicks on the card's own controls (Status, Archive/Delete, TAG badges) do not open the ITEM PAGE. A TAG badge on a card has no action: clicking it does nothing. | | Edit |
   ```
3. **ui-ux-specs §2.5, `Archive.OpenItem` trigger (D-08).** Line 272:
   ```diff
   - | `<Action:Archive.OpenItem>` | Double-click on the card body. Clicks on the card's own controls (Reopen) do not open the ITEM PAGE. | | View |
   + | `<Action:Archive.OpenItem>` | Double-click on the card body; also `Enter` on the focused card. Clicks on the card's own controls (Reopen) do not open the ITEM PAGE. | | View |
   ```
   The Shortcut column stays empty in both rows: Enter is the card's activation key, like Enter on a button, and not a registry shortcut.
4. **Possible addition to ui-ux-specs §1.10 (executor decision, needs USER confirmation).** "`Enter` with a modifier (Ctrl, Shift, Alt) on a focused card does nothing."

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Added `Style.FocusVisual.Card` to Card.xaml, which is outside files_modified**
- **Found during:** Task 1
- **Issue:** The plan asks for "the existing focus style" on the card. The only existing focus visual style is `Style.FocusVisual.NavItem`, a menu-entry key. The `TabStopTests` audit accepts only app-level resources keyed `Style.FocusVisual.*`, so an inline style on the card would fail `NoFocusableElement_KeepsTheDefaultFocusVisual`.
- **Fix:** I added one 15-line style to `Resources/Styles/Card.xaml`. It is a template copy of the NavItem ring and uses the same tokens. The 06-08 and 06-10 executors do not touch Card.xaml.
- **Files modified:** src/Todo2026.App/Resources/Styles/Card.xaml
- **Verification:** The FocusVisual, DesignToken and XAML-scan suites passed (142 passed, 1 pre-existing ignore). `EveryTabStop_StillShowsAnIndicator` and `NoFocusableElement_KeepsTheDefaultFocusVisual` pass alone.
- **Committed in:** f372380

**2. [Test placement] The registry trigger-text row lives in KeyboardFlowTests**
- **Found during:** Task 2
- **Issue:** The plan's step 4 asks for "Tests for the behavior rows", but `Phase6ActionRowsTests.cs` is not in files_modified.
- **Fix:** I added `OpenActions_NameEnterOnTheFocusedCard_AndKeepNoShortcut` to KeyboardFlowTests, which is in files_modified. `ActionRegistryConformanceTests` and `Phase6ActionRowsTests` are unchanged and green.
- **Committed in:** cf21e21

---

**Total deviations:** 2 (1 Rule 3 blocking, 1 test placement).
**Impact on plan:** Minimal. One small style was added to a file outside the plan's list. There is no behavioural scope creep.

## Issues Encountered

- **Full gate is not clean, due to the known focus/foreground flake class.** `scripts/verify.ps1` builds with 0 errors and 0 warnings, and its test step is the only one that fails. Over four full runs the failing tests changed every time: 6, then 4, then 1, then 16 failures. The best run was 2018 passed and 1 failed (`EnterInTheNameField_Confirms_AndTheBadgeAppears`), with 2 ignored. The failing tests were spread across unrelated suites: CtrlN/Esc dialogs, TAG editor, Deadline selector, focus restore and Links. Every failing test I reran alone passed.
- **Proof that it is environmental:** I temporarily reverted the uncommitted Task 2 source changes with `git checkout -- <file>` and later restored them from a saved patch. Without those changes, `EveryTabStop_StillShowsAnIndicator` and `NoFocusableElement_KeepsTheDefaultFocusVisual` still failed intermittently (2 of 6 runs) in card-free steps: the capture dialog Enter and the unsaved dialog. The parallel 06-08 and 06-10 executors were very likely running WPF suites on the same desktop at the time.
- **What this plan's tests showed:** the new and changed rows passed 4 of 4 times alone. The Task 1 filter passed 45/45 and the Task 2 filter passed 79/79.
- **Action for the orchestrator:** rerun `scripts/verify.ps1` after the wave merge, on an idle desktop, and expect `VERIFY PASSED`. The `.planning/WINDOWS.md` ledger does not exist, so nothing was appended to it.

## User Setup Required

None.

## Next Phase Readiness

- Both card lists can be worked through with the keyboard alone. The keyboard part of ROADMAP Phase 6 success criterion 5 is met for opening an ITEM.
- The end-of-phase human check from the plan is still open. Using only the keyboard: Tab to a BACKLOG card and press Enter (an editable page opens). Then press Ctrl+2, Tab to an archive card and press Enter (a read-only page opens). The focus ring should be visible and nothing should jump.
- The three or four spec write-back items above are for plan 06-26.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-12-01*

## Self-Check: PASSED

- Files: ArchiveCardView.xaml.cs, BacklogCardView.xaml.cs, Card.xaml and 06-09-SUMMARY.md exist.
- Commits: 229a099, f372380, cf21e21 and 21c6e8b are on HEAD, ahead of base a0a63aa.
- Acceptance greps: ArchiveCardView appears 2 times in TabStopTests (needs at least 1). Key.Enter appears 1 time in ArchiveCardView.xaml.cs (needs at least 1). BacklogCardView appears 2 times in TabStopTests (needs at least 1). "Enter on the focused card" appears 2 times in ActionRegistry.cs (needs exactly 2).
- Filtered verifies: Task 1 passed 45/45 and Task 2 passed 79/79. verify.ps1 did not pass cleanly because of environment focus flakes (see Issues Encountered).
