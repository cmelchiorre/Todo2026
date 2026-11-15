---
phase: 02-backlog-core
plan: 15
subsystem: ui
tags: [wpf, keyboard-focus, tab-order, focus-visual, itemscontrol, accessibility]

requires:
  - phase: 02-backlog-core
    provides: "02-08/02-09 host and focus-return fixes (ContentControl hosts non-focusable, dialog Tab cycling, focus restore)"
provides:
  - "Tab visits only interactive controls: the menu, notices, card-list and card-TAG-list ItemsControls are no longer Tab stops"
  - "Every Tab stop shows exactly one project focus indicator (ring or accent border); the theme dotted rectangle is gone from circular icon buttons"
  - "TabStopTests: walks the real Tab order and audits the focus-visual style of every Tab stop of every reachable state"
affects: [phase-03-item-page, phase-04-filter-tags, any new ItemsControl or new Button/TextBox style]

actuals:
  tokens: 6500
  tasks: 2
  commits: 2

tech-stack:
  added: []
  patterns:
    - "A list ItemsControl is a container: Focusable=False, only its items take Tab"
    - "A style whose template draws its own focus mark sets FocusVisualStyle to null (never both marks)"

key-files:
  created:
    - tests/Todo2026.Tests/TabStopTests.cs
  modified:
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - src/Todo2026.App/Resources/Styles/Inputs.xaml
    - src/Todo2026.App/Resources/Styles/Page.xaml
    - src/Todo2026.App/Views/DashboardView.xaml
    - src/Todo2026.App/Views/BacklogPageView.xaml
    - src/Todo2026.App/Views/BacklogCardView.xaml

key-decisions:
  - "The Tab stops that drew the dotted rectangle around the whole page area were ItemsControls, not UserControls: fixed with Focusable=False on the four ItemsControls, not on the page/card roots"
  - "The framework default focus visual is not one object (property default plus per-control theme styles), so the audit treats any FocusVisualStyle that is not a project 'Style.FocusVisual.*' resource as the default"
  - "Exactly one focus indicator per Tab stop is asserted: a FocusVisualStyle and a template focus trigger on the same control count as two"

patterns-established:
  - "Focus audit by walking the live visual tree of every reachable state (BACKLOG, ITEM PAGE, three dialogs, ARCHIVE, SETTINGS)"

requirements-completed: [BKLG-17]

plan_head_before: de2400d3e6a5ae0f535f281f9a81dd653ea74974
plan_head_after: 82efb01b25eac7bbb2df8994c42a850cf532abf3

coverage:
  - id: D1
    description: "Tab visits only interactive controls (BACKLOG with three cards, ARCHIVE, SETTINGS): no ItemsControl, page, card or host is a Tab stop"
    requirement: BKLG-17
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnTheBacklogWithCards_VisitsOnlyInteractiveControls"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnTheArchiveAndSettingsPages_VisitsOnlyInteractiveControls"
        status: pass
    human_judgment: false
  - id: D2
    description: "No Tab stop of any reachable state keeps the framework default (dotted) focus visual"
    requirement: BKLG-17
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#NoFocusableElement_KeepsTheDefaultFocusVisual"
        status: pass
    human_judgment: false
  - id: D3
    description: "Every Tab stop still shows exactly one clear indicator (project ring or accent border)"
    requirement: BKLG-17
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#EveryTabStop_StillShowsAnIndicator"
        status: pass
    human_judgment: false
  - id: D4
    description: "To the eye: pressing Tab through the BACKLOG shows one indigo ring or border per stop and no dotted rectangle on the page area or a whole card"
    verification: []
    human_judgment: true
    rationale: "Appearance of the focus mark on screen is a visual judgment; the tests prove which elements are stops and which style they use, not how it looks."

duration: 35min
completed: 2026-11-15
status: complete
---

# Phase 2 Plan 15: Tab stops and focus visuals Summary

**Tab no longer lands on the notices, menu or card-list ItemsControls, and the circular icon buttons and text inputs show only the project's indigo ring or border instead of the Windows dotted rectangle, proven by tests that walk the real Tab order and audit every Tab stop.**

## Performance

- **Duration:** about 35 min
- **Started:** 2026-11-15T13:40Z (approx.)
- **Completed:** 2026-11-15T14:16Z
- **Tasks:** 2 (Task 1 tracer with RED/GREEN commits, Task 2 grep check)
- **Files modified:** 7 (1 created, 6 modified)

## RED run at HEAD (de2400d)

`dotnet test --filter FullyQualifiedName~TabStopTests`: 4 failed, 0 passed. Each test failed on its own planned assertion (the compile error of the first attempt, `UIElement` has no `FocusVisualStyle`, was fixed before the RED run and is not the RED evidence). Semantic assessment: the target tests executed and failed on the planned behavior (a non-interactive Tab stop; a default focus visual; a second indicator), not on setup. `gsd_run check tdd-red-evidence` was not run: `dotnet test` console output is not one of its supported report formats (TAP, JUnit XML, swift-testing, unittest, go test), and a record was not fabricated.

Offenders found, by element type and automation id:

| Offender | Where | Why it is wrong |
| --- | --- | --- |
| `ItemsControl` id `''` (DashboardView notices list) | every page | a Tab stop with the default dotted visual; it is the first stop after the menu and sits in the row above the page (the "whole main area" of the USER's report) |
| `ItemsControl` id `Backlog.Items` (card list) | BACKLOG | a Tab stop with the default dotted visual around the whole list of cards |
| `ItemsControl` id `''` (DashboardView menu list) | every page | the Tab wrap-around lands on it after the last control |
| `Button` ids `History.Undo`, `History.Redo`, `Card.Toggle`, `Card.ArchiveDelete`, `ItemPage.Close` (all `Style.IconButton.Circular`) | BACKLOG, ARCHIVE, SETTINGS, ITEM PAGE (and Banner.Dismiss by the same style) | theme dotted focus visual drawn on top of the template Ring: two indicators |

Not offenders (hypothesis of the plan refuted by the test): no `UserControl` (page, card, history buttons, dialog view), `ContentControl`, `ScrollViewer`, `Panel` or `Border` was a Tab stop. `TextBox` keeps the theme default of `FocusVisualStyle = null` and has the accent-border trigger, so it was already correct; the explicit null was added for robustness only. `Thumb` (Card.Grip) is already `Focusable=False`.

Observed real Tab order at HEAD on the BACKLOG: Nav.Archive, Nav.Settings, **ItemsControl (notices)**, History.Undo, Backlog.NewItem, Backlog.DefaultOrder, **ItemsControl (Backlog.Items)**, then Card.Toggle and Card.ArchiveDelete for each of the three cards, **ItemsControl (menu)**. (History.Redo is disabled on the freshly created list, so it is skipped.)

## GREEN run

`dotnet test` of `TabStopTests`, `FocusVisualTests`, `DialogOverlayTests`, `KeyboardFlowTests`, `DesignTokenTests`: 43 passed, 0 failed. `scripts/verify.ps1`: 447 passed, 2 skipped (both skipped before this plan: `Theme_LoadsAndInterResolves`, `IconStroke_FollowsInheritedForeground`), `VERIFY PASSED`.

## Accomplishments

- `TabStopTests` (4 tests): two Tab-cycle tests over BACKLOG with three cards, ARCHIVE and SETTINGS (each asserts that the cycle really reaches the cards' buttons, so it cannot pass empty); a focus-visual audit and an exactly-one-indicator audit over BACKLOG, ITEM PAGE, the capture, archive/delete and confirmation dialogs, ARCHIVE and SETTINGS.
- The four `ItemsControl`s (menu, notices, card list, card TAG list) are `Focusable="False"`.
- `Style.IconButton.Circular`, `Style.Input.Text` and `Style.Input.ReadOnly` set `FocusVisualStyle` to null, so the template ring or accent border is the single focus mark.

## Task Commits

1. **Task 1 RED: failing Tab-stop and focus-visual audit** - `8b0a691` (test)
2. **Task 1 GREEN: ItemsControls non-focusable, one project focus indicator** - `82efb01` (feat)
3. **Task 2: smoke-script check** - no file change (grep only), see Carried forward

**Plan metadata:** the docs commit that adds this SUMMARY.

## TDD Gate Compliance

RED commit `test(02-15)` (8b0a691) precedes GREEN commit `feat(02-15)` (82efb01); the RED run failed 4/4 as recorded above; no REFACTOR commit was needed.

## Files Created/Modified

- `tests/Todo2026.Tests/TabStopTests.cs` - real Tab-order walks and the live-tree focus audit
- `src/Todo2026.App/Resources/Styles/Buttons.xaml` - `Style.IconButton.Circular`: `FocusVisualStyle` null
- `src/Todo2026.App/Resources/Styles/Inputs.xaml`, `Page.xaml` - `Style.Input.Text` and `Style.Input.ReadOnly`: explicit `FocusVisualStyle` null
- `src/Todo2026.App/Views/DashboardView.xaml` - menu and notices `ItemsControl`: `Focusable="False"`
- `src/Todo2026.App/Views/BacklogPageView.xaml` - card list `ItemsControl`: `Focusable="False"`
- `src/Todo2026.App/Views/BacklogCardView.xaml` - TAG list `ItemsControl`: `Focusable="False"`

## Decisions Made

- Fixed the actual offenders found by the RED run (ItemsControls, icon-button style) rather than the plan's suspected root cause (UserControl roots), which the test showed is not a Tab stop. The UserControl roots in `files_modified` (pages, card, history buttons, dialog views) were deliberately left untouched: a change there would be unproven by any failing test.
- Per-view `Focusable="False"` on the four ItemsControls (same precedent as the two ContentControl hosts of 02-08) instead of an implicit style, because the project defines keyed styles only and the four controls share no style.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The plan's root-cause hypothesis was wrong; fix applied to the real offenders**
- **Found during:** Task 1 (RED run)
- **Issue:** The plan expected container `UserControl`s to be Tab stops. The Tab walk and tree audit show UserControls are not stops; the stops were four `ItemsControl`s, and `Style.IconButton.Circular` carried a second, dotted indicator.
- **Fix:** As described above; root `UserControl` files in the plan's `files_modified` (ArchivePageView, SettingsPageView, ItemPageView, HistoryButtonsView, the three dialog views) were not modified because nothing needed fixing there.
- **Files modified:** see Files Created/Modified
- **Verification:** the four TabStopTests fail at HEAD and pass after; the five related test classes pass.
- **Committed in:** 82efb01

**2. [Rule 3 - Blocking] Default-focus-visual detection by reference to the property default could not work**
- **Found during:** Task 1 (first RED run)
- **Issue:** comparing with `FocusVisualStyleProperty` default metadata classified the theme's own dotted styles (Button, RadioButton) as "project" styles.
- **Fix:** the audit collects the keyed `Style.FocusVisual.*` resources of the application and treats every other non-null `FocusVisualStyle` as the framework default.
- **Files modified:** tests/Todo2026.Tests/TabStopTests.cs
- **Committed in:** 8b0a691

---

**Total deviations:** 2 auto-fixed (1 bug-hypothesis correction, 1 blocking test-design fix)
**Impact on plan:** None on scope; fewer files changed than listed because the plan's suspected cause was refuted.

## Issues Encountered

- One intermittent failure of `KeyboardFlowTests.CtrlN_Enter_Esc_CreateOpenAndCloseTheItem` (the dialog overlay still present after Enter) in the first test run immediately after a build; it passed when re-run alone and in the full group, and in `verify.ps1` (known WPF desktop flake, not touched).
- The radio-group menu entries are separate Tab stops (Tab goes Nav.Archive, Nav.Settings): left as is, not in scope; noted for the orchestrator in case the spec intends one stop for the menu group.

## Carried forward

- `scripts/smoke-phase1.ps1` depends on no container being focusable: the grep for `Wait-Focus` on `Page.*`, `Backlog.Card*` or `Backlog.Items` finds nothing. Its only Tab use (lines 898-901) is inside the capture dialog (Description, Cancel, Create, Title), which this plan does not change. No follow-up needed.

## Decisions needing spec update

Proposal for `.specs/ui-ux-specs.md` (v1.17, `consolidated`), §1.10 keyboard bullet; not applied, awaiting the USER's confirmation, then `version` 1.18:

```diff
-- Keyboard focus is shown as a ring in `Color.Accent` with `Border.Focus` thickness on the control's own bounds, only for keyboard focus; showing or hiding it never changes layout or moves content.
+- Keyboard focus is shown as a ring in `Color.Accent` with `Border.Focus` thickness on the control's own bounds, only for keyboard focus; showing or hiding it never changes layout or moves content. It is the only focus mark: the Windows default dotted focus rectangle is never shown. Only interactive controls (buttons, menu entries, inputs) are Tab stops; pages, cards, lists and hosts never are.
```

## Human checks (end of phase)

Debug build, BACKLOG with a few cards: press Tab repeatedly from the menu. Focus goes only to buttons and inputs, each with one clear indigo ring or border, and no dotted rectangle appears around the page area or around a whole card (the USER's repeat of Check 1 step 3, UAT of 2026-11-15). Not performed by the executor.

## Known Stubs

None.

## Threat Flags

None: view and style changes only, no new input, file or network surface.

## Next Phase Readiness

Ready: new ItemsControls and new button or input styles are caught by `TabStopTests` as long as they appear in an audited state. A new reachable state (for example the ITEM PAGE editors in Phase 3) should be added to `AuditEveryState`.

## Self-Check: PASSED

- `tests/Todo2026.Tests/TabStopTests.cs` exists; commits 8b0a691 and 82efb01 are ancestors of HEAD; `scripts/verify.ps1` printed `VERIFY PASSED`; `.specs/`, STATE.md and ROADMAP.md untouched.

---
*Phase: 02-backlog-core*
*Completed: 2026-11-15*
