---
phase: 04-rich-contents-tags-filter
plan: 13
subsystem: ui
status: complete
tags: [wpf, mvvm, tags, tag-bar, item-page, page-history, save-validation, tdd]

requires:
  - phase: 04-rich-contents-tags-filter
    provides: TagList, ItemDraft.Tags, TagService.EnsureForItem, the ITEM PAGE tag bar and the "Add tag" step (04-07); Style.TagBadge (04-04); TagRules (04-03)
provides:
  - RemoveTagCommand on the ITEM PAGE (one page step "Remove tag '<name>'", no confirmation, the TAG stays in the global set)
  - The badge "x" ItemPage.RemoveTag (Tab stop, focus ring, icon in the badge text color); focus goes to the tag entry when it disappears with its badge
  - ItemEditService.Save validates Tags before any write (TagRules.NameError per name, no case-insensitive duplicates)
  - Tests pinning TagList, TagService.EnsureForItem and the implicit-TAG survival of Undo, Discard and Close
affects: [04-09 tag drag (must never start on the x), 04-11 smoke]

actuals:
  tokens: 30000
  tasks: 2
  commits: 4
commits: 4
plan_head_before: 873431186a0563bea490fe48d9a81caa3b876b72
plan_head_after: f9ad53fdd747474d0a21172146a76793e55fa5a0

tech-stack:
  added: []
  patterns:
    - "A control inside a DataTemplate that must act before its own removal uses a Click handler in the UserControl code-behind: ButtonBase raises Click before it executes the Command, so the focus can be moved to a surviving element first"
    - "A badge control that sits on arbitrary user colors inherits the badge's Foreground (no disc fill of its own), so it stays legible on light and dark TAG colors"

key-files:
  created:
    - tests/Todo2026.Tests/TagListTests.cs
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs
    - src/Todo2026.App/ViewModels/TagBadgeViewModel.cs
    - src/Todo2026.App/Views/TagBarView.xaml
    - src/Todo2026.App/Views/TagBarView.xaml.cs
    - src/Todo2026.App/Resources/Styles/TagBadge.xaml
    - src/Todo2026.App/Resources/Tokens/Tokens.xaml
    - src/Todo2026.Core/Backlog/ItemEditService.cs
    - tests/Todo2026.Tests/ItemPageTagBarTests.cs
    - tests/Todo2026.Tests/ItemEditServiceTests.cs
    - tests/Todo2026.Tests/TagServiceTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs

key-decisions:
  - "The badge x has its own template (Style.TagBadge.RemoveButton) instead of Style.IconButton.CircularSmall, because that style paints a SurfaceRaised disc and a fixed TextPrimary icon: on a dark custom TAG color an icon in the badge text color would vanish on the light disc"
  - "The x always hands the focus to the tag entry on click (not only when it was keyboard-focused), because a mouse click and an Invoke both remove the badge it lives in"
  - "TagList.Move stays clamping an out-of-range target (the 04-07 contract, relied on by the drag in 04-09); the plan text 'an out-of-range index throws' is pinned as clamping instead"

patterns-established:
  - "Save validates every ITEM field in Core before the transaction, in the style of the Phase 3 interval check"

requirements-completed: [ITEM-04, ITEM-03]

duration: 40min
completed: 2026-11-22
---

# Phase 4 Plan 13: Remove TAG from ITEM and Save validation Summary

**Badge "x" removes a TAG from the ITEM PAGE draft as the undoable page step "Remove tag '<name>'", Save refuses duplicate or invalid TAGs before any write, and TagList/EnsureForItem/implicit-TAG survival are pinned by tests.**

## Performance

- **Duration:** about 40 min
- **Completed:** 2026-11-22
- **Tasks:** 2 (tracer + TDD task)
- **Files modified:** 12 (1 created)

## Accomplishments

- ITEM-04 end to end: `RemoveTagCommand(name)` goes through `Edit("Remove tag '<name>'", ...)`, so an equal result is no step; Undo puts the TAG back at its position, Redo removes it again; Ctrl+S stores the shorter list (an empty list is valid); the TAG stays in the global set; no dialog.
- Each badge on the ITEM PAGE tag bar has a circular "x" `ItemPage.RemoveTag` named "Remove tag '<name>'" (tooltip "Remove tag"), a Tab stop between the Description and the entry with the accent focus ring; the click moves the keyboard focus to `ItemPage.TagEntry`.
- `ItemEditService.Save` rejects, before the transaction, a Tags list with a name failing `TagRules.NameError` or the same TAG twice ignoring case ("An ITEM cannot carry the same TAG twice."); nothing is written and the session history is kept (T-4-31).
- New tests pin `TagList` (order-sensitive ordinal equality, KeyOf matching, Move), `TagService.EnsureForItem` (existing TAG, new TAG with an unused palette color, invalid names, no session step) and the survival of an implicit TAG after page Undo and after Close with Discard (P4-11).

## Task Commits

1. **Task 1 tracer RED** - `844f125` (test) RemoveTagCommand stub + 5 failing assertions
2. **Task 1 tracer GREEN** - `771d975` (feat) RemoveTagCommand, badge x, focus rule, style, TabStopTests audit
3. **Task 2 RED** - `86746ae` (test) 6 failing Save-validation cases + characterization tests
4. **Task 2 GREEN** - `f9ad53f` (feat) Tags validation in ItemEditService.Save

## RED / GREEN runs

- **RED 1** (`ItemPageTagBarTests`): 16 run, 5 failed on their planned assertions (tracer remove/Undo/Redo/Save: "Il numero di elementi e diverso"; remove all: expected 0 badges, actual 3; long-name step: "Nothing to undo"; view x button: the three Remove names missing; Tab order: first stop "P..." not "Remove tag 'home'"), 11 passed. The stub only referenced instance state so the project compiled.
- **GREEN 1**: ItemPageTagBarTests, ItemPageTagBarViewTests, ItemPageHistoryTests, TabStopTests, DesignTokenTests, ArchitectureTests, TagBadge*: 66 passed, 0 failed. TabStopTests now also audits a state "ITEM PAGE, TAG added" and requires `ItemPage.RemoveTag` among the Tab stops (every stop must be a real interactive control).
- **RED 2**: TagListTests, TagServiceTests, ItemEditServiceTests, ItemPageTagBarTests, ItemPageCloseTests: 121 run, 6 failed (all in `ItemEditServiceTests`: "Expected exception of exact type ArgumentException but no exception was thrown" for duplicates, invalid names and an over-long name), 115 passed. The TagList, EnsureForItem and implicit-TAG tests are characterization tests of plan 04-07 behavior and were green at once (semantic assessment: expected, they pin existing behavior; only the Save validation was new).
- **GREEN 2**: same filter plus ArchitectureTests: 125 passed, 0 failed.
- **Full suite** (`scripts/verify.ps1`): `VERIFY PASSED`, build 0 warnings 0 errors, **1082 passed, 0 failed, 2 skipped** (baseline 1051/0/2; +31 tests; the 2 skips are the pre-existing `Theme_LoadsAndInterResolves` and `IconStroke_FollowsInheritedForeground`). No focus-dependent test flaked.

## Deviations from Plan

### Auto-fixed / Auto-added

**1. [Rule 2 - Legibility] Dedicated badge "x" style instead of Style.IconButton.CircularSmall**
- **Found during:** Task 1 (XAML)
- **Issue:** `Style.IconButton.CircularSmall` forces a Foreground of TextPrimary and a SurfaceRaised disc. Making the icon follow the badge text color (plan text and human-check) would give a light icon on a light disc for dark custom TAG colors.
- **Fix:** `Style.TagBadge.RemoveButton` in `TagBadge.xaml`: same 28 DIP size (`Size.IconButtonSmall`), no disc, inherited Foreground, a faint hover disc in that color (`Opacity.HoverOverlay`), accent focus ring. Same visual family (circular, 28 DIP), still a Tab stop with the standard ring.
- **Files modified:** src/Todo2026.App/Resources/Styles/TagBadge.xaml
- **Commit:** 771d975

**2. [Rule 3 - Blocking] New token `Inset.PillRemovable` and a `RemoveAutomationName` on TagBadgeViewModel**
- **Found during:** Task 1
- **Issue:** The 28 DIP button inside the standard badge padding would make the badge 36 DIP high; pulling it in with negative margins was rejected by `DesignTokenTests.Spacing_IsFourOrMultipleOfEight` (no negative spacing). A XAML `StringFormat` with quotes for the accessible name was fragile.
- **Fix:** Token `Inset.PillRemovable` (8,0,0,0) applied to the tag-bar badge only (badge height becomes the button's 28 DIP); computed property `TagBadgeViewModel.RemoveAutomationName` ("Remove tag '<name>'"), not part of record equality.
- **Files modified:** src/Todo2026.App/Resources/Tokens/Tokens.xaml, src/Todo2026.App/ViewModels/TagBadgeViewModel.cs, src/Todo2026.App/Views/TagBarView.xaml
- **Commit:** 771d975

**3. [Plan text vs code] TagList.Move out of range**
- The plan behavior says "an out-of-range index throws"; `TagList.Move` (04-07) documents and implements clamping to the list. The test pins the existing, documented clamping (`Move("a", 99)` -> [b, c, a]; `Move("c", -5)` -> [c, a, b]). Changing it to throw would break the drop-at-either-end behavior that plan 04-09 relies on.

**4. [Extra] TabStopTests audit state** - added a "ITEM PAGE, TAG added" state (file not listed in the plan's `files_modified`) so the full-window Tab audit proves the x buttons are real interactive Tab stops.

## Authentication gates

None.

## Known Stubs

None. (The RED-phase `RemoveTag` stub was replaced in `771d975`.)

## Threat Flags

None. The only trust boundary touched (Draft -> ItemEditService.Save, T-4-31) is mitigated and tested; no package was added (T-4-SC).

## Human-check list (end of phase, from Task 2)

Debug build, ITEM PAGE with three TAGs:
1. Each badge shows a small "x" in the badge's text color (no disc), the badge is 28 DIP high.
2. Tab from the Description reaches the badges' "x" buttons in order, then the entry; each shows the accent focus ring.
3. Clicking an "x" (or Enter/Space on a focused one) removes the badge and the caret lands in the entry.
4. Ctrl+Z outside a text field brings the badge back at its position; Ctrl+Y removes it again.
5. Close with Discard after adding a brand new TAG: the TAG is still in the SETTINGS list.
Not run by the agent (no interactive desktop session); the Wpf tests cover keyboard focus, Tab order and removal on the real view.

## Decisions needing spec update (decisions only; `.specs/` NOT edited)

- **SW-3, page part (D-OPEN-5):** the step name "Remove tag '<name>'" (long names shortened to 39 characters + "…", as the add) is listed with plan 04-07's bullet for `ui-ux-specs.md` §2.1; this plan implements it.
- **P4-11:** listed with plan 04-07's bullet (Add TAG to ITEM, Additional Information); this plan proves the Undo and Discard parts by tests.
- **New (refines `ui-ux-specs.md` §2.4 `EditItem.RemoveTag`, "Circular x on each TAG badge in the tag bar"):** the x is a transparent circular 28 DIP button in the badge's own text color, hover = faint disc of that color, focus = accent ring; the tag-bar badge is therefore 28 DIP high (the card/SETTINGS badges keep their padding). Intended diff in §2.4 `EditItem.RemoveTag`: add "In the badge's text color (readable on every TAG color); hover tints it; keyboard focus shows the standard ring. After a removal the keyboard focus moves to the tag entry."
- **New (focus rule, `system-use-cases.md` *Remove TAG from ITEM* Additional Information):** "After a removal by click or key the keyboard focus goes to the tag entry."
- **New (`TagList.Move`):** a target index outside the list is clamped to the ends (no error); relevant for the badge drag spec of 04-09.
- No spec decision for the Save message "An ITEM cannot carry the same TAG twice.": it guards the entity-model §2.1 "No duplicates" invariant.

## Self-Check: PASSED

- Files: `tests/Todo2026.Tests/TagListTests.cs`, `src/Todo2026.App/Views/TagBarView.xaml`, `src/Todo2026.Core/Backlog/ItemEditService.cs` exist; `grep "Remove tag '"` in ItemPageViewModel.Tags.cs, `ItemPage.RemoveTag` in TagBarView.xaml, `same TAG twice` and `TagRules.NameError` in ItemEditService.cs all present.
- Commits `844f125`, `771d975`, `86746ae`, `f9ad53f` are ancestors of HEAD.
- `scripts/verify.ps1`: VERIFY PASSED (1082 passed, 0 failed, 2 skipped).
