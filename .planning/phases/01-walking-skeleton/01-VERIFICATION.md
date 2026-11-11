---
phase: 01-walking-skeleton
verified: 2026-11-11T11:00:00Z
status: passed
score: 8/8 must-haves verified
covered_files:
  - .planning/phases/01-walking-skeleton/01-01-PLAN.md
  - .planning/phases/01-walking-skeleton/01-01-SUMMARY.md
  - .planning/phases/01-walking-skeleton/01-02-PLAN.md
  - .planning/phases/01-walking-skeleton/01-02-SUMMARY.md
  - .planning/phases/01-walking-skeleton/01-03-PLAN.md
  - .planning/phases/01-walking-skeleton/01-03-SUMMARY.md
  - .planning/phases/01-walking-skeleton/01-04-PLAN.md
  - .planning/phases/01-walking-skeleton/01-04-SUMMARY.md
  - .planning/phases/01-walking-skeleton/01-05-PLAN.md
  - .planning/phases/01-walking-skeleton/01-05-SUMMARY.md
  - .planning/phases/01-walking-skeleton/01-06-PLAN.md
  - .planning/phases/01-walking-skeleton/01-06-SUMMARY.md
  - .planning/phases/01-walking-skeleton/01-07-PLAN.md
  - .planning/phases/01-walking-skeleton/01-07-SUMMARY.md
  - src/Todo2026.App/App.xaml.cs
  - src/Todo2026.App/CompositionRoot.cs
  - src/Todo2026.App/Resources/Styles/Navigation.xaml
  - src/Todo2026.App/ViewModels/DashboardViewModel.cs
  - src/Todo2026.Core/Startup/StartupCoordinator.cs
  - src/Todo2026.Core/Storage/StoreFile.cs
  - tests/Todo2026.Tests/DashboardViewModelTests.cs
  - tests/Todo2026.Tests/StartupCoordinatorTests.cs
  - tests/Todo2026.Tests/StoreRoundTripTests.cs
covered_digest: "v4:sha256:152def662613037c8c189c0e5eff504dfd3a5416d92e02a48f14ca771e2fca43"
behavior_unverified: 0
overrides_applied: 0
re_verification:
  previous_status: gaps_found
  previous_score: 7/8
  gaps_closed:
    - "SC4 / Start Application 3b: a store with a valid header but an unreadable record now shows the Data Path unavailable error with path and cause and makes SETTINGS the active view (code read end to end, regression tests pass, reproduced on the running app)"
  gaps_remaining: []
  regressions: []
human_verification:
  - test: "Open the app at the 960x640 minimum window size and at 100, 150 and 200 percent display scaling (and across two monitors with different scaling)"
    expected: "The vertical menu shows Backlog, Archive and Settings, each with icon and label, and the page content is not clipped"
    why_human: "Plan 01-05 marks this truth verification: backstop (not inferable from code). MinWidth=960 / MinHeight=640 are present in MainWindow.xaml (lines 8-9) and PerMonitorV2 in the app manifest, but no test or UAT step exercises the layout at those sizes and scalings. Re-checked this round: still unexercised."
---

# Phase 1: Walking Skeleton Verification Report

**Phase Goal:** As the USER, I want to launch Todo2026 and land on a styled DASHBOARD from which I can reach the BACKLOG, ARCHIVE and SETTINGS pages, so that I have a working, persistent application, with its first-run and failure paths, on which every later feature is built.
**Verified:** 2026-11-11
**Status:** human_needed
**Re-verification:** Yes, after commit a05a43c (baseline: gaps_found, 7/8)

## Verdict

The one open gap of the baseline is closed. I did not rely on the commit message or the test names. I read the path from `OnStartup` to the Settings page, and I reproduced the failing input on the running app. With a valid header and one record whose `CreatedDate` is `"not-a-date"`, the app starts with one window. SETTINGS is the active view, Backlog and Archive are disabled, and the banner "Data Path unavailable" names the folder and the cause. The data file is byte-identical afterwards and the lock is released. No gap remains. Status is `human_needed` only because of the single backstop item, which no test exercises (minimum window size and display scaling).

## Re-check of the baseline gap (SC4 / Start Application 3b, unreadable record)

### Code path, read end to end

1. `App.OnStartup` (App.xaml.cs 19-40) runs `StartupCoordinator.Run()`. For the failing input the store opens (header valid), so `Status = Ready` and `Database` is set.
2. `ShowMain` (42-56) calls `CompositionRoot.Build(startup)`, then resolves `MainWindow` from the container.
3. `CompositionRoot` (lines 47-48): the `MainWindow` factory first resolves `DashboardViewModel`. Its constructor calls `ActivateCore(initial)` (DashboardViewModel.cs 36, 80-97), which invokes the Backlog page factory. That resolves `BacklogPageViewModel`, whose property initializer runs `backlog.GetOrderedBacklog()` (BacklogPageViewModel.cs, line 10), and this materialises every OPEN/SCHEDULED record. The malformed `CreatedDate` throws `FormatException` here, before `new MainWindow(...)` runs. No window object exists yet, so there is no orphan window and no second window later.
4. The exception is caught by the `catch (Exception ex) when (ex is not OutOfMemoryException)` in `OnStartup`. The handler disposes the service provider, disposes `_startup.Database` (this releases the LiteDB lock), then calls `StartupCoordinator.DegradeToUnavailable(_startup, StoreFailure.Damaged)` and `ShowMain` again.
5. `DegradeToUnavailable` (StartupCoordinator.cs 94-114) keeps `SettingsFilePath`, `StoredDataPath`, `DataPath`, `IsFirstRun`, sets `Status = Unavailable`, `Database = null`, `UnavailableCause = cause`, and appends a notice "Data Path unavailable" whose detail is `{DataPath}: {cause} Backlog and Archive stay unavailable ...`. This is the same wording as the header-level path (`Run`, lines 72-77).
6. The second `CompositionRoot.Build` sees `Status != Ready`, so Backlog and Archive entries are `IsEnabled = false` with no factory and the initial entry is Settings. `SettingsPageViewModel` exposes `DataPath`, `UnavailableCause`, `RecoveryHint`, and `SettingsPageView.xaml` binds them. `ShowMain` shows the window and the startup notices through `NotificationCenter`.

### Behavioral evidence on the running app (not the tests alone)

Sandbox (APPDATA redirected, copy of the Debug build produced by `verify.ps1` from HEAD a05a43c, a throwaway LiteDB injector kept outside the repo in the scratchpad):

| Step | Observed |
|------|----------|
| Launch 1 (first run) | Window shown, clean exit 0, `Data\Todo2026.db` created (32768 bytes) |
| Inject a record with `CreatedDate = "not-a-date"` | File grows to 57344 bytes (valid header kept) |
| Launch 2 | Window shown, title "Todo2026", process alive. UI Automation tree: `Nav.Backlog` enabled=False, `Nav.Archive` enabled=False, `Nav.Settings` enabled=True; `Banner.Title` = "Data Path unavailable"; `Banner.Detail` = "<sandbox>\app\Data: The data file is damaged or is not a Todo2026 data file. Backlog and Archive stay unavailable until the Data Path can be read; the SETTINGS PAGE shows what to do."; `Page.Settings` present; `Settings.DataPathStatus` = "The Data Path is unavailable", cause text and recovery hint shown. Clean exit 0 |
| Data file after launch 2 | SHA-256 identical to the value after injection (no data created, modified or deleted) |
| Launch 3 | Window shown, clean exit 0: the lock was released, no "in use" error |
| Processes left over | 0 |

This closes the two harms of the earlier rounds (invisible process holding the lock; unhandled-exception crash with no message) and delivers the spec flow: notice with path and cause, SETTINGS active, Backlog and Archive unusable, no data touched.

### Regression tests, read (not trusted by name)

- `StoreRoundTripTests.MalformedRecord_MakesTheFirstPageReadFail_ThatStartupDegradesFrom` creates a store, inserts `{ _id, Status = "Open", CreatedDate = "not-a-date" }`, reopens it through `StoreFile.OpenOrCreate` (so the header is accepted) and asserts `new BacklogRepository(db).GetOrderedBacklog()` throws `FormatException`. This proves the premise of the catch: the failure is a record-level read failure that happens after the store opened.
- `StartupCoordinatorTests.DegradeToUnavailable_KeepsPathAndCause_AndHasNoDatabase` asserts `Unavailable`, `Database == null`, cause, path, and last notice title and detail (containing path and cause).
- `DashboardViewModelTests.PageFactoryThrows_LeavesTheMenuAndThePageAsTheyWere` (WR-01) is unchanged and passes.
- Limit: nothing automated exercises the `catch` in `App.OnStartup` itself (the WPF `App` class is not unit-tested). The reproduction above is what covers that wiring.

## Goal Achievement

### Observable Truths

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | SC1: first run creates `settings.yaml` and an empty store; DASHBOARD opens on BACKLOG with empty-state; next launch reuses both | VERIFIED | Reproduction launch 1 created the store and opened with a window and exit 0; tests pass (118) |
| 2 | SC2: vertical menu, outline icons, accent-highlighted active entry, `Ctrl+1/2/3`, SETTINGS shows Data Path | VERIFIED | `Navigation.xaml` committed in a05a43c: `Pill` background `Brush.Accent`, checked foreground `Brush.SurfaceRaised`. The previous "uncommitted" warning is gone. Settings page shows the Data Path (Automation tree above) |
| 3 | SC3: invalid `settings.yaml` -> error notification, default Data Path, file untouched | VERIFIED | Unchanged code path; tests pass |
| 4 | SC4: unavailable Data Path or unreadable data -> error naming path and cause, SETTINGS active, Backlog/Archive disabled, nothing touched; failing store operation leaves data as before | VERIFIED | Header-level cases as before (tests). Record-level case now closed (section above), including byte-identical file |
| 5 | SC5: soft-modern look, Inter, 20/16/14/12, embedded outline icons, named tokens | VERIFIED | Unchanged; `DesignTokenTests` pass. The 2 ignored tests (A16) keep the evidence limit stated earlier |
| 6 | INTEG-03 / 01-01: self-contained WinExe, net10.0-windows, C# 14 | VERIFIED | Unchanged; builds with 0 warnings, 0 errors |
| 7 | STORE-01/02/03, APP-01 persistence | VERIFIED | Unchanged; round-trip tests pass |
| 8 | Prohibitions (no silent relocation, no elevation/permission changes, no alarmist text, no unlicensed assets) | VERIFIED | Unchanged. The degraded notice uses the same plain wording as the existing cause texts. The raw `Exception.Message` in the dispatcher notice (WR-02) remains, see Anti-Patterns |

**Score:** 8/8 truths verified. 0 behavior-unverified. The plan-01-05 backstop truth (layout at minimum size and scaling) is not counted among the 8: it is `insufficient_spec` and is carried as the human item below.

### Required Artifacts

| Artifact | Status | Details |
|----------|--------|---------|
| `App.xaml.cs` | VERIFIED | Catch-and-degrade wired; pre-window failures outside this path still end the process unhandled (lines 70-76); `OnExit` disposes services and database |
| `StartupCoordinator.cs` (`DegradeToUnavailable`) | VERIFIED | Substantive, called from `App.xaml.cs` 37, covered by a test |
| `DashboardViewModel.cs` | VERIFIED | Page created before state change (WR-01) |
| `Navigation.xaml` | VERIFIED | Accent-filled active entry, now committed |
| `CompositionRoot.cs`, `StoreFile.cs`, `SettingsPageViewModel`, `SettingsPageView.xaml`, design system, registry, notifications | VERIFIED | Unchanged; Settings view binds `UnavailableCause`, `IsDataPathUnavailable` |

### Key Link Verification

| From | To | Status | Details |
|------|----|--------|---------|
| `OnStartup` catch | `StartupCoordinator.DegradeToUnavailable` | WIRED | App.xaml.cs 37 |
| `DegradeToUnavailable` result | `CompositionRoot.Build` -> disabled Backlog/Archive, Settings initial | WIRED | `ready` false branch; confirmed in the running UI tree |
| `StartupResult.Notices` | `NotificationCenter.ShowError` | WIRED | App.xaml.cs 51-55; banner observed |
| `StartupResult.UnavailableCause` | `SettingsPageView` | WIRED | Cause text observed on the page |
| `OnDispatcherUnhandledException` | visible window | WIRED after `_windowShown` | Unchanged |

### Data-Flow Trace (Level 4)

Cause and path flow from the thrown read failure through `DegradeToUnavailable` into the banner and the Settings page (observed in the UI tree). Backlog, Settings and banner data FLOWING; Archive static by design (Phase 6).

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
|----------|---------|--------|--------|
| Build and full test suite (run once) | `scripts/verify.ps1` | VERIFY PASSED: 118 passed, 0 failed, 2 ignored; 0 warnings, 0 errors | PASS |
| Record-level unreadable store -> 3b flow | Debug build copy in a sandbox, injected malformed record, UI Automation read of launch 2 | Settings active, Backlog/Archive disabled, banner with path and cause, exit 0, file hash unchanged, lock released | PASS |
| Smoke scenarios on the published build | not re-run; `artifacts/publish/win-x64` predates a05a43c (11-10 11:35) | | not independently re-verified; I reproduced against the HEAD Debug build instead |

### Probe Execution

No `probe-*.sh` scripts declared or present. Not applicable.

### Requirements Coverage

All 16 phase requirement IDs appear in the plan frontmatter (01-01 INTEG-03; 01-02 APP-01/02/03, BKLG-02, STORE-01/03; 01-03 UI-01..04; 01-04 APP-01, STORE-01/02, BKLG-02; 01-05 DASH-01/02/04, UI-01/04; 01-06 APP-03, UI-01; 01-07 APP-04, DASH-04, STORE-02, INTEG-03) and in REQUIREMENTS.md mapped to Phase 1. No orphaned requirements.

| Requirement | Status | Evidence |
|-------------|--------|----------|
| APP-01, APP-02, APP-03 | SATISFIED | Unchanged; tests, reproduction launch 1 |
| APP-04 | SATISFIED | Header-level cases (tests) and record-level case (this round); "no data is touched" shown by identical file hash |
| DASH-01 | SATISFIED | Accent-highlighted active entry committed |
| DASH-02, DASH-04, BKLG-02 | SATISFIED | DASH-04 observed in the running UI tree (Backlog/Archive disabled, Settings enabled) |
| STORE-01, STORE-02, STORE-03 | SATISFIED | Unchanged |
| UI-01, UI-02, UI-03, UI-04 | SATISFIED | Unchanged (see the A16 limit for UI-03/04 evidence) |
| INTEG-03 | SATISFIED | Builds clean; publish script unchanged |

REQUIREMENTS.md checkboxes and traceability still read Pending; updating them is the orchestrator's bookkeeping.

### Anti-Patterns Found

| File | Line | Pattern | Severity | Impact |
|------|------|---------|----------|--------|
| `src/Todo2026.App/App.xaml.cs` | 29-39 | The catch handles any non-OOM exception from the first `ShowMain` as "data file damaged" | WARNING (new, informational) | A non-store startup failure before the window is shown (for example a XAML or composition defect) would be reported to the USER as a damaged data file, and the app would open on SETTINGS instead of crashing. It does not harm data, but it can mislead and hide a defect. Not a spec violation. If the second `ShowMain` also throws, the process ends unhandled, which is the intended fallback |
| `src/Todo2026.App/App.xaml.cs` | 81 | Raw `Exception.Message` as notice detail | WARNING | WR-02, unchanged |
| `src/Todo2026.Core/Storage/StoreFile.cs` | 44-48, 94-99 | Two-step first creation | WARNING | WR-03, unchanged |
| `src/Todo2026.Core/Storage/StoreFailure.cs` | 23, 48-69 | Unknown IO errors worded "damaged" | WARNING | WR-04, unchanged |
| `src/Todo2026.Core/Settings/DataPathValidator.cs` | 26 | Device paths in `//./` form not blocked | WARNING | WR-05, unchanged |
| various | | Production code with no caller yet | INFO | IN-02, staged for Phase 2 |

Debt markers (`TBD`, `FIXME`, `XXX`, `TODO`, `HACK`, `PLACEHOLDER`) in the files changed by a05a43c: none. Working tree: clean for tracked files (only the planning files `HANDOFF.json`, `01-REVIEW.md` and this report are untracked).

### Human Verification Required

**1. Minimum window size and display scaling**

**Test:** Launch the published exe at the 960x640 minimum and at 100, 150 and 200 percent display scaling (ideally two monitors with different scaling).
**Expected:** Menu shows Backlog, Archive and Settings with icon and label; content is not clipped.
**Why human:** Truth marked `verification: backstop` in plan 01-05; no test or UAT step exercises it. `01-UAT.md` has no entry for window size or scaling.

### Gaps Summary

No gaps. The SC4 / Start Application 3b gap is closed in code and on the running app. The phase is `human_needed` solely for the layout backstop item. The WARNING rows above are follow-up material, not blockers; the new one (catch-all labelled as "damaged data file") is the only item introduced by the fix.

---

_Verified: 2026-11-11_
_Verifier: Claude (gsd-verifier)_
