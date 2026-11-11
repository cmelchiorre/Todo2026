---
phase: "02"
slug: "backlog-core"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
# audit-milestone §5.5 distinguishes NOT-VALIDATED (draft) from PARTIAL (validated + nyquist_compliant: false) (#2117)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-11-11"
---

# Phase 2 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution. Source: `02-RESEARCH.md` § Validation Architecture.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | MSTest 4.5.2 (`[TestMethod]`, `[STATestMethod]`), categories `Unit` and `Wpf`, assembly-wide `[assembly: DoNotParallelize]` |
| **Config file** | `tests/Todo2026.Tests/Todo2026.Tests.csproj` (UseWPF; `System.IO` must be imported explicitly), `MSTestSettings.cs` |
| **Quick run command** | `dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "TestCategory=Unit"` (add `--filter "FullyQualifiedName~<Class>"` for one class) |
| **Full suite command** | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` (build with warnings as errors, then all tests) |
| **UI smoke** | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/publish.ps1`, then `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/smoke-phase1.ps1 -Scenario <Name>` or `All` (UI Automation against the published exe, interactive desktop) |
| **Estimated runtime** | quick: a few seconds; `verify.ps1`: about 1 minute; smoke: a few minutes |

---

## Sampling Rate

- **After every task commit:** the quick command plus the touched class filter
- **After every plan wave:** `scripts/verify.ps1` (full suite, warnings as errors)
- **Before `/gsd-verify-work`:** `verify.ps1` green, `publish.ps1` green, `smoke-phase1.ps1 -Scenario All` green including the new scenarios
- **Max feedback latency:** about 60 seconds for the full suite

---

## Per-Task Verification Map

Requirement-level map seeded from research. The planner binds each row to task IDs; `validate-phase` fills the Status column.

| Task ID | Plan | Wave | Requirement | Threat Ref | Secure Behavior | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|------------|-----------------|-----------|-------------------|-------------|--------|
| TBD | TBD | TBD | BKLG-01 | — | Cards in persisted order; Status as background; empty areas collapse | unit (VM) + in-process view | `dotnet test … --filter "FullyQualifiedName~BacklogPageViewModelTests\|BacklogCardViewTests"` | ❌ W0 | ⬜ pending |
| TBD | TBD | TBD | BKLG-01 | — | After relaunch the same cards in the same order | smoke `Persistence` | `smoke-phase1.ps1 -Scenario Persistence` | ❌ W0 | ⬜ pending |
| TBD | TBD | TBD | BKLG-03, BKLG-04 | — | Create inserts first, OPEN, Medium, in one transaction; blank Title cannot confirm; Cancel creates nothing | unit | `… --filter "FullyQualifiedName~BacklogServiceTests\|CaptureItemDialogViewModelTests"` | ❌ W0 | ⬜ pending |
| TBD | TBD | TBD | BKLG-03, BKLG-17 | — | Ctrl+N or button, dialog, ITEM PAGE shown, menu gone | smoke `CreateItem` | `smoke-phase1.ps1 -Scenario CreateItem` | ❌ W0 | ⬜ pending |
| TBD | TBD | TBD | BKLG-05 | — | Toggle flips Status, ordering untouched, undoable | unit | `… --filter "FullyQualifiedName~BacklogServiceTests"` | ❌ W0 | ⬜ pending |
| TBD | TBD | TBD | BKLG-06, BKLG-07, STORE-05 | T-2 data loss | Archive sets Status and ArchivedDate; Delete only via the dialog's Delete choice, no other path; Cancel changes nothing; Delete empties history | unit + smoke `ArchiveDelete` + `ArchitectureTests` | `… --filter "FullyQualifiedName~BacklogServiceTests\|BacklogPageViewModelTests\|ArchitectureTests"` | ✅ ArchitectureTests, ❌ rest W0 | ⬜ pending |
| TBD | TBD | TBD | BKLG-09 | — | Five-criteria stable sort with fixed `TimeProvider`; no write when unchanged | unit (table-driven) + smoke `Ordering` | `… --filter "FullyQualifiedName~DefaultOrderingTests"` | ❌ W0 | ⬜ pending |
| TBD | TBD | TBD | BKLG-10 | — | `MoveItem(id, target)` semantics, out-of-range rejected, same index adds no step; slot maths; Esc cancels | unit + in-process view + smoke `Reorder` | `… --filter "FullyQualifiedName~BacklogServiceTests\|InsertionSlotTests\|CardReorderControllerTests"` | ❌ W0 | ⬜ pending |
| TBD | TBD | TBD | BKLG-16 | — | Double-click on the card body opens; on Archive button or grip does not | in-process view | `… --filter "FullyQualifiedName~BacklogCardViewTests"` | ❌ W0 | ⬜ pending |
| TBD | TBD | TBD | BKLG-17 | T-2 shortcut behind dialog | Enter confirms only when valid; Esc cancels; keys suppressed while a dialog is open | unit + in-process view | `… --filter "FullyQualifiedName~ActionKeyBindingsTests\|DialogOverlayTests"` | ✅ ActionKeyBindingsTests, ❌ new W0 | ⬜ pending |
| TBD | TBD | TBD | DASH-03 | — | Menu hidden and Ctrl+1..3 disabled while the ITEM PAGE is open; Close returns | unit + smoke `CreateItem` | `… --filter "FullyQualifiedName~DashboardViewModelTests"` | ✅ file, ❌ new tests | ⬜ pending |
| TBD | TBD | TBD | APP-05, APP-06 | — | Undo/Redo for create, toggle, archive, default order, each move; at least 20 steps; buttons disabled when empty; tooltips; shortcuts on the BACKLOG, ARCHIVE and SETTINGS pages | unit + smoke `UndoRedo` | `… --filter "FullyQualifiedName~BacklogServiceTests\|SessionHistoryCommandsTests\|ChangeHistoryTests"` | ✅ ChangeHistoryTests, ❌ rest W0 | ⬜ pending |
| TBD | TBD | TBD | APP-07 | — | Delete empties the history; history empty at start; not persisted | unit | `… --filter "FullyQualifiedName~BacklogServiceTests"` | ❌ W0 | ⬜ pending |
| TBD | TBD | TBD | APP-08 | T-2 half-applied undo | A failed persist during Undo or Redo leaves the store and the stacks unchanged and shows an error | unit (failure injected by deleting the record behind the service) | `… --filter "FullyQualifiedName~BacklogServiceTests\|SessionHistoryCommandsTests"` | ❌ W0 | ⬜ pending |
| TBD | TBD | TBD | UI-06 (cross-cutting) | — | New registry rows equal the spec, shortcuts parse, surfaces unique | unit | `… --filter "FullyQualifiedName~ActionRegistryConformanceTests"` | ✅ exists, must be updated | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `tests/Todo2026.Tests/Support/WpfTestHost.cs` — dedicated STA dispatcher thread, one `Application` with `Theme.xaml`, `Run(Action)` helper
- [ ] `tests/Todo2026.Tests/Support/FixedTimeProvider.cs` — subclass of `TimeProvider`
- [ ] New test classes: `BacklogServiceTests`, `DefaultOrderingTests`, `InsertionSlotTests`, `CaptureItemDialogViewModelTests`, `ArchiveDeleteDialogViewModelTests`, `DialogHostTests`, `SessionHistoryCommandsTests`, `ItemPageViewModelTests`, `BacklogCardViewTests`, `DialogOverlayTests`, `CardReorderControllerTests`
- [ ] Extend: `ChangeHistoryTests`, `DashboardViewModelTests`, `ActionKeyBindingsTests`, `ActionRegistryConformanceTests` (replace the "three Dashboard actions" assumption), `IconTests` (the key set grows past six), `StoreRoundTripTests` or `TransactionTests` (Delete)
- [ ] Rewrite `BacklogPageViewModelTests` for the new constructor and the observable collection; keep the "empty store creates no ordering document" assertion
- [ ] `scripts/smoke-phase1.ps1` — helpers (invoke, set text via `ValuePattern`, `SendKeys`, element-by-name, `SetProcessDPIAware`, mouse drag) and scenarios `CreateItem`, `ArchiveDelete`, `Ordering`, `Reorder`, `UndoRedo`, `Persistence`
- [ ] Framework install: none (MSTest already in place)

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Layout of the BACKLOG and ARCHIVE pages at 100, 150 and 200 percent scaling, with cards present | BKLG-01 | Visual; the Phase 1 scaling check ran in the Data Path unavailable state | Create several ITEMs, resize to 960x640, repeat at each scale, confirm nothing is clipped |
| Drag feel with about 200 cards: scrolling, drop indicator, ghost | BKLG-10 | Visual and performance feel | Create or seed 200 ITEMs, drag from top to bottom, confirm the list scrolls and the line shows the slot |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 60s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
