---
phase: 02
review: 02-REVIEW.md
titles: json
findings:
  - id: WR-01
    severity: warning
    disposition: open
    title: "BacklogPageViewModel subscribes to the singleton history before its first Refresh"
  - id: WR-02
    severity: warning
    disposition: open
    title: "A failing view refresh after a committed Undo/Redo is reported as \"Your data is unchanged\""
  - id: WR-03
    severity: warning
    disposition: open
    title: "A running drag is not invalidated when the card list changes under it"
  - id: WR-04
    severity: warning
    disposition: open
    title: "BeginDrag is not exception-safe, so the cleanup guarantee has a hole"
  - id: WR-05
    severity: warning
    disposition: open
    title: "Refresh after a failed write is unguarded, which produces a second, technical notice"
  - id: IN-01
    severity: info
    disposition: open
    title: "Misleading comment on ToggleStatus contradicts the spec wording (the code is right)"
  - id: IN-02
    severity: info
    disposition: deferred
    title: "Production class carries test-only constructor overloads and an unused registration"
  - id: IN-03
    severity: info
    disposition: open
    title: "Focus ring on the text input changes the layout"
  - id: IN-04
    severity: info
    disposition: open
    title: "The Esc-cancel path of the drag controller is only partly exercised"
  - id: IN-05
    severity: info
    disposition: deferred
    title: "A step whose restore can never succeed would block the whole Undo stack"
open: 8
total: 10
recorded: 2026-11-12T16:41:55.425Z
---

# Phase 02: Code Review Disposition

| Finding | Severity | Disposition | Source |
|---------|----------|-------------|--------|
| WR-01 | warning | open | - |
| WR-02 | warning | open | - |
| WR-03 | warning | open | - |
| WR-04 | warning | open | - |
| WR-05 | warning | open | - |
| IN-01 | info | open | - |
| IN-02 | info | deferred | USER 2026-11-15: test-only constructor overloads, cleanup deferred, not a defect |
| IN-03 | info | open | - |
| IN-04 | info | open | - |
| IN-05 | info | deferred | USER 2026-11-15: needs a spec decision (a step whose restore can never succeed) |

Dispositions: `open` (recorded, not yet triaged), `fixed`, `skipped`, `deferred`.
Set `deferred` by hand and put the reason in the Source cell; both are preserved. A `|` in the reason is kept as prose and escaped on the next run.
Re-running the gate keeps every row it can. A row the current review no longer reports is kept and its Source cell flagged, so a finding does not leave this record silently. ONE exception: when a finding id is REUSED by a different finding, the earlier decision cannot keep a row — the id is taken — and it is dropped. A RECORDED decision (anything but `open`) is named on the console when that happens; a row still at `open` is replaced silently, because `open` records no decision to lose.
