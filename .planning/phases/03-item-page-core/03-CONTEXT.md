# Phase 3: ITEM Page Core - Context

**Gathered:** 2026-11-15
**Status:** Ready for planning
**Source of the decisions:** `03-RESEARCH.md` "Open decisions / spec gaps" (X1, X2, G1..G15). The USER delegated implementation-level decisions to the assistant on 2026-11-15 ("decide yourself ... unless absolutely necessary"), so each decision below adopts the researcher's recommendation. They are NOT in the specs yet: per CLAUDE.md the phase's plans must list them under "Decisions needing spec update" with the intended diff, and the USER confirms before `.specs/` is edited (a `frozen` document is never changed).

<domain>
## Phase Boundary

The ITEM PAGE becomes editable: a draft of Title, Description, Priority, Deadline and Reminder, with page-level Undo/Redo, explicit Save (`Ctrl+S`) and a Close flow (Save / Discard / Cancel). Fixed by ROADMAP.md `### Phase 3` (requirements ITEM-01, ITEM-02, ITEM-07, ITEM-08, ITEM-09, ITEM-10, ITEM-19, ITEM-20, ITEM-21, ITEM-22). Tags, Contents and Links are NOT in this phase (they join the column later); the minimal ITEM PAGE host from Phase 2 is the starting point.

</domain>

<decisions>
## Implementation Decisions

### Title required (spec gap X1/G1)
- **D-01:** A blank Title is accepted in the draft but disables Save and is signalled by an inline message under the Title field, "A title is required to save.", on a `Color.Pastel.Peach` pill (no saturated colour); the Save tooltip carries the same text and the unsaved-changes dialog states the same sentence when Save is disabled.

### Deadline selector shows the draft (X2)
- **D-02:** The Deadline date selector (and the Reminder editor) show the DRAFT value as the current selection, not the persisted one; the wording of *Set ITEM Deadline* step 2 is a spec fix to propose.

### Page history (G2, G3, G4)
- **D-03:** Page-history step names for tooltips (`Undo: <step>`): `Edit title`, `Edit description`, `Set priority 'High'` (the new value), `Set deadline`, `Clear deadline`, `Set reminder`, `Clear reminder`, `Refresh reminder`.
- **D-04:** One page-history step per text focus session (a pending text edit is flushed into one step when focus leaves the field or another command runs). Native TextBox undo/redo is scoped to the focus session (reset on blur, after page Undo/Redo and after Save) so the two mechanisms never interleave. `Ctrl+Z` / `Ctrl+Y` with a text field focused is native only (nothing happens on an empty native stack); `Ctrl+Shift+Z` in a text field performs the field's native redo; the page history answers `Ctrl+Z`/`Ctrl+Y`/`Ctrl+Shift+Z` only when no text field has focus, and always through the circular buttons. The first `Ctrl+Z` after the page loads must NOT blank the Title (clear the loaded text's native undo stack after load).

### Dialogs (G5, G6)
- **D-05:** Unsaved-changes dialog: heading "Unsaved changes", body "Save your changes before closing?"; buttons left to right Cancel (secondary), Discard (neutral), Save (primary, rightmost); initial focus on Save, or on Cancel while Save is disabled (blank Title), in which case the body also states that the Title is required. Built on the existing dialog host.
- **D-06:** Reminder editor is a dialog on the existing dialog host: heading "Reminder"; fields date (required) and optional recurring interval in whole days; buttons Cancel, "Clear reminder" (only when a Reminder is set), "Set reminder" (primary). `Esc` cancels and `Enter` confirms when valid, bound in the dialog view (like the confirmation dialog, no registry row needed: ui-ux-specs 2.1 Rules). An invalid interval or a missing date disables the confirm button and shows an inline hint (this satisfies "rejects"). Interval accepted: whole number from 1 to `int.MaxValue`, parsed invariant with `NumberStyles.None`; the Refresh computation is overflow-safe (an overflow yields no refresh). Control text: `15/11/2026` or `15/11/2026, every 7 days` ("every day" for 1), dates formatted with the current culture through one shared formatter.

### Selectors (G7, G15)
- **D-07:** Priority (four choices) and Deadline (a restyled `Calendar` plus a "Clear" action) open as Popups anchored to their top-bar control; the dialog host is the documented fallback if the Popup/Calendar approach fails its spike. The first `Esc` inside a popup closes only the popup (the event is marked handled so the window-level `EditItem.Close` does not fire).

### Data safety (G8, G9, G13)
- **D-08:** While the ITEM PAGE has unsaved changes, closing the APPLICATION WINDOW is intercepted and runs the same Save / Discard / Cancel flow (STORE-05, requirements 1.4: never silently lose data). With no changes the window closes as before (the smoke script's `CloseMainWindow` is unaffected).
- **D-09:** Line breaks in Title and Description are converted to spaces when a focus session is committed and again at Save (same rule as the capture dialog).
- **D-13:** Save empties BOTH histories (spec-mandated, ROADMAP convention): the BACKLOG session history is wiped after the commit, the page history by the page; this needs a test and a note in the UAT list.

### Top bar and focus (G10, G11, G12, G14)
- **D-10:** Top bar layout: close, Priority, Deadline, Reminder, then a star spacer, then Undo, Redo, Save, right-aligned (spec order kept). Icons `flag` (Priority) and `arrow-path` (refresh), a small "x" size token `Size.IconButtonSmall`; no special "expired" style beyond the Refresh affordance.
- **D-11:** No initial focus on page open (the first Tab stop is Close); `Ctrl+T` (`EditItem.EditTitle`) focuses the Title and selects all. Only interactive controls are Tab stops, and each shows exactly one project focus indicator, never the default dotted rectangle (ui-ux-specs 1.18, plan 02-15).
- **D-12:** Expiry / Refresh visibility is evaluated when the draft changes and when a command executes (no timer, no midnight rollover handling), as on the cards.

### Architecture (from the research, binding for the plans)
- **D-14:** The draft is an immutable record (`ItemDraft`) in Core; "has changes" is `Draft != Baseline` by value, so "same value is a no-op" and "undo back to the baseline disables Save" follow. The page history is a second `ChangeHistory` instance with whole-draft snapshot steps (no `OriginPage`, no `UndoRemoves`, so no confirmation dialog). `ItemEditService.Save` runs in one `DataStore.InTransaction`, sets `LastModifiedDate`, never touches the ordering, clears the session history only after the commit, and must not contain `.Delete(` (`ArchitectureTests.ItemDeletion_HasExactlyOneUserPath`).
- **D-15:** Existing tests that must change with the plans: `ItemPage.Title` becomes a `TextBox` (read as a `TextBlock` today in `CreateItemFlowTests` and `KeyboardFlowTests`), `ItemPageViewModel` call sites (about eight), `ExpectedWindowLevelIds`, `TabStopTests.IsInteractiveControl` (ITEM PAGE states), and `EditItem.Close` must go through the unsaved-changes flow instead of `CloseItemPage` directly. The smoke script gets one `ItemEdit` scenario (real input, USER-run like the others).
- **D-16:** No `UI-SPEC.md`: `.specs/ui-ux-specs.md` (v1.19, section 1.11 and section 2.4) is the single UI contract (PROJECT.md key decision, `--skip-ui` equivalent).

### Claude's Discretion
Internal class and file names, exact styles within the design tokens, the number and order of plans and waves, test names, and how the Popup/Calendar spike is organised, provided the decisions above and the specs hold.

</decisions>

<specifics>
## Specific Ideas

No specific requirements from the USER beyond the specs: open to standard approaches. Keep the established patterns of Phase 2 (reusable dialog host, Action Registry with conformance tests, TDD with a failing test first, a tracer slice first).

</specifics>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

- `.specs/system-use-cases.md` (v1.54): *Open ITEM for Editing*, *Edit ITEM Title / Description*, *Change ITEM Priority*, *Set ITEM Deadline*, *Set ITEM Reminder*, *Save ITEM*, *Close ITEM PAGE*, *Undo Last Change* and *Redo Last Undone Change* (page history).
- `.specs/ui-ux-specs.md` (v1.19): section 1.11 (ITEM PAGE composition, Failure notices, Dialogs), section 1.10 (keyboard focus ring and Tab stops), section 2.1 (Undo, Redo, Confirmation), section 2.4 EditItem (Action Registry rows).
- `.specs/entity-model.md`, `.specs/requirements.md` (section 1.4 data safety), `.specs/architectural-decisions.md`.
- `.planning/phases/03-item-page-core/03-RESEARCH.md` (patterns, pitfalls, validation architecture, code examples).
- `.planning/phases/02-backlog-core/02-RESEARCH.md` and the `02-*-SUMMARY.md` files (established patterns); `.planning/ROADMAP.md` "Cross-Cutting Conventions"; `.planning/STATE.md` concerns (flaky desktop-dependent WPF tests).

</canonical_refs>

<deferred>
## Deferred Ideas

- Tags, Contents and Links on the ITEM PAGE (Phases 4-5).
- First window oversized on the secondary 4K monitor, WPF test flakiness, review items WR-06 / IN-06 / IN-07 (Phase 6 hardening, see STATE.md).

</deferred>

---

*Phase: 03-item-page-core*
*Context gathered: 2026-11-15 (decisions delegated by the USER to the assistant)*
