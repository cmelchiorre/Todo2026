---
phase: "5"
slug: "links-windows-integration"
# status lifecycle: draft (seeded by plan-phase) -> validated (set by validate-phase §6)
# audit-milestone §5.5 distinguishes NOT-VALIDATED (draft) from PARTIAL (validated + nyquist_compliant: false) (#2117)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-11-23"
---

# Phase 5 - Validation Strategy

> Per-phase validation contract for feedback sampling during execution. Seeded from the "Validation Architecture" section of `05-RESEARCH.md`; the per-task map is filled in with the real task IDs once the plans exist.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | MSTest 4.5.2 on `net10.0-windows`; categories `Unit` (no WPF) and `Wpf` (through `WpfTestHost.Run`); store tests on a real LiteDB through `BacklogFixture` |
| **Config file** | `tests/Todo2026.Tests/Todo2026.Tests.csproj` |
| **Quick run command** | `export PATH="/c/Program Files/dotnet:$PATH" && dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName~<classes of the touched area>"` |
| **Full suite command** | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` (expects `VERIFY PASSED`; baseline 1123 passed, 2 skipped); then `scripts/publish.ps1`; then the USER's hands-off `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All` |
| **Estimated runtime** | quick 10-30 s, full about 60 s, smoke `All` about 10 min |

Known flake class on a live desktop (STATE.md): some WPF tests depend on real focus; run on an idle desktop.

---

## Sampling Rate

- **After every task commit:** the quick filter for the touched area
- **After every plan wave:** `scripts/verify.ps1`
- **Before `/gsd-verify-work`:** `verify.ps1` and `publish.ps1` green, the USER's smoke `All` run passed (D-16), UAT done
- **Max feedback latency:** about 60 seconds

---

## Per-Task Verification Map

Filled in by the planner (one row per task). Requirement coverage the plans must provide:

| Requirement | Behavior | Test Type | Automated check | Real-world check |
|-------------|----------|-----------|-----------------|------------------|
| ITEM-11 | Caption and Target required, duplicates allowed, append at end, step name "Add LINK" | unit (`LinkRules`, `LinkList`, `ItemDraft`), WPF (dialog, view model) | filter `LinkList|LinkDialog` | - |
| ITEM-12 | One file, folder, URL or email accepted; several or unsupported rejected with a notice; `.url` virtual file is not an email; DragOver effects (D-18) | unit with the fake `IDataObject`, WPF with a `DataObject` | filter `DropReader|LinksDrop` | smoke helper drop (optional), UAT: Explorer, browser |
| ITEM-13 | `.eml` created at Confirm only, under `Files\YYYY\MM`, relative target; Cancel leaves nothing; converter on real and synthetic `.msg` | unit (temp folder, committed fixtures with provenance) | filter `MsgEml|ManagedFileStore` | UAT: new-Outlook logger (optional); classic Outlook unverified |
| ITEM-14 | `.docx` has the 3 parts with compat setting 15; association pre-check abort leaves nothing; launch failure deletes the file; page history emptied | unit + WPF with fake launcher | filter `Docx|CreateFile` | UAT: opens in Word without Compatibility Mode |
| ITEM-15, 16, 17 | Edit keeps position; Remove asks 2 or 3 choices, staged deletion; reorder, Esc, equal drop is no change | WPF (view models, scripted pointer as in `TagReorderControllerTests`), smoke | filter `LinkReorder|LinkRemove` | smoke `Links`: real grip drag and Esc |
| ITEM-18, INTEG-01 | Classification table; refused schemes and paths; alternate flows 2a, 3a, 3b, 3c, 3d; nothing launched on refusal; no hardcoded application | unit with fake `ITargetLauncher` and `IFileAssociation`, a scan test for `explorer.exe` and `winword` strings | filter `TargetClassifier|TargetOpener` | UAT: URL, folder, file really open; unhandled extension shows a notice, not Open-with |
| D-03 (Ctrl+Click) | Hit test, handled Ctrl+Click keeps the caret, cursor state, read-only plain click opens | WPF with constructed events | filter `ContentsEditorLink` | smoke or UAT: hand cursor, tooltip |
| ITEM-19 | Save writes Links in one transaction, then deletes staged files; a failed Save deletes none; a delete failure is reported and the save stands | unit (temp folder, locked file) | filter `ItemEditService|SaveFiles` | - |
| ITEM-20 | Close and Discard delete created files, leftovers reported | WPF + unit | filter `ItemPageClose` | - |
| BKLG-08 | Three-choice dialog, record first then files, leftovers reported, one `DeletePermanently(` call site | WPF + architecture tests | filter `ArchiveDeleteFlow|ArchitectureTests` | - |
| INTEG-02 | FileDrop string array handled | unit (fake) | as ITEM-12 | smoke helper (real) |
| D-15 | Attribute-value allowlist; Phase 4 corpus still passes; the auditor's probes rejected; Save validates Contents | unit | filter `ContentsXaml|ItemEditService` | - |
| Registry | Six new rows match the spec table | unit | `ActionRegistryConformanceTests`, `Phase4ActionRowsTests` pattern | - |

*Status: pending until executed.*

---

## Wave 0 Requirements

- [ ] `tests/Todo2026.Tests/Support/FakeDataObject.cs` and fakes for `ITargetLauncher`, `IFileAssociation`, `IManagedFileStore` failures
- [ ] `.msg` fixtures committed with a provenance README (URL, commit, SHA-256, licence); the code-page registration is proven through a real sample
- [ ] Drop-format logger script under `scripts/` (not shipped), from the research probe
- [ ] Smoke scenario `Links` in `scripts/smoke-phase1.ps1`

---

## Manual-Only Verifications (UAT, collected at the end of the phase)

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Real drops from Explorer (file, folder) and from a browser (URL) | ITEM-12, INTEG-02 | OLE drags from other applications cannot be scripted reliably | drag each onto the Links control, confirm the dialog, check the LINK |
| Real classic-Outlook drag | ITEM-13 | No Outlook license on the machine: **unverified, stated in the summary** | not testable here |
| New-Outlook drag, format log (optional) | ITEM-13 | The new Outlook is installed and needs only a free account | run the logger from the research, drag a mail, send the log |
| "New document" opens in Word without Compatibility Mode | ITEM-14 | Needs the real application | click New document, read the Word title bar |
| Click opens a URL, a folder and a file; an unhandled extension shows a notice | ITEM-18 | Launches real applications | one LINK of each kind |
| Hand cursor and tooltip on Ctrl+Click, look and feel of the Links control | D-03, ITEM-11 | Visual | hold Ctrl over an embedded link; inspect the list |

---

## Validation Sign-Off

- [ ] All tasks have an automated verify or a Wave 0 dependency
- [ ] Sampling continuity: no 3 consecutive tasks without an automated check
- [ ] Wave 0 covers all missing references
- [ ] `nyquist_compliant: true` set after the audit
