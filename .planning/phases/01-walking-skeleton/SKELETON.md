# Walking Skeleton - Todo26 (Todo2026)

**Phase:** 1
**Generated:** 2026-11-09

## Capability Proven End-to-End

The USER launches the self-contained `Todo2026.exe`; on first run it writes `%APPDATA%\Todo2026\settings.yaml`, creates the empty LiteDB store `Todo2026.db` in the `Data` folder next to the exe, reads the persisted BACKLOG ordering and shows the styled DASHBOARD on the empty BACKLOG PAGE, from which the menu and `Ctrl+1/2/3` reach the ARCHIVE and SETTINGS pages (the SETTINGS PAGE shows the Data Path); the next launch reuses both files untouched.

Thin core of the skeleton: plans 01-01 (deployment: build, test, publish, launch), 01-02 (one real DB write: store creation; one real DB read: BACKLOG ordering) and 01-05 (one real UI interaction: page switching by menu and shortcuts). Plans 01-03, 01-04, 01-06 and 01-07 expand that slice to the full Phase 1 scope fixed by ROADMAP (design system, persisted shapes, both startup failure paths).

## Architectural Decisions

| Decision | Choice | Rationale |
|---|---|---|
| Framework | WPF on `net10.0-windows`, C# 14 (`LangVersion 14.0`), `WinExe` assembly `Todo2026`; MVVM with CommunityToolkit.Mvvm 8.4.2 (partial properties) | Locked by `architectural-decisions.md` §1.2; native Windows integration is a core requirement |
| Solution layout | `src/Todo2026.Core` (net10.0, no WPF: Domain, Settings, Startup, Storage, History, Actions), `src/Todo2026.App` (WPF: Views, ViewModels, Services, Resources, CompositionRoot), `tests/Todo2026.Tests` (MSTest 4.5.2, VSTest, `net10.0-windows` for STA tests); `Todo2026.slnx`, `global.json`, central package versions | Compiler-enforced "logic in services, not views" (§1.3); Core tests need no WPF (DC-01, DC-02) |
| Composition | `Microsoft.Extensions.DependencyInjection` only in `CompositionRoot.Build(StartupResult)`, ValidateOnBuild; page view models created by factory lambdas defined in the root; no service locator elsewhere | §1.2 "composition root only"; rebuildable container for Phase 6 reload (DC-08) |
| Startup | `StartupCoordinator` (Core) decides first run (2a), invalid settings (2b), create (3a), unavailable (3b) from file-system facts; `SettingsLocator` is the single place resolving `%APPDATA%\Todo2026\settings.yaml` (reads `APPDATA` first); Data Path resolved against `AppContext.BaseDirectory` | `system-use-cases.md` *Start APPLICATION*; §1.4 (DC-07, DC-16) |
| Settings file | YamlDotNet 18.1.0, single key `dataPath`, strict schema, 64 KB cap, first-run write through temp file and no-overwrite move; never written when it exists | §1.4; *Start APPLICATION* 2b (DC-04) |
| Data layer | LiteDB 5.0.21, one `LiteDatabase` opened by `StoreFile` (the only constructor call), registered as a DI singleton instance; `ConnectionString` object, Direct mode, binary collation, `UserVersion` = 1; collections `items`, `tags` (unique `NameKey`), `backlog_order` (one document with the ordered ITEM ids); Guid v7 ids; DateOnly as ISO strings; mapper never trims or nulls strings; multi-record writes through `DataStore.InTransaction` | §1.4 singleton and atomicity; entity-model §2.4 "current ordering is not an ITEM field" (DC-05, DC-06) |
| Session history | `ChangeHistory` (Core): bounded (default 50, minimum 20) undo/redo of delegate steps, failure leaves the history unchanged; registered by its first consumer in Phase 2 | *Undo Last Change* depth and failure rules (DC-11) |
| Action Registry | `ActionRegistry` (Core) holds `ActionDefinition(Id, Surface, Label, Shortcuts, Trigger)` rows; `ActionKeyBindings` (App) turns them into window KeyBindings over `CommandsByActionId`; a test compares the rows with `ui-ux-specs.md` §2 | `ui-ux-specs.md` §2 rules (DC-10) |
| Navigation | `DashboardViewModel` with `NavigationEntry` items (RadioButton `IsChecked` TwoWay to `IsActive`), implicit DataTemplates map page view models to views; disabled entries for an unavailable Data Path | `ui-ux-specs.md` §2.2; entity-model §4 |
| Errors | `NotificationCenter` (App) feeding one dismissible, non-modal pastel banner on the DASHBOARD; no MessageBox | *Start APPLICATION* 2b/3b error notifications (DC-09) |
| Design system | `Resources/Theme.xaml` merges `Tokens/Tokens.xaml` (all value tokens), `Tokens/Icons.xaml` (Heroicons v2.2.0 outline StreamGeometry) and `Styles/*.xaml`; Inter 4.1 static TTFs embedded as `Resource` (`/Todo2026;component/Resources/Fonts/#Inter, Segoe UI Variable, Segoe UI`); views use only token keys, enforced by XML-scan tests | `ui-ux-specs.md` §1 (DC-12, DC-13, DC-14) |
| Auth | None: single-user, offline, data protected by Windows permissions; manifest `asInvoker` | `architectural-decisions.md` §1.6 |
| Deployment target | `scripts/publish.ps1`: `dotnet publish -c Release -r win-x64 --self-contained true -o artifacts/publish/win-x64` (folder output, no single-file, no trimming, no ReadyToRun); run by launching `Todo2026.exe` from a USER-writable folder; `scripts/smoke-phase1.ps1` launches it in a sandbox with `APPDATA` redirected and checks it through UI Automation | §1.1 self-contained executable (DC-15) |
| Directory layout | `src/Todo2026.Core/{Domain,Settings,Startup,Storage,History,Actions}`, `src/Todo2026.App/{Views,ViewModels,Services,Resources/{Tokens,Styles,Fonts}}`, `tests/Todo2026.Tests/{Support}`, `scripts/`, `artifacts/` (ignored) | Mirrors the responsibility map in 01-RESEARCH.md |

## Stack Touched in Phase 1

- [ ] Project scaffold (framework, build, lint, test runner): `Todo2026.slnx`, `Directory.Build.props` (warnings as errors, analyzers, NuGet audit), `.editorconfig`, MSTest project, `scripts/verify.ps1` (plan 01-01)
- [ ] Routing: DASHBOARD navigation between the BACKLOG, ARCHIVE and SETTINGS pages by menu and `Ctrl+1/2/3` (plan 01-05)
- [ ] Database: one real write (store creation with `UserVersion` 1, plan 01-02) and one real read (persisted BACKLOG ordering resolved to ITEMs, plans 01-02 and 01-04)
- [ ] UI: page switching wired through the Action Registry, commands and view models (plan 01-05); SETTINGS PAGE shows the resolved Data Path
- [ ] Deployment: self-contained publish plus the documented local run (`scripts/publish.ps1`, launch `artifacts/publish/win-x64/Todo2026.exe`), smoke-tested in a sandbox (plans 01-01, 01-07)

## Out of Scope (Deferred to Later Slices)

- ITEM cards, Create New ITEM, Toggle Status, Archive/Delete, ordering actions, Undo/Redo UI and DI registration of the session history (Phase 2)
- ITEM PAGE and draft editing (Phase 3)
- Rich-text Contents, TAG UI and the fuzzy filter (Phase 4)
- LINKs, drag and drop, managed files, opening targets (Phase 5)
- ARCHIVE list, reopen, export, Change Data Path, full Action Registry and keyboard audit (Phase 6)
- Single-instance guard, code signing, crash logging to a file, app-level PIN lock (not planned; §1.6)

## Subsequent Slice Plan

Each later phase adds one vertical slice on top of this skeleton without altering its architectural decisions:

- Phase 2: capture ITEMs on the BACKLOG as cards, toggle, archive/delete, default and manual ordering, session Undo/Redo (registers `ChangeHistory`, adds Undo/Redo and Backlog rows to `ActionRegistry`)
- Phase 3: ITEM PAGE draft editing with Save, Close and page history (second `ChangeHistory` instance)
- Phase 4: rich Contents, colored TAGs on the ITEM PAGE and SETTINGS PAGE, fuzzy BACKLOG filter
- Phase 5: LINKs by drag and drop, managed `.eml`/`.docx` files, one-click open through the OS
- Phase 6: ARCHIVE PAGE (view, reopen, filter, export), Change Data Path (container rebuild), Action Registry and keyboard conformance audit
