---
phase: 06
review: 06-REVIEW.md
titles: json
findings:
  - id: CR-01
    severity: critical
    disposition: fixed
    title: "The Data Path move follows junctions under Files and deletes user files outside the Data Path"
  - id: CR-02
    severity: critical
    disposition: fixed
    title: "publish.ps1 deletes the publish folder, including a Data folder created by running the published app"
  - id: WR-01
    severity: warning
    disposition: fixed
    title: "DeleteOld deletes whatever it finds at delete time, not what was copied and verified"
  - id: WR-02
    severity: warning
    disposition: fixed
    title: "Old data is deleted without checking that the application now runs on the new Data Path"
  - id: WR-03
    severity: warning
    disposition: fixed
    title: "After Reopen, other archived cards keep a neutral badge for a TAG that was just re-created"
  - id: WR-04
    severity: warning
    disposition: fixed
    title: "The export can overwrite a managed file of an exported ITEM and then delete the export"
  - id: WR-05
    severity: warning
    disposition: fixed
    title: "The keyboard audit only prints a note when Enter on a TAG swatch picks the wrong color"
  - id: IN-01
    severity: info
    disposition: deferred
    title: "A list item that starts with a nested list is exported after its children"
  - id: IN-02
    severity: info
    disposition: deferred
    title: "Link targets reach the HTML export without a scheme check"
  - id: IN-03
    severity: info
    disposition: deferred
    title: "settings.yaml is not flushed to disk before the old data is deleted"
  - id: IN-04
    severity: info
    disposition: deferred
    title: "Folders created for a new Data Path can remain after a refused or abandoned change"
  - id: IN-05
    severity: info
    disposition: deferred
    title: "A stored TAG that breaks the newer name rules cannot be added to an ITEM from the suggestions"
open: 0
total: 12
recorded: 2026-12-03T14:40:29.979Z
---

# Phase 06: Code Review Disposition

| Finding | Severity | Disposition | Source |
|---------|----------|-------------|--------|
| CR-01 | critical | fixed | 06-REVIEW-FIX.md |
| CR-02 | critical | fixed | 06-REVIEW-FIX.md |
| WR-01 | warning | fixed | 06-REVIEW-FIX.md |
| WR-02 | warning | fixed | 06-REVIEW-FIX.md |
| WR-03 | warning | fixed | 06-REVIEW-FIX.md |
| WR-04 | warning | fixed | 06-REVIEW-FIX.md |
| WR-05 | warning | fixed | 06-REVIEW-FIX.md |
| IN-01 | info | deferred | USER 2026-12-03: info findings out of fix scope |
| IN-02 | info | deferred | USER 2026-12-03: info findings out of fix scope |
| IN-03 | info | deferred | USER 2026-12-03: info findings out of fix scope |
| IN-04 | info | deferred | USER 2026-12-03: info findings out of fix scope |
| IN-05 | info | deferred | USER 2026-12-03: info findings out of fix scope |

Dispositions: `open` (recorded, not yet triaged), `fixed`, `skipped`, `deferred`.
Set `deferred` by hand and put the reason in the Source cell; both are preserved. A `|` in the reason is kept as prose and escaped on the next run.
Re-running the gate keeps every row it can. A row the current review no longer reports is kept and its Source cell flagged, so a finding does not leave this record silently. ONE exception: when a finding id is REUSED by a different finding, the earlier decision cannot keep a row — the id is taken — and it is dropped. A RECORDED decision (anything but `open`) is named on the console when that happens; a row still at `open` is replaced silently, because `open` records no decision to lose.
