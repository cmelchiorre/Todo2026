---
gsd_state_version: "1.0"
current_phase: 02
current_phase_name: Backlog Core
status: executing
stopped_at: "All 15 plans of Phase 2 executed (02-15 fixed the dotted focus rectangle found in the USER visual check; 447 tests pass). Waiting for the USER to repeat Check 1 step 3 (Tab through the BACKLOG) and to confirm the proposed ui-ux-specs 1.18 sentence; then re-run the verifier (stale after 02-15) and complete the phase."
last_updated: "2026-11-15T11:51:20.220Z"
last_activity: 2026-11-15
last_activity_desc: Phase 02 execution started
state_head: 23f6d393a9f64988b79ab00ba7ae1a10b329d75f
progress:
  total_phases: 6
  completed_phases: 1
  total_plans: 15
  completed_plans: 15
  percent: 31
---

# Project State

## Project Reference

See: .planning/PROJECT.md (updated 2026-11-11)

**Core value:** An ITEM is only useful if it connects to the rest of the USER's work: files, folders, web pages and emails (Outlook) can be attached as links by drag and drop and opened with one click.
**Current focus:** Phase 02 — Backlog Core

## Current Position

Phase: 02 (Backlog Core) — EXECUTING
Plan: 15 of 15 (all executed; verification pending the USER's repeat of one visual check)
Status: Executing Phase 02
Last activity: 2026-11-15 — Phase 02 execution started

Progress: [███░░░░░░░] 31%

## Performance Metrics

**Velocity:**
- Total plans completed: 7
- Average duration: - min
- Total execution time: 0.0 hours

**By Phase:**

| Phase | Plans | Total | Avg/Plan |
|-------|-------|-------|----------|
| 01 | 7 | - | - |

**Recent Trend:**
- Last 5 plans: -
- Trend: -

*Updated after each plan completion*

## Accumulated Context

### Decisions

Decisions are logged in PROJECT.md Key Decisions table.
Recent decisions affecting current work:

- [Roadmap]: Vertical MVP, 6 phases; Phase 1 is a thin walking skeleton (DI root, design system, DASHBOARD, settings.yaml/Data Path, LiteDB, Start APPLICATION, session-history infrastructure)
- [Roadmap]: APP-05..08 (Undo/Redo) are owned by Phase 2, where the first undoable changes exist; later phases wire their own history steps/clauses (see ROADMAP.md Cross-Cutting Conventions)
- [Roadmap]: UI-06/UI-07 (Action Registry, keyboard access) are owned by Phase 6 as the end-to-end conformance check; the mechanism is built in Phase 1
- [Roadmap]: Phase 2 includes a minimal ITEM PAGE host (navigation target for Create/Open); full editing lands in Phase 3
- [Phase 1]: A store that fails to read at startup (damaged, foreign, newer, malformed record, locked) degrades to the Data Path unavailable flow: SETTINGS active, BACKLOG and ARCHIVE disabled, nothing written, lock released (commit a05a43c)
- [Phase 1]: Startup creates a Data Path folder only in a first run or with unusable settings; a vanished configured folder is never recreated (DC-07)
- [Phase 1]: Smart App Control is off on the development machine (USER decision, plan 01-01)
- [Phase 2, gaps]: The wave-post UI safety gate (`workflow.ui_safety_gate`) blocks because Phase 02 has no UI-SPEC.md; decided 2026-11-15 (delegated to the assistant by the USER) to acknowledge it per run and NOT change the config: `.specs/ui-ux-specs.md` is the normative UI contract and a second UI-SPEC.md would duplicate it. Revisit if a phase introduces UI the specs do not describe.

### Pending Todos

None yet.

### Blockers/Concerns

- [Spec] `ui-ux-specs.md` §1.11 lists the editable ITEM PAGE top bar as "close, Priority, Deadline, Reminder, Undo, Save" (no Redo), while §2.1 puts Redo next to Undo on every page where a history applies and REQUIREMENTS ITEM-22 includes Redo. Raise as a decision request before Phase 3 planning; ROADMAP follows ITEM-22 (with Redo).
- [Phase 1] Until Change Data Path ships in Phase 6, the SETTINGS PAGE only displays the Data Path; recovery from an unavailable Data Path (APP-04) is by fixing the folder/drive and restarting the app.
- [Phase 1, open, non-blocking] Review warnings WR-03..WR-05 (01-REVIEW.md). WR-02 / security threat T-1-26 (raw `Exception.Message` in the unhandled-UI-exception notice, `App.xaml.cs`) was accepted as a risk by the USER on 2026-11-11 (01-SECURITY.md AR-4); it can still be fixed later, but a change to covered files makes the Phase 1 verification report stale.
- [Phase 1, hardening candidates] 01-SECURITY.md Auditor Notes W1 (device-path prefixes `//./`, `\\./`, `//?/`, `\??\` pass the validator) and W2 (folder creation does not also require the default stored path in the first-run race).
- [Phase 1] `01-VALIDATION.md` is still `draft`: the Nyquist audit (`/gsd-validate-phase 1`) was not completed, and `/gsd-ui-review 1` was not run (no UI-SPEC.md). Both are advisory.
- [Phase 1, observation] The default stored Data Path `Data` is relative and resolves against the executable's folder, while `settings.yaml` lives in `%APPDATA%`. A different build folder (Debug vs publish) with the same settings file shows "Data Path unavailable" (by design, DC-07). Decide whether that is acceptable or a spec question.
- [Phase 1] Scaling check (UAT 8) ran in the unavailable state: the menu and Settings page were checked at 100/150/200%, the Backlog and Archive pages were not.
- [Phase 2, product, open] On the USER's machine (primary 2560x1600 at 200%, secondary 4K at 200% placed to its right) the app's first window is created at DPI 96 and oversized (5120x3200 physical, partly off-screen) when the mouse pointer is on the secondary monitor at launch; with the pointer on the primary it opens normally (DPI 192, 2560x1600). Found by the plan 02-14 smoke (a real click landed outside every monitor); the smoke harness now launches with the pointer on the primary monitor. Product fix not made in the gap run (outside its plans, would stale the verification): candidates are clamping/re-centering the window on its monitor's work area after Loaded and handling the initial WM_DPICHANGED; decide in Phase 6 polish or as a gap plan. WindowStartupLocation is CenterScreen, 1280x800 DIPs, which is the exact size of that primary monitor.
- [Phase 2, review, deferred to Phase 6 hardening] WR-06 (menu `IsActive` two-way binding flips the highlight when the page factory throws on a store failure, DashboardViewModel.cs:222-257), IN-06 (unguarded `OpenItem` from a card and `CloseItemPage`), IN-07 (`ChangeHistory.Changed` subscribers not isolated). IN-04 stays open: unit tests for the drag are synthetic, the real drag is covered by the 02-14 smoke (not part of verify.ps1). Security note N1 (02-SECURITY.md): `StoreFailure.Describe` and `SettingsFile` show raw exception messages, same class as the accepted Phase 1 risk AR-4.
- [Phase 2, tests, open] Some WPF tests that depend on real keyboard focus or foreground state flake when `scripts/verify.ps1` runs on a live, in-use desktop (seen: DoubleClickOnTheBody_OpensTheItem, UndoOfACreatedItem_AsksFirst_EscKeepsIt_ConfirmRemovesIt, Focus_ReturnsToNewItem_AfterTwoOpenCancelRounds, ANewDialogOpenedBeforeTheRestore_KeepsItsInitialFocus; 3 of 6 runs failed during the Nyquist audit while the desktop was in use; all green on idle runs: 443/0 failed). Not a product defect as far as known. Candidates: make those tests independent of OS foreground state (explicit window activation, no reliance on the real pointer) or tag them for an idle-desktop run; schedule in Phase 6 hardening.
- [Phase 4] Heaviest phase (17 requirements: tag bar, rich-text editor, TAG CRUD, fuzzy scorer, filter). If planning shows it is too large, split it with `/gsd-phase --insert` rather than compressing.
- [Phase 5/6] Libraries not fixed by the specs: Outlook email conversion (Phase 5) and DOCX generation (Phase 6). Choose during planning, then record in `architectural-decisions.md` after the USER confirms.

## Deferred Items

Items acknowledged and deferred at milestone close, most recent first:

| Category | Item | Status | Deferred At | Milestone |
|----------|------|--------|-------------|-----------|
| *(none)* | | | | |

## Session Continuity

Last session: 2026-11-15
Stopped at: Plan checker pass 3 PASSED; decisions (a)-(d) recorded. Earlier: spec diff confirmed and committed (2d1e5ce: system-use-cases 1.52, ui-ux-specs 1.15, entity-model 1.4, architectural-decisions 1.13). Gap plans 02-08..02-14 written; plan-checker pass 2 had 0 blockers, pass-2 revision (3 warnings) applied but NOT yet re-checked. Phase 2 NOT complete.
Resume file: .planning/phases/02-backlog-core/02-08-PLAN.md .. 02-14-PLAN.md

Session 2026-11-15: decisions (a)-(d) confirmed and recorded (c7b7aff: system-use-cases 1.53, ui-ux-specs 1.16); IN-02 and IN-05 set to deferred; plans 02-12 and 02-13 marked the two resolved items.

Next steps, in order:
1. DONE 2026-11-15: plan checker pass 3 PASSED (0 blockers). NOTE: do not run `state.planned-phase` / `roadmap.annotate-dependencies` for Phase 2: they miscount (21 plans, 14 done) and annotate ROADMAP with 7 waves over the executed plans; reverted.
2. /gsd-execute-phase 2 --gaps-only (waves: 02-08/09/10, then 02-11/12, then 02-13, then 02-14). 02-14 (smoke scenarios) is droppable and needs the USER to run verify.ps1, publish.ps1 and smoke-phase1.ps1 -Scenario All with hands off keyboard and mouse for about 5 minutes. After execution, propose spec diffs for the confirmation texts (ui-ux-specs §2.1) and the "runs only if the named step is still next" sentence. Then retest UAT test 2 (type a Title first), run /gsd-secure-phase 02, complete the phase.
3. Carried forward: Phase 3 Save must empty both histories (ROADMAP convention); Phase 4 wires the TAG cases of the confirmation; 100/150/200 % scaling check of BACKLOG and ARCHIVE left to UAT.

Notes: the Debug app uses bin/Debug/net10.0-windows/Data (created by hand, settings.yaml in %APPDATA%\Todo2026 says dataPath: Data, relative to each exe folder). artifacts/publish/win-x64/Data was also created for UAT test 9. No Phase 2 smoke scenario exists (plans mention a never-created plan 02-08).
