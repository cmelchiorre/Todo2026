---
phase: 06-archive-settings-completion
plan: 08
subsystem: ui
tags: [wpf, mvvm, filter, fuzzy-search, archive, segmented-control]

requires:
  - phase: 06-archive-settings-completion
    provides: "06-06 ARCHIVE PAGE with Reopen and the D-14 focus hook (ReopenFocusRequested)"
  - phase: 04
    provides: "FilterQuery, FuzzyScorer, SearchableItem, TagSuggestions, TagSuggestionsViewModel, TagSuggestionPopup, BacklogFilter"
provides:
  - "FilterMatch (Core/Search, internal): WantedKeys, Carries, ScorableTokens, the one TAG-token AND and tokenization rule shared by BACKLOG and ARCHIVE"
  - "ArchiveSort enum, ArchiveMatch record, ArchiveFilter.Evaluate/Apply/HasScorableText/SuggestionNames, ArchiveOrdering.Sort"
  - "ArchivePageViewModel.Filter.cs: FilterText, IsFiltered, HasNoMatches, SortChoice, IsArchiveDateSort, IsRelevanceSort, IsRelevanceAvailable, Suggestions, Apply/Clear/FilterOrComplete/CloseSuggestionsOrClear commands"
  - "ARCHIVE toolbar row: Archive.FilterField, Archive.FilterClear, Archive.FilterSearch, Archive.SortBy (.ArchiveDate, .Relevance), Archive.NoMatch"
  - "Style.Segment / Style.Segments: a reusable segmented toggle built from existing tokens"
affects: [06-09, 06-11, 06-12, 06-13, ARCHIVE export, UI-07 keyboard flows]

actuals:
  tokens: 19700
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Filter evaluation (Evaluate -> scored matches) kept apart from ordering (ArchiveOrdering.Sort), so a sort change re-orders the cached matches without a store read"
    - "Segmented toggle = RadioButtons whose IsTabStop follows IsChecked inside a TabNavigation=Once container; the host handles Left/Right"
    - "A coercing SortChoice setter instead of [ObservableProperty]: Relevance is refused while unavailable"

key-files:
  created:
    - src/Todo2026.Core/Search/FilterMatch.cs
    - src/Todo2026.Core/Archive/ArchiveFilter.cs
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.Filter.cs
    - tests/Todo2026.Tests/ArchiveFilterTests.cs
    - tests/Todo2026.Tests/ArchivePageFilterTests.cs
  modified:
    - src/Todo2026.Core/Search/BacklogFilter.cs
    - src/Todo2026.Core/Archive/ArchiveOrdering.cs
    - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
    - src/Todo2026.App/Views/ArchivePageView.xaml
    - src/Todo2026.App/Views/ArchivePageView.xaml.cs
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - tests/Todo2026.Tests/ArchivePageViewTests.cs

key-decisions:
  - "ArchiveFilter.Evaluate returns ArchiveMatch(Item, Score); the page caches the matches and TAG colors of the last refresh so 4b re-sorts read nothing"
  - "Apply on a blank field also resets the sort to Archive date (2a says it behaves like Clear, and Clear sets Archive date per 5a)"
  - "A read failure while applying or clearing restores the previous query AND sort and keeps the field text (WR-03 lesson)"
  - "A reopened ITEM is dropped from the cached matches, so switching the sort never brings it back"
  - "Archive.SortBy: only the checked segment is a Tab stop (IsTabStop bound to IsChecked) in a TabNavigation=Once container; Left/Right are handled in the view and move focus with the choice; with two segments both arrows go to the other one"
  - "Style.Segment and Style.Segments live in Buttons.xaml (shared styles), not in the page"
  - "D-14 fallback: FilterBox.Focus(), with MoveFocus(First) only if the field cannot take the focus"

patterns-established:
  - "Filter partial per page (BacklogPageViewModel.Filter.cs, ArchivePageViewModel.Filter.cs) sharing Core rules through FilterMatch"

requirements-completed: [ARCH-04]

coverage:
  - id: D1
    description: "The ARCHIVE is filtered by fuzzy free text and #tag tokens (AND, carried names, case and diacritics ignored) and cleared again; a blank field acts as Clear"
    requirement: ARCH-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveFilterTests.cs (FreeText_*, TagTokens_*, ATokenThatIsOnlyAPrefix_*, NoQuery_*, AQueryOfOnlyPunctuation_*)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchivePageFilterTests.cs#ApplyFilter_ShowsTheMatches_ByArchiveDate_AndMarksTheFilterActive, ClearFilter_EmptiesTheField_AndShowsTheWholeArchive, ApplyFilter_OnAnEmptyOrBlankField_*"
        status: pass
    human_judgment: false
  - id: D2
    description: "BACKLOG filter behavior unchanged after extracting FilterMatch"
    requirement: ARCH-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogFilterTests.cs, BacklogFilterViewModelTests.cs, BacklogFilterViewTests.cs (all, unchanged)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Both sorts and their tie-breaks, Relevance enablement (Pitfall 12), 4b re-sort without a store read, 5a/5b/2a resets"
    requirement: ARCH-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveFilterTests.cs#Relevance_*, EqualArchivedDates_WithFreeText_AreOrderedByScore, HasScorableText_NeedsATokenOfFreeText"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchivePageFilterTests.cs#SortChoice_*, Relevance_ReordersTheShownCards_WithoutReadingTheStore, ChoosingRelevance_*, ReApplying_*, Clear_AndApplyingABlankField_*"
        status: pass
    human_judgment: false
  - id: D4
    description: "No-match state with the D-05 texts, distinct from the empty ARCHIVE; refresh failure while clearing keeps text and filter"
    requirement: ARCH-04
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchivePageFilterTests.cs#NoMatch_ShowsTheTwoLineMessage_InPlaceOfTheList, NoMatch_ShowsTheNoMatchState_AndTheFilterStaysActive, EmptyArchive_WithAFilterApplied_*, ClearFilter_WhenTheReadFails_KeepsTheTextAndTheFilter"
        status: pass
    human_judgment: false
  - id: D5
    description: "#-suggestions list existing TAGs and TAG names carried by ARCHIVED ITEMs, once each, global spelling first"
    requirement: ARCH-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchiveFilterTests.cs#SuggestionNames_*; ArchivePageFilterTests.cs#HashSuggestions_*"
        status: pass
    human_judgment: false
  - id: D6
    description: "Filter and sort reset on re-entry; after a Reopen that empties the list focus goes to the filter field (D-14)"
    requirement: ARCH-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchivePageFilterTests.cs#EnteringThePageAgain_StartsWithAnEmptyField_NoFilter_AndArchiveDate"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchivePageViewTests.cs#Reopen_MovesFocusToTheNextCard_ThenToThePreviousOne_ThenToTheFilterField"
        status: pass
    human_judgment: false
  - id: D7
    description: "The real window: '#' then pick a suggestion, Enter, switch to Relevance with the arrows, open a card and close it: filter and sort reset; the segmented toggle reads as one control"
    requirement: ARCH-04
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchivePageFilterTests.cs#SortBy_IsOneTabStop_AndLeftRightSwitchTheSegment, ClickingASegment_*, Enter_Filters_AndEsc_Clears"
        status: pass
    human_judgment: true
    rationale: "Plan's <human-check>: the look of the segmented control, the real popup and the open-and-return navigation in the running app are only partly covered by in-process tests"

duration: 21min
completed: 2026-12-01
status: complete
plan_head_before: a0a63aa1ee9393e4ac8dc28eceaeb61695069109
plan_head_after: b4aef9aa541daf3e964e5e64d071de45655d0f64
---

# Phase 6 Plan 08: ARCHIVE Filter and Sort Summary

**The ARCHIVE PAGE now has the BACKLOG's filter language (fuzzy free text plus `#tag` AND tokens, which also match TAG names that no longer exist) and a two-segment "Archive date | Relevance" sort. Both rest on a shared Core `FilterMatch` rule, and the sort re-orders cached scores without a store read.**

## Performance

- **Duration:** 21 min
- **Started:** 2026-12-01T16:59:52Z
- **Completed:** 2026-12-01T17:21:07Z
- **Tasks:** 2 of 2 (one tracer, one expansion), each RED then GREEN
- **Files modified:** 12 (5 created, 7 modified)

## Accomplishments

- `FilterMatch` (Core/Search) holds the one TAG-token AND rule (`Tag.KeyOf`, ordinal) and the free-text tokenization. `BacklogFilter` now calls it, so its private `Carries` is gone, and every BACKLOG filter test stays green without changes (D-07, arch 1.3).
- `ArchiveFilter.Evaluate` returns `ArchiveMatch(Item, Score)`. Contents are read through `ContentsXaml.ToPlainText`, so links are excluded. `ArchiveOrdering.Sort` implements both sorts and every tie-break of Filter ARCHIVE step 4. `ArchiveFilter.Apply` = Sort(Evaluate).
- The page keeps the matches and colors of the last refresh. A change of `SortChoice` re-orders them without reading the store (4b). Relevance is refused unless the applied query has scorable tokens (Pitfall 12). Re-applying without free text reverts to Archive date (5b). Clear, and Apply on a blank field, reset to Archive date (5a, 2a). A failed read restores query and sort and keeps the field text (WR-03 lesson).
- The `#` suggestions list the existing TAGs and the names carried by ARCHIVED ITEMs, each once (1a).
- Toolbar row (D-01): the filter field with its "x" and search button, and the suggestion popup. Enter and Esc are scoped from `ActionRegistry.ArchiveFilter`/`ArchiveFilterClear`. The `Archive.SortBy` toggle sits on the right. The `Archive.NoMatch` block shows the D-05 texts and collapses the list.
- D-14 is complete: when a Reopen empties the list, the focus goes to the filter field.

## Task Commits

1. **Task 1: Tracer: filter the ARCHIVE by free text and TAG tokens, clear it again**
   - RED `3ddfdb6` (test, with compile-only stubs)
   - GREEN `459fd6b` (feat)
2. **Task 2: The sort toggle, its rules, the suggestions of archived TAG names, reset on re-entry**
   - RED `8adb82a` (test, with compile-only stubs)
   - GREEN `b4aef9a` (feat)

No REFACTOR commits were needed.

## TDD Evidence

- **RED 1:** 21 targets failed: 16 on assertions (stub `Apply` returned the input; the stub commands did nothing), 5 view tests on the missing `Archive.FilterField` / `Archive.NoMatch` elements. Two BACKLOG view tests also failed in that run and passed 18/18 alone (focus flake, no BACKLOG code changed at that point). Semantic assessment: every target failed for the planned reason; no build, load or fixture failure.
- **RED 2:** 9 targets failed, on assertions (no suggestions from carried names, sort not coerced or re-sorted) or on the missing `Archive.SortBy` elements. Four rows passed at RED, and that was expected. Two Relevance-sort Core rows and `HasScorableText` cover code the plan put in Task 1 (action items 2-3). `Reopen_ThenAReSort_DoesNotBringTheCardBack` and `EnteringThePageAgain_*` hold trivially with a plain-property stub. They guard the GREEN cache against regression.
- `gsd_run check tdd-red-evidence` was not used: MSTest's localized console output is not a supported report format, and no JUnit logger package may be added. The assessment above was done by hand from the real runs, as in 06-06.
- **TDD gate:** `test(06-08)` precedes each `feat(06-08)`. Compliant.

## Files Created/Modified

- `src/Todo2026.Core/Search/FilterMatch.cs`: the shared TAG-token and tokenization rule
- `src/Todo2026.Core/Search/BacklogFilter.cs`: now calls FilterMatch; behavior unchanged
- `src/Todo2026.Core/Archive/ArchiveFilter.cs`: `ArchiveSort`, `ArchiveMatch`, Evaluate/Apply/HasScorableText/SuggestionNames
- `src/Todo2026.Core/Archive/ArchiveOrdering.cs`: `Sort(matches, sort, hasText)` added; `Order` unchanged
- `src/Todo2026.App/ViewModels/ArchivePageViewModel.Filter.cs`: filter field, suggestions, sort state, commands
- `src/Todo2026.App/ViewModels/ArchivePageViewModel.cs`: Refresh goes through the filter; Reopen drops the cached match; `HasNoMatches` notified
- `src/Todo2026.App/Views/ArchivePageView.xaml(.cs)`: toolbar row, sort toggle, no-match block, scoped keys, arrow handling, D-14 fallback
- `src/Todo2026.App/Resources/Styles/Buttons.xaml`: `Style.Segment`, `Style.Segments`
- `tests/Todo2026.Tests/ArchiveFilterTests.cs`: 11 Core rows
- `tests/Todo2026.Tests/ArchivePageFilterTests.cs`: 26 page and view rows
- `tests/Todo2026.Tests/ArchivePageViewTests.cs`: the D-14 focus test now expects the filter field

## Decisions Made

See `key-decisions` in the front matter. The ones worth a reviewer's eye:
- Apply on a blank field also resets the sort (2a "behaves like Clear for the list" read together with 5a).
- `SortChoice` is a coercing hand-written property instead of `[ObservableProperty]`. With a generated property, refusing Relevance would need a re-entrant set inside `OnChanged`, which raises PropertyChanged twice.

## Decisions needing spec write-back

For the end-of-phase batch (plan 06-26); specs not edited here:

1. **ui-ux-specs 2.5 / 2.3, ARCHIVE texts (D-05):** the no-match message is "No matching items." with "Change the filter or clear it to see the whole ARCHIVE." Proposed addition next to the empty-ARCHIVE texts:
   ```diff
   + * ARCHIVE PAGE, no match (Filter ARCHIVE 4a): "No matching items." / "Change the filter or clear it to see the whole ARCHIVE."
   ```
2. **ui-ux-specs 2.5 `Archive.SortBy` trigger (D-02):**
   ```diff
   - | Archive.SortBy | ... | Two-segment toggle in the filtering area: Archive date, Relevance |
   + | Archive.SortBy | ... | Two-segment toggle (segmented control) in the filtering area: Archive date, Relevance. Tooltip and automation name "Sort by", no field label. One Tab stop (the chosen segment); Left/Right switch the segment; Relevance is disabled while the applied criteria carry no free text |
   ```
3. **system-use-cases Filter ARCHIVE 2a (refinement, optional):** make explicit that the blank-field Apply also sets the sort to Archive date, as Clear does:
   ```diff
   - * 2a. The filter field is empty or contains only whitespace: <Action:Archive.Filter> behaves like <Action:Archive.Filter:Clear> for the list (see 5a); the field is unchanged.
   + * 2a. The filter field is empty or contains only whitespace: <Action:Archive.Filter> behaves like <Action:Archive.Filter:Clear> for the list and the sort choice (see 5a); the field is unchanged.
   ```
4. **system-use-cases Filter ARCHIVE 4b / Pitfall 12 (refinement, optional):** "free text" for Relevance enablement means free text with at least one letter or digit, so a query of only punctuation leaves Relevance disabled. This matches Filter BACKLOG, where such a query does not rank.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] RED commits include compile-only stubs**
- **Found during:** Task 1 and Task 2 RED
- **Issue:** C# tests that call missing members do not compile, and a build failure is not valid RED. Warnings are errors (CA1822 and others), so the stubs touch instance state.
- **Fix:** minimal stubs (`ArchiveFilter.Apply` returns the input, empty `SuggestionNames`, no-op commands, plain `SortChoice`), replaced in GREEN. Same convention as 06-06.
- **Committed in:** `3ddfdb6`, `8adb82a`

**2. [Rule 2 - Missing Critical] Reopen drops its ITEM from the cached matches**
- **Found during:** Task 2 GREEN
- **Issue:** with a cache for 4b, a re-sort after a Reopen would have put the reopened card back on the list, contradicting "After a Reopen the ITEM leaves the results".
- **Fix:** `ForgetMatch(id)` in `ReopenAsync`; covered by `Reopen_ThenAReSort_DoesNotBringTheCardBack`.
- **Committed in:** `b4aef9a`

**3. [Plan file list] `Buttons.xaml` and `ArchivePageViewTests.cs` were modified though not listed**
- Segment styles belong with the shared button styles. The D-14 focus test change was requested by the 06-06 handoff.

**4. [Plan wording] `SortChoice` is a hand-written property, not `[ObservableProperty]`** (reason under Decisions Made).

---

**Total deviations:** 2 auto-fixed (1 blocking, 1 missing critical) plus 2 minor plan-wording adjustments.
**Impact on plan:** no scope creep; the cache-consistency fix was needed for correctness.

## Issues Encountered

- **Full gate `scripts/verify.ps1` could not print VERIFY PASSED while the two sibling executors were running their suites.** The build passed every time, and 2039 to 2046 of 2052 tests passed. Each of three runs failed a **different** set of 4 to 11 WPF focus/foreground tests, none in ARCHIVE code: ItemPage, KeyboardFlow, dialogs, TagBar, TabStop, BacklogFilterView. Every failed test passed when rerun alone. One exception: `CtrlS_SavesTheTypedTitle_WhileTheFieldHasFocus` failed in one alone-run and passed in the next. `EveryTabStop_StillShowsAnIndicator` and `TabCycle_*` pass alone with the new segments in place. This is the known flake class; the orchestrator should rerun `scripts/verify.ps1` on an idle desktop after the wave merges.
- The plan's Task 1 and Task 2 verify filters both pass (119/119 and 165/165, apart from the focus flakes above, which pass when rerun alone).

## Known Stubs

None. Every RED stub was replaced in its GREEN commit.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- ARCH-04 complete; ROADMAP Phase 6 success criterion 2 (second half) is met, pending the end-of-phase human check (D7).
- Plan 06-09 (focusable cards, UI-07) edits `ArchiveCardView` and `TabStopTests`. The ARCHIVE tab order is now: Undo/Redo, filter field, "x" (only while there is text), search button, then one stop for the sort toggle, then the cards. The sort toggle's one stop is its chosen segment, never the disabled Relevance.
- The Export button (D-01, header right) is not added yet; the toolbar row leaves the header untouched for it.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-12-01*

## Self-Check: PASSED

- Files: FilterMatch.cs, ArchiveFilter.cs, ArchivePageViewModel.Filter.cs, ArchiveFilterTests.cs, ArchivePageFilterTests.cs and this SUMMARY exist.
- Commits: 3ddfdb6, 459fd6b, 8adb82a, b4aef9a are on this branch.
- Acceptance greps: FilterMatch in BacklogFilter = 4, `private static bool Carries` = 0, "No matching items." = 1, Archive.SortBy = 4, SuggestionNames = 1.
- The plan's verify filters pass. The full gate is blocked only by focus flakes that pass when rerun alone (see Issues Encountered).
