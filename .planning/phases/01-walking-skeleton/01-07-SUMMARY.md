# 01-07 Summary: Unavailable Data Path, safety guarantees, and the Phase 1 gate

**Status:** Complete. The automated phase gate passes on the published self-contained build. The end-of-phase human checks are not run here and are listed below for UAT.

## Phase gate (run in this order, on this machine)
- `scripts/verify.ps1`: `VERIFY PASSED`. 115 tests pass, 2 ignored (the A16 WPF tests from 01-03), 0 warnings, 0 errors.
- `scripts/publish.ps1`: `PUBLISH PASSED`. Self-contained output in `artifacts/publish/win-x64`, including `LICENSE-Inter.txt`.
- `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All`: `SMOKE PASSED`. Seven `PASS` lines: Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable. The aggregate line is `Scenarios run: Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable`.

## What was built
- `Storage/StoreFailure.cs`: the plain cause texts, one per case. `Describe` (creation) and `DescribeOpen` (opening) map exceptions to them. The inner exceptions are searched first, so an IO sharing violation wrapped by LiteDB is still "in use".
- `StoreFile.OpenOrCreate`: nothing is created until the decision to create is made. A path that is a file gives "not a folder". A missing folder gives "folder does not exist" unless creation is allowed. Failures to create give "could not be created" plus the system's message. Any other failure while opening gives the cause from `DescribeOpen`.
- `StartupCoordinator`: every unavailable result adds one notice, titled "Data Path unavailable", whose detail names the absolute Data Path and the cause, and says Backlog and Archive stay unavailable.
- `SettingsPageViewModel`: `IsDataPathAvailable`, `IsDataPathUnavailable`, `UnavailableCause`, `SettingsFilePath`, `RecoveryHint`.
- `SettingsPageView.xaml`: an inline banner with the heading "The Data Path is unavailable", the cause and the recovery hint. It shows only when the Data Path is unavailable.
- Tests: `DirectorySnapshot` (recursive snapshot of folders and files, with AssertEqual listing added, removed and changed entries); `DataStoreUnavailableTests` (9 methods); `SafetyScanTests` (2 methods); `CompositionRootTests.Unavailable_BacklogAndArchiveShortcutsCannotExecute_SettingsIsActive`.
- Smoke: `Unavailable` scenario. Settings point at a missing folder under the sandbox; checks Nav.Backlog and Nav.Archive disabled, Nav.Settings enabled and selected, the Settings banner, the notice title and detail, and that nothing was created and settings.yaml is unchanged.
- README: "If the Data Path is unavailable" and "Where to put Todo2026".

## Matrix results (every case: exactly one notice, the absolute path in the detail, the directory snapshot unchanged)
| Case | Cause | Result |
|------|-------|--------|
| configured folder missing | the folder does not exist... | pass |
| path is a file | the path points to a file, not a folder | pass |
| missing drive | the folder does not exist... | pass (a free drive letter existed, so not inconclusive) |
| damaged data file (8 KB random bytes) | the data file is damaged... | pass; bytes unchanged; no extra file |
| data file held open by another program | the data file is in use... | pass; the holder reads its ordering unchanged |
| read-only data file | Todo2026 has no permission... | pass; attribute and bytes unchanged |
| data from a newer version (UserVersion 2) | the data was created by a newer version | pass; bytes unchanged |
| foreign file (collections, UserVersion 0) | the data file is damaged... | pass; bytes unchanged |
| first run, default folder cannot be created | the folder could not be created. ... | pass; only the new settings.yaml appears |

## Assumptions
- **A9 (LiteDB writes nothing when a garbage file fails to open): held.** The damaged-file test shows the bytes unchanged and no extra file (log or temp) in the folder.
- **A16:** still not holding (see 01-03). The two WPF tests stay ignored.
- **Flagged, unresolved (from the phase probe accounting):** APP-04 (a slow network share is not detected; there is no timeout in Phase 1) and DASH-04 ("disabled and muted" is verified by UI Automation IsEnabled and the style trigger, plus the human check).

## Deviations from the plan
- The fallback cause text is "The system reported: ..." (not "The data could not be read: ..."), so a failed folder creation does not read as a data problem.
- `DescribeOpen` treats every non-IO failure while opening the file as damaged. LiteDB throws `ArgumentOutOfRangeException` for a corrupt header, which the plan's mapping would have let through.
- `Settings.DataPathStatus` is on the heading `TextBlock`, not the `Border`: a Border has no UI Automation peer, so the smoke test could not find it.
- The recovery hint says "Change Data Path arrives in a later version." The plan's text said "Phase 6", which is a development note, not user-facing wording.
- The smoke runner now runs each scenario in its own PowerShell process when given `All`. Within one process, UI Automation calls made by an earlier scenario made the next `PrintWindow` capture black. `Theme` also captures before any UI Automation call, and maximizes the window first. Root cause in WPF or UI Automation is not identified. This is a workaround, recorded for later review.

## Pending human checks (end-of-phase UAT, not run here)
From this plan (7 items): the DASHBOARD looks calm and soft-modern (lavender-blue background, white rounded panel, soft shadow); text is Inter; the menu's outline icons and the indigo active entry; the BACKLOG empty state with the inbox icon; Ctrl+1, Ctrl+2, Ctrl+3 on the real keyboard; the unavailable-folder experience (banner, SETTINGS active, Backlog and Archive greyed out); the window at two monitors with different scaling.
From 01-03, 01-05, 01-06: the accent colour and icon rendering, the 150 ms hover tints, the minimum window size (960x640) and 150/200 percent scaling, the invalid-settings banner reading calmly, and the close button's hover.
