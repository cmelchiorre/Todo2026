---
phase: 03-item-page-core
fixed_at: 2026-12-04
review_path: .planning/phases/03-item-page-core/03-REVIEW.md
findings_in_scope: 5
fixed: 5
skipped: 0
status: all_fixed
---

# Phase 3: Review Fix Report

Fixed in 4bace82 by the orchestrator. `scripts/verify.ps1`: 2363 passed, 0 failed, 2 ignored.

| Finding | Fix | Test |
|---------|-----|------|
| CR-01 | `SingleLinePaste` on the four single-line boxes; `SingleLine` covers every line-break character | Phase3ReviewFixTests (pasting event raised directly) |
| CR-02 | `App.OnSessionEnding` refuses the session end while a draft or a write is pending, then runs the normal close | none: a real Windows session end was not exercised |
| WR-01 | Discard restores the saved draft and clears the page history | Discard_ResetsTheDraftAndThePageHistory |
| WR-02 | A draft refused by Core shows its own reason | ARefusedDraft_NamesItsReason_NotABadPath |
| WR-03 | A minimized window is restored and activated before the question | none |

IN-01..IN-04 deferred (info findings out of fix scope, as in Phase 6).

## Spec change awaiting the USER (not applied)

CR-02 extends *Close ITEM PAGE*. Proposed for `.specs/system-use-cases.md` (version bump), in that use case's Additional Information:

```diff
+* A Windows logoff, shutdown or restart while there are unsaved changes is refused, and the application asks as for a close of its window.
```

## Found during UAT (not part of the review)

A real mouse click on some calendar days did nothing: the release was resolved with `VisualTreeHelper.HitTest`, which also sees the hidden year view over the month grid. Fixed in 285e817 (`InputHitTest`). The same selector serves the Reminder editor and the Export dates.
