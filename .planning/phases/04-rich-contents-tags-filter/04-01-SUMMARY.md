---
phase: 04-rich-contents-tags-filter
plan: 01
subsystem: ui
tags: [wpf, richtextbox, flowdocument, xaml, litedb, whitelist, undo]

requires:
  - phase: 03-item-page-core
    provides: ItemDraft, ItemPageViewModel page history (focus visits, native undo), ItemEditService
provides:
  - ContentsXaml whitelist (Core, WPF-free) run before every XamlReader.Parse
  - ContentsCodec (XamlWriter.Save with canonical empty "", Load behind the whitelist)
  - Contents as part of ItemDraft (From, ApplyTo, value equality)
  - ContentsEditorView (RichTextBox, ItemPage.Contents, "Add content…" prompt) under the Description
  - Contents focus visit = one page step "Edit contents", dirty flag + 300 ms debounce + forced sync
affects: [04-08 contents toolbar and links, 04-09 Up/Down focus, 04-12 contents hardening, 04-06 filter]

actuals:
  tokens: 21000
  tasks: 2
  commits: 3
commits: 3
plan_head_before: cdd4b3e007f3fff0e17d330cf9ee7580d87b814f
plan_head_after: 2186415e67e1691f8bf49d893f93f323d70d4de1

tech-stack:
  added: []
  patterns:
    - "Stored XAML is validated by an XmlReader allowlist before any XamlReader.Parse"
    - "On-demand serialization: dirty flag + 300 ms debounce, forced sync at Save/Close/Undo/Redo/blur"
    - "IContentsEditor seam keeps the page view model free of WPF types"
    - "Canonical empty Contents is the empty string, never an empty-paragraph document"

key-files:
  created:
    - src/Todo2026.Core/Contents/ContentsXaml.cs
    - src/Todo2026.App/Services/ContentsCodec.cs
    - src/Todo2026.App/ViewModels/IContentsEditor.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs
    - src/Todo2026.App/Views/ContentsEditorView.xaml
    - src/Todo2026.App/Views/ContentsEditorView.xaml.cs
    - tests/Todo2026.Tests/ItemPageContentsTests.cs
  modified:
    - src/Todo2026.Core/Backlog/ItemDraft.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs
    - src/Todo2026.App/Views/ItemPageView.xaml
    - src/Todo2026.App/Resources/Styles/Inputs.xaml
    - src/Todo2026.App/Resources/Tokens/Tokens.xaml

key-decisions:
  - "Empty editor serializes to \"\" so type-then-delete leaves the draft equal to the persisted ITEM"
  - "The empty-editor prompt is drawn by a small non-TextBlock control (ContentsPrompt) so the page's 'no text but the fields' test keeps holding unchanged"
  - "RunSyncTick is public (not internal): the test project has no InternalsVisibleTo"

patterns-established:
  - "Contents visit: GotKeyboardFocus -> BeginTextEdit(Contents); LostKeyboardFocus -> EndTextEdit + native undo reset"
  - "Page-driven reload: DraftRestored makes the editor reload Draft.Contents inside a loading guard"

requirements-completed: [ITEM-06, STORE-04]

coverage:
  - id: D1
    description: "Typed and bolded Contents are saved as FlowDocument XAML and come back from a new ITEM PAGE and from a store reopened from disk"
    requirement: ITEM-06
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageContentsTests.cs#TypedAndBoldedContents_AreSaved_AndComeBackFromANewPage_AndFromAReopenedStore"
        status: pass
    human_judgment: false
  - id: D2
    description: "Contents stored as XamlWriter output with the Core whitelist run before every parse; empty editor stores \"\""
    requirement: STORE-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageContentsTests.cs#Whitelist_AcceptsATextDocument_AndRejectsAnElementOutsideTheAllowlist"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageContentsTests.cs#ClearingTheEditor_AndSaving_StoresTheCanonicalEmptyString"
        status: pass
    human_judgment: false
  - id: D3
    description: "One page-history step 'Edit contents' per focus visit, native undo scoped to the visit, on-demand serialization"
    requirement: ITEM-06
    verification:
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageContentsTests.cs#OneFocusVisit_IsOneStep_AndPageUndoRedoReloadTheEditor_WithNoNativeUndoLeft"
        status: pass
      - kind: integration
        ref: "tests/Todo2026.Tests/ItemPageContentsTests.cs#TypingMarksDirty_TheDebounceTickSerializesIt_AndTheTimerFiresOnItsOwn"
        status: pass
    human_judgment: false
  - id: D4
    description: "Contents editor look: prompt, 2-DIP focus border, saved text in Inter at body size in the primary text color"
    verification: []
    human_judgment: true
    rationale: "Visual judgement (04-VALIDATION manual-only row): font, color and focus border are not asserted pixel-wise"

duration: 11min
completed: 2026-11-20
status: complete
---

# Phase 4 Plan 01: Contents editor spike Summary

**A RichTextBox Contents editor on the ITEM PAGE that stores XamlWriter FlowDocument XAML behind a Core XML allowlist, survives Save and a store reopen, and is one "Edit contents" step per focus visit with on-demand (dirty flag + 300 ms debounce) serialization.**

## Performance

- **Duration:** 11 min
- **Started:** 2026-11-20T12:56:08Z
- **Completed:** 2026-11-20T13:07:00Z
- **Tasks:** 2 (tracer + TDD task)
- **Files modified:** 14 (7 created, 7 modified)

## Accomplishments

- Tracer proven end to end: type, Ctrl+B (ToggleBold), Ctrl+S with the caret still in the editor, then a new ITEM PAGE and the store reopened from its folder show the same text in bold. Stored string starts with `<FlowDocument`, carries no `FontFamily` and no `Foreground` (the editor style supplies Inter, body size, primary color by inheritance), LastModifiedDate is today, BACKLOG ordering unchanged.
- `ContentsXaml.TryValidate/EnsureAllowed` (Core, `net10.0`, no WPF): FlowDocument root, WPF presentation namespace, 12 allowlisted elements, no property elements, no markup extensions, no XAML-language/event attributes, no PIs, `DtdProcessing.Prohibit` + `XmlResolver = null`, depth cap 64. The documents XamlWriter emits for typed and bolded text pass it.
- `ContentsCodec`: `Serialize` returns `""` for an empty editor; `Load` runs the whitelist before `XamlReader.Parse`. Never TextRange for storage, never normalizes on load.
- Page-history rules: all typing and formatting of one focus visit is ONE step "Edit contents" (pending step offered while typing); page Undo/Redo reload the editor from the restored draft and empty its native undo; Ctrl+Z / Ctrl+Y act only on the editor while it has focus.
- TextChanged never serializes: it marks dirty and restarts the 300 ms `SyncDelay` debounce; Save, Close, Undo, Redo and blur force the sync.

## Task Commits

1. **Task 1: Tracer (type, bold, save, reopen)** - `16f71d4` (feat)
2. **Task 2 RED: failing tests for the Contents visit** - `0e83d67` (test)
3. **Task 2 GREEN: Contents in the page history** - `2186415` (feat)

**Plan metadata:** committed with this SUMMARY (docs). No REFACTOR commit (nothing worth changing).

## TDD notes (Task 2)

- **RED (0e83d67):** 17 tests in `ItemPageContentsTests`, 6 failing on the planned assertions: pending step not named ("Undo: Edit contents" vs "Nothing to undo"), Close after type-then-delete asked instead of closing, no step for a visit (`PageUndoCount` 0 vs 1), native undo not routed to the editor ("abc" vs ""), debounce tick did nothing (still dirty), type-then-delete in the real editor stayed "changed". Semantic assessment: every failure is the target assertion for the intended behavior; no compile, load or fixture fault. The test commit contains two compile-only stubs (`ItemTextField.Contents`, an empty `ContentsEditorView.RunSyncTick`) so the tests compile; the machine classifier `gsd_run check tdd-red-evidence` was not run (MSTest console output is not one of its supported report formats; the plan is `type: execute`, not `type: tdd`).
- **GREEN (2186415):** all 17 pass; `scripts/verify.ps1` prints `VERIFY PASSED` (670 passed, 2 skipped; baseline 653).
- Task 1 is a tracer: tests and implementation are in one commit (a RED against types that did not exist would only be a compile error, which is not a valid RED).

## Files Created/Modified

- `src/Todo2026.Core/Contents/ContentsXaml.cs` - whitelist (T-4-01, T-4-02)
- `src/Todo2026.Core/Backlog/ItemDraft.cs` - `Contents` init property, `From`, `ApplyTo`
- `src/Todo2026.App/Services/ContentsCodec.cs` - Serialize/Load/IsEmpty
- `src/Todo2026.App/ViewModels/IContentsEditor.cs` - the seam (`Serialize`)
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs` - `ContentsDirty`, `MarkContentsDirty`, `SyncContents`, `AttachContentsEditor`
- `src/Todo2026.App/ViewModels/ItemPageViewModel.cs`, `.History.cs`, `.Close.cs` - `HasChanges`, sync in `TrySave`/`ConfirmLeaveAsync`/flush, `ItemTextField.Contents`, "Edit contents"
- `src/Todo2026.App/Views/ContentsEditorView.xaml(.cs)` - editor, prompt (`ContentsPrompt`), focus visit, debounce, native undo, reload
- `src/Todo2026.App/Views/ItemPageView.xaml` - editor under the Description
- `src/Todo2026.App/Resources/Styles/Inputs.xaml`, `Tokens/Tokens.xaml` - `Style.Input.RichText`, `Size.ContentsMinHeight` (160)
- `tests/Todo2026.Tests/ItemPageContentsTests.cs` - 17 tests (Unit with a fake editor, Wpf with the real view)

## Decisions Made

- Spike result: `ToggleBold` and typing through `AppendText` both raise `TextChanged` (formatting marks the Contents dirty); loading a document through `Editor.Document =` raised no dirty edit under the loading guard; the stored XAML of typed bold text carries no font, size or color.
- `ContentsPrompt` (a 40-line `Control` that draws text) instead of a `TextBlock` for "Add content…": the existing `ItemPageViewTests.Column_IsFullWidth_WithPlaceholdersAndNoLabels` scans the column for any `TextBlock` outside `TextBox`es, so a TextBlock prompt would have forced editing a test the plan says stays unchanged.
- The view releases the page on Unloaded (syncing first) and re-attaches on Loaded, so a re-hosted page never keeps stale handlers.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] The empty-editor prompt cannot be a TextBlock**
- **Found during:** Task 1 (design, before the first build)
- **Issue:** the plan asks for an overlaid TextBlock "Add content…", but `ItemPageViewTests.Column_IsFullWidth_WithPlaceholdersAndNoLabels` (must stay green unchanged) fails when the column holds any TextBlock outside a TextBox.
- **Fix:** `ContentsPrompt`, a `Control` subclass drawing the text with `FormattedText`, non-focusable, non-tab-stop, non-hit-testable, same font/secondary brush from tokens.
- **Files modified:** `ContentsEditorView.xaml`, `ContentsEditorView.xaml.cs`
- **Verification:** `ItemPageViewTests`, `TabStopTests`, `FocusVisualTests`, `DesignTokenTests` green.
- **Committed in:** 16f71d4

**2. [Rule 3 - Blocking] `RunSyncTick` is public, not internal**
- **Found during:** Task 2 (RED)
- **Issue:** the plan says to expose the tick handler as "an internal method"; the app has no `InternalsVisibleTo` for the test assembly, so internal would not compile in the tests.
- **Fix:** `public void RunSyncTick()` on the (already public) view.
- **Files modified:** `ContentsEditorView.xaml.cs`
- **Committed in:** 0e83d67 (stub), 2186415 (implementation)

**3. [Rule 3 - Blocking] Two compile-only stubs in the RED commit**
- **Found during:** Task 2 (RED)
- **Issue:** tests reference `ItemTextField.Contents` and the tick method, which the plan assigns to the GREEN step.
- **Fix:** both added as stubs in the RED commit with no behavior; all assertions fail on behavior, not on compilation.
- **Committed in:** 0e83d67

---

**Total deviations:** 3 auto-fixed (all blocking, no scope change). **Impact on plan:** none on behavior or must_haves.

## Issues Encountered

- The desktop was busy with other executors: `scripts/verify.ps1` failed twice (1 test, then 3; e.g. `ArchiveDeleteFlowTests.Esc_CancelsTheDialog_AndChangesNothing`), passed alone, and the next two full runs were green (670 passed). No persistent failure, none in Contents tests. Treated as the known desktop flake (STATE.md).

## Known Stubs

None. Known limitation owned by plan 04-12: if the stored Contents fail the whitelist or the parse, `ContentsCodec.Load` throws `FormatException` and opening the page fails (04-12 adds the plain-text fallback, keeps the raw string until the USER edits, and the rejection corpus). Also not here by design: toolbar and Ctrl+K links (04-08), Up/Down focus moves and caret-to-start on keyboard entry (04-09), plain-text paste (04-12).

## Decisions needing spec write-back

Nothing under `.specs/` was edited.

- **Page-history step name "Edit contents" (D-OPEN-5, part of SW-3):** `ui-ux-specs.md` 1.20 -> 1.21, section 2.1 (ITEM PAGE page-history step names): add "Edit contents" to the list of step names.
  ```diff
  - ... "Edit title", "Edit description", ...
  + ... "Edit title", "Edit description", "Edit contents", ...
  ```
- No spec change: canonical `""` for an empty editor, the 300 ms debounce, the `IContentsEditor` seam, `Size.ContentsMinHeight` are implementation details.
- SW-1 (plain text and the allowlist), D-OPEN-4 (paste) and the unreadable-Contents bullet are recorded by plan 04-12.
- Spec reading to mention: `architectural-decisions.md` 1.4 says Contents are "the XAML serialization of the FlowDocument"; this plan follows it exactly (`XamlWriter.Save`), no conflict found.

## Threat Flags

None beyond the plan's threat model (T-4-01, T-4-02, T-4-05 mitigated here: whitelist before every parse, DTD prohibited, no per-keystroke serialization; T-4-SC: no package added).

## Self-Check: PASSED

- Files: `ContentsXaml.cs`, `ContentsCodec.cs`, `IContentsEditor.cs`, `ItemPageViewModel.Contents.cs`, `ContentsEditorView.xaml`, `ContentsEditorView.xaml.cs`, `ItemPageContentsTests.cs` all exist.
- Commits `16f71d4`, `0e83d67`, `2186415` are on the branch; `git rev-list --count cdd4b3e..HEAD` = 3 before this SUMMARY.
- Acceptance greps: `XamlWriter.Save` 1, `ContentsXaml.EnsureAllowed` 1, `item.Contents = Contents` 1, `ItemPage.Contents` 1, `ContentsEditorView` in ItemPageView.xaml 1, `Size.ContentsMinHeight` 1, `Edit contents` 1, `SyncContents()` in Close.cs 1, `SyncDelay` 2.
- `scripts/verify.ps1`: `VERIFY PASSED` (670 passed, 2 skipped).

## Next Phase Readiness

- 04-12 builds on `ContentsXaml`, `ContentsCodec`, `ContentsEditorView`; 04-08 adds link members to `IContentsEditor` and the toolbar; 04-09 adds Up/Down focus moves. `plan_head_before: cdd4b3e007f3fff0e17d330cf9ee7580d87b814f`.

---
*Phase: 04-rich-contents-tags-filter*
*Completed: 2026-11-20*
