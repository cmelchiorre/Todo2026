---
phase: 04-rich-contents-tags-filter
plan: 02
subsystem: search
tags: [fuzzy-search, filter, tags, damerau-levenshtein, core]
requires: []
provides:
  - FuzzyScorer (single scorer service, named constants)
  - FilterQuery.Parse ("#tag" tokens and free text)
  - BacklogFilter.Apply (ranked ids over SearchableItems)
  - SearchableItem (plain-string projection of an ITEM)
  - TagSuggestions (Match, TryGetTagToken, Complete) and TagToken
affects: [04-06 BACKLOG filter view model, 04-07 ITEM PAGE tag bar, 04-14 filter suggestions]
tech-stack:
  added: []
  patterns:
    - "Static pure services in Core, no library (arch 1.2)"
    - "GeneratedRegex with a match timeout, falling back to free text"
    - "Stable OrderByDescending keeps the current ordering on ties"
key-files:
  created:
    - src/Todo2026.Core/Search/FuzzyScorer.cs
    - src/Todo2026.Core/Search/FilterQuery.cs
    - src/Todo2026.Core/Search/BacklogFilter.cs
    - src/Todo2026.Core/Search/SearchableItem.cs
    - src/Todo2026.Core/Tags/TagSuggestions.cs
    - tests/Todo2026.Tests/FuzzyScorerTests.cs
    - tests/Todo2026.Tests/FilterQueryTests.cs
    - tests/Todo2026.Tests/BacklogFilterTests.cs
    - tests/Todo2026.Tests/TagSuggestionsTests.cs
  modified: []
key-decisions:
  - "Scorer constants: TokenThreshold 0.70; weights Title 1.00 / Description 0.85 / Contents 0.70; edit table 0 (<=3), 1 (<=7), 2 (>7)"
  - "A free-text query with no letters or digits (for example '#' or '?!') is treated as no free text: the list is not filtered"
  - "TagSuggestions.Match compares the prefix literally (no leading '#' stripping); callers strip the '#'"
  - "Complete leaves the caret after the single space that follows the inserted '#name'"
requirements-completed: [BKLG-11, BKLG-12, INTEG-04]
duration: 33 min
completed: 2026-11-20
status: complete
actuals:
  tokens: 21000
  tasks: 3
  commits: 6
commits: 6
plan_head_before: cdd4b3e007f3fff0e17d330cf9ee7580d87b814f
plan_head_after: 5c06e3d60c4c7f06bb0eea686de90f65d657a85c
coverage:
  - deliverable: "Ranked free-text filter over stored ITEMs (Title above Description/Contents, typos, partial words, word order, ties keep order)"
    verification:
      - { kind: test, ref: "tests/Todo2026.Tests/BacklogFilterTests.cs", status: pass }
      - { kind: test, ref: "tests/Todo2026.Tests/FuzzyScorerTests.cs", status: pass }
    human_judgment: false
  - deliverable: "FilterQuery grammar: #tag tokens, C# and lone # stay free text, timeout guard"
    verification:
      - { kind: test, ref: "tests/Todo2026.Tests/FilterQueryTests.cs", status: pass }
    human_judgment: false
  - deliverable: "TAG tokens AND-ed case-insensitively in BacklogFilter"
    verification:
      - { kind: test, ref: "tests/Todo2026.Tests/BacklogFilterTests.cs#TagTokensAreAndedIgnoringCase", status: pass }
    human_judgment: false
  - deliverable: "TagSuggestions prefix match, token at the caret, completion"
    verification:
      - { kind: test, ref: "tests/Todo2026.Tests/TagSuggestionsTests.cs", status: pass }
    human_judgment: false
---

# Phase 4 Plan 02: Filter search engine in Core Summary

**In-house fuzzy scorer (OSA Damerau-Levenshtein with early exit), `#tag` query grammar, ranked `BacklogFilter.Apply` and shared TAG prefix suggestions, all pure Core with 55 new tests and no library.**

## Performance

- **Duration:** 33 min (about 12:28 to 13:01 UTC, 2026-11-20)
- **Tasks:** 3 of 3
- **Files:** 5 Core files, 4 test classes (9 created, 0 modified)
- **Test count:** VERIFY PASSED, 708 passed, 2 skipped (baseline 653 passed, 2 skipped)

## Accomplishments

- `FuzzyScorer` is the one scorer service of arch 1.2 / 1.4a: normalization (lowercase, FormD, drop non-spacing marks, split on non-letter/digit), per-token score (prefix/substring 1.0, otherwise bounded OSA similarity), field score (average, any token below threshold gives 0), ITEM score (max of weighted fields). Constants in one block; `WeightsKeepTheSpecOrdering` pins Title > Description >= Contents (INTEG-04).
- `FilterQuery.Parse` takes `#tag` tokens only at the start or after whitespace with one or more non-space characters (`C#` and a lone `#` stay free text), de-duplicates with `Tag.KeyOf`, and falls back to all-free-text on a regex timeout (T-4-06).
- `BacklogFilter.Apply` AND-s TAG tokens (case-insensitive, in memory), ranks the rest with a stable `OrderByDescending`, keeps the given order for TAG-only queries and for empty queries.
- `TagSuggestions` gives the prefix list, the `#...` token at the caret and the completion, shared by the filter field (04-14) and the tag bar (04-07).

## Final constants

| Constant | Value |
|----------|-------|
| `TokenThreshold` | 0.70 |
| `TitleWeight` / `DescriptionWeight` / `ContentsWeight` | 1.00 / 0.85 / 0.70 |
| `ShortTokenMaxLength` / `MediumTokenMaxLength` | 3 / 7 |
| Allowed edits | 0 for length <= 3, 1 for <= 7, 2 above |

## TDD record

**Task 1 (tracer), RED** (`6abca36`): `BacklogFilterTests` against compile skeletons whose `Apply` returns no ids. Run: 5 failed, 1 passed. Each of the 5 failed on `CollectionAssert.AreEqual` with "number of elements is different" (the planned assertion: ranked ids expected, none returned); the sixth (`WordOrderDoesNotMatter`) passed vacuously (empty equals empty) and was strengthened to also assert the ranking, in the same commit. Semantic assessment: target tests executed and failed on the planned ranking/ordering assertion, no build, fixture or zero-test fault. The `gsd_run check tdd-red-evidence` classifier was not run: MSTest console output is not one of its supported report formats, so the semantic assessment above is the evidence.
**Task 1 GREEN** (`5f35363`): `FuzzyScorer`, `FilterQuery.Parse`, free-text `BacklogFilter.Apply`. 6/6 passed. (One test-authoring slip fixed before GREEN: `PartialWordMatchesAsPrefix` reused the "Groceries" title whose Contents the shared helper makes match "pay"; the second ITEM was renamed "Errands".)

**Task 2 RED** (`cdf5fe8`): `FuzzyScorerTests`, `FilterQueryTests` and the TAG cases of `BacklogFilterTests`. Run: 39 tests, 4 failed, 35 passed. The 4 failures are the TAG-filter cases (`TagTokensAreAndedIgnoringCase`, `ATokenNamingNoCarriedTagMatchesNothing`, `OnlyTagTokensKeepTheGivenOrdering`, `TagTokensWithFreeTextRankTheTagCarriers`), failing on the planned assertions (BacklogFilter ignored TAG tokens). The scorer and grammar tests passed on arrival: Task 1's action step prescribed the full `FilterQuery.Parse` and `FuzzyScorer` (and the Task 1 acceptance criteria grep `matchTimeoutMilliseconds`), so they are characterization tests that pin the contract rather than drive new code. Recorded as an intentional, plan-driven "green on arrival", not an investigation gap.
**Task 2 GREEN** (`c49c938`): TAG filtering in `BacklogFilter.Apply`. 39/39 passed.

**Task 3 RED** (`18d7819`): `TagSuggestionsTests` against a skeleton (`Match` returns nothing, `TryGetTagToken` false). Run: 16 tests, 8 failed (all positive cases, on their assertions), 8 passed (negative cases that hold trivially for a skeleton). Semantic assessment: the positive-path assertions fail for the planned reason.
**Task 3 GREEN** (`5c06e3d`): `TagSuggestions` implemented. 27/27 passed (`TagSuggestionsTests` + `FilterQueryTests`).

No REFACTOR commit: nothing needed cleanup.

## Task commits

| Commit | Type | Content |
|--------|------|---------|
| `6abca36` | test | tracer test + compile skeleton |
| `5f35363` | feat | FuzzyScorer, FilterQuery.Parse, ranked Apply |
| `cdf5fe8` | test | scorer contract, grammar, TAG filter tests |
| `c49c938` | feat | TAG token filtering |
| `18d7819` | test | TagSuggestions tests + skeleton |
| `5c06e3d` | feat | TagSuggestions |

## Deviations from Plan

None - plan executed exactly as written. (Choices inside the plan's latitude: the punctuation-only-query rule, `Match` taking a literal prefix, and the post-completion caret position, listed under key-decisions.)

## Verification

- `VERIFY PASSED` (build with warnings as errors, 708 passed, 2 skipped).
- The first full VERIFY run showed 20 desktop-dependent WPF failures (for example `KeyboardFlowTests.EscInTheDialog_...`, `DoubleClickOnTheBody_OpensTheItem`) while sibling executors were running; a re-run of the whole suite showed 2, and a second full VERIFY run passed with 0 failures. None of these tests touch the new code (Core search only, no App change): flakiness of the shared desktop, as documented in STATE.md.
- Acceptance greps: `FuzzyScorer.cs` constants count 9 (>= 4); `matchTimeoutMilliseconds` count 1; `PackageReference` count in `Todo2026.Core.csproj` still 2; `WeightsKeepTheSpecOrdering` 1; `C# notes` 2; `public static IReadOnlyList<string> Match` 1.

## Threat model

- T-4-06 (regex DoS): mitigated. Source-generated linear pattern, `matchTimeoutMilliseconds: 100`, timeout falls back to free text. `HostileLongInputParsesQuickly` parses 200,000 `#` plus 50,000 lone `# ` tokens.
- T-4-07 (distance DoS): mitigated. Length-difference prune, edit allowance at most 2, per-row early exit; `HugeDifferentTokensStayCheap` compares two 20,000-character tokens.
- T-4-SC: no package added.

## Known Stubs

None. (The compile skeletons of the RED commits were replaced in the GREEN commits.)

## Decisions needing spec write-back

For the USER's confirmation; `.specs/` was not touched.

1. **P4-03 (SC-8), proposed clarification.** `system-use-cases.md` 1.55 -> 1.56, *Filter BACKLOG* step 3, TAG tokens:
   ```diff
   - ...TAG tokens ("#name")...
   + ...each TAG token is a `#` at the start of the text or after whitespace, followed by at least one
   + non-whitespace character. A `#` inside a word (e.g. `C#`) or alone is free text.
   ```
   Implemented as such in `FilterQuery` and mirrored by `TagSuggestions.TryGetTagToken`.
2. **Question SC-10 (no change proposed).** `architectural-decisions.md` 1.4a scores each field on its own, so a query whose words are split between Title and Description matches neither field ("pay groceries" vs Title "Pay rent" + Description "groceries" is not a match; pinned by `WordsSplitBetweenTitleAndDescriptionDoNotMatch`). Implemented literally; the USER may prefer "words may come from different fields".
3. **Constants (no spec change).** TokenThreshold 0.70, weights 1.00 / 0.85 / 0.70, edit table 0 / 1 / 2 (assumption A5); the spec fixes only ordering and intent. Optionally note the chosen values in 1.4a.
4. **Additional small choice (optional spec note).** Free text with no letter or digit (`#` alone, `?!`) leaves the list unfiltered instead of showing nothing; this follows from "a lone `#` stays free text" plus "an empty query shows everything". If the USER prefers "no match", it is a one-line change in `BacklogFilter.Apply`.

## Notes for the consuming plans

- 04-06 builds `SearchableItem` with `SearchableItem.From(item, ContentsXaml.ToPlainText(item.Contents))` and passes the current BACKLOG ordering to `BacklogFilter.Apply`; the filter is not live (Enter or search button only).
- 04-07 / 04-14: `TagSuggestions.Match(names, prefix)` expects the prefix without the leading `#` (the tag bar strips it; the filter field gets the prefix from `TryGetTagToken`). `Complete` returns `(Text, Caret)` with the caret after the single trailing space.

## Self-Check: PASSED

- Files present: `src/Todo2026.Core/Search/{FuzzyScorer,FilterQuery,BacklogFilter,SearchableItem}.cs`, `src/Todo2026.Core/Tags/TagSuggestions.cs`, `tests/Todo2026.Tests/{FuzzyScorerTests,FilterQueryTests,BacklogFilterTests,TagSuggestionsTests}.cs`.
- Commits present on this branch: `6abca36`, `5f35363`, `cdf5fe8`, `c49c938`, `18d7819`, `5c06e3d`.
- TDD gate: `test(04-02)` commits precede each `feat(04-02)` commit.
