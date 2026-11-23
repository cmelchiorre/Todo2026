---
phase: 04
review: 04-REVIEW.md
titles: json
findings:
  - id: WR-01
    severity: warning
    disposition: deferred
    title: "ContentsXaml allowlists elements but not attributes or attribute values (a font URI in a stored Run could trigger a fetch at render time)"
  - id: WR-02
    severity: warning
    disposition: deferred
    title: "Link target validation is effectively absent, so any string is stored as a link target (settle before Phase 5 opens links)"
  - id: WR-03
    severity: warning
    disposition: deferred
    title: "ClearFilter leaves an empty field with an active filter when the refresh fails"
  - id: WR-04
    severity: warning
    disposition: deferred
    title: "Contents serialization and link application run outside any error handling"
  - id: IN-01
    severity: info
    disposition: deferred
    title: "LoadTagColors swallows a read failure, which can leave a new TAG's badge neutral"
  - id: IN-02
    severity: info
    disposition: deferred
    title: "TagRules accepts invisible and bidirectional format characters"
  - id: IN-03
    severity: info
    disposition: deferred
    title: "ItemEditService.Save validates Tags in Core but not Contents"
  - id: IN-04
    severity: info
    disposition: deferred
    title: "Tab with unusable entry text is swallowed, so the tag entry traps the keyboard"
  - id: IN-05
    severity: info
    disposition: deferred
    title: "FuzzyScorer.Tokenize is UTF-16 code-unit based, so supplementary-plane letters are separators"
---

# Phase 04 review disposition

Decided 2026-11-23 by the assistant under the standing YOLO decision (no Critical finding; nothing here blocks the phase goal). Nothing was changed in source, so the verified build stays the verified build.

- **WR-02 is a gate for Phase 5**: the link opener must not open a stored target before a scheme / fully-qualified-path allowlist exists in `LinkDialogViewModel`, `ContentsLinks` and the opener. The allowlist is a product decision and goes to the USER as a spec diff when Phase 5 is planned.
- **WR-01, WR-03, WR-04, IN-01..IN-05**: Phase 6 hardening list (WR-01 together with a per-element attribute allowlist for the stored Contents; IN-04 with the UI-07 keyboard audit).
- Review scope: the 67 production files under `src/`; tests and `scripts/smoke-phase1.ps1` were not reviewed (see 04-REVIEW.md Summary).
