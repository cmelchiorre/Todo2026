# Phase 2 gap run: pending spec write-back (decision request)

Status: **APPLIED 2026-11-15 on the USER's confirmation ("apply spec updates", all 8 items): ui-ux-specs 1.17, system-use-cases 1.54.** Original proposal text follows. CLAUDE.md: decisions made during implementation are recorded in `.specs/` only after the USER's confirmation, with a `version` bump; a `frozen` document is never changed. Source: the "Decisions needing spec update" sections of the SUMMARYs of plans 02-08..02-13 (02-14 has none). Already applied earlier and not repeated here: system-use-cases 1.53 (step verbs), ui-ux-specs 1.16 (keyboard focus ring rule in §1.10, dialog-bound keys in §2.1 Rules).

Proposed versions if all are accepted: `system-use-cases.md` 1.53 -> 1.54, `ui-ux-specs.md` 1.16 -> 1.17. Each item names the plan that implements it, so the code is already conformant; the specs would catch up.

## ui-ux-specs.md (-> 1.17)

1. **§1.11 Dialogs** (plan 02-08): focus return.
   ```diff
   +The element that invoked a dialog is the control that had keyboard focus when it opened; a dialog opened by a keyboard
   +shortcut with no focused control has none. The return of focus happens once the dialog's action has finished; an invoking
   +control that is then disabled or gone is skipped and focus goes to the first focusable element of the active page.
   ```
2. **§2.2 Rules** (plan 02-09): menu entry highlight. Shortened so it does not repeat the §1.10 ring rule of v1.16.
   ```diff
   +The highlight of the active entry fills the whole entry (inset 16/8 around icon and label). On the active entry the keyboard
   +focus ring coincides with the highlight edge.
   ```
   Open accessibility point (your call, default = leave as is): keyboard focus on the already active entry is not visually distinct from its highlight; an alternative is an inner `Color.SurfaceRaised` ring on the active entry.
3. **§1.7 Controls** (plan 02-09): input focus never moves content.
   ```diff
   +Focus on an input is a 2 DIP `Color.Accent` border that is always reserved (transparent while unfocused), so focusing never
   +moves the content.
   ```
4. **§1.11 Failure notices** (plan 02-10):
   ```diff
   +When a change was saved but the list cannot be re-read, the notice is "The list could not be refreshed", the plain cause and
   +"Reopen the page to reload it." (the data did change, so "Your data is unchanged." would be false).
   +When the ITEM PAGE cannot be opened after Create, the notice is "The ITEM could not be opened", the plain cause and
   +"The new ITEM is first on the BACKLOG."
   +After a failed change, a failing list refresh adds no second notice.
   ```
5. **§1.10 Interaction and motion** (plan 02-11):
   ```diff
   +A dialog that opens ends any drag in progress.
   ```
6. **§2.1 Confirmation** (plans 02-12, 02-13): example texts. Message = `{Verb} "{step description}"?`, then ` This change was made on the {PAGE} page.` when the step's origin page and the active page are both known and differ (PAGE is BACKLOG, ARCHIVE or SETTINGS), then, when the step removes an entity, `The {ITEM|TAG} '{name}' will be removed. {Other verb} can bring it back until your next change.`
   ```diff
   +Examples:
   +  Undo "Create 'Pay rent'"? The ITEM 'Pay rent' will be removed. Redo can bring it back until your next change.
   +  Undo "Archive 'Pay rent'"? This change was made on the BACKLOG page.
   +  Undo "Create 'Pay rent'"? This change was made on the BACKLOG page. The ITEM 'Pay rent' will be removed. Redo can bring it back until your next change.
   +  Redo "Delete TAG 'work'"? The TAG 'work' will be removed. Undo can bring it back until your next change.
   ```
   plus one line (plan 02-12): the same confirmation dialog is the reusable confirmation for later dialogs (Reopen ITEM, Delete TAG).

## system-use-cases.md (-> 1.54)

7. ***Order BACKLOG, Manual Ordering***, alternate flows (plan 02-11):
   ```diff
   +- If the BACKLOG changes during the drag (Undo, Redo) or a dialog opens, the drag ends without moving the ITEM and no step is added.
   ```
8. ***Undo Last Change*** 1b and ***Redo Last Undone Change*** 1b (plan 02-13):
   ```diff
   +A confirmed Undo (Redo) runs only if the step named in the confirmation is still the next one; if the history changed or was
   +emptied while the confirmation was open, confirming changes nothing and shows no message. Undo and Redo do nothing, and open
   +no confirmation, while the ITEM PAGE is the active view or another dialog is open, however they are triggered.
   ```

## Not proposed yet (product decisions, plan 02-14 / STATE.md concerns)

- The main window should open fully inside the monitor work area whatever monitor the pointer was on at launch; today it opens oversized (DPI 96, 5120x3200 physical) when the pointer is on the secondary 4K monitor. Candidate spec sentence for §1.11 once the product behaviour is decided (Phase 6 polish).
- The default window size (1280x800 DIPs) equals a 2560x1600 monitor at 200 %, taller than the work area there.

## How to confirm

Reply "apply spec updates" (all items) or list the item numbers to apply or change. Applying means: edit the two specs exactly as above, bump the versions and `last-updated`, commit as `docs(specs): record Phase 2 gap-run decisions`.

## Addendum: plan 02-15 (applied 2026-11-15, USER: "apply")

`ui-ux-specs.md` 1.17 -> 1.18, §1.10 keyboard focus bullet: added "It is the only focus mark: the Windows default dotted focus rectangle is never shown. Only interactive controls (buttons, menu entries, inputs) are Tab stops; pages, cards, lists and hosts never are."
