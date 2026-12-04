---
phase: 06-archive-settings-completion
plan: 21
subsystem: ui
tags: [wpf, keyboard, contents-editor, color-palette, focus, ui-07]

requires:
  - phase: 06-archive-settings-completion
    provides: "06-05 viewed ITEM PAGE gate (toolbar disabled, no Tab stops); 06-15 foreground helper for focus tests"
provides:
  - "Text color and Background color buttons of the Contents toolbar are Tab stops (after the tag entry, before the editor)"
  - "Keyboard path of both palettes: Space/Enter opens on the current color, arrows move a highlight, Enter/Space applies, Esc closes without a change, Tab closes and moves on"
  - "ContentsEditorView.IsHighlighted attached flag drawn as the keyboard ring by Style.Swatch and Style.Swatch.Label"
affects: [ui-ux-specs 1.11 write-back, phase 06 verification (UI-07)]

actuals:
  tokens: 10600
  tasks: 2
  commits: 3
plan_head_before: 91af658a11782125aa903b15d3e3a08d7c0ae54a
plan_head_after: 6d5952b51235bc2c9d1045c955050335404cbe00

tech-stack:
  added: []
  patterns:
    - "Palette keyboard model = tag-suggestion pattern: keyboard focus stays put, a highlight flag moves, keys are routed from the window PreviewKeyDown while a popup is open"
    - "Mouse press on a focusable toolbar button opens its popup from PreviewMouseLeftButtonDown (handled) so the editor keeps focus and selection"

key-files:
  created:
    - tests/Todo2026.Tests/ContentsColorKeyboardTests.cs
  modified:
    - src/Todo2026.App/Views/ContentsEditorView.xaml
    - src/Todo2026.App/Views/ContentsEditorView.xaml.cs
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - tests/Todo2026.Tests/ContentsToolbarTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs
    - tests/Todo2026.Tests/ItemPageFocusTests.cs

key-decisions:
  - "Palette keys are handled in the editor view's window-level PreviewKeyDown (same hook as the link tip), no registry row and no new shortcut"
  - "Space/Enter on a focused color button open the palette in that same handler (not through Button.Click), so the key down is consumed and no stray click follows"
  - "Focus returned to the editor by a toolbar action keeps the selection (_toolbarReturnsTheFocus); a Tab from a color button into the editor is a keyboard entry and puts the caret at the start (P4-04)"

patterns-established:
  - "IsHighlighted attached property on the view, consumed by control-template triggers in Buttons.xaml"

requirements-completed: [UI-07]

coverage:
  - id: D1
    description: "A text color can be chosen with the keyboard alone: Shift+Tab to the button, Space, arrows, Enter; the editor gets the focus back with its selection"
    requirement: UI-07
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ContentsColorKeyboardTests.cs#TextColor_CanBeChosenWithTheKeyboardOnly_AndTheEditorGetsTheFocusBackWithItsSelection"
        status: pass
    human_judgment: false
  - id: D2
    description: "Background palette, wrap-around, current-color highlight, Esc (page stays open, second Esc closes it), Tab, mouse-opened palette driven by keys in one Contents visit"
    requirement: UI-07
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ContentsColorKeyboardTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "Tab cycle: editable page tag entry, Text color, Background color, editor; viewed page contains neither color button"
    requirement: UI-07
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnAnEditableItemPage_VisitsTheTagEntry_TheTwoColorButtons_ThenTheContentsEditor"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnAViewedItemPage_VisitsOnlyInteractiveControls"
        status: pass
    human_judgment: false
  - id: D4
    description: "The highlighted swatch looks right (ring on the round swatch, accent border on the Default/None pill)"
    verification: []
    human_judgment: true
    rationale: "Visual check on the Debug build; the automated test only checks the ring element and the accent border are switched on"

duration: 95min
completed: 2026-12-02
status: complete
---

# Phase 6 Plan 21: Keyboard path for the Contents color palettes Summary

**Both Contents color palettes are now usable from the keyboard: the two color buttons are Tab stops, Space/Enter opens a palette with the selection's current color highlighted, arrows move a ringed highlight, Enter/Space applies it and returns to the editor with its selection, Esc closes without a change and without closing the ITEM PAGE.**

## Performance

- **Duration:** about 95 min
- **Tasks:** 2 of 2
- **Files modified:** 7 (1 created)

## Accomplishments

- Text color and Background color buttons are `Focusable`; bold, italic, underline and link stay non-focusable. A mouse press on a color button is handled in `PreviewMouseLeftButtonDown` and toggles the palette through the existing `PopupAnchorToggle`, so the keyboard focus (and the selection) stay in the editor and the mouse color change stays part of the open Contents visit.
- `ContentsEditorView.HandlePaletteKey` (window `PreviewKeyDown`): Space/Enter on a color button opens its palette; while one is open Left/Up and Right/Down call `MovePaletteHighlight(-1/+1)` (wrapping, "Default"/"None" first), Enter/Space apply through the same `ApplyColor` code as the mouse choice, Esc closes (handled), Tab closes (not handled). Arrows and other consumed keys never reach the editor or the page (T-06-51).
- On open, the highlight starts on the swatch whose color the whole selection has, else "Default"/"None" (also for a mixed selection).
- `Style.Swatch` shows its `FocusRing` and `Style.Swatch.Label` an accent border (the reserved `Border.Focus` thickness) when `ContentsEditorView.IsHighlighted` is set; tokens only.
- Tests: new `ContentsColorKeyboardTests` (13 rows, including the page-stays-open-on-first-Esc case on the real main window), renamed `ContentsToolbarTests.TheToolbarHasSixRoundButtons_OnlyTheTwoColorButtonsAreTabStops`, new editable-page Tab cycle test and viewed-page non-stop ids in `TabStopTests`.

## Task Commits

1. **Task 1 (tracer) + Task 2 behaviors: keyboard color palettes** - `c629b54` (feat)
2. **Task 2: Tab cycle tests of the editable and the viewed page** - `9596735` (test)
3. **Deviation fix: Tab from a color button keeps the caret-at-start rule** - `6d5952b` (fix)

## Decisions Made

See key-decisions above. Both palettes share one implementation, so Task 2's Background behavior needed no extra code beyond its tests.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Tab into the editor no longer put the caret at the start**
- **Found during:** `scripts/verify.ps1` (ItemPageFocusTests.TabFromTheTagEntry_PutsTheCaretAtTheStartOfTheContents failed on every run, unlike the flaky focus tests)
- **Issue:** The color buttons are inside the editor view, so `OnEditorGotKeyboardFocus` treated focus coming from them as "from inside" and kept the caret where it was (P4-04 regression). Also, the existing test assumed Tab from the tag entry reaches the editor directly.
- **Fix:** A Tab from a color button counts as an entry from another element; the focus a toolbar action gives back to the editor (`KeepTheEditorFocused`) is flagged and keeps the selection. The existing test now walks the two color buttons.
- **Files modified:** `src/Todo2026.App/Views/ContentsEditorView.xaml.cs`, `tests/Todo2026.Tests/ItemPageFocusTests.cs` (not in the plan's file list)
- **Commit:** `6d5952b`

**2. [Process] TDD order**
- The implementation was drafted before the tests, so there is no separate RED commit; the tests and the feature are in one commit per task. The tests were verified green and cover every behavior row of both tasks.

**3. [Rule 3 - Blocking] Analyzer errors (CA1822, CA1861)** fixed inline (static method, static readonly arrays).

## Issues Encountered

- WPF focus tests were flaky while another plan's test host ran on the same desktop: runs failed in changing, unrelated sets (calendar, tag suggestions, native undo, link tip, and the existing mouse-path ContentsToolbarTests rows). The final full gate was run when no other test host was running.
- Shared scratchpad: another agent's `verify1.txt` there was briefly read by mistake; the gate was rerun into a uniquely named file.

## Verification

- Filtered run (`ContentsColorKeyboard|ContentsToolbar|TabStop|ItemPageFocus`): 47 passed, 0 failed.
- `scripts/verify.ps1`: **VERIFY PASSED** (2301 passed, 0 failed, 2 ignored).
- Not run: the human check (Debug build: Shift+Tab twice, Space, arrows, Enter, Esc) is left to the end-of-phase verification.

## Decisions needing spec write-back

Not applied (specs are normative and need the USER's confirmation). `.specs/ui-ux-specs.md` 1.11, Contents editor bullet (D-29): replace "its buttons do not take the keyboard focus" and "The color popups are mouse-driven (Phase 6 keyboard audit, UI-07)." by: "The bold, italic, underline and link buttons do not take the keyboard focus. The text color and background color buttons are Tab stops before the editor; a click on them keeps the focus in the editor. `Space` or `Enter` on them opens the palette with the current color highlighted; while it is open the arrow keys move the highlight, `Enter` or `Space` applies the color to the selection and returns to the editor, `Esc` closes it without a change (that `Esc` does not close the ITEM PAGE), `Tab` closes it and moves on."

Additional point for the same write-back (refinement found while implementing): a Tab from a color button into the editor places the caret at the start like any keyboard entry (P4-04), while the editor taking the focus back after a color choice keeps the selection.

## Known Stubs

None.

## Threat Flags

None. T-06-51 mitigated: only Enter/Space apply a color; Esc and Tab close without a change; arrows are consumed while a palette is open.

## Self-Check: PASSED

- FOUND: tests/Todo2026.Tests/ContentsColorKeyboardTests.cs
- FOUND commits c629b54, 9596735, 6d5952b (ancestors of HEAD)
- grep "mouse-driven" in ContentsEditorView.xaml: 0; "MovePaletteHighlight" in xaml.cs: 3; "IsHighlighted" in Buttons.xaml: 2; "OnlyTheTwoColorButtonsAreTabStops" in ContentsToolbarTests.cs: 1; "ItemPage.Contents.TextColor" in TabStopTests.cs: 2
