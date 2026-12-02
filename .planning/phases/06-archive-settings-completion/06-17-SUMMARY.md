---
phase: 06-archive-settings-completion
plan: 17
subsystem: tags
tags: [tags, validation, unicode, tag-bar, keyboard, wpf, d-30]
status: complete

requires:
  - phase: 06-archive-settings-completion
    provides: "06-09, 06-13, 06-14 (Reopen re-creates stored TAG names with Tag.Create, the tag bar and TAG dialog of Phase 4)"
provides:
  - "TagRules.NoInvisibleCharacters and TagRules.NewNameError(string?): NameError plus refusal of Unicode category Cf and unpaired surrogates, for names the USER types"
  - "TagService.CreateOrRecolor, EnsureForItem and a renaming Edit use NewNameError; Edit with the unchanged stored name keeps NameError (stored data stays usable)"
  - "ItemPageViewModel.Tags.AddTag and TagEditorDialogViewModel use NewNameError (the dialog keeps NameError for the unchanged stored name while editing)"
  - "IN-01: AddTag patches the color cache and the suggestion names from the TAG EnsureForItem returned"
  - "IN-04: Tab in the tag entry is handled only when the entry text was taken"
affects: [06-18, TAG dialog, tag bar]

actuals:
  tokens: 40000
  tasks: 2
  commits: 5
plan_head_before: 1f8df4893603d822f6c0cfa5c40c14e534928ceb
plan_head_after: db8e5a9f526383672d3feb5de4c4116fc0b744dd

tech-stack:
  added: []
  patterns:
    - "Two name rules: NameError for stored data, NewNameError for typed names; a path that handles stored data never calls NewNameError"
    - "Failing full read simulated with a malformed TAG document (string _id) in the store: FindByName on the NameKey index still works, GetAll throws"

key-files:
  created: []
  modified:
    - src/Todo2026.Core/Tags/TagRules.cs
    - src/Todo2026.Core/Tags/TagService.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs
    - src/Todo2026.App/ViewModels/Dialogs/TagEditorDialogViewModel.cs
    - src/Todo2026.App/Views/TagBarView.xaml.cs
    - tests/Todo2026.Tests/TagRulesTests.cs
    - tests/Todo2026.Tests/TagServiceTests.cs
    - tests/Todo2026.Tests/TagEditorDialogViewModelTests.cs
    - tests/Todo2026.Tests/ItemPageTagBarTests.cs
    - tests/Todo2026.Tests/ItemPageTagBarViewTests.cs

key-decisions:
  - "The invisible-character check walks the name as Unicode scalar values (Rune.DecodeFromUtf16), so a valid surrogate pair is accepted, a lone surrogate is refused, and a Cf character outside the BMP is caught"
  - "IN-04: Tab is handled when the entry text changed after CommitTagEntry (not only when a badge was added), so a name already on the ITEM, which clears the entry without a new badge, still keeps the focus like Space; a lone '#', a refused or too long name leaves the text unchanged and Tab moves the focus"

requirements-completed: [ARCH-03, UI-07]

duration: resume session
completed: 2026-12-02
---

# Phase 6 Plan 17: TAG name hardening (D-30: IN-01, IN-02, IN-04) Summary

**A name typed for a new or renamed TAG is refused when it holds an invisible format character or an unpaired surrogate, stored names keep working, a new TAG keeps its own badge color when the TAG-set re-read fails, and Tab after text that adds nothing no longer traps the keyboard.**

## Resume note

This plan was finished by a continuation executor. The first executor was interrupted after the RED commit and a draft GREEN. Their commits were cherry-picked onto the worktree base `1f8df48`:

| Old commit | Cherry-picked commit | Content |
|------------|----------------------|---------|
| 04a0b76 | a6cd9f7 | `test(06-17)`: failing tests for the invisible-character rule (RED of Task 1) |
| cc5aa2d | 641a067 | `wip(06-17)`: draft GREEN in TagRules.cs and TagService.cs |

The cherry-picks applied without conflict. The draft GREEN was reviewed against the plan, the RED tests and Pitfall 11, built and run: it passed unchanged (175 tests in the Task 1 filter), so no repair of the Core code was needed. The remaining Task 1 files (tag bar and TAG dialog view models) and Task 2 were then written in new commits on top.

## Performance

- **Tasks:** 2 (Task 1 tracer, Task 2 auto), both TDD
- **Files modified:** 10

## Accomplishments

- `TagRules.NewNameError` refuses Cf characters (U+200B, U+200E/F, U+202E, U+FEFF, tag characters) and lone surrogates with "Invisible characters are not allowed."; `NameError` is unchanged.
- Tag bar (`AddTag`), TAG dialog (hint and Create/Save), `TagService.CreateOrRecolor`, `EnsureForItem` and a renaming `Edit` use it. A stored TAG with such a name can still be recolored; `ItemEditService` (unchanged, `TagRules.NameError`) still saves ITEMs that carry it; Reopen still uses `Tag.Create`.
- IN-01: a TAG added in the tag bar shows its own color even when the TAG re-read throws, and is offered as a suggestion.
- IN-04: Tab after a lone "#", a refused or an over-long name moves the focus; Tab after an addable name still adds it and keeps the focus in the entry.

## Task Commits

1. **Task 1 RED:** a6cd9f7 (cherry-pick of 04a0b76) - failing tests
2. **Task 1 GREEN (draft, cherry-picked):** 641a067 (cherry-pick of cc5aa2d) - TagRules and TagService
3. **Task 1 GREEN (completion):** c490a91 - `AddTag` and `TagEditorDialogViewModel` use `NewNameError`
4. **Task 2 RED:** c525675 - failing tests for IN-01 and IN-04
5. **Task 2 GREEN:** db8e5a9 - color cache patch and Tab rule

## Decisions Made

See key-decisions. The Tab rule refines the plan wording ("set e.Handled only when a badge was added"): the comparison is on the entry text, which gives the same result for every row of the plan and keeps the focus for the duplicate-name case.

## Deviations from Plan

### Auto-fixed Issues

None for the code. One test-design note: the plan's IN-01 behavior row assumes a TagService whose `GetAllSorted` throws after `EnsureForItem`. `TagService` is sealed and has no seam, so the test seeds a malformed TAG document (string `_id`) after the page opened: `GetAllSorted` then throws while `FindByName` (index query) still finds the seeded TAG. The page therefore did not know the TAG color beforehand, and the badge was neutral before the patch (verified RED).

The Tab rule compares the entry text rather than counting badges (see above).

## Known Stubs

None.

## Issues Encountered

- `Enter_AddsTheTypedName_AndTheEntryKeepsTheFocus` failed once on the focus assertion while other suites ran in parallel (known focus flake); it passed on rerun and in the full gate.

## Verification

- Task 1 filter: 175 passed, 0 failed (before Task 2).
- Task 2 filter (`ItemPageTagBar|TabStop|KeyboardFlow`): 53 passed (after one rerun of the flake).
- `scripts/verify.ps1`: 2218 passed, 2 skipped, `VERIFY PASSED`.
- Acceptance greps: `UnicodeCategory.Format` in TagRules.cs = 1; `NewNameError` in TagService.cs = 3; `TagRules.NameError` in ItemEditService.cs = 1; `_tagColors[Tag.KeyOf(tag.Name)]` in ItemPageViewModel.Tags.cs = 1.

## Decisions needing spec write-back

Not written into `.specs/` (CLAUDE.md: spec changes need the user's confirmation):

- entity-model 2.2 TAG Name: "invisible (format) characters are not allowed in a new or renamed TAG name; names already stored stay valid" (D-30, IN-02).
- ui-ux-specs 1.11 TAG dialog and tag-bar hints: "Invisible characters are not allowed." (D-30, IN-02).
- ui-ux-specs 2.4 Rules: Tab after text that adds no TAG moves the focus like Tab on an empty entry (D-30, IN-04).

## D-30 items

Planned and done here: Phase 4 IN-01, IN-02, IN-04. IN-03 was already fixed (ItemEditService.Save, Phase 5 D-15). WR-03, WR-04, IN-05 are plan 06-18.

## Threat Flags

None. T-06-41 and T-06-42 are mitigated as planned.

## Next Phase Readiness

Plan 06-18 can build on the two name rules (`NameError` for stored data, `NewNameError` for typed names).

## Self-Check: PASSED

- Files exist: TagRules.cs, TagService.cs, ItemPageViewModel.Tags.cs, TagEditorDialogViewModel.cs, TagBarView.xaml.cs and the five test files are modified in the history.
- Commits exist: a6cd9f7, 641a067, c490a91, c525675, db8e5a9.
