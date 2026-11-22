---
phase: 04-rich-contents-tags-filter
plan: 10
subsystem: testing
tags: [smoke, ui-automation, powershell, settings, tags, filter, real-input]

requires:
  - phase: 04-rich-contents-tags-filter
    provides: SETTINGS TAG management (04-05), BACKLOG filter (04-06), ITEM PAGE tag bar (04-07), suggestion popup (04-14), tag removal (04-13)
provides:
  - Smoke scenarios SettingsTags and Filter in scripts/smoke-phase1.ps1 (16 scenarios in total)
  - UI Automation helpers that read badges in tree order and popup names
affects: [04-11 USER hands-off smoke]

key-files:
  created: []
  modified:
    - scripts/smoke-phase1.ps1

key-decisions:
  - "Elements are enumerated with the raw-view tree walker, not FindAll, because FindAll misses badges after a list update"
  - "A TAG dialog is confirmed with Tab to the color field then Enter, because a chosen swatch holds the keyboard focus and Enter confirms only in the name and color fields"

requirements-completed: [SETT-01, SETT-05, SETT-06, SETT-07, BKLG-11, BKLG-12, BKLG-13, BKLG-14, BKLG-15, UI-05]

coverage:
  - id: T1
    description: "SettingsTags on the real exe: empty list, Ctrl+N and New TAG create 'work' and 'Home' in alphabetical order with colors, space validation, recolor by existing name, pencil rename reaching the card, Ctrl+Z/Ctrl+Y of the rename, Delete asks 'Delete TAG?' (Cancel keeps, Delete removes from list and card), Undo restores, Redo of the delete and Undo of a creation ask first, restart keeps the TAGs"
    requirement: SETT-05
    verification:
      - kind: smoke
        ref: "scripts/smoke-phase1.ps1 -Scenario SettingsTags (Debug and published): PASS SettingsTags"
        status: pass
    human_judgment: false
  - id: T2
    description: "Filter on the real exe: typo, #tag order, # suggestions with Down+Enter completion, Title-over-Contents ranking, No matching items, Default order disabled and no grip while filtered, Esc order, reset after opening an ITEM by double click"
    requirement: BKLG-11
    verification:
      - kind: smoke
        ref: "scripts/smoke-phase1.ps1 -Scenario Filter (Debug and published): PASS Filter"
        status: pass
    human_judgment: false
  - id: T3
    description: "-Scenario All on the published exe runs sixteen scenarios and prints SMOKE PASSED"
    requirement: UI-05
    verification:
      - kind: smoke
        ref: "scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All"
        status: pass
    human_judgment: false

actuals:
  tokens: 40000
  tasks: 2
  commits: 3
commits: 3
plan_head_before: 3c3701f1c194bbe09fea930170bafa4cb2e186aa
plan_head_after: a776b13083da1f67226c6cec8834b8daecb94b0d

duration: about 90 min
completed: 2026-11-22
status: complete
---

# Phase 4 Plan 10: SETTINGS TAG and BACKLOG filter smoke Summary

**Two real-input smoke scenarios, SettingsTags and Filter, prove TAG management and the BACKLOG filter on the Debug build and the self-contained published exe; the full run of sixteen scenarios ends with SMOKE PASSED.**

## Performance

- **Tasks:** 2 (tracer + 1 auto), plus one script fix found by the full run
- **Files:** 1 modified (`scripts/smoke-phase1.ps1`, +519 / -4 lines)
- **Commits (before this SUMMARY):** 3

## Accomplishments

- `SettingsTags`: ten steps from the plan, each with the real keyboard (and UI Automation invokes for the pencil, x and New TAG buttons): empty state, Ctrl+N and New TAG, `Home, work` alphabetical order with `#RRGGBB` ItemStatus, "Spaces are not allowed." disabling the confirmation, recolor by `WORK`, carrier ITEM `Pay rent` with the badge `work`, rename to `job` shown on the list and on the card, Ctrl+Z / Ctrl+Y of the rename with no confirmation, Delete TAG? (Cancel, then Delete, card loses the badge), Undo of the delete (list and card), Redo of the delete asking "The TAG 'job' will be removed.", Undo of the creation of `temp` asking, restart keeps `Home, job, temp`.
- `Filter`: three ITEMs built through the UI (a Description typed with Tab, TAGs through the tag bar, Contents typed in the editor); "rnet" finds "Pay rent"; Esc restores all; `#home` gives `Groceries, Pay rent`; `#` lists `home` and `work`, Down+Enter gives `#home ` without filtering; `#home pay` gives `Pay rent, Groceries` (Title above Contents); a nonsense query shows `Backlog.NoMatches` and not `Backlog.EmptyState`; Default order disabled and zero grips while filtered, enabled and three grips otherwise; the first Esc closes the list and keeps `#w`, the next clears; a real double click on a filtered card and Esc shows the full BACKLOG with an empty field.
- Helpers: `Get-ElementsInTreeOrder`, `Add-MatchingDescendants`, `Get-TagNames`, `Wait-TagNames`, `Find-ByIdAndName`, `Wait-NameText`, `Wait-ElementValue`, `Wait-TagStatus`, `Open-PageByKeys`, `Add-TagsViaTagBar`, `New-ItemViaKeys`, `Save-AndCloseItemPage`, `Stop-ScenarioProcess`, `Get-ShownCount`, `Wait-ShownCount`, `Get-NamesInProcess`, `Wait-NamesInProcess`, `Wait-FilterField`, `Assert-FilterGating`. Every input still goes through `Send-Keys`, `Send-Text` or the mouse helpers, which call `Assert-Foreground`; no clipboard use; sandbox APPDATA as before.

## Task Commits

1. **Task 1 (tracer): scenario SettingsTags** - `bdd2ddd` (test)
2. **Task 2: scenario Filter** - `6055413` (test)
3. **Fix: ItemEdit waits for the calendar popup before reading the focus** - `a776b13` (fix)

## Smoke runs (exact outputs)

Debug build (`dotnet build Todo2026.slnx -c Debug --nologo`, 0 warnings, 0 errors):

```
PASS SettingsTags
Scenarios run: SettingsTags
SMOKE PASSED
PASS Filter
Scenarios run: Filter
SMOKE PASSED
```

Publish (`scripts/publish.ps1`): `PUBLISH PASSED`.

Published exe, one scenario at a time:

```
PASS SettingsTags
Scenarios run: SettingsTags
SMOKE PASSED
PASS Filter
Scenarios run: Filter
SMOKE PASSED
```

Published exe, `-Scenario All` (final run, exit code 0):

```
PASS Launch
PASS FirstRun
PASS SecondRun
PASS Navigation
PASS Theme
PASS InvalidSettings
PASS Unavailable
PASS CreateItem
PASS ArchiveDelete
PASS Ordering
PASS Reorder
PASS UndoRedo
PASS Persistence
PASS ItemEdit
PASS SettingsTags
PASS Filter
Scenarios run: Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable, CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence, ItemEdit, SettingsTags, Filter
SMOKE PASSED
```

An earlier `-Scenario All` run on the published exe failed at `ItemEdit` (see deviation 3: not caused by the new scenarios); after the fix the run above passed. The foreground guard never failed.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] UI Automation `FindAll` misses badges after a list update**
- **Found during:** Task 1
- **Issue:** after `Home` was created, `Settings.TagName` searched by `FindAll(Descendants)` (and `FindAll(Children)` of the item container) returned only `Home`, although the screenshot showed both badges and the raw-view walker found all three children of the `work` item container. The first helper, built on `FindAll`, therefore read `[Home]`.
- **Fix:** `Get-ElementsInTreeOrder` walks the tree with `TreeWalker.RawViewWalker` (`Add-MatchingDescendants`); it also fixes the order of badges and swatches that share one row (a sort by `Top` cannot order them). The check is unchanged (exact names in order).
- **Files modified:** `scripts/smoke-phase1.ps1`
- **Commit:** `bdd2ddd`

**2. [Rule 1 - Script defect] Enter after choosing a swatch does not confirm the TAG dialog**
- **Found during:** Task 1
- **Issue:** the plan sends `{ENTER}` right after `Select-Element` on a swatch. A chosen swatch holds the keyboard focus (class RadioButton), and the dialog binds Enter only in the name and color fields, so the dialog stayed open.
- **Fix:** the script presses Tab (focus to `TagDialog.Hex`, asserted) and then Enter. Both fields still confirm with Enter; see the observation below.
- **Commit:** `bdd2ddd`

**3. [Rule 1 - Script defect] `ItemEdit` (Phase 3 scenario) failed at the Deadline calendar**
- **Found during:** Task 2, `-Scenario All` on the published exe (also on Debug; every plain run failed, only one run that had extra UI Automation queries in it passed)
- **Issue:** `Wait-FocusOnDay` read `AutomationElement.FocusedElement` and got the window (`''`, class `Window`) for 5 seconds, although a screenshot showed the calendar open with day 22 focused. The same read passed once when another UI Automation query had touched the popup first, so UI Automation answers with the window until the popup tree has been walked. The same class of lazy-peer behavior as deviation 1. No app source changed it between the Phase 3 smoke and now that this plan could identify.
- **Fix:** `Wait-FocusOnDay` takes the process and first searches the popup for `DateSelector.Calendar`; the assertion (focus on a `CalendarDayButton`) is unchanged. Both call sites updated. `ItemEdit` then passed on Debug twice and in the full run.
- **Commit:** `a776b13`

**4. [Plan wording] Popups are not separate top-level windows**
- `TagSuggestions.Item` is found under the main window's UI Automation tree (the walker over every window of the process finds it there), not in a window of its own; `Get-NamesInProcess` therefore covers every top-level window including the main one.

**5. [Placement] Task 1 also adds `Add-TagsViaTagBar` and `Get-TagNames`**
- The plan lists them under Task 2, but the tracer's carrier ITEM and badge reads need them. The acceptance count (2 function lines) holds.

**Total deviations:** 5 (2 blocking/tooling, 2 script defects, 1 wording). **Impact:** none on the plan's assertions; no assertion weakened.

## App findings and observations (no app code changed)

1. **Enter on a swatch does not confirm the TAG dialog.** After a USER chooses a color (with the mouse, or UI Automation) the focus is on the swatch and Enter does nothing; Enter confirms only from the name and color fields. Spec does not say; candidate: bind Enter on the swatches too, or return the focus to the name field after a choice. Needs a decision, not a defect against the specs.
2. **UI Automation exposure of dynamic lists** (`FindAll` returning no children for an item container after an insert; `FocusedElement` answering with the window until the calendar popup is walked). Raw-view walking is correct, so a screen reader walking the tree should be fine, but tools that search by id (UI test frameworks) see a stale tree. Worth a look in Phase 6 hardening (UI-07 keyboard access / automation ids).

## Decisions needing spec write-back

None new. Observation 1 may become one: a rule for Enter on a swatch in `ui-ux-specs.md` section on the TAG dialog (propose after the USER decides).

## Known Stubs

None.

## Threat Flags

None. T-4-25 (every input through `Assert-Foreground`, refused covered points, no clipboard), T-4-26 (sandbox APPDATA, exe folder copied without its Data folder) and T-4-SC (no package) hold: new helpers only read UI Automation and call the existing input helpers.

## Next Phase Readiness

Plan 04-11 (the USER's hands-off run of `-Scenario All` on the published exe, ITEM PAGE scenarios `Tags` and `Contents`) can add its scenarios after `Filter`; `Add-TagsViaTagBar`, `New-ItemViaKeys`, `Save-AndCloseItemPage` and the tree-order helpers are ready for reuse.

## Self-Check: PASSED

- `scripts/smoke-phase1.ps1` exists; commits `bdd2ddd`, `6055413`, `a776b13` are on main (`git rev-list --count 3c3701f..HEAD` = 3 before this SUMMARY).
- Acceptance greps: `$Scenarios['SettingsTags']` 1, `$Scenarios['Filter']` 1, scenario lines 16, `Delete TAG?` 2, `Spaces are not allowed.` 1, `Backlog.NoMatches` 3, `function Get-TagNames|function Add-TagsViaTagBar` 2.
- Final run on the published exe: `Scenarios run:` ends with `ItemEdit, SettingsTags, Filter` and `SMOKE PASSED`.
