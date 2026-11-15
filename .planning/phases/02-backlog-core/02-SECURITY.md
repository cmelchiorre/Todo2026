---
phase: "02"
slug: "backlog-core"
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
threats_total: 52
threats_closed: 52
asvs_level: 1
block_on: high
created: "2026-11-15"
---

# Phase 2 - Security

> Per-phase security contract: threat register, accepted risks, and audit trail.
> Verified at HEAD e745f75 (ASVS level 1, block_on high). Register authored at plan time (14 plans, 38 threats plus 14 supply-chain rows). All 14 SUMMARY Threat Flags sections report no new threats.

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| USER input to ITEM text | Title/Description typed or pasted, shown on cards | Free text |
| Keyboard/mouse to window commands | Window-level shortcuts, drag, dialogs | Input events |
| Session history to store | Undo/Redo restores snapshots into LiteDB | USER data |
| Exceptions to UI notices | Failure details become visible text | Exception text |
| Smoke harness to desktop | Script injects real keyboard/mouse input | Input events, sandbox files |

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation / Evidence | Status |
|-----------|----------|-----------|----------|-------------|-----------------------|--------|
| T-2-01 | Tampering | BacklogService.Create | high | mitigate | Insert plus ordering inside one DataStore.InTransaction (BacklogService.cs); Create_BlankTitle_Throws_AndWritesNothing exists | closed |
| T-2-02 | Denial of Service | Oversized Title/Description | low | accept | Accepted: size failure is a rolled-back failed persist; no cap without spec decision (AR-1) | closed - risk accepted |
| T-2-03 | Information Disclosure | Create failure notice | low | mitigate | Notices built from StoreFailure.Describe + 'Your data is unchanged.' (12 call sites); see note N1 | closed |
| T-2-04 | Tampering | Window shortcuts behind a dialog | medium | mitigate | DashboardViewModel.cs:69,81,86 CanExecute include !Dialogs.IsOpen; WindowShortcuts_CannotExecute_WhileADialogIsOpen exists | closed |
| T-2-05 | Tampering | Mouse/Tab behind the dialog | medium | mitigate | Scrim and Cycle navigation; Scrim_CoversTheMenu, Tab_StaysInsideTheDialogPanel exist | closed |
| T-2-06 | Denial of Service | ParseGesture(Esc) | high | mitigate | ActionKeyBindings.cs:52 explicit Esc to Key.Escape; EveryRegisteredShortcut_Parses exists | closed |
| T-2-07 | Tampering | ITEM PAGE factory for vanished id | low | mitigate | ShowItemPage_FactoryThrows_LeavesMenuAndPageUnchanged exists | closed |
| T-2-08 | Tampering | BacklogService.Restore half-applied | high | mitigate | Restore wraps ordering and every ITEM write in one InTransaction; RequireMatch throws and rolls back | closed |
| T-2-09 | Tampering | Stale step overwriting later work | high | mitigate | Restore checks existence both ways (RequireMatch); DeletePermanently clears history after commit (BacklogService.cs:121); Save clause deferred to Phase 3 by plan | closed |
| T-2-10 | Information Disclosure | Undo/Redo failure notices | low | mitigate | SessionHistoryCommands uses StoreFailure.Describe + 'Your data is unchanged.'; see N1 | closed |
| T-2-11 | Denial of Service | Memory of snapshot steps | low | accept | Accepted: bounded by ChangeHistory.Capacity (max 50 steps) (AR-2) | closed - risk accepted |
| T-2-12 | Denial of Service | Replaced pages kept alive | medium | mitigate | BacklogPageViewModel.Dispose unsubscribes History.Applied; DisposedPage_DoesNotReactToUndo exists | closed |
| T-2-13 | Tampering | ToggleStatus on missing/ARCHIVED ITEM | medium | mitigate | BacklogService.cs:53-57 throws before any write inside one transaction | closed |
| T-2-14 | Tampering | Double-click on card control navigating | low | mitigate | DoubleClickOnTheStatusButton_DoesNotOpenTheItem exists | closed |
| T-2-15 | Spoofing | USER text rendered on cards | low | mitigate | Card Title bound to TextBlock.Text only (BacklogCardView.xaml:70), no markup parsing | closed |
| T-2-16 | Tampering (data loss) | Deletion without explicit choice | high | mitigate | Single call site of DeletePermanently: Delete branch of the dialog result (BacklogPageViewModel.cs:248); ItemDeletion_HasExactlyOneUserPath, DefaultChoice_DeletesNothing exist | closed |
| T-2-17 | Tampering | UI nudging toward Delete | medium | mitigate | ArchiveHasInitialFocus_DeleteIsNotTheAccent exists | closed |
| T-2-18 | Tampering | Stale history after Delete | high | mitigate | history.Clear() after the transaction commits (BacklogService.cs:121); failed Delete throws before Clear | closed |
| T-2-19 | Repudiation | No deletion record | low | accept | Accepted: single-user local app, dialog names the ITEM (AR-3) | closed - risk accepted |
| T-2-20 | Tampering | Expiry on wrong day (UTC/local) | low | mitigate | BacklogService.Today() uses TimeProvider.GetLocalNow() (line 20); no DateTime.Now/UtcNow in src | closed |
| T-2-21 | Tampering | No-op Default order writing | low | mitigate | SequenceEqual check returns before any write (ApplyDefaultOrder) | closed |
| T-2-22 | Tampering | MoveItem out-of-range/stale | low | mitigate | Range check 0..N-1, unknown id throws, same index no-op, all before any write | closed |
| T-2-23 | Denial of Service | Drag leaves UI stuck | medium | mitigate | Unloaded_DuringADrag_CleansUp and AfterCompletionOrCancel tests exist (single EndDrag path) | closed |
| T-2-24 | Tampering | DialogOverlay focus restore | medium | mitigate | DialogOverlay.xaml.cs:70 ReferenceEquals guard drops restore when overlay is shown again; ANewDialogOpenedBeforeTheRestore_KeepsItsInitialFocus exists | closed |
| T-2-25 | Denial of Service | Focus after close | low | mitigate | Focus_FallsBackToThePage_WhenTheInvokerIsGone exists | closed |
| T-2-26 | Spoofing | Menu/input focus indicators | low | mitigate | FocusVisualTests present in test project (ring on control bounds, keyboard focus only) | closed |
| T-2-27 | Information Disclosure | Refresh/ITEM PAGE failure notices | low | mitigate | Guarded paths use StoreFailure.Describe; see N1 and AR-4 carry-over | closed |
| T-2-28 | Tampering | Undo/Redo reporting after committed restore | medium | mitigate | Failure notice only when History.Undo/Redo itself throws (SessionHistoryCommands); 02-10 Task 1 tests present | closed |
| T-2-29 | Denial of Service | Constructor subscription | low | mitigate | BacklogPageViewModel subscribes after first Refresh; ConstructorFailure_LeavesNoSubscriberOnTheSessionHistory exists | closed |
| T-2-30 | Tampering | CardReorderController drop stale index | medium | mitigate | Drop reads current index from id; list change cancels the drag (02-11 Task 1 tests present) | closed |
| T-2-31 | Tampering | MoveItem behind a dialog | medium | mitigate | BacklogPageViewModel.MoveItem returns when _dialogs.IsOpen (line 192); DropWhileADialogIsOpen_MovesNothing, OpeningADialog_ReleasesAMouseCaptureHeldBehindIt exist | closed |
| T-2-32 | Denial of Service | Drag feedback failure | low | mitigate | Task 3 tests present; EndDrag cancellation path | closed |
| T-2-33 | Tampering | SessionHistoryCommands confirm path | medium | mitigate | ReferenceEquals(_history.NextUndo/NextRedo, step) re-check after the dialog (SessionHistoryCommands.cs:107,168); HistoryChangedWhileTheDialogWasOpen_ConfirmChangesNothing exists | closed |
| T-2-34 | Tampering | Undo/Redo that removes an entity | medium | mitigate | HistoryConfirmation.IsRequired gates ShowAsync before running; a false result returns; UndoOfCreate_AsksFirst_AndCancelChangesNothing, ShortcutBindings_OpenTheSameConfirmation exist | closed |
| T-2-35 | Elevation of Privilege | Undo/Redo Execute | medium | mitigate | ExecuteUndoAsync/ExecuteRedoAsync re-check IsAvailable and _dialogs.IsOpen (lines 93,156); UndoBehindAnOpenDialog_DoesNothing exists | closed |
| T-2-36 | Information Disclosure | Confirmation text | low | accept | Accepted: USER's own text on a local desktop, nothing leaves the process (AR-5) | closed - risk accepted |
| T-2-37 | Tampering | Smoke Send-Keys/Invoke-MouseClick/Invoke-MouseDrag | medium | mitigate | scripts/smoke-phase1.ps1: Assert-Foreground (line 688) called immediately before every send, plus point-in-window/reachable and cursor readback guards | closed |
| T-2-38 | Information Disclosure | New-Sandbox/Start-Todo2026 | medium | mitigate | New-Sandbox: GUID folder in %TEMP%, exe folder copied, copied Data folder removed; Start-Todo2026 sets APPDATA to the sandbox (lines 29-65); sandbox removed afterwards | closed |
| T-2-SC (02-01) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-01; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-02) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-02; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-03) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-03; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-04) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-04; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-05) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-05; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-06) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-06; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-07) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-07; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-08) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-08; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-09) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-09; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-10) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-10; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-11) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-11; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-12) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-12; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-13) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-13; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |
| T-2-SC (02-14) | Tampering | NuGet installs | high | mitigate | No package added in plan 02-14; Directory.Packages.props and csproj files unchanged since a6a36f9 (Phase 1 scaffold) | closed |

## Accepted Risks Log

| ID | Threat | Rationale |
|----|--------|-----------|
| AR-1 | T-2-02 | Oversized text fails as a rolled-back persist and is reported; no length cap without a spec decision |
| AR-2 | T-2-11 | Snapshot memory bounded by ChangeHistory.Capacity (max 50 steps) |
| AR-3 | T-2-19 | Single-user local app (architecture 1.6); no audit trail specified; the dialog names the ITEM |
| AR-4 (Phase 1) | T-2-27 carry-over | Raw Exception.Message in the unhandled-UI-exception notice (App.xaml.cs:81) remains the USER-accepted Phase 1 risk (01-SECURITY.md AR-4); Phase 2 guarded paths keep exceptions away from it |
| AR-5 | T-2-36 | Confirmation shows the USER's own text on a local desktop |

AR-1, AR-2, AR-3 and AR-5 were declared with disposition accept in the plan-time threat models; AR-4 is the USER's prior acceptance of 2026-11-11.

## Auditor Notes

- N1 (informational, below the block threshold): StoreFailure.Describe falls back to "The system reported: " + exception.Message for unrecognised exception types (StoreFailure.cs:44), and SettingsFile.cs:141,146 return ex.Message. Type names and stack traces are not shown, so T-2-03/10/27 as worded hold, but the message of an unrecognised exception can reach a notice. Same residual class as Phase 1 AR-4 (local path or system text on a single-user machine). No action required; the USER may extend AR-4 to cover it.
- N2: Mitigations were verified by reading the guarding code and confirming the named tests exist. Test pass state rests on scripts/verify.ps1 (443 tests, per orchestrator); tests were not re-run by this audit.
- N3: The smoke script (smoke-phase1.ps1, which also holds the Phase 2 scenarios) was read, not executed.

## Security Audit Trail

| Date | Threats found | Closed | Open | Run by |
|------|---------------|--------|------|--------|
| 2026-11-15 | 52 | 52 | 0 | secure-phase (HEAD e745f75) |
