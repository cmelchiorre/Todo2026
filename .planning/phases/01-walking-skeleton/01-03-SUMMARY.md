# 01-03 Summary: Design system (tokens, Inter, Heroicons outline, enforcement tests)

**Status:** Complete with two tests ignored under assumption A16 (pack URIs in the test host) and one manual check pending. Build 0 warnings / 0 errors. `scripts/verify.ps1`: 52 pass, 2 ignored. Publish: `PUBLISH PASSED`, `LICENSE-Inter.txt` at the publish root.

## What was built
- `Resources/Tokens/Tokens.xaml`: all value tokens from ui-ux-specs §1.1. 13 color tokens (12 spec colors and `Color.Shadow`), 12 frozen brushes, `FontFamily.Base`, the 20/16/14/12 type scale, `FontWeight.Title` (SemiBold) and `FontWeight.Body`, radii, spacing, sizes, strokes, opacity, `Effect.Elevation`, and durations.
- `Resources/Tokens/Icons.xaml`: six Heroicons v2.2.0 outline geometries, generated from the downloaded SVG `d` attributes (joined by one space, no coordinate changed).
- `Resources/Styles/`: `Window.xaml` (implicit `views:MainWindow` style), `Text.xaml` (four text styles), `Icon.xaml` (outline-only `Style.Icon`), `Converters.xaml`.
- `Resources/Theme.xaml`: single merge point, tokens first, then icons, then styles. `App.xaml` merges only `Theme.xaml`.
- Fonts: Inter 4.1 static Regular, SemiBold and Bold as embedded `Resource`, plus `LICENSE-Inter.txt`. Provenance and hashes in `Resources/Fonts/README.md`.
- `Resources/Icons.README.md`: source, tag v2.2.0, the key-to-icon table, and the full MIT notice.
- Tests: `DesignTokenTests` (15 methods, XML scans over every App XAML file), `FontTests`, `IconTests`, and support classes `WpfResources` and `XamlScan`.
- `scripts/publish.ps1`: `LICENSE-Inter.txt` added to the expected files.

## Verification
- Input verified before extraction: the Inter 4.1 zip matched SHA-256 `9883fdd4…b11e`.
- `scripts/verify.ps1`: `VERIFY PASSED`; 52 tests pass, 2 ignored (A16, below).
- `scripts/publish.ps1`: `PUBLISH PASSED`.
- Smoke `Launch`, `FirstRun`, `SecondRun`: `PASS` on both the Debug build and the published build.

## Assumptions and what happened
- **A16 (pack URIs in the test host): did not hold.** `pack://application:,,,/Todo2026;component/...` fails with `The URI prefix is not recognized` inside the MSTest host. Following the plan's fallback, these tests are `[Ignore]`d with the reason recorded in the attribute:
  - `FontTests.Theme_LoadsAndInterResolves`. Theme loading is covered by the Launch smoke scenario, which fails on any XAML parse error.
  - `IconTests.IconStroke_FollowsInheritedForeground`. This is the A5 check (a `Path` styled with `Style.Icon` takes its stroke from the inherited text color). **A5 is therefore unverified by a test.** It needs a visual check in the running app.
- **A6 (SemiBold grouped under Inter): held.** `TitleWeight_ResolvesToAnInterFaceOfThatWeight` reads the embedded `Inter-SemiBold.ttf` through `GlyphTypeface` and finds family `Inter` with weight SemiBold. The fallback to Bold was not needed; `FontWeight.Title` stays `SemiBold`.
- **Icon normalization:** none. Every geometry is the concatenated `d` attributes; no separator was needed.
- **Icon bounds:** `Icons_ParseWithBoundsInside24Box` parses each geometry string with `Geometry.Parse` (no pack URI) and checks bounds inside 24×24. It passes.

## Fix made during this plan
- `LICENSE-Inter.txt` was copied to `Resources/Fonts/` in the output, not to the root. The csproj `None` item now sets `Link="%(Filename)%(Extension)"`, so the license ships at the publish root as the plan requires.

## Pending manual check (not run here)
- ui-ux-specs visual check: launch `src/Todo2026.App/bin/Debug/net10.0-windows/Todo2026.exe`. The window background should be the light blue-lavender `#EEF2FC`, and visible text should be Inter (for example, lowercase "g" and "a" differ from Segoe UI). Not confirmed visually. This is also the only evidence for A5 until a test can run the pack URI.

## Decisions (YOLO mode)
- Tokens and styles follow the plan literally. No spec file was changed (spec edits need a diff and confirmation per CLAUDE.md).
- The implicit `views:MainWindow` style keeps `MainWindow.xaml` unchanged, as the plan's P-07 requires.
