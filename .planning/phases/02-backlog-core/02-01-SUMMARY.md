---
phase: 02-backlog-core
plan: 01
subsystem: ui
tags: [wpf, mvvm, litedb, dialog-host, communitytoolkit-mvvm, mstest]

requires:
  - phase: 01-foundation
    provides: DataStore.InTransaction, ItemRepository, BacklogRepository, NotificationCenter, design tokens and style dictionaries
provides:
  - BacklogService.Create (ITEM inserted first plus ordering saved in one transaction)
  - Reusable in-window DialogHost, DialogOverlay and typed dialog templates (D-08)
  - CaptureItemDialogViewModel and view (blank Title rejected, placeholders, initial focus)
  - Reconciled observable BACKLOG card list, BacklogCardView and BacklogPageView header with the "New item" button
  - Button, card, dialog and input styles
  - WpfTestHost, FixedTimeProvider and BacklogFixture test support
affects: [02-02, 02-03, 02-04, 02-05, 02-06, 02-07, 02-08]

actuals:
  tokens: 19000
  tasks: 2
  commits: 3

tech-stack:
  added: []
  patterns:
    - "Dialogs: DialogViewModel<TResult> completes once (first call wins); DialogHost.ShowAsync returns Task<TResult?> and a null result means cancelled; each dialog adds one typed DataTemplate to DialogOverlay"
    - "BacklogPageViewModel.Refresh reconciles the ObservableCollection by id with Remove/Move/Insert/Update, never Clear"
    - "Core services take TimeProvider for 'today'; tests inject FixedTimeProvider"
    - "In-process view tests run on one shared STA Application thread through WpfTestHost.Run"

key-files:
  created:
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - src/Todo2026.App/Services/DialogHost.cs
    - src/Todo2026.App/ViewModels/Dialogs/DialogViewModel.cs
    - src/Todo2026.App/ViewModels/Dialogs/CaptureItemDialogViewModel.cs
    - src/Todo2026.App/ViewModels/BacklogCardViewModel.cs
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - src/Todo2026.App/Views/Dialogs/CaptureItemDialogView.xaml
    - src/Todo2026.App/Views/BacklogCardView.xaml
    - src/Todo2026.App/Resources/Styles/Dialog.xaml
    - src/Todo2026.App/Resources/Styles/Card.xaml
    - src/Todo2026.App/Resources/Styles/Inputs.xaml
    - tests/Todo2026.Tests/Support/WpfTestHost.cs
    - tests/Todo2026.Tests/Support/FixedTimeProvider.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/BacklogServiceTests.cs
    - tests/Todo2026.Tests/DialogHostTests.cs
    - tests/Todo2026.Tests/CaptureItemDialogViewModelTests.cs
    - tests/Todo2026.Tests/CreateItemFlowTests.cs
  modified:
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.App/ViewModels/DashboardViewModel.cs
    - src/Todo2026.App/Views/BacklogPageView.xaml
    - src/Todo2026.App/Views/DashboardView.xaml
    - src/Todo2026.App/CompositionRoot.cs
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - src/Todo2026.App/Resources/Theme.xaml
    - src/Todo2026.App/Resources/Tokens/Tokens.xaml
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs
    - tests/Todo2026.Tests/StoreRoundTripTests.cs
    - tests/Todo2026.Tests/CompositionRootTests.cs

key-decisions:
  - "BacklogService is a concrete Core class with constructor injection; the clock is TimeProvider (BCL), registered as TimeProvider.System (P2-01)"
  - "Capture dialog heading is 'New item'; Cancel (secondary) sits left of Create (primary) (P2-02)"
  - "Pasted line breaks in Title or Description become single spaces at confirmation; text is otherwise stored as typed (P2-03)"
  - "Brush.Scrim lives in Styles/Dialog.xaml, not Tokens.xaml, because Tokens.xaml pins exactly 13 palette colours"
  - "The failure notice is built in BacklogPageViewModel from StoreFailure.Describe plus 'Your data is unchanged.' (already in Task 1, characterized in Task 2)"

patterns-established:
  - "Create is atomic: read resolved ordering, Insert ITEM, SaveCurrentOrdering inside one DataStore.InTransaction"
  - "Automation ids only on elements with a peer (UserControl, Button, TextBox, TextBlock, ScrollViewer, ItemsControl, Thumb)"
  - "Wpf tests drive the real MainWindow through UI Automation peers (WpfTestHost.Click) against a temp-folder store"

requirements-completed: [BKLG-01, BKLG-03, BKLG-04]

coverage:
  - id: D1
    description: "The New item button opens the in-window capture dialog; Create inserts the ITEM first (OPEN, Medium, dated today) and the card appears first; it is still first after a restart"
    requirement: BKLG-03
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CreateItemFlowTests.cs#NewItemButton_CreatesTheItemFirst_AndItPersists"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogServiceTests.cs#Create_InsertsFirst_OpenMedium_DatedToday"
        status: pass
    human_judgment: false
  - id: D2
    description: "BACKLOG cards follow the persisted ordering, one per OPEN or SCHEDULED ITEM; refreshing twice keeps the same card instances and writes nothing"
    requirement: BKLG-01
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#Cards_FollowThePersistedOrdering"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#Refresh_Twice_KeepsTheSameCardInstances_AndWritesNothing"
        status: pass
    human_judgment: false
  - id: D3
    description: "A blank or whitespace Title cannot be confirmed; Cancel (also twice or after Create) creates nothing; a dialog completes only once"
    requirement: BKLG-04
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/CaptureItemDialogViewModelTests.cs"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CreateItemFlowTests.cs#CreateButton_IsDisabled_UntilTheTitleHasAVisibleCharacter"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CreateItemFlowTests.cs#CancelButton_ClosesTheDialog_AndCreatesNothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "A failed Create shows the calm notice 'The ITEM could not be created' with a plain cause and 'Your data is unchanged.', and the BACKLOG stays as it was"
    requirement: BKLG-03
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogPageViewModelTests.cs#FailedCreate_ShowsNotice_AndChangesNothing"
        status: pass
    human_judgment: true
    rationale: "The tests prove the wording shape (no exception type name, fixed ending); whether the plain cause reads as calm and non-blaming is a judgment call"
  - id: D5
    description: "Dialog look: dimmed scrim with a centred white rounded panel, grey placeholders 'Title' and 'Add a description…' with no labels, caret in Title, Create muted until a visible character is typed"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/CreateItemFlowTests.cs#TitleField_HasInitialFocus"
        status: pass
    human_judgment: true
    rationale: "Scrim opacity, panel look, placeholder colour and the muted disabled Create button are visual; the plan's human-check (run the Debug build) was not performed by the executor"

duration: 45min
completed: 2026-11-12
status: complete
plan_head_before: 30ccf4a23eafcfcb5b365a30dff1390ab9912d69
plan_head_after: 5e679e29fe59c13511b4116aad8ed34705e9b0e9
commits: 3
---

# Phase 2 Plan 1: Create New ITEM through the button path Summary

**"New item" button opens an in-window DialogHost capture dialog; BacklogService.Create inserts the ITEM first in one LiteDB transaction and the reconciled card list shows it first, with blank-Title, cancel, placeholder, focus and failure-notice rules enforced.**

## Performance

- **Duration:** about 45 min
- **Completed:** 2026-11-12T15:08Z
- **Tasks:** 2 (Task 1 tracer, Task 2 TDD with RED and GREEN commits)
- **Files modified:** 32 (1501 insertions, 51 deletions)
- **Final test count:** 148 passed, 2 ignored (baseline 118 passed, 2 ignored; +30 tests). `scripts/verify.ps1` prints `VERIFY PASSED`; the build has 0 warnings.

## Accomplishments

- `BacklogService.Create`: validates the Title (`IsNullOrWhiteSpace`), builds `Item.Create(title, description, Today())`, and inside one `DataStore.InTransaction` reads the resolved ordering, inserts the ITEM and saves `[new id, ..existing]`. Nothing is trimmed.
- Reusable modal infrastructure (D-08): `DialogHost` (one dialog at a time, `ShowAsync<TResult>`), `DialogViewModel<TResult>` (completes once, first call wins), `DialogOverlay` as the last child of `DashboardView` with typed templates, `Style.Dialog.Scrim` and `Style.Dialog.Panel`.
- BACKLOG page: header row (title, then accent "New item" button), `BacklogCardViewModel`, `Refresh()` reconciling an `ObservableCollection` by id (no `Clear`), `BacklogCardView` with automation peer `Backlog.Card`, scrollable `Backlog.Items` list with shadow-safe `Inset.CardList`.
- Capture dialog rules: Create disabled for a blank or whitespace Title, line breaks collapsed to one space, placeholders with no labels, Title focused on open, calm failure notice with an unchanged store.
- Test infrastructure for every later plan: `WpfTestHost` (one STA Application thread with Theme.xaml, `Run`/`Show`/`DoEvents`/`Find`/`Exists`/`Click`), `FixedTimeProvider`, `BacklogFixture`.

## Task Commits

1. **Task 1: Tracer, "New item" button to persisted first card** - `f6e376a` (feat)
2. **Task 2: Capture dialog rules** (TDD)
   - RED - `f474138` (test): 6 target tests failed on their planned assertions
   - GREEN - `5e679e2` (feat): all 36 tests of the touched classes pass

**Plan metadata:** the `docs(02-01)` commit that adds this SUMMARY (follows the three above).

## TDD Gate Compliance

- **RED (`f474138`):** `EmptyTitle_CreateIsDisabled`, `WhitespaceTitle_CreateIsDisabled`, `TypingAVisibleCharacter_EnablesCreate_AndRaisesCanExecuteChanged`, `LineBreaks_BecomeSingleSpaces`, `CreateButton_IsDisabled_UntilTheTitleHasAVisibleCharacter` and `TitleField_HasInitialFocus` failed with assertion failures on the planned behavior (command `dotnet test --filter ...`, exit code non-zero, 6 failed, 15 passed). `semanticAssessment`: every failure was an `Assert` on the planned behavior (CanExecute true for a blank Title, line breaks not collapsed, no initial focus); no build, discovery or fixture fault. `gsd_run check tdd-red-evidence` was not run: it has no adapter for the `dotnet test`/MSTest console report, so the evidence was assessed by hand.
- **Passing at RED, by design:** `CreateTwice_CompletesOnce`, `CancelAfterCreate_IsIgnored`, `CancelTwice_IsHarmless`, `Cancel_CompletesWithNull`, `CancelledDialog_LeavesTheStoreUnchanged`, `FailedCreate_ShowsNotice_AndChangesNothing`, `CancelButton_ClosesTheDialog_AndCreatesNothing` and `VisibleCharacterWithSpaces_IsValid_AndKeptAsEntered` already passed because Task 1 (the tracer) delivered first-wins completion, the try/catch notice and Cancel. They are regression guards for those behaviors, not RED targets.
- **GREEN (`5e679e2`):** `CanExecute`, `NotifyCanExecuteChangedFor`, the line-break regex, the placeholder template and the focus-on-`Loaded` code. No REFACTOR commit (nothing to clean).

## Files Created/Modified

See the frontmatter `key-files`. New tokens: `Size.DialogWidth` 480, `Inset.CardList` `24,8,24,56`, `Opacity.HoverOverlay` 0.12. New resource keys: `Brush.Scrim`, `Style.Dialog.Scrim`, `Style.Dialog.Panel`, `Style.Card`, `Style.Input.Text`, `Template.Button.Rounded`, `Style.Button.Primary`, `Style.Button.Secondary`. Automation ids: `Dialog.Overlay`, `Capture.Title`, `Capture.Description`, `Capture.Create`, `Capture.Cancel`, `Backlog.NewItem`, `Backlog.Scroll`, `Backlog.Card`, `Card.Title`, `Card.Description`.

## Decisions Made

- The try/catch with the "The ITEM could not be created" notice went into Task 1 (the plan allowed this to avoid an unread-parameter warning); Task 2 pins it with tests.
- `DialogViewModel<TResult>` is not declared `partial` (nothing generates code for it); `DialogHost.OnCurrentChanged` raises `IsOpen`.
- `TitleField_HasInitialFocus` asserts logical focus (`FocusManager.GetFocusedElement`) always and real keyboard focus when the window is active. Interactive-desktop result: this run had `IsActive=True` and `IsKeyboardFocused=True`, so the keyboard-focus assertion did run (research A7 satisfied on this machine).

## Decisions needing spec update

For the orchestrator to present as spec diffs after confirmation (nothing under `.specs/` was edited):

1. **Single-line fields (P2-03).** Pasted line breaks in Title and Description become single spaces at confirmation. Touches `system-use-cases.md` *Create New ITEM* step 2 (fields are single-line) and the "stored as entered" wording of step 4.
2. **Capture dialog layout (P2-02).** Heading "New item", Cancel (secondary) left of Create (primary), panel width 480 DIP, scrim = shadow colour at 40 % opacity. Touches `ui-ux-specs.md` §1.11 (dialogs) and §2.3 labels. `Brush.Scrim` is a style-level brush because §1.2 and the token tests fix the palette at 13 colours.
3. **Failure notice wording.** "The ITEM could not be created" + plain cause + "Your data is unchanged." is the first instance of the calm failure-notice convention (DC-09); later plans reuse it for Undo and others. Touches the error-notice section of `ui-ux-specs.md` and the Create New ITEM exception flow.
4. **Clock injection.** `TimeProvider` (BCL) as the clock for "today" (P2-01). Touches `architectural-decisions.md` §1.3 only as a note.

No conflict between normative documents was found.

## Deviations from Plan

None - plan executed exactly as written. Small adaptations inside the plan's latitude: the try/catch ships in Task 1; the extra unit test `TypingAVisibleCharacter_EnablesCreate_AndRaisesCanExecuteChanged` was added (9 dialog tests instead of 8) to pin `NotifyCanExecuteChangedFor`.

## Issues Encountered

- The test runner is localized (Italian): the success line reads `Superato!` rather than `Passed!`. The plan's `fails_when` text "no Passed! summary line" must be read with this in mind; `VERIFY PASSED` is the locale-independent signal.
- CA1861 flagged an inline constant array in a test; moved to a `static readonly` field.
- The plan's visual `human-check` for Task 2 (run the Debug build and look at the dialog) was not performed; it remains open for UAT (coverage entry D5).

## User Setup Required

None - no external service configuration required.

## Known Stubs

None. `BacklogCardView` is intentionally minimal (title and description only); plan 02-04 completes the card (D-02..D-07). The `Ctrl+N` text in the button tooltip is informational until plan 02-02 binds the shortcut.

## Next Phase Readiness

- Ready for 02-02: `DialogHost`, `DialogOverlay` and `WpfTestHost` exist; keyboard shortcuts, modal focus rules and opening the ITEM PAGE are still to come (no `IsDefault`/`IsCancel` used, as required).
- Later plans extend `BacklogFixture` when constructors change (02-03 adds history to `BacklogService`).
- Note for 02-03: the `BacklogPageViewModel` constructor is `(BacklogService, BacklogRepository, DialogHost, NotificationCenter)` and is not yet `IDisposable`.

## Self-Check: PASSED

- Created files verified on disk (BacklogService.cs, DialogHost.cs, DialogViewModel.cs, CaptureItemDialogViewModel.cs, BacklogCardViewModel.cs, DialogOverlay.xaml, CaptureItemDialogView.xaml, BacklogCardView.xaml, Dialog.xaml, Card.xaml, Inputs.xaml, WpfTestHost.cs, FixedTimeProvider.cs, BacklogFixture.cs and the four new test classes).
- Commits `f6e376a`, `f474138`, `5e679e2` are on the branch; `git rev-list --count` from the recorded base returns 3.
- All acceptance greps pass; `scripts/verify.ps1` prints `VERIFY PASSED` (148 passed, 2 ignored).

---
*Phase: 02-backlog-core*
*Completed: 2026-11-12*
