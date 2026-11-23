---
phase: 04-rich-contents-tags-filter
verified: 2026-11-23T12:00:00Z
status: passed
score: "4/4 ROADMAP success criteria verified; 17/17 requirement IDs satisfied in code (ITEM-03..06, ITEM-23, SETT-01, 05, 06, 07, BKLG-11..15, STORE-04, INTEG-04, UI-05)"
covered_files: [".planning/phases/04-rich-contents-tags-filter/04-01-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-01-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-02-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-02-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-03-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-03-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-04-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-04-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-05-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-05-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-06-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-06-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-07-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-07-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-08-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-08-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-09-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-09-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-10-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-10-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-11-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-11-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-12-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-12-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-13-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-13-SUMMARY.md",".planning/phases/04-rich-contents-tags-filter/04-14-PLAN.md",".planning/phases/04-rich-contents-tags-filter/04-14-SUMMARY.md","scripts/smoke-phase1.ps1","src/Todo2026.App/CompositionRoot.cs","src/Todo2026.App/Resources/Icons.README.md","src/Todo2026.App/Resources/Styles/Buttons.xaml","src/Todo2026.App/Resources/Styles/Card.xaml","src/Todo2026.App/Resources/Styles/Inputs.xaml","src/Todo2026.App/Resources/Styles/TagBadge.xaml","src/Todo2026.App/Resources/Theme.xaml","src/Todo2026.App/Resources/Tokens/Icons.xaml","src/Todo2026.App/Resources/Tokens/Tokens.xaml","src/Todo2026.App/Services/ContentsCodec.cs","src/Todo2026.App/Services/ContentsLinks.cs","src/Todo2026.App/Services/ContentsPalette.cs","src/Todo2026.App/ViewModels/BacklogCardViewModel.cs","src/Todo2026.App/ViewModels/BacklogPageViewModel.Filter.cs","src/Todo2026.App/ViewModels/BacklogPageViewModel.cs","src/Todo2026.App/ViewModels/DashboardViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/TagEditorDialogViewModel.cs","src/Todo2026.App/ViewModels/IContentsEditor.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.cs","src/Todo2026.App/ViewModels/SettingsPageViewModel.cs","src/Todo2026.App/ViewModels/SettingsTagItem.cs","src/Todo2026.App/ViewModels/TagBadgeViewModel.cs","src/Todo2026.App/ViewModels/TagSuggestionsViewModel.cs","src/Todo2026.App/Views/BacklogCardView.xaml","src/Todo2026.App/Views/BacklogCardView.xaml.cs","src/Todo2026.App/Views/BacklogPageView.xaml","src/Todo2026.App/Views/BacklogPageView.xaml.cs","src/Todo2026.App/Views/ContentsEditorView.xaml","src/Todo2026.App/Views/ContentsEditorView.xaml.cs","src/Todo2026.App/Views/DialogOverlay.xaml","src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml","src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml.cs","src/Todo2026.App/Views/Dialogs/TagEditorDialogView.xaml","src/Todo2026.App/Views/Dialogs/TagEditorDialogView.xaml.cs","src/Todo2026.App/Views/ItemPageView.xaml","src/Todo2026.App/Views/ItemPageView.xaml.cs","src/Todo2026.App/Views/Reorder/TagReorderController.cs","src/Todo2026.App/Views/Reorder/TagSlot.cs","src/Todo2026.App/Views/SettingsPageView.xaml","src/Todo2026.App/Views/TagBarView.xaml","src/Todo2026.App/Views/TagBarView.xaml.cs","src/Todo2026.App/Views/TagBrushConverters.cs","src/Todo2026.App/Views/TagSuggestionPopup.xaml","src/Todo2026.App/Views/TagSuggestionPopup.xaml.cs","src/Todo2026.Core/Actions/ActionRegistry.cs","src/Todo2026.Core/Backlog/BacklogService.cs","src/Todo2026.Core/Backlog/ItemDraft.cs","src/Todo2026.Core/Backlog/ItemEditService.cs","src/Todo2026.Core/Backlog/TagList.cs","src/Todo2026.Core/Contents/ContentsXaml.cs","src/Todo2026.Core/Domain/Tag.cs","src/Todo2026.Core/History/StepNames.cs","src/Todo2026.Core/Search/BacklogFilter.cs","src/Todo2026.Core/Search/FilterQuery.cs","src/Todo2026.Core/Search/FuzzyScorer.cs","src/Todo2026.Core/Search/SearchableItem.cs","src/Todo2026.Core/Storage/TagRepository.cs","src/Todo2026.Core/Tags/TagColors.cs","src/Todo2026.Core/Tags/TagContrast.cs","src/Todo2026.Core/Tags/TagRules.cs","src/Todo2026.Core/Tags/TagService.cs","src/Todo2026.Core/Tags/TagSuggestions.cs"]
covered_digest: "v4:sha256:f9b4a97075bf3cfeeedba75b920a38e03ca0d44e88241fc9fc7e7fb6e76631da"
behavior_unverified: 0
overrides_applied: 0
deferred:
  - truth: "A click or Ctrl+Click on an embedded link opens its target (ui-ux-specs 2.4 EditItem.OpenLink; ITEM-18)"
    addressed_in: "Phase 5"
    evidence: "04-08 must-have: no embedded link is opened in this phase (IsDocumentEnabled off, no process started); 04-11-SUMMARY question SC-3 hands the click-versus-Ctrl+Click decision to Phase 5"
  - truth: "Accessible names for TAG badge list items and stale UI Automation child peers after a badge list rebuild (04-11 findings 1 and 2)"
    addressed_in: "Phase 6"
    evidence: "ROADMAP Phase 6 closes with the keyboard access audit (UI-07); 04-11-SUMMARY names it a Phase 6 hardening item"
human_verification:
  - test: "Contents editor look (04-01 Task 2). Debug build, open an ITEM. Under the Description an empty white editor shows the prompt 'Add content...' in secondary text; click into it"
    expected: "A 2-DIP accent focus border appears without moving anything; typed text and the bold word are Inter at body size in dark blue-gray (no black, no serif font)"
    why_human: "Typography, colour and focus-border look. The Contents smoke proves type, Ctrl+B, Save and restart round-trip (bold weight 700), not the visual styling"
  - test: "Paste and drop into the Contents (04-12 Task 3). Copy a formatted paragraph (bold, coloured, with an image) from Word or a web page and paste it into an ITEM's Contents; drag a file from Explorer onto the Contents"
    expected: "Only the text arrives, in the editor's own font and colour; the dropped file inserts nothing"
    why_human: "Needs the real system clipboard and a real Explorer drag. ContentsPasteTests never touch the clipboard and the smoke scenarios deliberately use no clipboard (T-4-27)"
  - test: "SETTINGS TAG list look (04-05 Task 3). Debug build, SETTINGS PAGE: TAG list under the Data Path with a 'TAGs' subtitle and an accent 'New TAG' button on the right; open the TAG dialog"
    expected: "Badges wrap, pastel badges have dark text and deep ones white text, pencil and x take the badge text colour; dialog is the 480-DIP panel with name field, round swatches (checked one ringed in accent), #RRGGBB field, Cancel / Create"
    why_human: "Layout and colour judgement. The behaviour half (create with Ctrl+N and the button, rename, recolor, 'Delete TAG?' confirmation, Ctrl+Z / Ctrl+Y) is covered by smoke SettingsTags"
  - test: "BACKLOG filter field and gating look (04-06 Task 2). BACKLOG with tagged ITEMs"
    expected: "Filter field left of 'Default order', rounded white, prompt 'Filter by text or #tag', small x inside once text is typed, round search button after it; filtered results hide the grip handles and grey 'Default order'; 'No matching items.' for a nonsense query; card badges coloured with readable text"
    why_human: "Visual layout and contrast. Behaviour (typo match, ranking, Esc, no-match message, disabled Default order, no grip) is covered by smoke Filter and BacklogFilterViewTests"
  - test: "Suggestion popup look (04-14 Task 2). Type '#' in the BACKLOG filter field"
    expected: "A soft popup under the field lists the TAG names, highlighted entry in pale blue; typing continues in the field; first Esc closes the popup and keeps the text, second clears the field"
    why_human: "Popup styling and highlight colour. The Esc order, no-focus-steal typing and '#'-then-Down-Enter completion are covered by smoke Filter"
  - test: "ITEM PAGE tag bar look (04-07 Task 2). Debug build, ITEM PAGE"
    expected: "Tag bar sits between Description and Contents; badges wrap; the empty entry shows '#tag'; typing '#' opens the suggestion popup under the entry; a new TAG gets a soft colour with readable text"
    why_human: "Layout and colour. #name entry, terminators, suggestion completion, Esc order and the new badge's #RRGGBB status are covered by smoke Tags"
  - test: "Badge x look and focus (04-13 Task 2). ITEM PAGE with three TAGs"
    expected: "Each badge shows a small x in the badge's text colour; Tab from the Description reaches the badges' x buttons, then the entry; clicking an x removes the badge and the caret lands in the entry"
    why_human: "Text-colour and focus-ring look, and the Tab walk across the x buttons. Removal and page-level Undo of the removal are covered by smoke Tags (ItemPage.RemoveTag, 'Undo: Remove tag visa')"
  - test: "Contents toolbar and link dialog look (04-08 Task 3). ITEM PAGE Contents"
    expected: "A calm row of round icon buttons (bold, italic, underline, text colour, background colour, link); colour popups show round swatches with a 'Default' / 'None' choice; Ctrl+K opens the 480-DIP 'Link' dialog with 'Caption' and 'File path or URL'; the link shows as an underlined caption; colours stay soft and readable"
    why_human: "Visual look and colour readability. Ctrl+B, Ctrl+K link insertion with verbatim target, the toolbar colour click keeping editor focus, and persistence after restart are covered by smoke Contents"
  - test: "TAG badge drag look and click-in-Contents caret (04-09 Task 3). ITEM PAGE with three TAGs and two paragraphs of Contents; drag a badge to another place, including onto a second row; click in the middle of the Contents"
    expected: "Dimmed source, ghost and accent line look like the BACKLOG card drag; the caret stays where clicked in the Contents"
    why_human: "Drag feedback look. The real-mouse drag result ('Move tag visa'), the Esc in the middle of a drag, and Up/Down across Title, Description, tag entry and Contents are covered by smoke Tags and Contents; click-places-caret is covered only by unit tests"
  - test: "USER confirms the Phase 4 spec write-back list (04-11-SUMMARY 'Phase spec write-back list': A1-A3, E1-E2, S1-S14, U1-U28, questions SC-10, SC-3 and the swatch-Enter proposal U6)"
    expected: "Each item confirmed (then applied to .specs/ with version bumps: architectural-decisions 1.13 to 1.14, entity-model 1.4 to 1.5, system-use-cases 1.55 to 1.56, ui-ux-specs 1.20 to 1.21) or rejected"
    why_human: "CLAUDE.md: a decision made during implementation is recorded in the specs only after the USER confirms. Expected, not a gap"
---

# Phase 4: Rich Contents, TAGs & Filter Verification Report

**Phase Goal:** As the USER, I want to describe an ITEM with formatted Contents and colored TAGs, manage the global TAG set, and find ITEMs on the BACKLOG by fuzzy text and `#tag`, so that ITEMs carry the detail I need and I can find any of them quickly. (MVP mode)
**Verified:** 2026-11-23T12:00:00Z
**Status:** passed (all 10 human items resolved by the USER on 2026-11-23, see 04-UAT.md)
**Re-verification:** No (initial verification)
**Commit verified:** 88b9968 (branch main); source tree unchanged since the USER's run

Scope note: the USER's run of 2026-11-23 (`scripts/verify.ps1`: 1120 total, 1118 passed, 0 failed, 2 skipped, VERIFY PASSED; `scripts/publish.ps1`: PUBLISH PASSED; `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All`: 18 scenarios, SMOKE PASSED) was taken from the brief and from 04-11-SUMMARY. I did not re-run the suite or the smoke (the desktop is in use). `git status` shows only `.claude/worktrees/` and `run.ps1` untracked and no change under `src/`, so the evidence matches the tree. I read the code and tests named below to check that each truth has an implementation and a named test, instead of trusting the SUMMARYs.

## Goal Achievement: ROADMAP Success Criteria

| # | Success criterion | Status | Evidence |
|---|---|---|---|
| 1 | Tag bar: `#name`, suggestion or terminator (space, Tab, Enter); unknown name creates the TAG with an unused random colour; badge "x" removes from the ITEM only; drag reorders; readable badge text; TAGs saved with the ITEM and shown on its card | VERIFIED | Tag bar `Views/TagBarView.xaml(.cs)` (Tab/Enter/Space commit at `TagBarView.xaml.cs:174-181`, Up/Down move the shared suggestion highlight `:180`); VM `ViewModels/ItemPageViewModel.Tags.cs` (234 lines, implicit creation via `TagService.EnsureForItem`, page steps "Add tag", "Remove tag", "Move tag" in `ItemPageViewModel.History.cs`); unused colour `Core/Tags/TagColors.cs` (`PickUnused`); drag `Views/Reorder/TagReorderController.cs` + `TagSlot.cs`; readable text `Core/Tags/TagContrast.cs` + `Views/TagBrushConverters.cs` + `Resources/Styles/TagBadge.xaml`; Save validation of Tags `Core/Backlog/ItemEditService.cs`; card badges `Views/BacklogCardView.xaml`. Tests: `ItemPageTagBarTests`, `ItemPageTagBarViewTests`, `TagListTests`, `TagReorderControllerTests`, `TagSlotTests`, `TagColorsTests`, `TagContrastTests`, `TagBadgeRenderingTests`. Smoke `Tags` (real keyboard and real-mouse drag, x removal plus page Undo, card shows `visa, travel` after Ctrl+S). |
| 2 | Rich-text Contents (bold, italic, underline, text and background colour); Ctrl+K embedded link (caption and target both required); intact after Save and relaunch; Up/Down move focus Title, Description, Tags, Contents as specified | VERIFIED | Editor `Views/ContentsEditorView.xaml(.cs)` (514 lines; Ctrl+K bound on the editor view only, `.xaml.cs:364`); toolbar and palettes `Services/ContentsPalette.cs`; link edit `Services/ContentsLinks.cs`, `ViewModels/Dialogs/LinkDialogViewModel.cs` (caption and target both required, hint text); storage `Services/ContentsCodec.cs` + whitelist `Core/Contents/ContentsXaml.cs` (`EnsureAllowed` before every `XamlReader.Parse`); one page step per focus visit and debounce `ItemPageViewModel.Contents.cs`, `ItemPageViewModel.History.cs:23,90`; Up/Down focus map `Views/ItemPageView.xaml.cs:42-60` with the caret rules. Tests: `ItemPageContentsTests`, `ContentsCodecTests`, `ContentsXamlTests`, `ContentsLinkTests`, `ContentsToolbarTests`, `ContentsPasteTests`, `KeyboardFlowTests`. Smoke `Contents`: Ctrl+B weight 700, Ctrl+K embeds Hyperlink `world` with target `C:\My Docs\a b.docx`, toolbar colour click keeps editor focus, restart keeps text, bold, link and colour; Up leaves only from the first line. |
| 3 | SETTINGS PAGE: Data Path plus alphabetical coloured TAG badges (or empty state); create (no spaces, unique ignoring case, existing name recolours); rename/recolour updates OPEN and SCHEDULED ITEMs without changing LastModifiedDate or position; delete with confirmation when active ITEMs carry it, archived untouched; each undoable with the session history | VERIFIED | `ViewModels/SettingsPageViewModel.cs` (286 lines), `Views/SettingsPageView.xaml`, `ViewModels/Dialogs/TagEditorDialogViewModel.cs`, `Core/Tags/TagService.cs` (313 lines; create/recolour, edit, delete each in one transaction, session steps with confirmation metadata; header comment at `:123` states archived ITEMs, every LastModifiedDate and the BACKLOG ordering stay unchanged), `Core/Tags/TagRules.cs`, `Core/Storage/TagRepository.cs`. Tests: `TagServiceTests` (it records `_modified` per ITEM and compares after Edit/Delete), `TagRulesTests`, `SettingsTagListTests`, `SettingsTagViewTests`, `TagEditorDialogViewModelTests`. Smoke `SettingsTags`: empty list, Ctrl+N and New TAG, alphabetical badges, a name with a space disabled with "Spaces are not allowed.", an existing name only recolours, rename "work" to "job" visible on the card, Ctrl+Z / Ctrl+Y, "Delete TAG?" confirmation, Undo, Redo and Undo of a creation ask first. |
| 4 | Filter: free text (typos, partial words, any word order) plus `#tag` tokens (all must match); ranked by relevance, Title above Description and Contents; link text not searched; `#` suggests TAGs; Clear or Esc restores; "Default order" and dragging disabled while filtered; no-match message distinct from empty-BACKLOG; leaving the page, including to the ITEM PAGE, resets the filter | VERIFIED | `Core/Search/FuzzyScorer.cs` (named constants `TokenThreshold` 0.70, `TitleWeight` 1.00 > `DescriptionWeight` 0.85 >= `ContentsWeight` 0.70, edit table `AllowedEdits`; diacritic stripping and normalisation in `Tokenize`), `Core/Search/BacklogFilter.cs:10-37` (AND of tag keys, stable `OrderByDescending` score, non-matches dropped), `FilterQuery.cs`, plain text through `ContentsXaml.ToPlainText` (skips Hyperlink subtrees, `ContentsXaml.cs:56-80`); VM `BacklogPageViewModel.Filter.cs:30-36` (`IsFiltered`, `HasNoMatches`, `CanReorder`), Esc order `:84-96`, `FilterOrComplete` `:76-82`; grips hidden `BacklogCardViewModel.cs:52`; suggestions `TagSuggestionsViewModel.cs` + `Views/TagSuggestionPopup.xaml(.cs)`. Tests: `FuzzyScorerTests`, `BacklogFilterTests`, `FilterQueryTests`, `TagSuggestionsTests`, `TagSuggestionsViewModelTests`, `BacklogFilterViewModelTests` (including `LeavingTheBacklogPage_ForTheItemPageAndBack_ShowsTheFullBacklogWithAnEmptyField`, `..._ForSettingsAndBack_...`, `UndoAndRedo_WhileFiltered_RecomputeTheResultsOnTheRestoredData`, `CloseSuggestionsOrClear_WithTheListOpen_ClosesOnlyTheList_ThenClearsTheFilter`, `WhileFiltered_OrderingActionsAreDisabled_...`, `ApplyFilter_DoesNotSearchTheCaptionOfAnEmbeddedLink`), `BacklogFilterViewTests`. Smoke `Filter` (typo "rnet" finds "Pay rent", `#home`, `#` + Down + Enter completes without filtering, Title match ranks above Contents match, `Backlog.NoMatches` not `Backlog.EmptyState`, Default order disabled, open then close the ITEM by Esc shows the full BACKLOG with an empty field). Smoke `Contents`: filter `second` finds the ITEM, `world` (link caption) finds nothing. |

**Score:** 4/4 truths verified, 0 behaviour-unverified. Every behaviour-dependent truth (cancel and Esc order, reset on leaving, Undo recompute, Discard keeps implicit TAGs, transactional rename and delete) has a named passing unit test and a real-input smoke scenario on the published exe.

### Plan-level must-haves (spot-checked beyond the ROADMAP contract)

| Must-have | Status | Evidence |
|---|---|---|
| Contents are never parsed before the Core whitelist (T-4-01); hostile stored XAML opens as plain text with a notice and the raw string is kept | VERIFIED | `ContentsCodec.Load` calls `ContentsXaml.EnsureAllowed` first; `ContentsXamlTests`, `ContentsCodecTests`, `ItemPageContentsTests` cover the reject corpus and the unreadable-Contents fallback. Caveat: see WR-01 below (attribute values are not allowlisted) |
| Plain text for the filter by `XmlReader` walk skipping Hyperlink, never a FlowDocument (STORE-04) | VERIFIED | `ContentsXaml.ToPlainText` `:56-80`; `ApplyFilter_DoesNotSearchTheCaptionOfAnEmbeddedLink`; smoke `Contents` |
| Fuzzy scorer is one static service with named constants and `Title > Description >= Contents` pinned by a test (INTEG-04) | VERIFIED | `FuzzyScorer.cs:11-23`; `FuzzyScorerTests` |
| Every Phase 4 Action Registry row exists and is not window-level | VERIFIED | `ActionRegistry.cs`: Backlog.Filter, Backlog.Filter:Clear, EditItem.AddTag (+ :SelectExisting, :Cancel), RemoveTag, ReorderTags, EditContent, EditContent:EditLink, Settings.CreateNewTag, EditTag, DeleteTag, all in the registry list (`:382-389`); `ActionRegistryConformanceTests` in the suite |
| Implicit TAG creation is not a session step; survives page Undo, Discard and Close | VERIFIED | 04-13 must-have; `ItemPageTagBarTests` / `TagServiceTests` (`EnsureForItem` never pushes a step) |
| TAG palette is C# data, luminance at most 0.10 or at least 0.45, badge text by WCAG contrast (UI-05) | VERIFIED | `TagColors.cs`, `TagContrast.cs`; `TagColorsTests`, `TagContrastTests`, `TagBadgeRenderingTests` |
| No embedded link is opened in this phase | VERIFIED | `IsDocumentEnabled` off per 04-08; no `Process.Start` in `ContentsLinks.cs` (grep) |

## Requirements Coverage

All 17 IDs of the ROADMAP Phase 4 requirement list appear in at least one PLAN `requirements:` field (04-01 .. 04-14) and in REQUIREMENTS.md. No orphan: every Phase 4 row of REQUIREMENTS.md is claimed by a plan.

| Requirement | Source plan(s) | Status | Evidence |
|---|---|---|---|
| ITEM-03 add TAG by `#name` / suggestion / terminator; unknown creates with unused random colour | 04-04, 04-07, 04-13, 04-11 | SATISFIED | `ItemPageViewModel.Tags.cs`, `TagBarView.xaml.cs`, `TagColors.PickUnused`; `ItemPageTagBarTests`; smoke `Tags` |
| ITEM-04 remove TAG by badge "x", not from the global set | 04-13, 04-11 | SATISFIED | `ItemPageViewModel.Tags.cs`, `TagBarView.xaml`; smoke `Tags` (x removal, page Undo) |
| ITEM-05 reorder TAGs by dragging badges | 04-09, 04-11 | SATISFIED | `TagReorderController.cs`, `TagSlot.cs`, `TagList.Move`; `TagReorderControllerTests`, `TagSlotTests`; smoke `Tags` real-mouse drag |
| ITEM-06 rich-text Contents with embedded links via Ctrl+K | 04-01, 04-08, 04-12, 04-11 | SATISFIED | `ContentsEditorView`, `ContentsLinks`, `LinkDialogViewModel`; smoke `Contents` |
| ITEM-23 Up/Down move focus between Title, Description, Tags, Contents | 04-09, 04-11 | SATISFIED | `ItemPageView.xaml.cs:42-60`; `KeyboardFlowTests`; smoke `Tags` and `Contents` |
| SETT-01 Data Path plus alphabetical coloured TAG set, empty state | 04-05, 04-10 | SATISFIED | `SettingsPageViewModel.cs`, `SettingsPageView.xaml`; `SettingsTagListTests`; smoke `SettingsTags` |
| SETT-05 create TAG, existing name recolours | 04-03, 04-05, 04-10 | SATISFIED | `TagService.CreateOrRecolor`, `TagEditorDialogViewModel`; `TagServiceTests`; smoke `SettingsTags` |
| SETT-06 rename / recolour, ITEMs updated, LastModifiedDate and position unchanged | 04-03, 04-05, 04-10 | SATISFIED | `TagService.Edit`; `TagServiceTests`; smoke `SettingsTags` |
| SETT-07 delete with confirmation when carried; archived untouched | 04-03, 04-05, 04-10 | SATISFIED | `TagService.Delete`, `SettingsPageViewModel`; `TagServiceTests`; smoke `SettingsTags` |
| BKLG-11 fuzzy text and `#tag` filter, ranked | 04-02, 04-06, 04-10 | SATISFIED | `BacklogFilter`, `FuzzyScorer`, `FilterQuery`; `BacklogFilterTests`, `FuzzyScorerTests`; smoke `Filter` |
| BKLG-12 `#` suggestions in the filter field | 04-02, 04-14, 04-10 | SATISFIED | `TagSuggestions`, `TagSuggestionsViewModel`, `TagSuggestionPopup`; smoke `Filter` |
| BKLG-13 clear filter; ordering actions disabled while filtered | 04-06, 04-14, 04-10 | SATISFIED | `BacklogPageViewModel.Filter.cs:36,84-123`; `BacklogFilterViewModelTests`; smoke `Filter` |
| BKLG-14 "no matching items" distinct from empty BACKLOG | 04-06, 04-10 | SATISFIED | `HasNoMatches` `:33`; `EmptyBacklog_WithAFilterApplied_...`; smoke `Filter` (`Backlog.NoMatches`) |
| BKLG-15 leaving the BACKLOG PAGE resets the filter | 04-14, 04-10 | SATISFIED | `LeavingTheBacklogPage_ForTheItemPageAndBack_...`, `..._ForSettingsAndBack_...`; smoke `Filter` (open ITEM, Esc, full BACKLOG) |
| STORE-04 Contents stored as FlowDocument XAML, plain text for the filter skipping Hyperlink | 04-01, 04-06, 04-12, 04-11 | SATISFIED | `ContentsCodec`, `ContentsXaml.ToPlainText`; `ContentsCodecTests`; smoke `Contents` |
| INTEG-04 single in-house fuzzy scorer with named constants, Title > Description >= Contents | 04-02 | SATISFIED | `FuzzyScorer.cs:11-23`; `FuzzyScorerTests` |
| UI-05 badge text by higher contrast of TextPrimary / SurfaceRaised | 04-04, 04-05, 04-06, 04-07 | SATISFIED | `TagContrast`, `TagBrushConverters`, `TagBadge.xaml`; `TagContrastTests`, `TagBadgeRenderingTests` |

## Artifacts and Wiring

- `verify.artifacts` over all 14 PLANs: every plan passes (5/5, 4/4, 3/3, 5/5, 3/3, 2/2, 4/4, 4/4, 3/3, 1/1, 1/1, 4/4, 3/3, 3/3).
- `verify.key-links` over all 14 PLANs: all links verified (3/3, 2/2, 3/3, 2/2, 3/3, 3/3, 3/3, 2/2, 2/2, 2/2, 2/2, 2/2, 2/2, 3/3).
- Level-4 data flow: the filter reads ITEMs and TAG names from the store at each refresh (`Refresh` re-applies the stored query, `BacklogPageViewModel.Filter.cs:126-144`); the tag bar and SETTINGS list read the global set from `TagRepository`; Contents round-trip through `ContentsCodec` into `Item.Contents`. Proven end to end by the smoke restart steps. Flowing, not static.
- Debt markers (`TBD`, `FIXME`, `XXX`, `TODO`, `HACK`, `PLACEHOLDER`) in `src/**/*.cs` and `*.xaml` and `scripts/*.ps1`: none.
- Stubs: none found. The Phase 4 files are substantive (`ContentsEditorView.xaml.cs` 514 lines, `TagReorderController.cs` 451, `TagService.cs` 313, `ContentsXaml.cs` 315, `SettingsPageViewModel.cs` 286).
- Probe execution: the phase declares no `probe-*.sh`; Step 7c skipped. The phase's equivalents are `verify.ps1` and the smoke script, taken from the USER's run.

## Code Review (advisory, 04-REVIEW.md, 0 critical / 4 warning / 5 info, all deferred in 04-REVIEW-DISPOSITION.md)

None of the findings makes a must-have fail. They are recorded here so they stay visible:

| Id | Finding | Verifier note |
|---|---|---|
| WR-01 | `ContentsXaml` allowlists elements but not attribute values (e.g. a `FontFamily` file/UNC URI passes `TryValidate`) | The threat needs a stored document planted by another party; unverified end to end by the reviewer. Does not break SC 2 or STORE-04 as written. Worth fixing before Phase 5 opens link targets |
| WR-02 | Link target validation accepts almost any string (`Uri.TryCreate(..., RelativeOrAbsolute)`) | The spec wording is "file path or URL" and the plan implemented exactly that. Becomes a real risk when Phase 5 opens targets (ITEM-18): the Phase 5 opener must allowlist schemes |
| WR-03 | `ClearFilter` can leave an empty field with an active filter when the refresh fails | Failure-path only; the notice is shown |
| WR-04 | Contents `Serialize()` runs outside error handling | Low likelihood per the reviewer |
| IN-01..IN-05 | Neutral badge after a failed colour re-read; Cf characters accepted in TAG names; no Contents check in `ItemEditService.Save`; Tab swallowed on an unusable entry; fuzzy tokenizer is UTF-16 based | Minor; none touches a ROADMAP criterion |

## Anti-Patterns

| File | Finding | Severity | Notes |
|---|---|---|---|
| `src/Todo2026.Core/Contents/ContentsXaml.cs` | Attribute denylist, no value allowlist | Warning | See WR-01 |
| `src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs` | Permissive target validation | Warning | See WR-02 |
| `src/Todo2026.App/ViewModels/BacklogPageViewModel.Filter.cs:113-123` | Text restored on failure not handled | Info | See WR-03 |

No debt markers, no placeholder comments, no empty handlers in the Phase 4 files.

## Spec Divergences and Decisions (flagged, not resolved)

- **C1. Phase 4 decisions are not in `.specs/` yet.** `architectural-decisions` 1.13, `entity-model` 1.4, `system-use-cases` 1.55, `ui-ux-specs` 1.20 are unchanged. The list (A1-A3, E1-E2, S1-S14, U1-U28) is in `04-11-SUMMARY.md` and awaits the USER's confirmation (CLAUDE.md). Expected, not a gap.
- **C2. SC-10 (fuzzy scoring per field).** `architectural-decisions.md` 1.4a scores each field alone, so words split between Title and Description match neither. Implemented literally; the USER may prefer cross-field words. Question, not a defect.
- **C3. Swatch Enter in the TAG dialog (U6).** Enter on a colour swatch does nothing; a confirm-on-Enter rule and a one-line app change are proposed. Needs the USER's decision. Not a success-criterion matter.
- **C4. Embedded link click (SC-3).** The spec says a click opens a link; in an editable RichTextBox a click places the caret. Phase 5 decides (deferred).

## Bookkeeping (orchestrator, not a code defect)

- `REQUIREMENTS.md` still shows ITEM-03, ITEM-04, ITEM-05, ITEM-06, ITEM-23, STORE-04 and INTEG-04 as unchecked / Pending, while SETT-01, SETT-05..07, BKLG-11..15 and UI-05 are ticked. All 17 are satisfied by the evidence above: tick the seven.
- `ROADMAP.md` line 20 shows "Phase 4" unchecked although all 14 plans are ticked and "14/14 plans executed".

## Gaps Summary

No BLOCKER. No must-have is FAILED, no artifact is missing or a stub, no key link is broken, and every requirement ID is accounted for. The status is `human_needed`, not `passed`, because the plans' end-of-phase `<human-check>` items include visual and system-clipboard checks that no test or smoke scenario proves, and because the USER still has to confirm the spec write-back list. The smoke scenarios cover the behaviour half of nine human-check items (each is noted in its entry above); only the look-and-feel half, and the paste and drop check of 04-12, remain.

## Human Verification Required

1. Contents editor look (04-01): placeholder, focus border, Inter at body size, dark blue-gray. Behaviour covered by smoke `Contents`.
2. Paste and drop from Word, a web page and Explorer into the Contents (04-12): text only. Not covered by any automated check (no clipboard use).
3. SETTINGS TAG list and dialog look (04-05). Behaviour covered by smoke `SettingsTags`.
4. BACKLOG filter field, gating and no-match look (04-06). Behaviour covered by smoke `Filter`.
5. Suggestion popup look (04-14). Esc order and typing covered by smoke `Filter`.
6. ITEM PAGE tag bar look (04-07). Behaviour covered by smoke `Tags`.
7. Badge x look, focus ring and Tab walk (04-13). Removal and Undo covered by smoke `Tags`.
8. Contents toolbar and link dialog look (04-08). Behaviour covered by smoke `Contents`.
9. Badge drag feedback look, and click-places-caret in the Contents (04-09). Drag result and Up/Down covered by smoke `Tags` and `Contents`.
10. USER confirmation of the phase spec write-back list (04-11-SUMMARY), including the open questions SC-10, SC-3 and U6.

---

_Verified: 2026-11-23T12:00:00Z_
_Verifier: Claude (gsd-verifier)_
