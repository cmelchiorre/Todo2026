---
phase: 02-backlog-core
plan: 04
subsystem: ui
tags: [wpf, mvvm, snapshot-history, toggle-status, card-style, expiry, heroicons, mouse-binding]

requires:
  - phase: 02-backlog-core
    provides: "02-01 BacklogService, BacklogFixture; 02-02 PageNavigator and the ITEM PAGE host; 02-03 snapshot history (BacklogSnapshot, Restore, Record, Quote), SessionHistoryCommands, reveal and highlight"
provides:
  - BacklogService.ToggleStatus as a snapshot step ("Schedule 'T'" / "Unschedule 'T'"), ordering and every other field untouched
  - Expiry.IsExpired, the single "today or earlier" rule, and BacklogPageViewModel.Today (set at every Refresh, no timer)
  - Complete BACKLOG card: circular Status button (play-circle / clock), yellow SCHEDULED background, one-line Title, two-line Description with tooltip, TAG badges, peach expiry pills, collapsed empty areas, hover lift
  - Double-click on the card body opens the ITEM PAGE (MouseBinding LeftDoubleClick to OpenCommand); the card's own buttons keep their action
  - Registry rows Backlog.ToggleStatus and Backlog.OpenEditItem (surface Backlog, no shortcut)
  - Tokens Size.IconSmall, Size.DescriptionLineHeight, Size.DescriptionMaxHeight, Inset.Pill, Margin.Section, Margin.Badge, Effect.ElevationHover; styles Style.Card.Backlog/Title/Description/Pill/TagBadge and Style.Icon.Small; icons Icon.StatusOpen, StatusScheduled, Calendar, Bell
  - BacklogFixture.Seed(params Item[])
affects: [02-05, 02-06, 02-07, 02-08]

actuals:
  tokens: 17000
  tasks: 3
  commits: 5

tech-stack:
  added: []
  patterns:
    - "A new undoable change builds two BacklogSnapshots inside one DataStore.InTransaction, writes Restore(after, before) and calls Record(...) after the commit (ToggleStatus follows this exactly)"
    - "A card view model is created once per ITEM and updated in place by Refresh; it keeps a reference to its page (owner) for its commands"
    - "Hover lift is a second shadow layer behind the card whose Opacity is animated; the frozen Effect.ElevationHover is never animated"
    - "The card's own controls are Buttons, which mark left-button-down handled, so a double-click on them never reaches the card MouseBinding"
    - "Collapsed card areas are driven by Has* view model properties and the BoolToVisibility converter"

key-files:
  created:
    - src/Todo2026.Core/Backlog/Expiry.cs
    - tests/Todo2026.Tests/ExpiryTests.cs
    - tests/Todo2026.Tests/BacklogCardViewModelTests.cs
    - tests/Todo2026.Tests/BacklogCardViewTests.cs
  modified:
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - src/Todo2026.App/ViewModels/BacklogCardViewModel.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.App/Views/BacklogCardView.xaml
    - src/Todo2026.App/Resources/Styles/Card.xaml
    - src/Todo2026.App/Resources/Styles/Icon.xaml
    - src/Todo2026.App/Resources/Tokens/Tokens.xaml
    - src/Todo2026.App/Resources/Tokens/Icons.xaml
    - src/Todo2026.App/Resources/Icons.README.md
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/BacklogServiceTests.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
    - tests/Todo2026.Tests/ActionRegistryConformanceTests.cs
    - tests/Todo2026.Tests/ActionKeyBindingsTests.cs

key-decisions:
  - "ToggleStatus reads the ITEM inside the transaction that writes, refuses a missing or ARCHIVED ITEM before writing, and rewrites the resolved ordering unchanged"
  - "The Status icon pair is Heroicons play-circle (OPEN) and clock (SCHEDULED), as proposed in D-23; no visual adjustment was made"
  - "The hover technique is a cross-fade of a second shadow layer (HoverShadow, Opacity 0 to 1 over Duration.Fast with QuadraticEase) that carries the frozen Effect.ElevationHover"
  - "The 16 DIP pill icons use Stretch Uniform inside Style.Icon.Small (the 24 unit geometry is scaled to the geometry bounds)"
  - "ActionKeyBindingsTests.NoXamlFile_DeclaresAKeyBinding now allows MouseBinding inside an InputBindings block (pointer gesture, not a shortcut) and still rejects KeyBinding and anything else"

patterns-established:
  - "Adding an undoable BACKLOG action is: service method with two snapshots + Record, page method with try/catch and a calm notice, card command calling owner"
  - "Card content areas collapse through Has* properties; tests assert Visibility and ActualHeight on the area roots (a leaf inside a collapsed parent can keep a stale ActualHeight)"

requirements-completed: [BKLG-01, BKLG-05, BKLG-16]

coverage:
  - id: D1
    description: "Toggle Status: OPEN becomes SCHEDULED and back as one undoable step; only Status changes (LastModifiedDate included); the ordering document is identical before and after, after Undo and after Redo; an ARCHIVED or vanished ITEM is refused and nothing changes"
    requirement: BKLG-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Toggle_OpenBecomesScheduled_AndBack"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Toggle_ChangesOnlyTheStatus"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Toggle_KeepsTheOrderingDocument_IncludingAfterUndoAndRedo"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Toggle_ArchivedItem_Throws_AndChangesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#TwoToggles_AddTwoSteps_UndoingBothRestoresTheStatus"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#FailedToggle_LeavesStoreAndHistoryUnchanged"
        status: pass
    human_judgment: false
  - id: D2
    description: "Clicking the circular Status button toggles the same card in place (position, neighbours and ordering unchanged), the tooltip and background follow, and a failed toggle shows one calm notice"
    requirement: BKLG-05
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#ClickingTheStatusButton_SchedulesTheItem_AndKeepsItsPosition"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#ToggleStatus_UpdatesTheSameCardInPlace"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#FailedToggle_ShowsACalmNotice"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#TwoIdenticalCards_AreSeparateCards"
        status: pass
    human_judgment: false
  - id: D3
    description: "OPEN card is white and SCHEDULED card pastel yellow (#FFF4D6); the Status icon (play-circle / clock) and a tooltip repeat the state so colour is never the only signal"
    requirement: BKLG-01
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#ScheduledCard_HasThePastelYellowBackground_OpenCardIsWhite"
        status: pass
    human_judgment: true
    rationale: "The colours and tooltip text are asserted, but whether the pale yellow plus the clock reads as a clear OPEN / SCHEDULED distinction is visual; the plan's human-check was not performed by the executor"
  - id: D4
    description: "Card content: one-line semibold Title with ellipsis, Description limited to two lines with the full text as tooltip, TAG badges, and Description/TAG/expiry areas that take no space while empty"
    requirement: BKLG-01
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#Title_IsOneLineWithEllipsis"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#Description_IsLimitedToTwoLines"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#EmptyAreas_AreCollapsed"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#TagsAndDescription_RenderWhenTheItemHasThem"
        status: pass
    human_judgment: true
    rationale: "Assumption A2 (the ellipsis really appears on line two of a clipped Description) cannot be seen in a height assertion; the test proves the height stays within two lines of Size.DescriptionLineHeight"
  - id: D5
    description: "An expired Deadline or Reminder (date today or earlier, judged against the day of the last Refresh, no timer) shows as a calm peach pill with an icon and the culture date; a date tomorrow shows nothing"
    requirement: BKLG-01
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ExpiryTests.cs#IsExpired_IsTrueFromTodayBackwards"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogCardViewModelTests.cs#ExpiredDeadline_ShowsAPill_WithTheCultureDate"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogCardViewModelTests.cs#Expiry_FollowsTheDayOfTheLastRefresh"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#ExpiredDeadline_RendersThePeachPill"
        status: pass
    human_judgment: true
    rationale: "Prohibition (judgment): expiry must not carry alarm or guilt cues. The pill is Color.Pastel.Peach with neutral TextPrimary text and the words 'Deadline <date>' / 'Reminder <date>' (no 'overdue' or 'late'), but whether it reads as calm is a human call"
  - id: D6
    description: "Hovering a card raises its shadow by cross-fading a second shadow layer in over Duration.Fast; cards are 16 DIPs apart (existing Margin.StackItem)"
    requirement: BKLG-01
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#HoverShadow_IsHiddenUntilTheCardIsHovered_AndFadesInOverTheFastDuration"
        status: pass
    human_judgment: true
    rationale: "Assumption A1 (scrolling stays smooth with DropShadowEffect on 200 cards) and the look of the lift are checked by the plan 02-08 UAT; the test only proves the layer starts hidden and its Opacity rises on MouseEnter"
  - id: D7
    description: "A double-click on the card body (Title, Description, empty area, a card without Description) opens the ITEM PAGE on that ITEM and changes nothing; a double-click on the Status button never opens it; a single click opens nothing"
    requirement: BKLG-16
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#DoubleClickOnTheBody_OpensTheItem"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#DoubleClickOnTheStatusButton_DoesNotOpenTheItem"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/BacklogCardViewTests.cs#DoubleClickOnTheTitleOfACardWithoutDescription_OpensTheItem"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#OpenItem_RequestsTheItemPage_AndChangesNothing"
        status: pass
    human_judgment: true
    rationale: "The tests raise synthetic MouseDown events with ClickCount 2; a real double-click through the OS input path (and the doubled Status flip when double-clicking the icon) is covered by the plan's human-check and the plan 02-08 smoke"

duration: 12min
completed: 2026-11-12
status: complete
plan_head_before: ae1066d74e0a09d0c23b71f6c38da6ed09ab4d18
plan_head_after: 7e118b749d7ec62649174fdb17ef21368066dae7
commits: 5
---

# Phase 2 Plan 4: Toggle Status, the complete card and open-by-double-click Summary

**An undoable Schedule / Unschedule snapshot step behind a circular play-circle / clock Status button, a pastel-yellow SCHEDULED card with one-line Title, two-line Description, TAG badges, calm peach expiry pills (one `Expiry.IsExpired` rule, no timer) and a cross-fading hover shadow, and a LeftDoubleClick MouseBinding that opens the ITEM PAGE while the card's buttons keep their own action.**

## Performance

- **Duration:** about 12 min
- **Started:** 2026-11-12T15:43:48Z
- **Completed:** 2026-11-12T15:53Z
- **Tasks:** 3 (Task 1 tracer, Task 2 TDD, Task 3 TDD)
- **Commits:** 5 task commits (measured from the recorded base)
- **Files modified:** 19 (1258 insertions, 15 deletions)
- **Final test count:** 261 passed, 2 ignored (baseline 223 passed, 2 ignored; +38 tests). `scripts/verify.ps1` prints `VERIFY PASSED`; the build has 0 warnings.

## Accomplishments

- **Toggle Status (Task 1, tracer):** `BacklogService.ToggleStatus(id)` reads the ITEM inside one transaction, throws `InvalidOperationException` for a missing or ARCHIVED ITEM before writing, builds before/after snapshots with the unchanged resolved ordering, writes through `Restore(after, before)` and records `Schedule 'T'` / `Unschedule 'T'` after the commit. `BacklogPageViewModel.ToggleStatus` shows "The status could not be changed" (ending "Your data is unchanged.") on failure and always refreshes; the card view model is updated in place so the card keeps its position. The card got a `Card.Toggle` circular button with icon `Icon.StatusOpen` (play-circle) switched to `Icon.StatusScheduled` (clock) by a DataTrigger, a tooltip that is also its automation name, and `Style.Card.Backlog` turning the background `Brush.Pastel.Yellow` for SCHEDULED.
- **Card content (Task 2):** `Expiry.IsExpired(date, today)`; `BacklogPageViewModel.Today` refreshed at the start of every `Refresh()`; card view model `DescriptionToolTip`, `Tags`, `HasTags`, `HasExpiredDeadline/Reminder`, `DeadlineText/ReminderText` ("Deadline " / "Reminder " plus the date in `"d"` of the current culture), `HasExpiry`. Styles `Style.Card.Title` (NoWrap, ellipsis), `Style.Card.Description` (line height 20, max height 40, ellipsis), `Style.Card.Pill` (peach), `Style.Card.TagBadge` (neutral lavender, P2-10), `Style.Icon.Small`. Description, TAG area and the expiry `WrapPanel` collapse while empty.
- **Hover lift (Task 2):** `HoverShadow` is a border behind the card carrying the frozen `Effect.ElevationHover`; `UserControl.Triggers` animate its Opacity 0 to 1 and back over `Duration.Fast` with `QuadraticEase` on `Mouse.MouseEnter` / `MouseLeave`. The effect itself is never animated.
- **Open by double-click (Task 3):** `MouseBinding Gesture="LeftDoubleClick"` on the card `UserControl` calls `OpenCommand`, which calls `BacklogPageViewModel.OpenItem` and so `PageNavigator.OpenItem`; nothing is written. Registry rows `Backlog.OpenEditItem` (label "Edit") and `Backlog.ToggleStatus` (label "Status icon (OPEN / SCHEDULED)") match the §2.3 rows (no shortcuts).
- **Heroicons source:** `play-circle`, `clock`, `calendar` and `bell` fetched from `https://raw.githubusercontent.com/tailwindlabs/heroicons/v2.2.0/src/24/outline/{icon}.svg`; `Icon.StatusOpen` is the two paths of play-circle joined by one space, the others have one path each; every `d` attribute is used unchanged; four README rows added.
- **Final Status icon pair:** play-circle for OPEN, clock for SCHEDULED (unchanged from D-23).
- **A1 / A2:** neither was checked visually by the executor (no interactive session). A1 (smooth scrolling with the hover shadow layers on 200 cards) is left to the plan 02-08 UAT; each card now has two shadowed borders (`CardRoot` with `Effect.Elevation`, `HoverShadow` with `Effect.ElevationHover` at Opacity 0), so if scrolling stutters the fallback named in the plan is a lighter hover token. A2 (the ellipsis shows on line two) is not assertable in-process; the test proves the Description height stays within two lines.

## Task Commits

1. **Task 1: Tracer, Status button with undoable Toggle Status and the yellow SCHEDULED background** - `ab45fc1` (feat). Tracer gate: the task `<verify>` passed (69 tests of the listed classes) and the full suite passed (236) before commit; automated-only verify in `end-of-phase` mode, so no checkpoint.
2. **Task 2: Card content, expiry pills, hover lift** (TDD)
   - RED - `ce14fdb` (test)
   - GREEN - `eca56dc` (feat)
3. **Task 3: Double-click opens the ITEM PAGE** (TDD)
   - RED - `ef1ddbd` (test)
   - GREEN - `7e118b7` (feat)

**Plan metadata:** the `docs(02-04)` commit that adds this SUMMARY follows.

## TDD Gate Compliance

- **Task 2 RED:** 15 target tests failed (6 passed) in `ExpiryTests`, `BacklogCardViewModelTests`, `BacklogCardViewTests`: the IsExpired rows for today and earlier, `ExpiredDeadline_ShowsAPill_WithTheCultureDate`, `DeadlineToday_IsExpired_TomorrowIsNot`, `ExpiredReminder_ShowsAPill`, `EmptyDescription_HasNoTooltip`, `Tags_AreListed_WhenPresent`, `Expiry_FollowsTheDayOfTheLastRefresh`, `EmptyAreas_AreCollapsed`, `TagsAndDescription_RenderWhenTheItemHasThem`, `ExpiredDeadline_RendersThePeachPill`, `Description_IsLimitedToTwoLines`, `Title_IsOneLineWithEllipsis`, `HoverShadow_...`. Command: `dotnet test --filter ...`, exit code non-zero. `semanticAssessment`: every failure was an `Assert` on the planned value or a "No element with automation id" / missing-token lookup for the not-yet-built card parts; no build, discovery or fixture fault. `gsd_run check tdd-red-evidence` was not run (no adapter for the MSTest console report, as in earlier plans); evidence assessed by hand.
- **Task 2 RED stubs (compile only):** `Expiry.IsExpired` returning false, card properties returning fixed values, `BacklogPageViewModel.Today` never set; plus the real `BacklogFixture.Seed(params Item[])`.
- **Task 2 passing at RED, by design:** `IsExpired` for tomorrow / no date, `TwoIdenticalCards_AreSeparateCards`, `ScheduledCard_...`, the Task 1 tests (they pin Task 1 behavior).
- **Task 2 GREEN (`eca56dc`):** all 40 tests of the five filtered classes pass. No REFACTOR commit.
- **Task 3 RED (`ef1ddbd`):** 4 target tests failed (43 passed) in `BacklogCardViewTests`, `BacklogPageViewModelTests`, `ActionRegistryConformanceTests`: `DoubleClickOnTheBody_OpensTheItem`, `DoubleClickOnTheTitleOfACardWithoutDescription_OpensTheItem`, `OpenItem_RequestsTheItemPage_AndChangesNothing`, `CardActions_AreRegisteredWithoutShortcuts_AndAreNotWindowLevel`. `semanticAssessment`: failures were on the planned behavior (no open request raised, no `Backlog.OpenEditItem` row); no build or fixture fault. Stubs: `OpenCommand` and `OpenItem` that did nothing.
- **Task 3 passing at RED, by design:** `DoubleClickOnTheStatusButton_DoesNotOpenTheItem` and `SingleClickOnTheBody_DoesNotOpenTheItem` are negative tests, green before and after (they guard the GREEN change).
- **Task 3 GREEN (`7e118b7`):** all pass after the MouseBinding, `OpenItem` and the registry row (and the guard amendment below). No REFACTOR commit.

## Decisions Made

- The `ToggleStatus` snapshot carries the full resolved ordering on both sides (as Create does), so a stray ITEM missing from the stored ordering would be written into it by a toggle; for a normally ordered BACKLOG the ordering document is byte-identical (asserted).
- The hover shadow layer uses `Brush.SurfaceRaised` as its fill; it sits fully behind the opaque card, so only its shadow is visible, also behind a yellow SCHEDULED card.
- Pill and badge text use `Style.Text.Secondary` with an explicit `Foreground` of `Brush.TextPrimary` (the Secondary style is grey; D-06 asks for readable calm text).

## Decisions needing spec update

For the orchestrator to present as spec diffs after confirmation (nothing under `.specs/` was edited):

1. **P2-09 Status tooltips.** `Open. Click to schedule it.` / `Scheduled. Click to set it back to open.` (also the automation name). Touches `ui-ux-specs.md` §2.3, Label cell of `Backlog.ToggleStatus` (currently "Status icon (OPEN / SCHEDULED)", which is what the registry keeps).
2. **P2-10 TAG badges on cards.** Neutral `Color.Pastel.Lavender` with `Color.TextPrimary` text; TAG colours and the UI-05 contrast rule stay Phase 4. Touches `ui-ux-specs.md` §1.2 / the card description.
3. **P2-11 Expiry pill text.** `Deadline <date>` / `Reminder <date>` with the short date (`"d"`) in the current culture. Touches the §1.2 note on the expired pill (optional wording).
4. **D-23 Status icon pair.** Heroicons `play-circle` (OPEN) and `clock` (SCHEDULED); `calendar` and `bell` on the Deadline and Reminder pills. Touches the icon list of `ui-ux-specs.md` §1.6.
5. **Card tokens (D-04, D-07).** `Size.DescriptionLineHeight` 20, `Size.DescriptionMaxHeight` 40, `Size.IconSmall` 16, `Inset.Pill` 8,4, `Margin.Section` 0,8,0,0, `Margin.Badge` 0,0,8,4 and `Effect.ElevationHover` (Color.Shadow, opacity 0.10, blur 48, depth 16). Touches the token table in `ui-ux-specs.md` §1.1 and the elevation text in §1.4 (a slightly stronger hover shadow, 150 ms ease, cross-faded).
6. **DC-10 guard wording.** The rule that no XAML declares key bindings stays; `MouseBinding` (pointer gestures such as `Backlog.OpenEditItem`) is allowed. Touches `architectural-decisions.md` DC-10 if it says "no `InputBindings` in XAML" literally, and `ui-ux-specs.md` §2 introduction (pointer-gesture rows are bound in XAML views).
7. **Possible gap to confirm (no change made).** §2.3 `Backlog.OpenEditItem` says clicks on the card's TAG badges must not open the ITEM PAGE. The badges are plain `Border`s in this plan, not controls, so a double-click on a badge currently opens the ITEM PAGE. Phase 4 (TAG filtering) should make them buttons; decide whether that is acceptable until then.
8. **Carried unchanged from 02-01..02-03:** P2-02..P2-08, D-17..D-20, `TimeProvider`.

No conflict between normative documents was found. `EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts` passes with the two new rows.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The DC-10 guard test rejected the planned MouseBinding**
- **Found during:** Task 3 (GREEN)
- **Issue:** `ActionKeyBindingsTests.NoXamlFile_DeclaresAKeyBinding` failed on any `*.InputBindings` element, but the plan prescribes `UserControl.InputBindings` with a `MouseBinding` (and its acceptance criterion greps `LeftDoubleClick` in the XAML).
- **Fix:** The guard still forbids `KeyBinding` and any `InputBindings` block holding something other than `MouseBinding` (a pointer gesture is not a shortcut, the rule's purpose is that shortcuts come only from the registry).
- **Files modified:** `tests/Todo2026.Tests/ActionKeyBindingsTests.cs`
- **Verification:** the guard passes; `scripts/verify.ps1` prints `VERIFY PASSED`.
- **Committed in:** `7e118b7`

**2. [Rule 2 - Missing critical] Two spacing tokens the plan did not list**
- **Found during:** Task 2
- **Issue:** The design-token tests forbid literal margins, and the card needs a gap above the Description, TAG area and expiry area (applied as a top margin so collapsed areas leave no stray gap) and between badges and pills.
- **Fix:** Added `Margin.Section` (0,8,0,0) and `Margin.Badge` (0,0,8,4); both respect the 4-or-multiples-of-8 rule.
- **Files modified:** `src/Todo2026.App/Resources/Tokens/Tokens.xaml`
- **Committed in:** `eca56dc`

---

**Total deviations:** 2 auto-fixed (1 blocking, 1 missing critical)
**Impact on plan:** Both are necessary for the plan's own constraints; no scope creep.

Smaller adaptations inside the plan's latitude:

- Tests added beyond the plan's list: `BacklogCardViewTests.TagsAndDescription_RenderWhenTheItemHasThem`, `SingleClickOnTheBody_DoesNotOpenTheItem`, `HoverShadow_IsHiddenUntilTheCardIsHovered_AndFadesInOverTheFastDuration`; `ActionRegistryConformanceTests.CardActions_AreRegisteredWithoutShortcuts_AndAreNotWindowLevel`.
- `EmptyAreas_AreCollapsed` checks `Visibility` and `ActualHeight` on the three area roots (Description, TAG area, expiry area) and only `IsVisible` on the pills: a leaf inside a collapsed parent kept a stale `ActualHeight` of 15.96.
- The expiry wrapper has the automation id `Card.Expiry` (the plan names only the two pill texts).
- `BacklogFixture.Seed(params Item[])` is used from Task 2 on; Task 1's tests seed by title and edit the stored ITEM when they need extra fields.
- The plan's grep acceptance criteria for `Backlog.ToggleStatus` / `Backlog.OpenEditItem` return 1 only as fixed strings (`grep -F`): as regexes the `.` also matches the `BacklogToggleStatus` field name, which the plan itself prescribes.

## Issues Encountered

- The test runner is localized (Italian): the success line reads `Superato!` rather than `Passed!`; `VERIFY PASSED` is the locale-independent signal.
- CA1861 (constant array in `foreach`) failed the warnings-as-errors build in two tests; fixed with `static readonly` arrays. CA1822 was avoided in the RED stubs by reading instance state.
- Bash commands that combined `cd` into the worktree path with git or `for` loops were refused by the sandbox as too complex; plain separate commands worked.

## Interactive desktop

The Wpf tests ran in-process on the shared STA host and passed, including the synthetic double-click, the MouseEnter-driven hover animation and the two-line height. They do not prove real OS input, perceived smoothness or the look. The plan's `human-check` items (pale yellow SCHEDULED card with clock, ellipsis on a long Title and on line two of a long Description, tooltip with the whole text, gentle 150 ms hover lift, double-click on the text opens the ITEM PAGE with the menu hidden and Esc returns, double-click on the Status icon flips twice without opening) were not performed by the executor and stay open for UAT and the plan 02-08 smoke, which also owns assumption A1 with 200 cards.

## User Setup Required

None - no external service configuration required.

## Known Stubs

None. The RED-phase stubs (`Expiry`, card properties, `Today`, `OpenCommand`, `OpenItem`) were replaced in the GREEN commits.

## Threat Flags

None. Register items are mitigated as planned: T-2-13 by `ToggleStatus` refusing a missing or ARCHIVED ITEM before writing inside one transaction (failure test compares store snapshot and history, page test checks the calm notice); T-2-14 by the Status button handling left-button-down (`DoubleClickOnTheStatusButton_DoesNotOpenTheItem`); T-2-15 by binding USER text to `TextBlock.Text` only (no markup parsing); T-2-SC: no package was added.

## Next Phase Readiness

- Ready for 02-05 (Archive/Delete): the card's actions `StackPanel` (`Grid.Column="1"`) is where the Archive/Delete button goes, next to `Card.Toggle`; it must be a `Button` so its double-click stays away from the card. Delete must still empty the session history (`ChangeHistory.Clear`, T-2-09).
- Ready for 02-06 (Default order): `Expiry.IsExpired` is the shared rule; the ordering step uses the same snapshot pattern.
- Ready for 02-07 (grip): the grip `Thumb` on the card's left edge must mark left-button-down handled like the buttons.
- `scripts/smoke-phase1.ps1` was not touched (plan 02-08). REQUIREMENTS.md was not touched: BKLG-01 is shared with other plans of the phase, so marking the requirement IDs is left to the orchestrator.

## Self-Check: PASSED

- Created files verified on disk: Expiry.cs, ExpiryTests.cs, BacklogCardViewModelTests.cs, BacklogCardViewTests.cs.
- Commits `ab45fc1`, `ce14fdb`, `eca56dc`, `ef1ddbd`, `7e118b7` are on the branch; `git rev-list --count` from the recorded base returns 5.
- Acceptance greps pass (fixed-string): `public Item ToggleStatus` 1, `Backlog.ToggleStatus` 1, `Backlog.OpenEditItem` 1, `Card.Toggle` 1, `Icon.StatusScheduled` 1, `Brush.Pastel.Yellow` 1, `Card.DeadlineExpired` 1, `Card.ReminderExpired` 1, `Brush.Pastel.Peach` 1, `Effect.ElevationHover` 1, `Icon.Bell` 1, `LeftDoubleClick` 1, `IsExpired` in Expiry.cs 1. `scripts/verify.ps1` prints `VERIFY PASSED` (261 passed, 2 ignored).

---
*Phase: 02-backlog-core*
*Completed: 2026-11-12*
