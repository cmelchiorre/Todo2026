---
phase: 05
review: 05-REVIEW.md
titles: json
findings:
  - id: CR-01
    severity: critical
    disposition: fixed
    title: "Opening a mailto LINK fails when the default mail handler is a packaged app (new Outlook, Mail)"
  - id: CR-02
    severity: critical
    disposition: fixed
    title: "Editing the target of a LINK to a newly created file silently and permanently deletes that file at Save"
  - id: WR-01
    severity: warning
    disposition: fixed
    title: "The device-path refusal can be bypassed with mixed separators"
  - id: WR-02
    severity: warning
    disposition: fixed
    title: "ExecutableTypes misses high-risk types that the comment says it covers"
  - id: WR-03
    severity: warning
    disposition: fixed
    title: "The dragged .msg is fully copied into process memory before the 100 MB cap is checked"
  - id: WR-04
    severity: warning
    disposition: fixed
    title: "One non-SMTP sender or recipient address makes the whole .msg conversion fail"
  - id: WR-05
    severity: warning
    disposition: fixed
    title: "Detecting temporary mail files depends on the exact spelling of %TEMP%"
  - id: WR-06
    severity: warning
    disposition: fixed
    title: "The link dialog accepts embedded-link targets that Save will then refuse"
  - id: WR-07
    severity: warning
    disposition: fixed
    title: "Deleting managed files ignores references from the Contents and from other ITEMs (spec gap)"
  - id: IN-01
    severity: info
    disposition: deferred
    title: "Launch and delete use the text path, not the final path that was checked (race window)"
  - id: IN-02
    severity: info
    disposition: deferred
    title: "A memory-block email may be stored with trailing junk bytes"
  - id: IN-03
    severity: info
    disposition: deferred
    title: "DropResult.LocalItem.IsFolder costs a disk access on the UI thread, but production code never reads it"
  - id: IN-04
    severity: info
    disposition: deferred
    title: ".lnk (and .hta on this machine) asks for confirmation, then always fails"
  - id: IN-05
    severity: info
    disposition: fixed
    title: "A managed folder target is reported as deleted when it was not"
  - id: IN-06
    severity: info
    disposition: deferred
    title: "Email copies are tracked twice; PendingEmailCopies is used only by tests"
  - id: IN-07
    severity: info
    disposition: deferred
    title: "Impossible-state guard: _disposed check in CopyEmailAsync"
  - id: IN-08
    severity: info
    disposition: deferred
    title: "Exceptions from the fire-and-forget drop task are never observed"
---

# Phase 05 review disposition

Recorded 2026-11-27 by the assistant under the standing YOLO decision. The review ran on 9a742ef; fixes are in 05-REVIEW-FIX.md (iteration 1: CR-01, CR-02, WR-01..WR-06; iteration 2: WR-07, IN-05).

- **Fixed (10):** CR-01 d8eecff, CR-02 8f0a144, WR-01 2f4371d, WR-02 daa0de2, WR-03 a1124a3, WR-04 ad67511, WR-05 52cdb65, WR-06 d48d951, WR-07 2546b20, IN-05 447cba5. Each was test-first (see the fix report). `scripts/verify.ps1` after iteration 2: 1820 passed, 0 failed, 2 skipped.
- **WR-07 decision (assistant, 2026-11-27, USER mandate to decide):** a managed LINK file is never deleted from disk while any LINK of any ITEM or any embedded Contents link still references it. This reverses the 05-14-SUMMARY Q1 recommendation ("keep as built"), because the deletion is permanent (no Recycle Bin) and the store-wide check is cheap. The spec text goes to the USER in the Phase 5 write-back batch. Known limits, accepted for v1: an absolute path or `file:///` link into `<DataPath>\Files\` is not counted as a reference; when the store cannot be read on the ITEM PAGE, every file counts as referenced and nothing is deleted, without a notice (fail-safe).
- **CR-02, WR-05, WR-06** also carry spec write-back items (kept-file rule on Edit LINK, temporary mail folders, the 2048-character target limit); they join the same batch.
- **Deferred to Phase 6 hardening (7):** IN-01 (final-path race, needs local write access), IN-02 (trailing bytes in a memory-block .eml), IN-03 (unused disk access in DropReader), IN-04 (.lnk asks, then fails: decide in the spec whether shortcuts are openable), IN-06 (duplicate email-copy tracking), IN-07 (impossible-state guard), IN-08 (unobserved fire-and-forget drop task). None affects data integrity or the phase goal.
