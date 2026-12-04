---
phase: 02-backlog-core
plan: 09
subsystem: ui
tags: [wpf, xaml, focus-visual, styles, gap-closure]

requires:
  - phase: 01-foundation
    provides: Style.NavItem menu entry, Style.Input.Text, Style.Input.ReadOnly, design tokens
provides:
  - Menu entry highlight that fills the whole entry with Inset.Control padding around icon and label
  - Style.FocusVisual.NavItem, a keyboard-only focus ring on the entry bounds
  - Text inputs with a constant transparent Border.Focus border (focus only recolours it)
  - FocusVisualTests (5 tests)
affects: [02-backlog-core verification, UAT gap 3, review IN-03]

plan_head_before: 0004b643c465099b9bf99e1eb2000d5f21531c1e
plan_head_after: f9e6fc782d4cc63e82d44f77150ae01e12ec76f4

actuals:
  tokens: 5000
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Focus on a menu entry is a FocusVisualStyle (keyboard-only, no layout change), never a trigger on BorderThickness"
    - "Text inputs always reserve a Border.Focus border (transparent) and focus only swaps the brush"

key-files:
  created:
    - tests/Todo2026.Tests/FocusVisualTests.cs
  modified:
    - src/Todo2026.App/Resources/Styles/Navigation.xaml
    - src/Todo2026.App/Resources/Styles/Inputs.xaml
    - src/Todo2026.App/Resources/Styles/Page.xaml

key-decisions:
  - "Pill fills the whole entry; Inset.Control became the Padding of Style.NavItem applied as ContentPresenter margin"
  - "Keyboard focus on a menu entry is drawn through FocusVisualStyle, which WPF shows only for keyboard focus"
  - "Input borders are always Border.Focus thick and transparent; the focus trigger only sets BorderBrush"

requirements-completed: [BKLG-03]

coverage:
  - id: D1
    description: "The active DASHBOARD menu entry highlight fills the whole entry with 16/8 padding around icon and label"
    requirement: "BKLG-03"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/FocusVisualTests.cs#ActiveMenuEntry_HighlightFillsTheWholeEntry_WithInsetContent"
        status: pass
    human_judgment: true
    rationale: "The visual result (highlight and padding as the USER sees it) is judged in the UAT gap 3 re-check"
  - id: D2
    description: "Menu entry keyboard focus is one rounded accent ring on the entry bounds, keyboard-only, with no content movement"
    requirement: "BKLG-03"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/FocusVisualTests.cs#MenuEntry_FocusIsAKeyboardOnlyRingOnTheEntryBounds"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/FocusVisualTests.cs#MenuEntry_FocusDoesNotMoveTheContent"
        status: pass
    human_judgment: true
    rationale: "Whether the ring appears only after Tab and not after a click or Ctrl+1/2/3 is a real-keyboard behavior checked by the USER"
  - id: D3
    description: "Text inputs (capture dialog Title and Description, read-only Data Path) keep a constant border so focus does not move text or placeholder"
    requirement: "BKLG-03"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/FocusVisualTests.cs#TextInputs_KeepAConstantBorder_AndOnlyRecolorItOnFocus"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/FocusVisualTests.cs#TextInput_FocusDoesNotMoveItsText"
        status: pass
    human_judgment: false

duration: 20min
completed: 2026-11-15
status: complete
---

# Phase 02 Plan 09: Menu highlight and focus rings Summary

**The active menu entry is one full-size indigo highlight with 16/8 padding and a keyboard-only focus ring (FocusVisualStyle) on the entry bounds, and text inputs reserve a constant transparent 2 DIP border so focus no longer shifts their text.**

## Performance

- **Duration:** about 20 min
- **Completed:** 2026-11-15T11:57Z
- **Tasks:** 2 (Task 1 tracer, Task 2 auto), both TDD
- **Files modified:** 4 (1 created, 3 modified)

## Accomplishments

- UAT gap 3: `Style.NavItem` no longer pads the outer border. The `Pill` now fills the whole entry and the `ContentPresenter` carries `Margin="{TemplateBinding Padding}"` (`Inset.Control`, 16 left/right, 8 top/bottom). The focus border trigger (and its 2 DIP content shift) is gone; focus is the new `Style.FocusVisual.NavItem` (rounded `Radius.Card`, `Border.Focus`, `Brush.Accent`, no margin) wired through the `FocusVisualStyle` setter. WPF draws it only for keyboard focus, so a click or Ctrl+1/2/3 shows no second outline.
- Review IN-03: `Style.Input.Text` (Inputs.xaml) and `Style.Input.ReadOnly` (Page.xaml, identical defect) keep `BorderThickness="{StaticResource Border.Focus}"` with `BorderBrush="{x:Static Brushes.Transparent}"`; the focus trigger only sets `BorderBrush` to `Brush.Accent`.
- `FocusVisualTests` with 5 tests (2 Unit, 3 Wpf).

## TDD record

### RED (Task 1, commit 110122f, run at HEAD 0004b64 with the tests only)

`dotnet test ... --filter "FullyQualifiedName~FocusVisualTests"`: Failed 3, Passed 0, Total 3. Each failed on the planned assertion:

- `ActiveMenuEntry_HighlightFillsTheWholeEntry_WithInsetContent`: "the highlight is as wide as the entry", expected 240, actual 208 (the Pill sat inside the 16 DIP padding).
- `MenuEntry_FocusIsAKeyboardOnlyRingOnTheEntryBounds`: no `FocusVisualStyle` setter on `Style.NavItem` (`Sequence contains no matching element`).
- `MenuEntry_FocusDoesNotMoveTheContent`: "content x", expected 16, actual 18 (keyboard focus was real in this run, so the assertion was live).

Semantic assessment: the target tests executed, were discovered (3 of 3), and failed on the planned assertions for the intended reason (no build failure, no fixture fault).

### RED (Task 2, commit 4164d5a)

Filter `FocusVisualTests`: Failed 2, Passed 3 (the Task 1 tests stay green), Total 5:

- `TextInputs_KeepAConstantBorder_AndOnlyRecolorItOnFocus`: `Style.Input.Text: constant border thickness`, expected `{StaticResource Border.Focus}`, actual `{StaticResource Border.None}`.
- `TextInput_FocusDoesNotMoveItsText`: "text x", expected 0, actual 2 (real keyboard focus, text moved 2 DIPs).

### GREEN

- After commit a658ed5 (Navigation.xaml): filter `FocusVisualTests|DesignTokenTests`: 18 passed, 0 failed.
- After commit f9e6fc7 (Inputs.xaml, Page.xaml): filter `FocusVisualTests|DesignTokenTests|CreateItemFlowTests`: 24 passed, 0 failed.
- `scripts/verify.ps1`: `VERIFY PASSED` (386 passed, 2 skipped, 0 failed) in this worktree.

Tracer gate (auto, end-of-phase mode): the tracer `<verify>` carries a `<human-check>`; per the plan notes it is deferred to the end-of-phase list below. The automated part was re-run green before Task 2 started.

### Acceptance criteria (re-run after the last change)

- `Style.FocusVisual.NavItem` occurrences in Navigation.xaml: 2 (baseline 0): PASS
- `Property="BorderThickness"` in Navigation.xaml, Inputs.xaml, Page.xaml: 0, 0, 0 (baseline 1, 1, 1): PASS
- `Brushes.Transparent` in Inputs.xaml: 1, in Page.xaml: 1 (baseline 0, 0): PASS
- `class FocusVisualTests` in the test file: 1: PASS; `TextInputs_KeepAConstantBorder_AndOnlyRecolorItOnFocus` named in the file: 1: PASS
- All `DesignTokenTests` pass in the verify filter: PASS

## Commits

| Commit | Type | Description |
| --- | --- | --- |
| 110122f | test(02-09) | failing menu highlight and focus ring tests (RED, Task 1) |
| a658ed5 | feat(02-09) | menu highlight fills the entry, keyboard-only focus ring (GREEN, Task 1) |
| 4164d5a | test(02-09) | failing constant input border tests (RED, Task 2) |
| f9e6fc7 | fix(02-09) | text inputs keep a constant border, focus only recolours it (GREEN, Task 2) |

## Deviations from Plan

None - plan executed exactly as written. The files touched are exactly the plan's `files_modified`.

Observation, not a deviation: the first `scripts/verify.ps1` run failed one unrelated test, `KeyboardFlowTests.CtrlN_Enter_Esc_CreateOpenAndCloseTheItem` ("Dialog.Overlay" still shown after Enter). The test passed alone 3 of 3 times and the second full `verify.ps1` run passed. Two sibling agents were running their own test suites on the same desktop at that time, and that test depends on key and focus handling, so a foreground/focus race between concurrent WPF test processes is the likely cause. It is pre-existing flakiness sensitivity and not caused by the style changes (the Enter path does not touch these styles); noted for the verifier, nothing was changed.

## Authentication Gates

None.

## Known Stubs

None.

## Threat Flags

None. T-2-26 is mitigated: the ring lies on the control bounds, shows only for keyboard focus and moves no layout (FocusVisualTests).

## Decisions needing spec update

Both are proposals for the USER's confirmation; `.specs/` was not edited (CLAUDE.md: Spec-first, decisions are recorded after confirmation, version bumped). Note: `ui-ux-specs.md` v1.16 §1.10 already states the keyboard-focus-ring rule this plan implements, so the §2.2 addition below should be reconciled with it when applied.

1. `ui-ux-specs.md` §2.2 Rules, add:

```diff
+ The highlight fills the whole entry (inset 16/8 around icon and label). Keyboard focus on an entry is a rounded
+ `Color.Accent` ring on the entry bounds, shown only for keyboard navigation; on the active entry it coincides with
+ the highlight edge.
```

2. `ui-ux-specs.md` §1.7 Controls, add:

```diff
+ Focus on an input is a 2 DIP `Color.Accent` border that is always reserved (transparent while unfocused), so
+ focusing never moves the content.
```

Open accessibility point for the USER: keyboard focus on the already active menu entry is not visually distinct from its highlight, because the focus ring coincides with the highlight edge. An alternative is possible if the USER wants it: an inner `Color.SurfaceRaised` ring on the active entry.

## Human checks (end of phase)

Not performed by the executor; the verifier collects them.

1. UAT gap 3 re-check (Debug build, normal start): (1) click the Archive entry: the indigo highlight fills the whole entry with visible padding around the icon and the label (about 16 DIPs left, 8 above and below) and nothing else is outlined; (2) press Ctrl+2, Ctrl+3, Ctrl+1: only the highlight moves, no outline appears around any entry; (3) press Tab until a menu entry has keyboard focus: one rounded indigo ring lies exactly on that entry's edge (on the active entry it coincides with the highlight edge); the icon and label never move.
2. Debug build: open the capture dialog and click from Title to Description and back: the typed text and the placeholder do not jump when a field gains its indigo ring (also check the Data Path field on SETTINGS).

## Next Phase Readiness

Plan 02-09 is independent (wave 1, no dependencies). Nothing blocks the other gap-closure plans.

## Self-Check: PASSED

- tests/Todo2026.Tests/FocusVisualTests.cs, Navigation.xaml, Inputs.xaml, Page.xaml exist and carry the changes.
- Commits 110122f, a658ed5, 4164d5a, f9e6fc7 are ancestors of HEAD; `git rev-list --count 0004b64..f9e6fc7` = 4.
- `scripts/verify.ps1` prints `VERIFY PASSED`.
