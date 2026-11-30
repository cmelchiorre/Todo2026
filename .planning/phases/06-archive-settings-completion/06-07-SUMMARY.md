---
phase: 06-archive-settings-completion
plan: 07
subsystem: settings
tags: [wpf, mvvm, di, reload, settings-yaml, data-path, file-dialogs]

requires:
  - phase: 06-01
    provides: Settings.ChangeDataPath registry row (Enter in the field)
  - phase: 06-02
    provides: Icon.FolderOpen
  - phase: 01-walking-skeleton
    provides: StartupCoordinator, SettingsFile.CreateNew, DataPathValidator, DataPathResolver, degrade-on-first-page-failure
provides:
  - AppReloader (Start, Reload(initialActionId, extraNotices), SwitchDataPath, Startup, Services, Window, IsWindowShown, BaseDirectory, Dispose)
  - CompositionRoot.Build(StartupResult, AppReloader? = null, string? initialActionId = null)
  - MainWindow.Rebind(DashboardViewModel)
  - SettingsFile.Replace(path, storedDataPath) and SettingsWriteOutcome.Replaced
  - DataPathChange.TryPrepareTarget / RemoveCreatedFolder, record DataPathTarget(FullPath, CreatedFolder) { CreatedRoot }
  - IFileDialogs + WindowsFileDialogs (PickFolder, SaveAs), registered outside the ready block
  - SettingsPageViewModel.DataPathText / ChangeDataPathCommand / BrowseCommand; automation ids Settings.Browse, Settings.ChangeDataPath, Settings.DataPathHint
  - tests/Support/FakeFileDialogs
affects: [06-10 move, 06-11 export Save As, 06-14 no-data branch and fault matrix, ui-07 keyboard audit, smoke scripts]

actuals:
  tokens: 17400
  tasks: 3
  commits: 5
plan_head_before: 03f6d34fb91d9c05c782930941e409b005c76de5
plan_head_after: 2aad22160e67b9cd8f6f192a844d684bb012bd32

tech-stack:
  added: []
  patterns:
    - "Runtime store change only by reload: dispose the provider, then the database, rerun StartupCoordinator, rebuild the root, Rebind the same window (D-28)"
    - "Notices of a reload are posted to the NEW root's NotificationCenter after Rebind (Pitfall 23)"
    - "Field-scoped registry key bindings re-attached on DataContextChanged, because a reload keeps the page view and swaps its view model"
    - "File dialogs behind IFileDialogs with a scripted fake, like ITargetLauncher"

key-files:
  created:
    - src/Todo2026.App/AppReloader.cs
    - src/Todo2026.Core/Settings/DataPathChange.cs
    - src/Todo2026.App/Services/FileDialogs.cs
    - tests/Todo2026.Tests/DataPathReloadTests.cs
    - tests/Todo2026.Tests/DataPathChangeTests.cs
    - tests/Todo2026.Tests/Support/FakeFileDialogs.cs
  modified:
    - src/Todo2026.Core/Settings/SettingsFile.cs
    - src/Todo2026.App/App.xaml.cs
    - src/Todo2026.App/CompositionRoot.cs
    - src/Todo2026.App/Views/MainWindow.xaml.cs
    - src/Todo2026.App/ViewModels/SettingsPageViewModel.cs
    - src/Todo2026.App/Views/SettingsPageView.xaml
    - src/Todo2026.App/Views/SettingsPageView.xaml.cs
    - tests/Todo2026.Tests/SettingsFileTests.cs

key-decisions:
  - "AppReloader is registered in the root as an instance (never disposed by the provider) and offered to the SETTINGS PAGE as an optional constructor argument"
  - "The degrade-on-first-page-failure path moved from App.OnStartup into AppReloader.Compose and also covers a reload"
  - "DataPathTarget keeps the planned positional shape and adds an init-only CreatedRoot, so a nested target that created several folders can be taken back completely"
  - "The write probe opens the file with FileOptions.DeleteOnClose: a successful open proves both write and delete rights"
  - "SettingsFile.Replace failure causes are plain sentences naming the settings file, not the raw OS message"
  - "The recovery hint now reads 'Reconnect the drive or restore the folder and restart Todo2026, or choose another folder above and click Change.' and lives in the XAML (the field is above the banner)"
  - "2b (same as or inside the current Data Path) is NOT checked by the switch yet: plan 06-10 adds CheckTarget for both states"

patterns-established:
  - "AppReloader.SwitchDataPath / Reload is the only runtime path that changes the store; 06-10 and 06-14 reuse it"

requirements-completed: [SETT-04]

coverage:
  - id: D1
    description: "Unavailable Data Path: typing a folder and pressing Enter (or Change) replaces settings.yaml and reloads in the same MainWindow with SETTINGS active and BACKLOG/ARCHIVE enabled; a folder with data is loaded unchanged; nothing at the old location is touched"
    requirement: SETT-04
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathReloadTests.cs#Tracer_UnavailableDataPath_TypeAFolderWithData_Enter_ReplacesSettings_AndReloadsInTheSameWindow"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathReloadTests.cs#Switch_ToAFolderThatDoesNotExist_CreatesIt_AndAnEmptyStore"
        status: pass
    human_judgment: false
  - id: D2
    description: "7a: a switch target whose store cannot be read keeps the new path in settings.yaml, stays unavailable and shows the cause"
    requirement: SETT-04
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathReloadTests.cs#Switch_ToAFolderWhoseDataCannotBeRead_KeepsTheNewPath_AndStaysUnavailable_WithTheCause"
        status: pass
    human_judgment: false
  - id: D3
    description: "2a refusals (blank, device/namespace prefixes, reserved names, uncreatable, file) with the three-part notice; created folders taken back while empty"
    requirement: SETT-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DataPathChangeTests.cs (14 rows)"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathReloadTests.cs#Change_WithABlankField_ShowsTheThreePartNotice_AndChangesNothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "D-28 reload: old root disposed, empty session history, notices on the new NotificationCenter, new root resolves managed files under the new Data Path, degrade on a failing first page at start and at reload"
    requirement: SETT-04
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathReloadTests.cs#Reload_StartsAnEmptySessionHistory_AndPostsItsNoticesToTheNewNotificationCenter"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathReloadTests.cs#AfterASwitch_TheNewRootResolvesUnderTheNewDataPath_AndTheOldRootIsDisposed"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathReloadTests.cs#Start_OnAStoreWhoseFirstPageCannotBeRead_DegradesToTheUnavailableFlow"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathReloadTests.cs#Reload_OntoAStoreWhoseFirstPageCannotBeRead_DegradesToTheUnavailableFlow"
        status: pass
    human_judgment: false
  - id: D5
    description: "SettingsFile.Replace: atomic temp + overwrite move, CreateNew format, failure keeps the old file and leaves no temp"
    requirement: SETT-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/SettingsFileTests.cs#Replace_* (3 rows)"
        status: pass
    human_judgment: false
  - id: D6
    description: "Browse through IFileDialogs (starts at the field text, fills the field, cancel keeps it) and the row order field / Browse / Change"
    requirement: SETT-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DataPathReloadTests.cs#Browse_* (3 rows)"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/DataPathReloadTests.cs#DataPathRow_IsTheField_ThenBrowse_ThenChange"
        status: pass
    human_judgment: false
  - id: D7
    description: "Real-app hands-off check: with settings.yaml pointing at a missing folder (sandbox APPDATA), type a folder, press Enter; the window stays put, SETTINGS active, Backlog and Archive usable; the real OpenFolderDialog opens and returns a folder"
    verification: []
    human_judgment: true
    rationale: "End-of-phase human-check of Task 3; the real Windows folder dialog is never opened by tests (fake seam)"

duration: 13min
completed: 2026-11-30
status: complete
---

# Phase 6 Plan 07: Data Path Switch and App Reloader Summary

**An App-level `AppReloader` that owns the store, root and window, so a USER locked out by an unavailable Data Path can type or browse to another folder, press Enter or Change, and keep working in the same window. Behind it: an atomic `SettingsFile.Replace`, the 2a checks of `DataPathChange.TryPrepareTarget`, and the `IFileDialogs` seam.**

## Performance

- **Duration:** about 13 min
- **Started:** 2026-11-30T17:05:15Z
- **Completed:** 2026-11-30T17:18:05Z
- **Tasks:** 3
- **Files modified:** 14 (6 created, 8 modified)

## Accomplishments

- `AppReloader` (D-28) is the single runtime owner of `StartupResult`, `ServiceProvider` and `MainWindow`.
  - `Reload` disposes the provider and then the database, reruns `StartupCoordinator`, builds the root with the requested initial page, calls `MainWindow.Rebind` on the same window, disposes the replaced page and posts the notices to the new `NotificationCenter`.
  - The degrade-on-first-page-failure path of Start APPLICATION 3b moved from `App` into the reloader, and it now covers reloads too.
- `SwitchDataPath` writes settings.yaml through `SettingsFile.Replace` (stored relative inside the executable folder, else absolute) and then reloads with SETTINGS active. A write failure reloads nothing.
- `DataPathChange.TryPrepareTarget` runs these 2a steps in order:
  1. Refuse a blank path.
  2. Refuse device and namespace prefixes after normalizing the separators (closes 01-SECURITY W1 for this entry point).
  3. Run `DataPathValidator`.
  4. Resolve the full path and trim trailing separators.
  5. Refuse a path that points to a file.
  6. Create a missing folder (nested ones too), remembering the topmost folder it created.
  7. Run a `DeleteOnClose` write probe.

  `RemoveCreatedFolder` takes created folders back only while they are empty.
- SETTINGS PAGE: the Data Path row is an editable field (placeholder "Data Path"), then the circular `Settings.Browse` button (folder-open icon, tooltip "Browse"), then the secondary "Change" button. Enter in the field comes from the `Settings.ChangeDataPath` registry row and is re-attached when the view model changes. Change is enabled only while the Data Path is unavailable. A refusal shows "The Data Path was not changed", the capitalized cause, then "Your data is unchanged."
- `App.xaml.cs` creates one `AppReloader`, disposes it in `OnExit` and reads the notification center of the current root in the unhandled-exception handler.

## Task Commits

1. **Task 1 (tracer): unavailable Data Path, type, Change/Enter, reload in the same window**: `e00be60` (test, RED), `023555c` (feat, GREEN)
2. **Task 2: 2a refusals, Browse through IFileDialogs, the one-path-per-root invariant**: `0f74595` (test, RED), `a58829f` (feat, GREEN)
3. **Task 3: full suite green with the reloader as lifetime owner**: `2aad221` (test)

## TDD Gate Compliance

- **Task 1, RED:** 8 tests failed. The tracer target failed on its planned assertion (`Assert.AreNotSame(firstDashboard, dashboard)`: no reload happened). The three Replace rows failed on `Assert.AreEqual(Replaced, ...)` against the compile-only stub. Two rows failed with "No Button 'Settings.ChangeDataPath'" because the button did not exist yet. That is a fixture-level failure, accepted because the tracer target failed correctly.
  - The MSTest console output is not one of the formats `tdd-red-evidence` classifies, so this assessment is semantic only.
  - Compile-only skeletons were committed with the RED tests (`Replace` returning Failed, a no-op `Reload`), because C# tests cannot fail on an assertion without the symbols existing.
- **Task 2, RED:** the Browse rows failed on assertions (`FolderPicks.Count`, `CanExecute`, missing `Settings.Browse`).
  - The `DataPathChangeTests` rows and the invariant row were green from the start: the plan placed the 2a logic and the reloader in Task 1 (step 2 already names the device prefixes). They are regression evidence, not RED.
- **GREEN:** both feat commits follow their test commits. No refactor commits.

## Files Created/Modified

- `src/Todo2026.App/AppReloader.cs`: the D-28 reloader.
- `src/Todo2026.Core/Settings/DataPathChange.cs`: 2a target preparation and take-back.
- `src/Todo2026.App/Services/FileDialogs.cs`: `IFileDialogs`, `WindowsFileDialogs`.
- `src/Todo2026.Core/Settings/SettingsFile.cs`: `Replace`, `SettingsWriteOutcome.Replaced`, shared `Serialize`.
- `src/Todo2026.App/App.xaml.cs`: owns one `AppReloader`.
- `src/Todo2026.App/CompositionRoot.cs`: optional `reloader` and `initialActionId`; `IFileDialogs` singleton.
- `src/Todo2026.App/Views/MainWindow.xaml.cs`: `Rebind`.
- `src/Todo2026.App/ViewModels/SettingsPageViewModel.cs`: `DataPathText`, `ChangeDataPathCommand`, `BrowseCommand`.
- `src/Todo2026.App/Views/SettingsPageView.xaml(.cs)`: the Data Path row and the registry Enter binding.
- Tests: `DataPathReloadTests` (12 rows), `DataPathChangeTests` (14 rows), `SettingsFileTests` (+3), `Support/FakeFileDialogs`.

## Decisions Made

See key-decisions in the front matter. The most significant:

- **`DataPathTarget.CreatedRoot`:** an init-only property added to the planned record. Without it, `RemoveCreatedFolder` after a nested create (`a\b\c`) would leave `a\b` behind.
- **The switch does not refuse 2b yet:** typing the current, unavailable Data Path again creates that folder and switches to it. Plan 06-10 adds `CheckTarget` (2b in both states), as its plan states.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Recovery hint wording and location**
- **Found during:** Task 1.
- **Issue:** the plan's text "Choose a folder below and click Change." would be wrong on screen, because the field sits above the banner. Also, a view-model property holding a constant tripped CA1822 (warnings are errors), and a static property is a fragile WPF binding source.
- **Fix:** the hint is now a literal in the XAML (automation id `Settings.DataPathHint`): "Reconnect the drive or restore the folder and restart Todo2026, or choose another folder above and click Change." It keeps the restart path that *Start APPLICATION* still documents. `RecoveryHint` was removed from the view model, and nothing else used it.
- **Files modified:** SettingsPageViewModel.cs, SettingsPageView.xaml.
- **Committed in:** 023555c.

**2. [Rule 3 - Blocking] CA1001 on `App`**
- **Found during:** Task 1.
- **Issue:** `App` owns the disposable `_reloader`, but an `Application` cannot be `IDisposable` in a meaningful way.
- **Fix:** a scoped `#pragma warning disable CA1001` with a reason. `OnExit` disposes the reloader. This follows the existing pragma convention in `DropReader`.
- **Committed in:** 023555c.

---

**Total deviations:** 2 auto-fixed (1 bug, 1 blocking). **Impact:** wording and analyzer only. No scope creep, and no file outside `files_modified`.

## Issues Encountered

- None. No focus or foreground flakes: the full gate passed on the first run (1975 passed, 2 ignored, `VERIFY PASSED`).

## Decisions needing spec write-back

1. **ui-ux-specs 1.11 / 2.6 (D-24):** the Data Path row is an editable field (placeholder "Data Path"), then the browse button (`folder-open`, tooltip "Browse", circular icon button), then the "Change" button (secondary style). While the Data Path is unavailable, the same controls are the recovery path, and the banner hint reads "Reconnect the drive or restore the folder and restart Todo2026, or choose another folder above and click Change." Intended diff in 2.6, after the `Settings.ChangeDataPath` row: `+ The Data Path field is editable (placeholder "Data Path"), followed by a circular browse button (folder-open icon, tooltip "Browse") and the "Change" button. While the Data Path is unavailable they are the recovery path.`
2. **system-use-cases *Change Data Path* 2a (D-25):** `+ Device and namespace paths (\\.\, \\?\, \??\ and their forward-slash forms) are not valid folder paths. A missing target folder is created by the validation and must be writable (a probe file is written and deleted); a folder created this way is removed again, while still empty, when the change does not happen.` Errors are three-part notices: "The Data Path was not changed", the cause, "Your data is unchanged."
3. **architectural-decisions 1.4 (D-28):** `+ The application changes its store at runtime only by reloading: the composition root and the database are disposed, startup runs again on settings.yaml, a new root is built and the same main window is rebound to it (position, size and state kept). A reload starts a new, empty session history; notices shown before the reload are dropped (RESEARCH A4), and the reload's own notices appear after it.`
4. **RESEARCH A4 (USER confirmation):** notices on screen at the moment of a switch are dropped with the old root.

## Threat Flags

None beyond the plan's register. T-06-15 (Replace atomicity), T-06-16 (device prefixes) and T-06-17 (disposal order, invariant test) are mitigated and tested. No package was added (T-06-SC).

## User Setup Required

None.

## Next Phase Readiness

- Plan 06-10 can call `AppReloader` for the move and add `CheckTarget` (2b/2c) after `TryPrepareTarget`, plus open `ChangeDataPathCommand` for an available Data Path.
- Plan 06-11 can inject `IFileDialogs.SaveAs` (registered in every root) and use `FakeFileDialogs.SaveAsAnswer` in tests.
- End-of-phase human check: the real-app switch with a sandbox APPDATA, and the real folder dialog.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-11-30*

## Self-Check: PASSED

All 6 created files exist; commits e00be60, 023555c, 0f74595, a58829f, 2aad221 are on this branch; acceptance greps (AppReloader 1, Replace 1, Rebind 2, OpenFolderDialog 1, AddSingleton<IFileDialogs, WindowsFileDialogs> 1, Settings.Browse 1, AppReloader in App.xaml.cs 2) pass; scripts/verify.ps1 printed VERIFY PASSED.
