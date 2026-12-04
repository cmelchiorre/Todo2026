---
phase: "6"
slug: "archive-settings-completion"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
# audit-milestone §5.5 distinguishes NOT-VALIDATED (draft) from PARTIAL (validated + nyquist_compliant: false) (#2117)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-11-27"
---

# Phase 6 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.
> Source: `06-RESEARCH.md` § Validation Architecture.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | MSTest 4.5.2 (`[TestClass]`, `[TestMethod, TestCategory("Unit")]`); WPF tests via `WpfTestHost` / `MainWindowHost` |
| **Config file** | `tests/Todo2026.Tests/Todo2026.Tests.csproj`, `tests/Todo2026.Tests/MSTestSettings.cs` |
| **Quick run command** | `export PATH="/c/Program Files/dotnet:$PATH" && dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName~<Area>"` |
| **Full suite command** | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` |
| **Publish check** | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/publish.ps1` (asserts the expected published files) |
| **Real-input smoke** | `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario <Name>` or `All` (USER hands-off at phase end) |
| **Estimated runtime** | quick run ~30–90 s; full suite ~6–10 min (last green: 1820 passed / 0 failed / 2 ignored) |

---

## Sampling Rate

- **After every task commit:** Run the quick run command with the task's area filter.
- **After every plan wave:** Run `scripts/verify.ps1` (rerun once on a known WPF focus flake before treating it as a failure, as in Phase 5).
- **Before `/gsd-verify-work`:** Full suite green, `scripts/publish.ps1` green, USER hands-off `smoke-phase1.ps1 -Scenario All`.
- **Max feedback latency:** 90 seconds for the quick run.

---

## Requirement → Test Map

| Req ID | Behavior | Test Type | Automated Command (filter) | File Exists |
|--------|----------|-----------|----------------------------|-------------|
| ARCH-01 | Ordering ArchivedDate desc, CreatedDate desc, deterministic; empty state; virtualized list | unit (Core) + WPF view | `~ArchiveServiceTests`, `~ArchivePageViewTests` | ❌ W0 |
| ARCH-02 | Viewing mode: modifying commands disabled, Title/Description read-only, Open LINK works, Close returns to a fresh ARCHIVE without asking | WPF VM + view | `~ItemPageViewingTests` | ❌ W0 |
| ARCH-03 | Reopen transaction (status, dates, first in ordering, TAGs re-created with unused colors); Undo asks and restores exactly; Redo same colors; Cancel changes nothing | unit (Core) + VM | `~ArchiveReopenTests`, `~ArchivePageViewModelTests` | ❌ W0 |
| ARCH-04 | TAG AND + fuzzy text, both sorts and tie-breaks, Relevance enablement, suggestions include archived names, reset on re-entry | unit (Core) + VM | `~ArchiveFilterTests`, `~ArchivePageFilterTests` | ❌ W0 |
| ARCH-05 | Range count, invalid range disables Export, suggested file name, Save As cancel writes nothing, overwrite keeps the old file on failure | VM with faked file dialog + temp folders | `~ExportDialogViewModelTests`, `~ArchiveExportFlowTests` | ❌ W0 |
| ARCH-06 | JSON shape/fields/escaping; walker blocks + runs + inheritance; html escaping; DOCX valid (`OpenXmlValidator` 0 errors), one heading per ITEM, formatting, hyperlinks only for http/https/mailto, invalid XML chars stripped | unit | `~ContentsWalkerTests`, `~JsonArchiveWriterTests`, `~DocxArchiveWriterTests` | ❌ W0 |
| ARCH-07 | Delete only after a successful write; one transaction; histories emptied; managed files: shared ones kept, three-choice dialog, leftovers notice; DOCX warning shown | unit + VM | `~ArchiveExportDeleteTests`; update `~ArchitectureTests` | ❌ W0 |
| ARCH-08 | Archive card and read-only page show the neutral (`Color.Pastel.Lavender`, ui-ux-specs §1.2) badge for a missing TAG; Edit/Delete TAG leave archived ITEMs alone | WPF rendering + Core | `~TagBadgeRenderingTests` (extend), `~TagServiceTests` (extend) | ✅ extend |
| SETT-02 | Move copies the db (+ `-log.db`) and Files, verifies, writes settings, deletes old; a failure at each step rolls back (locked file via `FileShare.None`, injected copy failure, settings write failure) | integration (temp folders, real LiteDB) | `~DataPathMoverTests` | ❌ W0 |
| SETT-03 | 2a invalid/uncreatable/unwritable, 2b same/inside (case, trailing `\`), 2c db/log/Files present, parent allowed, unrelated files ignored, created folder removed on cancel | unit (Core) | `~DataPathChangeTests` | ❌ W0 |
| SETT-04 | Unavailable → switch to an empty/new/populated folder; reload makes Backlog/Archive usable, SETTINGS active; unreadable new store → 7a with the new path kept | WPF integration (App reloader) | `~DataPathReloadTests` | ❌ W0 |
| UI-06 | Every use-case action has a spec row; every spec row has an `ActionRegistry` definition with identical shortcuts and label | unit (spec parse) | `~ActionRegistryConformanceTests` (extend) | ✅ extend |
| UI-07 | Tab cycles of ARCHIVE, read-only ITEM PAGE, export/busy/move dialogs visit only interactive controls (cards admitted per D-08 / C-2); keyboard paths for OpenItem, OpenEditItem, Reopen, Export, SortBy, ChangeDataPath, Contents color popups | WPF + smoke | `~TabStopTests`, `~KeyboardFlowTests` (extend); smoke `-Scenario Archive`, `Export`, `DataPath`, `KeyboardAudit` | ✅ extend / ❌ new scenarios |

---

## Per-Task Verification Map

Filled by the planner in each PLAN.md (`<verify><automated>` + `<fails_when>` per task) and mirrored here during execution.

| Task ID | Plan | Wave | Requirement | Threat Ref | Secure Behavior | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|------------|-----------------|-----------|-------------------|-------------|--------|

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `tests/Todo2026.Tests/ArchiveServiceTests.cs`, `ArchiveReopenTests.cs`, `ArchiveFilterTests.cs` — Core behavior (ARCH-01/03/04)
- [ ] `ContentsWalkerTests.cs`, `JsonArchiveWriterTests.cs`, `DocxArchiveWriterTests.cs` — walker inputs from `Support/ContentsCorpus.cs` (ARCH-06)
- [ ] `ItemPageViewingTests.cs`, `ArchivePageViewModelTests.cs`, `ArchivePageViewTests.cs`, `ExportDialogViewModelTests.cs`, `ArchiveExportFlowTests.cs`, `ArchiveExportDeleteTests.cs`
- [ ] `DataPathChangeTests.cs`, `DataPathMoverTests.cs`, `DataPathReloadTests.cs` — use `Support/TempFolder.cs`, `Support/StoreHelpers.cs`, `Support/DirectorySnapshot.cs`
- [ ] A fake for the file dialogs (pattern of `Support/FakeShell.cs`)
- [ ] Extend `ProjectSettingsTests` (new package pins), `ArchitectureTests` (deletion paths), `ActionRegistryConformanceTests`, `TabStopTests` (new states; card Tab stop per C-2)
- [ ] Smoke scenarios in `scripts/smoke-phase1.ps1`: Archive, Export, DataPath (sandbox `APPDATA`), KeyboardAudit

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Exported DOCX opens in Word without "unreadable content" and looks right (headings, colors, links) | ARCH-06 | Word rendering is outside the test host; `OpenXmlValidator` covers schema validity only | Export a range with formatted Contents and links to DOCX, open it in Word, check one section per ITEM |
| Data Path move across drives | SETT-02 | Only C: exists on the dev machine; the code path is the same (always copy) | Optional: move the Data Path to a USB stick and back |
| Full keyboard audit with real input | UI-07 | Real focus/foreground behavior; UIA lazy exposure | USER hands-off `smoke-phase1.ps1 -Scenario All` at phase end |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 90s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
