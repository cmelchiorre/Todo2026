---
phase: 02-backlog-core
plan: 14
subsystem: smoke
tags: [smoke, uia, sendkeys, mouse, dpi, powershell, e2e]
requires: [02-08, 02-09, 02-10, 02-11, 02-12, 02-13]
provides:
  - scripts/smoke-phase1.ps1 scenarios CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence (13 scenarios with the seven Phase 1 ones)
  - real-input helpers (DPI-aware mouse, SendKeys, foreground / topmost / covered-point / cursor-readback guards, throw-away sandboxes)
  - end-to-end re-check, on the published exe, of the fixes of plans 02-08, 02-11, 02-12 and 02-13
affects: [phase-03-item-page, phase-06-polish]
tech-stack:
  added: []
  patterns: [one PowerShell process per scenario, sandboxed APPDATA and a copied exe folder without Data, real input only to the foreground Todo2026 window]
key-files:
  created: []
  modified:
    - scripts/smoke-phase1.ps1
key-decisions:
  - 'Reorder uses four cards, not five: at 200 % scaling the visible list is 883 px high and a card plus gap is 208 px, so a fifth grip is cut off. Assert-CardInViewport fails loudly instead of missing silently.'
  - 'Every scenario launches the app with the mouse pointer on the PRIMARY monitor and Set-Foreground refuses a window whose centre is elsewhere (see Deviations 3).'
  - 'The authoritative -Scenario All run is the USER''s (plan Task 3, blocking-human); the executor and the orchestrator ran the scenarios one at a time while developing.'
requirements-completed: [BKLG-01, BKLG-03, BKLG-04, BKLG-06, BKLG-07, BKLG-09, BKLG-10, BKLG-17, DASH-03, APP-05, APP-06]
completed: 2026-11-15
status: complete
commits: 4
plan_head_before: 9582e5e9a450916a235822442d2650eb9ff37e9c
plan_head_after: f04391c
actuals:
  tasks: 3
  commits: 4
---

# Phase 2 Plan 14: Phase 2 smoke scenarios on the published build Summary

`scripts/smoke-phase1.ps1` now runs thirteen scenarios on a real exe with real keyboard and mouse input. The six new ones re-check, end to end, the Phase 2 success criteria and the fixes of the gap plans (dialog Tab cycle and Esc focus, Esc and Ctrl+N during a captured drag, the Undo/Redo confirmations). The USER's authoritative run on the published build ended with `SMOKE PASSED` and the line `Scenarios run: Launch, FirstRun, SecondRun, Navigation, Theme, InvalidSettings, Unavailable, CreateItem, ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence`.

## What was built

- **Helpers:** UIA element lookup and focus waits, `SendKeys` text and key helpers (metacharacters escaped), `SetProcessDPIAware`, a DPI-aware injected mouse click and multi-step drag (`Invoke-MouseDrag`, with a `WhileHeld` hook to press keys mid-drag), per-scenario sandboxes under `%TEMP%` whose copied `Data` folder is removed before the first launch (no scenario reads or writes the USER's data).
- **CreateItem:** Ctrl+N opens the capture dialog with focus in `Capture.Title`; Tab visits Description, Cancel, Create and wraps; Esc closes it and focus returns to New item; the same with a real click; Enter creates and opens the ITEM PAGE without the menu (UAT gaps 1 and 2).
- **ArchiveDelete, Ordering:** archive the middle card, Undo restores it in place without a confirmation, Delete removes at once; SCHEDULED then Default order puts a card first, the Undo tooltip reads `Undo: Default order`, the order survives a relaunch (BKLG-09).
- **Reorder:** a DPI-aware mouse drag stores one `Move '<Title>'` step, Ctrl+Z restores it, a real Esc and a real Ctrl+N during a captured drag cancel it with no step added (review IN-04, plan 02-11).
- **UndoRedo:** Undo of a Create shows the confirmation with the exact spec text, Cancel keeps the card, Confirm removes it, Redo restores it without asking, the shortcuts open the same dialog (plans 02-12 and 02-13).
- **Persistence:** three ITEMs created through the UI are in the same order after a clean close (exit code 0) and relaunch (BKLG-01).

## Tasks and commits

| Task | Commit | Notes |
| ---- | ------ | ----- |
| 1 Tracer: sandbox without copied data, input helpers, CreateItem with the real keyboard | 89e2267 | PASS on the Debug build and on the published exe |
| 2 ArchiveDelete, Ordering, Reorder, UndoRedo, Persistence | a57b738 | each PASS on the published exe, three runs in a row |
| 3 USER runs the smoke on the published build, hands off | e0b78e0, f04391c | first USER run FAILED at the CreateItem mouse click (Deviations 3); second USER run PASSED all thirteen |

## Deviations from Plan

1. **[Rule 3] Reorder uses four cards, not five** (see key-decisions). Every plan assertion is kept, adapted to four cards.
2. **Extra helpers** beyond the plan's list (`Wait-CardTitles`, `Wait-HelpText`, `Wait-Enabled`, `Assert-StaysAbsent`, `Test-Shown`, `Get-CardElement`, `Wait-CardsStable`, `Get-CardPoint`, `Get-CardGrip`, `Assert-CardInViewport`, `Assert-PointInWindow`); `Set-Foreground` uses AttachThreadInput + SetForegroundWindow and sends no key to another window; the button release in the `finally` of `Invoke-MouseDrag` is deliberately sent without the foreground check (leaving the button down would be worse).
3. **[Rule 1/3, found by the USER's first Task 3 run] The window can open off-screen.** `Capture.Title not found within 10 seconds` was the symptom of a real click that missed: the click point was (9377, -226) on a virtual desktop 8960 x 2160. Measured on the USER's machine (primary 2560x1600 at 200 %, a 4K secondary at 200 % to its right): when the mouse pointer is on the secondary monitor at launch, the app's first window is created with `GetDpiForWindow` = 96 and a size of 5120x3200 physical, partly off-screen; with the pointer on the primary monitor it opens at DPI 192, 2560x1600. Fixes in the script only (commits e0b78e0, f04391c): `Start-Todo2026` moves the pointer to the primary monitor first; `Set-Foreground` refuses a window whose centre is not on the primary monitor and then sets it always-on-top for the scenario; real clicks and drags refuse a point that another window covers (`Assert-PointReachable`) or where the cursor cannot be placed (`Move-Cursor` reads it back). The product behaviour itself is recorded as an open concern in STATE.md (not changed here: outside this plan, it would stale the verification).
4. **Not validated by the orchestrator's own post-fix run:** two re-runs by the orchestrator after the first fix failed because keys and mouse movement from the USER reached the desktop during them (`siPO` typed into the Title field; the window lost the foreground). The USER's second run is the authoritative evidence.

## Decisions needing spec update

None from this plan (`.specs/` untouched). Two candidates for the spec owner, both product-side and not decided here: (a) a statement in `ui-ux-specs.md` that the main window opens fully inside the monitor work area whatever monitor the pointer was on at launch; (b) the default window size (1280x800 DIPs) is exactly the size of a 2560x1600 monitor at 200 %, so on such a screen the window is taller than the work area (top edge 48 px above the screen at CenterScreen).

## Carried forward

- Phase 6 (polish) or a small gap plan: clamp the first window to the work area of its monitor and handle the initial DPI change (see STATE.md concerns).
- Plan 02-14 re-ran the human checks of 02-08 (dialog Tab and Esc focus), 02-11 (Esc / Ctrl+N during a drag), 02-12 and 02-13 (confirmations) with real input; the remaining visual-only checks (menu highlight look of 02-09) stay on the UAT list.

## Human checks (end of phase)

The USER performed Task 3 itself: the run of `scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All` ended with `SMOKE PASSED` (second attempt; output in the conversation). The optional 150 % scaling run for research assumption A3 was not done; the Reorder scenario stops with a clear message if the window is too small to show its four cards.

## Known Stubs

None.

## Threat Flags

None new. The harness only sends input to the foreground Todo2026 window under test, in a throw-away sandbox (T-2-38).

## Verification

- `scripts/verify.ps1` printed `VERIFY PASSED` (443 passed, 2 skipped, 0 failed) on the merged `main` before this plan's script changes (no product code was changed by this plan).
- USER run on the published build: 13 scenarios `PASS`, final `SMOKE PASSED`, `Scenarios run:` line lists all thirteen in order.

## Self-Check: PASSED
