# 01-02 Summary: Startup path end to end (settings, Data Path, store, BACKLOG)

**Status:** Complete. Build 0 warnings / 0 errors. `scripts/verify.ps1`: 30 of 30 tests pass.

## What was built
- Core `Settings/`: `SettingsLocator` (APPDATA first, then the known folder), `SettingsFile` (strict load with a 64 KB cap; atomic `CreateNew` through a temp file and a no-overwrite move), `DataPathResolver` (`Resolve`, `ToStored`), `DataPathValidator`.
- Core `Storage/`: `StoreMapper` (per-store mapper, no trimming, no null strings, `DateOnly` as ISO text), `StoreFile` (the only `LiteDatabase` constructor in `src/`; `OpenOrCreate` with the UserVersion rules), `BacklogRepository` (reads never insert; `SaveCurrentOrdering` upserts document 1).
- Core `Startup/`: `StartupCoordinator` implements the Start APPLICATION decision table (first run, valid, invalid/unreadable, configured folder missing, settings written by another launch).
- App: `CompositionRoot` (one `LiteDatabase` singleton, `ValidateOnBuild`), `App.xaml.cs` startup and shutdown disposal, `BacklogPageViewModel`, `BacklogPageView` with `Backlog.EmptyState`, and a `MainWindow` `DataTemplate`.
- Smoke scenarios `FirstRun` and `SecondRun` appended to `scripts/smoke-phase1.ps1`.

## Verification
- `scripts/verify.ps1`: `VERIFY PASSED` (30/30 tests).
- `scripts/smoke-phase1.ps1 -Scenario FirstRun`: `PASS FirstRun`, `SMOKE PASSED`.
- `scripts/smoke-phase1.ps1 -Scenario SecondRun`: `PASS SecondRun`, `SMOKE PASSED`.

## Recorded facts (from the plan's summary requirements)
- `settings.yaml` bytes written on first run: `dataPath: Data\n` (15 bytes, UTF-8 without BOM, LF line ending). The serializer emits CRLF on Windows, so the line endings are normalized to LF before writing.
- Collation API used: `new Collation(CultureInfo.InvariantCulture.LCID, CompareOptions.Ordinal)` inside a `ConnectionString` object with `ConnectionType.Direct`. The public API of LiteDB 5.0.21 does not expose the database's collation, so no test can read it back; the test that reopens a store with a different default collation shows the collation is enforced.
- Test fixtures that create a store must use `StoreFile.Open`. A `new LiteDatabase(path)` fixture uses the machine's default collation (for example `it-IT/IgnoreCase`) and the store then refuses to open it.

## Decisions (YOLO mode: minor ones decided here, significant ones documented)
- The shared store decision (`StoreFile.Open` is the only constructor) follows arch §1.4 as written; no spec change.
- `StartupResult` uses `required` init properties, so no nullable or uninitialized warnings reach the build.
- `IsFirstRun` stays true when another launch wins the `settings.yaml` race (the file was absent when this launch started).

## Deviations
- The Task 2 tests were written in the same pass as the implementation, not strictly before it (RED-first was not observed). All behaviors listed in the plan are covered by named tests.

## Not in this plan (owned by later plans)
- The UI for unavailable and notice states (plan 01-06 and 01-07).
- The BACKLOG ITEM list (plan 01-04).
