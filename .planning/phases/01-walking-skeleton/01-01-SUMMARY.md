# 01-01 Summary: Solution scaffold, build policy, and tracer publish

**Status:** Complete. All three tasks done and verified on this machine.

## Task results

### Task 1: .NET 10 SDK (checkpoint:human-action)
- Installed system-wide. Verified from Git Bash by absolute path.
- SDK: `10.0.403` (`C:\Program Files\dotnet\sdk`)
- Runtime: `Microsoft.WindowsDesktop.App 10.0.14`
- Installed by the USER via winget (the UAC prompt was approved by the USER).

### Task 2: Scaffold and tracer (commit `a6a36f9`)
- Three-project layout: `Todo2026.Core` (net10.0), `Todo2026.App` (net10.0-windows, WinExe, WPF), `Todo2026.Tests` (MSTest).
- Central package pins in `Directory.Packages.props`: CommunityToolkit.Mvvm 8.4.2, Microsoft.Extensions.DependencyInjection 10.0.14, LiteDB 5.0.21, YamlDotNet 18.1.0, MSTest 4.5.2.
- `app.manifest`: `asInvoker`, `PerMonitorV2` DPI awareness.
- `scripts/publish.ps1`: self-contained publish to `artifacts/publish/win-x64`. Result: `PUBLISH PASSED`.
- `scripts/smoke-phase1.ps1 -Scenario Launch`: `PASS Launch`, `SMOKE PASSED`.

### Smart App Control probe (A17, Pitfall 1)
- The SAC block on the rebuilt test assembly (0x800711C7) was seen during the earlier run.
- The USER chose option (a): turned Smart App Control off. Registry check: `VerifiedAndReputablePolicyState = 0`.
- Probe results on the final build: `.temp/sac-probe/console` printed `Hello, World!`, and `probe.ps1` printed `ps-ok`.
- Consequence: SAC is off on this machine. It cannot be turned back on without resetting Windows, per the plan.

### Task 3: Build policy, verify gate, support code, README
- `Directory.Build.props`: `TreatWarningsAsErrors`, `NU1900` excluded from warnings-as-errors (offline vulnerability feed), `EnforceCodeStyleInBuild`, `AnalysisLevel latest-recommended`, `NuGetAudit` mode `all`.
- `.editorconfig` added, with a single rule downgrade (CA1707 under `tests/**`, with a `# reason:` comment).
- `scripts/verify.ps1`: build and full test suite. Result: `VERIFY PASSED`.
- `TempFolder.cs` test helper added.
- `ProjectSettingsTests`: 7 tests, all passing.
- `README.md` added.
- One build error was fixed during this task: CA1861 (constant array literal in a test). Fixed by hoisting it to a static readonly field. No warnings were suppressed.

## Verification at the end of this plan
- `scripts/verify.ps1`: `VERIFY PASSED`, 7 of 7 tests passed, 0 warnings, 0 errors.
- `scripts/publish.ps1`: `PUBLISH PASSED`.
- `scripts/smoke-phase1.ps1 -Scenario Launch`: `SMOKE PASSED`.

## Decisions
- The USER chose SAC option (a), turn SAC off. Recorded here because the USER made it.
- `NU1900` is excluded from warnings-as-errors because the vulnerability feed is unreachable offline. `NU1901`-`NU1904` remain errors.
- No spec change is proposed by this plan. The SAC finding is an environment constraint and is a candidate for a note in `architectural-decisions.md`; that needs the USER's confirmation before it is recorded.

## Deviations
- None from the plan's content. The Task 2 blocker was resolved by the USER's SAC decision, then the blocked test was re-run and passed.
