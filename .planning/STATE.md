---
gsd_state_version: "1.0"
current_phase: 05
current_phase_name: LINKs & Windows Integration
status: executing
stopped_at: Phase 5 paused after wave 5 (8/18 plans); resume /gsd-execute-phase 5 at wave 6 (05-07, USER licence checkpoint)
last_updated: "2026-11-26T09:45:38.457Z"
last_activity: 2026-11-26
last_activity_desc: Phase 05 execution started
state_head: 646f0f12428123d91215de5a54d6684fd3645ef5
progress:
  total_phases: 6
  completed_phases: 4
  total_plans: 63
  completed_plans: 53
  percent: 67
---

# Project State

## Project Reference

See: .planning/PROJECT.md (updated 2026-11-23)

**Core value:** An ITEM is only useful if it connects to the rest of the USER's work: files, folders, web pages and emails (Outlook) can be attached as links by drag and drop and opened with one click.
**Current focus:** Phase 05 — LINKs & Windows Integration

## Current Position

Phase: 05 (LINKs & Windows Integration) — EXECUTING
Plan: 7 of 18
Status: Executing Phase 05
Last activity: 2026-11-26 — Phase 05 execution started

Progress: [███████░░░] 67% (4 of 6 phases; 45 plans complete)

## Performance Metrics

**Velocity:**
- Total plans completed: 36
- Average duration: - min
- Total execution time: 0.0 hours

**By Phase:**

| Phase | Plans | Total | Avg/Plan |
|-------|-------|-------|----------|
| 01 | 7 | - | - |
| 02 | 15 | - | - |
| 03 | 8/9 | - | - |
| 04 | 14 | - | - |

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
- [Phase 2, gaps]: The wave-post UI safety gate (`workflow.ui_safety_gate`) blocks because Phase 02 has no UI-SPEC.md; decided 2026-11-15 (delegated to the assistant by the USER) to acknowledge it per run and NOT change the config: `.specs/ui-ux-specs.md` is the normative UI contract and a second UI-SPEC.md would duplicate it. Revisit if a phase introduces UI the specs do not describe. Phase 3 (ITEM PAGE, dialogs: ui-ux-specs 1.11, 1.19, 2.4) is described by the specs, so the same acknowledgement applies per wave (acknowledged for waves 1 to 5 on 2026-11-17).

- [Phase 4, gaps]: the wave-post UI safety gate (no UI-SPEC.md) was acknowledged for waves 1 and 2 on 2026-11-20 under the standing 2026-11-15 decision (specs are the UI contract; config unchanged). Phase 4 UI is described in ui-ux-specs.
- [Phase 4, resume notes 2026-11-20]: wave 3 (04-06, 04-08) DONE 2026-11-20 (UI safety gate acknowledged again, standing decision); wave 4 (04-14) DONE 2026-11-20; wave 5 (04-07) DONE 2026-11-20, session paused by the USER; resume with /gsd-execute-phase 4: next 04-13, then 04-09, 04-10, 04-11 (04-11 has the USER hands-off smoke). Leftover: the testhost.exe is gone, but the empty untracked folder .claude/worktrees/agent-a1afb2c7a333f926c remains (the auto-mode classifier denied rm -rf; the USER can delete it by hand, git already deregistered it). Wave-merge tip: cleanup-wave blocks on a line-ending-only .claude/settings.local.json in each worktree; verify the diff is whitespace-only, then `git checkout -- .claude/settings.local.json` in that worktree and rerun. Each executor SUMMARY holds a "Decisions needing spec write-back" list to batch as a spec diff after the phase. Executor dispatch prompts read the workflow files by Read instead of pasting them (too large); .claude/settings.local.json shows dirty in worktrees only from line endings.
- [Phase 4, wave 6 2026-11-22]: wave 6 (04-13) DONE, merged bf6dfa7, UI safety gate acknowledged (standing decision). Next: wave 7 = 04-09, wave 8 = 04-10, wave 9 = 04-11 (USER hands-off smoke). 04-13 spec write-backs (in 04-13-SUMMARY): badge x look in 2.4 EditItem.RemoveTag (transparent, badge text color, tag-bar badge 28 DIP high), focus to tag entry after removal, TagList.Move clamps out-of-range. Resume with /gsd-execute-phase 4.
- [Phase 4, wave 7 2026-11-22]: wave 7 (04-09) DONE, merged 359b4b4, UI safety gate acknowledged (standing decision). Next: wave 8 = 04-10 (smoke scripts), wave 9 = 04-11 (USER hands-off smoke). 04-09 spec write-backs (in 04-09-SUMMARY): P4-04 caret-to-start rule, SW-3 Move tag step name, 1.10 badge drag feedback, 2.4 Up/Down clarifications, EditItem.EditTitle Ctrl+T inside Contents.
- [Phase 4, wave 8 2026-11-22]: wave 8 (04-10) DONE on main (sequential, real input). Open for USER decision/spec batch: Enter on a color swatch in the TAG dialog does nothing (confirms only from name/color fields; spec silent). Phase 6 hardening: UIA exposure is lazy for dynamic lists/popups (FindAll misses badges after insert; raw-view walk needed). 24 Todo2026.Smoke.* folders remain in %TEMP% (delete by hand). Helpers reusable by 04-11: Add-TagsViaTagBar, New-ItemViaKeys, Save-AndCloseItemPage. state.advance-plan/update-progress miscount again: check STATE after tool calls.
- [Phase 4, wave 9 2026-11-22]: 04-11 tasks 1-2 DONE on main (a72fdaa Tags, 0ce50ce Contents; 18 scenarios PASS on Debug and the published exe, run by the executor on an observed-idle desktop). 04-11 is NOT complete: task 3 (USER runs verify.ps1, publish.ps1 and smoke All hands-off) is open. The phase spec write-back list (A1-A3, E1-E2, S1-S14, U1-U28, plus questions) is in 04-11-SUMMARY.md, for the USER's confirmation; .specs/ untouched. New finding: TAG badge list items are announced with the view model ToString (Phase 6 UI-07).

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
- [Phase 5, GATE] The link opener must not open a stored target before a scheme / fully-qualified-path allowlist exists (04-REVIEW WR-02, 04-SECURITY R-2): a product decision for the USER when Phase 5 is planned. Same time: decide SC-3 (a click on an embedded link in the editable Contents places the caret; links follow with Ctrl+Click) and read `NavigateUri.OriginalString`, because targets are stored verbatim. Re-run `scripts/smoke-phase1.ps1 -Scenario All` at the start of Phase 5 (it was not re-run after the Phase 4 UAT fixes).
- [Phase 6 hardening, from Phase 4] 04-SECURITY R-1 (medium): validate attribute VALUES of the stored Contents with a per-element allowlist (a stored `Foreground="ContextColor http://..."` makes XamlReader.Parse send a request and block the UI thread); do it before any import or link activation. Also WR-03/WR-04, IN-01..IN-05, IN-02 (Unicode format characters in TAG names), TAG badge accessible name and stale UIA peers (UI-07), keyboard access of the colour popups, and open question SC-10 (fuzzy scoring per field).
- [Phase 4, advisory, not run] `04-VALIDATION.md` is still `draft` (Nyquist audit `/gsd-validate-phase 4` not run) and `/gsd-ui-review 4` was not run; both advisory.
- [Phase 4, housekeeping] Delete the 24 `Todo2026.Smoke.*` folders in %TEMP% and the empty `.claude/worktrees/agent-a1afb2c7a333f926c`; `run.ps1` (repo root, launches the Debug app with `.\run`) is untracked and `_SCRATCHPAD/` is git-ignored.
- [Phase 5/6] Libraries not fixed by the specs: Outlook email conversion (Phase 5) and DOCX generation (Phase 6). Choose during planning, then record in `architectural-decisions.md` after the USER confirms.

## Deferred Items

Items acknowledged and deferred at milestone close, most recent first:

| Category | Item | Status | Deferred At | Milestone |
|----------|------|--------|-------------|-----------|
| *(none)* | | | | |

## Session Continuity

Last session: 2026-11-26 (resumed via /gsd-resume-work)
Stopped at: Session resumed, proceeding to /gsd-execute-phase 5 wave 6 (05-07; licence checkpoint pre-answered: approved). Previously: Phase 5 planning COMPLETE and committed. Revision iteration 2 found 1 warning (05-14 lacked 05-06 in depends_on; fixed), iteration 3 PASSED. Requirements 13/13, decisions D-01..D-28 28/28. Advisories (non-blocking): estimate-check verb unavailable (05-13/05-07/05-10/05-14 have raw estimates 95k-115k tokens); D-20 licence judgement (MPL-2.0 OpenMcdf, MPL-1.1 UTF.Unknown, RtfPipe) is for the USER to confirm at the blocking checkpoint 05-07 Task 3 before 05-10 installs anything.
Resume file: none. Next: /gsd-execute-phase 5 (non-autonomous checkpoints: 05-07 Task 3 package/licence confirmation, 05-14 USER-run smoke). Before executing, re-run `scripts/smoke-phase1.ps1 -Scenario All` (see Phase 5 GATE concern).
Previous session (2026-11-25 14:09): paused by the USER during revision iteration 1; the revision planner's edits (18 plans, 14-file cap, RESEARCH Open Questions RESOLVED) were then checked and committed in this session.
Earlier pause, same day: paused by the USER during Phase 5 plan-phase revision loop. New planner run wrote 14 plans 05-01..05-14 (10 waves; checkpoints 05-07 package/licence, 05-14 smoke) + COVERAGE.md + ROADMAP Phase 5 plan list, ALL UNCOMMITTED (old partial drafts remain in git at 659cee8). Plan checker iteration 1 = ISSUES FOUND: BLOCKER 05-RESEARCH.md '## Open Questions' lacks (RESOLVED) markers (Q1 D-20+05-07, Q2 D-21, Q3 D-09/D-10/D-23, Q4/Q5 D-22, Q6 D-24, Q7 D-17, Q8 D-25); WARNING 05-07 Task 3 checkpoint says 05-09 installs packages, should be 05-10; WARNING files_modified 05-03=20, 05-04=17, 05-08=17, 05-12=15 (split 05-03 if over budget, else justify); INFO 05-07 checkpoint must say MPL-2.0/MPL-1.1/RtfPipe are outside the USER's listed licences and offer the D-20(4) alternative. The revision planner was stopped before editing. RESUME: /gsd-plan-phase 5, choose "add/keep existing plans" (do NOT replan from scratch), go to step 12 revision with the issues above, then checker -> requirements + decision coverage gates -> state.planned-phase -> commit plans, COVERAGE.md, ROADMAP, STATE. Previous pause, Phase 5 planning paused by the USER (2026-11-23): research, patterns, validation strategy done; planner interrupted after writing 05-01-PLAN.md and 05-02-PLAN.md (possibly incomplete, unverified by the plan checker)
Execution log (updated at every wave boundary): see 'Phase 3 execution log' below.

Next steps, in order:
1. DONE 2026-11-15: the Redo conflict was resolved by the USER ("apply"): ui-ux-specs 1.19 §1.11 now lists Undo, Redo, Save on the editable ITEM PAGE top bar, as ITEM-22 and §2.1 say.
2. `/gsd-plan-phase 3` (ITEM Page Core). Carried into Phase 3: Save ITEM must empty both histories, with a test (ROADMAP Cross-Cutting Conventions).
3. Carried forward: Phase 4 real Create TAG / Delete TAG steps must set `UndoRemoves` / `RedoRemoves` (Kind Tag) and `OriginPage` = Settings so the confirmation applies; Phase 6 hardening list: oversized first window when the pointer is on the secondary 4K monitor at launch, WPF test flakiness on an in-use desktop, review items WR-06 / IN-06 / IN-07, the window default size equal to a 2560x1600 screen at 200 % (see Concerns).

Notes:
- GSD tooling in this install: `state.planned-phase`, `state.begin-phase` and `roadmap.annotate-dependencies` miscounted this phase's plans (cumulative counts, and 7 waves over executed plans); the numbers were corrected by hand and `phase.complete` was correct. Check STATE.md/ROADMAP.md diffs after any such call.
- The Debug app uses bin/Debug/net10.0-windows/Data (created by hand, settings.yaml in %APPDATA%\Todo2026 says dataPath: Data, relative to each exe folder); artifacts/publish/win-x64/Data also exists (UAT test 9).
- Smoke script: `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All` (13 scenarios) must be run by the USER with hands off keyboard and mouse; it parks the pointer on the primary monitor before launching.

### Phase 3 execution log

- 2026-11-17: execution started; isolation harness-worktree, executor model sonnet; no wave finished yet.
- 2026-11-17 WAVE 1 DONE (03-01, 03-02): merged to main (merge commits 8cc224b, 7caffd1), post-merge verify.ps1 PASSED (517 passed, 0 failed, 2 skipped), spot-checks passed, ROADMAP 2/9. UI safety gate acknowledged (no UI-SPEC.md, see Decisions). Worktrees removed. NEXT: wave 2 = 03-03 (needs 03-01) + 03-04 (needs 03-01, 03-02); overlap check: both touch tests/.../ActionRegistryConformanceTests? 03-03 yes, 03-04 no (TabStopTests).
- Spec write-backs collected for the USER (record at phase end, NEVER edit .specs without confirmation): (1) from 03-01: system-use-cases.md v1.54 -> 1.55, D-09, 'Line breaks in pasted text become single spaces when the edit is committed and again at Save ITEM' for Title and Description (exact diff in 03-01-SUMMARY.md); (2) from 03-02: D-07 spec diff stays with plan 03-07 ('popup').
- Carried to 03-09 smoke (from 03-02): pick a calendar day with a real mouse click or keyboard (UIA has no Invoke on day buttons); real mouse capture when the popup closes (A3); UIA exposure of popup content (A5). Plan 03-07 may add a transparent margin so the popup shadow is not clipped; year/decade views leave blank space under the month buttons. Flake seen once: BacklogCardViewTests.HoverShadow_IsHiddenUntilTheCardIsHovered_AndFadesInOverTheFastDuration (real pointer; passed alone and on rerun).
- 2026-11-17 W2 DISPATCHED: base 652c86b; 03-03 -> .claude/worktrees/agent-a757ae87f685690dc (branch worktree-agent-a757ae87f685690dc); 03-04 -> .claude/worktrees/agent-a43e31390fe72af49 (branch worktree-agent-a43e31390fe72af49). Manifest .git/gsd-handoff/wave-manifest.json (both recorded). Merge step: clear the harmless 'M .claude/settings.local.json' line-ending flag in each worktree (git -C <wt> checkout -- .claude/settings.local.json) then worktree.cleanup-wave --manifest <manifest>; then run scripts/verify.ps1 on main, spot-check SUMMARYs, roadmap.update-plan-progress, acknowledge UI safety gate, commit tracking.
- 2026-11-17 W2: 03-04 REPORTED COMPLETE (worktree agent-a43e31390fe72af49, SUMMARY c8b440c, own verify 555 passed/0 failed); 03-03 still running. Spec write-backs from 03-04 for the USER (diffs in 03-04-SUMMARY.md, NOT applied): ui-ux-specs.md v1.19->1.20 (D-05 unsaved-changes dialog, D-06 Reminder editor texts/hints/keys in 1.11 Dialogs; 2.1 rule: dialog keys like Esc/Enter need no registry row; 1.11 compact Reminder control text ', every N days'); system-use-cases.md v1.54->1.55 (Refresh not exposed when next occurrence passes the last representable date). Plan 03-09 smoke must check with a real mouse: one click on a calendar day then ONE click on 'Set reminder' (Calendar mouse capture released on PreviewMouseUp in the Reminder editor view), plus a visual check of both dialogs.
- 2026-11-17 WAVE 2 DONE (03-03, 03-04): merged to main (6196be7, 19bb116), post-merge verify.ps1 PASSED (571 passed, 0 failed, 2 skipped), spot-checks passed, ROADMAP 4/9, UI safety gate acknowledged. Worktrees removed. NEXT: wave 3 = 03-05 (needs 03-03, 03-04) + 03-06 (needs 03-03).
- More spec write-backs for the USER from 03-03 (diffs in 03-03-SUMMARY.md, NOT applied): ui-ux-specs.md 1.19->1.20 section 1.11 'Required fields' bullet (D-01, peach pill under a blank Title); section 2.4 Rules two bullets (D-11: no initial focus on the ITEM PAGE, Ctrl+T selects the Title). Finding: a bound programmatic TextBox.Text assignment is NOT a native-undo unit on this runtime (contradicts 03-RESEARCH Pitfall 1); load-time undo reset kept as defence. Human check at phase end (03-09): peach pill look, full-width label-free layout, Save tooltip.
- 2026-11-17 W3 DISPATCHED: base 40d43d7; 03-05 -> .claude/worktrees/agent-aa35fe2da8e98fe8a (branch worktree-agent-aa35fe2da8e98fe8a); 03-06 -> .claude/worktrees/agent-a755ec47294b48a97 (branch worktree-agent-a755ec47294b48a97). Manifest .git/gsd-handoff/wave-manifest.json (both recorded). Same merge routine as wave 2.
- 2026-11-17 W3: 03-05 REPORTED COMPLETE (worktree agent-aa35fe2da8e98fe8a, SUMMARY b697acd, own verify 589 passed/0 failed); 03-06 still running. Spec write-back for the USER from 03-05 (NOT applied; diff in 03-05-SUMMARY.md): system-use-cases.md 1.54->1.55 bullet under Close ITEM PAGE Additional Information (D-08: closing the app window with unsaved changes asks Save/Discard/Cancel). Open assumption: Windows logoff/shutdown only via the window Closing event, untested. 03-09 smoke: real title-bar close and Alt+F4 on a dirty page. Flake seen twice more: BacklogCardViewTests.HoverShadow_IsHiddenUntilTheCardIsHovered_AndFadesInOverTheFastDuration (real pointer; Phase 6 hardening list).
- 2026-11-17 WAVE 3 DONE (03-05, 03-06): merged to main (ab0c8cb, 64047d8), post-merge verify.ps1 PASSED (611 passed, 0 failed, 2 skipped), spot-checks passed, ROADMAP 6/9, UI safety gate acknowledged. Worktrees removed. NEXT: wave 4 = 03-07 (needs 03-02, 03-05, 03-06), then wave 5 = 03-08, wave 6 = 03-09 (checkpoint, autonomous: false).
- Spec write-backs from 03-06 for the USER (NOT applied; diffs in 03-06-SUMMARY.md): ui-ux-specs.md section 2.1 D-03 page-history step names ('Edit title', 'Edit description', 'Set priority <value>', ...) and D-04 ITEM PAGE bullet (native undo/redo only while a text field has focus; one step per focus visit; native undo scoped to the focus visit). Handoff for 03-07/03-08: record property steps with FlushTextEdit() then PushStep(name, before, after). SessionHistoryCommands is now IDisposable (page disposes it). 03-09 human check: real Ctrl+Z / Tab / Ctrl+Y / Save in a Debug build.
- 2026-11-17 W4 DISPATCHED: base 9cd91ef; 03-07 -> .claude/worktrees/agent-a4010489b8d06fd56 (branch worktree-agent-a4010489b8d06fd56). Manifest .git/gsd-handoff/wave-manifest.json. Same merge routine as wave 2.
- 2026-11-17 WAVE 4 DONE (03-07): merged to main (04c9775), post-merge verify.ps1 PASSED (631 passed, 0 failed, 2 skipped), spot-checks passed, ROADMAP 7/9, UI safety gate acknowledged. Extra file outside files_modified (advisory warning): src/Todo2026.App/Views/PopupAnchorToggle.cs (shared popup open/close helper, tested). One unidentified single-test failure in one of the executor's full runs (3 later runs green): known desktop-dependent flake class. NEXT: wave 5 = 03-08 (needs 03-04, 03-07), then wave 6 = 03-09 (checkpoint).
- Spec write-backs from 03-07 for the USER (NOT applied; diffs in 03-07-SUMMARY.md): ui-ux-specs.md section 2.4 two bullets (D-07: property popups, Esc closes only the popup); system-use-cases.md (D-02: step 2 of Set ITEM Deadline, Edit ITEM Priority and the Reminder editor says the draft value). 03-09 human checks from 03-07: Debug build at 200 percent: popup placement, shadow not clipped, 16 DIP left offset, option hover visible on the white panel; click on the open control closes and does not reopen it; real click on a day closes the calendar and the next click elsewhere works.
- 2026-11-17 W5 DISPATCHED: base d6b4409; 03-08 -> .claude/worktrees/agent-a0b7a8d81e01ad540 (branch worktree-agent-a0b7a8d81e01ad540). Manifest .git/gsd-handoff/wave-manifest.json. Same merge routine as wave 2. After 03-08: wave 6 = 03-09 (checkpoint plan, autonomous: false: human-verify of the real-mouse/keyboard items collected above).
- 2026-11-17 WAVE 5 DONE (03-08): merged to main (c11c1ad), post-merge verify.ps1 PASSED (651 passed, 0 failed, 2 skipped), spot-checks passed, ROADMAP 8/9, UI safety gate acknowledged. Extra edited file outside files_modified (advisory): src/Todo2026.App/Views/ItemPageView.xaml.cs (focus kept on the Reminder control when refresh/x collapse). NEXT: wave 6 = 03-09 (checkpoint plan).
- Spec write-backs from 03-08 for the USER (NOT applied; diffs in 03-08-SUMMARY.md): ui-ux-specs.md section 1.11 ITEM PAGE bullet (D-10: top bar alignment, flag and arrow-path icons, 28-DIP small x, no other expired style) AND a real spec tension to decide: the 28-DIP small x versus section 1.7 minimum button height 40 DIP; system-use-cases.md Set ITEM Reminder Additional Information (D-12: expiry is evaluated when the draft changes and when an action runs, no timer). 03-09 human checks from 03-08: top bar look, one focus ring, date format equal to the card, long text scrolling in the single-line field, minimum window size keeps the top bar on one row, mouse-capture click on the Reminder editor.
- 2026-11-17 W6 DISPATCHED: 03-09 runs SEQUENTIALLY ON MAIN (no worktree; precedent plan 02-14), base c4ab5ec. Tasks 1-2 are executor work (ItemEdit smoke scenario in scripts/smoke-phase1.ps1 + run on Debug and published build + phase spec write-back list in 03-09-SUMMARY.md); Task 3 is a blocking-human checkpoint: the USER runs scripts/verify.ps1, scripts/publish.ps1, then scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All on an idle desktop (pointer on the primary monitor, hands off) and pastes the last 20 lines. On crash: git log for 03-09 commits; if smoke script commits exist but no 03-09-SUMMARY.md, resume the plan from the first missing task.

- [Phase 4, resume 2026-11-22]: decided by the assistant (YOLO): the TAG dialog swatch-Enter gap resolves as Enter on a swatch selects it and confirms the dialog (consistent with the name/color fields); goes into the spec batch (04-11-SUMMARY write-back list), not applied to .specs/ before the USER confirms. Only open blocker: 04-11 task 3, the USER's hands-off run of verify.ps1, publish.ps1, smoke All. Then /gsd-execute-phase 4 closes 04-11 and the phase goes to verification.

### Phase 5 execution log

- 2026-11-25: execution started (isolation harness-worktree, worktree.baseRef head, executor model sonnet; post-merge gate = scripts/verify.ps1). Decided by the assistant (YOLO): the pre-execution `scripts/smoke-phase1.ps1 -Scenario All` re-run (Phase 5 GATE note) is NOT run now, because it needs the USER hands-off and the USER asked for minimal interruptions; the end-of-phase USER smoke (05-14) runs the full suite on the final build and covers the same regression ground.
- 2026-11-25 W1 DISPATCHED: base bd5cf31; 05-01 -> .claude/worktrees/agent-aefc6db67124e3fb2 (branch worktree-agent-aefc6db67124e3fb2); 05-02 -> .claude/worktrees/agent-a299f54d0d375d938 (branch worktree-agent-a299f54d0d375d938). Manifest .git/gsd-handoff/wave-manifest.json (both recorded). Merge routine as Phase 3/4: clear line-ending-only .claude/settings.local.json in each worktree, worktree.cleanup-wave --manifest, verify.ps1 on main, spot-check SUMMARYs, roadmap.update-plan-progress, UI safety gate acknowledged (standing decision), commit tracking.
- 2026-11-25 WAVE 1 DONE (05-01, 05-02): merged to main (9ce819a, 631e760), post-merge verify.ps1 PASSED, spot-checks passed, gates clear (UI gate no block). Advisory: 05-01 also edited tests/Todo2026.Tests/ItemPageContentsTests.cs (fixture now a real FlowDocument). Spec write-backs in 05-01/05-02 SUMMARYs (NOT applied): ADR 1.4 attribute value allowlist + Save check; CONFLICT ui-ux-specs 1.11 old link hint vs D-02 (system-use-cases Add/Edit LINK); executable-types note, managed file slug rules, refused path shapes, mailto recipient. Open question: keep RichTextBox built-in shortcuts beyond Ctrl+B/I/U (ui-ux-specs 2.4)?
- 2026-11-25 W2 DISPATCHED: base 2758b71; 05-03 -> .claude/worktrees/agent-a55c7e40fe562e247 (branch worktree-agent-a55c7e40fe562e247), recorded in manifest.
- 2026-11-25 USER DECISION: keep the RichTextBox built-in shortcuts beyond Ctrl+B/I/U (lists, alignment, font size, sub/superscript) in the Contents editor. Goes into the end-of-phase spec batch as a ui-ux-specs 2.4 diff (list them; the 05-01 allowlist already admits FontSize, Typography.Variants, TextAlignment). Checked: List/ListItem and Typography.Variants Subscript/Superscript are already admitted by the 05-01 allowlist, so no code change is needed.
- 2026-11-25 WAVE 2 DONE (05-03): merged a7f453d, verify.ps1 PASSED, gates clear. Advisory: also edited tests/Todo2026.Tests/ItemPageViewTests.cs (label check skips button text). Spec items (05-03-SUMMARY, NOT applied): CONFLICT ui-ux-specs 2.1 step-name shortening (39+'...') vs Phase 4 code + D-08 (40 kept, cut above 40 with '…'); new Links control bullet in ui-ux-specs 1.11 (D-05/D-06); D-08 LINK step names in 2.1. Verifier note: Save rejects stored LINKs with blank caption/target until edited/removed (removal in 05-08).
- 2026-11-25 W3 DISPATCHED: base 5bdfcc8; 05-15 -> .claude/worktrees/agent-a4629c9ac341a384b (branch worktree-agent-a4629c9ac341a384b), recorded in manifest.
- 2026-11-25 WAVE 3 DONE (05-15): merged 266bcbf, verify.ps1 PASSED, gates clear. Spec items (05-15-SUMMARY, NOT applied): ui-ux-specs 2 Rules Links surface + MoveLink Esc; 1.11 kind-from-target rules. Note: ui-ux-specs 2.4 EditItem.AddLink:CreateAndLink trigger text ends with ';' (looks truncated).
- 2026-11-25 W4 DISPATCHED: base a89b01d; 05-04 -> .claude/worktrees/agent-a231895dfd91ba18c (branch worktree-agent-a231895dfd91ba18c), recorded in manifest.
- 2026-11-25 WAVE 4 DONE (05-04): merged cec3dcb, verify.ps1 PASSED, gates clear. Advisory out-of-scope edits: LinkRowViewModel.cs (OpenAutomationName), CompositionRootTests, ItemPageLinksTests, TabStopTests, new tests/Support/Junction.cs. Spec items (05-04-SUMMARY, NOT applied): system-use-cases Open LINK 3a association pre-check + junction containment; ui-ux-specs 1.11 Open LINK notice texts; 2.4 EditItem.OpenLink caption button. UAT: real launches (browser, Explorer, .txt/.pdf, x.zzz9 notice) at phase end.
- 2026-11-25 W5 DISPATCHED: base f355fb6; 05-05 -> agent-a3e082f9f54bd8d12, 05-06 -> agent-a67900a29ee43b29b, 05-16 -> agent-a3334abe561539e42 (branches worktree-agent-<id>), all recorded in manifest.
- 2026-11-25 PAUSE REQUESTED by the USER during wave 5 (resume tomorrow). Plan: let the 3 wave-5 executors finish, merge, verify, commit tracking, then STOP (do not dispatch wave 6).
  RESUME: /gsd-execute-phase 5. It skips plans with a SUMMARY on main. If the session died BEFORE the wave-5 merge, the work is on branches worktree-agent-a3e082f9f54bd8d12 (05-05), worktree-agent-a67900a29ee43b29b (05-06), worktree-agent-a3334abe561539e42 (05-16) in .claude/worktrees/agent-<id>: for each branch whose 05-XX-SUMMARY.md is committed, clear the line-ending-only .claude/settings.local.json (git -C <wt> checkout -- .claude/settings.local.json) and run `node .claude/gsd-core/bin/gsd-tools.cjs query worktree.cleanup-wave --manifest .git/gsd-handoff/wave-manifest.json` (all 3 recorded), then scripts/verify.ps1, roadmap.update-plan-progress for each, commit tracking. A branch with commits but no SUMMARY = partial plan: safe-resume gate asks close-out vs re-execute.
  NEXT after wave 5: wave 6 = 05-07 (autonomous: false; Task 3 is the USER package/licence confirmation: MPL-2.0 OpenMcdf, MPL-1.1 UTF.Unknown, RtfPipe, or the D-20(4) alternative) -> then 05-08+05-10, 05-17, 05-09, 05-11+05-12, 05-13+05-18, 05-14 (USER smoke).
  Spec batch for the USER at phase end: see each 05-XX-SUMMARY "Decisions needing spec write-back" + the wave notes above (2 conflicts: ui-ux-specs 1.11 link hint vs D-02; 2.1 step-name 39 vs 40) + USER decision on editor shortcuts.
- 2026-11-25 WAVE 5 DONE (05-05, 05-06, 05-16): merged eb637a1, 356e745, 6e6597f. Post-merge gate FIRST FAILED: test host crash from 05-05 (ContentsLinks.LinkAt -> RichTextBox.GetPositionFromPoint threw InvalidOperationException on a detached editor during PreviewMouseMove; would crash the app too). Fixed by the orchestrator in 3fb9041 (guard + catch, new test LinkAt_OnAnEditorOutsideAnyWindow_FindsNothingAndDoesNotThrow); verify.ps1 then PASSED 1498/0 failed/2 ignored. Spot-checks ok, gates clear. Advisory: 05-06 also edited TabStopTests.cs (Link.Grip non-stop). Spec items (NOT applied): 05-16 CONFLICT ui-ux-specs 2.1 primary button always has initial focus vs D-17 Cancel-first for 'Open this file?' (implemented as opt-in FocusCancelFirst); Open LINK 3d message wording; 05-06 ui-ux-specs 1.10 LINK drag feedback/cancel rules, 2.1 'Move LINK' step, 1.11 row order grip/icon/caption/pencil(/x); 05-05 2.4 EditItem.OpenLink read-only hand cursor + tooltip close rules. UAT (phase end): hand cursor with real pointer + Ctrl, tooltip look, plain click places caret in link caption; .cmd LINK asks with Cancel focused; real launches from 05-04.
- 2026-11-25 SESSION PAUSED cleanly after wave 5: main clean, no worktrees alive, nothing lost. RESUME TOMORROW: /gsd-execute-phase 5 -> wave 6 = 05-07 (autonomous: false; its Task 3 asks the USER to confirm packages/licences MPL-2.0 OpenMcdf, MPL-1.1 UTF.Unknown, RtfPipe, or the D-20(4) alternative). Then 05-08+05-10, 05-17, 05-09, 05-11+05-12, 05-13+05-18, 05-14 (USER smoke). Leftover empty untracked folders under .claude/worktrees/ can be deleted by hand.
- 2026-11-26 RESUMED via /gsd-resume-work. USER DECISION (asked up front so 05-07 Task 3 need not stop): D-20 packages "approved" -- MsgReader 6.2.1, MimeKitLite 4.18.1, OpenMcdf 3.4.0 (MPL-2.0), UTF.Unknown 2.8.0 (MPL-1.1), RtfPipe 2.0.7677.4303, Microsoft.IO.RecyclableMemoryStream 4.0.1, Microsoft.Maui.Graphics 10.0.120. 05-07 SUMMARY must quote this answer under "Package confirmation (D-20)"; 05-10 runs as written.
- 2026-11-26 W6 DISPATCHED: base 646f0f1; 05-07 -> .claude/worktrees/agent-a17f042b79d59bfe3 (branch worktree-agent-a17f042b79d59bfe3), recorded in manifest .git/gsd-handoff/wave-manifest.json. Task 3 pre-answered by the USER (approved), passed to the executor; it must not stop. Merge routine as before.
- 2026-11-26 WAVE 6 DONE (05-07): merged f28d543, verify.ps1 PASSED (1543/0 failed/2 ignored), spot-checks ok, UI gate acknowledged (D-28 standing). D-20 answer recorded in 05-07-SUMMARY. Deviations: absolute-local-path rule for dropped paths (security); new outer Border DropTarget (AutomationId ItemPage.LinkDropTarget), Links content 2 DIP inset. Spec items (05-07-SUMMARY, 7, NOT applied). UAT: real drops from Explorer/browser. NEXT: wave 7 = 05-08 + 05-10.
- 2026-11-26 W7 DISPATCHED: base bcd87f5; 05-08 -> agent-a209520bce25050b0, 05-10 -> agent-a12aaca1f8fc93fd0 (branches worktree-agent-<id>), both recorded in manifest. Same merge routine.
- 2026-11-26 PAUSE REQUESTED by the USER during wave 7 (resume tomorrow). Plan: let 05-10 finish, merge wave 7 (05-08 done, 05-10 running), verify, commit tracking, then STOP (do not dispatch wave 8). If the session dies BEFORE the merge: work is on branches worktree-agent-a209520bce25050b0 (05-08, SUMMARY committed) and worktree-agent-a12aaca1f8fc93fd0 (05-10); both recorded in .git/gsd-handoff/wave-manifest.json; clear line-ending-only .claude/settings.local.json in each worktree, run worktree.cleanup-wave --manifest, verify.ps1, roadmap.update-plan-progress, commit tracking. A branch with commits but no SUMMARY = partial plan (safe-resume gate).
