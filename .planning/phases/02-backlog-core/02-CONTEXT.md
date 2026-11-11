# Phase 2: Backlog Core - Context

**Gathered:** 2026-11-11
**Status:** Ready for planning

<domain>
## Phase Boundary

The USER captures ITEMs on the BACKLOG and sees them as cards in the persisted current ordering. They switch Status between OPEN and SCHEDULED, archive or delete ITEMs through a three-choice dialog, order the BACKLOG by rule ("Default order") or by hand (drag by the grip handle), and undo and redo those changes through the session history. A minimal ITEM PAGE host exists as the navigation target for Create and Open (full editing is Phase 3).

Behaviour, triggers and shortcuts are fixed by the normative specs (`.specs/system-use-cases.md` and the Action Registry in `.specs/ui-ux-specs.md` §2.1, §2.3); this context records only the implementation choices the specs leave open. No spec change is needed by these decisions.

</domain>

<decisions>
## Implementation Decisions

The USER delegated these choices to Claude acting as designer and senior developer, then confirmed them on 2026-11-11.

### Card look
- **D-01:** An OPEN card is white (`Color.SurfaceRaised`) with the soft shadow of `ui-ux-specs.md` §1.4, corner radius 16 (`Radius.Card` range 12-20).
- **D-02:** A SCHEDULED card has a pastel-yellow background (`Color.Pastel.Yellow`, `#FFF4D6`). Yellow was chosen because the page background is lavender-blue (`#EEF2FC`), so the blue and lavender pastels would barely differ from it.
- **D-03:** The circular Status icon button repeats the state (icon plus tooltip), so colour is never the only signal for OPEN vs SCHEDULED.
- **D-04:** Title: one line, semibold, ellipsis on overflow. Description: up to 2 lines with ellipsis; a tooltip shows the full text.
- **D-05:** The TAG area and the Deadline/Reminder area occupy no space while empty, so cards stay compact. They render when data exists (the cards must be ready for it even though Phases 3-4 are what set it).
- **D-06:** An expired Deadline or Reminder renders as a small peach pill (`Color.Pastel.Peach`) with icon and text.
- **D-07:** Gaps between cards 16 DIPs; all spacing multiples of 8 (4 allowed for fine adjustments, §1.3). Hover lifts the shadow slightly, 150 ms ease (§1.10).

### Dialogs and ITEM PAGE host
- **D-08:** Dialogs are in-window overlays (scrim plus a centred rounded panel), not separate OS windows. They are modal, trap focus, and `Esc` cancels. Built as one reusable dialog host. — **Reversibility:** costly — every later dialog (unsaved-changes, managed-file delete, TAG dialogs, Change Data Path) will reuse it, so replacing the host touches all of them.
- **D-09:** Capture dialog: the Title field has initial focus; placeholders "Title" and "Add a description…" (no field labels, §1.11). The "Create" button (accent) stays disabled while the Title is blank or whitespace-only; `Enter` in the Title field confirms only when the Title is valid. A blank Title therefore cannot be confirmed and no ITEM is created (use case 3a).
- **D-10:** Archive/Delete dialog: exactly Archive (primary accent, default focus, the reversible choice), Delete (neutral style, not the accent) and Cancel (secondary); `Esc` or dismissal cancels. One short line states the difference: Archive keeps the ITEM on the ARCHIVE page, Delete removes it for good. A Delete of an ITEM without managed files needs no further confirmation (use case 3a.1).
- **D-11:** Minimal ITEM PAGE host (Phase 2 only): full-width single column; a circular "×" Close as the first control of the top bar (`Esc` when no dialog is open, §2.4); below it the Title and Description as read-only text. The DASHBOARD menu and its shortcuts are hidden; there is no Undo/Redo here (the session history is not available while the ITEM PAGE is active, and the page history is Phase 3). Close returns to the BACKLOG PAGE.

### Drag to reorder
- **D-12:** The grip handle on the left edge of the card is always visible at low contrast and brightens on hover; the cursor shows a move cursor over it. It is hidden when a filter is active (Phase 4; `Backlog.MoveItem` is disabled then).
- **D-13:** While dragging: the source card is dimmed, a semi-transparent copy follows the cursor, and a thin accent line shows the drop slot. The list scrolls when the cursor is near its top or bottom edge. `Esc` cancels the drag with no change and no history step; dropping at the same position is a no-op with no history step. Each completed move is one session-history step.
- **D-14:** There is no keyboard alternative in Phase 2: the Action Registry defines drag only. (See Deferred Ideas.)

### Undo and Redo
- **D-15:** Two circular icon buttons (Undo, Redo) in the BACKLOG page header, to the left of the primary "New item" button; disabled and muted when the session history has nothing to undo or redo.
- **D-16:** Tooltips name the step using the `HistoryStep.Description` that `ChangeHistory` already carries, e.g. "Undo: Archive 'Pay rent'", "Redo: Move 'Pay rent'".
- **D-17:** No toast after Undo, Redo or Archive (a calm UI; the change is visible at once). After an Undo or Redo, the affected card scrolls into view and shows a brief soft highlight. A failed persist during Undo or Redo uses the existing error notification and leaves data and history unchanged (use case 3a).
- **D-18:** `Ctrl+Z`, `Ctrl+Y` and `Ctrl+Shift+Z` act only when no dialog is open. History depth stays at the existing default of 50 (`ChangeHistory.DefaultCapacity`, minimum 20). Steps: Create, Toggle Status, Archive, Default order, each manual move. A Delete empties the history; the history is not persisted and is empty at start.

### Header and toolbar
- **D-19:** Header row: page title "Backlog", then Undo, Redo and the "New item" button (`Ctrl+N`). A toolbar row beneath holds the "Default order" button with a sort icon (always enabled in Phase 2); Phase 4's filter field will be added to its left, which is the "filtering area" the Action Registry names.

### Decided during planning (research follow-ups)
Questions raised by `02-RESEARCH.md`; the USER delegated these choices to Claude as developer on 2026-11-11. None needs a spec change.

- **D-20:** Undo/Redo scope follows APP-05, which names three pages. The shortcuts (`Ctrl+Z`, `Ctrl+Y`, `Ctrl+Shift+Z`) are window-level and work on the BACKLOG, ARCHIVE and SETTINGS pages (not on the ITEM PAGE, which has its own page history in Phase 3). The circular Undo/Redo buttons are one reusable control placed in the header of all three pages (this extends D-15, which placed them on the BACKLOG header). The active view is refreshed after every Undo or Redo.
- **D-21:** "Default order" on a BACKLOG that is already in default order writes nothing and adds no history step; the button stays enabled.
- **D-22:** Delete of an ITEM with managed-file LINKs belongs to Phase 5. Phase 2 implements only the no-managed-files path (use case *Delete or Archive ITEM*, 3a.1); the dialog's Delete choice remains the only code path that deletes (STORE-05).
- **D-23:** Status icon pair (outline Heroicons v2.2.0): SCHEDULED = `clock`, OPEN = `play-circle`. The executor may adjust the pair visually.
- **D-24:** Expiry of Deadline and Reminder is evaluated when the BACKLOG page is built or refreshed, with no timer; "expired" means the date is today or earlier (`entity-model.md` §1), computed with an injectable `TimeProvider`.
- **D-25:** Returning from the ITEM PAGE shows the BACKLOG from the top (the page is rebuilt; a newly created ITEM is first).
- **D-26:** `Esc` is bound by two dialogs on the Backlog prefix, while `ui-ux-specs.md` §2 says a shortcut is unique within its surface. The dialogs are never open together; the Action Registry gives each dialog its own `Surface` value. This is reported to the USER as a minor spec observation (no spec edit was made).

### Claude's Discretion
- Follow the patterns in `02-RESEARCH.md` (Patterns 1-11: a Core `BacklogService` with whole-state snapshot steps, a singleton `ChangeHistory`, a `Thumb` grip with an adorner, a reusable dialog host, window-level gated shortcuts, an in-process STA test host) unless the plan shows a concrete reason to differ.
- The exact icons, chosen from the pinned Heroicons v2.2.0 outline set where one exists (for example plus, undo/redo arrows, sort, calendar, archive box) and a custom 6-dot geometry for the grip, each recorded in `Icons.README.md` with the licence note and covered by the icon bounds test.
- The drag technique (WPF `DoDragDrop` with an adorner versus mouse capture), the history-step representation (command objects or captured snapshots, as long as a failed persist leaves data and history unchanged), tooltip wording, animation durations within 150-200 ms, and how the BACKLOG list becomes observable (today `BacklogPageViewModel.Items` is a fixed list).

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Specs (normative, `.specs/`)
- `.specs/system-use-cases.md` §2 (BACKLOG PAGE shared behaviour), *Show BACKLOG PAGE*, *Create New ITEM*, *Toggle ITEM Status*, *Delete or Archive ITEM*, *Order BACKLOG, Default Ordering*, *Order BACKLOG, Manual Ordering*, *Open ITEM for Editing*, *Undo Last Change*, *Redo Last Undone Change*, *Start APPLICATION* steps 3-4 — the acceptance criteria.
- `.specs/ui-ux-specs.md` §1.3-§1.11 (spacing, cards, controls, motion, form composition) and §2.1, §2.3, §2.4 (Close) — styling rules and the Action Registry rows for every Phase 2 action.
- `.specs/entity-model.md` — ITEM, Status, Priority, ordering and history vocabulary.
- `.specs/architectural-decisions.md` §1.2-§1.4, §1.7 — stack, MVVM, storage, process (v1.12).
- `.specs/requirements.md` — BKLG, DASH, APP, STORE requirement text.

### Planning
- `.planning/ROADMAP.md` "Phase 2: Backlog Core" — goal, requirements (BKLG-01, 03, 04, 05, 06, 07, 09, 10, 16, 17, DASH-03, APP-05..08, STORE-05) and the five success criteria; its Cross-Cutting Conventions.
- `.planning/REQUIREMENTS.md` — requirement catalog and traceability.
- `.planning/phases/01-walking-skeleton/01-SECURITY.md` — accepted risks and auditor notes W1-W7 (hardening candidates) that apply when the same files are touched.
- `.planning/phases/01-walking-skeleton/01-REVIEW.md` — open warnings WR-03..WR-05.
- `CLAUDE.md` — spec-first rule: decisions the specs leave open are recorded back into the specs only after the USER confirms a diff.

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `src/Todo2026.Core/History/ChangeHistory.cs` and `HistoryStep.cs`: `HistoryStep(Description, Undo, Redo)`, `Push`, `Undo`, `Redo`, `Clear`, `CanUndo`/`CanRedo`, a `Changed` event, capacity 50 (minimum 20).
- `src/Todo2026.Core/Storage/BacklogRepository.cs`: `GetCurrentOrdering`, `SaveCurrentOrdering`, `GetOrderedBacklog` (read-only by design: start never reorders or heals data).
- `src/Todo2026.Core/Storage/ItemRepository.cs` (`Insert`, `Update`, `FindById`, `GetAll`) and `DataStore.InTransaction` for multi-record changes (create plus ordering must be one transaction).
- `src/Todo2026.Core/Domain/Item.cs` (plus Link, Reminder, Tag) are sealed concrete types.
- `src/Todo2026.App/Services/NotificationCenter.cs` and `Resources/Styles/Banner.xaml` for error notifications; `Buttons.xaml`, `Page.xaml`, `Text.xaml`, `Icon.xaml` and the token files (`Tokens.xaml`: Color/Brush/Radius/Space/Font; `Icons.xaml`: only Backlog, Archive, Settings, Error, Close, EmptyBacklog today).

### Established Patterns
- MVVM with `CommunityToolkit.Mvvm`; page factories only in `CompositionRoot`; view models never hold an `IServiceProvider` (architecture test).
- Every `<Action:…>` has exactly one registry row, and `ActionRegistryConformanceTests` compares `ActionRegistry` ids and shortcuts with `ui-ux-specs.md` §2; today the registry holds only the three Dashboard actions, so the Phase 2 actions must be added to it. Shortcuts are bound through `ActionKeyBindings`.
- Design tokens only: no hardcoded colours or spacing; `EveryResourceReference_Resolves` and `StyleDictionaries_DefineOrMergeWhatTheyUse` scan the XAML.
- Startup never repairs or reorders data; a failed operation never leaves partial state.
- Tests are MSTest, run with `scripts/verify.ps1` (build plus tests, warnings are errors); `scripts/smoke-phase1.ps1` drives the published app through UI Automation, using `AutomationProperties.AutomationId` names such as `Backlog.Items`.

### Integration Points
- `BacklogPageViewModel` and `BacklogPageView.xaml` (today a plain titles list bound to a fixed `Items`).
- `DashboardViewModel` and `NavigationEntry` for hiding the menu and shortcuts while the ITEM PAGE is open, and for the page hosting in `MainWindow.xaml`.
- `ActionRegistry` / `ActionKeyBindings` for the new actions and `Ctrl+N`, `Ctrl+Z`, `Ctrl+Y`, `Ctrl+Shift+Z`.

</code_context>

<specifics>
## Specific Ideas

- Calm, soft-modern look per `ui-ux-specs.md` §1: subtle contrast instead of borders, soft diffuse shadows, circular icon buttons for compact controls.
- Phase 1 open items to fold in only when the same files are touched (none is a Phase 2 requirement): review warnings WR-03..WR-05, auditor notes W1 (device-path prefixes) and W2 (folder-creation race), and threat T-1-26 (accepted as a risk, AR-4). Changing a file covered by `01-VERIFICATION.md` makes that report stale, which is expected after Phase 1 is closed.
- Check the BACKLOG and ARCHIVE pages at 100/150/200% display scaling during Phase 2 verification: the Phase 1 scaling check ran in the Data Path unavailable state and did not exercise them.

</specifics>

<deferred>
## Deferred Ideas

- A keyboard alternative for manual ordering (for example `Alt+Up` / `Alt+Down`): the Action Registry defines `Backlog.MoveItem` as drag only, so adding it needs a spec change with a diff and the USER's confirmation.

None of the other topics left the phase scope.

</deferred>

---

*Phase: 2-Backlog Core*
*Context gathered: 2026-11-11*
