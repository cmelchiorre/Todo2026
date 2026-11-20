---
phase: 04-rich-contents-tags-filter
plan: 07
subsystem: ui
tags: [wpf, mvvm, tags, tag-bar, item-page, draft, page-history, suggestions]

requires:
  - phase: 04-rich-contents-tags-filter
    provides: TagService, TagColors.PickUnused, TagRules (04-03, 04-04); Style.TagBadge and TagBadgeViewModel (04-04); TagSuggestionsViewModel and TagSuggestionPopup (04-14); Contents visit and link steps in the page history (04-01, 04-08)
provides:
  - TagList (ordered, ordinal sequence equality; Contains, Add, Remove, Move by Tag.KeyOf) and ItemDraft.Tags, written by Save
  - TagService.EnsureForItem (existing TAG or a new one with an unused random color, one transaction, no history step) and a seedable Random
  - The ITEM PAGE tag bar (TagBarView): badges, the entry ItemPage.TagEntry, the shared suggestion popup, the TagRules hint
  - Page step "Add tag '<name>'"; Undo/Redo restore the draft and leave the TAG in the global set
  - Esc order in the tag bar (list, entry, page Close) and the entry's own native undo
  - Plan 04-13 (removal, Discard/Close proofs, Save validation) and plan 04-09 (drag) can build on ItemDraft.Tags, TagList.Remove/Move and the badge area
affects: [04-09 tag drag, 04-13 tag removal and Save validation, 04-11 smoke]

actuals:
  tokens: 36000
  tasks: 2
  commits: 5
commits: 5
plan_head_before: 8899017b86c35fa54b3a89fc37fff6a5a6df527c
plan_head_after: ff23ab744182f5763eab09d91648c9fb4df8e599

tech-stack:
  added: []
  patterns:
    - "A key binding whose ICommand cannot execute is still HANDLED by WPF: the Esc binding of the tag entry is on the entry only while CancelTagEntryCommand can execute (re-synced on CanExecuteChanged), so Esc on an empty entry bubbles to the page's Close"
    - "Tag entry has no text visit in the page history: the typed text is not in the draft until a terminator adds it; only IsTagEntryFocused routes the undo shortcuts to the entry"
    - "Whitespace in pasted text is handled in a paste handler that cancels the paste and hands the resulting text to the view model (no re-entrant source update from a TextChanged binding)"

key-files:
  created:
    - src/Todo2026.Core/Backlog/TagList.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs
    - src/Todo2026.App/Views/TagBarView.xaml
    - src/Todo2026.App/Views/TagBarView.xaml.cs
    - tests/Todo2026.Tests/ItemPageTagBarTests.cs
    - tests/Todo2026.Tests/ItemPageTagBarViewTests.cs
  modified:
    - src/Todo2026.Core/Backlog/ItemDraft.cs
    - src/Todo2026.Core/Tags/TagService.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs
    - src/Todo2026.App/Views/ItemPageView.xaml
    - src/Todo2026.App/CompositionRoot.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/ItemPageViewTests.cs

key-decisions:
  - "Suggestions list every TAG, including ones already on the ITEM; adding one that is already there is no change and no step"
  - "A lone '#' lists every TAG; an entry with whitespace in it (a paste) has no list"
  - "The tag bar is a vertical stack: wrapping badges, then the full-width entry, then the hint; the entry is the one Tab stop"
  - "An invalid piece stops a multi-name commit: the names before it are in, it and the rest stay in the entry with the TagRules message"
  - "A store failure while creating a TAG shows one notice 'The TAG could not be created' and leaves the draft and the entry unchanged"
  - "Step names shorten a TAG name longer than 40 characters to 39 plus an ellipsis (same rule as the session steps; StepNames is internal to Core, so the App repeats the one-liner)"

requirements-completed: [ITEM-03, UI-05]

coverage:
  - id: S1
    description: "Typing #errands and a terminator in the tag bar creates the TAG with a color no TAG uses, shows its colored badge at the end, empties the entry; the TAG is no session step; Ctrl+S stores Tags [errands] and the BACKLOG card shows the badge"
    requirement: ITEM-03
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageTagBarTests.cs#TypingAnUnknownName_CreatesTheTagWithAnUnusedColor_ShowsItsBadge_AndSaveStoresItOnTheItem"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageTagBarTests.cs#TheTagBar_SitsBetweenDescriptionAndContents_AndSpaceInTheEntryAddsTheTag"
        status: pass
    human_judgment: false
  - id: S2
    description: "Tab, Enter and Space end the name; an existing TAG is added under its own name creating nothing; a TAG already on the ITEM adds nothing; a lone # adds nothing and the entry stays; a name without # is taken as if # had been typed; pasted whitespace ends each name"
    requirement: ITEM-03
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageTagBarTests.cs#ATagThatExists_IsAddedUnderItsOwnName_AndAddingItAgainChangesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageTagBarTests.cs#ALoneHash_AddsNothingAndStaysInTheEntry_AndANameWithoutHash_IsTakenAsIfItHadOne"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageTagBarTests.cs#PastedText_WithWhitespace_AddsEachCompletePiece_InOrder_AndKeepsTheUnfinishedOne"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageTagBarViewTests.cs#Enter_AddsTheTypedName_AndTheEntryKeepsTheFocus"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageTagBarViewTests.cs#Tab_WithText_IsATerminatorAndKeepsTheFocus_WithAnEmptyEntryItMovesTheFocusAsUsual"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageTagBarViewTests.cs#PastedTextWithWhitespace_AddsEachPiece_ThroughTheViewsPasteHandler"
        status: pass
    human_judgment: false
  - id: S3
    description: "Suggestions of TAGs starting with the typed letters in the shared popup; Down/Up move the highlight only while it is open; Enter on the highlight or a click adds that TAG and the entry keeps the focus; first Esc closes the list, next cancels the entry, Esc on an empty entry closes the page"
    requirement: ITEM-03
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageTagBarTests.cs#Suggestions_ListTheTagsThatStartWithTheLetters_DownThenEnterAddsTheHighlighted_AClickAddsThatOne"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageTagBarTests.cs#Esc_ClosesTheListFirst_ThenClearsTheEntry_AndIsUnavailableOnAnEmptyEntry"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageTagBarViewTests.cs#Typing_OpensTheSharedPopup_DownThenEnterAddsTheHighlighted_AClickAddsThatOne_AndFocusStaysInTheEntry"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageTagBarViewTests.cs#Esc_ClosesTheList_ThenCancelsTheEntry_ThenClosesThePage"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageTagBarViewTests.cs#UpAndDown_AreLeftAloneWhileNoListIsOpen"
        status: pass
    human_judgment: false
  - id: S4
    description: "Adding is the page step 'Add tag <name>'; Undo/Redo restore the draft; the implicit creation is no session step and the TAG stays after an Undo; Ctrl+Z in the focused entry acts on the entry only"
    requirement: ITEM-03
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageTagBarTests.cs#UndoOfTheAdd_RestoresTheDraft_AndLeavesTheTagInTheGlobalSet_RedoAddsItAgain"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageTagBarTests.cs#WithTheEntryFocused_TheUndoShortcutIsTheEntrysOwn_AndTheDraftIsLeftAlone"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageTagBarViewTests.cs#TheUndoShortcut_WithTheEntryFocused_UndoesTheTypingOnly"
        status: pass
    human_judgment: false
  - id: S5
    description: "An invalid name (control character, over 100 characters) is not added; the TagRules message shows under the bar until the entry changes"
    requirement: ITEM-03
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageTagBarTests.cs#AnInvalidName_IsNotAdded_ShowsTheRulesMessage_UntilTheEntryChanges"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageTagBarViewTests.cs#AnInvalidName_ShowsTheRulesMessageUnderTheBar_UntilTheEntryChanges"
        status: pass
    human_judgment: false
  - id: S6
    description: "Badges use Style.TagBadge with the TAG color and readable text in the tag bar (UI-05); the look of the bar, the wrapping of many badges and the popup under the entry in the running app"
    requirement: UI-05
    verification: []
    human_judgment: true
    rationale: "Visual result needs eyes on a Debug build (Task 2 human-check). The badge style and its converters are covered by plan 04-04's rendering tests; here only the binding to the shared style is shown by the tracer test (badge text and ItemStatus)."

duration: about 1 h
completed: 2026-11-20
status: complete
---

# Phase 4 Plan 07: ITEM PAGE tag bar Summary

**TAGs on the ITEM PAGE: a `#name` entry between Description and Contents that creates unknown TAGs with an unused random color, shows Style.TagBadge badges, suggests existing TAGs through the shared popup, adds each name as the page step "Add tag '<name>'" and saves the order with `ItemDraft.Tags` (a new `TagList` with sequence equality).**

## Performance

- **Tasks:** 2 (tracer + 1 TDD task)
- **Files:** 14 (6 created, 8 modified)
- **Commits (before this SUMMARY):** 5
- **Verification:** `scripts/verify.ps1` prints `VERIFY PASSED` (1051 passed, 2 skipped, 0 failed; baseline of plan 04-14: 1033 passed, 2 skipped). No `testhost` process left behind.

## Accomplishments

- Tracer: with the TAG "Work" in the store, typing `#errands` and Space in the real `ItemPageView` creates the TAG with a color no other TAG uses (seeded `Random`), appends a badge, empties the entry; the session history count does not change; Ctrl+S (`TrySave`) stores `Tags [errands]` with LastModifiedDate today; a new BACKLOG page shows the card badge in the TAG's color.
- `TagList`: ordered, immutable, `IEquatable`, ordinal order-sensitive equality; `Contains`, `Add`, `Remove`, `Move(name, targetIndex)` match by `Tag.KeyOf` and return the same instance when nothing changes. `ItemDraft.Tags` is an init property built by `From` and written by `ApplyTo` (`item.Tags = [.. Tags.Names]`).
- `TagService.EnsureForItem`: validates with `TagRules` before any write (T-4-20), returns the existing TAG (ignoring case) or inserts a new one with `TagColors.PickUnused` in one transaction, pushes no history step (P4-11). An optional `Random? random = null` constructor parameter lets tests seed colors; DI keeps working with the default.
- Entry rules: Space, Tab (with text, no Shift) and Enter end a name; an empty or `#`-only name adds nothing and the entry stays; a name without `#` is taken as if `#` had been typed; whitespace in pasted text ends each name (paste cancelled and handed to the view model, an unfinished last piece stays); a TAG already on the ITEM is no change and no step but still empties the entry; an invalid name stays in the entry with the `TagRules` message under the bar until the entry changes.
- Suggestions reuse `TagSuggestionsViewModel` and `TagSuggestionPopup` unchanged: fed on every entry change (prefix = entry minus one `#`), Up/Down only while open, Enter on the highlight or a click goes through the same add path.
- Esc: list open, close it; text present, clear the entry; empty entry, the Esc binding is not on the entry at all, so the page's Close runs (the Esc-order test in the real window passes through all three states).
- `IsTextFieldFocused` is true while the entry has focus (`IsTagEntryFocused`), so the shared undo shortcuts reach the entry's own undo and the page history stays untouched; the native undo of the entry is emptied when it loses focus, after a page Undo/Redo and after Save.

## Task Commits

1. **Task 1 RED: failing tracer tests (TagList, ItemDraft.Tags and constructor parameters land with them)** - `9710626` (test)
2. **Task 1 GREEN: TAGs from the ITEM PAGE tag bar** - `8d71463` (feat)
3. **Task 2 RED: failing tests for the entry rules** - `3ae2014` (test)
4. **Task 2 GREEN: the tag bar entry rules** - `f041c03` (feat)
5. **Existing page-column test accepts the collapsed tag-bar hint** - `ff23ab7` (test)

**Plan metadata:** committed with this SUMMARY (docs).

## RED / GREEN runs

- **Task 1 RED (`9710626`):** 2 failing of 2 (`ItemPageTagBarTests`): the tracer VM test failed on "The TAG was not created." (the skeleton `CommitTagEntry` does nothing) and the real-view test failed because no `ItemPage.TagEntry` exists in the visual tree. Semantic assessment: both are the planned absence of the behavior; neither is a compile, fixture or setup fault. `gsd_run check tdd-red-evidence` was not run: MSTest console output is not one of its supported report formats (same as plans 04-02 and 04-14), so the semantic assessment is the evidence. GREEN: the six filter classes of the plan (`ItemPageTagBarTests`, `ItemDraftTests`, `ItemPageViewModelTests`, `ItemPageViewTests`, `CompositionRootTests`, `ArchitectureTests`): 85 passed. Tracer gate re-run: same filter green, expansion started.
- **Task 2 RED (`3ae2014`):** 6 failing of 10 in `ItemPageTagBarTests` (existing TAG added under its own name, suggestions open, Esc unavailable on an empty entry, invalid-name hint, paste, entry-focused undo shortcut; each on its planned assertion) and 7 failing of 8 in `ItemPageTagBarViewTests` (Enter, Tab, popup, hint, paste handler, native undo, Esc order; each on its planned assertion; all passed their keyboard-focus precondition `entry.IsKeyboardFocused`, so the failures are the missing behavior and not an inactive desktop). The 4 that passed on arrival in `ItemPageTagBarTests` are the two Task 1 tests, the lone-`#`/name-without-`#` case (the Task 1 `CommitTagEntry` already behaves so) and the Undo/Redo of the add (the Task 1 `Edit` path); they are characterization tests of behavior the plan requires, recorded as such; the one passing view test is `UpAndDown_AreLeftAloneWhileNoListIsOpen` (true before the list existed). GREEN: 17 of 18, then the Esc-order test led to the finding below; after the fix the plan's Task 2 filter (`ItemPageTagBarTests`, `ItemPageTagBarViewTests`, `ItemPageHistoryTests`, `ItemPageFlowTests`, `KeyboardFlowTests`, `ItemPageContentsTests`, `ContentsLinkTests`): 83 passed.
- **Plan verification:** `scripts/verify.ps1`: first run 1 failure (`ItemPageViewTests.Column_IsFullWidth_WithPlaceholdersAndNoLabels`, see deviation 3), after the fix `VERIFY PASSED`, 1051 passed, 2 skipped.

## Files Created/Modified

- `src/Todo2026.Core/Backlog/TagList.cs` (new), `ItemDraft.cs` - `Tags` init property, `From`, `ApplyTo`
- `src/Todo2026.Core/Tags/TagService.cs` - `EnsureForItem`, optional `Random`
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs` (new) - entry, badges, suggestions, commands, hint, paste, `AddTag`
- `src/Todo2026.App/ViewModels/ItemPageViewModel.cs` - `TagService` parameter, color/name read at open, badge refresh from `RaiseDraftChanged`, suggestion subscriptions
- `src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs` - `IsTextFieldFocused` includes `IsTagEntryFocused`
- `src/Todo2026.App/Views/TagBarView.xaml(.cs)` (new), `ItemPageView.xaml` - the bar between Description and Contents
- `src/Todo2026.App/CompositionRoot.cs` - passes `TagService` to the page factory
- `tests/Todo2026.Tests/Support/BacklogFixture.cs` - seedable tag `Random`, `NewItemPage` passes `TagService`
- `tests/Todo2026.Tests/ItemPageTagBarTests.cs`, `ItemPageTagBarViewTests.cs` (new), `ItemPageViewTests.cs` (one expected list)

## Decisions Made

- See key-decisions. The tag bar uses only existing tokens and styles (`Style.TagBadge`, `Style.Input.Text`, `Style.Text.Secondary`, `Margin.StackItem`); no new token or style.
- The entry sits full width under the badges rather than inline at the end of the last badge row: a single wrapping row would need a composite items source and a binding proxy for no behavioral gain. "A badge appears at the end of the bar" holds in reading order.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] A key binding whose ICommand cannot execute still handles the key**
- **Found during:** Task 2 (Esc-order test in the real window)
- **Issue:** the plan expected `CancelTagEntryCommand` with can-execute false to let Esc bubble to `EditItem.Close`. WPF's `CommandManager` marks the key handled for a non-routed `ICommand` even when `CanExecute` is false (verified with a probe, removed afterwards): Esc on an empty entry never closed the page.
- **Fix:** the Esc `KeyBinding` (still built by `ActionKeyBindings.CreateScoped(ActionRegistry.EditItemAddTagCancel, ...)`) is on the entry only while `CancelTagEntryCommand` can execute, re-synced on `CanExecuteChanged`.
- **Files modified:** `src/Todo2026.App/Views/TagBarView.xaml.cs`
- **Commit:** `f041c03`

**2. [Rule 3 - Blocking] RED commits carry compile-only skeletons and the data types**
- **Issue:** the RED tests reference types the plan assigns to GREEN. `TagList`, `ItemDraft.Tags`, the `TagService` constructor parameters and the `Random` parameter landed with the first RED commit (a data type needs no RED of its own and the tests need them to compile); `EnsureForItem`, `TagEntryText`, `TagBadges`, `CommitTagEntry`, `Suggestions`, `TagHint`, the two commands, `PasteTagText` and `HandlePaste` were skeletons in the RED commits and are replaced in the GREEN commits (no skeleton remains: grep of `src` finds none).
- **Committed in:** `9710626`, `3ae2014`

**3. [Rule 3 - Blocking] `tests/Todo2026.Tests/ItemPageViewTests.cs` (not in `files_modified`)**
- **Found during:** plan verification
- **Issue:** `Column_IsFullWidth_WithPlaceholdersAndNoLabels` asserts that the only TextBlock (whatever its visibility) in the page column is `ItemPage.TitleRequired`; the plan itself adds the collapsed hint `ItemPage.TagHint` under the bar.
- **Fix:** the expected list is now `[ItemPage.TitleRequired, ItemPage.TagHint]`; the test still proves "no labels, no text but the messages" and each message is collapsed until needed.
- **Committed in:** `ff23ab7`

**4. [Rule 1 - Bug (tooling)] Analyzer errors in new tests** - `CA1861` (constant array arguments) fixed with `params` helpers; `CA1822` on the compile-only skeleton fixed before the first RED run.

---

**Total deviations:** 4 (2 blocking, 2 bug). **Impact on plan:** none on behavior or must_haves; deviation 1 changed how the plan's "can-execute false so the key bubbles" is achieved, not what it does.

## Issues Encountered

- The worktree shell guard refuses compound git commands, command substitutions and heredocs; commands were split, files written with the Write tool, and the plan commit ledger (`gsd-plan-head-before-04-07`) was written with a plain redirect into the worktree git dir. No Python is installed; edits used the Edit tool and `sed`.
- No desktop flake seen: every view test passed its `entry.IsKeyboardFocused` precondition (`window.Activate()` plus `Keyboard.Focus`).

## Known Stubs

None. The compile-only skeletons of the two RED commits were replaced in their GREEN commits.

## Decisions needing spec write-back

Nothing under `.specs/` was edited. The USER confirms these in the orchestrator's batch.

- **SW-3, page part (D-OPEN-5):** `ui-ux-specs.md` 1.20 -> 1.21, section 2.1 page-history step names (the part of this plan; plans 04-13 and 04-09 add theirs):
  ```diff
  + "Add tag '<name>'"
  ```
- **P4-06 (tag-bar behaviors the use case does not describe):** `system-use-cases.md` 1.55 -> 1.56, *Add TAG to ITEM*, Additional Information:
  ```diff
  + A name typed without `#` is taken as if `#` had been typed. After a terminator the tag bar is empty and keeps the focus; `Tab` on an empty tag bar moves the focus as usual. Whitespace in pasted text ends each name. A name already on the ITEM (3a) also empties the bar. A terminator right after `#` adds nothing and the bar stays as it is.
  ```
- **P4-11 (implicit creation is not a session step):** `system-use-cases.md` *Add TAG to ITEM*, Additional Information:
  ```diff
  + Creating a TAG here is not a step of the session history; undoing the add (page history) or discarding the draft leaves the TAG in the global set.
  ```
  (The Discard part is proven by plan 04-13; the Undo part is proven here by `UndoOfTheAdd_RestoresTheDraft_AndLeavesTheTagInTheGlobalSet_RedoAddsItAgain`.)
- **P4-02 (Esc order in the tag bar):** already in the batch of plan 04-14 (one bullet for both surfaces); implemented and proven here (`Esc_ClosesTheList_ThenCancelsTheEntry_ThenClosesThePage`).
- **Hint text:** `ui-ux-specs.md` section 2.4 Rules, new bullet, and section 1.11 (the column holds, besides the fields, the Title-required message and this hint):
  ```diff
  + A name typed in the tag bar that breaks the TAG name rules (a control character, more than 100 characters) is not added; the rule's message is shown under the bar until the entry changes.
  ```
- **Suggestion list in the tag bar (refinement, new):** `ui-ux-specs.md` section 2.4 Rules (the same popup rules as section 2.3, see plan 04-14): it lists every TAG whose name starts with the letters typed after `#`, also ones already on the ITEM; `#` alone lists every TAG; Enter on a highlighted suggestion or a click adds that TAG; Space, Tab and Enter after text add the typed name.
- **Layout (observation, no change proposed beyond §1.11 as it reads):** the tag bar is badges wrapping above a full-width entry, not one inline row.

## Threat Flags

None beyond the plan's register: T-4-20 (TagRules in `EnsureForItem` before any insert; the tag bar also checks before calling it, pinned by the invalid-name tests that assert no TAG is created) and T-4-21 (a failed `EnsureForItem` shows one notice and leaves the draft and the entry unchanged; the unique NameKey index prevents duplicates) are mitigated. The store-failure notice path itself has no test (the fixture has no way to fail the store mid-test); it is a straight `try/catch` around `EnsureForItem` with the same notice shape as `TrySave`. T-4-SC: no package added.

## Next Phase Readiness

- Plan 04-13 (removal with the badge "x", the Discard and Close proofs, the Save validation of Tags): `ItemDraft.Tags`, `TagList.Remove`, `TagBadges` (rebuilt from the draft by `RefreshTagBadges`) and `AddTag`'s step naming are in place; the badge template in `TagBarView.xaml` is where the "x" goes. Implicit TAG creation already survives a draft discard by design (no history step, no rollback).
- Plan 04-09 (drag of badges): `TagList.Move` exists with the result-index semantics the plan names.
- Human check (end-of-phase UAT, Task 2 `<human-check>`): Debug build, ITEM PAGE: the tag bar sits between the Description and the Contents; badges wrap; the entry shows `#tag` when empty; typing `#` opens the suggestion popup under the entry; a new TAG gets a soft color with readable text. Also check: Esc order (list, entry, page), Tab on an empty entry moves on, the entry's Ctrl+Z only undoes the typing.

## Self-Check: PASSED

- Files exist: `TagList.cs`, `ItemPageViewModel.Tags.cs`, `TagBarView.xaml`, `TagBarView.xaml.cs`, `ItemPageTagBarTests.cs`, `ItemPageTagBarViewTests.cs`, and the modified sources and tests.
- Commits `9710626`, `8d71463`, `3ae2014`, `f041c03`, `ff23ab7` are on the branch; `git rev-list --count 8899017..HEAD` = 5 before this SUMMARY. TDD gate: `test(04-07)` precedes each `feat(04-07)`.
- Acceptance greps: `item.Tags = [.. Tags.Names]` in `ItemDraft.cs` 1; `EnsureForItem` in `TagService.cs` 1; `TagBarView` in `ItemPageView.xaml` 1; `CreateScoped(ActionRegistry.EditItemAddTag` in `TagBarView.xaml.cs` 2; `IsTagEntryFocused` in `ItemPageViewModel.History.cs` 1; `Add tag '` in `ItemPageViewModel.Tags.cs` 2; no `.Delete(` in `TagService.cs`.
- `scripts/verify.ps1`: `VERIFY PASSED` (1051 passed, 2 skipped, 0 failed).

---
*Phase: 04-rich-contents-tags-filter*
*Completed: 2026-11-20*
