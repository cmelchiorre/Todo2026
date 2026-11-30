---
phase: 06-archive-settings-completion
plan: 04
subsystem: export
tags: [docx, open-xml-sdk, documentformat-openxml, openxmlvalidator, contents-walker, hyperlinks]

requires:
  - phase: 06-02
    provides: ContentsWalker.Walk (blocks, runs, list markers, link targets, refused-document handling)
  - phase: 05
    provides: ManagedPath.TryResolve, DateText.Format / FormatReminder, the THIRD-PARTY-LICENSES.txt and publish.ps1 conventions
provides:
  - DocumentFormat.OpenXml 3.5.1 and DocumentFormat.OpenXml.Framework 3.5.1 pinned (App project only), licence section, publish expectations
  - Todo2026.App.Services.Export.DocxArchiveWriter.Write(Stream, DateOnly from, DateOnly to, IReadOnlyList<Item>, string dataPath)
  - DocxArchiveWriter.Sanitize(string) (drops characters XML 1.0 cannot hold, keeps valid surrogate pairs)
  - Styles Normal, Title, Heading1 (Word's "heading 1"), Metadata (muted, custom)
affects: [06-11 export flow (calls DocxArchiveWriter.Write on the background task), 06-26 spec write-back batch]

actuals:
  tokens: 10200
  tasks: 2
  commits: 5

plan_head_before: 16c0be0211425b9953a190bae5d64144fdbd4671
plan_head_after: 995f6d29ad368be96a1f199194e3bc635e34cd6d

tech-stack:
  added: [DocumentFormat.OpenXml 3.5.1, DocumentFormat.OpenXml.Framework 3.5.1]
  patterns:
    - "Every DOCX test reopens the package and asserts zero OpenXmlValidator(Office2019) errors, listing id, description and XPath"
    - "Every Text element of the export is built in one helper (TextOf) that sanitizes and preserves spaces"
    - "RunProperties children appended strictly in w:rPr schema order: Bold, Italic, Color, Underline, Shading"
    - "Hyperlinks only through an allowlist of schemes (http, https, mailto) on an absolute URI; everything else is text"

key-files:
  created:
    - src/Todo2026.App/Services/Export/DocxArchiveWriter.cs
    - tests/Todo2026.Tests/DocxArchiveWriterTests.cs
  modified:
    - Directory.Packages.props
    - src/Todo2026.App/Todo2026.App.csproj
    - src/Todo2026.App/Resources/THIRD-PARTY-LICENSES.txt
    - scripts/publish.ps1
    - tests/Todo2026.Tests/ProjectSettingsTests.cs

key-decisions:
  - "The Priority line is always written: Priority always has a value, so it is never an unset field (the plan's bare-ITEM row listed only Created and Archived)"
  - "LINK lines read 'caption - target' (caption part omitted when empty); for a web or mail target the target text is the clickable hyperlink"
  - "An embedded link that is not http/https/mailto is written as its caption runs followed by ' (target)'; UNC paths and file: URIs included"
  - "The document carries a settings part with compatibility mode 15 (as the empty note of Phase 5), Calibri 11 pt defaults and an A4 page with 1 inch margins"
  - "Hyperlink runs take the app accent colour #3F4FA0 unless the run has its own colour; metadata lines use the text-secondary colour #6B7694"
  - "List items are indented 0.25 inch per nesting level; a continuation paragraph of an item keeps the indent without a marker"

patterns-established:
  - "DOCX writer lives in App (Core may reference only LiteDB and YamlDotNet); it consumes the Core walker, never the FlowDocument"

requirements-completed: [ARCH-06]

coverage:
  - id: D1
    description: "Open XML SDK pinned exactly, App only, licence shipped, publish output contains both DLLs; Core still references only LiteDB and YamlDotNet"
    requirement: ARCH-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ProjectSettingsTests.cs#PackageVersions_ArePinnedExactly"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ProjectSettingsTests.cs#CoreProject_ReferencesOnlyLiteDbAndYamlDotNet"
        status: pass
      - kind: other
        ref: "powershell -File scripts/publish.ps1 (PUBLISH PASSED)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Schema-valid DOCX with the title paragraph, the range line and one Heading 1 per ITEM in the given order, no page breaks"
    requirement: ARCH-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfOneItem_WritesTheTitleTheRangeAndAHeading1PerItem_AndValidates"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfSeveralItems_WritesOneHeading1PerItemInTheGivenOrder_WithoutPageBreaks"
        status: pass
    human_judgment: false
  - id: D3
    description: "Metadata lines in D-19 order with unset fields omitted, reminder wording, Links lines, Description"
    requirement: ARCH-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfAnItemWithEveryField_WritesTheMetadataLinesInOrder_ThenLinks_ThenDescription"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfABareItem_WritesOnlyPriorityCreatedAndArchived"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfADailyOrOneTimeReminder_UsesTheReminderWording"
        status: pass
    human_judgment: false
  - id: D4
    description: "Contents formatting (bold, italic, underline, colour, shading in schema order), lists as prefixed indented paragraphs, line breaks, refused Contents as text only, markup written literally"
    requirement: ARCH-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfAFormattedContentsRun_WritesOneRunWithTheRunPropertiesInSchemaOrder"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfLists_WritesIndentedParagraphsWithTheNumberOrBulletPrefix"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfALineBreak_WritesABreakInTheSameParagraph"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfMarkupInContents_WritesItAsLiteralText"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfRefusedContents_WritesItsTextOnly"
        status: pass
    human_judgment: false
  - id: D5
    description: "Hyperlinks only for http/https/mailto absolute URIs; local, UNC, file:, unparsable and managed targets as plain text (managed resolved to the full path)"
    requirement: ARCH-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfAnEmbeddedLinkThatIsNotAWebOrMailAddress_WritesTheCaptionAndTheTargetAsPlainText"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfAnEmbeddedManagedLink_WritesTheFullPathUnderTheDataPathAsPlainText"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfAnEmbeddedWebOrMailLink_WritesAHyperlinkWithAnExternalRelationship"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfALinkWithAFileUri_WritesPlainText_NeverAFileHyperlink"
        status: pass
    human_judgment: false
  - id: D6
    description: "Characters invalid in XML are dropped (no crash), emoji kept"
    requirement: ARCH-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxArchiveWriterTests.cs#Write_OfTextWithInvalidXmlCharacters_DropsThem_AndKeepsEmoji"
        status: pass
    human_judgment: false
  - id: D7
    description: "An exported DOCX opens in Word without the 'unreadable content' prompt and reads well (headings, colours, highlights, clickable web links, local paths as text)"
    requirement: ARCH-06
    verification: []
    human_judgment: true
    rationale: "Plan human-check (end of phase): Word's rendering and its acceptance of the package are only proven by opening a real export in Word; the validator is a strong proxy but not Word itself."

duration: 9min
completed: 2026-11-30
status: complete
---

# Phase 6 Plan 04: DOCX archive writer Summary

**`DocxArchiveWriter` exports archived ITEMs to a Word document using the pinned Open XML SDK 3.5.1. The document has a title, the date range, and one Heading 1 section per ITEM: muted metadata lines, Links, Description, and Contents with its formatting kept. Only http, https and mailto targets become hyperlinks. Every test checks the output with `OpenXmlValidator`, which reports zero errors.**

## Performance

- **Duration:** about 9 min
- **Started:** 2026-11-30T15:36:21Z
- **Completed:** 2026-11-30T15:45:00Z
- **Tasks:** 2 (tracer plus expansion)
- **Files modified:** 7 (2 created, 5 modified)

## Accomplishments

- D-16 is in place. `DocumentFormat.OpenXml` 3.5.1 and `DocumentFormat.OpenXml.Framework` 3.5.1 are pinned in `Directory.Packages.props`. Only the App project references them, and `System.IO.Packaging` is not pinned because the framework provides it. The MIT licence section with its source link is in `THIRD-PARTY-LICENSES.txt`, `publish.ps1` expects both DLLs (PUBLISH PASSED), and the pin test lists both packages.
- D-19 document layout:
  - A title paragraph "Todo2026 archive" and the line "<From> - <To>".
  - Per ITEM: the Title as Heading 1, then muted lines Tags / Priority / Deadline / Reminder / Created / Archived (unset fields omitted).
  - Then "Links" with one line per LINK, then the Description paragraphs, then the Contents.
- Contents are built from `ContentsWalker.Walk`:
  - Run properties are written in schema order: Bold, Italic, Color, Underline, Shading.
  - List items are indented paragraphs with a "• " or "n. " prefix; there is no numbering part.
  - A line break is a `Break` inside the same paragraph.
  - A Contents document the allowlist refuses is exported as text only.
- Link safety (Pitfall 16, T-06-09, T-06-10):
  - A target becomes a hyperlink only if `Uri.TryCreate(..., Absolute)` succeeds and the scheme is http, https or mailto. These get an external relationship.
  - Local, UNC, `file:` and unparsable targets (for example "http://bad host") are written as plain text.
  - A managed target is written as its full path under the Data Path.
- `Sanitize` handles Pitfall 14 (T-06-08). It removes every character for which `XmlConvert.IsXmlChar` is false and keeps valid surrogate pairs, so a Title containing U+0007 exports without crashing and emoji are kept. All text goes through a single `TextOf` helper, so markup such as `<b>&` is written as literal text.

## Task Commits

1. **Task 1: Tracer: pin the Open XML SDK and write one ITEM as a schema-valid DOCX**
   - `fe9a4c0` chore: pins, App reference, licence section, publish expectations, pin test
   - `2bf0989` test: failing tracer test (RED)
   - `19cfdbf` feat: tracer writer (GREEN)
2. **Task 2: The full D-19 section**
   - `f008cf1` test: failing tests for metadata, links, formatting, lists, sanitizing (RED)
   - `995f6d2` feat: full writer (GREEN)

**Plan metadata:** committed with this SUMMARY (docs commit).

## TDD Gate Compliance

- **Task 1 RED (`2bf0989`):** `Write_OfOneItem_...` ran and failed on its planned assertion: "expected the title, the range and the ITEM heading; found 0 paragraph(s)". The skeleton writer produced a valid but empty document. Assessment: valid RED. The target test executed and failed because the behavior was missing, not because of a build or fixture error.
- **Task 2 RED (`f008cf1`):**
  - 17 of the 19 DOCX tests failed and the 2 tracer tests still passed.
  - Most failures were "collection does not contain" or "sequence contains no matching element", which means the expected paragraph was missing.
  - The sanitizing test failed with `ArgumentException: '', hexadecimal value 0x07` on save. That is exactly the Pitfall 14 failure the task fixes.
  - Assessment: valid RED. Every failure came from missing behavior; there were no compile errors and no unrelated faults.
- **Classifier:** MSTest's localized console output is not a format that `gsd_run check tdd-red-evidence` accepts (TAP, JUnit, go, unittest, swift). The machine classifier was therefore not run; the semantic assessment above is recorded instead.
- **Commit order:** in both tasks, each `feat(06-04)` commit comes after its `test(06-04)` commit. No REFACTOR commits were needed.

## Files Created/Modified

- `src/Todo2026.App/Services/Export/DocxArchiveWriter.cs`: the D-19 DOCX export (styles, settings, sections, Contents runs, safe hyperlinks, `Sanitize`).
- `tests/Todo2026.Tests/DocxArchiveWriterTests.cs`: 19 test cases (14 methods plus data rows). Each one reopens the package and asserts zero validator errors.
- `Directory.Packages.props`: new ItemGroup pinning the two Open XML packages, with licence comments.
- `src/Todo2026.App/Todo2026.App.csproj`: `<PackageReference Include="DocumentFormat.OpenXml" />`.
- `src/Todo2026.App/Resources/THIRD-PARTY-LICENSES.txt`: intro now mentions the DOCX export; new Open XML SDK section (MIT, source commit, licence text).
- `scripts/publish.ps1`: expects `DocumentFormat.OpenXml.dll` and `DocumentFormat.OpenXml.Framework.dll`.
- `tests/Todo2026.Tests/ProjectSettingsTests.cs`: two new expected pins.

## Decisions Made

- **Priority is always a metadata line.** The plan's behavior row says a bare ITEM writes "only Created and Archived". But Priority can never be unset; it is an enum with a value, Medium by default. D-19 omits only *unset* fields, so the bare-ITEM test asserts "Priority: Medium", "Created", "Archived". I chose this over hiding the Medium default because hiding it would mean "Medium" is shown as nothing.
- **Shape of the LINK lines:** `caption - target`, with the caption part dropped when it is empty. For a web or mail target, the target text itself is the clickable hyperlink, in the accent colour and underlined.
- **Embedded links that are not web or mail:** the caption runs keep their formatting and are followed by ` (target)` in plain text. This matches the plan's action "caption (target)".
- **Document defaults:** Calibri 11 pt, 6 pt spacing after paragraphs, an A4 page with 1 inch margins (the empty note's page), and a settings part with compatibility mode 15, so Word does not open the export in Compatibility Mode (same reason as Phase 5's `DocxWriter`). Title is 20 pt bold, Heading 1 is 16 pt bold with keep-with-next, and Metadata is 10 pt in `#6B7694` (the app's text-secondary colour).
- **Hyperlink runs** take `#3F4FA0` (the app accent) unless the Contents run has its own colour, which is kept.
- **List indent** is 0.25 inch per nesting level. A list item's second paragraph keeps the indent but has no marker, as the walker emits it.
- **The `dataPath` argument** must be a fully qualified path, because `ManagedPath.TryResolve` throws otherwise. The export flow (06-11) passes the live Data Path.

## Decisions needing spec write-back

1. **`architectural-decisions.md` §1.2 (stack table):** add a row "DOCX generation: DocumentFormat.OpenXml (Open XML SDK) 3.5.1, MIT, with DocumentFormat.OpenXml.Framework 3.5.1 as its pinned dependency; referenced by the App project only; output checked with OpenXmlValidator (Office 2019) in tests" (D-16). Also remove "(DOCX generation)" from the sentence "Libraries not listed here (DOCX generation) are to be selected during the implementation process". `system-use-cases.md` *Export ARCHIVE* Additional Information, "The library used to generate DOCX files is selected during implementation", can then point to §1.2.
2. **`system-use-cases.md` *Export ARCHIVE*, DOCX bullet (line ~1307).** Flagging an ordering difference. The spec currently reads "metadata (Tags, Priority, Deadline, Reminder, Links, CreatedDate, ArchivedDate)", but D-19, approved by the USER and now implemented, writes Created and Archived *before* the Links block. Proposed text: "one document starting with the title 'Todo2026 archive' and the exported date range; then a section per ITEM (ArchivedDate descending): the Title as heading; one line per set field in a muted style: Tags, Priority, Deadline, Reminder (with its recurrence wording), Created, Archived; then 'Links' with one line per LINK (caption, then target); then Description and Contents. Unset fields are omitted (Priority always has a value). Dates use the USER's short date format. Contents preserves bold, italic, underline, text color, text background color and embedded links; lists become indented paragraphs with a '•' or 'n.' prefix. Only http, https and mailto targets are clickable hyperlinks; local, network and managed paths are written as plain text (a managed path as its full path under the Data Path), never as file: links. No page breaks."
3. **Optional, `ui-ux-specs.md`** (if the USER wants the export's look in the spec): the document's look is Calibri 11 pt, A4 with 1 inch margins, metadata in the text-secondary colour, hyperlinks in the accent colour and underlined. Otherwise this stays an implementation detail.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Analyzer errors CA1861 and CA1859 (warnings are errors in this repo)**
- **Found during:** Task 2
- **Issue:** constant array arguments in `CollectionAssert.AreEqual` (CA1861), and an `IReadOnlyList<Link>` parameter where the analyzer wants the concrete `List<Link>` (CA1859).
- **Fix:** moved the arrays to `static readonly` fields and changed the private parameter to `List<Link>`.
- **Files modified:** `tests/Todo2026.Tests/DocxArchiveWriterTests.cs`, `src/Todo2026.App/Services/Export/DocxArchiveWriter.cs`
- **Committed in:** `f008cf1`, `995f6d2`

**2. [Rule 2 - Missing critical] Settings part with compatibility mode 15**
- **Found during:** Task 1
- **Issue:** without `word/settings.xml` declaring compatibility mode 15, Word opens the export in Compatibility Mode (Phase 5 Pitfall 8, documented in `DocxWriter`).
- **Fix:** `AddSettings` adds a `DocumentSettingsPart` with `compatSetting compatibilityMode = 15`. The validator still reports zero errors.
- **Committed in:** `19cfdbf`

**3. [Interpretation] Task 1 split into chore, test and feat commits**
- I committed the package infrastructure (pins, licence, publish, pin test) as a separate `chore` commit before the RED test. That way the RED commit holds only the test and a compile-only skeleton, and it fails on an assertion instead of a build error.

**4. [Interpretation] The bare-ITEM metadata includes Priority.** See Decisions Made.

---

**Total deviations:** 2 auto-fixed (1 blocking, 1 missing critical) and 2 recorded interpretations.
**Impact on plan:** no change of scope; every planned behavior is implemented and tested.

## Issues Encountered

- **`scripts/verify.ps1` printed `VERIFY FAILED: test` (1925 passed, 3 failed, 2 skipped).** The 3 failures were all keyboard/focus WPF tests unrelated to this plan:
  - `DownThenEnter_CompletesTheToken_WithoutFiltering_AndTheNextEnterFilters`
  - `ReminderDialog_EnterInTheInterval_ConfirmsOnlyWhenValid`
  - `ReminderDialog_EscCancels`

  On the one allowed solo re-run, 2 passed and `ReminderDialog_EnterInTheInterval_ConfirmsOnlyWhenValid` failed again. During that re-run the other executor's `testhost.exe` (PID 41704) was running on the same desktop, which is the known foreground/focus flake from wave 1. This plan touches no dialog, keyboard or focus code: its diff is a new App service, a package reference, the licence file, the publish list and tests. **The acceptance criterion "verify.ps1 prints VERIFY PASSED" is therefore not met in this worktree.** The orchestrator should re-run `scripts/verify.ps1` on an idle desktop after the wave merge.
- Every test touched by this plan passes: the `DocxArchiveWriter`, `ContentsWalker`, `ProjectSettings` and `DocxWriterTests` filters, 70 and 14 tests. `scripts/publish.ps1` printed PUBLISH PASSED, and its output contains `DocumentFormat.OpenXml.dll` and `DocumentFormat.OpenXml.Framework.dll`. The `System.IO.Packaging.dll` in the self-contained output comes from the shared framework, not from NuGet.

## Threat mitigations

- **T-06-08 (control characters crash the save):** `Sanitize` is applied to every text; tested with U+0007, U+0001 and U+0008.
- **T-06-09 (local paths shared as `file:` links):** only http, https and mailto become hyperlinks; tested with drive, UNC, `file:` and managed targets and with a `file:` LINK. No relationship is created for any of them.
- **T-06-10 (malformed targets reaching `AddHyperlinkRelationship`):** `Uri.TryCreate(Absolute)` plus the scheme allowlist run before any relationship is added; "http://bad host" is written as text.
- **T-06-SC (supply chain):** exact pins with transitive pinning, the pin test, NuGet audit on restore (no NU190x warnings, and warnings are errors), and the publish expected-file check.

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- The export flow (06-11) can call `DocxArchiveWriter.Write(tempFileStream, from, to, items, dataPath)` on its background task with the ITEMs cloned and sorted ArchivedDate descending.
- Human check at the end of the phase: open an exported DOCX in Word. Expect no "unreadable content" prompt, one Heading 1 per ITEM, bold, colours and highlights kept, web links clickable, and local paths as plain text.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-11-30*

## Self-Check: PASSED

- Files present: DocxArchiveWriter.cs, DocxArchiveWriterTests.cs, 06-04-SUMMARY.md
- Commits present on the branch: fe9a4c0, 2bf0989, 19cfdbf, f008cf1, 995f6d2
- Acceptance greps: all pass (pins 1/1, Core 0, publish 1, licence 1, AddHyperlinkRelationship 1, IsXmlChar 1, OpenXmlValidator 2); publish.ps1 PUBLISH PASSED; verify.ps1 not passed in this worktree because of the focus-test flake described under Issues Encountered
