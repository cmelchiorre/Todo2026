---
phase: 04-rich-contents-tags-filter
verified: 2026-11-23T15:00:00Z
status: passed
score: "4/4 ROADMAP success criteria verified; 17/17 requirement IDs satisfied in code (ITEM-03..06, ITEM-23, SETT-01, 05, 06, 07, BKLG-11..15, STORE-04, INTEG-04, UI-05)"
covered_files: [".planning/phases/04-rich-contents-tags-filter/04-01-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-01-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-02-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-02-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-03-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-03-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-04-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-04-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-05-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-05-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-06-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-06-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-07-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-07-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-08-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-08-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-09-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-09-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-10-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-10-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-11-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-11-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-12-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-12-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-13-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-13-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-14-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-14-SUMMARY.md","scripts/smoke-phase1.ps1","src/Todo2026.App/CompositionRoot.cs","src/Todo2026.App/Resources/Icons.README.md","src/Todo2026.App/Resources/Styles/Buttons.xaml","src/Todo2026.App/Resources/Styles/Card.xaml","src/Todo2026.App/Resources/Styles/Inputs.xaml","src/Todo2026.App/Resources/Styles/TagBadge.xaml","src/Todo2026.App/Resources/Theme.xaml","src/Todo2026.App/Resources/Tokens/Icons.xaml","src/Todo2026.App/Resources/Tokens/Tokens.xaml","src/Todo2026.App/Services/ContentsCodec.cs","src/Todo2026.App/Services/ContentsLinks.cs","src/Todo2026.App/Services/ContentsPalette.cs","src/Todo2026.App/ViewModels/BacklogCardViewModel.cs","src/Todo2026.App/ViewModels/BacklogPageViewModel.Filter.cs","src/Todo2026.App/ViewModels/BacklogPageViewModel.cs","src/Todo2026.App/ViewModels/DashboardViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/TagEditorDialogViewModel.cs","src/Todo2026.App/ViewModels/IContentsEditor.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.cs","src/Todo2026.App/ViewModels/SettingsPageViewModel.cs","src/Todo2026.App/ViewModels/SettingsTagItem.cs","src/Todo2026.App/ViewModels/TagBadgeViewModel.cs","src/Todo2026.App/ViewModels/TagSuggestionsViewModel.cs","src/Todo2026.App/Views/BacklogCardView.xaml","src/Todo2026.App/Views/BacklogCardView.xaml.cs","src/Todo2026.App/Views/BacklogPageView.xaml","src/Todo2026.App/Views/BacklogPageView.xaml.cs","src/Todo2026.App/Views/ContentsEditorView.xaml","src/Todo2026.App/Views/ContentsEditorView.xaml.cs","src/Todo2026.App/Views/DialogOverlay.xaml","src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml","src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml.cs","src/Todo2026.App/Views/Dialogs/TagEditorDialogView.xaml","src/Todo2026.App/Views/Dialogs/TagEditorDialogView.xaml.cs","src/Todo2026.App/Views/ItemPageView.xaml","src/Todo2026.App/Views/ItemPageView.xaml.cs","src/Todo2026.App/Views/Reorder/TagReorderController.cs","src/Todo2026.App/Views/Reorder/TagSlot.cs","src/Todo2026.App/Views/SettingsPageView.xaml","src/Todo2026.App/Views/TagBarView.xaml","src/Todo2026.App/Views/TagBarView.xaml.cs","src/Todo2026.App/Views/TagBrushConverters.cs","src/Todo2026.App/Views/TagSuggestionPopup.xaml","src/Todo2026.App/Views/TagSuggestionPopup.xaml.cs","src/Todo2026.Core/Actions/ActionRegistry.cs","src/Todo2026.Core/Backlog/BacklogService.cs","src/Todo2026.Core/Backlog/ItemDraft.cs","src/Todo2026.Core/Backlog/ItemEditService.cs","src/Todo2026.Core/Backlog/TagList.cs","src/Todo2026.Core/Contents/ContentsXaml.cs","src/Todo2026.Core/Domain/Tag.cs","src/Todo2026.Core/History/StepNames.cs","src/Todo2026.Core/Search/BacklogFilter.cs","src/Todo2026.Core/Search/FilterQuery.cs","src/Todo2026.Core/Search/FuzzyScorer.cs","src/Todo2026.Core/Search/SearchableItem.cs","src/Todo2026.Core/Storage/TagRepository.cs","src/Todo2026.Core/Tags/TagColors.cs","src/Todo2026.Core/Tags/TagContrast.cs","src/Todo2026.Core/Tags/TagRules.cs","src/Todo2026.Core/Tags/TagService.cs","src/Todo2026.Core/Tags/TagSuggestions.cs","tests/Todo2026.Tests/ContentsToolbarTests.cs","tests/Todo2026.Tests/ItemPageContentsTests.cs","tests/Todo2026.Tests/SettingsTagListTests.cs","tests/Todo2026.Tests/SettingsTagViewTests.cs"]
covered_digest: "v4:sha256:3aa460b1dfa17b3b1e485be66fb74a179b540746b092ece5ac72b3be5c747fe4"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: human_needed
  previous_score: "4/4 ROADMAP success criteria; 10 human items open"
  gaps_closed:
    - "All 10 human-verification items of the previous report resolved by the USER in 04-UAT.md (status complete, 10/10 pass, 0 issues, 0 pending)"
    - "Spec write-back list (04-11-SUMMARY) approved by the USER and applied to .specs/ (commit 68e7416)"
  gaps_remaining: []
  regressions: []
deferred:
  - truth: "A click or Ctrl+Click on an embedded link opens its target (ui-ux-specs 2.4 EditItem.OpenLink; ITEM-18)"
    addressed_in: "Phase 5"
    evidence: "04-08 must-have: no embedded link is opened in this phase (IsDocumentEnabled off, no process started); 04-11-SUMMARY question SC-3 hands the click-versus-Ctrl+Click decision to Phase 5; UAT item 8 notes 'link opening is Phase 5'"
  - truth: "Accessible names for TAG badge list items and stale UI Automation child peers after a badge list rebuild (04-11 findings 1 and 2)"
    addressed_in: "Phase 6"
    evidence: "ROADMAP Phase 6 closes with the keyboard access audit (UI-07); 04-11-SUMMARY names it a Phase 6 hardening item"
---

# Phase 4: Rich Contents, TAGs & Filter Verification Report

**Phase Goal:** As the USER, I want to describe an ITEM with formatted Contents and colored TAGs, manage the global TAG set, and find ITEMs on the BACKLOG by fuzzy text and `#tag`, so that ITEMs carry the detail I need and I can find any of them quickly. (MVP mode)
**Verified:** 2026-11-23T15:00:00Z
**Status:** passed
**Re-verification:** Yes. Previous report: 805766a, `human_needed` (10 human items). This run: HEAD bf0fd1c, after the USER's UAT and the post-UAT fixes.

## What changed since the previous report, and how it was checked

| Change | Check done in this run | Result |
|---|---|---|
| UAT: the USER ran all 10 human items | Read `04-UAT.md`: `status: complete`, total 10, passed 10, issues 0, pending 0, skipped 0, blocked 0. Items 3, 7, 8 passed "after fix"; item 1 passed after the debounce change; item 4 "grey input surface accepted"; item 10 approved and applied. (The "Current Test / awaiting: user response" block at the top of the file is a leftover of the session template; the Tests and Summary sections are authoritative.) | All 10 human_verification items of the old report are RESOLVED by 04-UAT.md. None remains. |
| Spec write-back list approved and applied (commit 68e7416) | `.specs/` front matter: architectural-decisions 1.14, entity-model 1.5, system-use-cases 1.56, ui-ux-specs 1.21, all `consolidated`. Spot-checked the code-describing items (below). | Specs now say what the list says |
| Post-UAT code fixes (60e74fa, 87e6a4c, 68e7416, c346530) | Read the whole `git diff 805766a HEAD -- src` (7 production files, +85/-7) and the test diff (4 test files, +109 lines) | Matches the stated fixes; no other source change; no new input path to storage or the file system |
| Tests at HEAD | Re-ran `dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug` in this run (once, full suite) | 1123 passed, 0 failed, 2 skipped (1125 total), independently reproduced |
| Security | Read `04-SECURITY.md`: status verified, threats_total 33, closed 33, threats_open 0, block_on high; residuals R-1 (medium) to R-5 (low) tracked | No blocking threat |
| Code review | Read `04-REVIEW-DISPOSITION.md`: 0 critical, 4 warning, 5 info, all deferred; addenda cover the post-review fixes | Non-blocking, recorded below |

### Spec write-back spot-check (S1, S13, U6, U9, U10, U28)

| Item | Write-back text (04-11-SUMMARY) | What `.specs/` now says | Matches code |
|---|---|---|---|
| S1 TAG token rule | A TAG token is a `#` at the start of the text or after whitespace, followed by at least one non-whitespace character; `#` inside a word (`C#`) or alone is free text | `system-use-cases.md:230`, same rule, plus AND across all entered TAGs and exact case-insensitive match | `FilterQuery.cs` is covered by `FilterQueryTests` (in the 1123 passing tests) |
| S13 plain-text paste | Pasted or dropped text is inserted as plain text; formatting, images, files are not kept | `system-use-cases.md:606`, same wording plus the drag-move note | `ContentsEditorView.xaml.cs:89,102-116` (`DataObject.AddPastingHandler` → `FilterToPlainText`, keeps UnicodeText only, cancels when no text); `ContentsPasteTests` |
| U6 Enter on a swatch | Enter confirms from any field and from a color swatch; on Cancel, Enter activates Cancel | `ui-ux-specs.md:127` (TAG dialog): "`Enter` confirms from either field and from a color swatch (on the Cancel button `Enter` activates Cancel)" | `TagEditorDialogView.xaml.cs:18-36` `OnPreviewKeyDown`: runs `ConfirmCommand` only when `OriginalSource is RadioButton` and `CanExecute`; tests `EnterOnASwatch_Confirms_AndTheBadgeAppears`, `EnterOnASwatch_WhileTheNameIsBlank_KeepsTheDialogOpen` |
| U9 SETTINGS pencil and x | Originally proposed as "standard icon color on a raised disc"; UAT item 3 changed it | `ui-ux-specs.md:129`: pencil and "x" are 28-DIP circular icon buttons without a disc, "they take the badge text color, hover tints them and keyboard focus shows the standard ring". The spec was corrected to the post-UAT behaviour, not the superseded proposal | `SettingsPageView.xaml` pencil and x now use `Style.TagBadge.RemoveButton`; `TagBadge.xaml` sets `Foreground` from `(TextElement.Foreground)` of the ancestor Border; test `View_BadgeButtons_TakeTheBadgeTextColor` |
| U10 Default / None | Palette popups with a "Default" / "None" entry that removes the color | `ui-ux-specs.md:130`: round swatches "with the labelled choice 'Default' (text) or 'None' (background) above them" | `ContentsEditorView.xaml`: a `RadioButton` in `Style.Swatch.Label` bound to `ContentsPalette.DefaultTextColor` / `NoBackgroundColor`, above the swatch lists `TextSwatches` / `BackgroundSwatches`; tests `TextColorPopup_ShowsTheDefaultChoiceWithItsName`, `BackgroundPopup_ShowsTheNoneChoiceWithItsName` |
| U28 tag-bar x | x in the badge's text colour; hover tints; focus ring; focus moves to the entry after removal; badge 28 DIP high | `ui-ux-specs.md:214` (`EditItem.RemoveTag` row), same wording | `TagBadge.xaml` `Style.TagBadge.RemoveButton` (the fix of 60e74fa), `ItemPageTagBarViewTests` |

Also spot-checked: architectural-decisions 1.14 records the as-built constants (token threshold 0.70, weights 1.00 / 0.85 / 0.70, edits 0 / 1 / 2), and the code matches (`FuzzyScorer.cs:11-23,76-77`); the same section records `ToPlainText` as an XML walk without a FlowDocument parse and the `TextDecorations` property element in the allowlist. entity-model 1.5 records the 100-character, no-control-character TAG name rule.

## Goal Achievement: ROADMAP Success Criteria

| # | Success criterion | Status | Evidence |
|---|---|---|---|
| 1 | Tag bar: `#name`, suggestion or terminator (space, Tab, Enter); unknown name creates the TAG with an unused random colour; badge "x" removes from the ITEM only; drag reorders; readable badge text; TAGs saved with the ITEM and shown on its card | VERIFIED | `Views/TagBarView.xaml(.cs)`; `ViewModels/ItemPageViewModel.Tags.cs` (implicit creation via `TagService.EnsureForItem`; page steps "Add tag", "Remove tag", "Move tag"); `Core/Tags/TagColors.cs` (`PickUnused`); `Views/Reorder/TagReorderController.cs` + `TagSlot.cs`; `Core/Tags/TagContrast.cs` + `Views/TagBrushConverters.cs` + `Resources/Styles/TagBadge.xaml`; `Core/Backlog/ItemEditService.cs` validates Tags on Save; card badges in `Views/BacklogCardView.xaml`. Tests: `ItemPageTagBarTests`, `ItemPageTagBarViewTests`, `TagListTests`, `TagReorderControllerTests`, `TagSlotTests`, `TagColorsTests`, `TagContrastTests`, `TagBadgeRenderingTests`. Smoke `Tags` (real keyboard, real-mouse drag, x removal plus page Undo). Look and feel: UAT items 6, 7, 9 pass. |
| 2 | Rich-text Contents (bold, italic, underline, text and background colour); Ctrl+K link (caption and target both required); intact after Save and relaunch; Up/Down focus map | VERIFIED | `Views/ContentsEditorView.xaml(.cs)`, `Services/ContentsPalette.cs`, `Services/ContentsLinks.cs`, `ViewModels/Dialogs/LinkDialogViewModel.cs`, `Services/ContentsCodec.cs` + `Core/Contents/ContentsXaml.cs` (`EnsureAllowed` before every `XamlReader.Parse`), `ItemPageViewModel.Contents.cs` / `.History.cs` (one page step per focus visit; debounce now 1000 ms with forced flush at Save, Close, Undo, Redo, blur, per review addendum), `Views/ItemPageView.xaml.cs:42-60`. Tests: `ItemPageContentsTests`, `ContentsCodecTests`, `ContentsXamlTests`, `ContentsLinkTests`, `ContentsToolbarTests`, `ContentsPasteTests`, `KeyboardFlowTests`. Smoke `Contents` (Ctrl+B weight 700, Ctrl+K link verbatim target, colour click keeps focus, restart keeps text, bold, link and colour). Look, paste and drop: UAT items 1, 2, 8 pass. |
| 3 | SETTINGS PAGE: Data Path plus alphabetical coloured TAG badges (or empty state); create (no spaces, unique ignoring case, existing name recolours); rename/recolour updates OPEN and SCHEDULED ITEMs without changing LastModifiedDate or position; delete with confirmation when active ITEMs carry it, archived untouched; each undoable | VERIFIED | `ViewModels/SettingsPageViewModel.cs`, `Views/SettingsPageView.xaml`, `ViewModels/Dialogs/TagEditorDialogViewModel.cs`, `Core/Tags/TagService.cs` (create/recolour, edit, delete each in one `InTransaction`; session steps with confirmation metadata), `Core/Tags/TagRules.cs`, `Core/Storage/TagRepository.cs`. Tests: `TagServiceTests` (compares each ITEM's LastModifiedDate before and after), `TagRulesTests`, `SettingsTagListTests`, `SettingsTagViewTests`, `TagEditorDialogViewModelTests`. Smoke `SettingsTags`. Look: UAT item 3 pass after fix (pencil and x in the badge text colour, now with a test). |
| 4 | Filter: free text (typos, partial words, any word order) plus `#tag` tokens (all must match); ranked, Title above Description and Contents; link text not searched; `#` suggests TAGs; Clear or Esc restores; "Default order" and dragging disabled while filtered; no-match message distinct from empty BACKLOG; leaving the page resets the filter | VERIFIED | `Core/Search/FuzzyScorer.cs` (named constants, `Title > Description >= Contents`), `BacklogFilter.cs`, `FilterQuery.cs`, `ContentsXaml.ToPlainText` (skips Hyperlink subtrees); `BacklogPageViewModel.Filter.cs` (`IsFiltered`, `HasNoMatches`, `CanReorder`, Esc order, reset on leaving); `BacklogCardViewModel.cs` hides grips; `TagSuggestionsViewModel.cs` + `Views/TagSuggestionPopup.xaml(.cs)`. Tests: `FuzzyScorerTests`, `BacklogFilterTests`, `FilterQueryTests`, `TagSuggestionsTests`, `TagSuggestionsViewModelTests`, `BacklogFilterViewModelTests`, `BacklogFilterViewTests`. Smoke `Filter` and `Contents`. Look: UAT items 4, 5 pass. |

**Score:** 4/4 truths verified, 0 behaviour-unverified. Every behaviour-dependent truth (Esc order, reset on leaving, Undo recompute, Discard keeps implicit TAGs, transactional rename and delete, forced Contents flush) has a named passing test in the 1123-pass run and a real-input smoke scenario on the published exe (pre-UAT build, see Notes).

### Plan-level must-haves (spot-checked beyond the ROADMAP contract)

| Must-have | Status | Evidence |
|---|---|---|
| Contents never parsed before the Core whitelist (T-4-01); hostile stored XAML opens as plain text with a notice and the raw string is kept | VERIFIED (with caveat R-1) | `ContentsCodec.Load` calls `ContentsXaml.EnsureAllowed` first; corpus tests. Caveat: attribute VALUES are not allowlisted (R-1, medium, non-blocking, below) |
| Filter plain text by XML walk skipping Hyperlink, never a FlowDocument (STORE-04) | VERIFIED | `ContentsXaml.ToPlainText`; `ApplyFilter_DoesNotSearchTheCaptionOfAnEmbeddedLink` |
| One static fuzzy scorer with named constants, `Title > Description >= Contents` pinned (INTEG-04) | VERIFIED | `FuzzyScorer.cs:11-23`; `FuzzyScorerTests`; as-built values recorded in architectural-decisions 1.14 |
| Every Phase 4 Action Registry row exists and is not window-level | VERIFIED | `ActionRegistry.cs`; `ActionRegistryConformanceTests` pass |
| Implicit TAG creation is not a session step | VERIFIED | `ItemPageTagBarTests`, `TagServiceTests` |
| TAG palette is C# data; badge text by WCAG contrast (UI-05) | VERIFIED | `TagColors.cs`, `TagContrast.cs`; `TagColorsTests`, `TagContrastTests`, `TagBadgeRenderingTests` |
| No embedded link is opened in this phase | VERIFIED | No `Process.Start` in `ContentsLinks.cs`; `IsDocumentEnabled` off; 04-SECURITY T-4-22 closed with the grep gate re-run clean |

## Requirements Coverage

Every one of the 17 IDs of the ROADMAP Phase 4 line appears in at least one PLAN `requirements:` field (04-01 .. 04-14, read from the frontmatter in this run) and in REQUIREMENTS.md. No orphan: every Phase 4 row of the REQUIREMENTS.md traceability table is claimed by a plan.

| Requirement | Source plan(s) | Status | Evidence |
|---|---|---|---|
| ITEM-03 add TAG by `#name` / suggestion / terminator; unknown creates with unused random colour | 04-04, 04-07, 04-13, 04-11 | SATISFIED | `ItemPageViewModel.Tags.cs`, `TagBarView.xaml.cs`, `TagColors.PickUnused`; `ItemPageTagBarTests`; smoke `Tags`; UAT 6 |
| ITEM-04 remove TAG by badge "x", not from the global set | 04-13, 04-11 | SATISFIED | `ItemPageViewModel.Tags.cs`, `TagBarView.xaml`; smoke `Tags`; UAT 7 |
| ITEM-05 reorder TAGs by dragging badges | 04-09, 04-11 | SATISFIED | `TagReorderController.cs`, `TagSlot.cs`, `TagList.Move`; their tests; smoke `Tags` real-mouse drag; UAT 9 |
| ITEM-06 rich-text Contents with embedded links via Ctrl+K | 04-01, 04-08, 04-12, 04-11 | SATISFIED | `ContentsEditorView`, `ContentsLinks`, `LinkDialogViewModel`; smoke `Contents`; UAT 1, 2, 8 |
| ITEM-23 Up/Down move focus between Title, Description, Tags, Contents | 04-09, 04-11 | SATISFIED | `ItemPageView.xaml.cs:42-60`; `KeyboardFlowTests`; smoke `Tags` and `Contents` |
| SETT-01 Data Path plus alphabetical coloured TAG set, empty state | 04-05, 04-10 | SATISFIED | `SettingsPageViewModel.cs`, `SettingsPageView.xaml`; `SettingsTagListTests`; smoke `SettingsTags`; UAT 3 |
| SETT-05 create TAG, existing name recolours | 04-03, 04-05, 04-10 | SATISFIED | `TagService.CreateOrRecolor`, `TagEditorDialogViewModel`; `TagServiceTests`; smoke `SettingsTags` |
| SETT-06 rename / recolour, ITEMs updated, LastModifiedDate and position unchanged | 04-03, 04-05, 04-10 | SATISFIED | `TagService.Edit`; `TagServiceTests` |
| SETT-07 delete with confirmation when carried; archived untouched | 04-03, 04-05, 04-10 | SATISFIED | `TagService.Delete`, `SettingsPageViewModel`; `TagServiceTests` |
| BKLG-11 fuzzy text and `#tag` filter, ranked | 04-02, 04-06, 04-10 | SATISFIED | `BacklogFilter`, `FuzzyScorer`, `FilterQuery`; `BacklogFilterTests`, `FuzzyScorerTests`; smoke `Filter`; UAT 4 |
| BKLG-12 `#` suggestions in the filter field | 04-02, 04-14, 04-10 | SATISFIED | `TagSuggestions`, `TagSuggestionsViewModel`, `TagSuggestionPopup`; smoke `Filter`; UAT 5 |
| BKLG-13 clear filter; ordering actions disabled while filtered | 04-06, 04-14, 04-10 | SATISFIED | `BacklogPageViewModel.Filter.cs`; `BacklogFilterViewModelTests`; smoke `Filter` |
| BKLG-14 "no matching items" distinct from empty BACKLOG | 04-06, 04-10 | SATISFIED | `HasNoMatches`; `EmptyBacklog_WithAFilterApplied_...`; smoke `Filter` |
| BKLG-15 leaving the BACKLOG PAGE resets the filter | 04-14, 04-10 | SATISFIED | `LeavingTheBacklogPage_ForTheItemPageAndBack_...`, `..._ForSettingsAndBack_...`; smoke `Filter` |
| STORE-04 Contents stored as FlowDocument XAML, plain text for the filter skipping Hyperlink | 04-01, 04-06, 04-12, 04-11 | SATISFIED | `ContentsCodec`, `ContentsXaml.ToPlainText`; `ContentsCodecTests`; smoke `Contents` |
| INTEG-04 single in-house fuzzy scorer, named constants, Title > Description >= Contents | 04-02 | SATISFIED | `FuzzyScorer.cs:11-23`; `FuzzyScorerTests` |
| UI-05 badge text by higher contrast of TextPrimary / SurfaceRaised | 04-04, 04-05, 04-06, 04-07 | SATISFIED | `TagContrast`, `TagBrushConverters`, `TagBadge.xaml`; `TagContrastTests`, `TagBadgeRenderingTests` |

## Artifacts and Wiring (re-run at HEAD)

- `verify.artifacts` over all 14 PLANs, re-run now: every plan `all_passed: true` (5/5, 4/4, 3/3, 5/5, 3/3, 2/2, 4/4, 4/4, 3/3, 1/1, 1/1, 4/4, 3/3, 3/3).
- `verify.key-links` over all 14 PLANs, re-run now: every plan `all_verified: true` (3/3, 2/2, 3/3, 2/2, 3/3, 3/3, 3/3, 2/2, 2/2, 2/2, 2/2, 2/2, 2/2, 3/3).
- Level 4 data flow: unchanged from the previous report (filter re-reads ITEMs and TAG names at each refresh; tag bar and SETTINGS list read `TagRepository`; Contents round-trip through `ContentsCodec`); the post-UAT diff touches styling, one palette property, one constant and one key handler only, so no data path moved. New palette properties: `TextSwatches` is initialised after `TextColors` (static initialiser order is textual), `BackgroundSwatches` is an expression-bodied property; both are covered by the two popup tests.
- Debt markers (`TBD`, `FIXME`, `XXX`, `TODO`, `HACK`, `PLACEHOLDER`) under `src/` in `*.cs` and `*.xaml`: none (grep re-run). No stubs.
- Probe execution: the phase declares no `probe-*.sh`; skipped. Equivalents are `verify.ps1` and the smoke script.

## Behavioral Spot-Checks

| Behavior | Command | Result | Status |
|---|---|---|---|
| Full regression (every prior phase's tests share the one test project) | `dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo` (run once) | Passed 1123, failed 0, skipped 2, total 1125 | PASS |
| The 2 skipped tests | `Theme_LoadsAndInterResolves`, `IconStroke_FollowsInheritedForeground` carry an `[Ignore]` with a reason (pack URIs unavailable in the test host, A16); they pre-date this phase's fixes and no truth depends on them | n/a | Not a gap |
| The five tests added with the UAT fixes | present in the run: `TextColorPopup_ShowsTheDefaultChoiceWithItsName`, `BackgroundPopup_ShowsTheNoneChoiceWithItsName`, `View_BadgeButtons_TakeTheBadgeTextColor`, `EnterOnASwatch_Confirms_AndTheBadgeAppears`, `EnterOnASwatch_WhileTheNameIsBlank_KeepsTheDialogOpen` | pass | PASS |

## Human Verification

None remaining. All ten items of the previous report were run by the USER and passed (04-UAT.md, 10/10, 0 issues): Contents editor look (1), paste and drop (2), SETTINGS TAG list and dialog look (3, after fix), BACKLOG filter field and gating look (4), suggestion popup (5), ITEM PAGE tag bar (6), badge x look and Tab walk (7, after fix), Contents toolbar and link dialog (8, after fix), badge drag and click-in-Contents caret (9), confirmation of the spec write-back list (10, applied to `.specs/` in 68e7416).

## Notes (non-blocking; carried forward so the next phases see them)

**Deferred code-review warnings (04-REVIEW.md, disposition deferred in 04-REVIEW-DISPOSITION.md; 0 critical):**

| Id | Finding | Where it goes |
|---|---|---|
| WR-01 | `ContentsXaml` allowlists elements and attribute kinds but not attribute values | Phase 6 hardening; in any case BEFORE any Phase 5 import or link activation (see R-1) |
| WR-02 | Link target validation accepts almost any string (`Uri.TryCreate(..., RelativeOrAbsolute)`) | Gate for Phase 5: the opener must allowlist scheme and path itself (INTEG-01); a spec decision for the USER when Phase 5 is planned |
| WR-03 | `ClearFilter` can leave an empty field with an active filter when the refresh fails | Phase 6 hardening list |
| WR-04 | Contents `Serialize()` and link application run outside error handling | Phase 6 hardening list |
| IN-01..IN-05 | Neutral badge after a failed colour re-read; TAG names accept Unicode format characters; `ItemEditService.Save` validates Tags but not Contents; Tab swallowed on an unusable tag entry (with the UI-07 keyboard audit); fuzzy tokenizer is UTF-16 based | Phase 6 hardening list |

**Residual risk R-1 (04-SECURITY.md, medium, = WR-01 confirmed, tracked, not blocking at block_on high):** the auditor reproduced with a probe that a stored `Run Foreground="ContextColor http://HOST/p.icc ..."` (also `Background`) passes `TryValidate`, after which `XamlReader.Parse` sends an outbound HTTP request at parse time and can block the UI thread for 45 s or more when the ITEM PAGE opens. It needs a hostile document in the Data Path file (shared or synced folder, or a future import); impact is an outbound request, possible credential exposure and a UI hang, no code execution. Required follow-up: a per-element attribute allowlist (`Foreground` / `Background` limited to `#RGB`, `#AARRGGBB` or a named colour; `FontFamily` and `Command` refused) in Phase 6 hardening and before any Phase 5 import or link activation. The header comment of `ContentsXaml.cs` ("plain attributes") overstates what is enforced today. The sign-off box "R-1 scheduled and done before Phase 5 import or link activation" in 04-SECURITY.md is intentionally still open. Other residuals: R-2 (link targets, gate for Phase 5), R-3 (Cf characters in TAG names), R-4 (no Contents check on Save, relevant to R-1 if a second writer is added), R-5 (raw exception text in the "could not be shown" notice, covered by accepted risk AR-1).

**The smoke suite was not re-run after the UAT fixes.** The USER's `publish.ps1` and `smoke-phase1.ps1 -Scenario All` (18 scenarios) passed on the pre-UAT build. The post-UAT changes are XAML styles, one palette property, one constant (Contents sync 300 ms to 1000 ms) and one key handler, covered by unit and WPF tests (all pass). Residual risk is small; the one place a real-input run could differ is timing around the longer Contents sync pause, but every forced sync point (Save, Close, Undo, Redo, focus loss) is unchanged. Recommend re-running the smoke at the start of Phase 5 (it runs in under the usual smoke time) rather than treating it as a gap here.

**Deferred to later phases (frontmatter `deferred`):** opening an embedded link on click or Ctrl+Click (Phase 5, ITEM-18; SC-3 click-versus-Ctrl+Click decision); accessible names for TAG badge items and stale UI Automation peers after a badge rebuild (Phase 6, UI-07).

**Open design question, not a defect (C2, SC-10):** `architectural-decisions` 1.4a scores each field alone, so a query word split between Title and Description matches neither; implemented literally. Raise again only if the USER finds it limiting.

**Planning bookkeeping for the orchestrator (not a code defect):**
- `REQUIREMENTS.md` still shows ITEM-03, ITEM-04, ITEM-05, ITEM-06, ITEM-23, STORE-04 and INTEG-04 as unchecked in the list and `Pending` in the traceability table (lines 52-55, 72, 100, 118; 173-176, 193, 212, 224). All seven are satisfied by the evidence above: tick them and mark them Complete.
- `ROADMAP.md` line 20 still shows "Phase 4" unchecked although "14/14 plans executed" and the phase is now verified `passed`.
- `04-UAT.md` still carries the template "Current Test ... awaiting: user response" block above its completed Tests and Summary sections; harmless.

## Gaps Summary

No gaps. No must-have is FAILED or missing, no artifact is a stub, no key link is broken, all 17 requirement IDs are accounted for and satisfied, the independently re-run suite is green (1123 passed, 0 failed), the security audit has zero open threats at or above the block level, and no human-verification item remains unresolved (04-UAT.md 10/10). The status is `passed`; the items under Notes are tracked follow-ups for Phases 5 and 6, none of which makes a Phase 4 truth false.

---

_Verified: 2026-11-23T15:00:00Z_
_Verifier: Claude (gsd-verifier)_
