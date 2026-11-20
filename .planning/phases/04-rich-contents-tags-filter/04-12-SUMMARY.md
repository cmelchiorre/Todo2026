---
phase: 04-rich-contents-tags-filter
plan: 12
subsystem: ui
tags: [wpf, flowdocument, xaml, xmlreader, whitelist, paste, security]

requires:
  - phase: 04-rich-contents-tags-filter
    provides: ContentsXaml whitelist, ContentsCodec, ContentsEditorView, ItemPageViewModel.Contents (plan 04-01)
provides:
  - ContentsXaml.ToPlainText (XmlReader walk, Hyperlink subtrees skipped, never throws), WPF-free
  - ContentsCodec.TryLoad with a plain-text fallback document (two overloads, the second returns the reason)
  - ItemPageViewModel.ReportUnreadableContents (one notice per page, raw string kept)
  - ContentsEditorView.FilterToPlainText and the pasting handler (text only)
  - tests/Todo2026.Tests/Support/ContentsCorpus (rich documents with expected plain text and link targets)
affects: [04-06 filter (ToPlainText, ContentsCorpus), 04-08 links (ContentsCorpus, LinkTargetsOf), 04-11 smoke Contents]

actuals:
  tokens: 26000
  tasks: 3
  commits: 5
commits: 5
plan_head_before: 78802d97cacaac20ab007c378a150f786d4b66cd
plan_head_after: 8a56e812adc1073cb6bd89dfebffca522c13724e

tech-stack:
  added: []
  patterns:
    - "Stored Contents that cannot be shown open as a plain-text fallback under the loading guard; the draft keeps the raw string until the USER edits"
    - "Probe type with a constructor counter proves a parse never ran (control case: an unchecked XamlReader.Parse does instantiate it)"
    - "Paste filter is a public static method over DataObjectPastingEventArgs, tests raise the pasting event themselves"

key-files:
  created:
    - tests/Todo2026.Tests/Support/ContentsCorpus.cs
    - tests/Todo2026.Tests/ContentsXamlTests.cs
    - tests/Todo2026.Tests/ContentsCodecTests.cs
    - tests/Todo2026.Tests/ContentsPasteTests.cs
  modified:
    - src/Todo2026.Core/Contents/ContentsXaml.cs
    - src/Todo2026.App/Services/ContentsCodec.cs
    - src/Todo2026.App/Views/ContentsEditorView.xaml.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs
    - tests/Todo2026.Tests/ItemPageContentsTests.cs
    - tests/Todo2026.Tests/ItemDraftTests.cs

key-decisions:
  - "ToPlainText collapses every run of white space to one space (not only the ends), so indented hand-written XAML and XamlWriter output give the same searchable text"
  - "TryLoad has a second overload that returns the failure reason as a sentence; the notice reads 'cause + Your data is unchanged.'"
  - "FilterToPlainText is public (the app has no InternalsVisibleTo for the test project), as RunSyncTick in 04-01"
  - "A drag-move of formatted text inside the editor is also reduced to plain text (the handler cannot tell it from an external drop)"

requirements-completed: [STORE-04, ITEM-06]

coverage:
  - id: D1
    description: "A hostile stored Contents (Button in a BlockUIContainer) opens on the ITEM PAGE as plain text with one notice ending 'Your data is unchanged.'; the draft keeps the raw string, HasChanges is false"
    requirement: STORE-04
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageContentsTests.cs#HostileStoredContents_OpenAsPlainText_WithOneNotice_AndNothingInstantiated"
        status: pass
    human_judgment: false
  - id: D2
    description: "A Save after a Title edit writes the raw hostile Contents back unchanged; typing in the editor replaces them on the next Save with a whitelisted FlowDocument"
    requirement: ITEM-06
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageContentsTests.cs#HostileStoredContents_AreWrittenBackUnchanged_WhenOnlyTheTitleChanges"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageContentsTests.cs#HostileStoredContents_AreReplaced_WhenTheUserTypesInTheEditor"
        status: pass
    human_judgment: false
  - id: D3
    description: "ContentsXaml.ToPlainText walks the XML, skips Hyperlink subtrees, decodes entities, separates paragraphs/line breaks/list items with a space and returns empty for malformed XML or a DTD"
    requirement: STORE-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsXamlTests.cs#ToPlainText_SkipsTheHyperlinkCaptionAndTarget"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsXamlTests.cs#ToPlainText_SeparatesParagraphsLineBreaksAndListItemsWithASpace"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsXamlTests.cs#TryValidate_RejectsADoctype_AndNeverExpandsItsEntities"
        status: pass
    human_judgment: false
  - id: D4
    description: "Every corpus document built with FlowDocument APIs passes the whitelist, round-trips unchanged and keeps each link target (space, relative, UNC) verbatim in NavigateUri.OriginalString"
    requirement: ITEM-06
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsCodecTests.cs#EveryCorpusDocument_PassesTheWhitelist_AndRoundTripsUnchanged_WithItsLinkTargetsVerbatim"
        status: pass
    human_judgment: false
  - id: D5
    description: "The whitelist rejects Button, clr-namespace, ObjectDataProvider, x:Name, x:Class, {x:Static}, {Binding}, Click, property elements, DOCTYPE, InlineUIContainer, processing instructions; TryLoad never parses them (probe type never constructed); the {} escape is accepted"
    requirement: STORE-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsXamlTests.cs#TryValidate_RejectsHostileConstructs_WithAReason"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsCodecTests.cs#TryLoad_NeverInstantiatesAClrTypeTheStoredXamlNames"
        status: pass
    human_judgment: false
  - id: D6
    description: "Paste and drop into the Contents editor keep UnicodeText only; files, images and HTML-only data cancel the command; tests never touch the clipboard"
    requirement: ITEM-06
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsPasteTests.cs#ThePastingEventOfTheRealEditor_IsFiltered"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsPasteTests.cs#AFileDropOrAnImage_CancelsThePaste_AndTheSameHoldsForADragDrop"
        status: pass
    human_judgment: false
  - id: D7
    description: "Real paste from Word or a web page arrives as plain text in the editor's font and color; a file dragged from Explorer inserts nothing"
    verification: []
    human_judgment: true
    rationale: "Needs the real clipboard and other applications; tests deliberately never touch the clipboard (04-VALIDATION manual-only row)"

duration: 21min
completed: 2026-11-20
status: complete
---

# Phase 4 Plan 12: Contents hardening Summary

**An XmlReader plain-text walk that skips Hyperlinks, a TryLoad plain-text fallback that keeps a hostile or unreadable stored Contents unchanged until the USER edits it, a probe-proven whitelist reject corpus, and a text-only paste/drop handler.**

## Performance

- **Duration:** 21 min
- **Started:** 2026-11-20T12:56:00Z (approx.; wave 2 dispatch)
- **Completed:** 2026-11-20T13:17:16Z
- **Tasks:** 3 (tracer + 2 TDD tasks)
- **Files modified:** 10 (4 created, 6 modified)

## Accomplishments

- Tracer: an ITEM whose Contents hold a `BlockUIContainer` with a `Button` opens with no Button instance, the editor shows the text from `ToPlainText`, one error notice ends with "Your data is unchanged.", `Draft.Contents` is the raw string, `HasChanges` is false. A Title-only Save writes the raw string back; typing replaces it with a whitelisted `XamlWriter` document.
- `ContentsXaml.ToPlainText`: `XmlReader` (DTD prohibited, no resolver), Hyperlink subtree skipped (including an empty `<Hyperlink />`), space at Paragraph/LineBreak/ListItem, white space collapsed, `""` on `XmlException`.
- `ContentsCodec.TryLoad` goes through `Load` (whitelist before every parse) and catches only `FormatException`, `XamlParseException`, `XmlException`.
- Corpus of 13 documents (plain, bold, italic, underline, Foreground, Background, two paragraphs, list, `< & >`, three link targets, mixed) round-trips with `Serialize(Load(s)) == s` and keeps link targets in `OriginalString`.
- Reject corpus (15 hostile constructs plus DOCTYPE, empty, malformed, wrong root) pinned in `ContentsXamlTests`; `ContentsCodecTests` proves with a probe type that an unchecked `XamlReader.Parse` constructs a named CLR type while `TryLoad`/`Load` never do.
- Paste/drop: `DataObject.AddPastingHandler` replaces the data object by a UnicodeText-only one, cancels when no text exists, covers drag-drop.

## Task Commits

1. **Task 1 RED: failing tracer tests** - `3cb2629` (test)
2. **Task 1 GREEN: ToPlainText, TryLoad, ReportUnreadableContents, load path** - `23e42d9` (feat)
3. **Task 2: corpus, whitelist, codec and draft tests** - `bb940db` (test)
4. **Task 3 RED: failing paste tests** - `a688a8c` (test)
5. **Task 3 GREEN: text-only paste and drop** - `8a56e81` (feat)

**Plan metadata:** committed with this SUMMARY (docs).

## RED / GREEN runs

- **Task 1 (tracer) RED (`3cb2629`):** 4 failing of 21 in `ItemPageContentsTests`. The three page tests failed because opening the page threw `FormatException: The element 'BlockUIContainer' is not allowed.` from `ContentsCodec.Load` in `ContentsEditorView.Attach` (the planned gap: no fallback); `ToPlainText_IsEmptyForEmpty_AndTheTextOfAParagraph` failed on `expected "Hello", actual ""`. Semantic assessment: each failure is the target behavior of the tracer; no compile, load-of-test or fixture fault. A compile-only `ToPlainText` stub (returns `""`) was in the RED commit. GREEN: 33 passed (`ItemPageContentsTests` + `ItemEditServiceTests`).
- **Task 2:** no RED. The tests are characterization of the plan-04-01 whitelist plus the Task 1 `ToPlainText`: all 85 tests passed on the first run (the reject list, the corpus and the draft case were already satisfied). The control case in `TryLoad_NeverInstantiatesAClrTypeTheStoredXamlNames` shows the probe is constructed by a plain parse, so the "never instantiated" assertions are not vacuous. **No allowlist change was needed for any XamlWriter output** (no spike surprise): bold, italic, underline, `Foreground`/`Background` colors, lists, entities and the three link targets all pass unchanged.
- **Task 3 RED (`a688a8c`):** 6 failing of 6 in `ContentsPasteTests` (stub filter does nothing): formats not reduced to UnicodeText (element-count mismatch), `FormatToApply` stayed `Text`, file/image/HTML-only data not cancelled, and the real-editor test stored the raw RTF as text (`{}{\rtf1...`). Semantic assessment: all on the planned assertions. GREEN: 6 passed; one test defect fixed in the GREEN commit (`DataObjectPastingEventArgs` requires the format to apply to exist in the data object, so the cancel cases pass the data's own first format).
- **Plan verification:** task filters green; `scripts/verify.ps1` prints `VERIFY PASSED` (867 passed, 2 skipped).

## Files Created/Modified

- `src/Todo2026.Core/Contents/ContentsXaml.cs` - `ToPlainText` and `CollapseWhiteSpace`
- `src/Todo2026.App/Services/ContentsCodec.cs` - `TryLoad` (two overloads)
- `src/Todo2026.App/Views/ContentsEditorView.xaml.cs` - `TryLoad` in `LoadDocument`, `ReportUnreadableContents` call, `FilterToPlainText` and `AddPastingHandler`
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs` - `ReportUnreadableContents`
- `tests/Todo2026.Tests/Support/ContentsCorpus.cs` - `ContentsCase`, `ContentsCorpus.All`, `LinkTargetsOf`, link target constants (for 04-06 and 04-08)
- `tests/Todo2026.Tests/ContentsXamlTests.cs`, `ContentsCodecTests.cs` (with `InstantiationProbe`), `ContentsPasteTests.cs`
- `tests/Todo2026.Tests/ItemPageContentsTests.cs` (tracer cases), `ItemDraftTests.cs` (Contents equality and `ApplyTo`)

## Decisions Made

- See key-decisions. `FilterToPlainText` is public (no `InternalsVisibleTo`), as `RunSyncTick` in 04-01.
- The whitelist rejects `BlockUIContainer` before it ever reaches the `Button`; both are refused, the corpus tests name each separately.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Compile-only stubs in the two RED commits**
- **Found during:** Task 1 and Task 3 (RED)
- **Issue:** tests reference `ContentsXaml.ToPlainText` and `ContentsEditorView.FilterToPlainText`, which the plan assigns to the GREEN step; without them the RED is a compile error, not a valid RED.
- **Fix:** an empty/returning-`""` stub in each RED commit, replaced in the GREEN commit.
- **Files modified:** `ContentsXaml.cs`, `ContentsEditorView.xaml.cs`
- **Committed in:** `3cb2629`, `a688a8c`

**2. [Rule 3 - Blocking] `FilterToPlainText` is public, not internal**
- **Found during:** Task 3
- **Issue:** the plan says "internal static method"; the test project has no `InternalsVisibleTo`.
- **Fix:** `public static`.
- **Committed in:** `8a56e81`

**3. [Rule 1 - Bug (test)] Analyzer rules in the test project (CA1861, CA2211) and the `DataObjectPastingEventArgs` format rule**
- **Fix:** static readonly arrays, a property over a private counter in `InstantiationProbe`, and the data object's own format in the cancel cases.
- **Committed in:** `bb940db`, `a688a8c`, `8a56e81`

---

**Total deviations:** 3 auto-fixed (2 blocking, 1 test-only). **Impact on plan:** none on behavior or must_haves. Task 2 produced no production change (nothing in the whitelist needed adjusting), so it is a single `test(...)` commit with no RED/GREEN pair.

## Issues Encountered

- A `sed` edit of the test file mangled a backslash path (`C:My Docs b.docx`); caught by re-reading the file and fixed by hand before the next run.
- No desktop flake seen in the full run.

## Known Stubs

None. (The two RED stubs were replaced in their GREEN commits.)

## Decisions needing spec write-back

Nothing under `.specs/` was edited. The three items below are the plan's own list; the USER confirms them in the batch of the orchestrator.

- **SW-1 (D-OPEN-1, plain text and the allowlist):** `architectural-decisions.md` 1.13 -> 1.14, section 1.4 "ITEM Contents format".
  ```diff
  - ... derived from it by walking the FlowDocument and skipping `Hyperlink` inlines
  + ... derived from it by walking the stored XAML (an XML document) and skipping `Hyperlink` elements, without parsing a FlowDocument
  + Stored Contents are checked against an allowlist of FlowDocument elements before they are parsed.
  ```
- **D-OPEN-4 (paste):** `system-use-cases.md` 1.55 -> 1.56, *Edit ITEM Contents*, Additional Information, new bullet:
  ```diff
  + - Text pasted or dropped into the Contents is inserted as plain text; formatting, images and files from other applications are not kept.
  ```
- **Unreadable Contents:** `system-use-cases.md`, *Edit ITEM Contents* (or the ITEM PAGE shared behavior), new bullet:
  ```diff
  + - If the stored Contents cannot be shown with their formatting, the ITEM PAGE shows their plain text and a notice; the stored Contents are kept unchanged until the USER edits them.
  ```
- Detail for the spec text of D-OPEN-4: the same handler also reduces a drag-move of formatted text inside the editor to plain text (WPF raises the same event for it).
- Notice wording (not in the specs): title "The Contents could not be shown with their formatting", detail "<reason>. Your data is unchanged."

## Threat Flags

None beyond the plan's register (T-4-03, T-4-04, T-4-29, T-4-30 mitigated and tested; T-4-SC: no package added).

## Next Phase Readiness

- 04-06 can call `ContentsXaml.ToPlainText(item.Contents)` for every ITEM (WPF-free, never throws) and use `ContentsCorpus.All` (`PlainText`) for rich-Contents filter cases.
- 04-08 can use `ContentsCorpus.LinkTargetsOf(document)` and the three target constants.
- Human check (end-of-phase UAT, Task 3 `<human-check>`): in a Debug build paste a formatted paragraph (bold, colored, with an image) from Word or a web page into an ITEM's Contents: only its text arrives, in the editor's own font and color; dragging a file from Explorer onto the Contents inserts nothing.

## Self-Check: PASSED

- Files exist: `ContentsCorpus.cs`, `ContentsXamlTests.cs`, `ContentsCodecTests.cs`, `ContentsPasteTests.cs`, and the modified sources.
- Commits `3cb2629`, `23e42d9`, `bb940db`, `a688a8c`, `8a56e81` are on the branch; `git rev-list --count 78802d9..HEAD` = 5 before this SUMMARY.
- Acceptance greps: `public static string ToPlainText` 1, `TryLoad` in ContentsCodec 2, `ReportUnreadableContents` in the view 1, `DtdProcessing.Prohibit` at least 1, `class ContentsCorpus` 1, `AddPastingHandler` 1, `DataFormats.Xaml` in `src` none.
- `scripts/verify.ps1`: `VERIFY PASSED`.

---
*Phase: 04-rich-contents-tags-filter*
*Completed: 2026-11-20*
