---
phase: 04-rich-contents-tags-filter
plan: 04
subsystem: ui
tags: [wpf, wcag, contrast, tag-badge, action-registry, heroicons, stylegeometry]

requires:
  - phase: 03-item-page
    provides: ActionRegistry rows of the ITEM PAGE, ActionKeyBindings.CreateScoped, the token/style dictionaries and DesignTokenTests
provides:
  - TagContrast (WCAG luminance, ratio, PickTextColor) and TagColors (palette, PickUnused) in Core, WPF-free
  - TagBadgeViewModel, TagBackgroundConverter, TagForegroundConverter and Style.TagBadge (TagBadge.xaml, merged in Theme.xaml)
  - the twelve Phase 4 Action Registry rows (filter, tag bar, Contents, Settings TAG rows) in ActionRegistry.All
  - eight Heroicons v2.2.0 outline icons with tag and SHA-256 of each source SVG
affects: [04-05, 04-06, 04-07, 04-08, 04-09, 04-13, 04-14]

actuals:
  tokens: 11400
  tasks: 3
  commits: 8
plan_head_before: cdd4b3e007f3fff0e17d330cf9ee7580d87b814f
plan_head_after: ccff367c475a49c92f144272109347b9461b5cb0

tech-stack:
  added: []
  patterns:
    - "TAG and badge colors are C# data and reach XAML only through converter bindings (DesignTokenTests keep Tokens.xaml at 13 colors)"
    - "Frozen brushes cached per upper-case hex in one internal helper (TagBrushes), converters never throw on bad input"
    - "Field-scoped registry rows get their own Surface (Backlog.FilterField, EditItem.TagBar, EditItem.Contents)"
    - "README icon rows of the form '| Icon.X | name | tag | sha256 |' keep IconTests data-driven"

key-files:
  created:
    - src/Todo2026.Core/Tags/TagContrast.cs
    - src/Todo2026.Core/Tags/TagColors.cs
    - src/Todo2026.App/ViewModels/TagBadgeViewModel.cs
    - src/Todo2026.App/Views/TagBrushConverters.cs
    - src/Todo2026.App/Resources/Styles/TagBadge.xaml
    - tests/Todo2026.Tests/TagContrastTests.cs
    - tests/Todo2026.Tests/TagColorsTests.cs
    - tests/Todo2026.Tests/TagBadgeRenderingTests.cs
    - tests/Todo2026.Tests/Phase4ActionRowsTests.cs
  modified:
    - src/Todo2026.App/Resources/Theme.xaml
    - src/Todo2026.App/Resources/Tokens/Icons.xaml
    - src/Todo2026.App/Resources/Icons.README.md
    - src/Todo2026.Core/Actions/ActionRegistry.cs

key-decisions:
  - "TagContrast.PickTextColor takes both candidate colors from the caller as hex strings; Core holds no color literal"
  - "The neutral badge is judged by the Neutral brush color, so it follows the same contrast rule as a real TAG (P4-08)"
  - "Palette: 11 pastels (luminance 0.628-0.860) and 5 deep tones (0.047-0.092); the neutral lavender is not in TagColors.cs at all, not even in a comment"
  - "Style.TagBadge sets Background, TextElement.Foreground, CornerRadius, Padding, Margin only; AutomationProperties.ItemStatus is left to the plans that place the badge"

patterns-established:
  - "Tracer slice first: failing end-to-end badge test, then converters, style and Theme merge"
  - "Wpf style tests render the element in a real Window (a Style is applied only to an element in a tree)"

requirements-completed: [UI-05, ITEM-03]

coverage:
  - id: D1
    description: "A TAG badge rendered with Style.TagBadge has the TAG color as background and the higher-contrast of TextPrimary / SurfaceRaised as text; a missing or malformed color gives the neutral Lavender badge"
    requirement: UI-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/TagBadgeRenderingTests.cs#DarkTagColor_GetsTheTagBackground_AndTheSurfaceRaisedText"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/TagBadgeRenderingTests.cs#MissingOrMalformedColor_RendersTheNeutralLavenderBadge"
        status: pass
    human_judgment: false
  - id: D2
    description: "TagContrast implements the WCAG relative luminance and contrast ratio exactly, with the tie rule"
    requirement: UI-05
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/TagContrastTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "The TAG palette is C# data in the readable luminance band and PickUnused returns an unused palette color, then a generated light color"
    requirement: ITEM-03
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/TagColorsTests.cs"
        status: pass
    human_judgment: false
  - id: D4
    description: "The twelve Phase 4 Action Registry rows exist with spec labels, shortcuts and field-scoped surfaces, none window-level"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/Phase4ActionRowsTests.cs"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionRegistryConformanceTests.cs"
        status: pass
    human_judgment: false
  - id: D5
    description: "Eight Heroicons outline icons are defined, each README row records release tag v2.2.0 and the SHA-256 of its source SVG"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/Phase4ActionRowsTests.cs#Phase4Icons_AreDefined_AndDocumentedWithTheirReleaseTagAndSourceHash"
        status: pass
      - kind: other
        ref: "re-download of the eight SVGs from the tag-pinned URLs, hash and geometry compared (script in the session scratchpad): ALL PASS"
        status: pass
    human_judgment: false
  - id: D6
    description: "How the badges and icons look in the real pages (colors, spacing, glyph shapes)"
    verification: []
    human_judgment: true
    rationale: "Visual judgement; the consuming UI plans (04-05, 04-06, 04-07, 04-08) carry the human-check and the smoke scenarios"

duration: 55min
completed: 2026-11-20
status: complete
---

# Phase 4 Plan 04: TAG badge contrast, palette, registry rows and icons Summary

**WCAG-contrast TAG badges (Style.TagBadge with cached frozen-brush converters), a 16-color C# TAG palette with unused-color picking, the twelve Phase 4 Action Registry rows, and eight Heroicons v2.2.0 icons pinned by tag and source SHA-256.**

## Performance

- **Duration:** about 55 min
- **Completed:** 2026-11-20
- **Tasks:** 3 (1 tracer, 2 TDD)
- **Files modified:** 13 (9 created, 4 modified)

## Accomplishments

- Tracer: a Border with `Style.TagBadge` and a `TagBadgeViewModel(name, color)` DataContext renders the TAG color as background and whichever of `Brush.TextPrimary` and `Brush.SurfaceRaised` has the higher WCAG contrast as text; a null, `red`, `#12` or empty color renders the neutral `Brush.Pastel.Lavender` badge with TextPrimary text. Verified end to end in a real Window.
- `TagContrast`: exact WCAG formulas (threshold 0.03928, 2.4 exponent, weights 0.2126 / 0.7152 / 0.0722); `#FF0000` and `#808080` pick SurfaceRaised (4.00 and 3.95), `#E57373` picks TextPrimary (4.77), a tie picks TextPrimary.
- `TagColors`: 16-color palette, `PickUnused` returns a random unused palette color (case-insensitive), then a generated HSL light color (S 0.40-0.60, L 0.82-0.90) with luminance at least 0.45, bounded at 64 attempts.
- Twelve registry rows added to `ActionRegistry.All` only, each on the surface of the element that binds it; `WindowLevel` unchanged.
- Eight icons added; `Icons.README.md` has a second table with release tag and SHA-256 of each source SVG; IconTests stay data-driven and green.

## Task Commits

1. **Task 1 (tracer): badge contrast** - RED `005521c` (test), GREEN `d3e835f` (feat)
2. **Task 2: palette and unused colors** - RED `aa986e5` (test), GREEN `ad7949b` (feat)
3. **Task 3: registry rows and icons** - RED `2c20a5c` (test), GREEN rows `fadc47e` (feat), RED icons `48043e6` (test), GREEN icons `ccff367` (feat)

**Plan metadata:** the `docs(04-04)` commit that adds this file. STATE.md and ROADMAP.md are left to the orchestrator (parallel worktree mode).

## RED / GREEN runs

Executed with `dotnet test` (MSTest). Its console output is not one of the report formats `gsd_run check tdd-red-evidence` accepts (TAP, JUnit XML, swift-testing, unittest, go test) and no logger package may be added, so the machine check was not run; the semantic assessment below is the evidence. Each RED added compile-only stubs (wrong-but-compiling return values, never `NotImplementedException`) so every failing test fails on its own assertion.

| Task | RED run (before implementation) | Semantic assessment | GREEN run |
|------|---------------------------------|---------------------|-----------|
| 1 | TagContrastTests + TagBadgeRenderingTests: 11 failed, 1 passed (the tie test, which the stub satisfies by returning the first candidate). Failures: `expected 1 actual 0` (luminance), `expected 21 actual 1` (ratio), `expected #FFFFFF actual #1F2A44` (pick), `Style.TagBadge is not defined` | Target tests executed and failed on the planned assertions; no build, fixture or discovery fault | 27 passed with DesignTokenTests (0 failed) |
| 2 | TagColorsTests: 6 failed, 2 passed (the "no neutral color / pure black or white" and "no unused color is in the used set" style checks pass vacuously on an empty palette). Failures: palette count 0 < 12, `PickUnused` returned "" | Failed on the planned assertions for the intended reason | 15 passed with TagContrastTests |
| 3 rows | Phase4ActionRowsTests: 3 failed, 1 passed (the not-window-level check is vacuously true before the rows exist). Failures: `Backlog.Filter is not registered`, `expected 1 actual 0` | Intended reason | 24 passed with ActionRegistryConformanceTests, ActionKeyBindingsTests |
| 3 icons | Phase4Icons test failed: `expected Icon.Pencil`, collection of 18 existing keys | Intended reason | 44 passed (1 pre-existing ignore), then full VERIFY: 678 passed, 2 skipped (pre-existing), `VERIFY PASSED` |

## TAG palette (relative luminance)

Pastels (dark text): `#C9D6F5` 0.671, `#BFE3F5` 0.726, `#C5EBE6` 0.770, `#BFEBD3` 0.752, `#CFE3C2` 0.721, `#FBF0B2` 0.860, `#FBD9A8` 0.730, `#F9CDB8` 0.673, `#F7C6D4` 0.649, `#F2C4E8` 0.642, `#DCC8F0` 0.628.
Deep tones (white text): `#2E3A6E` 0.047, `#1A5F5B` 0.092, `#5B2E5E` 0.050, `#3E4A5C` 0.067, `#7A2E3A` 0.064.
All are at most 0.10 or at least 0.45; none is the neutral lavender, pure black or pure white.

## Icon sources (Heroicons v2.2.0, `src/24/outline/`, tag-pinned URL, re-downloaded and compared)

| Key | Heroicons name | SHA-256 of the source SVG | Re-check |
|-----|----------------|---------------------------|----------|
| Icon.Pencil | pencil | 2fe3746d0eee541f4427a7450eec2fe7ef9e9eebf3efccd4c151931cf3a931f4 | PASS |
| Icon.Search | magnifying-glass | c6b696e3d86bc51d7d6009c172314ec57e03abacc7712f064c0efc4aebfb31e6 | PASS |
| Icon.Link | link | 4d81517d6737faac0f8e309598020710500de1575209f32cf69764bf78f290e0 | PASS |
| Icon.Bold | bold | d084e3402e770a7d24eadd0cc66553cd8b76c01a14c1f2f3972e478e4c3fde3a | PASS |
| Icon.Italic | italic | e6d0ff2112dd9dd63f0ff6f007a821321bc7715cf0b73e99f02785d29ebcb545 | PASS |
| Icon.Underline | underline | 78c3d74ba0a9e4a65c51fddd512b1f3c7ebf4b495b7e2359e9d4075c119aac0c | PASS |
| Icon.TextColor | swatch | 6eb75b404e11adf4e0a69f142fe820f773ae108d1a63069c93958e893046e7d7 | PASS |
| Icon.Highlight | paint-brush | 8f9bb33451de00096fce80ce3f0950a40c511ee442cc9802d51ff8f017b89199 | PASS |

The check also compared each StreamGeometry in `Icons.xaml` with the `d` attributes of the freshly downloaded SVG: all eight identical. Every glyph exists in v2.2.0, so no Lucide fallback was needed and no new license notice.

## Files Created/Modified

- `src/Todo2026.Core/Tags/TagContrast.cs` - WCAG luminance, ratio, PickTextColor
- `src/Todo2026.Core/Tags/TagColors.cs` - Palette and PickUnused
- `src/Todo2026.App/ViewModels/TagBadgeViewModel.cs` - `record TagBadgeViewModel(Name, Color?)` with `AutomationStatus`
- `src/Todo2026.App/Views/TagBrushConverters.cs` - the two converters and the internal cached-brush helper
- `src/Todo2026.App/Resources/Styles/TagBadge.xaml` - converter resources and `Style.TagBadge`, no hex value
- `src/Todo2026.App/Resources/Theme.xaml` - merges TagBadge.xaml after Card.xaml
- `src/Todo2026.App/Resources/Tokens/Icons.xaml`, `Icons.README.md` - eight icons and their pinned-source table
- `src/Todo2026.Core/Actions/ActionRegistry.cs` - twelve rows in `All`
- `tests/Todo2026.Tests/{TagContrastTests,TagColorsTests,TagBadgeRenderingTests,Phase4ActionRowsTests}.cs`

## Decisions Made

- Compile-only stubs in each RED commit (see RED / GREEN runs) so failures are assertion failures.
- `Style.TagBadge` does not set `AutomationProperties.ItemStatus`; `TagBadgeViewModel.AutomationStatus` exists for the plans that place the badge to bind it.
- `Style.Card.TagBadge` is left in Card.xaml as the plan says; plan 04-06 moves the cards over and removes it.

## Deviations from Plan

None - plan executed exactly as written. Two clarifications, not deviations:

- `TagBadgeRenderingTests` render the badge inside a real `Window` instead of measuring a detached `Border`: a detached element does not get its Style bindings evaluated, and the plan's truth says "in a real WPF tree".
- The icons got their own RED commit (the plan's single Task 3 RED covered the rows); this adds a commit, not scope. The new icon test lives in `Phase4ActionRowsTests.cs`, which is already in `files_modified`.

## Issues Encountered

- CA1806 (ignored TryParse result) and CA1861 (constant array argument) failed the first build; both fixed in the same task. No test flaked.

## Decisions needing spec write-back

Never applied by this plan; for the USER's confirmation (CLAUDE.md: spec changes only after confirmation, a `frozen` document is never changed).

1. **SW-2 (D-OPEN-2), TAG palette.** `ui-ux-specs.md` 1.20 -> 1.21, section 1.2 Rules, new bullet: "TAG colors are chosen from a fixed palette of soft pastels and deep muted tones whose relative luminance is at most 0.10 or at least 0.45, so the badge text rule always yields readable text; a TAG created implicitly gets a random palette color no TAG uses, or a generated light color when all are used." `entity-model.md` 1.4 -> 1.5, section 2.2 Color: "chosen from the TAG palette (or entered as #RRGGBB)".
2. **P4-08, neutral badge.** `ui-ux-specs.md` 1.2: replace the transitional sentence "Until TAG colors exist ... use `Color.Pastel.Lavender`" with "The neutral badge (a TAG name with no TAG) uses `Color.Pastel.Lavender`; no TAG color equals it."
3. **P4-01, field-scoped keys.** `ui-ux-specs.md` section 2 Rules, new bullet: "A shortcut written 'in the field', 'in the tag bar' or 'in the editor' is bound on that element only, so it never clashes with a page-level key such as `EditItem.Close` (`Esc`)." Plus the note that `Settings.CreateNewTag` and `Backlog.CreateItem` share `Ctrl+N` on different pages (no change needed, the surfaces differ).
4. **Toolbar icons (part of P4-07, plan 04-08).** `ui-ux-specs.md` 1.6: name the icons used: `pencil`, `magnifying-glass`, `link`, `bold`, `italic`, `underline`, `swatch` (text color), `paint-brush` (background color).

No conflict between normative documents was found while implementing this plan.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- Plans 04-05, 04-06, 04-07, 04-08, 04-09, 04-13, 04-14 can bind `Style.TagBadge`, the twelve rows (`ActionKeyBindings.CreateScoped`) and the eight icons without editing `ActionRegistry.cs` or `Icons.xaml`.
- Plan 04-05 still has to turn the window binding of `Backlog.CreateItem` (`Ctrl+N`) into a page router so `Settings.CreateNewTag` is reachable.
- Callers of `TagColors.PickUnused` pass the colors of all existing TAGs (04-13 `EnsureForItem`, 04-05 dialog).

## Known Stubs

None. The compile-only RED stubs were all replaced in the GREEN commits.

## Threat Flags

None - no new network endpoint, auth path or file access; T-4-12 (converters never throw), T-4-13 (conformance and surface tests) and T-4-SC (pinned tag plus SHA-256, re-check passed) are mitigated as planned.

## TDD Gate Compliance

Task 1 (tracer), Task 2 and Task 3 each have a `test(04-04)` commit followed by a `feat(04-04)` commit (Task 3 twice: rows, icons); no REFACTOR commit was needed.

## Self-Check: PASSED

- All nine created files exist on disk; the four modified files carry the changes.
- All eight task commits are ancestors of HEAD: 005521c, d3e835f, aa986e5, ad7949b, 2c20a5c, fadc47e, 48043e6, ccff367.
- `scripts/verify.ps1` printed `VERIFY PASSED` (678 passed, 2 pre-existing skips); acceptance greps: Style.TagBadge 1, TagBadge.xaml merged 1, hex in TagBadge.xaml 0, neutral lavender in TagColors.cs 0, registry rows 4, `Icon.` keys 26, README rows 26, new icon rows 8.

---
*Phase: 04-rich-contents-tags-filter*
*Completed: 2026-11-20*
