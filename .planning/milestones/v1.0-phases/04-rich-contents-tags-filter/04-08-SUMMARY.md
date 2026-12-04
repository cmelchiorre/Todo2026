---
phase: 04-rich-contents-tags-filter
plan: 08
subsystem: ui
tags: [wpf, richtextbox, hyperlink, link-dialog, toolbar, palette, whitelist, flowdocument]

requires:
  - phase: 04-rich-contents-tags-filter
    provides: ContentsEditorView, IContentsEditor seam, Contents visit and dirty/sync (04-01); whitelist, ContentsCodec, ContentsCorpus (04-12); Style.Swatch, popup conventions (04-05)
provides:
  - LinkDialogViewModel / LinkDialogView (caption + target, new/edit headings, P4-09 validation), mapped in DialogOverlay
  - ContentsLinks (find, insert over selection, replace in place, caret after link; targets via NavigateUri.OriginalString)
  - IContentsEditor.GetLinkContext / ApplyLink and ItemPageViewModel.EditLinkCommand ("Set link" / "Edit link" page steps)
  - Contents toolbar (bold, italic, underline, text color, background color, link) and ContentsPalette (C# color data)
  - Style.IconToggle.Circular
  - ContentsXaml whitelist accepts the TextDecorations property element of an inline (the editor's underline)
affects: [04-07 tag bar (shares the page history, keeps ContentsLinkTests green), 05 link opening (ITEM-18: read OriginalString), 06 keyboard audit (color popups are mouse-driven)]

actuals:
  tokens: 52000
  tasks: 3
  commits: 7
commits: 7
plan_head_before: 8bf54a12366ed088631d3a98577763d2a40e34ec
plan_head_after: c086361ae963246afbfce8ab9344201d63d85278

tech-stack:
  added: []
  patterns:
    - "A link edit is applied under the editor's loading guard (never marks the Contents dirty); the page serializes and records it as its own step"
    - "Toolbar controls are Focusable=False; formatting from a toolbar gives the focus back to the editor so it belongs to an 'Edit contents' visit"
    - "TextRange.ApplyPropertyValue refuses UnsetValue: a local color is taken away by marking the selection with a private brush and clearing every element that carries it"
    - "Colors reach the document only through frozen brushes built from C# palette data; no hex in XAML"

key-files:
  created:
    - src/Todo2026.App/Services/ContentsLinks.cs
    - src/Todo2026.App/Services/ContentsPalette.cs
    - src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml.cs
    - tests/Todo2026.Tests/ContentsLinkTests.cs
    - tests/Todo2026.Tests/LinkDialogViewModelTests.cs
    - tests/Todo2026.Tests/ContentsToolbarTests.cs
  modified:
    - src/Todo2026.Core/Contents/ContentsXaml.cs
    - src/Todo2026.App/ViewModels/IContentsEditor.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/Views/ContentsEditorView.xaml
    - src/Todo2026.App/Views/ContentsEditorView.xaml.cs
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - tests/Todo2026.Tests/ContentsXamlTests.cs
    - tests/Todo2026.Tests/ItemPageContentsTests.cs

key-decisions:
  - "Default / None palette entries clear the local value instead of writing the editor's color or a transparent brush: the stored document stays free of them"
  - "Toggle buttons are ToggleButton (UIA Toggle pattern) driven by Checked/Unchecked against the selection state, so a click, Space and UI Automation all format"
  - "Color swatches apply on Checked (click, Space, UI Automation select) and are unchecked again, so the same choice can be made twice; the popup closes after the click"
  - "The whitelist allows exactly one property element: <Run|Span|Bold|Italic|Underline|Hyperlink>.TextDecorations holding TextDecoration children"

patterns-established:
  - "Confirmed dialog result -> ApplyLink under _loading -> Serialize -> ContentsDirty=false -> Edit(name, ...)"
  - "Existing link: found from selection start (inside, directly before, or first link whose start the selection spans); new link keeps its selection as a tracked TextRange handle"

requirements-completed: [ITEM-06]

coverage:
  - id: D1
    description: "Select text, Ctrl+K (command / toolbar button), confirm a target: an embedded link is in the draft as page step 'Set link' and survives Save and a store reopen with the target verbatim (spaced, relative, UNC, URL with ? and #)"
    requirement: ITEM-06
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsLinkTests.cs#SelectingText_AndConfirmingALinkTarget_EmbedsItAsOneStepSetLink_AndItSurvivesSaveAndReopen"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsLinkTests.cs#CtrlK_IsBoundOnTheEditorView_TheToolbarButtonRunsTheSameCommand_AndItIsOffWhileADialogIsOpen"
        status: pass
    human_judgment: false
  - id: D2
    description: "Existing link edited in place ('Edit link'), Cancel changes nothing, no-selection insert at the caret, caption line breaks, typing after a link stays outside, link is its own step after the pending typing"
    requirement: ITEM-06
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsLinkTests.cs#TheCaretInsideAnExistingLink_OpensEditLinkPrefilled_AndConfirmingReplacesItInPlaceAsOneStepEditLink"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsLinkTests.cs#Cancel_ChangesNothing_NoStep_NoDraftChange"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsLinkTests.cs#TypingRightAfterANewLink_ContinuesOutsideTheLink"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsLinkTests.cs#ALinkEdit_CommitsThePendingTypingAsItsOwnStepFirst_SoUndoTakesTheLinkBackBeforeTheTyping"
        status: pass
    human_judgment: false
  - id: D3
    description: "Caption and target mandatory, target a path or URL (Uri.TryCreate RelativeOrAbsolute), disabled confirmation with the P4-09 hints"
    requirement: ITEM-06
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/LinkDialogViewModelTests.cs#ACaptionOrATargetThatIsEmptyOrWhiteSpace_DisablesTheConfirmation_WithTheMandatoryHint"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/LinkDialogViewModelTests.cs#ATargetThatIsNeitherAPathNorAUrl_DisablesTheConfirmation_WithThePathOrUrlHint"
        status: pass
    human_judgment: false
  - id: D4
    description: "Bold, italic, underline, text color and background color from C# palettes; toolbar never takes the focus; formats persist across Save and reopen and pass the whitelist"
    requirement: ITEM-06
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsToolbarTests.cs#AllTheFormats_SurviveSaveAndReopen_AndThePassTheWhitelist"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ContentsToolbarTests.cs#Bold_Italic_Underline_ApplyToTheSelection_ShowChecked_AndToggleOff_WithTheFocusStayingInTheEditor"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ContentsToolbarTests.cs#TextColors_HaveADefaultAndNamedDeepTones_EachReadableOnTheRaisedSurface"
        status: pass
    human_judgment: false
  - id: D5
    description: "Toolbar look and feel: calm row of round icons, readable soft color swatches, the 480-DIP Link dialog, links shown as underlined accent captions"
    verification: []
    human_judgment: true
    rationale: "Visual judgement (the human-check of Task 3): not asserted pixel-wise"

duration: 55min
completed: 2026-11-20
status: complete
---

# Phase 4 Plan 08: Contents links and formatting toolbar Summary

**Ctrl+K and a toolbar button open a "Link" dialog that embeds a Hyperlink (target kept verbatim via OriginalString) as its own "Set link" / "Edit link" page step, plus a calm round-button toolbar for bold, italic, underline, text color and background color from C# palettes, all persisted as whitelisted FlowDocument XAML.**

## Performance

- **Duration:** ~55 min
- **Tasks:** 3 (tracer + 2 TDD tasks), plus one Rule 1 whitelist fix
- **Commits:** 7 (3 RED, 4 GREEN) before this summary
- **Files:** 8 created, 10 modified

## Accomplishments

- **Tracer proven end to end:** select "rent portal", `EditLinkCommand` opens `LinkDialogViewModel` (Heading "Link", Caption prefilled, empty Target), confirming `C:\My Docs\a b.docx` leaves one Hyperlink whose `NavigateUri.OriginalString` is the typed target, the draft changed, page Undo reads "Undo: Set link", `ContentsDirty` false. The same holds for `Files\2026\11\note-1.docx`, `\\server\share\x y.txt` and `https://example.com/a?b=1#c`, through Save, a new page and a store reopened from its folder; the stored string passes the whitelist and `ToPlainText` shows neither caption nor target.
- **Alternate flows:** caret inside a link (or selection that starts inside, directly before, or spans the start of a link) opens "Edit link" prefilled and replaces it in place; Cancel changes nothing and records no step; no selection and no link inserts at the caret with an empty caption; a multi-paragraph selection becomes a single-spaced caption.
- **Page history:** the open Contents visit is committed first as its own "Edit contents" step, then "Set link"/"Edit link" is pushed; Undo takes back the link before the typing. The editor's native undo is emptied after a link edit.
- **Toolbar:** Bold, Italic, Underline toggles (state follows the selection, also after Ctrl+B/I/U), Text color and Background color popups with round swatches (Default / None included), Link button; every control `Focusable=False`.
- **No link is opened:** `IsDocumentEnabled=False`, no navigation handler, `grep -rl "Process.Start" src` prints nothing.

## Task Commits

| Task | Phase | Commit | What |
| --- | --- | --- | --- |
| 1 Tracer | RED | adc8281 | ContentsLinkTests + compiling skeleton (fails: "The link dialog is not open") |
| 1 Tracer | GREEN | 2b060ed | ContentsLinks, link dialog, EditLinkCommand, toolbar link button, Ctrl+K |
| 2 | RED | fdd044f | LinkDialogViewModelTests + alternate-flow link tests (8 fail on the missing validation) |
| 2 | GREEN | d872f8c | Validation: both fields mandatory, target a path or URL |
| 3 | RED | 677cab4 | ContentsToolbarTests + empty-palette skeleton (10 fail) |
| 3 (fix) | RED | 6dfe0ec | Whitelist tests for the TextDecorations property (3 fail) |
| 3 | GREEN | c086361 | Palettes, toggles, swatch popups, Style.IconToggle.Circular, whitelist fix |

## TDD record

- **RED Task 1:** `ContentsLinkTests` (4 DataRows + Ctrl+K test) fail with `The link dialog is not open` (the skeleton `EditLinkCommand` does nothing): the targeted assertion, not a build or fixture fault. Semantic assessment: the target test executed and failed on the planned behavior.
- **RED Task 2:** 8 of 29 tests fail on `Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null))` / the missing hint / `CanExecuteChanged` (validation absent). The edit-in-place, Cancel, caret-insert and typing-after-link tests were already green because the tracer implementation delivered those flows; they stay as regression tests. Two expectation errors in my own tests (expected `"…portal today"` and `"xtoday"`) were corrected before the RED commit.
- **RED Task 3:** palette tests fail on assertions (empty palettes), toolbar tests fail on the missing controls (`No … with automation id`); whitelist tests: 3 accept-rows fail, all reject-rows already pass.
- **GREEN:** 975 passed, 2 skipped (pre-existing `Theme_LoadsAndInterResolves`, `IconStroke_FollowsInheritedForeground`), 0 failed.

## Palette values

Text colors (contrast against Color.SurfaceRaised #FFFFFF): Default #1F2A44 (14.26), Indigo #3F4FA0 (7.40), Plum #7A3B78 (7.71), Forest #2E6B47 (6.34), Brick #A3402B (6.31), Ochre #8A5A00 (5.93), Teal #1F6B75 (6.14).

Background colors (contrast under Color.TextPrimary #1F2A44): None #FFFFFF (14.26, swatch only), Mint #D4EFDF (11.69), Butter #FFF0B8 (12.50), Peach #FFDCC8 (11.08), Lilac #E2DAF5 (10.58), Sky #D2E5FA (11.09), Rose #F9D5DC (10.58).

## Caret after a link (assumption A3)

Both after inserting a new link and after editing one in place, the caret is placed at `link.ElementEnd.GetNextInsertionPosition(Forward)`; a real `TextInput` of "x" lands outside the Hyperlink (caption unchanged, text `Pay at rent portalx today`). No known limitation was found at these positions. Not covered: the user moving the caret back to the very end of the caption with the arrow keys and typing there (WPF's standard behavior may extend the link; not tested).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The 04-01 whitelist refused the editor's own underline**
- **Found during:** Task 3 (persistence test)
- **Issue:** Ctrl+U and the toolbar underline serialize as `<Run.TextDecorations><TextDecoration Location="Underline" /></Run.TextDecorations>`; the whitelist rejects every property element, so any document with an underline would open as plain text and silently lose all its formatting (the plan's own truth "all formatting ... passes the Core whitelist").
- **Fix:** `ContentsXaml` now accepts exactly `<Run|Span|Bold|Italic|Underline|Hyperlink>.TextDecorations` directly inside that inline, holding only `TextDecoration` children; every other property element, nested property element, foreign owner, stray `TextDecoration` and markup extension is still refused (9 reject rows + 3 accept rows in `ContentsXamlTests`).
- **Files modified:** `src/Todo2026.Core/Contents/ContentsXaml.cs`, `tests/Todo2026.Tests/ContentsXamlTests.cs`
- **Commits:** 6dfe0ec (RED), c086361 (GREEN)

**2. [Rule 1 - Bug] `TextRange.ApplyPropertyValue` refuses `DependencyProperty.UnsetValue`**
- **Found during:** Task 3
- **Issue:** clearing the color for "Default" / "None" threw `ArgumentException`. The plan said "Default applies the editor's own foreground, None a transparent background", which would bake a color attribute into the stored XAML.
- **Fix:** mark the selection with a private frozen brush inside one change block, then clear the local value of every element carrying that brush. Default and None store nothing (asserted: no `Foreground` / `Background` in the serialized document).
- **Commit:** c086361

**3. [Rule 3 - Blocking] Files outside `files_modified`**
- `ItemPageViewModel.cs`: one line in `OnDialogsChanged` (`EditLinkCommand.NotifyCanExecuteChanged()`) so the command follows `DialogHost.IsOpen`; `tests/Todo2026.Tests/ItemPageContentsTests.cs`: the `FakeEditor` implements the two new `IContentsEditor` members; `tests/Todo2026.Tests/ContentsXamlTests.cs`: the whitelist rows above.

**4. [Test environment] An awaited dialog resumes on the dispatcher**
- On the WPF test thread the `EditLinkCommand` continuation is posted, so `CanExecute` is false until the dispatcher runs; the Ctrl+K test calls `DoEvents()` after Cancel. Not a product problem.

### Design choices within the plan

- Toggle buttons are `ToggleButton` + `Checked`/`Unchecked`, so UI Automation's Toggle pattern formats too; `Style.IconToggle.Circular` is new in `Buttons.xaml`.
- Embedded links are drawn as underlined captions in the accent color by an implicit `Hyperlink` style in `ContentsEditorView.xaml` (a resource, never stored in the document).
- Toolbar formatting hands the focus back to the editor when it did not have it, so the change belongs to an "Edit contents" visit instead of a step-less draft change.
- A new link remembers its selection as a tracked `TextRange` handle, so it replaces the right text even if the selection moves while the dialog is open.

## Decisions needing spec write-back

Do not edit `.specs/` from this plan; the orchestrator batches these (from the plan, confirmed by what was built):

- **P4-07 + D-OPEN-3 (Contents toolbar), `ui-ux-specs.md` 1.20 -> 1.21, section 1.11 ITEM PAGE bullet (or 2.4 Rules):** "The Contents editor has a toolbar above it with bold, italic, underline, text color, background color and link (`EditItem.EditContent:EditLink`); its buttons do not take the keyboard focus. Text and background colors are chosen from fixed palettes (readable deep tones for text, soft pastels for the background) with a default entry each ("Default", "None") that removes the color. Bold, italic and underline also have the editor's standard shortcuts `Ctrl+B`, `Ctrl+I`, `Ctrl+U`." Note for the Phase 6 keyboard audit (UI-07): the color popups are mouse-driven.
- **P4-09 (link dialog texts), `ui-ux-specs.md` section 1.11 Dialogs:** "The link dialog has the heading "Link" ("Edit link" for an existing link), the fields "Caption" and "File path or URL", and the buttons Cancel and "Set link"; while either field is empty, or the target is neither a path nor a URL, "Set link" is disabled and a hint says "Enter a caption and a target." or "Enter a file path or a URL."; Esc cancels and Enter in a field confirms."
- **SW-3 / P4-12, `ui-ux-specs.md` section 2.1 page-history names:** add "Set link" and "Edit link"; a link edit is its own page step, after the pending typing of the Contents visit.
- **SC-3 (flag for Phase 5, no change now):** section 2.4 `EditItem.OpenLink` says a click on an embedded link opens it, but in an editable RichTextBox a click places the caret (links follow only with Ctrl+Click); Phase 5 decides. Targets are stored verbatim (`NavigateUri.OriginalString`), so Phase 5's opener must read OriginalString.
- **New, `architectural-decisions.md` section 1.4 (Contents storage):** the stored-Contents whitelist also admits the `TextDecorations` property element of an inline (`<Run.TextDecorations><TextDecoration Location="Underline"/>...`), because that is how the editor's underline is serialized; all other property elements stay refused.
- **New, `ui-ux-specs.md` section 1.11 (Contents link appearance):** an embedded link is shown as an underlined caption in the accent color.

## Threat Flags

| Flag | File | Description |
|------|------|-------------|
| threat_flag: whitelist-widened | src/Todo2026.Core/Contents/ContentsXaml.cs | One property element family (`<inline>.TextDecorations` with `TextDecoration` children, attributes still checked for markup extensions) is now accepted from stored XAML; covered by 9 reject rows. Mitigations T-4-01, T-4-22, T-4-23 hold (no event attributes, no foreign types, links never opened). |

## Known Stubs

None.

## Human check (end of phase)

Debug build, ITEM PAGE Contents: a calm row of round icon buttons above the editor (bold, italic, underline, text color, background color, link); selecting a word and clicking bold keeps the caret in the editor; the color popups show round swatches (the "Default" and "None" swatches are only identified by their tooltip: judge whether that is enough); Ctrl+K opens the 480-DIP "Link" dialog with Caption and "File path or URL"; the link shows as an underlined accent caption; colors stay soft and readable.

## Self-Check: PASSED

- Created files present: `ContentsLinks.cs`, `ContentsPalette.cs`, `LinkDialogViewModel.cs`, `LinkDialogView.xaml(.cs)`, `ContentsLinkTests.cs`, `LinkDialogViewModelTests.cs`, `ContentsToolbarTests.cs`.
- Commits adc8281, 2b060ed, fdd044f, d872f8c, 677cab4, 6dfe0ec, c086361 are ancestors of HEAD.
- `scripts/verify.ps1` printed `VERIFY PASSED` (975 passed, 2 skipped, 0 failed).
- Acceptance greps: `CreateScoped(ActionRegistry.EditItemEditLink` 1, `LinkDialogViewModel` in DialogOverlay 1, `OriginalString` 3, `Uri.TryCreate` 1, `Enter a caption and a target.` 1, toolbar ids 5, hex in ContentsEditorView.xaml 0, `Process.Start` none.
