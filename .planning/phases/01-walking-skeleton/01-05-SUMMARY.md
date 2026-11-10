# 01-05 Summary: DASHBOARD, Action Registry, navigation, styled shell

**Status:** Complete, with the visual human check still pending. Build 0 warnings / 0 errors. `scripts/verify.ps1`: 86 pass, 2 ignored (A16, carried). Publish: `PUBLISH PASSED`. Smoke on the published build: `Launch`, `FirstRun`, `SecondRun`, `Navigation`, `Theme`, all `PASS`.

## What was built
- Core `Actions/`: `ActionDefinition` (record) and `ActionRegistry` with the three Dashboard actions. Ids match `ui-ux-specs.md` §2.2 exactly: `Dashboard.ShowBacklog` (Ctrl+1), `Dashboard.ShowArchive` (Ctrl+2), `Dashboard.ShowSetting` (Ctrl+3). Labels: Backlog, Archive, Settings (P-11).
- App `ViewModels/`: `NavigationEntry` (`IsActive` is observable and two-way bound to the RadioButton), `DashboardViewModel` (navigation state machine, `CommandsByActionId`, `Activate`), `ArchivePageViewModel` (empty, ARCH-01 later), `SettingsPageViewModel` (`DataPath` from `StartupResult`).
- App `Services/ActionKeyBindings`: KeyBindings generated from the registry; throws naming the action when a command is missing.
- App `Views/`: `DashboardView` (menu column plus active page host), `ArchivePageView` (`Page.Archive`), `SettingsPageView` (read-only `Settings.DataPath`), `IconKeyConverter`, `MainWindow` (now hosts `DashboardView`; its constructor takes `DashboardViewModel` and adds the registry bindings).
- `CompositionRoot`: builds the three entries in both states. Ready: all enabled, starts on Backlog. Unavailable: Backlog and Archive disabled with no page factory, starts on Settings, and no `LiteDatabase` is registered.
- Styles: `Styles/Navigation.xaml` (`Style.NavItem`: accent when checked, muted when disabled, a 150 ms hover on a local unfrozen brush, focus border); `Styles/Page.xaml` (`Style.ContentPanel` with `Radius.Container`, `Brush.Surface`, `Effect.Elevation`; `Style.Input.ReadOnly`). Theme merges both.
- Token added: `Margin.IconGap` (`8,0,0,0`), with the `Margin.` prefix and a spacing value, as the plan allows.

## Tests
- `DashboardViewModelTests` (5), including a 300-step mixed sequence that keeps exactly one entry active and the page in step.
- `ActionRegistryConformanceTests` (4). The spec parser reads the `| \`<Action:ID>\` | … |` rows of `ui-ux-specs.md` and compares ids and shortcut sets with the registry.
- `ActionKeyBindingsTests` (2, STA).
- `CompositionRootTests` (3): the existing one, plus `Ready_ResolvesDashboardStartingOnBacklog` and `Unavailable_ResolvesDashboardOnSettings_WithBacklogAndArchiveDisabled_AndNoLiteDatabase`.

## Smoke scenarios
- `Navigation`: Nav.Backlog selected on start; selecting Archive, Settings and Backlog switches the pages; only one entry is selected at a time; the Settings Data Path field's value equals the sandbox Data Path.
- `Theme`: `PrintWindow` capture; the pixel 16 px from the left and 16 px above the bottom is `#EEF2FC` within 3 per channel. The window background comes from the token.

## Assumptions
- **A4 (`KeyGestureConverter` parsing `Ctrl+1`): not checked against the converter.** The plan's fallback path is what runs: `ActionKeyBindings.ParseGesture` maps the digit keys explicitly (`Key.D1`..`D3`). The tests check the resulting gestures. Whether WPF's converter accepts `Ctrl+1` is still unknown.
- **Implicit `views:MainWindow` style (plan 01-03):** it still applies. The `Theme` pixel check reads `#EEF2FC`, which only the implicit style sets on the window.

## Human checks still pending (not run here)
- The menu's accent-highlighted active entry on a white pill; the 150 ms hover tint.
- Ctrl+1, Ctrl+2, Ctrl+3 from the real keyboard (the UI Automation path is covered by `Navigation`, but not the key path).
- The content panel's rounded, shadowed look.
- Layout at the 960x640 minimum and at 150 and 200 percent scaling (the plan's backstop; no evidence yet).

## Decisions (YOLO mode)
- Page factories are lambdas in `CompositionRoot` only, as the plan requires; the view models hold no service provider (the architecture test from 01-04 passes).
- `DashboardViewModel` ignores IsActive changes until construction completes, so the initial activation does not recurse.
- No spec file changed.

## Not in this plan
- The unavailable-state banner and the in-app notification centre (plan 01-06).
- The unavailable Data Path end-to-end path (plan 01-07).
