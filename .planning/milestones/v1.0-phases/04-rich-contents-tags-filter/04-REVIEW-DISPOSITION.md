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

## Addendum: source changed after the review (UAT fixes)

The review ran on commit 88b9968. The USER's manual UAT then led to small fixes (commits 60e74fa, 87e6a4c, 68e7416: 7 production files, +85 / -7 lines): badge icon colour (TagBadge.RemoveButton takes its Foreground from the badge; SETTINGS pencil and x use it), a labelled Default / None choice and a stronger outline for the colour swatches, a 1 s (was 300 ms) typing pause before the Contents are serialized, and Enter on a TAG dialog swatch confirming. The reviewer was not run again; the assistant read the whole diff instead (no finding):

- no new input path to storage or the file system; the Enter handler only runs the existing ConfirmCommand when CanExecute is true;
- the 1 s debounce keeps every forced sync (Save, Close, Undo, Redo, focus loss), so the only window is a crash within 1 s of the last keystroke;
- the new XAML uses design tokens only, and the colour palette lists stay frozen, shared brushes.

Tests added with the fixes (1123 passed, 0 failed, 2 skipped): badge buttons take the badge text colour (checked to fail without the fix), Default / None are named choices, Enter on a swatch confirms or, with a blank name, does nothing.

## Addendum: WR-01 confirmed by the security audit

The security auditor reproduced WR-01 with a probe (see 04-SECURITY.md R-1): a stored `Foreground="ContextColor http://..."` passes the allowlist and makes `XamlReader.Parse` send an outbound request and block the UI thread. Severity medium (non-blocking at block_on high), but the per-element attribute allowlist must be done in Phase 6 hardening and in any case before any Phase 5 import or link activation.
