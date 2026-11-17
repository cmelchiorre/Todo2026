---
phase: 03-item-page-core
plan: 02
subsystem: ui
tags: [wpf, popup, calendar, uia, focus, design-tokens, heroicons, date-formatting]

requires:
  - phase: 02-backlog-core
    provides: design tokens and style dictionaries, circular-button/ring vocabulary, TabStopTests focus rules, WpfTestHost, card date formatting
provides:
  - DateSelectorView (restyled Calendar plus Clear), host-independent, with SelectedDate, DisplayDate, IsClearVisible, PickCommand, ClearCommand, FocusSelection()
  - PopupKeyboard attached behaviour (focus in on open, first Esc closes only the popup, focus back to the anchor)
  - Style.Calendar, Style.CalendarItem, Style.CalendarDayButton, Style.CalendarButton and Style.Popup.Panel, tokens only, one focus indicator
  - Icon.ChevronLeft, Icon.ChevronRight (Heroicons v2.2.0 outline)
  - DateText.Format, the one date formatter (BacklogCardViewModel delegates to it)
  - WpfTestHost that walks into open popups, plus RaiseClick
  - Spike outcome for D-07: popup
affects: [03-07 ITEM PAGE top bar wiring, 03-09 smoke and end-of-phase visual check]

requirements-completed: [ITEM-08, ITEM-22]

actuals:
  tokens: 16400
  tasks: 3
  commits: 5
plan_head_before: abc30dd918f33babd45a2d949395ae321c06b5cd
plan_head_after: 078937977ac93ca2a62633a68de38ee9fd016576

tech-stack:
  added: []
  patterns:
    - "Host-independent selector: selection in, commit and clear out through commands; the host owns open/close"
    - "Commit deferred with Dispatcher.BeginInvoke(Input) so a host closes its popup only after the click completed"
    - "Esc in a popup handled in PreviewKeyDown so the window-level Esc binding never runs"

key-files:
  created:
    - src/Todo2026.App/Views/DateSelectorView.xaml
    - src/Todo2026.App/Views/DateSelectorView.xaml.cs
    - src/Todo2026.App/Views/PopupKeyboard.cs
    - src/Todo2026.App/Resources/Styles/Calendar.xaml
    - src/Todo2026.App/Resources/Styles/Popup.xaml
    - src/Todo2026.App/Services/DateText.cs
    - tests/Todo2026.Tests/DateSelectorViewTests.cs
  modified:
    - src/Todo2026.App/Resources/Theme.xaml
    - src/Todo2026.App/Resources/Tokens/Icons.xaml
    - src/Todo2026.App/Resources/Icons.README.md
    - src/Todo2026.App/ViewModels/BacklogCardViewModel.cs
    - tests/Todo2026.Tests/Support/WpfTestHost.cs

key-decisions:
  - "D-07 spike outcome: a Popup works; the dialog-host fallback is not needed"
  - "Enter and Space commit on key down in PreviewKeyDown (handled, repeats ignored), not through the framework's Click"
  - "The Calendar itself is Focusable=False; the day and month buttons carry the one focus indicator; header and arrows are not focusable (the Calendar is driven by arrows, PageUp/PageDown, Ctrl+Up/Down)"

patterns-established:
  - "Popup host recipe: Popup (StaysOpen false, AllowsTransparency) holding Border Style.Popup.Panel holding the selector, PopupKeyboard.IsEnabled true, PickCommand that closes the popup"

coverage:
  - id: D1
    description: "Popup spike: the selector opens with keyboard focus inside, a chosen day is reported once and the host closes the popup, Esc closes only the popup, focus returns to the anchor"
    requirement: ITEM-08
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DateSelectorViewTests.cs#PickingADay_ReportsItOnce_TheHostClosesThePopup_FocusReturnsToTheAnchor"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DateSelectorViewTests.cs#EscInsideThePopup_ClosesOnlyThePopup"
        status: pass
    human_judgment: false
  - id: D2
    description: "Keyboard commit rules: arrows report nothing, Enter and Space report the keyboard day once, a click on the selected day still reports it, Clear on request, reopening shows the given selection"
    requirement: ITEM-08
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DateSelectorViewTests.cs#ArrowKeys_ReportNothing_EnterPicksTheKeyboardDay"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DateSelectorViewTests.cs#ClickOnTheSelectedDay_StillReportsIt"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DateSelectorViewTests.cs#ClearButton_ShowsOnlyWhenAsked_AndRunsTheClearCommand"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DateSelectorViewTests.cs#Reopening_ShowsTheGivenSelectionAgain"
        status: pass
    human_judgment: false
  - id: D3
    description: "Calendar in the project style: tokens only, chevron icons, one project focus indicator on every focusable part"
    requirement: ITEM-22
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DateSelectorViewTests.cs#EveryFocusableCalendarPart_HasOneProjectFocusIndicator"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DateSelectorViewTests.cs#Calendar_UsesTheProjectStyles"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DateSelectorViewTests.cs#PreviousAndNext_UseTheChevronIcons"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DesignTokenTests.cs and IconTests.cs (unchanged, green)"
        status: pass
    human_judgment: false
  - id: D4
    description: "One shared date formatter (current culture, short date); the card texts are unchanged"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DateSelectorViewTests.cs#DateText_FormatsWithTheCurrentCulture"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogCardViewModelTests.cs (unchanged, green)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Visual look of the Calendar against ui-ux-specs 1.2-1.4 and real-mouse behaviour (mouse capture on a real click, popup placement on the 200 % dual-monitor setup)"
    verification: []
    human_judgment: true
    rationale: "A pointer-driven popup and the look of a restyled control cannot be asserted in-process; carried to the plan 03-09 smoke and the end-of-phase check"

duration: 41min
completed: 2026-11-17
status: complete
---

# Phase 3 Plan 02: Date selector in a popup Summary

**A restyled WPF Calendar (`DateSelectorView`) that works inside a Popup over a real window: focus goes in on open, a chosen day is reported exactly once after the click, Esc closes only the popup, focus returns to the anchor, all with design tokens, Heroicons chevrons and a single project focus ring.**

## Spike outcome (D-07, read by plan 03-07)

Spike outcome: popup

- (a) The test host finds the calendar inside the open popup: `WpfTestHost.Walk` descends into `Popup.Child` while `IsOpen`; `Find<Calendar>(window, "DateSelector.Calendar")` succeeds (`PickingADay_...`).
- (b) A chosen day is reported exactly once and the host closes the popup after the click: `RaiseClick` on the day button gives one `PickCommand` with 2026-11-20, executed at Input priority after the click, and the host's command closes the popup. **Caveat:** a `CalendarDayButton`'s UI Automation peer (`CalendarButtonAutomationPeer`) offers no Invoke pattern (`GetPattern(Invoke)` is null; it offers SelectionItem), so the criterion was proven with the Click event, which is what a completed mouse click or Enter/Space produces. A UIA client that uses `SelectionItem.Select` only changes the selection and commits nothing (by design: selection never commits). The smoke scenario of plan 03-09 must drive the day with a real mouse click or the keyboard, not with UIA Invoke.
- (c) Esc inside the popup does not reach the window binding: `EscInsideThePopup_ClosesOnlyThePopup` presses Esc on the focused element in the popup, the popup closes and the window-level Esc `KeyBinding` ran 0 times. Mutation check: with `e.Handled = true` removed the same test fails with the binding counter at 1, so research assumption A8 (Esc bubbles from popup content to the window) is confirmed and the guard is what prevents it.
- (d) Focus moves in on open (`selector.IsKeyboardFocusWithin`, and the keyboard starts on the selected day) and back to the anchor on close (`FocusManager.GetFocusedElement(window)` is the anchor button), after both a pick and Esc.

Not provable in-process, carried forward: real mouse capture when the popup closes on a click (A3) and UIA visibility of popup content from outside the process (A5). Both belong to the plan 03-09 smoke (`Invoke-MouseClick`) and the end-of-phase human check.

## Performance

- **Duration:** 41 min
- **Started:** 2026-11-17T14:04:58Z
- **Tasks:** 3 (1 tracer, 2 TDD)
- **Files modified:** 12 (7 created, 5 modified; no `.specs/`, STATE.md or ROADMAP.md change)

## Accomplishments

- Tracer: popup anchored to a button, `DateSelectorView` with click commit deferred past the click, `PopupKeyboard` (focus in, first Esc closes only the popup, focus back), popup-aware `WpfTestHost`, and the D-07 spike settled with a popup.
- Calendar restyle with tokens only: `Style.CalendarItem` (chevron arrows, title, month and year grids with the required parts), `Style.CalendarDayButton` (selected day accent fill, today and hover pastel blue, other-month days secondary text, accent ring with a white inner gap so it shows on the selected day), `Style.CalendarButton`, no part kept from the stock template. Rendered once to a bitmap to look at it: soft panel, Italian month and weekday names on this it-IT machine, one ring.
- Keyboard and reopen rules: arrows only move, Enter and Space report the keyboard day once (handled on key down, repeats ignored), clicking the selected day still reports it, Clear button on request, a reopened selector shows exactly the date it is given.
- `DateText.Format` is the one date formatter; the BACKLOG card delegates to it with identical texts.

## Task Commits

1. **Task 1: Tracer, date selector in a popup over a real window** - `d5363b9` (feat)
2. **Task 2: Calendar in the project style** - RED `f9136d7` (test), GREEN `12df064` (feat)
3. **Task 3: Keyboard commit, Clear, reopen, shared formatter** - RED `f7ecfa9` (test), GREEN `0789379` (feat)

**Plan metadata:** the `docs(03-02)` commit that adds this SUMMARY (not counted in `commits`).

## TDD record

Task 1 is a tracer: test and implementation together, full suite green before the commit (449 passed, 2 skipped at that commit).

**Task 2 RED** (`f9136d7`, command `dotnet test ... --filter FullyQualifiedName~DateSelectorViewTests`): the 3 new tests fail, the 2 tracer tests pass.
- `EveryFocusableCalendarPart_HasOneProjectFocusIndicator`: 93 findings, e.g. `CalendarDayButton ... focusVisual=DEFAULT keeps the framework focus visual`, `CalendarButton ... has 2 focus indicators` (the stock theme draws through visual states and also keeps the dotted default).
- `Calendar_UsesTheProjectStyles`: `Style.CalendarItem is an application resource` is null.
- `PreviousAndNext_UseTheChevronIcons`: `Icon.ChevronLeft is defined` is null.
- Semantic assessment: all three target tests executed and failed on the planned assertion for the planned reason (missing project styles and icons), not on setup, compile or fixture faults.

**Task 2 GREEN** (`12df064`): the same filter plus DesignTokenTests, IconTests and TabStopTests: 28 passed, 1 skipped; `scripts/verify.ps1` VERIFY PASSED (452 passed, 2 skipped).

**Task 3 RED** (`f7ecfa9`): a skeleton `DateText.Format` returning an empty string was committed with the tests so the project compiles; 2 of the 5 new tests fail on their assertions.
- `DateText_FormatsWithTheCurrentCulture`: expected `15/11/2026`, actual empty.
- `ArrowKeys_ReportNothing_EnterPicksTheKeyboardDay`: the arrow and Enter parts passed, the Space part failed (`Space reports the day the keyboard is on, once`: one pick instead of two).
- Honest note: `ClickOnTheSelectedDay_StillReportsIt`, `ClearButton_ShowsOnlyWhenAsked_AndRunsTheClearCommand` and `Reopening_ShowsTheGivenSelectionAgain` were already green at RED time because the tracer commit already implements the click commit, the Clear visibility and the reopen sync (the plan's Task 1 text asks for them). They stay as regression guards; the reopen test was mutation-checked (with the sync removed it fails on `calendar.SelectedDate`). Enter already reported once through the framework's own Click on a focused day; Space does so on key up, and the test host raises key down only, which is why Space was the RED. The explicit key-down handler makes Enter and Space behave alike and ignores held-key repeats.
- Semantic assessment: both failing targets executed and failed on the planned assertion, not on a fixture fault.

**Task 3 GREEN** (`0789379`): `DateSelectorViewTests|BacklogCardViewModelTests|BacklogCardViewTests` 32 passed; `scripts/verify.ps1` VERIFY PASSED (457 passed, 2 skipped).

`gsd_run check tdd-red-evidence` was not run: `workflow.tdd_mode` is not enabled for this project and MSTest console output is not one of the supported report formats.

## Files Created/Modified

- `src/Todo2026.App/Views/DateSelectorView.xaml(.cs)` - Calendar plus Clear, DPs and commit logic
- `src/Todo2026.App/Views/PopupKeyboard.cs` - focus in, Esc containment, focus back
- `src/Todo2026.App/Resources/Styles/Calendar.xaml`, `Popup.xaml` - the restyle and the raised panel; both merged in `Theme.xaml`
- `src/Todo2026.App/Resources/Tokens/Icons.xaml`, `Icons.README.md` - the two chevrons (Heroicons v2.2.0, `d` verbatim)
- `src/Todo2026.App/Services/DateText.cs`, `ViewModels/BacklogCardViewModel.cs` - the shared formatter and the card delegating to it
- `tests/Todo2026.Tests/DateSelectorViewTests.cs`, `Support/WpfTestHost.cs` - spike and component tests; popup-aware `Walk`, `RaiseClick`, and `Click` no longer assumes a `ButtonAutomationPeer`

## Decisions Made

- Popup is the host for the Deadline selector (spike outcome above); the dialog-host fallback is not needed.
- Enter and Space commit in `PreviewKeyDown` on key down and mark the event handled; a held key reports once.
- `Style.Calendar` sets `Focusable=False`: with the stock `Focusable=True` the Calendar itself would be a focusable element with no indicator of its own, and focus is carried by the day and month buttons (arrow keys, Enter and Space all work with this, covered by tests).
- The header and the two arrows stay non-focusable as in the stock design; keyboard users change month with PageUp/PageDown and the mode with Ctrl+Up/Down.
- Calendar parts kept from the stock template: none (all four parts restyled), so no visual debt for the end-of-phase check beyond the looks below.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] `WpfTestHost.Click` could not click a Calendar day**
- **Found during:** Task 1
- **Issue:** `Click` cast the peer to `ButtonAutomationPeer`; a `CalendarDayButton` has a `CalendarButtonAutomationPeer`, and it offers no Invoke pattern at all.
- **Fix:** `Click` now uses any peer and fails with a clear message when there is no Invoke pattern; new `RaiseClick` raises the button's Click event (what a completed click or Enter/Space produces). Tests use `RaiseClick` for days. Recorded as caveat (b) of the spike.
- **Files modified:** `tests/Todo2026.Tests/Support/WpfTestHost.cs` (already in files_modified)
- **Committed in:** `d5363b9`

**2. [Rule 3 - Blocking] RED commit of Task 3 needed a compiling skeleton**
- **Found during:** Task 3
- **Issue:** the `DateText` test cannot compile before `DateText` exists, and a compile error is not a valid RED.
- **Fix:** committed `DateText.Format` returning an empty string together with the tests, replaced by the real formatter in the GREEN commit.
- **Committed in:** `f7ecfa9` (skeleton), `0789379` (implementation)

---

**Total deviations:** 2 auto-fixed (both Rule 3, test-infrastructure only). **Impact on plan:** none on scope.

## Issues Encountered

- Flaky, unrelated test: one full run reported `BacklogCardViewTests.HoverShadow_IsHiddenUntilTheCardIsHovered_AndFadesInOverTheFastDuration` failing (`shadow.Opacity` 0.28 instead of 0); it depends on where the real pointer is on a shared desktop. It passed alone and in the next full run. Not changed.
- The shell here is Italian: `dotnet test` prints `Superato!` instead of `Passed!`; `scripts/verify.ps1` prints `VERIFY PASSED` as expected. A `fails_when` that looks for the English word would be wrong on this machine.

## Known Stubs

None. The `DateText` skeleton of the RED commit was replaced in the next commit. No `.planning/WINDOWS.md` entry needed.

## Decisions needing a spec write-back

None new from this plan. D-07 (popups anchored to their control, first Esc closes only the popup) is now backed by a working spike; its spec diff stays with plan 03-07 as "popup" (not "dialog"). Observations for that diff, not decisions: the Calendar's month navigation is keyboard-driven by PageUp/PageDown and Ctrl+Up/Down (the arrows and the title are mouse targets only); and a day is committed by a click, Enter or Space, never by a UI Automation selection.

## Threat Flags

None: no new network endpoint, auth path, file access or schema change. T-3-05 (Esc contained in the popup) and T-3-06 (no commit on arrows or selection change) are mitigated and covered by `EscInsideThePopup_ClosesOnlyThePopup` and `ArrowKeys_ReportNothing_EnterPicksTheKeyboardDay`; T-3-SC: no package added.

## Next Phase Readiness

- Plan 03-07 can wire `DateSelectorView` into the Deadline control: bind `SelectedDate` to the DRAFT Deadline (D-02) and `IsClearVisible` to "a Deadline is set", set `PickCommand`/`ClearCommand` to commands that close the popup, wrap it as `Border Style.Popup.Panel` inside a `Popup` with `AllowsTransparency`, `StaysOpen=False` and `PopupKeyboard.IsEnabled=True`. Use `DateText.Format` for the control text.
- Open points for the end-of-phase look (human check, plan 03-09): the popup panel has no outer margin, so the elevation shadow is clipped by the popup window (add a transparent margin in the host if it looks cut); the year and decade views reserve the month grid's height (the framework hides rather than collapses the month grid), leaving blank space under the month buttons; the Debug build is not wired for a manual look yet.
- Real mouse capture on a real click (A3) and UIA exposure of popup content (A5) are not proven in-process.

---
*Phase: 03-item-page-core*
*Completed: 2026-11-17*

## Self-Check: PASSED

- Created files present: DateSelectorView.xaml and .xaml.cs, PopupKeyboard.cs, Calendar.xaml, Popup.xaml, DateText.cs, DateSelectorViewTests.cs, WpfTestHost.cs.
- Commits present in history: d5363b9, f9136d7, 12df064, f7ecfa9, 0789379.
- Acceptance greps re-run: Theme.xaml merges 15 dictionaries (2 new), 4 Calendar styles, 16 icons and 16 README rows, no `SelectedDatesChanged` and no `StringFormat` in the selector, card uses `DateText.Format` and no longer `ToString("d"`.
- `scripts/verify.ps1` printed VERIFY PASSED (457 passed, 2 skipped).
