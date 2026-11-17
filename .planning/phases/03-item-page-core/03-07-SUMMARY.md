---
phase: 03-item-page-core
plan: 07
subsystem: ui
tags: [wpf, popup, calendar, priority, deadline, page-history, tab-stops, tdd]

requires:
  - phase: 03-item-page-core
    provides: DateSelectorView, PopupKeyboard, DateText, Style.Popup.Panel and the popup spike outcome (03-02); ItemDraft, Draft/baseline/Save (03-03); close flow (03-05); page history, FlushTextEdit and PushStep (03-06)
provides:
  - ItemPageViewModel.Properties.cs with Edit(stepName, change) and the Priority and Deadline edits (SetDeadline, ClearDeadline, SetPriority, HasDeadline, DeadlineText, DeadlineSelection, TodayDisplayDate, PriorityText, PriorityOptions)
  - PriorityOption (Value, Label, IsSelected, AutomationId, Status)
  - ITEM PAGE top bar: Close, Priority (flag icon plus value, four-choice popup), Deadline (calendar icon plus date, DateSelectorView popup) and the small circular "x"
  - PopupAnchorToggle (a click on the anchor opens and closes its popup and ignores the click that has just closed it)
  - Style.IconButton.CircularSmall, Size.IconButtonSmall, Style.Button.Option, Margin.PopupShadow, Icon.Flag
  - TabStopTests audit of three new states (13 in all) that also walks open popups
affects: [03-08 Reminder control (same Edit path and the same top-bar left panel), 03-09 smoke and end-of-phase look]

requirements-completed: [ITEM-07, ITEM-08, ITEM-22]

actuals:
  tokens: 12500
  tasks: 3
  commits: 6
plan_head_before: 9cd91effde363237660a356c408a995aca09582f
plan_head_after: 5eb5ed81bcedf32bbb7f92e9b3f7398d344a88d5

tech-stack:
  added: []
  patterns:
    - "One Edit(stepName, change) for every property edit: flush the pending text, compute on the draft, an equal draft is a no-op, re-base an open text visit, assign, push ONE step"
    - "A page command wrapped in a ClosingCommand so the popup it was chosen in closes after it ran (also when the value is unchanged)"
    - "PopupAnchorToggle: the closing press on the anchor is remembered and the click that completes it is ignored"

key-files:
  created:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs
    - src/Todo2026.App/Views/PopupAnchorToggle.cs
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/Views/ItemPageView.xaml
    - src/Todo2026.App/Views/ItemPageView.xaml.cs
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - src/Todo2026.App/Resources/Tokens/Tokens.xaml
    - src/Todo2026.App/Resources/Tokens/Icons.xaml
    - src/Todo2026.App/Resources/Icons.README.md
    - tests/Todo2026.Tests/ItemPageViewModelTests.cs
    - tests/Todo2026.Tests/ItemPageViewTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs

key-decisions:
  - "Spike outcome followed: popup (03-02). The Deadline selector and the Priority choices are Popups with PopupKeyboard.IsEnabled; no dialog-host fallback files"
  - "A property edit re-bases an open text visit BEFORE assigning the draft, so leaving the field afterwards never records the property change as typing"
  - "The popup is closed by a wrapper command (Deadline) or by a Click handler on the panel (Priority), not by the selector or the options themselves"
  - "A transparent token margin (Margin.PopupShadow) around the popup panel so its elevation shadow is not clipped (the 03-02 carried-forward note)"

patterns-established:
  - "Property popup recipe: Button anchor + Popup (StaysOpen false, AllowsTransparency, PopupKeyboard.IsEnabled) + Border Style.Popup.Panel with Margin.PopupShadow + a PopupAnchorToggle in the view constructor"
  - "Tests that open a popup right after CreateAndOpen need the dialog focus restore to finish first (DoIdle), or it steals the focus from the popup"

coverage:
  - id: D1
    description: "The USER clicks Deadline, picks a day, the popup closes, the control shows the date, Save writes it and the BACKLOG card carries an expired-Deadline pill"
    requirement: ITEM-08
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewTests.cs#DeadlineChosenInTheSelector_IsSaved_AndShownOnTheCard"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#SetDeadline_ChangesOnlyTheDraftDeadline_AndAddsOneStep and #SaveWritesTheDeadline_AndDefaultOrderAppliesIt"
        status: pass
    human_judgment: false
  - id: D2
    description: "Deadline x and in-selector Clear (shown only with a Deadline), same date is no change and no step, past dates accepted, selector shows the draft on every opening"
    requirement: ITEM-08
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewTests.cs#XButton_IsShownOnlyWithADeadline_AndClearsWithoutOpeningTheSelector, #ClearInsideTheSelector_ClearsAndCloses, #ReopeningTheSelector_ShowsTheDraftDeadline"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#ChoosingTheSameDeadline_ChangesNothing_AndAddsNoStep, #ClearDeadline_OnlyWhenSet_ClearsTheDraft_AndAddsOneStep, #APastDeadline_IsAccepted"
        status: pass
    human_judgment: false
  - id: D3
    description: "Esc inside a property popup closes only the popup: the page stays open, no unsaved-changes dialog, draft unchanged, focus back on the control"
    requirement: ITEM-22
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewTests.cs#EscInsideTheSelector_ClosesOnlyTheSelector, #EscInThePriorityPopup_ClosesOnlyThePopup"
        status: pass
    human_judgment: false
  - id: D4
    description: "Priority control: flag icon plus value always, four choices Highest/High/Medium/Low with the draft one marked, a choice is one named step, the current value changes nothing, Deadline and Priority never affect each other"
    requirement: ITEM-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageViewModelTests.cs#SetPriority_ChangesOnlyThePriority_AndNamesTheStepWithTheNewValue, #ChoosingTheCurrentPriority_ChangesNothing_AndAddsNoStep, #PriorityOptions_AreTheFourValuesInOrder_WithTheDraftOneSelected, #PriorityAndDeadline_NeverAffectEachOther"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageViewTests.cs#PriorityChosenInThePopup_IsTheDraftPriority_AndThePopupCloses, #TopBar_IsCloseThenPriorityThenDeadline"
        status: pass
    human_judgment: false
  - id: D5
    description: "Only interactive controls are Tab stops with one project focus indicator on the page with a Deadline set, with the Deadline popup open and with the Priority popup open"
    requirement: ITEM-22
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#NoFocusableElement_KeepsTheDefaultFocusVisual and #EveryTabStop_StillShowsAnIndicator (13 audited states)"
        status: pass
    human_judgment: false
  - id: D6
    description: "Real-mouse behaviour and look of the popups: a click on the open control closes it and does not reopen it, one real click on a day closes the calendar and the next click elsewhere works at once, soft shadow not clipped, tinted current choice, placement at 200 % on the primary monitor"
    verification: []
    human_judgment: true
    rationale: "A real pointer, mouse capture on a popup close, the popup window placement and shadow rendering cannot be asserted in-process; only the logic of the toggle is pinned by a test"

duration: 25min
completed: 2026-11-17
status: complete
---

# Phase 3 Plan 07: ITEM PAGE Priority and Deadline Summary

**The ITEM PAGE top bar now reads Close, Priority (flag plus value, four-choice popup) and Deadline (calendar plus date, DateSelectorView popup, small circular "x"); every edit goes through one `Edit(stepName, change)` that commits pending typing, ignores an equal draft and pushes one named page step, and Save writes it.**

## Spike outcome followed

The 03-02 SUMMARY says `Spike outcome: popup`. Both selectors are therefore `Popup`s anchored under their top-bar control, with `PopupKeyboard.IsEnabled="True"` and `Style.Popup.Panel`. No dialog-host fallback was needed, so no `DialogOverlay` or dialog view-model files exist and the D-07 diff below stays the "popup" one. The 03-02 caveat was respected: tests choose a day with `RaiseClick` (Click event), never UIA Invoke.

## Performance

- **Duration:** about 25 min (the start time was not captured at the first command; estimate from the first ledger write at 14:55Z and the last commit at 15:13Z plus reading time)
- **Completed:** 2026-11-17
- **Tasks:** 3 (1 tracer, 2 TDD)
- **Files modified:** 12 (2 created, 10 modified), plus this SUMMARY
- **Tests at the end:** 631 passed, 2 skipped (pre-existing), `VERIFY PASSED`

## Accomplishments

- Tracer: Deadline control -> popup -> `DateSelectorView` bound to the DRAFT Deadline (D-02) -> `SetDeadlineCommand` -> one step "Set deadline" -> Save -> a fresh BACKLOG card with `HasExpiredDeadline` and the date. Verified end to end before expansion (`verify.ps1`: 615 passed, `VERIFY PASSED`).
- "x" (`ItemPage.Deadline.Clear`, `Style.IconButton.CircularSmall`, `Size.IconButtonSmall` 28) shown only while the draft has a Deadline; focus stays on the Deadline control when it disappears. In-selector "Clear" (03-02) clears and closes.
- Priority: `ItemPage.Priority` with `Icon.Flag` (Heroicons v2.2.0 `flag`, README row) and the value; popup with `ItemPage.Priority.Highest|High|Medium|Low` (`Style.Button.Option`, pastel-blue tint and `ItemStatus` "Selected" on the draft one, arrow keys cycle); step name `Set priority 'High'` (new value).
- `PopupAnchorToggle`: toggling and the research Pitfall 7 guard in one small class used by both popups.
- `TabStopTests`: `Collect` walks open popups; states "ITEM PAGE, Deadline set", "DEADLINE selector open", "PRIORITY popup open" (13 states); the audit also asserts the calendar day buttons, the four Priority choices and the "x" are really among the audited stops.

## Task Commits

1. **Task 1 (tracer): Deadline end to end** - `ff733fb` (feat)
2. **Task 2 RED: "x", Clear, Esc, reopen, Tab-stop audit** - `6be78ef` (test); **GREEN** - `2e74d71` (feat)
3. **Task 3 RED: Priority** - `00593af` (test, with a compiling skeleton); **GREEN** - `1f05328` (feat)
4. **Pin of the anchor toggle** - `5eb5ed8` (test)

**Plan metadata:** the `docs(03-07)` commit that adds this SUMMARY (not counted in `commits`).

## TDD Evidence

**Tracer (Task 1):** tests and implementation together; the tracer gate re-ran `scripts/verify.ps1` end to end (615 passed, 2 skipped, `VERIFY PASSED`): tracer verified end to end, expansion continued.

**Task 2 RED** (`6be78ef`, filter `ItemPageViewModelTests|ItemPageViewTests|TabStopTests`): 3 failed, 28 passed, 31 total.
- `XButton_IsShownOnlyWithADeadline_AndClearsWithoutOpeningTheSelector`: "the x shows while a Deadline is set", actual false (no `ItemPage.Deadline.Clear` yet).
- `NoFocusableElement_KeepsTheDefaultFocusVisual` and `EveryTabStop_StillShowsAnIndicator`: "ITEM PAGE, Deadline set: the small x is among the audited Tab stops", actual false.
- Semantic assessment: each failing target executed and failed on the planned assertion for the planned reason (the control does not exist yet), not on compile, setup or fixture faults.
- Honest note: `ChoosingTheSameDeadline_ChangesNothing_AndAddsNoStep`, `ClearDeadline_OnlyWhenSet_...`, `APastDeadline_IsAccepted`, `AnEdit_CommitsThePendingTextEditFirst_AndOwnsItsStep`, `ClearInsideTheSelector_ClearsAndCloses`, `EscInsideTheSelector_ClosesOnlyTheSelector` and `ReopeningTheSelector_ShowsTheDraftDeadline` passed on arrival: the tracer already delivered `Edit` and the 03-02 selector already had Clear, Esc containment and reopen sync. They are regression pins, not RED. The Esc test is meaningful: the page had unsaved changes, so a leaking Esc would open the unsaved-changes dialog.
- A first RED run of the Esc and Clear tests failed for a test-harness reason, not a product one: the capture dialog's focus restore runs at ContextIdle and stole the focus from the just-opened popup. `CreateAndOpen` now ends with `DoIdle()` (a real USER cannot act within that millisecond). Recorded here so it is not mistaken for a product Esc leak.

**Task 2 GREEN** (`2e74d71`): filter plus `DesignTokenTests|FocusVisualTests` 51/51 passed; `verify.ps1` 623 passed, `VERIFY PASSED`.

**Task 3 RED** (`00593af`, filter `ItemPageViewModelTests|ItemPageViewTests|TabStopTests|IconTests|DesignTokenTests`): 8 failed, 49 passed, 1 skipped, 58 total. A skeleton (`PriorityText`, empty `PriorityOptions`, no-op `SetPriority`) was committed with the tests so they compile.
- Failing: `SetPriority_ChangesOnlyThePriority_...` (PriorityText expected "Medium", actual ""), `PriorityOptions_AreTheFourValuesInOrder_...`, `PriorityAndDeadline_NeverAffectEachOther` (Draft.Priority stayed Medium), `PriorityChosenInThePopup_...`, `EscInThePriorityPopup_...`, `TopBar_IsCloseThenPriorityThenDeadline` (no `ItemPage.Priority` control), and the two Tab-stop audits (no "PRIORITY popup open" stops).
- Semantic assessment: every failing target executed and failed on its planned assertion; none failed on setup or compile. `ChoosingTheCurrentPriority_ChangesNothing_AndAddsNoStep` passed on arrival because the skeleton is a no-op (regression pin).
- `gsd check tdd-red-evidence` was not run: `workflow.tdd_mode` is off and the localised (Italian) MSTest console output is none of its supported formats; the assessment is manual.

**Task 3 GREEN** (`1f05328`): the same filter 57/57 passed; `verify.ps1` `VERIFY PASSED` (630 passed, 2 skipped on the passing run).

## Files Created/Modified

- `src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs` - `Edit`, Deadline and Priority members, `PriorityOption`
- `src/Todo2026.App/ViewModels/ItemPageViewModel.cs` - `RaiseDraftChanged` also calls `RaisePropertiesChanged`
- `src/Todo2026.App/Views/ItemPageView.xaml(.cs)` - Priority and Deadline controls, popups, "x"; `ClosingCommand`, the Priority click handler, focus after the "x"
- `src/Todo2026.App/Views/PopupAnchorToggle.cs` - anchor toggle with the Pitfall 7 guard
- `src/Todo2026.App/Resources/Styles/Buttons.xaml` - `Style.IconButton.CircularSmall`, `Style.Button.Option`
- `src/Todo2026.App/Resources/Tokens/Tokens.xaml` - `Size.IconButtonSmall`, `Margin.PopupShadow`
- `src/Todo2026.App/Resources/Tokens/Icons.xaml`, `Icons.README.md` - `Icon.Flag`
- `tests/Todo2026.Tests/ItemPageViewModelTests.cs`, `ItemPageViewTests.cs`, `TabStopTests.cs` - 11 unit tests, 8 view tests and the audit

## Decisions Made

- The Deadline selector's `PickCommand` and `ClearCommand` are set in code to a small wrapper (`ClosingCommand`) around the page's commands, so the popup closes after the edit even when the same date was chosen; the XAML binds the selected date, the display month and the Clear visibility. The plan's key_link text says "PickCommand = SetDeadlineCommand"; the wrapper delegates to exactly that command.
- The Priority options carry their own `AutomationId` and `Status` strings (view-model properties) because the plan forbids `StringFormat` in the page XAML and a binding could not build "ItemPage.Priority." + value otherwise.
- `x:Name="Root"` on the `ItemPageView` UserControl so the option template binds the page's `SetPriorityCommand` with `ElementName=Root`.
- The popup panel gets `Margin.PopupShadow` (16,8,16,32), which also leaves 8 DIP between the control and the visible panel; the popup is therefore 16 DIP right of the control's left edge (not corrected, no new offset token). To be judged in the human check.

## Decisions needing a spec write-back

No spec file was edited. The orchestrator writes these back after the USER confirms.

**D-07 (selectors open as popups; first Esc closes only the popup; gaps G7, G15)** - `ui-ux-specs.md` (v1.19 -> 1.20; if 03-06's D-03 and D-04 diffs are applied first, take the next version) §2.4 Rules, new bullets:

```diff
+- The Priority selector and the Deadline date selection control open as popups anchored below their top-bar control. A click outside, or the first `Esc`, closes the popup without a change (that `Esc` does not close the ITEM PAGE); choosing a value closes it and returns focus to the control.
+- In the date selection control, the arrow keys move between days; a click, `Enter` or `Space` chooses the day. Its "Clear" button is shown only while a Deadline is set.
```

Observations for that diff, not decisions: PageUp/PageDown and Ctrl+Up/Down change the month and the view of the calendar (03-02); the Priority choices are moved with the arrow keys (they cycle); a UI Automation selection of a day never commits.

**D-02 (selectors show the draft, not the persisted value; inconsistency X2)** - `system-use-cases.md` (v1.54 -> 1.55):

```diff
-2. The SYSTEM opens a date selection control, showing the ITEM's persisted Deadline as the current selection if one is set, or the not-set state otherwise.
+2. The SYSTEM opens a date selection control, showing the Deadline of the ITEM PAGE's draft as the current selection if one is set, or the not-set state otherwise.
```

```diff
-2. The SYSTEM makes the Priority selector editable and displays the ITEM's persisted Priority as the selected value.
+2. The SYSTEM makes the Priority selector editable and displays the Priority of the ITEM PAGE's draft as the selected value.
```

```diff
-2. The SYSTEM opens the Reminder editor dialog showing the ITEM's current Reminder date, or the not-set state, and its current recurring interval, or an empty interval.
+2. The SYSTEM opens the Reminder editor dialog showing the Reminder date of the ITEM PAGE's draft, or the not-set state, and its recurring interval, or an empty interval.
```

(For the USER to decide whether to include: step 2 of *Edit ITEM Title* and *Edit ITEM Description* also say "persisted"; the field always shows the draft, which equals the persisted value until the first edit.) D-03's diff is carried by plan 03-06 (it already lists the Priority and Deadline names); D-10's by plan 03-08.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] New file `Views/PopupAnchorToggle.cs`, not in `files_modified`**
- **Found during:** Task 1
- **Issue:** the plan asks for a small helper shared by both popups (open, close, Pitfall 7 guard); it needs a testable home.
- **Fix:** a public sealed class with `NotePopupClosed(bool)` and `OnAnchorClick()`, pinned by `AnchorToggle_OpensAndCloses_AndIgnoresTheClickThatClosedThePopup`.
- **Files modified:** `src/Todo2026.App/Views/PopupAnchorToggle.cs`, `tests/Todo2026.Tests/ItemPageViewTests.cs`
- **Committed in:** `ff733fb`, `5eb5ed8`

**2. [Rule 2 - Missing critical] Transparent margin around the popup panel**
- **Found during:** Task 1 (the 03-02 SUMMARY carried the note: the popup window clips the elevation shadow)
- **Fix:** `Margin.PopupShadow` token in `Tokens.xaml` (in `files_modified`) applied to both panels. Not verifiable in-process; in the human check.
- **Committed in:** `ff733fb`

**3. [Rule 2 - Missing critical] Focus after the "x"**
- **Found during:** Task 2
- **Issue:** the "x" collapses with the Deadline it clears, which would drop the keyboard focus to nothing.
- **Fix:** its `Click` moves focus to the Deadline control; asserted by `XButton_IsShownOnlyWithADeadline_...`.
- **Committed in:** `2e74d71`

**4. [Process] RED commit of Task 3 carries a skeleton; seven tests of Task 2 and one of Task 3 passed on arrival** - see TDD Evidence; nothing fabricated.

**5. [Process] `CreateAndOpen` of `ItemPageViewTests` ends with `DoIdle()`** (test-harness focus race, see TDD Evidence). No existing test changed behaviour; the older tests already called `DoIdle()` right after it.

---

**Total deviations:** 3 auto-fixed (1 blocking, 2 missing critical), 2 process notes. **Impact on plan:** no scope creep; the extra file is the helper the plan asked to factor.

## Issues Encountered

- One full `verify.ps1` run (after Task 3 GREEN) reported 1 failed test out of 632 and `VERIFY FAILED: test`; the failing test's name was not captured by my output filter. The next two full runs passed (630 and 631), and an immediate `--no-build` run of the whole suite had no failure. Treated as the known desktop-dependent flake class (see below); not reproduced. If it recurs, suspects are the focus-dependent popup tests of this plan and `BacklogCardViewTests.HoverShadow_...`.
- The machine locale is Italian: `dotnet test` prints `Superato!`/`Non superato`; the plan's `fails_when` "no Passed! summary" cannot match literally, `VERIFY PASSED` and the numeric summary were used.
- The worktree guard refuses git commands joined with `&&` or `;` in some shapes, so git calls were issued separately; the ledger `gsd-plan-head-before-03-07` was written with the verified spawn HEAD.
- `.claude/settings.local.json` shows modified (line-ending artifact) and was never staged.

## Known Stubs

None. The Task 3 skeleton was replaced in the GREEN commit.

## Threat Flags

None new. T-3-20 (Esc in a property popup) is mitigated and tested by `EscInsideTheSelector_ClosesOnlyTheSelector` and `EscInThePriorityPopup_ClosesOnlyThePopup` (both with unsaved changes, so a leak would show the dialog); T-3-21 (Deadline and Reminder or Priority affecting each other) by `SetDeadline_ChangesOnlyTheDraftDeadline_...`, `ClearDeadline_OnlyWhenSet_...`, `PriorityAndDeadline_NeverAffectEachOther` (`Edit` uses a `with` on one field); T-3-SC: no package added, `Icon.Flag` from the pinned Heroicons v2.2.0 tag.

## User Setup Required

None - no external service configuration required.

## Human check (end of phase, only a real mouse can confirm)

Debug build at 200 % on the primary monitor: the top bar reads close, flag "Medium", calendar icon (with the date once set and a small "x"); the Priority and Deadline popups open right under their control with a soft shadow that is not cut, the current choice is tinted, a click outside closes them, a second click on the control while open closes it and does not reopen it (the toggle logic is pinned in-process, the real press-and-release sequence is not), and one real mouse click on a day closes the calendar and the next click elsewhere works at once (A3, mouse capture; plan 03-09's smoke repeats it). Also judge: the 16 DIP offset of the popup panel from the control's left edge, the blank space under the month buttons in the year and decade views (carried from 03-02), and whether the option hover is visible on the white panel (the hover overlay is the raised surface color at 12 % opacity, which is subtle on white).

## Next Phase Readiness

Plan 03-08 adds the Reminder control to the same left panel (after Deadline) through the same `Edit` and the same popup/toggle pieces; `RaisePropertiesChanged` is the place to add its notifications. The Deadline and Reminder remain independent by construction (`with` on one field). No blockers.

## Self-Check: PASSED

- Created files exist: `ItemPageViewModel.Properties.cs`, `PopupAnchorToggle.cs`.
- Commits `ff733fb`, `6be78ef`, `2e74d71`, `00593af`, `1f05328`, `5eb5ed8` are in the history of HEAD (`git rev-list --count 9cd91ef..HEAD` = 6 before this SUMMARY).
- Acceptance greps returned the planned counts (Task 1: 1, 2, 1, 2, 0, 1; Task 2: 1, 1, 1, 12 then 13 after Task 3, 3, 4; Task 3: 1, 1, 1, 1, 13, 3, 3); `scripts/verify.ps1` printed `VERIFY PASSED` (631 passed, 0 failed, 2 pre-existing skips).

---
*Phase: 03-item-page-core*
*Completed: 2026-11-17*
