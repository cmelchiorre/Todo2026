---
phase: 06-archive-settings-completion
plan: 02
subsystem: export
tags: [json, system-text-json, xml-walk, contents, html, heroicons]

requires:
  - phase: 04
    provides: ContentsXaml allowlist (TryValidate) and the stored-Contents corpus (ContentsCorpus, ContentsCodec)
provides:
  - ContentsWalker.Walk / ToText / TryNormalizeColour; ContentsDocument, ContentsBlock, ContentsRun, ContentsBlockKind
  - HtmlFragment.From(ContentsDocument)
  - ArchiveExportItem (+ ExportContents, ExportReminder, ExportLink) and ArchiveExportEnvelope
  - JsonArchiveWriter.Write(Stream, DateTimeOffset, DateOnly, DateOnly, IReadOnlyList<Item>)
  - Icon.Export, Icon.Lock, Icon.FolderOpen
affects: [06-04 DOCX writer (consumes ContentsWalker), 06-01/06-05/06-06 archive page and read-only page (icons), 06-11 export flow, 06 settings Data Path (Icon.FolderOpen)]

actuals:
  tokens: 14600
  tasks: 3
  commits: 5

plan_head_before: 018861a168224127e8adaebb0eac96b5206d988d
plan_head_after: ccdb3602bb6480157eeba445a9e9b21782ccf8ce

tech-stack:
  added: []
  patterns:
    - "Formatting stack over an XmlReader walk: each element frame inherits from its parent, element meaning first, then attributes"
    - "Refused stored Contents are walked text-only (WasRefused); unreadable XML is exported as the stored string"
    - "JSON export via BCL System.Text.Json records + camelCase policy + relaxed encoder, never a hand-written writer"

key-files:
  created:
    - src/Todo2026.Core/Contents/ContentsWalker.cs
    - src/Todo2026.Core/Export/HtmlFragment.cs
    - src/Todo2026.Core/Export/ArchiveExportItem.cs
    - src/Todo2026.Core/Export/JsonArchiveWriter.cs
    - tests/Todo2026.Tests/ContentsWalkerTests.cs
    - tests/Todo2026.Tests/JsonArchiveWriterTests.cs
  modified:
    - src/Todo2026.App/Resources/Tokens/Icons.xaml
    - src/Todo2026.App/Resources/Icons.README.md

key-decisions:
  - "HTML escaping is a small & < > \" escaper, not WebUtility.HtmlEncode (which turns non-ASCII Latin-1 into &#NNN; and would break the 'non-ASCII written literally' rule)"
  - "A stored Contents that is not well-formed XML is exported as the stored string itself (one plain paragraph, WasRefused true) so no stored text is lost"
  - "List markers are left out of contents.text; html uses <ol> for numbered markers and <ul> for bullets; a second paragraph of a list item continues the same <li> after a <br>"
  - "Consecutive runs with the same link target share one <a>; every run is wrapped on its own inside it (well-nested)"
  - "Colour names map through a 20-entry basic table; 'Transparent' and alpha 00 mean no colour and override an inherited colour; unknown names are ignored (inherit)"

patterns-established:
  - "ContentsWalker is the single source of Contents structure for every export (JSON now, DOCX in 06-04)"

requirements-completed: [ARCH-06]

coverage:
  - id: D1
    description: "JSON export of archived ITEMs with the D-18 envelope, every data field camelCase, no id/status, UTF-8 without BOM"
    requirement: ARCH-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/JsonArchiveWriterTests.cs#Write_WritesTheEnvelope_FormatVersionRangeCountAndExportTimeWithOffset"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/JsonArchiveWriterTests.cs#Write_OfAnItemWithEveryField_WritesThemCamelCase_WithoutIdOrStatus"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/JsonArchiveWriterTests.cs#Write_OfABareItem_WritesEmptyContentsEmptyListsAndNulls"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/JsonArchiveWriterTests.cs#Write_OfNoItems_WritesItemCountZeroAndAnEmptyArray"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/JsonArchiveWriterTests.cs#Write_RoundTripsMarkupQuotesEmojiAndControlCharacters_AndWritesBmpTextLiterally"
        status: pass
    human_judgment: false
  - id: D2
    description: "Contents exported as text (link captions included) and a well-nested html fragment from one XML walk, including refused documents"
    requirement: ARCH-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/JsonArchiveWriterTests.cs#Write_OfAFormattedItem_WritesItsContentsAsTextAndHtml_InUtf8WithoutBom"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsWalkerTests.cs (36 rows: colours, weights, styles, underline, lists, refused, html, corpus)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/JsonArchiveWriterTests.cs#Write_OfARefusedContents_ExportsItsPlainText"
        status: pass
    human_judgment: false
  - id: D3
    description: "Icons Export, Lock and FolderOpen pinned from Heroicons v2.2.0 with SHA-256 rows"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/IconTests.cs (Icons_AreExactlyTheDocumentedGeometries, Icons_ParseWithBoundsInside24Box, IconsReadme_RecordsSourceAndMitNotice)"
        status: pass
    human_judgment: false

duration: 13min
completed: 2026-11-30
status: complete
---

# Phase 6 Plan 02: Contents Walker and JSON Archive Export Summary

**One Core XML walker over the stored Contents XAML (formatting stack, colours as #RRGGBB, lists with markers, text-only walk of refused documents) feeding a D-18 System.Text.Json export with Contents as `text` and a well-nested `html` fragment, plus three pinned Heroicons.**

## Performance

- **Duration:** about 13 min
- **Started:** 2026-11-30T15:14:55Z
- **Completed:** 2026-11-30T15:27:54Z
- **Tasks:** 3
- **Files modified:** 8 (6 created, 2 modified)

## Accomplishments

- `ContentsWalker` (Core, no WPF): an `XmlReader` walk with `DtdProcessing.Prohibit` and `XmlResolver = null`, run after `ContentsXaml.TryValidate`. It produces paragraph and list-item blocks and runs carrying bold, italic, underline, foreground, background, link target and line breaks. Formatting is inherited through a frame stack, and inner values override outer ones.
- `HtmlFragment`: `<p>`, `<br>`, nested `<ol>`/`<ul>`/`<li>`, and well-nested `<b>`/`<i>`/`<u>`/`<span style>`/`<a href>`, with `& < > "` escaped and non-ASCII text left literal.
- `ArchiveExportItem` and `JsonArchiveWriter`: the D-18 envelope with camelCase item fields, no `id` and no `status`, `null` written for an unset deadline or reminder, dates as `yyyy-MM-dd`, `exportedAt` with its offset, and UTF-8 without BOM.
- `ContentsXaml.ToPlainText` is unchanged (Pitfall 25), and `ContentsXamlTests` stay green.
- `Icon.Export`, `Icon.Lock` and `Icon.FolderOpen` are pinned with SHA-256 rows. The control hash of the Phase 5 `folder` icon was reproduced.

## Task Commits

1. **Task 1: Tracer, one formatted ITEM to JSON with text and html**: `e4a6f11` (test, RED), `3231b8e` (feat, GREEN)
2. **Task 2: Full walker, formatting inheritance, colours, lists, refused documents, JSON edge rows**: `956dd69` (test, RED), `ec9cdd0` (feat, GREEN)
3. **Task 3: Pin the three Phase 6 icons**: `ccdb360` (feat)

## TDD Gate Compliance

- **Task 1 RED (`e4a6f11`):** the tests compiled against skeletons (an empty walk and an envelope without the D-18 serializer options). Both target tests failed because the planned D-18 fields (`items`, `format`) were missing (`KeyNotFoundException` from `JsonElement.GetProperty`). That is the planned behavior being absent, not a build or fixture fault. **GREEN (`3231b8e`):** 112 out of 112 passed on the plan filter.
- **Task 2 RED (`956dd69`):** 36 of 60 rows failed on their planned assertions: colours, weights, styles, underline, list markers and levels, html lists and nesting, refused and unreadable documents, corpus formats. 24 rows already passed because the Task 1 implementation covers them: the JSON edge rows, escaping, empty Contents, corpus nesting and link targets. **GREEN (`ec9cdd0`):** 163 out of 163 passed on the plan filter.
- `gsd_run check tdd-red-evidence` was not run. MSTest's console/TRX output is not one of the classifier's supported report formats, and the plan is `type: execute`, so the plan-level gate does not apply. The semantic assessment above comes from the actual test output.

## Files Created/Modified

- `src/Todo2026.Core/Contents/ContentsWalker.cs`: the D-17 walker, the block/run records and colour normalization.
- `src/Todo2026.Core/Export/HtmlFragment.cs`: the D-18 html fragment.
- `src/Todo2026.Core/Export/ArchiveExportItem.cs`: the exported ITEM records and the mapping from `Item`.
- `src/Todo2026.Core/Export/JsonArchiveWriter.cs`: the envelope record and the writer (serializer options per research "JSON options").
- `tests/Todo2026.Tests/ContentsWalkerTests.cs`: walker and html rows on hand-written XAML and on corpus documents written by XamlWriter.
- `tests/Todo2026.Tests/JsonArchiveWriterTests.cs`: the tracer, envelope and edge rows (parsed with `JsonDocument`, Pitfall 15).
- `src/Todo2026.App/Resources/Tokens/Icons.xaml`: the "Phase 6 icons" block.
- `src/Todo2026.App/Resources/Icons.README.md`: the Phase 6 table with tag and SHA-256.

## Decisions Made

- **HTML escaper:** a four-character escaper (`& < > "`) instead of `WebUtility.HtmlEncode`, which encodes U+00A0 to U+00FF and supplementary characters as numeric entities. That would contradict D-18's "non-ASCII written unescaped" truth for the html field.
- **Unreadable stored string:** a Contents that is not well-formed XML is exported as the stored string (one plain paragraph, `WasRefused = true`). The plan's Task 1 said "XmlException gives no blocks", but that would drop stored text, which the plan's prohibition forbids. Only a refused string can be unreadable, because `TryValidate` reads the same XML.
- **Text only for refused documents:** a document the allowlist refuses keeps its visible text, including link captions and line breaks. It has no formatting, no link target and no list structure; each list item paragraph becomes a plain paragraph.
- **List markers:** the markers are not part of `contents.text`. They are structure, and `ToPlainText` leaves them out too. Numbered marker styles (Decimal, LowerRoman, UpperRoman, LowerLatin, UpperLatin) give `"n."` counted from `StartIndex`. Everything else, including no `MarkerStyle` (the WPF default Disc), gives `"•"`. A list item without a paragraph still counts and still gets a block.
- **Colours:** an explicit `Transparent` or alpha `00` means "no colour" and overrides an inherited colour. An unknown colour name is ignored, so the inherited colour stays (assumption A2). The name table covers the 16 basic HTML colours plus Cyan, Magenta, Grey and Orange.
- **Bold threshold:** a `FontWeight` of 600 or more, or SemiBold and heavier names, counts as bold (assumption A1). An explicit lighter weight on an inner element un-bolds an outer bold.
- **White space:** white-space-only text between inlines (inside Paragraph, Span, Bold, Italic, Underline, Hyperlink, Run) is kept as text. Between blocks it is ignored.
- **Phase 6 icon hashes:** the Phase 6 research recorded none, so the Phase 5 `folder` hash was reproduced as the control (`ebe2e0f2…`, identical).

## Decisions needing spec write-back

1. **architectural-decisions 1.4 (D-18):** add the JSON envelope `{ format: "Todo2026 archive export", formatVersion: 1, exportedAt (ISO 8601 with offset), from, to (yyyy-MM-dd), itemCount, items[] }` with the camelCase item fields (no id, no status). Add the block-level html tags to the inline set: `<p>` per paragraph, `<br>` per line break, `<ul>`/`<ol>`/`<li>` for lists (nested lists inside the parent `<li>`), with text and attribute values HTML-escaped (`& < > "`) and non-ASCII text literal.
2. **architectural-decisions 1.4 (D-17, C-3, USER-resolved wording):** "The same FlowDocument walker feeds the DOCX export" should read "the same walker over the stored FlowDocument XAML (an XML walk; no FlowDocument is parsed) feeds the JSON and the DOCX export".
3. **system-use-cases *Export ARCHIVE* (Pitfall 17, Open Question 2):** a Contents the allowlist refuses is exported as its plain text (no formatting, no links, no list structure) in both `text` and `html`. A stored Contents that is not even well-formed XML is exported as the stored string. JSON may escape supplementary-plane characters such as emoji, while non-ASCII BMP text is written literally (research write-back candidate 6).
4. **architectural-decisions 1.4 (refinement):** `text` leaves out list markers, and colours in `html` are normalized to `#RRGGBB` (alpha dropped, a fully transparent colour gives no colour).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] `WebUtility.HtmlEncode` replaced by a four-character escaper**
- **Found during:** Task 1
- **Issue:** the plan's action named `System.Net.WebUtility.HtmlEncode`. It encodes non-ASCII Latin-1 and supplementary characters as `&#NNN;`, which breaks the must-have "non-ASCII BMP text is written literally".
- **Fix:** a private `Escape` in `HtmlFragment` for `& < > "` only.
- **Files modified:** src/Todo2026.Core/Export/HtmlFragment.cs
- **Verification:** `Html_EscapesTextAndAttributeValues_AndKeepsNonAsciiLiteral`
- **Committed in:** 3231b8e

**2. [Rule 2 - Missing critical] An unreadable stored Contents is exported, not dropped**
- **Found during:** Task 2
- **Issue:** Task 1 specified "XmlException gives no blocks". For an export that can delete the ITEMs afterwards, that would silently lose the stored text, which goes against the plan's prohibition.
- **Fix:** on `XmlException` the walker returns one plain paragraph holding the stored string, with `WasRefused = true`.
- **Files modified:** src/Todo2026.Core/Contents/ContentsWalker.cs
- **Verification:** `ADocumentThatIsNotXml_IsExportedAsItsStoredString`
- **Committed in:** ec9cdd0

**3. [Rule 3 - Blocking] Analyzer CA1861 on constant array arguments in the new tests**
- **Found during:** Task 2 RED
- **Fix:** moved the arrays to `static readonly` fields.
- **Files modified:** tests/Todo2026.Tests/ContentsWalkerTests.cs, tests/Todo2026.Tests/JsonArchiveWriterTests.cs
- **Committed in:** 956dd69

---

**Total deviations:** 3 auto-fixed (1 bug, 1 missing critical, 1 blocking)
**Impact on plan:** they keep the must-haves (literal non-ASCII, no dropped text). There is no scope creep.

## Issues Encountered

- **`scripts/verify.ps1` did not print `VERIFY PASSED`. The cause is confirmed WPF focus flakes from the parallel executor.** The build is clean (0 warnings, 0 errors). Each of three full runs passed 1878 of 1882 or more tests (2 skipped) and failed a *different* set of keyboard/focus view tests:
  - run 1: `ReminderDialog_EnterInTheInterval_ConfirmsOnlyWhenValid`, `ReminderDialog_EscCancels`
  - run 2: `Esc_WithTheListOpen_ClosesOnlyThePopup_AndTheNextEscClearsTheFilter`, `CtrlNWithNothingFocused_EscFocusesTheFirstControlOfThePage`, `EscInTheDialog_CancelsAndWritesNothing`, `TabCycle_OnTheBacklogWithCards_VisitsOnlyInteractiveControls`, `TabCycle_OnAnItemPageWithTwoLinks_VisitsOnlyInteractiveControls`, `NoFocusableElement_KeepsTheDefaultFocusVisual`, `EveryTabStop_StillShowsAnIndicator`
  - run 3: `Typing_IsNotLive_ButEnterFilters`, `DeadlineChosenInTheSelector_IsSaved_AndShownOnTheCard`

  Every one of them passed when re-run alone. None touches code this plan changed: Core export classes and three new `StreamGeometry` resources, with no view, style or focus change. The orchestrator should re-run `scripts/verify.ps1` after the wave, when no other test run overlaps.

## Known Stubs

None.

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- Plan 06-04 (DOCX) can consume `ContentsWalker.Walk` blocks directly. `Marker`, `ListLevel` and `IsLineBreak` cover D-19's "indented paragraphs with a • or n. prefix". `ContentsWalker.TryNormalizeColour` is public in case the DOCX writer needs it for shading.
- The export flow (`JsonArchiveWriter.Write`) takes a stream, so the temp-file-and-move of D-22 stays in the App layer.

## Self-Check: PASSED

- All six created files and two modified files exist; commits e4a6f11, 3231b8e, 956dd69, ec9cdd0, ccdb360 are on this branch.
- Acceptance greps: `FormatVersion` in JsonArchiveWriter (4); ContentsXaml.cs unchanged since the plan base; `XamlReader|FlowDocument(` in ContentsWalker = 0; `WasRefused` = 2; `DtdProcessing.Prohibit` = 2; icon keys = 3; README rows = 3.
- Plan filters: Task 1 112/112, Task 2 163/163, Task 3 19/19 (1 skipped by design).

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-11-30*
