---
phase: 06-archive-settings-completion
plan: 22
subsystem: ui-accessibility
tags: [wpf, ui-automation, accessibility, d-29]
requires: [06-16, 06-17, 06-18, 06-19, 06-20]
provides:
  - AutomationRefresh attached behavior (IsEnabled on ItemsControl)
  - Item names for UI Automation on seven dynamic lists
affects: [06-25 keyboard-audit smoke]
tech-stack:
  added: []
  patterns:
    - "ItemContainerStyle setter binds AutomationProperties.Name on the ContentPresenter container"
    - "Attached behavior drops the automation children cache after the items change (Loaded priority)"
key-files:
  created:
    - src/Todo2026.App/Views/AutomationRefresh.cs
    - tests/Todo2026.Tests/AutomationNameTests.cs
  modified:
    - src/Todo2026.App/Views/TagBarView.xaml
    - src/Todo2026.App/Views/LinksView.xaml
    - src/Todo2026.App/Views/SettingsPageView.xaml
    - src/Todo2026.App/Views/BacklogPageView.xaml
    - src/Todo2026.App/Views/ArchivePageView.xaml
    - src/Todo2026.App/Views/BacklogCardView.xaml
    - src/Todo2026.App/Views/ArchiveCardView.xaml
key-decisions:
  - "Name comes from an ItemContainerStyle setter on the container (ContentPresenter), bound to the existing view-model property; no view model and no ToString was touched"
  - "AutomationRefresh subscribes to the control's own Items collection (covers collection changes and ItemsSource swaps) and uses UIElementAutomationPeer.FromElement, so no peer is created for a client that never asked"
requirements-completed: [UI-07, ARCH-01]
duration: 40 min
completed: 2026-12-02
status: complete
commits: 4
plan_head_before: 91af658a11782125aa903b15d3e3a08d7c0ae54a
plan_head_after: b7e92b352d77806f08aa617998f6b34dfdc8f67c
actuals:
  tokens: 6000
  tasks: 2
  commits: 4
---

# Phase 6 Plan 22: Item names and fresh children for dynamic lists Summary

One attached behavior (`AutomationRefresh.IsEnabled`) plus one item-container name setter per list make every dynamic list of the app announce its items by their own name (TAG name, LINK caption, ITEM Title) and show a new item to UI Automation at once.

## What was built

- `Views/AutomationRefresh.cs`: attached `IsEnabled` (bool) for `ItemsControl`. It listens to the control's `Items` collection changes and, once per burst, at dispatcher priority Loaded calls `ResetChildrenCache()` on the existing peer (`UIElementAutomationPeer.FromElement`, never created for the purpose). The subscription lives on the collection the control owns and is removed when `IsEnabled` is cleared.
- Item container name setters (`AutomationProperties.Name` bound to the item's name property) and `AutomationRefresh.IsEnabled="True"` on: `ItemPage.Tags` (TagBarView), `ItemPage.LinkRows` (LinksView, caption), `Settings.Tags` (TAG name), `Backlog.Items` (Title), `Archive.Cards` (Title; recycling virtualization untouched, the setter is a binding so recycled containers take the new name), and the badge `ItemsControl` of `BacklogCardView` and `ArchiveCardView` (TAG name).
- `AutomationNameTests` (8 Wpf cases, all through automation peers): tag-bar badges named and fresh after add and remove (tracer); LINK rows by caption incl. new row and edited caption; SETTINGS TAG list names in list order, restored and undone TAG; BACKLOG cards by Title incl. created and archived; ARCHIVE realized cards by Title (total counted on view-model items, Pitfall 24); badge rows of both card types.

## Task commits

| Task | Commit | Description |
| ---- | ------ | ----------- |
| 1 RED | 564b9f3 | failing test: tag-bar badge names and fresh children |
| 1 GREEN | faa8911 | AutomationRefresh and the tag bar container style |
| 2 RED | bf3b6e8 | failing tests: LINK, SETTINGS TAG, cards, card badges |
| 2 GREEN | b7e92b3 | container styles on the six remaining views |

Tracer gate: the tracer `<verify>` (filter `AutomationName|ItemPageTagBar|DesignToken`, 48 tests) passed before expansion. The behavior is demonstrably necessary: with `IsEnabled="False"` the tracer test fails with the stale children `[home | work]` after the add.

## Verification

- Task 1 and Task 2 filters: 48 and 135 tests passed. The Task 2 filter had one failure on its first run (`HoverShadow_IsHiddenUntilTheCardIsHovered...`, WPF mouse/foreground flake); it passed alone and in a full rerun of the filter.
- Acceptance criteria: `ResetChildrenCache` count 1 in AutomationRefresh.cs; `AutomationRefresh.IsEnabled` count 1 in each of the seven XAML files.
- `scripts/verify.ps1`: first run FAILED (10 tests), second full-suite run FAILED (14 tests), third run `VERIFY PASSED` (2293 passed, 2 skipped, 0 failed). All failures of the failing runs were WPF keyboard-focus or mouse tests (`IsKeyboardFocused`, popup, drag, selector) in TagBar, ItemPage focus, filter and drag suites, which changed from run to run, and each passed on rerun. To rule out a regression, the same four intermittent tests were run 4 times against an untouched export of the base commit 91af658 (git archive in the scratchpad): they failed intermittently there too (ClickingASuggestion, Esc_WithTheListOpen, Tab_AfterTextThatAddsNothing), so the flake exists without this plan's changes. Failed output was captured in the scratchpad (`full1.txt`, `verify2.txt`).

## Deviations from Plan

None - plan executed exactly as written. Two corrections to the plan's behavior rows were made in my own tests (not a code deviation): a created BACKLOG ITEM appears first in the list (new ITEMs go to the top), and the SETTINGS "created TAG shows at once" case is exercised through History Redo/Undo of the creation because the page refreshes on commands and history events, not on direct service calls.

## Known Stubs

None.

## Threat Flags

None. T-06-52 accepted as planned (names are the texts already on screen); no package added (T-06-SC).

## Decisions needing spec write-back

Not written (specs are normative and never edited by this plan):

- ui-ux-specs 1.10 (new sentence, D-29): "Every item of a list (TAG badge, LINK row, card, TAG in the SETTINGS list) is exposed to assistive technology with its own name (TAG name, LINK caption, ITEM Title); a list announces new items at once."

## Self-Check: PASSED

- FOUND: src/Todo2026.App/Views/AutomationRefresh.cs, tests/Todo2026.Tests/AutomationNameTests.cs
- FOUND commits: 564b9f3, faa8911, bf3b6e8, b7e92b3 (all ancestors of HEAD)
- No automation id changed; no Tab stop added; STATE.md, ROADMAP.md and .specs/ untouched; `.claude/settings.local.json` not staged.
