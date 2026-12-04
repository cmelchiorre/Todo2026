---
phase: 02
review: 02-REVIEW.md
titles: json
findings:
  - id: WR-06
    severity: warning
    disposition: deferred
    title: "A failing page factory on a view-driven menu selection leaves the menu and the page out of step, with no notice"
  - id: IN-02
    severity: info
    disposition: deferred
    title: "Production class carries test-only constructor overloads and an unused registration"
  - id: IN-04
    severity: info
    disposition: open
    title: "The Esc-cancel path of the drag controller is only partly exercised"
  - id: IN-05
    severity: info
    disposition: deferred
    title: "A step whose restore can never succeed would block the whole Undo stack"
  - id: IN-06
    severity: info
    disposition: deferred
    title: "Navigation commands that read the store are not guarded, so a failure shows the raw global notice"
  - id: IN-07
    severity: info
    disposition: deferred
    title: "A throwing `Changed` subscriber after a committed Undo, Redo or write is still reported as \"Your data is unchanged\""
  - id: WR-01
    severity: warning
    disposition: fixed
    title: "BacklogPageViewModel subscribes to the singleton history before its first Refresh"
  - id: WR-02
    severity: warning
    disposition: fixed
    title: "A failing view refresh after a committed Undo/Redo is reported as \"Your data is unchanged\""
  - id: WR-03
    severity: warning
    disposition: fixed
    title: "A running drag is not invalidated when the card list changes under it"
  - id: WR-04
    severity: warning
    disposition: fixed
    title: "BeginDrag is not exception-safe, so the cleanup guarantee has a hole"
  - id: WR-05
    severity: warning
    disposition: fixed
    title: "Refresh after a failed write is unguarded, which produces a second, technical notice"
  - id: IN-01
    severity: info
    disposition: fixed
    title: "Misleading comment on ToggleStatus contradicts the spec wording (the code is right)"
  - id: IN-03
    severity: info
    disposition: fixed
    title: "Focus ring on the text input changes the layout"
open: 1
total: 13
recorded: 2026-11-15T12:00:00.000Z
---

# Phase 02: Code Review Disposition

| Finding | Severity | Disposition | Source |
|---------|----------|-------------|--------|
| WR-06 | warning | deferred | Assistant decision 2026-11-15 (USER delegated): only reachable on a store failure, advisory; deferred to a hardening pass (Phase 6) so the verified Phase 2 files stay unchanged |
| IN-02 | info | deferred | USER 2026-11-15: test-only constructor overloads, cleanup deferred, not a defect |
| IN-04 | info | open | - |
| IN-05 | info | deferred | USER 2026-11-15: needs a spec decision (a step whose restore can never succeed) |
| IN-06 | info | deferred | Assistant decision 2026-11-15 (USER delegated): only reachable on a store failure, advisory; deferred to a hardening pass (Phase 6) so the verified Phase 2 files stay unchanged |
| IN-07 | info | deferred | Assistant decision 2026-11-15 (USER delegated): only reachable on a store failure, advisory; deferred to a hardening pass (Phase 6) so the verified Phase 2 files stay unchanged |
| WR-01 | warning | fixed | gap plans 02-08..02-14; verified in code (subscription after first Refresh) (not in the current review) |
| WR-02 | warning | fixed | gap plans 02-08..02-14; verified in code (SessionHistoryCommands.ForwardApplied isolates subscribers) (not in the current review) |
| WR-03 | warning | fixed | gap plans 02-08..02-14; verified in code (CardReorderController.OnListChanged, position read from id) (not in the current review) |
| WR-04 | warning | fixed | gap plans 02-08..02-14; verified in code (Drag assigned before ApplyDragState, CancelActiveDrag on failure) (not in the current review) |
| WR-05 | warning | fixed | gap plans 02-08..02-14; verified in code (TryRefresh on every post-write refresh) (not in the current review) |
| IN-01 | info | fixed | gap plans 02-08..02-14; verified in code (BacklogService.cs:47-48 comment corrected) (not in the current review) |
| IN-03 | info | fixed | gap plans 02-08..02-14; verified in code (Inputs.xaml constant border thickness) (not in the current review) |

Dispositions: `open` (recorded, not yet triaged), `fixed`, `skipped`, `deferred`.
Set `deferred` by hand and put the reason in the Source cell; both are preserved. A `|` in the reason is kept as prose and escaped on the next run.
Re-running the gate keeps every row it can. A row the current review no longer reports is kept and its Source cell flagged, so a finding does not leave this record silently. ONE exception: when a finding id is REUSED by a different finding, the earlier decision cannot keep a row — the id is taken — and it is dropped. A RECORDED decision (anything but `open`) is named on the console when that happens; a row still at `open` is replaced silently, because `open` records no decision to lose.
