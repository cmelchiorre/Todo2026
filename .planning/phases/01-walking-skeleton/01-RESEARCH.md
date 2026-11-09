# Phase 1: Walking Skeleton - Research

**Researched:** 2026-11-09
**Domain:** .NET 10 / WPF desktop app skeleton (MVVM, LiteDB, YamlDotNet, design-token styling, self-contained publish) on Windows 11, greenfield
**Confidence:** MEDIUM-HIGH (package versions, SDK/winget facts, LiteDB source behavior, Inter/Heroicons assets are verified; WPF runtime behaviors that need a compiler/SDK are flagged `[ASSUMED]` and listed as Wave 0 spikes because the .NET SDK is not installed here)

## User Constraints (from CONTEXT.md)

No `CONTEXT.md` exists for this phase (discuss-phase deliberately skipped, user works in YOLO mode). The binding constraints are the normative specs, `ROADMAP.md` Phase 1 and root `CLAUDE.md`. The locked technical decisions below are copied verbatim from `.specs/architectural-decisions.md` §1.2 (lines 37-49, read this session).

### Locked Decisions (verbatim from architectural-decisions.md §1.2)

| Item | Decision |
| --- | --- |
| Platform | Windows Desktop, WPF |
| Target framework | `net10.0-windows` (.NET 10, LTS) |
| Output type | `WinExe`, self-contained publish |
| Language | C# 14 |
| MVVM | `CommunityToolkit.Mvvm` (`[ObservableProperty]`, `[RelayCommand]`) |
| Dependency injection | `Microsoft.Extensions.DependencyInjection`, composition root only |
| Database | `LiteDB` (embedded, single file) |
| YAML | `YamlDotNet`, only for `settings.yaml` |
| UI font | Inter, embedded as a WPF resource (OFL license); fallback `Segoe UI Variable` / `Segoe UI` |

Also locked (§1.4, lines 63-66): "one `LiteDatabase` instance registered as a singleton in DI; repositories receive it as a constructor dependency and never open the file themselves"; `settings.yaml` "lives in `%APPDATA%\Todo2026\`, holds only the Data Path"; its location "is resolved in exactly one place (e.g. a `SettingsLocator`)"; the default Data Path "is relative to the executable folder, resolved with `AppContext.BaseDirectory` and not the current working directory. A path inside the executable folder is stored relative to it; any other path is stored absolute." §1.3: "Avoid unnecessary abstraction layers and premature interfaces with a single implementation."

### Claude's Discretion
Everything the specs leave open (solution layout, test framework, default Data Path folder name, collection design, notification mechanism, icon set choice among the three allowed, token values inside the spec'd ranges). Recommendations are in "Decision Candidates (spec write-back)".

### Deferred Ideas (OUT OF SCOPE)
Anything owned by Phases 2-6: ITEM cards, create/archive/delete, undo/redo UI (APP-05..08), ITEM PAGE, TAG UI, filter, LINKs, Change Data Path, export. Phase 1 only lays foundations (DI root, Action Registry mechanism, history infrastructure).

## Project Constraints (from CLAUDE.md)

- Specs in `.specs/` are normative; code that contradicts them is a defect. `frozen` documents are never changed; `.specs_raw/` is read-only and never cited as authority.
- If two normative documents disagree, flag the conflict (cite both sections, impact, proposed resolution); never silently pick one. (See "Spec Gaps / Conflicts".)
- Decisions made during implementation are recorded back into the specs after USER confirmation: present a decision request plus a diff, then bump the doc `version`. Do not keep such decisions only in code or planning files. Discuss one point at a time. (The planner must schedule these as write-back tasks; this research only proposes them.)
- Domain vocabulary of `entity-model.md` is used for names in code (ITEM, TAG, LINK, BACKLOG, ARCHIVE, Data Path, current ordering).
- Orchestrator rule: tests and verification run before a task is complete.
- Do not edit `.specs/` or `.planning/` (other than this file) during research.

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| APP-01 | Launch shows BACKLOG PAGE with persisted data, unchanged, stored order | Storage design (single ordering doc), StartupCoordinator, "never reorder at start" test |
| APP-02 | First run creates `settings.yaml` + empty store at default Data Path | SettingsLocator/DataPathResolver, startup decision table, YamlDotNet write |
| APP-03 | Invalid/unreadable `settings.yaml`: error, default path, file not overwritten | Strict DTO + size cap, CreateNew-only writes, notice mechanism |
| APP-04 | Data Path unavailable: error names path+cause, SETTINGS active, no data touched | Probe-by-open strategy, exception->cause map, DashboardViewModel disabled entries |
| DASH-01 | Vertical menu with outline icons, accent active entry | RadioButton nav pattern, Heroicons, tokens |
| DASH-02 | `Ctrl+1/2/3` | Action Registry + KeyBinding generation + CanExecute |
| DASH-04 | Backlog/Archive disabled+muted when Data Path unavailable | NavigationEntry.IsEnabled, style trigger |
| BKLG-02 | Empty-state message | BacklogPageViewModel reads real ordered list |
| STORE-01 | ITEMs, TAGs (colors), ordering persisted in one LiteDB via single DI instance | Collections, mapper config, round-trip tests |
| STORE-02 | Failed operation leaves data as before; transactional | `InTransaction` helper, duplicate-key midway-failure test |
| STORE-03 | Data Path movable as a whole; default relative to exe | DataPathResolver, folder-copy-and-reopen test |
| UI-01 | Named design tokens, none hardcoded in views | Token dictionaries + XML source-scan tests |
| UI-02 | Soft-modern look (pastels, 8-multiples, soft elevation, 150-200 ms) | Token values, effects, motion pitfalls |
| UI-03 | Inter embedded, fallback chain, 20/16/14/12 | Font assets, URI syntax, GlyphTypeface verification |
| UI-04 | Embedded outline vector icons taking text/accent color | Heroicons paths + `TextElement.Foreground` Path style |
| INTEG-03 | Self-contained `WinExe` on `net10.0-windows`, C# 14 | csproj, publish command, verification script |
</phase_requirements>

## Summary

Phase 1 is a three-project solution (Core class library on plain `net10.0`, WPF `WinExe` App on `net10.0-windows`, MSTest project) built with Central Package Management and warnings-as-errors. The riskiest parts are not the code but the environment and a handful of WPF/LiteDB behaviors: (1) the .NET 10 SDK is not installed and installing it needs a UAC consent (winget installs system-wide); (2) **Smart App Control is ON (enforcement) on this machine** (verified), which can block unsigned locally built `.exe`/`.dll` files, including `dotnet test` assemblies and the published `Todo2026.exe`; this needs an early probe and possibly a USER decision (turning SAC off is one-way). Everything else is conventional.

Key technical conclusions: LiteDB 5.0.21 is the last stable 5.x (2024-07-05), has no native `DateOnly` mapping (register a string mapping), defaults `TrimWhitespace=true` and `EmptyStringToNull=true` (both must be turned off to avoid silently altering Description/Contents), uses `FileMode.OpenOrCreate` (so "open" can CREATE a file; probe with `Directory.Exists`/`File.Exists` first to honor "no data created" in the 3b flow), and transactions are per-thread (never hold one across an `await`). Persist the BACKLOG ordering as one document holding an ordered list of ITEM ids. Detect "first run" as "settings.yaml absent in this launch"; classify every other store failure by exception type into a user-readable cause. The Action Registry is a declarative table in Core, turned into `KeyBinding`s in the App, and checked against the `ui-ux-specs.md` §2 tables by a test that parses the markdown. Design tokens live in separate `ResourceDictionary` files and are enforced by file-based tests (XML scan) rather than by loading WPF. Use Heroicons v2 outline (MIT, stroke 1.5, `<path>`-only) and static Inter 4.1 TTFs (Regular, SemiBold, Bold) embedded as `Resource`.

**Primary recommendation:** Do Wave 0 first (install SDK, probe Smart App Control with a hello-world build, scaffold solution + MSTest project + CI-style verify script), then build in this order: Core settings/startup + storage (pure, fully unit-tested), design tokens/fonts/icons, then the Dashboard shell/composition root, then publish + smoke script. Keep Phase 1 free of any ITEM UI; persist Item/Tag/BacklogOrder shapes now but exercise them only through repository round-trip tests.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Resolve settings.yaml location, read/validate/write it | Core service (Settings) | OS file system | Spec: one place (`SettingsLocator`); logic must be UI-free and testable |
| Resolve Data Path (relative to exe, absolute otherwise) | Core service | — | `AppContext.BaseDirectory` passed in as a parameter for tests |
| Classify startup outcome (first run / 2b / 3a / 3b) | Core service (`StartupCoordinator`) | — | Pure decision logic with injected file-system facts; maps to use-case alternate flows |
| Open/create LiteDB, schema version, transactions | Core storage (`DataStore`) | LiteDB engine | Singleton `LiteDatabase` is created once at startup and registered by the composition root |
| ITEM/TAG/ordering persistence | Core repositories | LiteDB | Repositories receive `LiteDatabase`, never open files |
| Session history (bounded undo/redo stack) | Core (`ChangeHistory`) | — | No persistence knowledge; Phase 2 plugs steps in |
| Action definitions (id, label, shortcut, trigger) | Core (declarative table) | App (binding) | Testable without WPF; spec conformance test reads `ui-ux-specs.md` |
| KeyBinding generation, command wiring | App (WPF service) | ViewModels (commands) | Needs `System.Windows.Input` |
| Navigation state, enabled/disabled entries, active page | ViewModel (`DashboardViewModel`) | Core `StartupResult` | State machine without UI; View binds |
| Error notification (banner) | ViewModel + View (App) | Core notices | Startup notices originate in Core, displayed by App |
| Design tokens, fonts, icons, control styles | View layer (ResourceDictionaries) | — | Pure XAML; enforced by source-scan tests |
| Composition root, DI, app lifetime, unhandled exceptions | App (`App.xaml.cs`, `CompositionRoot`) | — | Only place referencing `IServiceProvider` |
| Self-contained packaging | Build/publish pipeline | — | `dotnet publish -r win-x64 --self-contained` |

## Standard Stack

Versions verified against the NuGet v3 API on 2026-11-09. Licenses read from nuspec files. The package-legitimacy seam does not support NuGet (`<npm|pypi|crates>` only), so legitimacy was audited manually (NuGet search API: verified-prefix owner, download count, repo).

### Core
| Library | Version (published) | Purpose | Why Standard |
|---------|---------------------|---------|--------------|
| CommunityToolkit.Mvvm | 8.4.2 (2026-03-25) | `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]` | Spec-locked; MIT; supports `partial` properties since 8.4.0 `[CITED: github.com/CommunityToolkit/dotnet/releases v8.4.0]` |
| Microsoft.Extensions.DependencyInjection | 10.0.14 (2026-10-25) | Composition root container | Spec-locked; MIT; same major as runtime |
| LiteDB | 5.0.21 (2024-07-05, last stable) | Embedded single-file document DB | Spec-locked; MIT; v6 exists only as prerelease (`6.0.0-prerelease.*`), do NOT use |
| YamlDotNet | 18.1.0 (2026-06-26) | `settings.yaml` only | Spec-locked; MIT; 17.x added security hardening (event limits, recursion limits) `[CITED: github.com/aaubry/YamlDotNet/releases v17.1.0, v18.1.0]` |

### Supporting (tests)
| Library | Version (published) | Purpose | When to Use |
|---------|---------------------|---------|-------------|
| MSTest (metapackage) | 4.5.2 (2026-10-27) | Test framework + adapter + analyzers + `Microsoft.NET.Test.Sdk` (dependency 18.10.1 per nuspec) + code coverage ext | All tests. Built-in `[STATestMethod]`/`[STATestClass]` for WPF `[CITED: learn.microsoft.com/dotnet/core/testing/unit-testing-mstest-writing-tests-attributes]`; MIT |

No assertion library: use MSTest `Assert`. FluentAssertions 8.x is rejected (nuspec: `license type="file"`, project URL `xceed.com`, i.e. commercial licensing since v8) `[VERIFIED: nuget.org nuspec fluentassertions/8.11.0]`.

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| MSTest 4.5.2 | xUnit v3 `xunit.v3` 4.0.3 (published 2026-11-09, hours old) + `Xunit.StaFact` 4.0.24 (MS-PL) | xUnit v3 test projects are `OutputType Exe` on Microsoft Testing Platform and need `global.json` MTP opt-in on .NET 10 `[CITED: xunit.net/docs/getting-started/v3/getting-started]`; more moving parts and a day-old release. Choose only if the USER prefers xUnit. |
| In-house ctor wiring | `Microsoft.Extensions.Hosting` | Not needed; no background services. Spec says plain M.E.DI. |
| Own Icon pack | MahApps.Metro.IconPacks | Adds a dependency; spec wants embedded `PathGeometry`. |
| FlaUI.UIA3 5.0.0 (UI automation) | PowerShell + `Process` smoke script | Defer FlaUI to Phase 6 (full keyboard audit). Phase 1 smoke needs only "window appears + files created". |

**Installation (Directory.Packages.props, versions only here; csproj files use unversioned `<PackageReference Include="..."/>`)** `[CITED: learn.microsoft.com Central Package Management]`:
```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="CommunityToolkit.Mvvm" Version="8.4.2" />
    <PackageVersion Include="Microsoft.Extensions.DependencyInjection" Version="10.0.14" />
    <PackageVersion Include="LiteDB" Version="5.0.21" />
    <PackageVersion Include="YamlDotNet" Version="18.1.0" />
    <PackageVersion Include="MSTest" Version="4.5.2" />
  </ItemGroup>
</Project>
```
Project placement: Core references `LiteDB`, `YamlDotNet`; App references `CommunityToolkit.Mvvm`, `Microsoft.Extensions.DependencyInjection` (composition root only) and Core; Tests reference `MSTest`, Core, App. (`CommunityToolkit.Mvvm` in Core is acceptable if history/registry types need `ObservableObject`; prefer plain `INotifyPropertyChanged`-free types in Core.)

**Version verification commands used:** `curl https://api.nuget.org/v3-flatcontainer/<id>/index.json` and the registration API for publish dates; re-run before pinning if more than a week passes.

## Package Legitimacy Audit

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| CommunityToolkit.Mvvm | NuGet | 4+ yrs | 33.4M total, verified prefix, owners dotnetfoundation/Microsoft.Toolkit | github.com/CommunityToolkit/dotnet | OK (manual) | Approved (spec-named) |
| Microsoft.Extensions.DependencyInjection | NuGet | 10 yrs | 8.4B total, verified, Microsoft | dot.net | OK (manual) | Approved (spec-named) |
| LiteDB | NuGet | 12 yrs (first 0.5.0 2014-08-25) | 48.6M total; prefix NOT verified; owners mbdavid, Weirdo | github.com/litedb-org/LiteDB (moved from mbdavid) | OK (manual), unverified prefix | Approved (spec-named); pin exact version, `NuGetAudit` on |
| YamlDotNet | NuGet | 10+ yrs | 619M total, verified, aaubry | github.com/aaubry/YamlDotNet | OK (manual) | Approved (spec-named) |
| MSTest | NuGet | 4 yrs (2.2.10 2022-04-26) | 21.7M (meta) / 515M (MSTest.TestFramework), verified, Microsoft | github.com/microsoft/testfx | OK (manual) | Approved |

**Packages removed due to [SLOP] verdict:** none. **Flagged [SUS]:** none. The `gsd-tools package-legitimacy` seam rejects `--ecosystem nuget` (usage: `<npm|pypi|crates>`), so verdicts are manual. No `postinstall` concept on NuGet packages that run code at restore (MSBuild `.targets`/analyzers from MSTest and CommunityToolkit are standard). The planner need not add `checkpoint:human-verify` for these; all five are named by the spec or are Microsoft first-party. Non-package assets (Inter 4.1 zip, Heroicons 2.2.0 SVGs) are covered in Don't Hand-Roll / Assets with SHA-256 and license provenance.

## Architecture Patterns

### System Architecture Diagram

```
 launch Todo2026.exe
        |
        v
 App.OnStartup  (no StartupUri)
        |
        |-- SettingsLocator --> %APPDATA%\Todo2026\settings.yaml
        |        |  absent ------------> FirstRun: default Data Path, write settings.yaml (CreateNew)  [2a]
        |        |  unreadable/invalid -> Notice(Error), default Data Path, DO NOT write            [2b]
        |        |  valid --------------> configured Data Path
        |        v
        |-- DataPathResolver (relative -> AppContext.BaseDirectory; absolute as-is)
        |        v
        |-- DataStoreOpener (probe without creating, then open)
        |        |  folder absent + FirstRun .............. create folder + store             [3a]
        |        |  folder exists, no .db ................. create empty store
        |        |  .db exists ............................ open, check UserVersion
        |        |  anything else (missing folder after use, ACL, locked, corrupt, newer schema)
        |        |        --> Unavailable(path, cause), nothing created/modified/deleted      [3b]
        v        v
   StartupResult { Settings, DataPath, Notices[], Store: Ready(LiteDatabase) | Unavailable(cause) }
        |
        v
 CompositionRoot.Build(StartupResult)  --> ServiceProvider (ValidateOnBuild)
        |   Ready:       LiteDatabase instance, repositories, SessionHistory, pages
        |   Unavailable: no LiteDatabase, Backlog/Archive entries disabled
        v
 MainWindow --> DashboardView --> DashboardViewModel
                  |  Entries: Backlog(Ctrl+1) Archive(Ctrl+2) Settings(Ctrl+3)   <-- ActionRegistry
                  |  ActivePage: Backlog (Ready) | Settings (Unavailable)
                  |  NotificationCenter  <-- StartupResult.Notices (banner, dismissible)
                  v
          BacklogPage (reads ordered ITEMs -> empty state) | ArchivePage (placeholder) | SettingsPage (Data Path read-only)
```

### Recommended Project Structure
```
Todo2026.slnx                      # explicit: dotnet new sln --format slnx  [ASSUMED default in SDK 10]
global.json                        # pins SDK 10.0.x, rollForward latestFeature
Directory.Build.props              # TFM-independent: Nullable, LangVersion 14.0, warnings policy, analyzers
Directory.Packages.props           # central versions (above)
.editorconfig
src/
  Todo2026.Core/                   # net10.0 (no WPF). namespaces Todo2026.Core.*
    Domain/                        # Item, Tag, Reminder, Link, Priority, ItemStatus (entity-model vocabulary)
    Settings/                      # SettingsLocator, SettingsFile, AppSettings, DataPathResolver
    Startup/                       # StartupCoordinator, StartupResult, DataStoreStatus, StartupNotice
    Storage/                       # DataStore (opens LiteDatabase), StoreMapper, ItemRepository, TagRepository, BacklogOrderRepository, StoreFailure
    History/                       # ChangeHistory, HistoryStep
    Actions/                       # ActionDefinition, ActionRegistry
  Todo2026.App/                    # net10.0-windows, WinExe, UseWPF. namespaces Todo2026.App.*
    App.xaml(.cs)  app.manifest  CompositionRoot.cs
    Resources/Tokens/  Colors.xaml Brushes.xaml Radii.xaml Spacing.xaml Typography.xaml Effects.xaml Motion.xaml Icons.xaml
    Resources/Styles/  Text.xaml Navigation.xaml IconButton.xaml Banner.xaml
    Resources/Fonts/   Inter-Regular.ttf Inter-SemiBold.ttf Inter-Bold.ttf  LICENSE-Inter.txt  README.md (source URL + SHA-256)
    Views/             MainWindow, DashboardView, BacklogPageView, ArchivePageView, SettingsPageView, NotificationBannerView
    ViewModels/        DashboardViewModel, NavigationEntry, BacklogPageViewModel, ArchivePageViewModel, SettingsPageViewModel
    Services/          ActionBindingService, NotificationCenter
tests/
  Todo2026.Tests/                  # net10.0-windows, UseWPF (for [STATestMethod] tests)
scripts/                           # verify.ps1 (build+test), publish.ps1, smoke-phase1.ps1
artifacts/                         # publish output (git-ignored)
```
`.gitignore` additions (existing file already ignores `**/bin/`, `**/obj/`, `.vs/`, `TestResults/`, `*.log`): add `artifacts/`, `*.db`, `*-log.db`, `**/Data/` (default Data Path next to exe when run from a build or publish folder).

### Pattern 1: Directory.Build.props (policy)
```xml
<Project>
  <PropertyGroup>
    <LangVersion>14.0</LangVersion>               <!-- spec says C# 14; pin so a later SDK default (C# 15) cannot drift -->
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <WarningsNotAsErrors>NU1900</WarningsNotAsErrors>  <!-- vulnerability-feed unreachable offline; NU1901-1904 stay errors -->
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <AnalysisLevel>latest-recommended</AnalysisLevel>
    <NuGetAudit>true</NuGetAudit>
    <InvariantGlobalization>false</InvariantGlobalization>
  </PropertyGroup>
</Project>
```
Rationale: default `LangVersion` follows the TFM, so pinning 14.0 is belt and braces `[CITED: learn.microsoft.com configure-language-version: "the default version aligns with the project's target framework"]`. `AnalysisLevel`/`TreatWarningsAsErrors` noise is a risk (`[ASSUMED]` medium): allow targeted `.editorconfig` severity downgrades with a comment rather than disabling the policy.

### Pattern 2: csproj fragments
```xml
<!-- src/Todo2026.App/Todo2026.App.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <AssemblyName>Todo2026</AssemblyName>
    <RootNamespace>Todo2026.App</RootNamespace>
    <ApplicationManifest>app.manifest</ApplicationManifest>
    <RuntimeIdentifiers>win-x64</RuntimeIdentifiers>   <!-- plural: allowed RIDs only; self-contained is chosen at publish -->
  </PropertyGroup>
  <ItemGroup>
    <Resource Include="Resources\Fonts\*.ttf" />        <!-- must be Resource, not EmbeddedResource -->
    <None Include="Resources\Fonts\LICENSE-Inter.txt" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
  </ItemGroup>
  <ItemGroup>
    <PackageReference Include="CommunityToolkit.Mvvm" />
    <PackageReference Include="Microsoft.Extensions.DependencyInjection" />
    <ProjectReference Include="..\Todo2026.Core\Todo2026.Core.csproj" />
  </ItemGroup>
</Project>
```
`<Resource>` (not `<EmbeddedResource>`) is required for WPF fonts `[CITED: learn.microsoft.com/dotnet/desktop/wpf/advanced/packaging-fonts-with-applications]`. Core: `<TargetFramework>net10.0</TargetFramework>`. Tests: `<TargetFramework>net10.0-windows</TargetFramework><UseWPF>true</UseWPF>`.

### Pattern 3: Self-contained at PUBLISH time only
Do not put `SelfContained`/`RuntimeIdentifier` in the App csproj: the SDK validates that executable references match self-contained-ness (the Tests project would reference a self-contained exe; `[ASSUMED]` NETSDK1150/1151, workaround property `ValidateExecutableReferencesMatchSelfContained=false`). Publish with explicit flags (see Environment/INTEG-03 section). `dotnet build`/`dotnet test` stay framework-dependent and use the SDK's bundled Desktop runtime.

### Pattern 4: Startup decision table (Core, pure logic + injected facts)

| # | Observed | Result | Spec flow |
|---|----------|--------|-----------|
| 1 | `settings.yaml` absent (`File.Exists` false) | `IsFirstRun`, path = default (`Data` relative). Write settings with `FileMode.CreateNew` via temp file + `File.Move`; on `IOException`(exists) re-read as 2b; on other failure add Error notice "settings could not be saved", continue | 2a |
| 2 | exists, read/parse/validate fails | Error notice (reason + file path), path = default for this session, **never write** | 2b |
| 3 | exists and valid | path = resolved configured value | main |
| 4 | path exists as a *file*, or path invalid (device path, invalid chars) | `Unavailable("not a folder" / "invalid path")` | 3b |
| 5 | folder absent AND `IsFirstRun` | create folder (+ store); if creation throws `UnauthorizedAccessException`/`IOException` -> `Unavailable(cause)` | 3a |
| 6 | folder absent AND settings valid (not first run) | `Unavailable("folder not found; drive disconnected or folder removed")`, create nothing | 3b |
| 7 | folder absent AND settings invalid (2b, default path) | create default folder + empty store (DC-07; alternative: treat as 3b) | 2b+3a |
| 8 | folder exists, no `Todo2026.db` | create empty store (consistent with *Change Data Path* 3a "contains no data") | 3a-like |
| 9 | `Todo2026.db` exists | open `LiteDatabase`; map failures to causes (below); then check `UserVersion` | main / 3b |

Cause mapping (exception -> user text, always including the path): `DirectoryNotFoundException`/`DriveNotFoundException` -> folder/drive not found; `UnauthorizedAccessException` -> no read/write permission; `IOException` with `HResult & 0xFFFF` in {32, 33} -> file in use by another process (another Todo2026 running?); `LiteException` with `ErrorCode` 103 (`INVALID_DATABASE`) or 999 (`INVALID_DATAFILE_STATE`) -> data file corrupt or not a Todo2026 data file; `PathTooLongException`/`ArgumentException`/`NotSupportedException` -> invalid path; `UserVersion` greater than supported -> created by a newer version. Constants verified in LiteDB source: `INVALID_DATABASE = 103`, `INVALID_DATAFILE_STATE = 999`, `ALREADY_OPEN_DATAFILE = 124`, `LOCK_TIMEOUT = 120` `[VERIFIED: LiteDB v5.0.21 LiteDB/Utils/LiteException.cs]`. The exact exception type thrown for a garbage file is `[ASSUMED]`: pin it in the Wave 0 spike by test, and make the mapper catch `LiteException` generally as "corrupt/unreadable".

**Never probe by creating.** Reliable probes without creating data: `Directory.Exists`, `File.Exists`, open `FileStream(FileMode.Open, FileAccess.Read, FileShare.ReadWrite)` for readability; the write-permission probe IS the LiteDB open (`FileAccess.ReadWrite`, share `Read`, verified `FileStreamFactory.cs` lines 43-45). Do not create temp probe files in the Data Path. Note `File.Exists` returns false on access errors, which is why first-run settings writes use `CreateNew`.

### Pattern 5: DataStore + mapper + transaction helper (Core.Storage)
```csharp
// Opened ONCE by startup; the composition root registers the instance; App.OnExit disposes it
// (M.E.DI does not dispose instances it did not create).
public static LiteDatabase Open(string absoluteDbPath)
{
    var mapper = new BsonMapper
    {
        TrimWhitespace = false,        // default true: would silently trim Title/Description/Contents
        EmptyStringToNull = false,     // default true: "" would come back as null
        SerializeNullValues = false,
        EnumAsInteger = false,         // enums as strings (stable, readable)
    };
    mapper.RegisterType<DateOnly>(
        d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        b => DateOnly.ParseExact(b.AsString, "yyyy-MM-dd", CultureInfo.InvariantCulture));
    StoreMapper.Configure(mapper);     // fluent Entity<Item>().Id(...) etc.; keeps domain free of LiteDB attributes

    // ConnectionString OBJECT, never string concatenation: a Data Path containing ';' or '=' would otherwise
    // inject options such as "upgrade=true" or "password=...".
    var cs = new ConnectionString
    {
        Filename = absoluteDbPath,                 // always absolute: relative = "from DLL directory"
        Connection = ConnectionType.Direct,        // default; exclusive file lock, fastest
        Collation = Collation.Binary,              // fixed at creation; culture-independent ordering, portable data folder
    };
    return new LiteDatabase(cs, mapper);
}

// Per-thread transaction: BeginTrans() returns false when this thread already has one (nested call joins).
public T InTransaction<T>(Func<T> work)
{
    var owns = _db.BeginTrans();
    try { var r = work(); if (owns) _db.Commit(); return r; }
    catch { if (owns) _db.Rollback(); throw; }
}
```
Verified in source: `BeginTrans()` "Transaction are created 'per-thread'. There is only one single transaction per thread. Return true if transaction was created or false if current thread already in a transaction"; `Commit()`/`Rollback()` return bool; a cursor left open throws "This thread contains an open cursors/query. Close cursors before Begin()" `[VERIFIED: LiteDB v5.0.21 LiteDatabase.cs lines 128-141, Engine/Transaction.cs]`. So: materialize queries with `.ToList()` before `Commit`, never `await` inside `work`, and keep repository calls synchronous on the UI thread (data set is tiny).

### Pattern 6: Persisted shapes (thinnest honest tracer)
- Collections: `items` (`Item`), `tags` (`Tag`), `backlog_order` (single document `{ _id: 1, itemIds: [Guid...] }`). Schema version in `db.UserVersion` (pragma, verified property in `LiteDatabase.cs` line 308), `1` after creation; `0` = fresh, `>1` = newer app.
- IDs: `Guid` generated by the app with `Guid.CreateVersion7()` `[ASSUMED: .NET 9+ API]` so undo/redo can re-insert with the same Id and tests are deterministic (do not use LiteDB auto-id: ids are not persisted across reopen, "a deleted document's id can be reused after the file is reopened" `[CITED: litedb.org/docs/object-mapping]`).
- TAG: `Id` Guid + `Name` + `NameKey` (= `Name.ToLowerInvariant()`, unique index) + `Color`. The ITEM references TAG by name (entity-model §2.2).
- Ordering as ONE document of ordered ITEM ids beats a `position` field: Create/Reopen insert-first = one list insert; Archive/Delete = remove one id (relative order of others preserved by construction); Manual move = remove+insert; Default ordering = write a new list; Undo/redo snapshots = copy a list; entity-model §1 says the current ordering is "Not an ITEM field". Position fields need N-row renumbering inside transactions for every one of those. Document size: 16 bytes per Guid vs `MAX_DOCUMENT_SIZE = 2047 * MAX_DATA_BYTES_PER_PAGE` (about 16 MB) `[VERIFIED: Constants.cs line 71]`, thousands of ITEMs fit easily. Every ordering mutation must happen in the same `InTransaction` as the ITEM insert/delete so list and items cannot diverge.
- Reading the BACKLOG: items with Status OPEN/SCHEDULED ordered by the list; ids present in the list but missing in `items` are skipped, ITEMs missing from the list are appended in memory (never auto-heal on disk; start never modifies data per *Start APPLICATION* "Additional Information").
- Phase 1 scope: define `Item`, `Tag`, `Reminder`, `Link` as plain classes (mutable POCOs, parameterless ctor + public setters, which is the path LiteDB documents), the mapper config, the three repositories with only `GetOrderedBacklog()`, `Insert/Update` primitives needed by tests, and `UserVersion` init. NO create/edit UI. The one real startup read is the ordered BACKLOG (empty -> empty state); the one real write is store creation + `UserVersion`. The transactional guarantee (STORE-02) is proven by a test that inserts an ITEM and updates the ordering doc in one `InTransaction` and fails midway.

### Pattern 7: Session history infrastructure (Core.History)
Command-style steps holding undo/redo delegates; no snapshots of the whole database.
```csharp
public sealed record HistoryStep(string Description, Action Undo, Action Redo);

public sealed class ChangeHistory(int capacity = 50)   // spec: "not less than 20", oldest dropped
{
    // two LinkedList/Deque stacks; Push() clears redo, drops oldest beyond capacity
    // Undo(): peek top, run step.Undo(); only on success move step to redo stack. If Undo throws, history unchanged (APP-08).
    // Redo(): symmetrical. Clear(): used by not-undoable changes ("empties the history").
    // CanUndo / CanRedo + Changed event (INotifyPropertyChanged) for the circular buttons.
}
```
Two independent instances: `SessionHistory` (DI singleton, Phase 2) and a per-ITEM-PAGE instance created by the ITEM PAGE view model (Phase 3). The delegates perform the persisted change inside `DataStore.InTransaction`, so a failing persist throws before the history moves (use case *Undo* 3a). Phase 1 delivers the class + unit tests (bounded depth, redo cleared by a new push, failure leaves state, clear) and the DI registration; no UI.

### Pattern 8: Action Registry (Core table + App binding)
```csharp
public sealed record ActionDefinition(string Id, string Surface, string Label, IReadOnlyList<string> Shortcuts, string Trigger);

public static class ActionRegistry
{
    public static readonly ActionDefinition DashboardShowBacklog = new("Dashboard.ShowBacklog", "Dashboard", "Backlog", ["Ctrl+1"], "Click on the Backlog item in the DASHBOARD main menu");
    // ... ShowArchive Ctrl+2, ShowSetting Ctrl+3, Undo ["Ctrl+Z"], Redo ["Ctrl+Y", "Ctrl+Shift+Z"] (declared, inert in Phase 1)
    public static IReadOnlyList<ActionDefinition> All { get; } = [ /* ... */ ];
}
```
Spec rows (verbatim, `ui-ux-specs.md` lines 144-146): `<Action:Dashboard.ShowBacklog>` `Ctrl+1`; `<Action:Dashboard.ShowArchive>` `Ctrl+2`; `<Action:Dashboard.ShowSetting>` `Ctrl+3`. Undo `Ctrl+Z`, Redo `Ctrl+Y`, `Ctrl+Shift+Z` (lines 133-134). IDs use the spec string without the `<Action:`/`>` wrapper. Labels are empty in the spec for the Dashboard rows ("the implementing agent chooses it"): use "Backlog", "Archive", "Settings".
App side: `ActionBindingService` turns each definition with a registered `ICommand` into `KeyBinding`s on the `Window.InputBindings` using `KeyGestureConverter` (`ConvertFromInvariantString("Ctrl+1")` `[ASSUMED]` digit handling; verify in a STA test, fallback `new KeyGesture(Key.D1, ModifierKeys.Control)`). Bind to commands, never to code-behind handlers, so disabling is by `CanExecute` (entry disabled in 3b, menu hidden on ITEM PAGE in Phase 2). A definition without a registered command is an error at startup in Debug and a failing test.
Conformance test (cheap, valuable): parse `.specs/ui-ux-specs.md` §2 tables with a regex over rows starting `| \`<Action:`, extract Action id and Shortcut cell, and assert (a) every registered action exists in the spec with identical shortcut set and (b) Phase 1 required set is registered. Phase 6 flips (a) to full equality (every spec row registered).

### Pattern 9: Navigation shell
`DashboardViewModel` holds `IReadOnlyList<NavigationEntry> Entries` (record: `Id`, `Label`, `IconKey`, `ActionId`, `IsEnabled`, `Func<ObservableObject>? CreatePage`) built by the composition root, `ActivePage`, and one `NavigateCommand`. Implicit `DataTemplate`s map page view-model types to views. Entries render as `RadioButton`s (GroupName "Nav", `IsChecked` bound to active, `Command`, `AutomationProperties.AutomationId` "Nav.Backlog" etc.) styled by `Style.NavItem`; `IsEnabled=false` triggers the muted brush. In the Unavailable composition the Backlog/Archive entries have `IsEnabled=false` and `CreatePage=null`; `ActivePage` = Settings; Ctrl+1/2 commands are not executable. Page view models are never resolved through `IServiceProvider` inside view models (no service locator); the composition root builds the entry list. Later phases needing parameterized pages (ITEM PAGE) use factory delegates registered at the root.

### Pattern 10: Notification mechanism
One in-app, non-modal, persistent, dismissible banner at the top of the DASHBOARD content area, fed by a singleton `NotificationCenter` (`Show(Severity, title, detail)`, `ObservableCollection<Notification>`). Errors never auto-dismiss (they name a path and cause). Dismiss uses the circular icon button (spec §1.7 "Compact navigation prefers circular icon buttons") with the `x-mark` icon. In 3b also render an inline status block on the SETTINGS PAGE with the cause and the `settings.yaml` location (Change Data Path ships in Phase 6, so the USER recovers by fixing the folder/drive, editing `settings.yaml`, and restarting). `MessageBox` is rejected: modal, off-style, blocks UIA smoke tests. Later phases (Undo persist failure, Save failure) reuse `NotificationCenter`.

### Pattern 11: Design tokens
Dictionaries merged in `App.xaml` in this order (StaticResource needs definition-before-use): Colors, Brushes, Radii, Spacing, Typography, Effects, Motion, Icons, then Styles. Key naming matches the spec: `Color.Accent` (type `Color`), `Brush.Accent` (`SolidColorBrush`, `po:Freeze="True"`), `Radius.Card` (`CornerRadius`), `Space.1`.. (`sys:Double`) plus ready-made `Thickness` insets (`Inset.Card`, `Inset.Page`) so views never write numbers, `FontSize.Title/Subtitle/Body/Secondary`, `FontFamily.Base`, `Effect.Elevation`, `Duration.Fast/Normal`. Use `StaticResource` for tokens (one light theme, no runtime theming; faster, fails at load if misspelled); `DynamicResource` only if theming appears later.

Spec values to encode (verbatim quotes, `ui-ux-specs.md` lines 37-48, 61-64, 69, 77):
`Color.PageBackground` `#EEF2FC`; `Color.Surface` `#F9FAFE`; `Color.SurfaceRaised` `#FFFFFF`; `Color.Accent` `#3F4FA0`; `Color.TextPrimary` `#1F2A44`; `Color.TextSecondary` `#6B7694`; `Color.Separator` `#E3E8F5`; `Color.Pastel.Blue` `#E3EBFB`; `Color.Pastel.Lavender` `#E9E6F8`; `Color.Pastel.Yellow` `#FFF4D6`; `Color.Pastel.Green` `#E1F3E6`; `Color.Pastel.Peach` `#FDE8DC`. `Radius.Container` "28–32"; `Radius.Card` "12–20". Shadow: "`DropShadowEffect` with `Color=#3C4B82`, `Opacity=0.07`, `BlurRadius=40`, `ShadowDepth=12`, `Direction=270`". Type scale: "Title 20, Subtitle 16, Body 14, Secondary 12". Recommended picks inside the ranges: `Radius.Container=32`, `Radius.Card=16`, spacing `Space.Half=4`, `Space.1=8`, `Space.2=16`, `Space.3=24`, `Space.4=32`, `Space.5=40`, `Space.6=48`, `Duration.Fast=0:0:0.15`, `Duration.Normal=0:0:0.2`. Define `Color.Shadow=#3C4B82` as its own token so `Effect.Elevation` references `{StaticResource Color.Shadow}`. Disabled/muted nav = `Color.TextSecondary` plus reduced opacity token (do not invent a new gray).

### Pattern 12: Icons (Heroicons v2.2.0 outline, MIT)
Heroicons outline SVGs are 24x24, `<path d>` only, `stroke-width="1.5"`, round caps/joins `[VERIFIED: raw.githubusercontent.com/tailwindlabs/heroicons src/24/outline/*.svg, release v2.2.0 2024-11-18, MIT]`. WPF `StreamGeometry` mini-language accepts the `d` strings as-is (M, L, H, V, C, Z). Store each as `<StreamGeometry x:Key="Icon.Backlog">...</StreamGeometry>` and render with a Path style that inherits the text color:
```xml
<Style x:Key="Style.Icon" TargetType="Path">
  <Setter Property="Width" Value="24"/><Setter Property="Height" Value="24"/>
  <Setter Property="Stretch" Value="None"/>
  <Setter Property="StrokeThickness" Value="{StaticResource Stroke.Icon}"/>   <!-- 1.5 -->
  <Setter Property="StrokeStartLineCap" Value="Round"/><Setter Property="StrokeEndLineCap" Value="Round"/>
  <Setter Property="StrokeLineJoin" Value="Round"/>
  <Setter Property="Stroke" Value="{Binding Path=(TextElement.Foreground), RelativeSource={RelativeSource Self}}"/>
</Style>
```
The `(TextElement.Foreground)` inherited-property binding makes the icon follow the parent control's `Foreground` (accent when active, secondary when disabled) with no custom control `[ASSUMED]`, verify in the smoke/manual check. Icons for Phase 1 (7): `queue-list` (Backlog), `archive-box` (Archive; also the name the spec uses in §2.3), `cog-6-tooth` (Settings), `exclamation-triangle` (error banner), `x-mark` (banner dismiss), `inbox` (empty state), `information-circle` (info banner, optional). Declare `arrow-uturn-left`/`arrow-uturn-right` for Phase 2 Undo/Redo only when needed (YAGNI). Fetch each SVG from the pinned tag `v2.2.0`, copy the `d` attribute verbatim, record source URL + MIT notice in `Resources/Icons.README.md`.

### Pattern 13: Fonts
Embed static TTFs, not the variable font: Inter ships `InterVariable.ttf` plus static files; WPF's DirectWrite integration supports only named instances of variable fonts `[CITED: search result summarizing MS docs, MEDIUM]`, so static weights are the safe choice. Inter 4.1 (release 2024-11-16, `Inter-4.1.zip`, SHA-256 `9883fdd4a49d4fb66bd8177ba6625ef9a64aa45899767dde3d36aa425756b11e`) contains `extras/ttf/Inter-Regular.ttf`, `Inter-Medium.ttf`, `Inter-SemiBold.ttf`, `Inter-Bold.ttf`, and `LICENSE.txt` (SIL OFL 1.1, "Copyright (c) 2016 The Inter Project Authors") `[VERIFIED: downloaded and listed this session]`. Name tables (read from the files): Regular and Bold are `ID1 "Inter"` (Regular/Bold subfamily); SemiBold is `ID1 "Inter SemiBold"`, `ID16 "Inter"`, `ID17 "SemiBold"`; `fsType` 0 in all `[VERIFIED]`. Embed Regular, SemiBold, Bold (spec: titles semibold/bold, body regular); skip Medium (YAGNI). Ship `LICENSE.txt` as `LICENSE-Inter.txt` in the publish output.
```xml
<FontFamily x:Key="FontFamily.Base">/Todo2026.App;component/Resources/Fonts/#Inter, Segoe UI Variable, Segoe UI</FontFamily>
```
Syntax follows the documented library form `/Lib;Component/#Family` and comma fallback `[CITED: packaging-fonts-with-applications]`; the documented limitation is that `pack://` absolute URIs are invalid for programmatic `FontFamily` construction. The doc also says "In cases where there is an incorrect reference, the application falls back to using an available font", i.e. a wrong URI fails SILENTLY, so verification must be explicit (below). Whether WPF groups the ID16 "Inter" family so that `FontWeights.SemiBold` resolves to the SemiBold face is `[ASSUMED]`: Wave 0 spike test must assert `Typeface("Inter", SemiBold).TryGetGlyphTypeface().Weight` and `FamilyNames`; fallback if it fails: use a second key `FontFamily.Semibold` = `.../#Inter SemiBold` with `FontWeight=Normal`.
Runtime proof that Inter is used: STA test builds a `Typeface` from `FontFamily.Base`, calls `TryGetGlyphTypeface`, and asserts `glyph.FamilyNames` contains "Inter" (and the resource stream list of `Todo2026.App.g.resources` contains the three TTFs, non-STA). Manual UAT: visually confirm Inter's glyphs.

### Pattern 14: Window, DPI, manifest
Standard Windows chrome (no custom `WindowChrome`: YAGNI/risk), `Title="Todo2026"`, default 1280x800, `MinWidth 960`, `MinHeight 640`, `UseLayoutRounding="True"`, `SnapsToDevicePixels="True"`. WPF apps are system-DPI-aware by default and must opt in to per-monitor awareness via `app.manifest` `[CITED: github.com/microsoft/WPF-Samples PerMonitorDPI readme]`:
```xml
<application xmlns="urn:schemas-microsoft-com:asm.v3"><windowsSettings>
  <dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/pm</dpiAware>
  <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness>
</windowsSettings></application>
```
(`dpiAwareness` overrides `dpiAware` on versions that support it `[CITED: learn.microsoft.com Win32 application manifests]`; known issue dotnet/wpf#7609 reports the manifest not taking effect on one TFM/SDK combo, so verify on the real build `[MEDIUM]`.)

### Pattern 15: App lifetime
Remove `StartupUri`; `App.OnStartup` runs `StartupCoordinator`, builds the container (`ValidateOnBuild=true, ValidateScopes=true`), creates `MainWindow`, shows it. `DispatcherUnhandledException` -> log to `Debug`/file-less + `NotificationCenter` error (do not swallow silently). `OnExit` disposes the provider and the opened `LiteDatabase` (clean checkpoint; after a crash LiteDB recovers from its WAL log file `[CITED: LiteDB README "Data recovery after write failure (WAL log file)"]`). `CompositionRoot.Build(StartupResult)` must be callable again: Phase 6's "app reloads" after Change Data Path = dispose + rebuild (a pre-opened `LiteDatabase` singleton cannot be re-pointed; see DC-09). No single-instance guard in Phase 1 (DC-18): Direct mode already prevents two writers; a second instance would hit the locked-file cause and show the 3b UI with the "in use by another process" text.

### Anti-Patterns to Avoid
- **Opening the DB in a repository or view model** (spec §1.4 forbids it).
- **Building the LiteDB connection string by concatenation** with the user-supplied path (option injection).
- **Holding `BeginTrans` across `await`** (per-thread) or leaving a query un-materialized when committing.
- **Using `BsonMapper.Global`** (shared mutable global; tests would bleed config). Use an instance.
- **Probing writability by creating a file in the Data Path** (violates "no data created" in 3b).
- **Reading `Assembly.Location` or `Environment.CurrentDirectory`** for the default Data Path (empty / wrong in single-file or when launched from a shortcut).
- **Hardcoded literals in views** (colors, radii, spacing, font sizes); animating shared frozen brushes (throws "Cannot animate ... on an immutable object instance"); animate a template-local `SolidColorBrush`, or use trigger-only hover for Phase 1.
- **`ThemeMode`/Fluent theme** (.NET 9+ opt-in) mixed with custom templates: do not enable it; all controls Phase 1 uses are custom-templated.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| YAML parse/emit | Line parser for `dataPath:` | YamlDotNet with concrete DTO | Quoting, comments, BOM, escapes; spec-locked |
| Atomic file writes | Write-then-hope | temp file + `File.Move` (`CreateNew` semantics) / `File.Replace` | Torn writes corrupt `settings.yaml` |
| Path normalization | String slicing | `Path.GetFullPath(p, baseDir)`, `Path.GetRelativePath`, `Path.IsPathRooted` | Separators, `..`, trailing slashes, drives |
| Transactions | Manual undo of partial writes | LiteDB `BeginTrans/Commit/Rollback` | WAL + rollback already ACID `[CITED: LiteDB README "ACID with full transaction support"]` |
| MVVM plumbing | Own `INotifyPropertyChanged`/`ICommand` | CommunityToolkit.Mvvm generators | Spec-locked |
| DI | Static service locator | M.E.DI at the composition root | Spec-locked |
| Keyboard gesture parsing | Manual key/modifier parser | `KeyGestureConverter` / `KeyGesture` | Localized display strings, modifiers |
| SVG -> geometry | SVG parsing library at runtime | Copy the `d` string into `StreamGeometry` | Heroicons outline are path-only; zero dependency |
| Font loading | Reading TTF bytes / `PrivateFontCollection` | WPF `Resource` build action + `#Family` URI | Documented path |
| Test temp folders | Hard-coded paths | `Path.Combine(Path.GetTempPath(), "Todo2026.Tests", Guid.NewGuid().ToString("N"))` + `[TestCleanup]` | Isolation, parallel safety |
| Undo/redo | (small, spec-specific) | The tiny `ChangeHistory` above is intentionally hand-rolled | No library fits "persisting delegates + bounded + two instances"; keep to ~60 lines |

**Key insight:** Phase 1's complexity is in classification and ordering of failure paths, not in any library gap. Everything risky (SDK, SAC, WPF font/URI semantics, LiteDB open-creates) is a verification problem, so every one of those has an explicit probe or test below.

## Runtime State Inventory

Not applicable: greenfield, no rename/refactor/migration. State explicitly: stored data none, live service config none, OS-registered state none, secrets none, build artifacts none (verified: repo contains only `.specs`, `.planning`, `.claude`, `CLAUDE.md`, `.gitignore`).

## Common Pitfalls

### Pitfall 1: Smart App Control (enforcement) blocks unsigned local builds
**What goes wrong:** `dotnet test` or launching `Todo2026.exe`/test assemblies fails with "An Application Control policy has blocked this file" (0x800711C7) or a SAC dialog; the smoke test never sees a window.
**Why it happens:** SAC is **On** on this machine (`Get-MpComputerStatus.SmartAppControlState` = "On"; registry `VerifiedAndReputablePolicyState` = 1, which Microsoft documents as "On (Enforcement)") `[VERIFIED: PowerShell run this session; CITED: learn.microsoft.com test-your-app-with-smart-app-control]`. Locally compiled binaries have no trusted signature or reputation; a Microsoft Q&A answer states unsigned dev builds of WinForms/WPF apps are treated as untrusted and blocked `[CITED: learn.microsoft.com/answers (smart app control blocks winforms wpf sample appli), MEDIUM]`. Switching to Off is one-way in Settings.
**How to avoid:** Wave 0 task 1b: right after SDK install, `dotnet new console` + `dotnet run` + `dotnet new mstest` + `dotnet test` in a temp folder. If blocked, STOP and raise a `checkpoint:human-action` (USER decides: turn SAC off, accepting one-way, or sign with a trusted cert). The executor must not change SAC settings itself.
**Warning signs:** CodeIntegrity Operational log events 3077; `dotnet build` ok but run/test fails.

### Pitfall 2: LiteDB `OpenOrCreate` creates files
**What goes wrong:** Opening a Data Path that "should be unavailable" quietly creates `Todo2026.db` (and `-log` file) in an existing empty folder, violating 3b "no data created".
**Why it happens:** `FileMode.OpenOrCreate` when writable `[VERIFIED: FileStreamFactory.cs line 43]`. Missing *folder* does throw `DirectoryNotFoundException` (LiteDB never creates the folder).
**How to avoid:** Decision table above: classify with `Directory.Exists`/`File.Exists` before `new LiteDatabase`, and only call the opener when the decision is "open" or "create".

### Pitfall 3: Silent data alteration by mapper defaults
**What goes wrong:** Description `""` returns `null`; leading/trailing whitespace is trimmed (Contents XAML, Titles).
**Why:** `TrimWhitespace = true`, `EmptyStringToNull = true` by default `[VERIFIED: BsonMapper.cs constructor]`.
**How to avoid:** Set both false; round-trip test with `"  x "`, `""`, `null`.

### Pitfall 4: `DateOnly` not mapped
**What goes wrong:** Serialization falls back to an object mapping and fails/garbles on read.
**Why:** No `DateOnly`/`TimeOnly` registration in 5.0.21 mapper (only Uri, DateTimeOffset, TimeSpan, Regex) `[VERIFIED: BsonMapper.cs lines 128-131]`; LiteDB `DateTime` is stored UTC-normalized, wrong for "dates without time component".
**How to avoid:** `RegisterType<DateOnly>` as ISO `yyyy-MM-dd` string (sortable). Test nullable `DateOnly?` (Deadline) round trip `[ASSUMED]` Nullable<T> delegates to the registered type.

### Pitfall 5: Transactions are thread-bound
**What goes wrong:** "The current thread already contains an open transaction" / commit on the wrong thread after `await`.
**How to avoid:** Synchronous `InTransaction` only; no `Task.Run` between begin and commit; materialize reads. Known v5 issue reports show this error for misuse `[CITED: github.com/mbdavid/LiteDB issues (via search), MEDIUM]`.

### Pitfall 6: Direct mode file lock vs backup/OneDrive/second instance
**What goes wrong:** A second Todo2026, a backup tool, or a cloud-sync client holds the file -> sharing violation at open -> user sees 3b.
**How to avoid:** Map `IOException` HResult 32/33 to a specific cause message; document that the default Data Path should not sit in a synced folder; the app data folder can be moved as a whole only after the DB is disposed and checkpointed (Phase 6 note).

### Pitfall 7: Self-contained assumptions
**Single-file:** `AppContext.BaseDirectory` is the right API for "next to the exe"; `Assembly.Location` returns empty string in single-file `[CITED: learn.microsoft.com single-file overview]`. If single-file is ever enabled, WPF native DLLs need `IncludeNativeLibrariesForSelfExtract=true` and extract to `%TEMP%/.net` (DLL planting surface); `IncludeAllContentForSelfExtract` makes `BaseDirectory` the extraction dir (do not use). **Trimming** is disabled for WPF in the SDK `[CITED: learn.microsoft.com trimming incompatibilities, WPF section]`: do not set `PublishTrimmed`. **ReadyToRun** adds a crossgen pack download for no measurable gain on a tiny app: skip. Self-contained publish downloads `Microsoft.NETCore.App.Runtime.win-x64` and `Microsoft.WindowsDesktop.App.Runtime.win-x64` from NuGet on first publish: network required. Expect roughly 150-200 MB of output `[ASSUMED]`.

### Pitfall 8: Default Data Path under `Program Files`
`<exe>\Data` is not writable by a standard user under `C:\Program Files` (UAC virtualization does not apply to .NET exes with a manifest; writes throw `UnauthorizedAccessException`). First run would land in 3b with a Data Path the USER cannot change until Phase 6. Do not change the spec silently: document "install to a user-writable folder" (README + the Settings-page error text names `settings.yaml` and how to set `dataPath`), list the `%LOCALAPPDATA%` fallback as an alternative in DC-03.

### Pitfall 9: `Environment.GetFolderPath(ApplicationData)` ignores the `APPDATA` env var
It calls the shell known-folder API `[ASSUMED]`, so a smoke test that sets `$env:APPDATA` would still touch the real profile. `SettingsLocator` should read the `APPDATA` environment variable first, falling back to `GetFolderPath` when unset (DC-17); unit tests inject the root via constructor parameter.

### Pitfall 10: WPF font fallback is silent
A wrong font URI renders Segoe UI with no error `[CITED: packaging doc]`. Automate the check (GlyphTypeface family names + resource stream names).

### Pitfall 11: `StaticResource` ordering and missing keys
Merged dictionary order matters; a missing key throws `XamlParseException` only when that view loads (could be mid-session). Static scan test: every `{StaticResource X}`/`{DynamicResource X}` in `Views/**` and `Resources/Styles/**` resolves to an `x:Key` in the dictionaries (or in the same file); plus smoke launch.

### Pitfall 12: Effects clip and cost
`DropShadowEffect` (BlurRadius 40) is clipped by parent bounds and blurs cost fill-rate on large surfaces: apply to the card/container `Border` only, leave margin for the shadow, share one frozen `Effect.Elevation`.

### Pitfall 13: Source-generator and MSTest 4 API drift
`[ObservableProperty]` on fields triggers analyzer suggestions toward `partial` properties (8.4.x); with warnings-as-errors prefer `public partial string? Title { get; set; }` for new code. MSTest 4 removed older assertion shapes (`Assert.ThrowsException` replaced by `Assert.Throws/ThrowsExactly`) `[ASSUMED]`. If the analyzer set is too noisy, downgrade specific IDs in `.editorconfig` with a reason.

### Pitfall 14: `ParseExact`/culture
Always use invariant culture for stored dates and YAML; `CurrentCulture` formats would break a data folder moved to another locale.

## Code Examples

### SettingsFile (Core.Settings)
```csharp
// Source: YamlDotNet README patterns; strict concrete DTO, no polymorphism, input capped.
public sealed class SettingsDocument { public string? DataPath { get; set; } }

public static SettingsLoadResult Load(string path)
{
    try
    {
        var info = new FileInfo(path);
        if (info.Length > 64 * 1024) return SettingsLoadResult.Invalid("file is larger than 64 KB");
        using var reader = new StreamReader(path, Encoding.UTF8);
        var doc = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)   // unknown keys throw: strict (no IgnoreUnmatchedProperties)
            .Build()
            .Deserialize<SettingsDocument>(reader);                     // concrete type: no tag-driven type selection
        return DataPathValidator.TryParse(doc?.DataPath, out var value, out var why)
            ? SettingsLoadResult.Ok(value) : SettingsLoadResult.Invalid(why);
    }
    catch (YamlException ex) { return SettingsLoadResult.Invalid(ex.Message); }
    catch (IOException ex) { return SettingsLoadResult.Unreadable(ex.Message); }
    catch (UnauthorizedAccessException ex) { return SettingsLoadResult.Unreadable(ex.Message); }
}
```
Written file content: `dataPath: Data` + newline. First-run write: serialize to `settings.yaml.<guid>.tmp` in the same directory, then `File.Move(tmp, final, overwrite: false)`; on `IOException` because it exists, treat as race -> re-read (2b path). Strictness of unknown keys is `[ASSUMED]` YamlDotNet default (throws `YamlException`); pin by test.

### DataPathResolver
```csharp
public static string Resolve(string stored, string baseDir)      // baseDir = AppContext.BaseDirectory (injected)
    => Path.IsPathRooted(stored) ? Path.GetFullPath(stored) : Path.GetFullPath(stored, baseDir);

public static string ToStored(string absolute, string baseDir)   // inside exe folder -> relative; else absolute
{
    var rel = Path.GetRelativePath(baseDir, absolute);
    return Path.IsPathRooted(rel) || rel.StartsWith("..", StringComparison.Ordinal) ? absolute : rel;
}
```
Validation (`DataPathValidator`): non-blank, no invalid path chars, reject `\\.\` and `\\?\` device/extended prefixes and reserved device names after `GetFullPath`, allow UNC (USER's choice; warn in docs about network share locking). `Path.GetFullPath` also normalizes `..` so the stored form cannot smuggle traversal into the *comparison*.

### Token source-scan test (no WPF load, runs everywhere)
```csharp
[TestMethod, TestCategory("Unit")]
public void Views_contain_no_hardcoded_style_values()
{
    var root = RepoRoot.Find();                                      // walk up from AppContext.BaseDirectory to Todo2026.slnx
    var banned = new[]
    {
        @"#[0-9A-Fa-f]{3,8}\b",                                      // hex colors
        @"(Foreground|Background|Fill|Stroke|BorderBrush)=""(?!\{)", // literal/named brushes
        @"(CornerRadius|FontSize|Margin|Padding|FontFamily)=""(?!\{)(?!0"")", // allow {StaticResource}, allow literal 0
    };
    foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src/Todo2026.App"), "*.xaml", SearchOption.AllDirectories)
                 .Where(f => !f.Contains(Path.Combine("Resources", "Tokens"))))   // tokens files are the ONE place values live
        foreach (var rx in banned)
            Assert.IsFalse(Regex.IsMatch(File.ReadAllText(file), rx), $"{file}: {rx}");
}
```
Token-file tests (also XML-only): colors equal the spec table; spacing values in `{0,4,8,16,24,32,...}` i.e. `v % 8 == 0 || v == 4`; `Radius.Container` in 28..32, `Radius.Card` in 12..20; type scale exactly 20/16/14/12; shadow parameters equal `3C4B82`/0.07/40/12/270; durations between 150 and 200 ms; no `#000000` anywhere; every icon geometry parses and every icon style has no `Fill`.

### Smoke script outline (`scripts/smoke-phase1.ps1`, needs an interactive desktop)
```powershell
# 1 copy artifacts\publish\win-x64 to a temp dir; 2 set child env APPDATA to temp\appdata (ProcessStartInfo.Environment)
# 3 first run: start exe; poll Process.MainWindowHandle -ne 0 within 20 s; assert title 'Todo2026'
#   assert temp\appdata\Todo2026\settings.yaml contains 'dataPath: Data'; assert temp\app\Data\Todo2026.db exists
#   CloseMainWindow(); WaitForExit(15 s); ExitCode 0
# 4 second run: settings.yaml bytes identical, db still opens (window appears)
# 5 invalid settings: write ':::' -> run -> file bytes unchanged, window appears, default Data store exists
# 6 unavailable: settings 'dataPath: <temp>\missing' -> run -> window appears, '<temp>\missing' still does not exist
# optional UIA: [System.Windows.Automation] find AutomationId 'Nav.Backlog' -> IsEnabled False (case 6)
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| `[ObservableProperty]` on fields | `partial` properties | CommunityToolkit.Mvvm 8.4.0 (2024-12-12) + C# 13/14 | Use for new code; analyzer nudges fields |
| `.sln` | `.slnx` solution format | .NET 9.0.200+/10 SDK | Prefer `.slnx` `[ASSUMED]` |
| VSTest-only `dotnet test` | Microsoft.Testing.Platform opt-in via `global.json` | .NET 10 SDK `[CITED: learn.microsoft.com whats-new dotnet-10 sdk]` | Stay on VSTest (default) with MSTest metapackage; do not add the `test.runner` block unless moving to xUnit v3/MTP |
| WPF default Aero2 | Fluent theme opt-in (`ThemeMode`) | .NET 9/10 | Not used; custom templates |
| LiteDB 5 stable | LiteDB 6 prerelease line | 2025-2026 | Stay on 5.0.21; revisit only when 6 is stable |

**Deprecated/outdated:** FluentAssertions free usage (v8 commercial); `Assert.ThrowsException` in MSTest 4; BinaryFormatter-based clipboard paths (irrelevant now).

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | `.slnx` is the default solution format of SDK 10 and `dotnet new sln --format slnx` works | Structure | Low: fall back to `.sln` |
| A2 | `Environment.GetFolderPath(ApplicationData)` ignores `%APPDATA%` overrides | Pitfall 9 | Low: reading the env var first is harmless either way |
| A3 | NETSDK1150/1151 block a non-self-contained project referencing a self-contained exe | Pattern 3 | Low: publish-time flags are valid regardless |
| A4 | `KeyGestureConverter` parses `Ctrl+1` | Pattern 8 | Low: fallback to `new KeyGesture(Key.D1, ModifierKeys.Control)` |
| A5 | `{Binding (TextElement.Foreground), RelativeSource Self}` on a `Path` inherits the parent's Foreground | Pattern 12 | Medium: fallback = bind Stroke to `RelativeSource AncestorType=Control` Foreground |
| A6 | WPF resolves Inter SemiBold (ID16 family "Inter") for `FontWeights.SemiBold` via `#Inter` | Pattern 13 | Medium: fallback second family key `#Inter SemiBold` |
| A7 | Segoe UI Variable fallback name `Segoe UI Variable` resolves in WPF (font has `fvar`, family "Segoe UI Variable") | Pattern 13 | Low: Inter is embedded; `Segoe UI` follows in chain |
| A8 | LiteDB `Nullable<DateOnly>` honors the registered `DateOnly` mapping | Pitfall 4 | Low: spike test |
| A9 | Garbage file open throws `LiteException` 103/999 (not another type) | Pattern 4 | Low: catch `LiteException` generally |
| A10 | YamlDotNet default throws on unknown properties | Code Examples | Low: add explicit check |
| A11 | `Guid.CreateVersion7()` exists (.NET 9+) | Pattern 6 | Low: `Guid.NewGuid()` |
| A12 | `BsonMapper.Entity<T>().Id(x => x.Id, autoId: false)` fluent signature | Pattern 5 | Low: `[BsonId]` attribute |
| A13 | `Collation` string/ctor `Collation.Binary` is accepted in `ConnectionString.Collation` and persists at creation | DC-05 | Medium: verify by reopen test; fallback `en-US/IgnoreCase` |
| A14 | Self-contained WPF publish is roughly 150-200 MB | Pitfall 7 | Low |
| A15 | MSTest 4 removed `Assert.ThrowsException` | Pitfall 13 | Low: compiler tells |
| A16 | Test hosts can resolve `/Todo2026.App;component/...` resources without an `Application` instance | Validation | Medium: tests fall back to XML-only checks |
| A17 | SAC "On" blocks unsigned locally built binaries on this machine | Pitfall 1 | HIGH impact: probe in Wave 0 |

## Decision Candidates (spec write-back)

Per `CLAUDE.md`, each must be raised as a one-point decision request with a diff, confirmed by the USER, then recorded with a `version` bump. Reversibility: cheap = code only; costly = refactor/migration; one-way = persisted format or user-visible contract.

| ID | Topic | Recommendation | Alternative | Rationale | Reversibility | Spec target |
|----|-------|----------------|-------------|-----------|---------------|-------------|
| DC-01 | Solution layout | 3 projects: `Todo2026.Core` (net10.0), `Todo2026.App` (net10.0-windows WinExe), `Todo2026.Tests`; `.slnx`, `global.json`, Directory.Build/Packages props | Single app project + tests | Compiler-enforced "services not in Views"; Core tests need no WPF | costly | architectural-decisions §1.3 (new bullet) |
| DC-02 | Test stack | MSTest 4.5.2 metapackage, built-in Assert, `[STATestMethod]`; no FluentAssertions | xUnit v3 + Xunit.StaFact on MTP | One MIT package incl. STA support and Test.Sdk; FA 8 is commercial | cheap now | architectural-decisions (new §1.8 Testing) |
| DC-03 | Default Data Path | Folder `Data` next to the exe (`<exe>\Data`), stored relative as `Data` | `%LOCALAPPDATA%\Todo2026\Data` fallback when exe folder is read-only | Literal spec reading; subfolder keeps the exe folder clean; document no install under Program Files | costly | architectural-decisions §1.4; use-case *Change Data Path* Additional Info |
| DC-04 | settings.yaml schema | single key `dataPath`, camelCase, strict (unknown key = invalid), <=64 KB, atomic `CreateNew` write | lenient unknown keys | Strict = defined 2b semantics; atomic write protects from torn file | costly | architectural-decisions §1.4 |
| DC-05 | Store file and open options | `Todo2026.db` in Data Path; `ConnectionString` object; Direct; `Collation.Binary`; schema version in `UserVersion` (=1) | Shared mode; current-culture collation; `_meta` doc | Direct = exclusive safe lock; binary collation = portable folder; UserVersion needs no extra collection | one-way (collation fixed at creation) | architectural-decisions §1.4 |
| DC-06 | Collections and ordering | `items`, `tags` (Guid Id + unique `NameKey`), `backlog_order` single doc with ordered ITEM Guid list; Guid v7 ids; `DateOnly` as ISO string; TrimWhitespace/EmptyStringToNull off | `position` field per ITEM; int auto-ids | List doc makes every ordering use case one write; matches "Not an ITEM field" | one-way (data format) | architectural-decisions §1.4; entity-model §2.4 note |
| DC-07 | First-run vs unavailable | First run = settings.yaml absent *in this launch*. Folder missing: first run -> create (3a); valid settings -> 3b; invalid settings (default path) -> create. Folder exists without db -> empty store. | Treat invalid-settings+missing folder as 3b | Matches *Start APPLICATION* 2a/3a/3b without extra state; non-destructive | cheap | system-use-cases *Start APPLICATION* (clarify 3a/3b) |
| DC-08 | Container lifecycle | `CompositionRoot.Build(StartupResult)` rebuildable; `LiteDatabase` opened once by startup, registered as instance, disposed by App; Phase 6 "reload" = rebuild | Late-bound `DataStoreHost` wrapper | Honors "singleton in DI" and enables close/move/reopen | costly | architectural-decisions §1.4 |
| DC-09 | Error notification | Persistent, dismissible, non-modal in-app banner via `NotificationCenter` + inline status on SETTINGS PAGE in 3b | `MessageBox`; auto-dismiss toast | Errors name path+cause; one mechanism for Phases 2-6 | cheap | ui-ux-specs new §1.12 |
| DC-10 | Action Registry mechanism | Core declarative `ActionRegistry` + App `ActionBindingService` (KeyBinding to ICommand) + spec-table conformance test | XAML-only `InputBindings` | Single source, testable, Phase 6 audit reuses test | cheap | architectural-decisions (new bullet) |
| DC-11 | History design | `ChangeHistory` with undo/redo delegate steps, capacity 50, two instances (session, page) | Memento snapshots | Matches persisted-restore semantics and APP-08 failure rule | cheap | architectural-decisions (depth is "implementation choice >= 20") |
| DC-12 | Icon set | Heroicons v2.2.0 outline (MIT, stroke 1.5, path-only) as `StreamGeometry`, Path style with inherited foreground | Lucide (ISC), Phosphor | Matches "archive-box" naming in spec; trivial conversion; real MIT | cheap | ui-ux-specs §1.6 |
| DC-13 | Font assets | Inter 4.1 static Regular/SemiBold/Bold, `Resource`, OFL file shipped | Variable font | WPF lacks variable axes support (named instances only) | cheap | ui-ux-specs §1.5 |
| DC-14 | Token values in ranges | `Radius.Container=32`, `Radius.Card=16`, `Space.Half..6` = 4,8,16,24,32,40,48, `Duration.Fast=150ms`, `Duration.Normal=200ms`, `Color.Shadow=#3C4B82` | 28 / 12-20 | Multiples of 8, inside spec ranges | cheap | ui-ux-specs §1.3-1.4, §1.10 |
| DC-15 | Packaging | Self-contained via publish flags only (`-r win-x64 --self-contained`), folder output, no single-file/trim/R2R; framework-dependent for build/test | Single-file with `IncludeNativeLibrariesForSelfExtract` | Avoids %TEMP% extraction surface and NETSDK1150/1151 | cheap | architectural-decisions §1.2 |
| DC-16 | Settings location seam | `SettingsLocator` reads `%APPDATA%` env var, falls back to known folder; constructor override for tests | Known folder only | Allows hermetic exe smoke test | cheap | architectural-decisions §1.4 |
| DC-17 | Single instance | Not in Phase 1; locked data file reported as 3b cause "in use by another process" | Named-mutex guard | YAGNI; Direct mode protects integrity | cheap | system-use-cases *Start APPLICATION* Additional Info |
| DC-18 | Window chrome/DPI | Standard chrome, PerMonitorV2 manifest, min 960x640, layout rounding | Custom WindowChrome | Lowest risk | cheap | ui-ux-specs §1.1 note |
| DC-19 | BACKLOG page in Phase 1 | VM exposes real ordered list; View shows empty state, else a plain title list placeholder until Phase 2 cards | Empty-state only | Makes APP-01 "stored order, unchanged" testable now | cheap | none (plan-level) |
| DC-20 | "Not modified" meaning | Logical content unchanged (compare documents), not byte-identical file (LiteDB checkpoints on dispose) | Byte hash | Success criterion 1 wording | cheap | ROADMAP wording only |

## Spec Gaps / Conflicts

1. **Icon licenses and mixed sets (ui-ux-specs §1.6 vs §2.3/§2.5).** §1.6 states Lucide, Phosphor, Heroicons are "all MIT-licensed". Lucide's LICENSE is ISC (permissive but not MIT) `[VERIFIED: raw.githubusercontent.com/lucide-icons/lucide/main/LICENSE]`; Phosphor and Heroicons are MIT. §2.3 names "archive-box" (Heroicons name) while §2.5 names "archive-restore" (a Lucide name; Heroicons has `archive-box-arrow-down`, no restore). Impact: Phase 6 icon for Reopen; none for Phase 1. Proposal: record Heroicons as the single set and let §2.5 say "archive-box with a circular-arrow variant" or permit one Lucide (ISC) exception.
2. **Default Data Path folder name unspecified** (architectural-decisions §1.4, use-case *Change Data Path* Additional Information say only "a folder relative to the executable folder"). Proposal DC-03.
3. **First-run failure paths not covered by *Start APPLICATION*:** (a) creating `%APPDATA%\Todo2026\settings.yaml` fails; (b) first-run folder creation fails (e.g. under Program Files). 3b lists "no read/write permission" as an unavailable cause, so (b) maps to 3b, but the USER then cannot change the Data Path until Phase 6 (STATE.md blocker acknowledges). Proposal: (a) error notice + continue with default for the session; (b) as 3b with a hint naming `settings.yaml`.
4. **2b combined with a missing default folder** (see DC-07) and **2b + 3b together** (two notices; show both) are unspecified.
5. **"Data cannot be read" (*Start APPLICATION* 3b)** does not say whether a store created by a newer app version counts; recommended: yes (unavailable, cause stated), because opening could corrupt it.
6. **ROADMAP success criterion 1** says the store is "reused without being modified"; LiteDB rewrites header/log pages on open/close. Interpret as logical content (DC-20). No normative spec conflict.
7. **architectural-decisions §1.4 singleton `LiteDatabase` vs *Change Data Path* 7a** (the app "loads the ITEMs and the TAGs from the new Data Path"): requires closing and reopening; resolved by DC-08 (rebuild the container), not a contradiction. The Move step (5) must dispose and checkpoint the DB before copying (Phase 6 note).
8. **Confirmed correct:** .NET 10 is LTS, released 2025-11-11, supported until 2028-11-10, ships C# 14 `[CITED: devblogs.microsoft.com/dotnet/announcing-dotnet-10]`; Inter is OFL; LiteDB 5.x and YamlDotNet exist as spec'd. No spec'd fact was found wrong.
9. (Carried from STATE.md, not Phase 1) §1.11 top bar omits Redo while §2.1/ITEM-22 include it.

## Open Questions

1. **Smart App Control (enforcement) vs unsigned local builds.**
   - Known: SAC is On (verified); official docs say enforcement blocks apps with invalid/no signature; a Q&A answer says unsigned WPF dev builds are blocked.
   - Unclear: whether `dotnet build/test/run` output actually gets blocked on this machine and whether reputation/"locally created" exceptions apply.
   - Recommendation: Wave 0 probe (hello-world console + MSTest + WPF window launch). If blocked, human decision (turn SAC off, one-way; or sign). Do not automate this.
2. **UAC consent for `winget install Microsoft.DotNet.SDK.10`.** User is in the Administrators group but not elevated; the installer is system-wide and triggers a UAC consent prompt, so a fully unattended YOLO install is not possible. Recommendation: `checkpoint:human-action` for the install click; alternative that needs no elevation: `dotnet-install.ps1 -Channel 10.0 -InstallDir %LOCALAPPDATA%\Microsoft\dotnet` plus user PATH/`DOTNET_ROOT` (not attempted here: running the installer script was denied by the permission classifier, and I did not work around it).
3. **Exact Phase 1 depth of the Item shape.** Recommendation: full entity-model fields as POCOs but no UI; confirm during planning that Contents/Links nested shapes may still change in Phases 4-5 (additive changes need no migration if `UserVersion` stays 1 and fields are optional).
4. **Test-time resource loading without an `Application`.** Spike decides STA-based loading vs XML-only checks (XML-only is the default recommendation).
5. **Install location guidance.** Whether the USER wants a `%LOCALAPPDATA%` fallback (DC-03 alternative) rather than documentation.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK 10 | build, test, publish | No (`dotnet` not on PATH; `C:\Program Files\dotnet` absent) | winget offers 10.0.403 | See install procedure |
| winget | SDK install | Yes | v1.29.380 | `dotnet-install.ps1` (user-level) |
| Admin rights | system-wide SDK install | Member of Administrators, process not elevated -> UAC consent needed | — | user-level script |
| Smart App Control | running unsigned builds | **On (enforcement)** | `SmartAppControlState` On | Human decision (Open Question 1) |
| Network (NuGet, GitHub) | restore, runtime packs, font/icon fetch | Yes (NuGet API and GitHub reachable this session) | — | — |
| git | commits | Yes | repo clean on `main` | — |
| Node.js | GSD tooling only | Yes | v24.22.1 | — |
| PowerShell 5.1 | smoke script, UIA | Yes | — | — |
| Interactive desktop | smoke/UAT | Yes (assumed) | — | manual checklist |
| Inter 4.1 / Heroicons 2.2.0 assets | UI-03/UI-04 | Fetchable (zip downloaded for verification, SHA-256 above) | — | — |

**Missing with no fallback:** none, but SDK install and SAC outcome both need a human.

**SDK install procedure (decision-ready):**
```powershell
winget install --id Microsoft.DotNet.SDK.10 --exact --source winget --silent --accept-package-agreements --accept-source-agreements
```
`Microsoft.DotNet.SDK.10` is the package id `[CITED: learn.microsoft.com/dotnet/core/install/windows]`; `winget show` this session: version 10.0.403, publisher Microsoft, burn installer `dotnet-sdk-10.0.403-win-x64.exe`, SHA256 `c71a1710bf3b931318e24a58c8414c1b4cc5d4fcac4510c07965c64083846332`. Installs are system-wide and "install with administrative privileges" per docs; expect a UAC prompt. **Already-open shells do NOT see the new PATH** (environment is inherited at process start; verified that this session's Git Bash PATH has no dotnet). In Git Bash use `export PATH="/c/Program Files/dotnet:$PATH"` at the start of every command or call `"/c/Program Files/dotnet/dotnet.exe"`; in PowerShell `$env:PATH = "$env:ProgramFiles\dotnet;$env:PATH"`. Verify: `dotnet --list-sdks` (expect `10.0.4xx [C:\Program Files\dotnet\sdk]`), `dotnet --list-runtimes` (expect `Microsoft.WindowsDesktop.App 10.0.x`), then the SAC probe.

**Command set (after install):**
```
dotnet build Todo2026.slnx -c Debug --nologo
dotnet test  tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo
dotnet publish src/Todo2026.App/Todo2026.App.csproj -c Release -r win-x64 --self-contained true -o artifacts/publish/win-x64
```
`-r win-x64 --self-contained true` is the documented publish form `[CITED: single-file overview "dotnet publish -r win-x64"]`. Publish output contains `Todo2026.exe`, `coreclr.dll`, `hostfxr.dll`, `PresentationFramework.dll`, `wpfgfx_cor3.dll`, `PresentationNative_cor3.dll`, `Todo2026.Core.dll`, `LiteDB.dll`, `YamlDotNet.dll`, `LICENSE-Inter.txt` (list asserted by script). `[ASSUMED]` exact native WPF file names.

## Validation Architecture

Nyquist validation is enabled (`workflow.nyquist_validation: true`).

### Test Framework
| Property | Value |
|----------|-------|
| Framework | MSTest 4.5.2 (VSTest runner via bundled `Microsoft.NET.Test.Sdk`; do NOT add the MTP `global.json` runner block) |
| Config file | none needed; `tests/Todo2026.Tests/Todo2026.Tests.csproj` (Wave 0) |
| Quick run command | `dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "TestCategory=Unit"` |
| Full suite command | `dotnet build Todo2026.slnx -c Debug --nologo; dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo` |
| Phase gate | full suite + `dotnet publish ...` + `scripts/smoke-phase1.ps1` + manual UAT checklist |

Categories: `Unit` (pure, no WPF, <30 s total), `Wpf` (uses `[STATestMethod]`), `Smoke` (PowerShell script, not MSTest). Test classes use temp folders only; nothing writes to the real `%APPDATA%` or `AppContext.BaseDirectory\Data`.

### Phase Requirements -> Test Map
| Req ID | Behavior | Test Type | Automated Command / Check | File Exists? |
|--------|----------|-----------|---------------------------|--------------|
| APP-01 | Reopen store: ordered ids identical; start never rewrites ordering | unit/integration (temp LiteDB) | `--filter "FullyQualifiedName~StartupCoordinatorTests|StoreRoundTripTests"` | Wave 0 |
| APP-02 | First run creates settings.yaml (`dataPath: Data`), folder, store, `UserVersion=1`; second run untouched | unit + smoke | `--filter FullyQualifiedName~FirstRun` + `smoke-phase1.ps1` | Wave 0 |
| APP-03 | Invalid cases (garbage, empty, unknown key, missing/blank/invalid path, >64 KB, unreadable) -> notice, default path, file bytes unchanged | unit | `--filter FullyQualifiedName~SettingsFileTests` | Wave 0 |
| APP-04 | Unavailable matrix (missing folder with settings, path is a file, corrupt db, locked db, newer UserVersion): status Unavailable with path+cause, directory snapshot before == after | unit/integration | `--filter FullyQualifiedName~DataStoreUnavailableTests` | Wave 0 |
| DASH-01 | Entries Backlog/Archive/Settings with icon keys; active flag | unit (VM) + XAML scan + manual look | `--filter FullyQualifiedName~DashboardViewModelTests` | Wave 0 |
| DASH-02 | Registry has Ctrl+1/2/3; commands navigate; `KeyBinding` generation parses gestures | unit + `Wpf` | `--filter "FullyQualifiedName~ActionRegistry|TestCategory=Wpf"` | Wave 0 |
| DASH-04 | Unavailable: Backlog/Archive `IsEnabled=false`, Settings active, shortcuts not executable; nav style has muted `IsEnabled` trigger | unit (VM) + XAML scan + smoke UIA (optional) | `--filter FullyQualifiedName~DashboardViewModelTests` | Wave 0 |
| BKLG-02 | `BacklogPageViewModel.IsEmpty` true for empty store; lists in stored order when seeded | unit | `--filter FullyQualifiedName~BacklogPageViewModelTests` | Wave 0 |
| STORE-01 | Round trip Item (all fields incl. `DateOnly?`, nested Reminder/Links, ordered Tags, `""`/whitespace preserved), Tag (color), BacklogOrder; single `LiteDatabase` resolved from DI is same instance; no `new LiteDatabase(` outside the opener (source scan) | integration + scan | `--filter FullyQualifiedName~StoreRoundTripTests|Architecture` | Wave 0 |
| STORE-02 | Insert ITEM + update ordering in `InTransaction`, second step fails (duplicate unique `NameKey` or thrown exception) -> both collections unchanged; reopen confirms | integration | `--filter FullyQualifiedName~TransactionTests` | Wave 0 |
| STORE-03 | Resolver: relative vs absolute, inside-exe -> relative stored form; copy the Data folder elsewhere, open there, same data | unit/integration | `--filter FullyQualifiedName~DataPathResolverTests` | Wave 0 |
| UI-01 | No hardcoded literals in views; all StaticResource keys resolve; token files equal spec values | unit (file scan) | `--filter FullyQualifiedName~DesignTokenTests` | Wave 0 |
| UI-02 | Spacing multiples of 8 (or 4), radii in range, shadow params, durations 150-200 ms, no `#000000`; visual softness | unit + manual UAT | `--filter FullyQualifiedName~DesignTokenTests` | Wave 0 |
| UI-03 | Three TTFs in `g.resources`; type scale 20/16/14/12; `GlyphTypeface.FamilyNames` contains "Inter" and SemiBold resolves | unit + `Wpf` + manual | `--filter FullyQualifiedName~FontTests` | Wave 0 |
| UI-04 | Icon geometries parse, outline-only (no Fill), icon style inherits foreground | unit + `Wpf` + manual | `--filter FullyQualifiedName~IconTests` | Wave 0 |
| INTEG-03 | csproj has `net10.0-windows`, `WinExe`, `UseWPF`; `LangVersion` 14.0; publish output contains runtime + `Todo2026.exe`; exe starts | unit (csproj XML) + script | `--filter FullyQualifiedName~ProjectSettingsTests`; `scripts/smoke-phase1.ps1` | Wave 0 |
| (infra) History | Depth >= 20 bounded, oldest dropped, new push clears redo, failing undo leaves state, clear | unit | `--filter FullyQualifiedName~ChangeHistoryTests` | Wave 0 |
| (infra) DI | `CompositionRoot.Build` resolves `DashboardViewModel` for Ready and Unavailable results with `ValidateOnBuild` | unit | `--filter FullyQualifiedName~CompositionRootTests` | Wave 0 |
| (infra) Spec conformance | Registered actions subset of `ui-ux-specs.md` §2 with identical shortcuts | unit | `--filter FullyQualifiedName~ActionRegistryConformanceTests` | Wave 0 |

### Sampling Rate
- **Per task commit:** `dotnet build -c Debug` plus the Quick run command (target < 30 s).
- **Per wave merge:** Full suite (includes `Wpf` category).
- **Phase gate:** Full suite green, `dotnet publish`, smoke script green, manual UAT (below) before `/gsd-verify-work`.

### Manual / human-verify checklist (end-of-phase, `human_verify_mode: end-of-phase`)
Launch published exe: DASHBOARD looks soft-modern; Inter glyphs visible (not Segoe UI); active nav accent; disabled nav muted when pointing settings at a missing folder; empty-state message; error banner readable and dismissible; per-monitor DPI sharpness when dragging between monitors; Ctrl+1/2/3; Data Path shown on SETTINGS PAGE.

### Wave 0 Gaps
- [ ] Install .NET 10 SDK (`checkpoint:human-action`, UAC) and run the Smart App Control probe (`checkpoint:human-action` if blocked).
- [ ] `Todo2026.slnx`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `.gitignore` additions.
- [ ] `tests/Todo2026.Tests` project (MSTest, `net10.0-windows`, `UseWPF`) and `RepoRoot.Find()` helper, temp-folder base class.
- [ ] Spike tests that pin assumptions A5, A6, A8, A9, A10, A13, A16 (small `Spike*` tests; convert to permanent tests or delete).
- [ ] Assets: three Inter TTFs + license + README with SHA-256; Heroicons SVG path data for 7 icons + README.
- [ ] `scripts/verify.ps1`, `scripts/publish.ps1`, `scripts/smoke-phase1.ps1`.

**Suggested plan decomposition (for the planner):** (01) Wave 0 tooling + scaffold + empty window + publish pipeline; (02) Core settings/startup + tests (APP-02/03/04 logic, STORE-03); (03) Core storage + tests (STORE-01/02, APP-01); (04) design system: tokens, fonts, icons, styles + tests (UI-01..04); (05) Dashboard shell: composition root, Action Registry, navigation, pages, banner, wiring (DASH-01/02/04, BKLG-02, APP-0x UI); (06) history infrastructure + smoke script + UAT (INTEG-03). Plans 02, 03, 04 are independent after 01; 05 depends on 02-04.

## Security Domain

`security_enforcement` is enabled (ASVS level 1, block on high). Local single-user app: no authentication, sessions, network or crypto.

### Applicable ASVS Categories

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | No | Out of scope (spec §1.6; leave no stub in Phase 1) |
| V3 Session Management | No | — |
| V4 Access Control | No (OS file permissions) | Data at rest relies on Windows ACLs (spec §1.6) |
| V5 Input Validation | Yes | Strict YamlDotNet DTO, size cap, `DataPathValidator`, `ConnectionString` object (no string building) |
| V6 Cryptography | No | None used; do not enable LiteDB password/encryption |
| V7 Error handling / logging | Yes (light) | Errors name path and cause (user's own data); no log file in Phase 1; never log file contents |
| V10 Malicious code / V14 Config (dependencies) | Yes | Central pinned versions, `NuGetAudit` with `TreatWarningsAsErrors`, five reviewed packages, assets with recorded hashes/licenses |
| V12 Files and Resources | Yes | Path normalization, no file creation outside Data Path/`%APPDATA%\Todo2026`, `CreateNew` for first-run writes |

### Known Threat Patterns for this stack

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Crafted/edited `settings.yaml` (type confusion, YAML bombs, giant file) | Tampering / DoS | Non-polymorphic concrete DTO, 64 KB cap, YamlDotNet >= 17.1 limits, invalid -> 2b without overwrite |
| Data Path with `;`/`=` injecting LiteDB options (`upgrade`, `password`) | Tampering | Build `ConnectionString` via properties, absolute path only |
| Path abuse: `..`, device paths (`\\.\`, `\\?\`), reserved names (CON, NUL), UNC | Tampering | `Path.GetFullPath`, reject device prefixes/reserved names, UNC allowed but documented as unsupported for locking |
| Opening creates/modifies files when "unavailable" | Tampering | Existence checks before open; probe-by-open only on the real store path |
| Corrupt or hostile `.db` file | DoS / Tampering | Catch `LiteException`/IO, Unavailable state, never auto-repair or rebuild on open; avoid `_type`-bearing polymorphic mappings (LiteDB guards with `ILLEGAL_DESERIALIZATION_TYPE` 218) |
| DLL planting for a self-contained app | Elevation | Ship in a user- or admin-owned folder; no `LoadLibrary` of relative names; no single-file self-extract in Phase 1 (avoids `%TEMP%\.net`); sign binaries in a later phase |
| Vulnerable dependency | Tampering | `NuGetAudit` (NU1901-NU1904 as errors), exact versions, review on update |
| Logging of paths | Information disclosure | Low (user's own machine); keep paths out of any future shared telemetry (none exists) |

No `high` unmitigated threats identified; DLL planting and SAC/unsigned-binary trust are noted as residual and out of ASVS L1 scope.

## Sources

### Primary (HIGH confidence)
- Local files read this session: `.specs/architectural-decisions.md`, `ui-ux-specs.md`, `entity-model.md`, `system-use-cases.md` (Start APPLICATION, Undo, Redo, Show BACKLOG/SETTINGS PAGE, Change Data Path), `.planning/ROADMAP.md`, `REQUIREMENTS.md`, `STATE.md`, `PROJECT.md`, `config.json`, `CLAUDE.md`.
- NuGet v3 API (flatcontainer, registration, search) and nuspec files: versions, publish dates, licenses, dependencies, owners (2026-11-09).
- LiteDB v5.0.21 source at `github.com/litedb-org/LiteDB` tag `v5.0.21`: `BsonMapper.cs`, `LiteDatabase.cs`, `Engine/Transaction.cs`, `StreamFactory/FileStreamFactory.cs`, `Structures/ConnectionString.cs`, `Utils/LiteException.cs`, `Utils/Constants.cs`, `Utils/Collation.cs`, README.
- `learn.microsoft.com/dotnet/core/install/windows` (winget id, system-wide install, admin), `.../deploying/single-file/overview`, `.../deploying/trimming/incompatibilities`, `.../core/whats-new/dotnet-10/sdk`, `.../tools/dotnet-test-mtp`, `.../desktop/wpf/advanced/packaging-fonts-with-applications`, `.../desktop/wpf/whats-new/net100`, `.../core/testing/unit-testing-mstest-writing-tests` (attributes), `.../windows/apps/develop/smart-app-control/test-your-app-with-smart-app-control`.
- `devblogs.microsoft.com/dotnet/announcing-dotnet-10/` (LTS, support until 2028-11-10, C# 14).
- Local verification: `winget show Microsoft.DotNet.SDK.10`, `Get-MpComputerStatus` (SAC On), registry value, `which dotnet`, Inter-4.1.zip listing + name-table read + SHA-256, Heroicons v2.2.0 SVGs and MIT license, `SegUIVar.ttf` name table.

### Secondary (MEDIUM confidence)
- `github.com/CommunityToolkit/dotnet/releases` (partial-property support v8.4.0), `github.com/aaubry/YamlDotNet/releases` (v17.1.0 security improvements, v18.1.0 recursion limit), `xunit.net` v3 getting-started, `github.com/AArnott/Xunit.StaFact` README, `github.com/microsoft/WPF-Samples/PerMonitorDPI`, `learn.microsoft.com/answers` SAC/WPF dev-build answer, LiteDB issue reports about thread-bound transactions (via web search summary).

### Tertiary (LOW confidence)
- Web-search summaries on WPF variable-font behavior and dotnet/wpf#7609 DPI manifest issue (not opened directly).

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH (all versions and licenses from NuGet API, spec-named packages)
- Environment (SDK, winget, SAC): HIGH for facts, MEDIUM for SAC consequences until probed
- Architecture/storage: HIGH for LiteDB behaviors (source read), MEDIUM for mapper edge cases (not executed; no SDK)
- WPF styling/fonts/icons/DPI: MEDIUM (documented patterns; several `[ASSUMED]` behaviors with named fallbacks)
- Pitfalls: MEDIUM-HIGH
- Nothing was compiled or run in .NET: the SDK is absent and my attempt to install a user-level SDK was denied by the permission classifier, so every behavior claim marked `[ASSUMED]` is a Wave 0 spike.

**Research date:** 2026-11-09
**Valid until:** 2026-12-07 (fast-moving: NuGet patch versions, xUnit v3 releases, .NET 11 RC); re-verify versions before pinning if planning slips past that.
