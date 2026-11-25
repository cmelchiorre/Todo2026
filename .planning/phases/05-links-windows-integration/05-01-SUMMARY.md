---
phase: 05-links-windows-integration
plan: 01
subsystem: security
tags: [wpf, xaml, flowdocument, allowlist, contents, liteDB, D-15, R-1, R-4]

requires:
  - phase: 04-rich-contents-tags-filter
    provides: ContentsXaml element allowlist, ContentsCodec (validate before parse), ContentsCorpus, ItemEditService.Save
provides:
  - Per-element attribute value allowlist (ContentsXaml.AllowedAttributes) refusing ContextColor, FontFamily, Command/TargetName/ToolTip/Cursor and every unlisted attribute
  - Colour grammar (#RGB, #ARGB, #RRGGBB, #AARRGGBB, one colour name)
  - ItemEditService.Save rejects a changed Contents that fails the allowlist (R-4)
  - Corpus cases built with the editor's own commands (Bullets, Numbering, Indent, Editor shortcuts)
affects: [05-04 links list, 05-05 Ctrl+Click on embedded links, phase-6 import/export, /gsd-secure-phase 05]

actuals:
  tokens: 27300   # chars/4 over the 7 files changed (realized diff alone: ~9300)
  tasks: 3
  commits: 6
plan_head_before: bd5cf31f2ef229f9f3bfdb5c37d78b570a3dc8f4
plan_head_after: f6e8bdc

tech-stack:
  added: []
  patterns:
    - "Per-element attribute table: element -> attribute -> Func<string,bool> value check; anything without an entry is refused"
    - "[GeneratedRegex] with \\z anchors for value grammars (ContentsXaml is static partial)"
    - "Corpus documents produced by running EditingCommands on a RichTextBox, so the allowlist is driven by what the editor really writes"

key-files:
  created: []
  modified:
    - src/Todo2026.Core/Contents/ContentsXaml.cs
    - src/Todo2026.Core/Backlog/ItemEditService.cs
    - tests/Todo2026.Tests/ContentsXamlTests.cs
    - tests/Todo2026.Tests/ContentsCodecTests.cs
    - tests/Todo2026.Tests/Support/ContentsCorpus.cs
    - tests/Todo2026.Tests/ItemEditServiceTests.cs
    - tests/Todo2026.Tests/ItemPageContentsTests.cs

key-decisions:
  - "The allowlist also admits what the live editor demonstrably writes beyond the plan's minimum list: PagePadding on FlowDocument, xml:lang on any element, FontSize and Typography.Variants on inlines, TextAlignment on blocks (observed in a real data file and in live RichTextBox probes); refusing them would turn every real stored document into the plain-text fallback"
  - "Margin, Padding and TextIndent are refused: no editor command reachable in the app writes them (IncreaseIndentation on a paragraph writes nothing; Ctrl+T is rebound to EditTitle)"
  - "The value grammars judge shape, not meaning: a single unknown colour word passes and WPF's parse failure takes the existing fallback"
  - "The event-attribute denylist was removed: the per-element allowlist refuses Click, RequestNavigate and the rest by construction"

patterns-established:
  - "Stored-Contents attributes: add a new editor-written attribute to AllowedAttributes with a closed value grammar AND a corpus case that produces it through the editor's own command"

requirements-completed: []  # ITEM-18, ITEM-19 are shared with 7 later plans of this phase; they complete when the last declaring plan finishes

coverage:
  - id: D1
    description: "A stored ContextColor (Foreground/Background, also on a Hyperlink) and every colour outside #RGB/#ARGB/#RRGGBB/#AARRGGBB/one word is refused by TryValidate, EnsureAllowed and ContentsCodec.TryLoad, with a reason naming attribute and element"
    requirement: ITEM-19
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsXamlTests.cs#TryValidate_RejectsHostileConstructs_WithAReason (ContextColor rows)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsXamlTests.cs#TryValidate_NamesTheAttributeAndTheElement_OfARefusedColour"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsCodecTests.cs#TryLoad_OfAHostileConstruct_ReturnsFalse_AndNeverThrows (ContextColor foreground)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Per-element attribute value allowlist: FontFamily (http and UNC), Hyperlink Command/CommandParameter/CommandTarget/TargetName/ToolTip/Cursor, Tag, Style, Name, NavigateUri over 2048 characters and malformed enum/number values are refused"
    requirement: ITEM-19
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsXamlTests.cs#TryValidate_RejectsHostileConstructs_WithAReason"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsXamlTests.cs#TryValidate_RejectsANavigateUriOver2048Characters_AndAcceptsOneOfExactly2048"
        status: pass
    human_judgment: false
  - id: D3
    description: "Every document the editor writes still validates and round-trips (corpus incl. Bullets, Numbering, Indent, Editor shortcuts; the live-editor shape with PagePadding and xml:lang)"
    requirement: ITEM-19
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsCodecTests.cs#EveryCorpusDocument_PassesTheWhitelist_AndRoundTripsUnchanged_WithItsLinkTargetsVerbatim"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsXamlTests.cs#TryValidate_AcceptsTheShapeOfADocumentTheLiveEditorStored"
        status: pass
    human_judgment: false
  - id: D4
    description: "ItemEditService.Save rejects a changed hostile Contents before commit (snapshot and history unchanged), accepts empty Contents and writes back unchanged stored Contents"
    requirement: ITEM-19
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs#Save_RejectsChangedContentsTheAllowlistRefuses_AndWritesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs#Save_WritesBackUnchangedStoredContents_EvenWhenTheyFailTheAllowlist"
        status: pass
    human_judgment: false
  - id: D5
    description: "Existing USER documents written by the real app (typed text, toolbar formatting) still open with their formatting after the stricter allowlist"
    verification: []
    human_judgment: true
    rationale: "Checked against attribute names of the one stored document in the dev data file and live probes; documents written on other machines or with other input languages can only be confirmed by opening them in the app"

duration: 10min
completed: 2026-11-25
status: complete
---

# Phase 5 Plan 01: Stored-Contents attribute value allowlist Summary

**ContentsXaml now checks every attribute of the stored FlowDocument against a per-element allowlist with closed value grammars. A ContextColor URI, a FontFamily URI or UNC path, and Hyperlink Command, TargetName and ToolTip all fail before XamlReader runs. Save now applies the same check to a changed Contents.**

## Performance

- **Duration:** about 10 min of wall-clock between the first and last commit (2026-11-25T14:43:50Z to 14:54:05Z)
- **Tasks:** 3 of 3
- **Files modified:** 7 (2 source, 5 test)
- **Full gate:** `scripts/verify.ps1` printed VERIFY PASSED (1187 passed, 0 failed, 2 skipped; the baseline was 1123)

## Accomplishments

- **R-1 closed by test.** `Foreground` and `Background` must be `#RGB`, `#ARGB`, `#RRGGBB`, `#AARRGGBB` or one word of letters, on every element. The auditor's `ContextColor http://...` probe fails `TryValidate` and `EnsureAllowed`, and `ContentsCodec.TryLoad` returns the plain-text fallback without parsing.
- **Per-element table.** `AllowedAttributes` maps each element to its attributes and each attribute to a value check:
  - FlowDocument: `AllowDrop`, `PagePadding`, `NumberSubstitution.CultureSource`.
  - Inlines: `Foreground`, `Background`, `FontWeight`, `FontStyle`, `FontSize`, `Typography.Variants`.
  - Blocks: the inline set plus `TextAlignment`.
  - List: `MarkerStyle`, `StartIndex`.
  - Hyperlink: `NavigateUri` (at most 2048 characters, no leading brace) plus character formatting.
  - TextDecoration: `Location`.
  - `xml:space` and `xml:lang`, checked by shape. `xml:base` is refused.
  - Anything else is refused with "The attribute 'X' is not allowed on 'Y'."
- **Header comment rewritten.** It now describes both allowlists, the element allowlist and the per-element attribute value allowlist, and the R-1 reason.
- **R-4 closed by test.** `ItemEditService.Save` rejects a changed Contents that fails the allowlist, inside the transaction. Nothing is committed and the session history is kept. Empty Contents are valid. An unchanged stored string is written back without a re-check, so the T-4-04 fallback ITEM can still be saved.
- **Corpus extended.** `ContentsCorpus` has four new cases built by running the editor's own `EditingCommands` on a `RichTextBox`: "Bullets", "Numbering", "Indent" and "Editor shortcuts".

## Task Commits

1. **Task 1 (tracer): colour values.** RED `443047a` (test), GREEN `73a53aa` (feat). The tracer's `<verify>` was re-run green before expanding (end-of-phase mode, automated only).
2. **Task 2: per-element allowlist, corpus, header.** RED `48b3af5` (test), GREEN `97a60ec` (feat).
3. **Task 3: Save validates a changed Contents.** RED `bf6c40e` (test), GREEN `f6e8bdc` (feat).

## TDD Gate Compliance

Each task has a `test(05-01)` commit followed by a `feat(05-01)` commit. No REFACTOR commits were needed.

The RED evidence was judged by reading the results, not by the classifier. `gsd_run check tdd-red-evidence` has no adapter for the MSTest console format, and adding a JUnit logger would mean installing a package, which is excluded.

- **Task 1 RED:** 12 failed and 49 passed in `ContentsXamlTests`. The failures were exactly the 8 new reject rows and the 4 reason rows, each failing `Assert.IsFalse(TryValidate)` with "actual: true". There was no build or fixture error. The RED run used only `ContentsXamlTests`, so an unchecked ContextColor parse could not reach the network.
- **Task 2 RED:** 32 failed and 92 passed. The failures were exactly the new reject rows, the reason rows and the 2048-character test. The accept tests and the corpus, including the new cases, already passed.
- **Task 3 RED:** 1 failed and 21 passed. `Save_RejectsChangedContentsTheAllowlistRefuses_AndWritesNothing` failed with "no exception was thrown". The other two new tests are regression guards and passed already, as expected.

## Files Created/Modified

- `src/Todo2026.Core/Contents/ContentsXaml.cs`: `static partial`; `AllowedAttributes`, `CheckXmlAttribute`, the value grammars (`IsColour`, `IsFontWeight`, `IsFontSize`, `IsThickness`, language tag) and the rewritten header comment. The event-attribute denylist is removed because the allowlist now covers it.
- `src/Todo2026.Core/Backlog/ItemEditService.cs`: Contents validation in `Save`.
- `tests/Todo2026.Tests/ContentsXamlTests.cs`: the reject rows, the reason tests, and the accept tests for colours, NavigateUri shapes, the live-editor shape and the built-in shortcuts.
- `tests/Todo2026.Tests/ContentsCodecTests.cs`: ContextColor and UNC FontFamily rows in the `TryLoad` hostile list; the unparsable-value fallback test now uses `Foreground="Notacolour"`.
- `tests/Todo2026.Tests/Support/ContentsCorpus.cs`: the `ByEditorCommand` builder and four editor-made cases.
- `tests/Todo2026.Tests/ItemEditServiceTests.cs`: three Save tests.
- `tests/Todo2026.Tests/ItemPageContentsTests.cs`: one fixture now saves a real FlowDocument.

## Decisions Made

1. **Allowlist content comes from evidence, not only from the plan's minimum list.**
   - **What I checked:**
     - The attribute *names* in the one stored document in the dev data file (`src/Todo2026.App/bin/Debug/.../Data/Todo2026.db`), read-only. No text content was read or recorded.
     - Throw-away live `RichTextBox` probes. The probe file was deleted and never committed.
   - **What the real editor writes that the plan's minimum list did not have:**
     - `PagePadding="5,0,5,0"` on the FlowDocument (the RichTextBox sets it).
     - `xml:lang="it-it"` on every typed Run (the input language).
     - `xmlns:x`, already allowed.
     - Through the RichTextBox shortcuts the editor leaves enabled: `FontSize` (Ctrl+] / Ctrl+[), `Typography.Variants` (Ctrl+= / Ctrl+Shift+=) and `TextAlignment` (Ctrl+E/J/L/R).
   - **Decision:** all of these are allowed, each with a closed grammar. Without them every real document would fall back to plain text (T-5-04).
2. **Margin, Padding and TextIndent are refused.** Plan step 2 allowed them only if the probe showed them, and it did not. `IncreaseIndentation` on a paragraph wrote no attribute, with or without a window, and Ctrl+T is rebound to EditTitle in the editor.
3. **`Run Text` is allowed with any value.** The markup-extension rule still applies. This keeps the existing `{}`-escape test meaningful.
4. **Enum lists compare case-sensitively,** in the spelling XamlWriter writes. Regexes end in `\z`, not `$`, so a value cannot end in a newline (`&#10;`).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 / Rule 2: Correctness] The allowlist was widened beyond the plan's minimum content for attributes the live editor writes**
- **Found during:** Task 2, step 1 probe.
- **Issue:** The plan's list did not have `PagePadding`, `xml:lang`, `FontSize`, `Typography.Variants` or `TextAlignment` on Paragraph. The real data file and the live probes show the editor writes them. Refusing them would break the must-have "a document the editor wrote is never refused".
- **Fix:** Added each with a closed grammar. Added the "Editor shortcuts" corpus case and `TryValidate_AcceptsTheShapeOfADocumentTheLiveEditorStored`.
- **Files modified:** `ContentsXaml.cs`, `ContentsCorpus.cs`, `ContentsXamlTests.cs`.
- **Commit:** `48b3af5`, `97a60ec`.

**2. [Rule 1: Test fixture] `TryLoad_OfAnAllowedDocumentWithAnUnparsableValue_FallsBackToItsText`**
- **Issue:** The test used `FontWeight="Gigantic"` and asserted that the whitelist does not judge values. D-15 now refuses that value on purpose.
- **Fix:** The test now uses `Foreground="Notacolour"`, which has the right shape but no known colour, so it still covers the WPF parse-failure fallback.
- **Commit:** `48b3af5`.

**3. [Rule 1: Test fixture] `ItemPageContentsTests.Save_WithUnsyncedTyping_SavesWhatWasTyped`**
- **Issue:** The fake editor's Contents was the bare string "typed", which is not a FlowDocument, so Save validation (R-4) now refuses it.
- **Fix:** The fixture saves a real minimal FlowDocument and the test still checks the same behaviour.
- **Commit:** `f6e8bdc`.

**4. [Scope: small] Extra test rows beyond the plan**
- Extra reject rows: CommandTarget, Cursor, Name, NavigateUri on a Run, NavigateUri with a leading brace, enum and number shape rows, xml:base, xml:lang.
- An "empty colour" reject row, from the plan's `<behavior>` ("" is refused).
- A "UNC FontFamily" row in the codec hostile list.

**Total deviations:** 3 auto-fixed (1 correctness, 2 test fixtures) plus extra test rows.
**Impact:** Every deviation is needed so that editor-written documents keep loading. The security goal is unchanged: no attribute reaches a type converter unless it has an entry and a closed value shape.

## Issues Encountered

- WPF's `IncreaseIndentation` on a plain paragraph writes no attribute, live or not. The "Indent" corpus case therefore stores only `AllowDrop`. A list item could not be nested this way without layout, and that path is unreachable in the app anyway because Ctrl+T is rebound and Tab moves focus.
- None of the known focus-flake class appeared; verify passed first time.

## Open question (not a spec conflict; for the USER)

- ui-ux-specs 2.4 "Contents editor" names only the toolbar and `Ctrl+B`/`Ctrl+I`/`Ctrl+U`. The RichTextBox's other built-in shortcuts are still live in the editor: lists (Ctrl+Shift+L/N), alignment (Ctrl+E/J/L/R), font size (Ctrl+]/Ctrl+[), sub/superscript (Ctrl+=/Ctrl+Shift+=) and DecreaseIndentation (Ctrl+Shift+T).
- The spec neither allows nor forbids them. This plan accepts what they write, so no document is refused.
- If the USER wants them gone, a later plan can unbind them, and the allowlist entries for `FontSize`, `Typography.Variants` and `TextAlignment` can then be removed after a data check.
- Proposed write-back (ui-ux-specs 2.4, append): "The editor's other built-in RichTextBox shortcuts (lists, alignment, font size, subscript and superscript) stay available; what they write is part of the stored Contents format."

## Decisions needing spec write-back

1. **architectural-decisions.md 1.4 "ITEM Contents format"**, append (D-15, this plan; widened by decision 1 above):
   ```diff
   + The allowlist also fixes, per element, which attributes may appear and the shape of their values: colours as #RGB,
   + #ARGB, #RRGGBB, #AARRGGBB or one colour name; closed lists for font weights, font styles, typography variants,
   + text alignment, list markers, decoration locations and the FlowDocument's AllowDrop and number-substitution source;
   + plain numbers for font size, list start index and page padding; xml:space and a language tag in xml:lang; a
   + Hyperlink carries only NavigateUri (at most 2048 characters). Any other attribute (FontFamily, Command, TargetName,
   + ToolTip, Style, Margin, ...) is refused. Save checks a changed Contents against the same allowlist; unchanged
   + stored Contents are written back as they are.
   ```
2. **ui-ux-specs.md 2.4 "Contents editor"**: the optional sentence from the open question above, only if the USER keeps the built-in shortcuts.

## Threat Flags

None. The plan adds no new surface; it narrows an existing trust boundary (T-5-01, T-5-02, T-5-03 and T-5-04 are mitigated by the tests above; T-5-SC: no package added).

## User Setup Required

None.

## Next Phase Readiness

- Embedded links can be activated (plans 05-04 and 05-05). The stored Contents can no longer carry a value that fetches a URL at parse time. `NavigateUri` is only shape-checked here; the open-time check in 05-04 stays authoritative.
- 04-SECURITY R-1 and R-4 are ready to be closed by `/gsd-secure-phase 05`.

## Self-Check: PASSED

- All 6 task commits (443047a, 73a53aa, 48b3af5, 97a60ec, bf6c40e, f6e8bdc) are on HEAD; the modified files exist.
- Acceptance greps:
  - Task 1: ContextColor 6, AcceptsEveryColourShape 1, codec ContextColor 1.
  - Task 2: AllowedAttributes 4, "attribute value" 5, Bullets/Numbering/Indent 3, FontFamily 3.
  - Task 3: TryValidate 1, Save tests 2.
- `scripts/verify.ps1` printed VERIFY PASSED.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-25*
