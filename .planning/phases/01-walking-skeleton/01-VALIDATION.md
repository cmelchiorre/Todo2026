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
| TBD | — | — | APP-01 | — | Start never rewrites the stored ordering | integration (temp LiteDB) | `--filter "FullyQualifiedName~StartupCoordinatorTests\|StoreRoundTripTests"` | ❌ W0 | ⬜ pending |
| TBD | — | — | APP-02 | — | First run creates `settings.yaml` with CreateNew; second run leaves it logically unchanged | unit + smoke | `--filter FullyQualifiedName~FirstRun`; `scripts/smoke-phase1.ps1` | ❌ W0 | ⬜ pending |
| TBD | — | — | APP-03 | T-1-xx settings parse | Invalid settings (garbage, empty, unknown key, blank path, over 64 KB) give a notice, default path, file bytes unchanged | unit | `--filter FullyQualifiedName~SettingsFileTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | APP-04 | T-1-xx path/store | Unavailable matrix reports path + cause; directory snapshot before equals after (no data created) | integration | `--filter FullyQualifiedName~DataStoreUnavailableTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | DASH-01 | — | Backlog/Archive/Settings entries with icon keys and active flag | unit (VM) + XAML scan | `--filter FullyQualifiedName~DashboardViewModelTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | DASH-02 | — | Registry holds Ctrl+1/2/3; KeyBindings parse; commands navigate | unit + Wpf | `--filter "FullyQualifiedName~ActionRegistry\|TestCategory=Wpf"` | ❌ W0 | ⬜ pending |
| TBD | — | — | DASH-04 | — | Unavailable: Backlog/Archive disabled, Settings active, shortcuts inert | unit (VM) + XAML scan | `--filter FullyQualifiedName~DashboardViewModelTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | BKLG-02 | — | `IsEmpty` true for an empty store | unit | `--filter FullyQualifiedName~BacklogPageViewModelTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | STORE-01 | — | Round trip of Item/Tag/BacklogOrder (DateOnly?, whitespace preserved); single `LiteDatabase` instance; no `new LiteDatabase(` outside the opener | integration + source scan | `--filter "FullyQualifiedName~StoreRoundTripTests\|Architecture"` | ❌ W0 | ⬜ pending |
| TBD | — | — | STORE-02 | — | Failing second step in a transaction leaves both collections unchanged | integration | `--filter FullyQualifiedName~TransactionTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | STORE-03 | T-1-xx path | Relative vs absolute resolution; data folder copied elsewhere opens with same data | unit/integration | `--filter FullyQualifiedName~DataPathResolverTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | UI-01 | — | No hardcoded colors/radii/spacing/font sizes in views; token files equal spec values | unit (file scan) | `--filter FullyQualifiedName~DesignTokenTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | UI-02 | — | Spacing multiples of 8 (or 4), radii in range, shadow parameters, 150-200 ms, no `#000000` | unit + manual UAT | `--filter FullyQualifiedName~DesignTokenTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | UI-03 | — | Inter TTFs embedded; type scale 20/16/14/12; GlyphTypeface resolves Inter SemiBold | unit + Wpf + manual | `--filter FullyQualifiedName~FontTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | UI-04 | — | Icon geometries parse, are outline-only and take the foreground color | unit + Wpf | `--filter FullyQualifiedName~IconTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | INTEG-03 | — | csproj `net10.0-windows`, `WinExe`, `UseWPF`, C# 14; publish output contains the runtime and `Todo2026.exe`; exe starts | unit (csproj XML) + script | `--filter FullyQualifiedName~ProjectSettingsTests`; `scripts/smoke-phase1.ps1` | ❌ W0 | ⬜ pending |
| TBD | — | — | (infra) History | — | Depth at least 20, oldest dropped, new push clears redo, failing undo leaves state | unit | `--filter FullyQualifiedName~ChangeHistoryTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | (infra) DI | — | `CompositionRoot.Build` resolves `DashboardViewModel` for Ready and Unavailable with `ValidateOnBuild` | unit | `--filter FullyQualifiedName~CompositionRootTests` | ❌ W0 | ⬜ pending |
| TBD | — | — | (infra) Spec conformance | — | Registered actions are a subset of `ui-ux-specs.md` §2 with identical shortcuts | unit | `--filter FullyQualifiedName~ActionRegistryConformanceTests` | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] .NET 10 SDK installed (`checkpoint:human-action`, needs UAC) and the Smart App Control probe run (hello-world console app, MSTest project, WPF window); the USER decides if anything is blocked
- [ ] `Todo2026.slnx`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `.gitignore` additions
- [ ] `tests/Todo2026.Tests` project (MSTest, `net10.0-windows`, `UseWPF`), `RepoRoot.Find()` helper, temp-folder base class
- [ ] Spike tests that pin research assumptions A5, A6, A8, A9, A10, A13, A16 (convert to permanent tests or delete)
- [ ] Assets: three Inter TTFs + OFL license + README with SHA-256; Heroicons path data for 7 icons + README
- [ ] `scripts/verify.ps1`, `scripts/publish.ps1`, `scripts/smoke-phase1.ps1`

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
