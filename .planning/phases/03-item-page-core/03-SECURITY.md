---
phase: "03"
slug: "item-page-core"
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
threats_total: 27
threats_closed: 27
asvs_level: 1
block_on: high
created: "2026-12-04"
---

# Phase 3 - Security

> Retroactive record (milestone audit v1.0). Register authored at plan time (9 plans). ASVS level 1: the cited tests, scripts and code symbols were located by search at HEAD 734f0b2, and `scripts/verify.ps1` passed (2358 passed, 0 failed, 2 ignored). No auditor agent was needed at this level. All SUMMARY Threat Flags sections found report no new threats.

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| ITEM PAGE draft to store | Values reach LiteDB only through `ItemEditService.Save` | USER data |
| Keyboard/mouse in popups and dialogs | Input can bubble to window bindings and decide the fate of a draft | Input events |
| Close gestures to unsaved draft | Esc, close button, title bar, Alt+F4 | Unsaved data |
| Undo/Redo to draft and store | Page and session history must not cross | USER data |
| Smoke script to desktop and files | Injected input, sandboxed APPDATA | Input events |

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation / Evidence | Status |
|-----------|----------|-----------|----------|-------------|-----------------------|--------|
| T-3-01 | Tampering | ReminderRules.TryParseInterval, NextOccurrenceAfter | medium | mitigate | Invariant `NumberStyles.None` parse with `>= 1`, rejecting signs, decimals, exponents, group separators and non-ASCII digits; closed-form `long` arithmetic returns null past `DateOnly.MaxValue` (ReminderRulesTests tables) | closed |
| T-3-02 | Tampering | ItemEditService.Save | high | mitigate | One `DataStore.InTransaction`, `Update` must return true or the transaction rolls back; no ordering write; `FailedSave_RollsBack_AndKeepsTheSessionHistory` asserts a byte-equal store snapshot | closed |
| T-3-03 | Tampering | Session history after Save | medium | mitigate | `sessionHistory.Clear()` after the commit only (D-13), so an Undo can never overwrite saved work; a failed Save keeps the history (`Save_EmptiesTheSessionHistory_AfterTheCommit`, `FailedSave_...`) | closed |
| T-3-04 | Tampering | Blank Title or invalid Reminder reaching the store through a view bug | medium | mitigate | Core validation in `Save` (ArgumentException before the transaction), independent of the UI's disabled Save (ASVS V5) | closed |
| T-3-05 | Denial of service | PopupKeyboard Esc handling | medium | mitigate | Esc in a popup is handled in PreviewKeyDown and closes only the popup; `EscInsideThePopup_ClosesOnlyThePopup` asserts the window binding did not run, so a popup Esc can never close the ITEM PAGE or open the unsaved-changes dialog | closed |
| T-3-06 | Tampering | DateSelectorView commit | medium | mitigate | Only a click, Enter or Space commits, deferred until the click completed; no commit on SelectedDatesChanged (`ArrowKeys_ReportNothing_EnterPicksTheKeyboardDay`, grep gate) | closed |
| T-3-07 | Tampering | Blank Title persisted | medium | mitigate | Save disabled in the page and Core validation in `ItemEditService.Save` (plan 03-01); `BlankTitle_IsAcceptedInTheDraft_DisablesSave_AndShowsTheMessage` | closed |
| T-3-08 | Information disclosure | Save failure notice | low | accept | The detail uses `StoreFailure.Describe(ex)` like every Phase 2 notice (same class as the accepted risk AR-4 / N1, local single-user desktop); no new disclosure surface | closed - risk accepted |
| T-3-09 | Repudiation | Ctrl+S while typing, Save behind a dialog | medium | mitigate | `UpdateSourceTrigger=PropertyChanged` so the draft holds what is typed (`CtrlS_SavesTheTypedTitle_WhileTheFieldHasFocus`); the proxy and the page command are disabled behind a dialog (`EditItemSaveProxy_..._NeverBehindADialogOrElsewhere`, `SaveIsDisabled_BehindAnOpenDialog`) | closed |
| T-3-10 | Tampering | First Ctrl+Z after load blanking the Title | medium | mitigate | Native undo reset after load and Save (`LoadedAndSavedText_HasNoNativeUndo`); plan 03-06 completes the focus-session scoping | closed |
| T-3-11 | Repudiation | Unsaved-changes dialog default and focus | high | mitigate | Cancel is the default result of Esc and every dismissal; the initial focus is Save, or Cancel when Save is disabled, never Discard (`Cancel_IsTheResultOfEveryDismissal`, `UnsavedDialog_InTheRealWindow_..._EscCancels`), so no keystroke drops a draft by accident | closed |
| T-3-12 | Tampering | Reminder editor interval and date | medium | mitigate | One Core grammar (`ReminderRules.TryParseInterval`) gates Confirm; no date disables it; Enter on invalid values is swallowed and the dialog stays open; Save re-validates in Core (plan 03-01) | closed |
| T-3-13 | Repudiation | Esc and "×" with unsaved changes | high | mitigate | The page CloseCommand always asks when `HasChanges`; the window proxy runs the same command (`EscWithChanges_AsksFirst_...`, `CloseButtonWithChanges_...`) | closed |
| T-3-14 | Repudiation | Window close / Alt+F4 with unsaved changes | high | mitigate | `MainWindow.Closing` is cancelled and the same flow runs (D-08; `ClosingTheWindowWithChanges_*` tests) | closed |
| T-3-15 | Tampering | Discard or Cancel writing to the store | medium | mitigate | No service call on Discard or Cancel; byte-equal store snapshots in `Discard_ClosesAndWritesNothing`, `Cancel_StaysWithTheDraft`, `NoChoiceChangesTheOrdering` | closed |
| T-3-16 | Denial of service | Close-flow re-entrancy, a window that cannot close in tests or smoke | medium | mitigate | AsyncRelayCommand blocks concurrent runs, one unsaved dialog at a time, the window re-closes from the dispatcher (never inside Closing), MainWindowHost discards a dirty page at the end of a test, and a clean page closes at once (smoke `CloseMainWindow` unaffected) | closed |
| T-3-17 | Tampering | Undo across a Save | high | mitigate | Save clears the page history and the service clears the session history after the commit (D-13); `SuccessfulSave_EmptiesBothHistories`, `SaveWhileTyping_LeavesNoStepBehind` | closed |
| T-3-18 | Tampering | Shortcut routing between page, session and native undo | medium | mitigate | One router per shortcut: ITEM PAGE -> native (text focused) or page history; other pages -> the session commands with their Phase 2 confirmations; nothing behind a dialog (`UndoAndRedo_OnTheItemPage_RunThePageHistory`, `ShortcutBindings_OpenTheSameConfirmation`); the session history stays unavailable on the ITEM PAGE | closed |
| T-3-19 | Tampering | Native undo reaching back across a focus change, a page Undo or a Save | medium | mitigate | `IsUndoEnabled` reset on blur, after restore and after Save (`NativeUndo_IsEmptyAfterLeaving_AfterPageUndo_AndAfterSave`) | closed |
| T-3-20 | Denial of service | Esc inside the Priority or Deadline popup | medium | mitigate | `PopupKeyboard` handles the first Esc; `EscInsideTheSelector_ClosesOnlyTheSelector` and `EscInThePriorityPopup_ClosesOnlyThePopup` assert the page stays open and no unsaved-changes dialog appears | closed |
| T-3-21 | Tampering | Deadline edit changing the Reminder (or the reverse) | medium | mitigate | `Edit` applies a `with` expression on one field only; `ClearDeadline_OnlyWhenSet_...` and `SetDeadline_ChangesOnlyTheDraftDeadline_...` assert the Reminder is untouched | closed |
| T-3-22 | Tampering | RefreshReminder | medium | mitigate | Available only when `ReminderRules.IsRefreshable` on the draft (expired, recurring, next occurrence exists), re-checked when it runs; overflow returns no refresh; changes the draft only (`Refresh_*` tests) | closed |
| T-3-23 | Tampering | Reminder edits changing the Deadline | medium | mitigate | `Edit` with a `with` expression on `Reminder` only; `SettingAReminder_ChangesOnlyTheDraftReminder_...`, `ClearReminderX_...` assert the Deadline is unchanged | closed |
| T-3-24 | Tampering | Send-Keys, Send-Text, Invoke-MouseClick, Invoke-MouseDoubleClick | medium | mitigate | Every input helper calls `Assert-Foreground` immediately before sending and refuses covered points (`Assert-PointReachable`); the authoritative run is done by the USER on an idle desktop (Task 3) | closed |
| T-3-25 | Information disclosure | New-Sandbox, Start-Todo2026 | medium | mitigate | APPDATA points into a fresh %TEMP% sandbox, the exe folder is copied and its Data folder removed before launch (plan 02-14), so no scenario reads or writes the USER's settings or data | closed |
| T-3-26 | Denial of service | D-08 window close in the smoke | low | mitigate | Every step except the explicit window-close check ends with a clean page, so `Stop-Todo2026` exits at once; the window-close step answers Discard and asserts exit code 0 within 15 s | closed |
| T-3-SC (9 plans) | Tampering | npm/pip/cargo/NuGet installs | high | mitigate | No `*.csproj` or package props commit between 2026-11-15 and 2026-11-19 | closed |

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| AR-1 | T-3-08 | Same class as the accepted Phase 1 risk AR-4: local single-user desktop, no new disclosure surface | Plan 03-03 disposition | 2026-11-15 |

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2026-12-04 | 27 | 27 | 0 | gsd-secure-phase (orchestrator, L1) |

## Sign-Off

- [x] All threats have a disposition
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2026-12-04
