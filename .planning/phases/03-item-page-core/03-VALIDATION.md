---
phase: "3"
slug: "item-page-core"
# status lifecycle: draft (seeded by plan-phase) -> validated (set by validate-phase)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-11-15"
---

# Phase 3 - Validation Strategy

> Per-phase validation contract for feedback sampling during execution. Seeded from the "Validation Architecture" section of `03-RESEARCH.md`; the planner maps plan tasks to the rows below and `validate-phase` audits it after execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | MSTest 4.5.2 (`[TestMethod]`, `[STATestMethod]`), categories `Unit` and `Wpf`, assembly-wide `DoNotParallelize` |
| **Config file** | `tests/Todo2026.Tests/Todo2026.Tests.csproj` (net10.0-windows, UseWPF), `MSTestSettings.cs` |
| **Quick run command** | `dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "TestCategory=Unit"` (add `--filter "FullyQualifiedName~<Class>"` for one class; prefix `export PATH="/c/Program Files/dotnet:$PATH" &&` in Git Bash) |
| **Full suite command** | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` (build with warnings as errors, then every test) |
| **UI smoke (USER-run)** | `scripts/publish.ps1`, then `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario ItemEdit` (new) or `-Scenario All`, hands off the desktop |
| **Estimated runtime** | quick about 10 s, full about 40 s |

---

## Sampling Rate

- **After every task commit:** the quick `Unit` command plus the class filter of the touched area.
- **After every plan wave:** `scripts/verify.ps1`.
- **Before `/gsd-verify-work`:** `verify.ps1` green, `publish.ps1` green, USER-run smoke `-Scenario All` including `ItemEdit`.
- **Max feedback latency:** 60 seconds. Known risk: some WPF tests that depend on desktop focus flake on an in-use desktop (STATE.md); re-run once before treating a focus test as a regression.

---

## Per-Requirement Verification Map

| Requirement | Behavior | Test type | Automated command filter | File exists |
|-------------|----------|-----------|--------------------------|-------------|
| ITEM-01 | Blank/whitespace Title accepted in the draft, Save disabled, Title-required signal visible (D-01) | unit (VM) + in-process view | `ItemPageViewModelTests\|ItemPageViewTests` | VM test rewrite, view test W0 |
| ITEM-02 | Description edit; empty and whitespace valid; Save enabled | unit | same | W0 cases |
| ITEM-07 | Four Priority values; same value is a no-op; Save writes it; Save itself never reorders, Default order afterwards uses it | unit (`ItemEditServiceTests`) + flow | `ItemEditServiceTests\|ItemPageViewModelTests` | W0 |
| ITEM-08 | Set/clear Deadline, same date no-op, independent of Reminder; popup picks and closes; "x" only when set | unit + in-process view | `ItemPageViewModelTests\|ItemPageViewTests` | W0 |
| ITEM-09 | Reminder editor: date required, interval grammar table, one-time vs recurring, clear, same values no-op, cancel; Deadline untouched | unit | `ReminderEditorDialogViewModelTests\|ReminderRulesTests` | W0 |
| ITEM-10 | `NextOccurrenceAfter` table (today = date, interval 1, date+6/+7/+8, before the date, overflow); Refresh only when expired and recurring; draft only until Save | unit | `ReminderRulesTests\|ItemPageViewModelTests` | W0 |
| ITEM-19 | All fields saved in one transaction; LastModifiedDate = injected today; Status, CreatedDate, ArchivedDate and ordering unchanged; Save disabled when unchanged; failed save keeps store, draft and histories and shows the error; **a successful Save empties both histories** (ROADMAP-required test); `Ctrl+S` runs Save and is disabled behind a dialog | unit + flow | `ItemEditServiceTests\|ItemPageViewModelTests\|DashboardViewModelTests` | W0 |
| ITEM-20 | No changes: silent close; changes: Save/Discard/Cancel dialog; Save disabled with the Title-required sentence when blank; Discard leaves the record and LastModifiedDate untouched; Cancel keeps the draft; a failed Save from the dialog stays open; the window close with a dirty draft runs the same flow (D-08); the BACKLOG card shows the saved data after close | unit (dashboard rig) + `MainWindowHost` flow | `UnsavedChangesDialogViewModelTests\|ItemPageFlowTests\|DashboardViewModelTests` | W0 |
| ITEM-21 | Undo/Redo steps for each edit kind; buttons act on the page history even with a text field focused; text-focused `Ctrl+Z` is native only; a new edit clears redo; capacity 50; Save and Close end the history; native undo reset after load, restore and Save | unit + in-process view | `ItemPageViewModelTests\|ItemPageViewTests\|DashboardViewModelTests` | W0 |
| ITEM-22 | Top bar order close, Priority, Deadline, Reminder, Undo, Redo, Save; placeholders instead of labels; full-width column; design tokens only; Tab visits only interactive controls with one indicator | in-process view + `DesignTokenTests` + `TabStopTests` | `ItemPageViewTests\|DesignTokenTests\|TabStopTests\|IconTests` | W0 / existing |
| Registry (UI-06 slice) | New `EditItem` rows equal the spec; `EditItem.Close:Cancel` Esc on its own surface; the window-level id list is updated | unit | `ActionRegistryConformanceTests\|ActionKeyBindingsTests` | exists, edit |

*Status: planner fills task IDs per plan; `validate-phase` sets green/red after execution.*

---

## Wave 0 Requirements

- [ ] `tests/Todo2026.Tests/ReminderRulesTests.cs` - interval grammar and next-occurrence tables (ITEM-09, ITEM-10); no WPF.
- [ ] `tests/Todo2026.Tests/ItemEditServiceTests.cs` - fields, LastModifiedDate, no reorder (ordering snapshot), failure injection (record deleted behind the service), session history cleared (ITEM-19).
- [ ] `tests/Todo2026.Tests/ItemDraftTests.cs` - value equality; `From`/`ApplyTo` leave other fields alone.
- [ ] `tests/Todo2026.Tests/ItemPageViewModelTests.cs` - rewrite (the old tests assert read-only getters).
- [ ] `ReminderEditorDialogViewModelTests.cs`, `UnsavedChangesDialogViewModelTests.cs`.
- [ ] `ItemPageViewTests.cs` (in-process, `Wpf`) and `ItemPageFlowTests.cs` (real composition through `MainWindowHost`: Close/Save/Discard through UI Automation).
- [ ] `Support/BacklogFixture.cs`: `ItemEditService` and `NewItemPage(id)`; `Support/WpfTestHost.cs`: descend into an open `Popup.Child`, helper to open a popup.
- [ ] Edit existing tests: `KeyboardFlowTests`, `CreateItemFlowTests` (`ItemPage.Title` becomes a `TextBox`), `ActionRegistryConformanceTests.ExpectedWindowLevelIds`, `DashboardViewModelTests` proxy tests for `EditItem.Close`, `TabStopTests` (`IsInteractiveControl`, audited states), the `ItemPageViewModel` constructor call sites.
- [ ] Smoke scenario `ItemEdit` appended to `scripts/smoke-phase1.ps1` (real keyboard and mouse, USER-run, sandboxed data).
- [ ] No new framework install.

---

## Manual-Only Verifications

| Behavior | Requirement | Why manual | Test instructions |
|----------|-------------|------------|-------------------|
| Look of the top bar, popups and the restyled Calendar against ui-ux-specs 1.2-1.4 (no saturated colours, one focus ring, no dotted rectangle) | ITEM-22 | Visual judgement | Open an ITEM, tab through the top bar, open each popup |
| Popup placement and click-through on the USER's 200 % dual-monitor setup | ITEM-08 | Depends on the real desktop | Pointer on the primary monitor, open Priority, Deadline and Reminder |
| Real-mouse Calendar behaviour (selection, month navigation, outside click closes) | ITEM-08 | UI Automation cannot prove mouse capture | Use the Deadline popup with the mouse |
| Feel of `Ctrl+Z` inside versus outside a text field | ITEM-21 | Interaction judgement | Edit Title, press `Ctrl+Z` in and out of the field |

---

## Validation Sign-Off

- [ ] All tasks have an `<automated>` verify or a Wave 0 dependency
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency under 60 s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
