---
phase: "1"
slug: "walking-skeleton"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-11-09"
---

# Phase 1 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.
> Source: `01-RESEARCH.md` § Validation Architecture. Task IDs are bound to plans when PLAN.md files are written.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | MSTest 4.5.2 (VSTest runner via `Microsoft.NET.Test.Sdk`; no MTP `global.json` runner block) |
| **Config file** | `tests/Todo2026.Tests/Todo2026.Tests.csproj` (Wave 0 creates it) |
| **Quick run command** | `dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "TestCategory=Unit"` |
| **Full suite command** | `dotnet build Todo2026.slnx -c Debug --nologo; dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo` |
| **Phase gate** | full suite + `dotnet publish` (self-contained, win-x64) + `scripts/smoke-phase1.ps1` + manual UAT checklist |
| **Estimated runtime** | Quick under 30 s; full suite about 2 min |

Categories: `Unit` (pure, no WPF), `Wpf` (uses `[STATestMethod]`), `Smoke` (PowerShell script, not MSTest). Tests use temp folders only; nothing writes to the real `%APPDATA%` or `AppContext.BaseDirectory\Data`.

---

## Sampling Rate

- **After every task commit:** build Debug and run the quick command
- **After every plan wave:** run the full suite (includes the `Wpf` category)
- **Before `/gsd-verify-work`:** full suite green, publish succeeds, smoke script green, manual UAT done
- **Max feedback latency:** 30 seconds (quick run)

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Threat Ref | Secure Behavior | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|------------|-----------------|-----------|-------------------|-------------|--------|
| 01-02-T2, 01-04-T1 | 01-02, 01-04 | 2, 3 | APP-01 | T-1-19 | Start never rewrites the stored ordering; persisted ITEMs listed in stored order | integration (temp LiteDB) | `--filter "FullyQualifiedName~StartupCoordinatorTests\|StoreRoundTripTests"` | ❌ W0 | ⬜ pending |
| 01-02-T1 | 01-02 | 2 | APP-02 | T-1-09 | First run creates `settings.yaml` with CreateNew; second run leaves it logically unchanged | unit + smoke | `--filter FullyQualifiedName~FirstRun`; `scripts/smoke-phase1.ps1 -Scenario FirstRun` / `SecondRun` | ❌ W0 | ⬜ pending |
| 01-06-T1, 01-06-T2 (core guard 01-02-T2) | 01-06 | 4 | APP-03 | T-1-05, T-1-24, T-1-25 | Invalid settings (garbage, empty, unknown key, blank path, over 64 KB) give a notice, default path, file bytes unchanged | unit + smoke | `--filter FullyQualifiedName~SettingsFileTests`; `-Scenario InvalidSettings` | ❌ W0 | ⬜ pending |
| 01-07-T1, 01-07-T2 | 01-07 | 5 | APP-04 | T-1-08, T-1-28, T-1-29, T-1-30 | Unavailable matrix reports path + cause; directory snapshot before equals after (no data created) | integration + smoke | `--filter FullyQualifiedName~DataStoreUnavailableTests`; `-Scenario Unavailable` | ❌ W0 | ⬜ pending |
| 01-05-T1, 01-05-T2 | 01-05 | 3 | DASH-01 | — | Backlog/Archive/Settings entries with icon keys and exactly one active entry | unit (VM) + XAML scan + smoke | `--filter FullyQualifiedName~DashboardViewModelTests`; `-Scenario Navigation` | ❌ W0 | ⬜ pending |
| 01-05-T1, 01-05-T2 | 01-05 | 3 | DASH-02 | T-1-22 | Registry holds Ctrl+1/2/3; KeyBindings parse; commands navigate | unit + Wpf | `--filter "FullyQualifiedName~ActionRegistry\|TestCategory=Wpf"` | ❌ W0 | ⬜ pending |
| 01-05-T1, 01-07-T1 | 01-05, 01-07 | 3, 5 | DASH-04 | T-1-20 | Unavailable: Backlog/Archive disabled, Settings active, shortcuts inert | unit (composition) + XAML scan + smoke UIA | `--filter FullyQualifiedName~CompositionRootTests`; `-Scenario Unavailable` | ❌ W0 | ⬜ pending |
| 01-02-T1, 01-04-T1 | 01-02, 01-04 | 2, 3 | BKLG-02 | — | `IsEmpty` true for an empty store; one ITEM hides the empty state | unit | `--filter FullyQualifiedName~BacklogPageViewModelTests` | ❌ W0 | ⬜ pending |
| 01-02-T1, 01-04-T1, 01-04-T2 | 01-02, 01-04 | 2, 3 | STORE-01 | T-1-06, T-1-16, T-1-17 | Round trip of Item/Tag/BacklogOrder (DateOnly?, whitespace preserved); single `LiteDatabase` instance; only `StoreFile` constructs the database | integration + source scan | `--filter "FullyQualifiedName~StoreRoundTripTests\|Architecture"` | ❌ W0 | ⬜ pending |
| 01-04-T2 (startup side 01-07-T2) | 01-04, 01-07 | 3, 5 | STORE-02 | T-1-15 | Failing step in a transaction leaves items, tags and ordering unchanged, also after reopen | integration | `--filter FullyQualifiedName~TransactionTests` | ❌ W0 | ⬜ pending |
| 01-02-T2 | 01-02 | 2 | STORE-03 | T-1-07 | Relative vs absolute resolution; data folder copied elsewhere opens with same data | unit/integration | `--filter FullyQualifiedName~DataPathResolverTests` | ❌ W0 | ⬜ pending |
| 01-03-T2 | 01-03 | 2 | UI-01 | T-1-13 | No hardcoded colors/radii/spacing/font sizes in views; token values equal spec values; all keys resolve | unit (file scan) | `--filter FullyQualifiedName~DesignTokenTests` | ❌ W0 | ⬜ pending |
| 01-03-T2, 01-05-T2 | 01-03, 01-05 | 2, 3 | UI-02 | — | Spacing multiples of 8 (or 4), radii in range, shadow parameters, 150-200 ms, no `#000000`; themed window pixel | unit + smoke + manual UAT | `--filter FullyQualifiedName~DesignTokenTests`; `-Scenario Theme` | ❌ W0 | ⬜ pending |
| 01-03-T1 | 01-03 | 2 | UI-03 | — | Inter TTFs embedded; type scale 20/16/14/12; GlyphTypeface resolves Inter at the title weight | unit + Wpf + manual | `--filter FullyQualifiedName~FontTests` | ❌ W0 | ⬜ pending |
| 01-03-T3 | 01-03 | 2 | UI-04 | T-1-12 | Icon geometries parse, are outline-only and take the foreground color | unit + Wpf | `--filter FullyQualifiedName~IconTests` | ❌ W0 | ⬜ pending |
| 01-01-T2, 01-01-T3, 01-07-T3 | 01-01, 01-07 | 1, 5 | INTEG-03 | T-1-01, T-1-02, T-1-04 | csproj `net10.0-windows`, `WinExe`, `UseWPF`, C# 14; publish output contains the runtime and `Todo2026.exe`; exe starts | unit (csproj XML) + script | `--filter FullyQualifiedName~ProjectSettingsTests`; `scripts/publish.ps1`; `scripts/smoke-phase1.ps1 -Scenario All` | ❌ W0 | ⬜ pending |
| 01-04-T3 | 01-04 | 3 | (infra) History | T-1-18 | Depth at least 20, oldest dropped, new push clears redo, failing undo leaves state | unit | `--filter FullyQualifiedName~ChangeHistoryTests` | ❌ W0 | ⬜ pending |
| 01-02-T1, 01-05-T1, 01-07-T1 | 01-02, 01-05, 01-07 | 2, 3, 5 | (infra) DI | T-1-23 | `CompositionRoot.Build` resolves `DashboardViewModel` for Ready and Unavailable with `ValidateOnBuild` | unit | `--filter FullyQualifiedName~CompositionRootTests` | ❌ W0 | ⬜ pending |
| 01-05-T1 | 01-05 | 3 | (infra) Spec conformance | T-1-22 | Registered actions are a subset of `ui-ux-specs.md` §2 with identical shortcuts | unit | `--filter FullyQualifiedName~ActionRegistryConformanceTests` | ❌ W0 | ⬜ pending |
| 01-07-T2 | 01-07 | 5 | (prohibitions) Safety | T-1-31 | No permission/attribute APIs in src/, manifest asInvoker, no fallback store anywhere | unit (source scan + snapshots) | `--filter FullyQualifiedName~SafetyScanTests` | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

Bound to plans: wave 1 is plan 01-01 (there is no separate "Wave 0" plan; its items are listed with their owners).

- [ ] .NET 10 SDK installed (`checkpoint:human-action`, needs UAC) and the Smart App Control probe run (hello-world console app, MSTest project, WPF window, local .ps1); the USER decides if anything is blocked: plan 01-01 Tasks 1-2
- [ ] `Todo2026.slnx`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `.gitignore` additions: plan 01-01 Tasks 2-3
- [ ] `tests/Todo2026.Tests` project (MSTest, `net10.0-windows`, `UseWPF`), `RepoRoot.Find()` helper, `TempFolder` helper: plan 01-01 Tasks 2-3 (`DirectorySnapshot` in plan 01-07)
- [ ] Assumption pins as permanent tests (no throwaway spikes): A10 and A13 in plan 01-02 Task 2; A5, A6 and A16 in plan 01-03; A8, A11 and A12 in plan 01-04; A4 in plan 01-05; A9 in plan 01-07; A1 and A17 in plan 01-01
- [ ] Assets: three Inter TTFs + OFL license + README with SHA-256 (plan 01-03 Task 1); Heroicons path data for 6 icons + README (plan 01-03 Task 3; `information-circle` dropped, Phase 1 has error notices only)
- [ ] `scripts/verify.ps1`, `scripts/publish.ps1`, `scripts/smoke-phase1.ps1` (plan 01-01; scenarios added by plans 01-02, 01-05, 01-06, 01-07)

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Soft-modern look, Inter glyphs visible (not Segoe UI), accent-highlighted active nav, muted disabled nav | UI-02, UI-03, DASH-01, DASH-04 | Visual judgement | Launch the published exe; point settings at a missing folder to see the disabled state |
| Error banner readable and dismissible | APP-03, APP-04 | Visual judgement | Start with an invalid `settings.yaml` |
| Per-monitor DPI sharpness | UI-02 | Needs two monitors | Drag the window between monitors with different scaling |
| `Ctrl+1/2/3` in the real window | DASH-02 | Real keyboard focus | Press the shortcuts on each page |
| Data Path shown on SETTINGS PAGE | APP-01 | Visual | Open the SETTINGS PAGE |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 30s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
