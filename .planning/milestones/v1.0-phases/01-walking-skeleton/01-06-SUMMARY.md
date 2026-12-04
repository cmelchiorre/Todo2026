# 01-06 Summary: Error notifications and the settings failure matrix

**Status:** Complete, with the visual human check still pending. Build 0 warnings / 0 errors. `scripts/verify.ps1`: 103 pass, 2 ignored (A16, carried). Publish: `PUBLISH PASSED`. Smoke on the published build: `Launch`, `FirstRun`, `SecondRun`, `Navigation`, `Theme`, `InvalidSettings`, all `PASS`.

## What was built
- `Services/NotificationCenter.cs`: `Notification` (a class, so two notices with the same text dismiss independently), `NotificationCenter` with `Items`, `ShowError` and `Dismiss`. Errors never auto-dismiss; no modal dialogs.
- `DashboardViewModel`: takes the `NotificationCenter` (a two-argument overload remains for callers that have no notices). Exposes `Notifications` and `DismissNotificationCommand`.
- `Styles/Banner.xaml` (`Style.Banner`: `Brush.Pastel.Peach`, `Radius.Card`) and `Styles/Buttons.xaml` (`Style.IconButton.Circular`: template-local fill, 150 ms hover, accent focus ring). Both merged in `Theme.xaml`.
- `DashboardView`: the right column is now two rows. Banners sit above the content panel. Each banner has the error icon, `Banner.Title`, `Banner.Detail`, and a circular `Banner.Dismiss` button bound to `DismissNotificationCommand`.
- `CompositionRoot`: `NotificationCenter` singleton, passed to the Dashboard.
- `App.xaml.cs`: after the window is shown, every `StartupResult.Notices` entry becomes a notice, in order. `DispatcherUnhandledException` turns an unexpected UI error into a notice titled "Todo2026 could not complete the last action", and sets `Handled` so the window stays open.
- `SettingsFile`: an empty or whitespace-only file is "the file is empty". A YAML parse error becomes a plain sentence with its line number, not the parser's message. An IO error is "the file could not be read because another program may be using it". An access error is "the file could not be read: access to it is denied".
- `StartupCoordinator`: notices now name the full resolved default Data Path (for example `C:\…\Data`) instead of the stored word "Data". This is an improvement over the plan's wording: the user sees where the data goes.

## Settings matrix: every problem sentence produced
| Case | Problem sentence | Notice title |
|------|------------------|--------------|
| empty file | the file is empty | Settings could not be read |
| whitespace only | the file is empty | Settings could not be read |
| `dataPath:` with no value | dataPath is missing or empty | Settings could not be read |
| unknown key next to dataPath | line N is not a setting Todo2026 understands (the only setting is dataPath) | Settings could not be read |
| character Windows forbids | the path contains characters Windows does not allow | Settings could not be read |
| device path `\\.\C:\x` | device paths are not allowed as a Data Path | Settings could not be read |
| reserved name `C:\CON\data` | the path uses the reserved Windows device name 'CON' | Settings could not be read |
| rooted, not fully qualified `\foo` | the path is rooted but not fully qualified (a drive-relative or drive-less path) | Settings could not be read |
| larger than 64 KB | the file is larger than 64 KB | Settings could not be read |
| unparseable `::: not yaml` | line N is not a setting Todo2026 understands (the only setting is dataPath) | Settings could not be read |
| locked by another program | the file could not be read because another program may be using it | Settings could not be read |
| access denied | the file could not be read: access to it is denied | Settings could not be read |
| folder cannot be created on first run | the settings file's write problem (for example "Cannot create a file when that file already exists") | Settings could not be saved |
| unexpected UI exception | the exception's message, or "An unexpected problem occurred. Your data is unchanged." when it has none | Todo2026 could not complete the last action |

Each notice Detail names the settings file path, the problem, the full default Data Path, and says the file was not changed.

A valid settings file with a UTF-8 byte order mark is accepted as valid. This is pinned by `Load_ByteOrderMark_IsValid`.

## Tests
- `SettingsFileTests`: one `DataRow` per invalid variant (`Load_InvalidVariant_IsInvalid_WithAPlainProblem`, 8 rows), plus the 64 KB case, BOM, locked file, and `CreateNew` never overwriting.
- `StartupCoordinatorTests`: `InvalidSettings_NoticeNamesSettingsFileAndProblem`, `Locked_SettingsHeldByAnotherProgram_UsesDefaultPath_AndDoesNotWrite`, `FirstRun_SettingsCannotBeSaved_NoticesAndContinuesOnDefaultPath`, and `NoticeWording_NeverShowsStackTracesExceptionNamesOrExclamations` (checks every notice from five broken variants for stack-trace lines, the word "Exception", and exclamation marks).
- `NotificationCenterTests` (2) and `DashboardViewModelTests.DismissNotificationCommand_RemovesTheNotification`.

## Smoke scenario `InvalidSettings`
Writes `::: not yaml` to the sandbox settings file, launches, and checks: `Banner.Title` is "Settings could not be read"; `Banner.Detail` names the settings file; the default store exists at `app\Data\Todo2026.db`; `Banner.Dismiss` removes the banner within 5 seconds; the settings file hash is unchanged.

## Fix made during this plan: the `Theme` smoke scenario
`Theme` failed on every run after the banner change: `PrintWindow` returned an all-black frame (the probe run of the same window was correct). Findings:
- The window itself renders correctly (screenshot checked: nav, empty state, content panel).
- Not caused by timing (a 2.5 s pause did not help), not by the temp-folder copy, and not by monitor placement (the window is maximized before capture).
- Caused by UI Automation access before the capture: the `Find-ByAutomationId` lookup for `Nav.Backlog` in the same run made the next `PrintWindow` return black. A run without that lookup passes 3 of 3.
- Fix: `Theme` captures before any UI Automation call. Root cause in WPF or UI Automation is not identified; this is a workaround, recorded so it can be revisited.

## Assumptions and checks
- **A16 (pack URIs in the test host):** still not holding; the two WPF tests carry `[Ignore]` from 01-03. Launch and Theme smoke scenarios cover the resources at runtime.
- **Tone prohibition:** verified by the wording test over the notices, and by reading each sentence above. Judgment, not a complete proof.

## Decisions (YOLO mode)
- `Notification` is a class (reference identity), not a record, so `Dismiss` removes only the instance it was given.
- `DispatcherUnhandledException` is not covered by an automated test (the plan asks for a grep). It is unverified at runtime; a test would need to raise an exception on the UI thread.
- No spec file changed.

## Pending human checks (not run here)
- Replace `settings.yaml` with `::: not yaml`, start the app: the pastel banner reads calmly, names the file and the problem, says the default Data Path is used, and the circular close button dismisses it (the smoke scenario covers the automation path only).
- The banner's colours and icon on screen, and the hover animation of the close button.
