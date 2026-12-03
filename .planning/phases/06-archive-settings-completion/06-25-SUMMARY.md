---
phase: 06-archive-settings-completion
plan: 25
subsystem: testing
tags: [smoke, powershell, ui-automation, keyboard-audit, data-path, ui-06, ui-07]

requires:
  - phase: 06-archive-settings-completion
    provides: "06-17..06-20 Change Data Path; 06-21..06-23 keyboard paths and KeyboardAuditChecklist; 06-24 smoke Archive/Export; c038542 (DI-01 fix)"
provides:
  - "Smoke scenario DataPath: two refusals, a real move in the same window, a restart, the switch away from an unavailable Data Path"
  - "Smoke scenario KeyboardAudit: the per-page checklist with real keys only, failures named by page and action id"
  - "Helpers Submit-DataPath (sandbox-only), Send-TabUntil, Assert-NeverFocused, Fail-Audit, Invoke-AuditStep"
  - "The smoke suite has 23 scenarios"
affects: [06-26 phase gate, DI-03]

actuals:
  tokens: 9559
  tasks: 2
  commits: 2
commits: 2
plan_head_before: 1148f054aa5fb4f3b60d1db50f0a4b132d3aba31
plan_head_after: 375614c2050fa560b8b57e6daf548414af7f6431

tech-stack:
  added: []
  patterns:
    - "Keyboard audit step = Invoke-AuditStep page, action id, expectation, block: any failure inside is reported with all three"
    - "A Data Path is typed by the smoke only through Submit-DataPath, which refuses a folder outside the sandbox before any key is sent"

key-files:
  created: []
  modified:
    - scripts/smoke-phase1.ps1
    - .planning/phases/06-archive-settings-completion/deferred-items.md

key-decisions:
  - "Fail-Audit throws '<page>: <action id>: <expected>' and the runner's 'FAIL KeyboardAudit: ' completes the required line, so the scenario name is not printed twice"
  - "The Status toggle is asserted through the Name of Card.Toggle (the button reports no ItemStatus)"
  - "A swatch/color mismatch in the TAG dialog is printed as a NOTE and recorded as DI-03, not a FAIL: the TAG is created by keyboard, and the specs do not say which color Enter on a swatch confirms"

patterns-established:
  - "Send-TabUntil presses at least one Tab, so reaching an element proves it is a Tab stop"

requirements-completed: [SETT-02, SETT-03, SETT-04, UI-06, UI-07]

coverage:
  - id: D1
    description: "Change Data Path refuses the current folder and a folder inside it, leaving settings.yaml byte-identical"
    requirement: SETT-03
    verification:
      - kind: e2e
        ref: "scripts/smoke-phase1.ps1 -Scenario DataPath"
        status: pass
    human_judgment: false
  - id: D2
    description: "A move to an empty folder runs in the same window, the ITEM and its TAG are there after it and after a restart, the old store is gone"
    requirement: SETT-02
    verification:
      - kind: e2e
        ref: "scripts/smoke-phase1.ps1 -Scenario DataPath"
        status: pass
    human_judgment: false
  - id: D3
    description: "With the Data Path unavailable, naming the folder that holds the data switches to it without a question and without a move"
    requirement: SETT-04
    verification:
      - kind: e2e
        ref: "scripts/smoke-phase1.ps1 -Scenario DataPath"
        status: pass
    human_judgment: false
  - id: D4
    description: "The audit steps of BACKLOG, ITEM PAGE (editable and viewing), ARCHIVE and SETTINGS work with the keyboard alone"
    requirement: UI-07
    verification:
      - kind: e2e
        ref: "scripts/smoke-phase1.ps1 -Scenario KeyboardAudit"
        status: pass
    human_judgment: false
  - id: D5
    description: "The shortcuts used (Ctrl+N, Ctrl+Z, Ctrl+Y, Ctrl+T, Ctrl+S, Esc, Ctrl+1..3, Enter) trigger the actions the Action Registry names"
    requirement: UI-06
    verification:
      - kind: e2e
        ref: "scripts/smoke-phase1.ps1 -Scenario KeyboardAudit"
        status: pass
    human_judgment: false
  - id: D6
    description: "Whether Enter on a focused TAG swatch should confirm that swatch (DI-03)"
    verification: []
    human_judgment: true
    rationale: "Behaviour the specs leave open; the USER decides"

duration: 17min
completed: 2026-12-03
status: complete
---

# Phase 6 Plan 25: Smoke DataPath and KeyboardAudit Summary

**The real-input smoke now has 23 scenarios: Change Data Path is proven end to end in a sandbox (refusals, move in the same window, restart, switch from an unavailable folder), and the per-page keyboard audit passes with real keys only, with one minor finding about the TAG color swatches.**

## Performance

- **Duration:** about 17 min
- **Started:** 2026-12-03T09:55:28Z
- **Completed:** 2026-12-03
- **Tasks:** 2 of 2
- **Files modified:** 2 (the smoke script; deferred-items.md)

## Task Commits

1. **Task 1 (tracer): scenario DataPath** - `3a0895b` (test)
2. **Task 2: scenario KeyboardAudit** - `375614c` (test)

Tracer gate: after `3a0895b` the Debug build (0 warnings, 0 errors) and `-Scenario DataPath` were run again and passed before Task 2 started.

## Smoke results (Debug build, app code of base 1148f05)

`-Scenario All`, run once, exit 0:

```
PASS Launch
PASS FirstRun
PASS SecondRun
PASS Navigation
PASS Theme
PASS InvalidSettings
PASS Unavailable
PASS CreateItem
PASS ArchiveDelete
PASS Ordering
PASS Reorder
PASS UndoRedo
PASS Persistence
PASS ItemEdit
PASS SettingsTags
PASS Filter
PASS Tags
PASS Contents
PASS Links
PASS Archive
PASS Export
PASS DataPath
NOTE KeyboardAudit: Settings.CreateNewTag: Enter on the focused swatch #BFE3F5 created the TAG with #C9D6F5 (the color of the Hex field, not of the focused swatch)
PASS KeyboardAudit
Scenarios run: Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable, CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence, ItemEdit, SettingsTags, Filter, Tags, Contents, Links, Archive, Export, DataPath, KeyboardAudit
SMOKE PASSED
```

No FAIL line in any run of this plan. `DataPath` and `KeyboardAudit` passed on their first run. The published exe was not smoked here (06-26).

Safety: every Data Path run used the sandbox APPDATA and folders under the sandbox root; `Settings.Browse` was never opened; the only LINK opened points to a missing file. After the runs no `Todo2026.exe` or `testhost` is running and the set of `Todo2026.Smoke.*` folders in TEMP is the same 42 as before the plan (all pre-existing).

## Audit findings

No audit step failed: every step of the plan has a keyboard path.

| # | Action id | Finding | Severity |
|---|-----------|---------|----------|
| 1 | `Settings.CreateNewTag` (same dialog for `Settings.EditTag`) | In the TAG dialog the arrow keys move the focus to a swatch without choosing it; `Enter` then confirms the previously chosen color, not the focused one. `Space` then `Enter` works. Root cause: `TagEditorDialogView.xaml.cs` lines 25-35 run `ConfirmCommand` without checking the focused `RadioButton`. Recorded as DI-03. | minor, USER decision |

Observations that are not keyboard findings:

- `Backlog.ToggleStatus`: the Status button exposes no ItemStatus to UI Automation; the Status is readable only from its Name (the tooltip text).
- `EditItem.EditContent` (spec conflict, already pending): ui-ux-specs 1.11, Contents editor bullet, still says the toolbar buttons "do not take the keyboard focus" and "The color popups are mouse-driven". The app (06-21) and this audit use Shift+Tab, Space, Right, Enter on them, as UI-07 / requirements 1.4 asks. The proposed replacement text is in `06-21-SUMMARY.md` and belongs to the 06-26 write-back list.

## What the audit exercises

| Page | Action ids |
|------|-----------|
| BACKLOG | `Backlog.CreateItem`, `Backlog.CreateItem:Confirm`, `EditItem.Close`, `Backlog.OpenEditItem`, `Backlog.ToggleStatus`, `Undo`, `Redo`, `Backlog.ArchiveOrDelete`, `Backlog.ArchiveOrDelete:Cancel` |
| ITEM PAGE (editable) | `EditItem.EditPriority`, `EditItem.SetDeadline`, `EditItem.EditTitle`, `EditItem.AddTag`, `EditItem.EditContent`, `EditItem.AddLink:Manual`, `EditItem.OpenLink`, `EditItem.Save`, `EditItem.Close` |
| ITEM PAGE (viewing) | `Backlog.ArchiveOrDelete:Archive`, `Dashboard.ShowArchive`, `Archive.OpenItem`, `EditItem.OpenLink` (the caption is a Tab stop; not opened again), `EditItem.Save` (does nothing), `EditItem.Close` |
| ARCHIVE | `Archive.Filter`, `Archive.Filter:Clear`, `Archive.SortBy`, `Archive.ReopenItem`, `Archive.ReopenItem:Cancel`, `Archive.Export` |
| SETTINGS | `Dashboard.ShowSetting`, `Settings.CreateNewTag`, `Settings.EditTag`, `Settings.DeleteTag`, `Settings.ChangeDataPath` (refusal) |

Not exercised by this scenario (the plan's checklist did not list them): the capture and close-dialog choices other than those above, Delete of an ITEM, Reopen confirmed, default order, Description, Reminder and Deadline clearing, BACKLOG filter, tag removal and suggestion selection, LINK edit/remove/create-document, embedded LINK editing. The drag-only actions `Backlog.MoveItem`, `EditItem.ReorderTags` and `EditItem.MoveLink` stay as 06-23 recorded them. In `DataPath` the Move confirmation is answered with `Enter`, but the folder is put in the field through UI Automation.

## Deviations from Plan

No application code was changed and no Rule 1-4 fix was needed. Differences in how the script does what the plan asks:

1. **Fail-Audit message.** The thrown text has no `KeyboardAudit: ` prefix because the runner already prints `FAIL KeyboardAudit: `. The printed line has the required form, followed by the script line and cause in parentheses. Checked with a throwaway probe of the two functions.
2. **Invoke-AuditStep** (not in the plan) wraps each step so that any failure, not only an explicit one, is reported with page and action id.
3. **Status toggle** asserted with the Name of `Card.Toggle` instead of ItemStatus (the button has none). Space is sent as `' '` (SendKeys has no `{SPACE}`).
4. **Delete TAG.** The confirmation appears only when a BACKLOG ITEM carries the TAG, so the audit first creates "Tag carrier" with `kbtag` by keyboard, then does `Settings.DeleteTag` and Esc.
5. **Additions, none weaker than the plan:** Right/Left on Sort by with free text applied; settings.yaml unchanged after the audit's refusal; in `DataPath` the TAG badge after each step, the active SETTINGS entry after the move, the refused `Sub` folder not left behind and the unavailable folder not recreated.
6. **DI-03 added** to `deferred-items.md`.

## Decisions needing spec write-back

Not applied (specs are normative and need the USER's confirmation).

1. **DI-03, optional, USER decision.** `.specs/ui-ux-specs.md` 1.11, TAG dialog. The text says "`Enter` confirms from either field and from a color swatch" without saying which color. Proposed, if the focused swatch should win (needs a small code change):

   ```diff
   - `Esc` cancels and `Enter` confirms from either field and from a color swatch (on the Cancel button `Enter` activates Cancel).
   + `Esc` cancels and `Enter` confirms from either field and from a color swatch; on a swatch `Enter` first chooses the focused color (on the Cancel button `Enter` activates Cancel).
   ```

   The other option is to keep the behaviour and state that `Space` chooses a swatch and `Enter` confirms the chosen color.
2. **Already pending (06-21):** ui-ux-specs 1.11, Contents editor bullet. Nothing new from this plan.

## Claude's discretion

- REQUIREMENTS.md was not marked: SETT-02..04, UI-06 and UI-07 are still "Pending" there, shared tracking belongs to the orchestrator and the phase gate (06-26) is not run yet. The `requirements-completed` list above repeats the plan's frontmatter.

## Issues Encountered

None in the runs. The worktree guard refused a few compound shell commands; they were split into plain ones.

## Known Stubs

None.

## Threat Flags

None. T-06-56 mitigated (sandbox APPDATA; `Submit-DataPath` refuses a folder outside the sandbox before typing). T-06-57 mitigated (the only opened LINK target is checked to be missing). No package added.

## User Setup Required

None.

## Next Phase Readiness

06-26 can run the 23 scenarios on the published exe. It should carry DI-02 and DI-03 into its decision requests, and the 06-21 write-back into its list. The scenarios send real input: leave keyboard and mouse alone while they run.

## Self-Check: PASSED

- Commits `3a0895b` and `375614c` are ancestors of HEAD.
- `scripts/smoke-phase1.ps1`, this SUMMARY and `deferred-items.md` exist.
- Acceptance counts: `$Scenarios['DataPath']` 1, `moved-away` 2, `$Scenarios['KeyboardAudit']` 1, scenarios 23, `Send-TabUntil`/`Assert-NeverFocused` definitions 2.
- STATE.md and ROADMAP.md not modified; nothing under `.specs/` touched.
