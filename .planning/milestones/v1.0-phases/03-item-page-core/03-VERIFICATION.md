---
phase: 03-item-page-core
verified: 2026-12-04T09:22:10Z
status: human_needed
score: "5/8 must-haves verified (5/5 ROADMAP success criteria; session-end guard behaviour-unverified; 0/2 plan backstop truths, abstained as insufficient_spec)"
covered_files: [".planning/phases/03-item-page-core/03-01-PLAN.md",".planning/phases/03-item-page-core/03-01-SUMMARY.md",".planning/phases/03-item-page-core/03-02-PLAN.md",".planning/phases/03-item-page-core/03-02-SUMMARY.md",".planning/phases/03-item-page-core/03-03-PLAN.md",".planning/phases/03-item-page-core/03-03-SUMMARY.md",".planning/phases/03-item-page-core/03-04-PLAN.md",".planning/phases/03-item-page-core/03-04-SUMMARY.md",".planning/phases/03-item-page-core/03-05-PLAN.md",".planning/phases/03-item-page-core/03-05-SUMMARY.md",".planning/phases/03-item-page-core/03-06-PLAN.md",".planning/phases/03-item-page-core/03-06-SUMMARY.md",".planning/phases/03-item-page-core/03-07-PLAN.md",".planning/phases/03-item-page-core/03-07-SUMMARY.md",".planning/phases/03-item-page-core/03-08-PLAN.md",".planning/phases/03-item-page-core/03-08-SUMMARY.md",".planning/phases/03-item-page-core/03-09-PLAN.md",".planning/phases/03-item-page-core/03-09-SUMMARY.md","scripts/smoke-phase1.ps1","src/Todo2026.App/App.xaml.cs","src/Todo2026.App/CompositionRoot.cs","src/Todo2026.App/Resources/Icons.README.md","src/Todo2026.App/Resources/Styles/Buttons.xaml","src/Todo2026.App/Resources/Styles/Calendar.xaml","src/Todo2026.App/Resources/Styles/Popup.xaml","src/Todo2026.App/Resources/Theme.xaml","src/Todo2026.App/Resources/Tokens/Icons.xaml","src/Todo2026.App/Resources/Tokens/Tokens.xaml","src/Todo2026.App/Services/DateText.cs","src/Todo2026.App/Services/SessionHistoryCommands.cs","src/Todo2026.App/ViewModels/BacklogCardViewModel.cs","src/Todo2026.App/ViewModels/DashboardViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/CaptureItemDialogViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/ReminderEditorDialogViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/UnsavedChangesDialogViewModel.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.cs","src/Todo2026.App/Views/DateSelectorView.xaml","src/Todo2026.App/Views/DateSelectorView.xaml.cs","src/Todo2026.App/Views/DialogOverlay.xaml","src/Todo2026.App/Views/Dialogs/CaptureItemDialogView.xaml","src/Todo2026.App/Views/Dialogs/ReminderEditorDialogView.xaml","src/Todo2026.App/Views/Dialogs/ReminderEditorDialogView.xaml.cs","src/Todo2026.App/Views/Dialogs/UnsavedChangesDialogView.xaml","src/Todo2026.App/Views/Dialogs/UnsavedChangesDialogView.xaml.cs","src/Todo2026.App/Views/ItemPageView.xaml","src/Todo2026.App/Views/ItemPageView.xaml.cs","src/Todo2026.App/Views/MainWindow.xaml.cs","src/Todo2026.App/Views/PopupAnchorToggle.cs","src/Todo2026.App/Views/PopupKeyboard.cs","src/Todo2026.App/Views/SingleLinePaste.cs","src/Todo2026.Core/Actions/ActionRegistry.cs","src/Todo2026.Core/Backlog/ItemDraft.cs","src/Todo2026.Core/Backlog/ItemEditService.cs","src/Todo2026.Core/Backlog/ReminderRules.cs","tests/Todo2026.Tests/ActionKeyBindingsTests.cs","tests/Todo2026.Tests/ActionRegistryConformanceTests.cs","tests/Todo2026.Tests/BacklogPageViewModelTests.cs","tests/Todo2026.Tests/CompositionRootTests.cs","tests/Todo2026.Tests/CreateItemFlowTests.cs","tests/Todo2026.Tests/DashboardViewModelTests.cs","tests/Todo2026.Tests/DateSelectorViewTests.cs","tests/Todo2026.Tests/ItemDialogsViewTests.cs","tests/Todo2026.Tests/ItemDraftTests.cs","tests/Todo2026.Tests/ItemEditServiceTests.cs","tests/Todo2026.Tests/ItemPageCloseTests.cs","tests/Todo2026.Tests/ItemPageFlowTests.cs","tests/Todo2026.Tests/ItemPageHistoryTests.cs","tests/Todo2026.Tests/ItemPageViewModelTests.cs","tests/Todo2026.Tests/ItemPageViewTests.cs","tests/Todo2026.Tests/KeyboardFlowTests.cs","tests/Todo2026.Tests/Phase3ReviewFixTests.cs","tests/Todo2026.Tests/ReminderEditorDialogViewModelTests.cs","tests/Todo2026.Tests/ReminderRulesTests.cs","tests/Todo2026.Tests/SessionHistoryCommandsTests.cs","tests/Todo2026.Tests/Support/BacklogFixture.cs","tests/Todo2026.Tests/Support/MainWindowHost.cs","tests/Todo2026.Tests/Support/WpfTestHost.cs","tests/Todo2026.Tests/TabStopTests.cs","tests/Todo2026.Tests/UnsavedChangesDialogViewModelTests.cs"]
covered_digest: "v4:sha256:43f56dc32030e7f7ed8148a6e450ee3841bd863daae5f7e9a34df9696bc2745d"
behavior_unverified: 1
overrides_applied: 0
re_verification:
  previous_status: human_needed
  previous_score: "5/5 ROADMAP success criteria"
  gaps_closed:
    - "W1: ITEM-19 and ITEM-20 moved to Phase 5 (1b2a7a3)"
    - "C2, C3 and decisions D-01..D-12 recorded in the specs (1b2a7a3)"
    - "W3: ITEM rows and the Phase 3 plan list are ticked"
    - "Smoke All run on the published build at 285e817 (23/23, reported by the orchestrator, assistant-run)"
  gaps_remaining: []
  regressions: []
behavior_unverified_items:
  - truth: "A Windows logoff, shutdown or restart with an unsaved draft (or a running write) is refused and the USER is asked (MVP outcome 'without ever losing my work'; 03-05 prohibition 'every way out of the application with unsaved changes asks first'; review CR-02)"
    test: "With an unsaved change on the ITEM PAGE, start a real logoff or restart"
    expected: "The session end is held, the unsaved-changes dialog is shown, Cancel keeps the application and the draft"
    why_human: "App.OnSessionEnding and MainWindow.HoldSessionEnd are present and wired, but no test calls either and UAT test 10 was skipped"
insufficient_spec_items:
  - truth: "03-08 (backstop): a long Title or Description stays on one line and scrolls inside its full-width field; the stored text is never truncated"
    reason: insufficient_spec
    evidence_seen: "MaxLines=1, AcceptsReturn=False, no MaxLength, PART_ContentHost ScrollViewer in Inputs.xaml. 03-08-SUMMARY says the scrolling is not asserted and is left to the human check; no UAT item covers it"
    flag: "unverified: human check"
  - truth: "03-09 (backstop): the USER ran verify.ps1, publish.ps1 and smoke-phase1.ps1 -Scenario All on an idle desktop and the output ends SMOKE PASSED"
    reason: insufficient_spec
    evidence_seen: "verify.ps1 2364/0/2 and smoke All 23/23 on the published build at 285e817, but run by the assistant/orchestrator, not by the USER (UAT test 6, source: automated)"
    flag: "unverified: accept the assistant run or run it"
prohibitions:
  - statement: "MUST NOT silently lose a draft: every way out of the ITEM PAGE or the application with unsaved changes asks first (03-05)"
    verdict: "partly holds (LLM judge, non-authoritative): Close, Esc and window close are tested; the Windows session end is coded but never exercised"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT write the BACKLOG ordering on Save; MUST NOT clear the session history before the commit; MUST NOT put the repository delete call text in ItemEditService.cs (03-01)"
    verdict: "holds (LLM judge)"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT apply a date on an arrow key or selection change; MUST NOT format a date with a XAML StringFormat (03-02)"
    verdict: "holds (LLM judge): ArrowKeys_ReportNothing_EnterPicksTheKeyboardDay; no date StringFormat in any view"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT persist while the USER types; MUST NOT bind Title or Description with LostFocus; MUST NOT declare a XAML KeyBinding or an unregistered shortcut (03-03)"
    verdict: "holds (LLM judge): grep finds neither LostFocus triggers nor XAML KeyBinding"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT default or focus Discard; MUST NOT return a Reminder without a date or with an interval below 1 (03-04)"
    verdict: "holds (LLM judge)"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT write on Discard or Cancel; MUST NOT call Window.Close inside Closing (03-05)"
    verdict: "holds (LLM judge): Discard_ClosesAndWritesNothing, Cancel_StaysWithTheDraft; Close is posted to the dispatcher"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT confirm a page-history step; MUST NOT let page Undo cross a Save; MUST NOT mix page and native undo in one focus visit (03-06)"
    verdict: "holds (LLM judge)"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT let popup Esc close the page; MUST NOT couple Deadline, Reminder and Priority; MUST NOT refresh a non-refreshable Reminder or persist a refresh before Save (03-07, 03-08)"
    verdict: "holds (LLM judge)"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT send smoke input to other windows, touch the USER's data, or weaken an assertion (03-09)"
    verdict: "holds (LLM judge): Assert-Foreground and sandbox in the script; no weakening seen"
    flag: "unverified-prohibition: human review recommended"
human_verification:
  - test: "With an unsaved change on the ITEM PAGE, log off or restart Windows"
    expected: "The session end is held and the unsaved-changes dialog appears; Cancel keeps the draft"
    why_human: "Never exercised (UAT test 10 skipped, no automated test)"
  - test: "Decide the pending CR-02 spec change (03-REVIEW-FIX.md) for system-use-cases.md, Close ITEM PAGE, Additional Information"
    expected: "Confirmed and recorded with a version bump (1.60 to 1.61), or rejected"
    why_human: "CLAUDE.md requires USER confirmation; .specs/ has no mention of session end"
  - test: "Type a very long Title and Description, save, reopen; shrink the window to its minimum (960 x 640) with a Deadline and an expired recurring Reminder set"
    expected: "Each field scrolls on one line, the text is complete after reopening, the top bar stays on one row"
    why_human: "Backstop truth with no test and no UAT item"
  - test: "USER pass on the real desktop (200 % dual monitor): top bar, Title pill, popups, calendar (month names, month navigation), Reminder dialog, focus rings; outside click and a second click on the control close a popup; Ctrl+Z, Ctrl+Y in and out of a text field"
    expected: "Matches ui-ux-specs 1.2-1.4, 1.11, 2.4"
    why_human: "Visual and real-input judgement; UAT items 1-5 and 8 rest on assistant screenshot, test and smoke evidence only"
  - test: "Paste multi-line text with Ctrl+V into Title, Description and the capture dialog"
    expected: "All lines arrive, line breaks as single spaces"
    why_human: "CR-01 tests raise the pasting event directly; no real clipboard paste was made"
  - test: "With unsaved changes, minimize the window and choose Close window from the taskbar"
    expected: "The window is restored and shows the unsaved-changes dialog"
    why_human: "WR-03 fix has no test and no UAT item"
  - test: "Accept the assistant-run verify/publish/smoke as satisfying the 03-09 USER-run backstop, or run it"
    expected: "Accepted (override) or SMOKE PASSED"
    why_human: "The plan truth names the USER as the actor"
  - test: "Decide IN-02: Refresh availability is not re-evaluated by an action that leaves the draft unchanged, while Set ITEM Reminder says it is evaluated 'when an action runs'"
    expected: "Fix the code or reword the spec"
    why_human: "Spec versus code divergence; CLAUDE.md requires flagging, not picking"
  - test: "Review the judgment-tier prohibitions listed in the frontmatter (autonomous mode, verdicts are non-authoritative)"
    expected: "Confirmed or objected"
    why_human: "Judgment-tier items are never passed silently"
audit_acknowledged:
  milestone: v1.0
  at: 2026-12-04
  status: human_needed
---

# Phase 3: ITEM Page Core Verification Report

**Phase Goal:** As the USER, I want to open an ITEM and edit its Title, Description, Priority, Deadline and Reminder in an unsaved draft that I can save, undo or discard, so that I can refine ITEMs without ever losing or half-saving my work. (MVP mode)
**Verified:** 2026-12-04T09:22:10Z
**Status:** human_needed
**Re-verification:** Yes. The previous report (2026-11-18) had no `gaps:`, so all truths were checked again in full against the current code, which Phases 4 to 6 have since changed.
**Commit verified:** 473578d (code identical to 285e817; the later commit adds only 03-UAT.md)

**Evidence basis.** `verify.ps1` (2364 passed, 0 failed, 2 ignored) and smoke All (23/23 on the published build) were reported by the orchestrator at 285e817; I did not re-run them and did not run the app. I ran the non-WPF Phase 3 test classes with `dotnet test --no-build`: 190 passed, 0 failed. The two ignored tests (FontTests, IconTests) are not Phase 3 behaviour tests.

**MVP format note.** `user-story.validate` rejects the goal because it starts "As the USER," and not "As a ...". As for Phases 4 to 6, it is a user story in substance and verification went ahead.

## User Flow Coverage

User story: "As the USER, I want to open an ITEM and edit its Title, Description, Priority, Deadline and Reminder in an unsaved draft that I can save, undo or discard, so that I can refine ITEMs without ever losing or half-saving my work."

| Step | Expected | Evidence | Status |
|------|----------|----------|--------|
| Open an ITEM | Top bar and full-width column, stored values shown | `ItemPageView.xaml:20-240`; draft seeded by `ItemDraft.From(item)` | VERIFIED |
| Edit Title and Description | Draft only; blank Title disables Save | `ItemPageViewModel.cs:114,141`; `ItemPageView.xaml:207,232` | VERIFIED |
| Edit Priority, Deadline, Reminder | Each is a draft change and one page step | `ItemPageViewModel.Properties.cs:35,79-162` | VERIFIED |
| Save | One transaction, histories emptied | `ItemEditService.cs:72,95,107`; `ItemPageViewModel.cs:145-183` | VERIFIED |
| Undo, Redo | Page history, or native undo in a focused field | `ItemPageViewModel.History.cs:97,148`; `DashboardViewModel.cs:133` | VERIFIED |
| Discard or Cancel | Nothing written | `ItemPageViewModel.Close.cs:56-110` | VERIFIED |
| Outcome: never half-saved | Failed or refused Save rolls back and keeps the draft | `FailedSave_RollsBack_AndKeepsTheSessionHistory`, `FailedSave_KeepsBothHistories` | VERIFIED |
| Outcome: never lost | Every way out asks first | Close, Esc and window close tested; Windows session end coded (`App.xaml.cs:29`, `MainWindow.xaml.cs:139`) but not exercised | PRESENT, BEHAVIOUR UNVERIFIED |

## Goal Achievement: Observable Truths

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | SC1: top bar and column, placeholders, blank Title disables Save and is signalled, Description optional | VERIFIED | Order Close `:20`, Priority `:33`, Deadline `:81`, Reminder `:127`, Undo/Redo `:191`, Save `:193`; pill `:227`. `TopBar_HasTheSpecOrder_...`, `Column_IsFullWidth_...`, `BlankTitle_IsAcceptedInTheDraft_...` |
| 2 | SC2: Priority, Deadline set/clear, Reminder with interval validation, refresh, independence | VERIFIED | `Properties.cs:79-162`; `ReminderRules.cs`; `ReminderRulesTests`, `PriorityAndDeadline_NeverAffectEachOther`, `Refresh_*`, `EveryDayOfTheGrid_IsFoundUnderItsOwnCenter` |
| 3 | SC3: Ctrl+S saves all, sets LastModifiedDate, no reorder, disabled when unchanged, failed save keeps draft, success empties both histories | VERIFIED | `ItemEditService.cs:30-107`; `Save_WritesTheDraftFields_...`, `Save_NeverReordersTheBacklog`, `SuccessfulSave_EmptiesBothHistories`, `FailedSave_KeepsBothHistories` |
| 4 | SC4: Save/Discard/Cancel on close, silent close without changes, return with updated card | VERIFIED | `Close.cs:56-95`; `Discard_ClosesAndWritesNothing`, `NoChanges_ClosesAtOnce_WithoutADialog`, `EscWithChanges_AsksFirst_...`, `ClosingTheWindowWithChanges_*`; smoke ItemEdit |
| 5 | SC5: page Undo/Redo outside text fields and by button; native undo in a focused field | VERIFIED | `History.cs`; `TextVisit_IsOneStep_...`, `CtrlZ_InTheFocusedTitle_IsNativeOnly_...`, `CtrlShiftZ_InTheFocusedTitle_IsNativeRedo` |
| 6 | A Windows session end does not drop an unsaved draft | PRESENT_BEHAVIOR_UNVERIFIED | Wired; no test, UAT skipped |
| 7 | Backstop (03-08): long single-line text scrolls and is never truncated | UNCERTAIN (insufficient_spec) | Presence only |
| 8 | Backstop (03-09): the USER ran verify, publish and smoke All | UNCERTAIN (insufficient_spec) | Run happened and passed, but not by the USER |

**Score:** 5/8 (1 present, behaviour-unverified; 2 abstained). The plan decision truths (D-01 to D-16) are covered under truths 1 to 5. No truth is FAILED.

**Suggested override for truth 8**, if the assistant run is acceptable:

```yaml
overrides:
  - must_have: "The USER ran scripts/verify.ps1, scripts/publish.ps1 and smoke-phase1.ps1 -Scenario All"
    reason: "The same runs passed at 285e817, executed by the assistant"
    accepted_by: "{USER}"
    accepted_at: "{ISO timestamp}"
```

## Changes Since the Previous Report

| Change | Check | Result |
|--------|-------|--------|
| 1b2a7a3 spec confirmations | Diff read: Title message, top bar and 28-DIP exception, dialogs, step names, native undo scope, draft wording, line breaks, window close, expiry timing | Recorded (ui-ux 1.20, use cases 1.55; now 1.25 and 1.60). ITEM-19 and ITEM-20 moved to Phase 5 |
| CR-01 paste truncation | `SingleLinePaste.cs` attached to all four boxes; `SingleLine` covers all line-break characters | Fixed; handler tested, real clipboard not |
| CR-02 session end | `App.OnSessionEnding` to `HoldSessionEnd` | Coded; not exercised; spec change pending |
| WR-01 Discard then failed page close | `_pageHistory.Clear(); Restore(_baseline)` | Fixed; `Discard_ResetsTheDraftAndThePageHistory` passes. A throwing return-page factory is not itself tested |
| WR-02 wrong failure cause | `ArgumentException { ParamName: "draft" }` shows its message | Fixed; `ARefusedDraft_NamesItsReason_NotABadPath` passes |
| WR-03 minimized close | Restore and activate in `OnClosing` | Coded; not exercised |
| 285e817 calendar click | `InputHitTest` replaces `VisualTreeHelper.HitTest` | Fixed; test over the grid plus a real smoke click. The same defect had passed the earlier verification, which is why real-input checks stay on the human list |

## Artifacts and Wiring

- `verify.artifacts` over the 9 plans: 39 of 40 pass. The one miss (03-07, pattern `SetDeadlineCommand`) is a false positive: `[RelayCommand] SetDeadline` generates it and `ItemPageView.xaml.cs` consumes it.
- `verify.key-links`: 24 of 24 verified.
- Data flow: stored ITEM to `ItemDraft` to `ItemEditService.Save` to the store; the BACKLOG page is rebuilt from the store on close. Flowing.

## Behavioural Spot-Checks and Probes

| Behaviour | Command | Result | Status |
|-----------|---------|--------|--------|
| Draft, Save, Close, history, Reminder rules, review fixes | `dotnet test --no-build`, non-WPF Phase 3 classes | 190 passed, 0 failed | PASS |
| Full suite | `verify.ps1` (orchestrator) | 2364 / 0 / 2 ignored | Reported, not re-run |
| Published build | smoke All (orchestrator) | 23/23 | Reported, not re-run |

Probe execution: no `probe-*.sh` is declared by this phase.

## Requirements Coverage

| Requirement | Status |
|-------------|--------|
| ITEM-01, ITEM-02 | SATISFIED |
| ITEM-07, ITEM-08, ITEM-09, ITEM-10 | SATISFIED (see IN-02 for the one edge of ITEM-10 timing) |
| ITEM-21, ITEM-22 | SATISFIED |
| ITEM-19, ITEM-20 | Now mapped to Phase 5; the Phase 3 parts are verified under truths 3 and 4 |

No orphaned requirement.

### Decision Coverage

All trackable CONTEXT.md decisions are honored by shipped artifacts (16/16).

## Test Quality

No Phase 3 test is skipped, no circular expected values were found, and assertions are value or behaviour level. Weak spots: the paste tests use a synthetic pasting event; CR-02 and WR-03 have no test.

## Security

03-SECURITY.md: 27/27 closed, 0 open. It was recorded at 734f0b2, before 4bace82 and 285e817. Two notes (informational): T-3-08 says the Save notice uses `StoreFailure.Describe`, but a refused draft now shows Core's own message; T-3-16 relies on `AsyncRelayCommand` blocking re-entry, which review IN-03 says does not hold for the Esc proxy (later guards make it harmless).

## Anti-Patterns and Warnings

| Item | Severity | Notes |
|------|----------|-------|
| TBD, FIXME, XXX, TODO, HACK, PLACEHOLDER in `src`, `tests`, `scripts` | none | |
| IN-02 `ItemPageViewModel.Properties.cs` `Edit` returns early without re-raising `IsRefreshAvailable` | Warning | Contradicts the "when an action runs" wording of Set ITEM Reminder; needs a USER decision |
| IN-01 window-close flow is fire-and-forget; IN-03 inaccurate re-entrancy comment; IN-04 duplicated calendar focus logic | Info | Deferred |
| REQUIREMENTS.md "By phase" counts still read Phase 3: 10, Phase 5: 11 | Info | Should be 8 and 13 after 1b2a7a3 |
| 03-REVIEW-FIX.md has an uncommitted addition (the UAT calendar defect) | Info | Commit with this report |

## Human Verification Required

1. **Windows logoff or restart with an unsaved draft.** The only unexercised path to losing work. A cheaper partial substitute would be a test calling `HoldSessionEnd()` in the window host; it would not replace the real session end.
2. **CR-02 spec change.** Confirm or reject the proposed line for Close ITEM PAGE.
3. **Long Title and Description, and the top bar at 960 x 640.**
4. **Real-desktop visual and input pass** (200 % dual monitor, popups, calendar, focus rings, Ctrl+Z and Ctrl+Y). Only assistant evidence exists.
5. **Real multi-line Ctrl+V** into the three places.
6. **Taskbar close of a minimized window** with unsaved changes.
7. **03-09 USER-run backstop:** accept the assistant run or run it.
8. **IN-02:** fix or reword.
9. **Prohibition review** (non-authoritative verdicts in the frontmatter).

## Gaps Summary

No BLOCKER: no must-have failed, no artifact is missing or a stub, no key link is broken. The five ROADMAP success criteria hold in the current code. The status is `human_needed` because the session-end guard has never been exercised, two backstop truths lack the evidence they require, and a few real-input checks and USER decisions remain.

---

_Verified: 2026-12-04T09:22:10Z_
_Verifier: Claude (gsd-verifier)_
