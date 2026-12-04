---
phase: 04-rich-contents-tags-filter
plan: 06
subsystem: ui
tags: [wpf, mvvm, filter, tags, backlog, fuzzy-search]

requires:
  - phase: 04-rich-contents-tags-filter
    provides: BacklogFilter / FilterQuery / SearchableItem (04-02), TagBadgeViewModel and Style.TagBadge (04-04), Backlog.Filter registry rows (04-04), ContentsXaml.ToPlainText (04-12)
provides:
  - BacklogPageViewModel.Filter partial (FilterText, applied FilterQuery, ApplyFilter/ClearFilter, IsFiltered, TotalCount, HasNoMatches, HasFilterText)
  - Refresh that reconciles against the whole ordering or the ranked matches, with the TAG colors read once per refresh
  - Filter field with inner "x", circular search button and the no-match panel on the BACKLOG PAGE
  - Colored, inert TAG badges on the BACKLOG cards (BacklogCardViewModel.Badges)
  - Ordering actions locked while filtered (CanExecute and body guard) and hidden grips
affects: [04-14 filter suggestions and reset on leaving the page (builds on FilterBox, FilterText, ApplyFilterCommand, ClearFilterCommand), 04-11 smoke]

actuals:
  tokens: 21000
  tasks: 2
  commits: 4
commits: 4
plan_head_before: 8bf54a12366ed088631d3a98577763d2a40e34ec
plan_head_after: 7b23f49489cdbc0cb70beb75b7224ddc0837037e

tech-stack:
  added: []
  patterns:
    - "Applied query kept apart from the field text, so Enter on a blank field can show the whole BACKLOG and leave the text as it is"
    - "Refresh reconciles Items against a target list (whole ordering or filter result): moved, inserted or removed, never rebuilt"
    - "Registry rows bound on the field with ActionKeyBindings.CreateScoped from the view's DataContextChanged, old bindings removed first"

key-files:
  created:
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.Filter.cs
    - tests/Todo2026.Tests/BacklogFilterViewModelTests.cs
    - tests/Todo2026.Tests/BacklogFilterViewTests.cs
  modified:
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.App/ViewModels/BacklogCardViewModel.cs
    - src/Todo2026.App/Views/BacklogPageView.xaml
    - src/Todo2026.App/Views/BacklogPageView.xaml.cs
    - src/Todo2026.App/Views/BacklogCardView.xaml
    - src/Todo2026.App/Views/BacklogCardView.xaml.cs
    - src/Todo2026.App/Resources/Styles/Card.xaml
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
    - tests/Todo2026.Tests/BacklogCardViewModelTests.cs

key-decisions:
  - "The filter is not live: FilterText is only the typed text; ApplyFilter parses it into a stored FilterQuery that every Refresh re-applies"
  - "IsEmpty means the BACKLOG has no ITEM (TotalCount == 0); a filter with no result is HasNoMatches, shown with its own message"
  - "Both ordering commands have CanExecute = !IsFiltered and also refuse in their body, so a direct Execute while filtered writes nothing"
  - "The grip is Hidden, not Collapsed, while filtered, so the card layout does not shift when a filter is applied or cleared"
  - "A read failure after a filter action restores the previous query and shows the standard refresh-failed notice"
  - "Badge click handling: the Card.Tags ItemsControl marks MouseLeftButtonDown handled (empty area of the badge strip is not hit-testable, so it still bubbles to the card)"

requirements-completed: [BKLG-11, BKLG-13, BKLG-14, STORE-04, UI-05]

coverage:
  - id: F1
    description: "Free text + Enter (or the search button) replaces the list with the ranked matches; typing alone changes nothing; Esc or the x restores the whole BACKLOG; nothing is persisted"
    requirement: BKLG-11
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#ApplyFilter_ShowsTheRankedMatches_AndMarksTheFilterActive"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#Filtering_AndClearing_WriteNothing"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/BacklogFilterViewTests.cs#Typing_IsNotLive_ButEnterFilters"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/BacklogFilterViewTests.cs#EscInTheField_ClearsTheFilter"
        status: pass
    human_judgment: false
  - id: F2
    description: "The Contents are searched as plain text: link captions are not found"
    requirement: STORE-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#ApplyFilter_DoesNotSearchTheCaptionOfAnEmbeddedLink"
        status: pass
    human_judgment: false
  - id: F3
    description: "A blank field shows the whole BACKLOG and leaves the text; an unmatched filter shows 'No matching items.' distinct from the empty-BACKLOG message and stays active"
    requirement: BKLG-14
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#ApplyFilter_OnAnEmptyOrBlankField_ShowsTheWholeBacklog_AndLeavesTheFieldAsItIs"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/BacklogFilterViewTests.cs#ANonMatchingFilter_ShowsTheNoMatchMessage_NotTheEmptyBacklogOne"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/BacklogFilterViewTests.cs#AnEmptyBacklog_ShowsItsOwnMessage_EvenWithAFilterApplied"
        status: pass
    human_judgment: false
  - id: F4
    description: "#tag tokens filter by TAG (case-insensitive, all must match, alone or with text); an unknown token matches nothing and creates nothing"
    requirement: BKLG-11
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#TagToken_FiltersByTag_IgnoringCase"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#TwoTagTokens_NeedBothTags"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#TagToken_WithFreeText_NarrowsThenRanks"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#UnknownTagToken_MatchesNothing_AndCreatesNothing"
        status: pass
    human_judgment: false
  - id: F5
    description: "While filtered: Default order and MoveItem are disabled and refuse a direct Execute, grips are hidden; Status toggle keeps the result position; Archive removes the card from the results; every refresh re-applies the query"
    requirement: BKLG-13
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#WhileFiltered_OrderingActionsAreDisabled_AndTheGripIsHidden_AndClearRestoresThem"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#WhileFiltered_AMoveOrDefaultOrderThatIsExecutedAnyway_WritesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#ToggleStatus_OfAFilteredCard_KeepsItInTheResults_AtTheSameIndex"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#Archive_OfAFilteredCard_RemovesItFromTheResults_AndTheFilterStaysActive"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#EveryRefresh_ReAppliesTheStoredQuery_SoTheResultsFollowTheData"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/BacklogFilterViewTests.cs#WhileFiltered_TheGripsAreHidden_AndDefaultOrderIsDisabled"
        status: pass
    human_judgment: false
  - id: F6
    description: "Card badges show the TAG color (matched by Tag.KeyOf, neutral when unknown, new color after a recolor and refresh) with readable text; a double-click on a badge does not open the ITEM PAGE"
    requirement: UI-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#CardBadges_CarryTheTagColors_MatchedIgnoringCase_AndNeutralWhenThereIsNoTag"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterViewModelTests.cs#CardBadges_FollowATagRecolor_AfterARefresh"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/BacklogFilterViewTests.cs#CardBadges_ShowTheTagColor_WithReadableText_AndNeutralForAnUnknownName"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/BacklogFilterViewTests.cs#DoubleClickOnATagBadge_DoesNotOpenTheItem"
        status: pass
    human_judgment: false
  - id: F7
    description: "Visual result in the running app: the filter field left of 'Default order', rounded white with the prompt, a small x inside it once text is typed, a round search button after it; grips hidden and 'Default order' greyed while filtered; colored readable card badges"
    verification: []
    human_judgment: true
    rationale: "Look and feel of the toolbar row and the badges needs eyes on a Debug build (task 2 human-check)"

duration: 38min
completed: 2026-11-20
status: complete
---

# Phase 4 Plan 06: BACKLOG filter and TAG badges Summary

**A not-live BACKLOG filter (free text ranked over the Core scorer and the Contents plain text, `#tag` AND tokens, "x"/Esc/Enter keys from the registry rows, a distinct no-match message), colored inert TAG badges on the cards, and Default order, move and grips locked while filtered results are shown.**

## Performance

- **Duration:** about 38 min
- **Tasks:** 2 (tracer + 1 TDD task)
- **Files modified:** 13 (3 created, 10 modified)

## Accomplishments

- Tracer: on the real `BacklogPageView`, text in `Backlog.Filter` changes nothing until Enter or `Backlog.FilterSearch`; the list becomes the ranked matches over `SearchableItem.From(item, ContentsXaml.ToPlainText(item.Contents))`; `Backlog.FilterClear` (visible only while the field has text) and Esc empty the field and restore the full BACKLOG; the store snapshot is identical before and after every filter action.
- `IsEmpty` now means "the BACKLOG has no ITEM"; a filter without a result shows `Backlog.NoMatches` ("No matching items." plus the hint) and never the empty-BACKLOG message.
- `Refresh` reads the BACKLOG once, picks the target (whole ordering or `BacklogFilter.Apply` result), reads the TAG colors once (`TagService.GetAllSorted`, keyed by `Tag.KeyOf`) and reconciles the cards. Cards are never rebuilt: moved, inserted, removed; badge lists are replaced only when they differ.
- Card badges are `TagBadgeViewModel` rendered in `Style.TagBadge` (`Card.TagBadge` TextBlock with Name and ItemStatus = color or "neutral"); the obsolete lavender `Style.Card.TagBadge` is gone. Text contrast of every tested badge is at least 4.5:1.
- A click or double-click on a badge is handled on the `Card.Tags` ItemsControl; the test fails when the handler is flipped to `false` (checked), so it is not vacuous.
- `ApplyDefaultOrderCommand` and `MoveItemCommand` have `CanExecute = !IsFiltered`, re-evaluated when the filter changes, and their bodies refuse as well; cards expose `IsGripVisible` and the Thumb is `Hidden` (layout unchanged) while filtered.

## Task Commits

1. **Task 1 RED: failing filter tests (with API-surface stub)** - `e19a6b0` (test)
2. **Task 1 GREEN: filter field, ranked results, clear, no-match message** - `08111f3` (feat)
3. **Task 2 RED: failing badge, #tag and filtered-state tests (Badges/IsGripVisible stub)** - `effb7d6` (test)
4. **Task 2 GREEN: colored inert badges, ordering locked while filtered** - `7b23f49` (feat)

**Plan metadata:** committed with this SUMMARY (docs).

## RED / GREEN runs

- **Task 1 RED (`e19a6b0`):** 10 failing of 15 (`BacklogFilterViewModelTests` + `BacklogFilterViewTests`). View tests failed with `No TextBox with automation id 'Backlog.Filter' in the visual tree` (the field does not exist yet); view-model tests failed on the planned assertions (stub commands do nothing: Items unchanged, `IsFiltered` false). The 5 that passed in RED are the "nothing changes" cases (typing is not live, an empty BACKLOG has no no-match message, nothing written). Semantic assessment: every failure is the tracer behavior; the compile-only stub (`FilterText`, two no-op commands, `TagService` constructor parameter) was in the RED commit. GREEN: 59 passed (the two new classes plus `BacklogPageViewModelTests` and `BacklogPageViewTests`).
- **Task 2 RED (`effb7d6`):** 8 failing of 35 (`BacklogFilterViewModelTests`, `BacklogFilterViewTests`, `BacklogCardViewModelTests`): badges empty (stub `Badges` returns `[]`), ordering commands still enabled, grips visible, the badge view tests found no `Card.TagBadge`, the double-click test found no badge, and `Tags_AreListed_WhenPresent` (renamed to read `Badges`). Semantic assessment: all on planned assertions; `#tag` filtering tests passed already because plan 04-02 plus the Task 1 `Match` implement it (they pin the behavior end to end on the page). GREEN: 131 passed in the plan's Task 2 filter plus `BacklogPage*`.
- **Plan verification:** `scripts/verify.ps1` prints `VERIFY PASSED` (953 passed, 2 skipped, 0 failed, 0 warnings).

## Files Created/Modified

- `src/Todo2026.App/ViewModels/BacklogPageViewModel.Filter.cs` - filter state, commands, `Match` over `ContentsXaml.ToPlainText`
- `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs` - `TagService` parameter, `TotalCount`-based `IsEmpty`, `Refresh`/`Reconcile` over a target, gating of the two ordering commands
- `src/Todo2026.App/ViewModels/BacklogCardViewModel.cs` - `Badges`, `HasTags`, `IsGripVisible`, `Update(item, colors)`
- `src/Todo2026.App/Views/BacklogPageView.xaml(.cs)` - filter field, "x", search button, no-match panel, registry key bindings
- `src/Todo2026.App/Views/BacklogCardView.xaml(.cs)` - badge template, inert badge handler, hidden grip trigger
- `src/Todo2026.App/Resources/Styles/Card.xaml` - removed the lavender-only card badge style
- `tests/Todo2026.Tests/BacklogFilterViewModelTests.cs`, `BacklogFilterViewTests.cs` (new); `Support/BacklogFixture.cs`, `BacklogPageViewModelTests.cs`, `BacklogCardViewModelTests.cs` (adapted)

## Decisions Made

- See key-decisions. Registry field names actually created by plan 04-04 are `ActionRegistry.BacklogFilter` (Enter) and `ActionRegistry.BacklogFilterClear` (Esc), not the `BacklogApplyFilter`/`BacklogClearFilter` the plan text guessed.
- The "x" overlay uses `Margin.Badge` (token, 8 px right inset) because the plan lists no new token; the field's right padding is not enlarged, so a very long query can run under the "x". Candidate for a later polish with a dedicated inset token.
- The page has no `NoMatches`/`Backlog.EmptyState` clash: both panels bind distinct properties (`HasNoMatches`, `IsEmpty`).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Compile-only stubs in the two RED commits**
- **Found during:** Task 1 and Task 2 (RED)
- **Issue:** the tests reference `FilterText`/`ApplyFilterCommand`/`ClearFilterCommand` and `Badges`/`IsGripVisible`, which the plan assigns to the GREEN step; without them RED is a compile error, not a valid RED. The analyzer set (CA1822) also rejects instance members that touch no instance data, so the stubs touch `_tags`/`Id`.
- **Fix:** the minimal API surface in each RED commit, replaced by the implementation in the GREEN commit.
- **Committed in:** `e19a6b0`, `effb7d6`

**2. [Rule 3 - Blocking] Two test files outside `files_modified` adapted to the new constructor and the renamed property**
- **Issue:** `BacklogPageViewModelTests.PageWithFailingReads` constructs the page directly (now needs `TagService`); `BacklogCardViewModelTests.Tags_AreListed_WhenPresent` read the removed `Tags` list (the plan replaces it by `Badges`).
- **Fix:** pass `fixture.TagService`; read `Badges.Select(b => b.Name)`.
- **Committed in:** `e19a6b0`, `effb7d6`

**3. [Rule 1 - Bug (test)] Analyzer CA1861 in the new tests** - constant arrays moved to static readonly fields.

---

**Total deviations:** 3 auto-fixed (2 blocking, 1 test-only). **Impact on plan:** none on behavior or must_haves.

## Issues Encountered

- The worktree shell guard refused compound commands that mix `git` with other tools or a here-document `python`; multi-line edits were done with Edit/Write and a scratchpad script instead. No effect on the result.
- No desktop flake seen in the full run; no `testhost` process left behind.

## Known Stubs

None. (The two RED stubs were replaced in their GREEN commits.)

## Decisions needing spec write-back

Nothing under `.specs/` was edited. The USER confirms these in the orchestrator's batch.

- **P4-05 (SC-4, card TAG badges):** `ui-ux-specs.md` section 2.3, `Backlog.OpenEditItem` row or Rules:
  ```diff
  + A TAG badge on a card has no action: clicking it does nothing and never opens the ITEM PAGE.
  ```
- **P4-09 (no-match text):** `ui-ux-specs.md` section 2.3 Rules:
  ```diff
  + The no-match message reads "No matching items." with "Change the filter or clear it to see the whole BACKLOG."
  ```
- **Filter layout:** `ui-ux-specs.md` section 2.3:
  ```diff
  + The filter field occupies the left of the toolbar row, with its clear "x" inside the field and the circular search button (magnifying-glass) after it.
  ```
- **Grip while filtered (refinement, new):** `ui-ux-specs.md` section 2.3, `Backlog.MoveItem` Rules: "While filtered results are shown the grip handles are hidden; the cards keep their layout (the handles are invisible, not removed)."
- **Failed read after a filter action (refinement, new):** `system-use-cases.md` *Filter BACKLOG*, Additional Information: "If the BACKLOG cannot be read when the filter is applied, a notice is shown and the previous list and the previous filter stay."
- **Esc with an empty field (observation, no change proposed):** the `Backlog.Filter:Clear` row binds Esc in the field whether or not the field has text; with an empty, unfiltered field it does nothing. Plan 04-14 refines Esc with an open suggestion list.

## Threat Flags

None beyond the plan's register: T-4-17 (not live; Enter only), T-4-18 (both ordering commands disabled and refusing in the body, store snapshot test, grips hidden), T-4-19 (only `ContentsXaml.ToPlainText` reads Contents for the filter; no FlowDocument parse) are mitigated and tested. T-4-SC: no package added.

## Next Phase Readiness

- Plan 04-14 builds on `FilterBox` (`x:Name`), `FilterText`, `ApplyFilterCommand`, `ClearFilterCommand`, and the `_filterBindings` in `BacklogPageView.xaml.cs` (rebind the same two registry rows to suggestion-aware commands); the reset on leaving the page and the re-evaluation proof after Undo/Redo are its scope (`OnHistoryApplied` already goes through `Refresh`, which re-applies the stored query).
- Human check (end-of-phase UAT, Task 2 `<human-check>`): Debug build, BACKLOG with tagged ITEMs: the filter field sits left of "Default order", rounded white with the prompt "Filter by text or #tag", a small "x" inside it once text is typed and a round search button after it; filtered results hide the grip handles and grey out "Default order"; "No matching items." appears for a nonsense query; card badges are colored with readable text.

## Self-Check: PASSED

- Files exist: `BacklogPageViewModel.Filter.cs`, `BacklogFilterViewModelTests.cs`, `BacklogFilterViewTests.cs`, and the modified sources.
- Commits `e19a6b0`, `08111f3`, `effb7d6`, `7b23f49` are on the branch; `git rev-list --count 8bf54a1..HEAD` = 4 before this SUMMARY.
- Acceptance greps: `ContentsXaml.ToPlainText` in the Filter partial 1; `Backlog.Filter"`, `Backlog.FilterClear`, `Backlog.FilterSearch`, `Backlog.NoMatches` in the page XAML 4; `CreateScoped` in the page code-behind 2; `Style.TagBadge` in the card XAML 1; `Style.Card.TagBadge` in Card.xaml 0; `IsGripVisible` in the card XAML 1.
- `scripts/verify.ps1`: `VERIFY PASSED` (953 passed, 2 skipped).

---
*Phase: 04-rich-contents-tags-filter*
*Completed: 2026-11-20*
