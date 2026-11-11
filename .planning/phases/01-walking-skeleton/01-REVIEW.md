---
phase: 01-walking-skeleton
reviewed: 2026-11-10T00:00:00Z
depth: standard
files_reviewed: 94
files_reviewed_list:
  - .editorconfig
  - .gitignore
  - Directory.Build.props
  - Directory.Packages.props
  - Todo2026.slnx
  - global.json
  - scripts/publish.ps1
  - scripts/smoke-phase1.ps1
  - scripts/verify.ps1
  - src/Todo2026.App/App.xaml
  - src/Todo2026.App/App.xaml.cs
  - src/Todo2026.App/AssemblyInfo.cs
  - src/Todo2026.App/CompositionRoot.cs
  - src/Todo2026.App/Resources/Styles/Banner.xaml
  - src/Todo2026.App/Resources/Styles/Buttons.xaml
  - src/Todo2026.App/Resources/Styles/Converters.xaml
  - src/Todo2026.App/Resources/Styles/Icon.xaml
  - src/Todo2026.App/Resources/Styles/Navigation.xaml
  - src/Todo2026.App/Resources/Styles/Page.xaml
  - src/Todo2026.App/Resources/Styles/Text.xaml
  - src/Todo2026.App/Resources/Styles/Window.xaml
  - src/Todo2026.App/Resources/Theme.xaml
  - src/Todo2026.App/Resources/Tokens/Icons.xaml
  - src/Todo2026.App/Resources/Tokens/Tokens.xaml
  - src/Todo2026.App/Services/ActionKeyBindings.cs
  - src/Todo2026.App/Services/NotificationCenter.cs
  - src/Todo2026.App/Todo2026.App.csproj
  - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
  - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
  - src/Todo2026.App/ViewModels/DashboardViewModel.cs
  - src/Todo2026.App/ViewModels/NavigationEntry.cs
  - src/Todo2026.App/ViewModels/SettingsPageViewModel.cs
  - src/Todo2026.App/Views/ArchivePageView.xaml
  - src/Todo2026.App/Views/ArchivePageView.xaml.cs
  - src/Todo2026.App/Views/BacklogPageView.xaml
  - src/Todo2026.App/Views/BacklogPageView.xaml.cs
  - src/Todo2026.App/Views/DashboardView.xaml
  - src/Todo2026.App/Views/DashboardView.xaml.cs
  - src/Todo2026.App/Views/IconKeyConverter.cs
  - src/Todo2026.App/Views/MainWindow.xaml
  - src/Todo2026.App/Views/MainWindow.xaml.cs
  - src/Todo2026.App/Views/SettingsPageView.xaml
  - src/Todo2026.App/Views/SettingsPageView.xaml.cs
  - src/Todo2026.App/app.manifest
  - src/Todo2026.Core/Actions/ActionDefinition.cs
  - src/Todo2026.Core/Actions/ActionRegistry.cs
  - src/Todo2026.Core/Domain/Item.cs
  - src/Todo2026.Core/Domain/Link.cs
  - src/Todo2026.Core/Domain/Reminder.cs
  - src/Todo2026.Core/Domain/Tag.cs
  - src/Todo2026.Core/History/ChangeHistory.cs
  - src/Todo2026.Core/History/HistoryStep.cs
  - src/Todo2026.Core/Settings/DataPathResolver.cs
  - src/Todo2026.Core/Settings/DataPathValidator.cs
  - src/Todo2026.Core/Settings/SettingsFile.cs
  - src/Todo2026.Core/Settings/SettingsLocator.cs
  - src/Todo2026.Core/Startup/StartupCoordinator.cs
  - src/Todo2026.Core/Startup/StartupResult.cs
  - src/Todo2026.Core/Storage/BacklogRepository.cs
  - src/Todo2026.Core/Storage/DataStore.cs
  - src/Todo2026.Core/Storage/ItemRepository.cs
  - src/Todo2026.Core/Storage/StoreFailure.cs
  - src/Todo2026.Core/Storage/StoreFile.cs
  - src/Todo2026.Core/Storage/StoreMapper.cs
  - src/Todo2026.Core/Storage/TagRepository.cs
  - src/Todo2026.Core/Todo2026.Core.csproj
  - tests/Todo2026.Tests/ActionKeyBindingsTests.cs
  - tests/Todo2026.Tests/ActionRegistryConformanceTests.cs
  - tests/Todo2026.Tests/ArchitectureTests.cs
  - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
  - tests/Todo2026.Tests/ChangeHistoryTests.cs
  - tests/Todo2026.Tests/CompositionRootTests.cs
  - tests/Todo2026.Tests/DashboardViewModelTests.cs
  - tests/Todo2026.Tests/DataPathResolverTests.cs
  - tests/Todo2026.Tests/DataStoreUnavailableTests.cs
  - tests/Todo2026.Tests/DesignTokenTests.cs
  - tests/Todo2026.Tests/FontTests.cs
  - tests/Todo2026.Tests/IconTests.cs
  - tests/Todo2026.Tests/MSTestSettings.cs
  - tests/Todo2026.Tests/NotificationCenterTests.cs
  - tests/Todo2026.Tests/ProjectSettingsTests.cs
  - tests/Todo2026.Tests/SafetyScanTests.cs
  - tests/Todo2026.Tests/SettingsFileTests.cs
  - tests/Todo2026.Tests/StartupCoordinatorTests.cs
  - tests/Todo2026.Tests/StoreFileTests.cs
  - tests/Todo2026.Tests/StoreRoundTripTests.cs
  - tests/Todo2026.Tests/Support/DirectorySnapshot.cs
  - tests/Todo2026.Tests/Support/RepoRoot.cs
  - tests/Todo2026.Tests/Support/StoreHelpers.cs
  - tests/Todo2026.Tests/Support/TempFolder.cs
  - tests/Todo2026.Tests/Support/WpfResources.cs
  - tests/Todo2026.Tests/Support/XamlScan.cs
  - tests/Todo2026.Tests/Todo2026.Tests.csproj
  - tests/Todo2026.Tests/TransactionTests.cs
findings:
  critical: 1
  warning: 7
  info: 8
  total: 16
  necessity: 2
status: issues_found
---

# Phase 01: Code Review Report

**Reviewed:** 2026-11-10
**Depth:** standard
**Files Reviewed:** 94
**Status:** issues_found

## Summary

All 94 listed files were read in full. Necessity was assessed using `necessity-review.md`. No structural (fallow) findings or external reviewer evidence were provided. Nothing was built or run; every claim below comes from reading the source.

The storage and startup core is careful. Settings handling, the Data Path unavailable matrix, and the "no write on failure" guarantees are well covered by tests. The defects cluster in four places:

1. **Startup failure handling in the App layer.** An exception during `OnStartup` is swallowed and leaves an invisible process that holds the database lock.
2. **Error classification.** Unknown or transient IO failures are reported to the user as "damaged".
3. **Navigation state.** The state machine is not exception-safe.
4. **Validators and styling.** One path-validator gap and one visible styling defect, in the uncommitted `Navigation.xaml` change.

The test suite is mostly sound. A few scans give weaker assurance than their names claim (see IN-04 and IN-07).

## Critical Issues

### CR-01: An exception during `OnStartup` is swallowed and leaves a headless process that holds the database lock

**File:** `src/Todo2026.App/App.xaml.cs:17-34` and `:45-53`. The trigger path runs through `src/Todo2026.App/ViewModels/DashboardViewModel.cs:94`, `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs:10` and `src/Todo2026.Core/Storage/BacklogRepository.cs:35-38`.

**Issue:** `OnStartup` attaches `OnDispatcherUnhandledException` on line 20. It then runs the coordinator, builds the DI container, resolves `MainWindow` and shows it.

WPF calls `OnStartup` from a dispatcher callback, so an exception thrown after line 20 reaches the handler. The handler sets `e.Handled = true` unconditionally.

At that point no window exists. `App.xaml` has no `StartupUri`, and `ShutdownMode` is the default `OnLastWindowClose`. A window that never opens never closes, so the process keeps running with no UI.

The same handler then calls `_services?.GetService<NotificationCenter>()` and posts a notice into a collection that no window displays. `OnExit` never runs, so `_startup.Database` is never disposed. LiteDB keeps the `.db` file locked, and the next launch reports "The data file is in use by another program."

There is a realistic trigger. `CompositionRoot` builds the `DashboardViewModel` inside the `MainWindow` singleton factory. Its constructor calls `ActivateCore(initial)`, which for a ready store creates `BacklogPageViewModel`. That constructor eagerly runs `backlog.GetOrderedBacklog()`.

A data file with a valid header (`UserVersion == 1`) but a bad record fails here. For example, a malformed `CreatedDate` makes `DateOnly.ParseExact` throw `FormatException`, and page-level corruption can throw `LiteException`.

`StoreFile.OpenOrCreate` only probes `UserVersion` and `GetCollectionNames`, so it passes. The user never sees the "Data Path unavailable" flow that the phase documents. They get an invisible process.

**Fix:**
```csharp
protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);
    try
    {
        _startup = new StartupCoordinator(SettingsLocator.FromEnvironment(), AppContext.BaseDirectory).Run();
        _services = CompositionRoot.Build(_startup);
        var window = _services.GetRequiredService<MainWindow>();
        window.Show();
        // notices ...
    }
    catch (Exception ex)
    {
        _startup?.Database?.Dispose();
        MessageBox.Show("Todo2026 could not start. " + ex.Message, "Todo2026");
        Shutdown(1);
        return;
    }
    DispatcherUnhandledException += OnDispatcherUnhandledException; // attach only once the window is up
}
```
- Attach the dispatcher handler only after the main window is shown.
- Also make a read failure in the first page degrade to the unavailable flow, either in `StartupCoordinator` or in `ActivateCore` (see WR-01). The Backlog read should not run uncaught inside DI construction.

## Warnings

### WR-01: `DashboardViewModel.ActivateCore` flips `IsActive` before creating the page, so a failing page factory desynchronises menu and page

**File:** `src/Todo2026.App/ViewModels/DashboardViewModel.cs:79-95`

**Issue:** Lines 84-87 mark the new entry active and the others inactive. Line 94 then runs `entry.CreatePage?.Invoke()`.

If the factory throws, the menu highlights the new entry while `ActivePage` still shows the old page. The class comment says "exactly one entry is active at any time". Here the active entry and the displayed page disagree.

`BacklogPageViewModel`'s constructor reads the database, so a failure here is possible (see CR-01). After the exception the user sees an error notice, with Backlog highlighted over the previous page. The command cannot recover it, because `Activate` returns early when `entry.IsActive` is true.

**Fix:** Create the page first, then commit the state:
```csharp
private void ActivateCore(NavigationEntry entry)
{
    var page = entry.CreatePage?.Invoke();   // may throw: nothing has changed yet
    _synchronizing = true;
    try { foreach (var other in Entries) other.IsActive = ReferenceEquals(other, entry); }
    finally { _synchronizing = false; }
    ActivePage = page;
}
```
If the throw happens on the view-driven path (the RadioButton already set `IsActive = true`), also reset that entry's `IsActive` in a `catch` before rethrowing.

### WR-02: The global exception handler shows the raw `Exception.Message`, records nothing in Release, and can flood the UI

**File:** `src/Todo2026.App/App.xaml.cs:45-53`

**Issue:** Four problems in one handler.
1. The notice detail is `e.Exception.Message`. It will contain LiteDB, IO or framework wording. Every other user-facing text in this phase is plain, and the tests assert "no `Exception`, no stack trace" (`StartupCoordinatorTests.cs:249-289`, `DataStoreUnavailableTests.cs:227-228`). The handler bypasses that rule.
2. The only record of the error is `Debug.WriteLine`. It compiles away in Release (`[Conditional("DEBUG")]`), so the shipped build keeps no diagnostic.
3. `NotificationCenter` has no de-duplication or cap, and errors never auto-dismiss. A recurring dispatcher-thread exception (for example a binding or render fault on every frame) adds a banner per occurrence and fills the window.
4. The fallback text "Your data is unchanged" is a promise the handler cannot check.

**Fix:**
- Show a fixed plain sentence such as "Todo2026 could not complete the last action."
- Write the exception to a log file or `EventLog`, or at least `Trace`.
- Suppress a notice identical to one already shown.
- Drop the unverifiable "data is unchanged" claim, or replace it with "Your changes were saved or rolled back as a whole."

### WR-03: An interrupted first-time store creation is declared permanently "damaged", contradicting its own comment

**File:** `src/Todo2026.Core/Storage/StoreFile.cs:44-48` and `:94-99`

**Issue:** The comment on line 94 says "UserVersion 0: either a fresh file or an interrupted creation." But `InitializeNew` performs two separate LiteDB commits: `EnsureIndex` creates the `tags` collection, then `UserVersion = 1` sets the header.

If the process is killed, the machine loses power, or the second call throws between them, the file has `UserVersion == 0` and a `tags` collection. The next start takes the `GetCollectionNames().Any()` branch and returns `Damaged` forever, and nothing repairs it.

The brand-new store is the one place where a half-finished state is expected, so it should be recoverable. Today the user must find and delete `Todo2026.db` by hand.

**Fix:** Treat "version 0 and only the `tags` collection" as an interrupted creation. `EnsureIndex` is idempotent, so `InitializeNew` can simply run again.
```csharp
var names = database.GetCollectionNames().Where(n => n != StoreCollections.Tags);
if (names.Any()) { database.Dispose(); return StoreOpenResult.Unavailable(StoreFailure.Damaged); }
InitializeNew(database);
```
Alternatively, run both steps inside one `BeginTrans`/`Commit` if LiteDB allows the pragma there.

### WR-04: Transient and unknown IO failures while opening are reported as "damaged"

**File:** `src/Todo2026.Core/Storage/StoreFailure.cs:23` (`DescribeOpen`) and `:48-69` (`FindKnownCause`)

**Issue:** `DescribeOpen` returns `FindKnownCause(exception) ?? Damaged`. `FindKnownCause` recognises only directory/drive not found, access denied, and sharing/lock violations. Any other `IOException` therefore becomes "The data file is damaged or is not a Todo2026 data file."

Examples of what gets that label:
- a dropped network share (`ERROR_NETNAME_DELETED`, `ERROR_NETWORK_UNREACHABLE`)
- a device that is not ready, or an I/O error
- a full disk
- `FileNotFoundException`
- a path-too-long error

These are exactly the failures a user with the data on a USB stick or NAS will hit. The message points them at the data instead of the environment, and may push them to delete a healthy file.

The deviation note says non-IO LiteDB exceptions (`ArgumentOutOfRangeException` and similar) must count as damaged. That reasoning does not extend to `IOException`. `Describe` already has the right fallback ("The system reported: ...").

**Fix:**
```csharp
public static string DescribeOpen(Exception e)
{
    var known = FindKnownCause(e);
    if (known is not null) return known;
    return e is IOException ? SystemReportedPrefix + e.Message : Damaged;
}
```
Also check the whole inner-exception chain for `IOException` that is not a sharing violation.

### WR-05: `DataPathValidator` blocks `\\.\` and `\\?\` device paths only in backslash form

**File:** `src/Todo2026.Core/Settings/DataPathValidator.cs:26`

**Issue:** The check uses `StartsWith(@"\\.\")` and `StartsWith(@"\\?\")`. The reserved-name loop on line 38 splits on both `\` and `/`, so the validator knows `/` is a separator.

`//./C:/x` and `//?/C:/x` are fully qualified per `Path.IsPathFullyQualified`. `Path.GetFullPath` normalises them to `\\.\C:\x` and `\\?\C:\x`. Mixed forms such as `\/.\` get the same treatment.

The device-path ban can therefore be bypassed with forward slashes. This gives the resolver and `Directory.Exists` a device namespace path, which is what the T-1-xx hardening was meant to keep out.

The reserved-name list also misses `CONIN$` and `CONOUT$`.

**Fix:** Normalise before the prefix test:
```csharp
var normalized = stored.Replace('/', '\\');
if (normalized.StartsWith(@"\\.\", StringComparison.Ordinal) || normalized.StartsWith(@"\\?\", StringComparison.Ordinal)) { ... }
```
Add the missing reserved names, and add test rows for `//./` and `//?/`.

### WR-06: The active DASHBOARD menu pill hugs the content instead of surrounding it (uncommitted `Navigation.xaml` change)

**File:** `src/Todo2026.App/Resources/Styles/Navigation.xaml:18-34` (the working-tree change recolours `Pill` and the checked foreground)

**Issue:** `Padding="{StaticResource Inset.Control}"` (16,8) is on the outer `Root` border. `Pill` sits in the `Grid` inside it, so it is inset by that padding. The pill is exactly as large as the icon plus the label.

With the working-tree change, the label is white on an indigo capsule. The text and the 24 px icon touch the pill's edge, with the 16 px corner radius clipping into the icon's box. The tinted `Root` shows around the pill.

Before the change the white pill was nearly invisible against the near-white tint, which hid the problem. Recolouring it to accent makes the layout defect obvious. The summary lists this as a pending human check ("the indigo active entry"), but it will visibly fail that check.

**Fix:** Move the padding from `Root` to the content:
```xml
<Border x:Name="Root" ... MinHeight="..."> <!-- no Padding -->
  <Grid>
    <Border x:Name="Pill" ... />
    <ContentPresenter Margin="{StaticResource Inset.Control}" VerticalAlignment="Center" />
  </Grid>
</Border>
```
The pill then fills the item and the content has its inner margin.

### WR-07: Impossible-state guard: the `LiteException` branch in `StoreFailure.Describe`

**File:** `src/Todo2026.Core/Storage/StoreFailure.cs:34-37`
**Category:** necessity
**Issue:** `Describe` is called from exactly one place, `StoreFile.cs:71`. That call is inside `catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)` around `Directory.CreateDirectory`. A `LiteException` can never reach it: it is neither an IO type nor an argument type, and `CreateDirectory` cannot throw it. No test calls `Describe` directly (grep of `tests/`). The branch returns `Damaged` for a state that cannot occur.
**Fix:** Remove the `if (exception is LiteException) return Damaged;` branch and the `using LiteDB;` it needs. The remaining code stays correct.

## Info

### IN-01: `FindKnownCause` comment says inner exceptions are searched first, but the loop searches outer first

**File:** `src/Todo2026.Core/Storage/StoreFailure.cs:47-50`
**Issue:** The loop starts at `exception` and walks `InnerException`, so it checks the outermost exception first. The comment and the 01-07 summary say the opposite. The results currently agree because LiteDB's wrapper is not one of the matched types, but the comment is wrong and would mislead the next edit.
**Fix:** Correct the comment ("outer to inner; the first known cause wins"), or reverse the walk if inner-first is really intended.

### IN-02: Production code with no caller in this phase

**File:** `src/Todo2026.Core/Settings/DataPathResolver.cs:16` (`ToStored`), `src/Todo2026.Core/Storage/DataStore.cs`, `ItemRepository.cs`, `TagRepository.cs`, `BacklogRepository.SaveCurrentOrdering`, `src/Todo2026.Core/History/ChangeHistory.cs`
**Category:** necessity
**Issue:** A grep of `src/` shows no production call site for these members. Only tests use them. They are presumably staged for later phases (settings change, ITEM/TAG CRUD, undo), so this rests on judgment rather than proof. They add surface that is compiled, tested and maintained now without being exercised by the app.
**Fix:** Record in the plan or ROADMAP which phase introduces each caller. Otherwise defer the code until that phase.

### IN-03: Keyboard focus changes the nav item size

**File:** `src/Todo2026.App/Resources/Styles/Navigation.xaml:39-42`
**Issue:** The focus trigger changes `Root.BorderThickness` from 0 to 2. A border thickness adds to the layout size, so the item grows by 4 px in each dimension while focused. The menu below it shifts on every Tab or arrow press.
**Fix:** Give `Root` a constant `BorderThickness="2"` with a transparent `BorderBrush`, and only change the brush in the trigger. Alternatively, draw the ring on a separate overlay as `Style.IconButton.Circular` does with `Ring`.

### IN-04: `SafetyScanTests` is a substring scan and misses the common ways to change permissions

**File:** `tests/Todo2026.Tests/SafetyScanTests.cs:10-35`
**Issue:** The test fails only if the source text contains `SetAccessControl`, `File.SetAttributes`, `FileSystemAclExtensions`, `DirectorySecurity` or `FileSecurity`. It does not catch:
- `fileInfo.Attributes = ...` or `&=`, which is how `TempFolder.ClearReadOnly` clears the read-only flag in the test project
- `File.SetUnixFileMode`
- `Process.Start("icacls")` or `attrib`

The name `Source_NeverChangesPermissionsOrAttributes` promises more than it checks.
**Fix:** Add `".Attributes =` / `".Attributes &="`, `Process.Start`, `icacls`, `attrib` and `SetUnixFileMode` to the list, or rename the test to say which APIs it blocks.

### IN-05: `SettingsLocator.FromEnvironment` lets an environment variable redirect the settings location

**File:** `src/Todo2026.Core/Settings/SettingsLocator.cs:14-18`
**Issue:** `APPDATA` is read from the environment before falling back to the shell folder API. This is used by the smoke script. It also means a relative or wrong `APPDATA` in the launching environment silently relocates `settings.yaml`, and with it the Data Path. The value is not checked for being absolute.
**Fix:** Accept the override only when `Path.IsPathFullyQualified`. Better, use `Environment.GetFolderPath` in production and pass the sandbox through a clearly named test-only override.

### IN-06: The smoke script quotes paths unsafely

**File:** `scripts/smoke-phase1.ps1:345` and `:305`, `:366`
**Issue:**
- Line 345 builds YAML with `dataPath: '$missing'`. A temp path containing `'` (for example a user profile such as `O'Brien`) breaks the YAML. The scenario would then fail or test something different.
- `-like "*$missing*"` treats `[`, `]`, `*` and `?` in the path as wildcards. Use `.Contains()` or `-like` with `[WildcardPattern]::Escape(...)`.

**Fix:** Double the single quotes (`$missing.Replace("'", "''")`) and compare with `.Contains(...)`.

### IN-07: `ActionRegistryConformanceTests` parses the spec's label and trigger columns but never compares them

**File:** `tests/Todo2026.Tests/ActionRegistryConformanceTests.cs:13-43`
**Issue:** `RowPattern` captures `trigger` and `label`. `SpecShortcuts` uses only the shortcut column. The test class is documented as comparing the registry with the normative table, but a wrong `Label` or `Trigger` in `ActionRegistry` passes. `EveryRegisteredAction_HasALabel` only checks the label is non-blank.
**Fix:** Also assert `action.Label` equals the label cell and `action.Trigger` equals the trigger cell, or drop the unused capture groups.

### IN-08: The "Data Path unavailable" notice text is built in two places

**File:** `src/Todo2026.Core/Startup/StartupCoordinator.cs:74-77` and `:114-116`
**Issue:** The same title and detail template are written twice, once in `Run` and once in the private `Unavailable` helper. A wording change must be made in both places, and the tests only assert on part of the text.
**Fix:** Extract `static StartupNotice DataPathUnavailable(string dataPath, string cause)` and call it from both sites.

---

_Reviewed: 2026-11-10_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
