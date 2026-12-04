---
phase: 05-links-windows-integration
plan: 03
subsystem: links-control
status: complete
tags: [links, item-page, draft, page-history, wpf, mvvm, save-validation]

requires:
  - phase: 05-links-windows-integration
    provides: "05-02 LinkRules (CaptionError, TargetError, DialogMessage) and the D-02 link dialog; 05-01 Contents allowlist in ItemEditService.Save"
provides:
  - "Todo2026.Core.Links.LinkDraft and LinkList (Empty, Items, Count, From, Add, Replace; ordinal sequence equality)"
  - "ItemDraft.Links (D-14): carried by From, written by ApplyTo, part of draft equality"
  - "ItemEditService.Save refuses a LINK with a blank caption or target before the transaction (T-5-09)"
  - "ItemPageViewModel.IsReadOnly, LinkRows, AddLinkCommand, EditLinkRowCommand, CanModifyLinks, RefreshLinkRows, ShortCaption"
  - "LinkRowViewModel(Index, Caption, Target) with EditAutomationName"
  - "LinksView (ItemPage.Links, ItemPage.LinkRows, ItemPage.Link.Caption, ItemPage.Link.Edit, ItemPage.AddLink) with HandleRowPreviewMouseDown"
affects: [05-04 open by caption, 05-06 reorder, 05-08 remove, 05-12 new document, 05-13 email, 05-15 kind icons and registry rows, 05-17 staged removal, phase-6 read-only page]

actuals:
  tokens: 12300   # chars/4 over the realized diff of the 14 changed files (49213 chars)
  tasks: 2
  commits: 4
plan_head_before: 2758b7145a2711d9d6162ff2f4d880d14da8ee2f
plan_head_after: 9ccef0e1d259c10c5d5273569da2870cbeb96c7c

tech-stack:
  added: []
  patterns:
    - "Position-based immutable list (LinkList) for a collection that allows duplicates; Replace returns this on an equal value so the page Edit path sees no change"
    - "Row view model with value equality plus Index, rebuilt only when the wanted rows differ (same as TagBadges)"
    - "Pointer gesture in code-behind as a public static decision method (HandleRowPreviewMouseDown) testable without real input"

key-files:
  created:
    - src/Todo2026.Core/Links/LinkList.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs
    - src/Todo2026.App/ViewModels/LinkRowViewModel.cs
    - src/Todo2026.App/Views/LinksView.xaml
    - src/Todo2026.App/Views/LinksView.xaml.cs
    - tests/Todo2026.Tests/LinkListTests.cs
    - tests/Todo2026.Tests/ItemPageLinksTests.cs
  modified:
    - src/Todo2026.Core/Backlog/ItemDraft.cs
    - src/Todo2026.Core/Backlog/ItemEditService.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/Views/ItemPageView.xaml
    - tests/Todo2026.Tests/ItemDraftTests.cs
    - tests/Todo2026.Tests/ItemEditServiceTests.cs
    - tests/Todo2026.Tests/ItemPageViewTests.cs

key-decisions:
  - "The row pencil uses Style.IconButton.CircularSmall (the D-10 small circular button, 28 DIP), not Style.TagBadge.RemoveButton: the Links rows are not on a badge, so the badge-foreground binding of that style has nothing to bind to"
  - "EditLinkRowCommand's CanExecute is CanEditLinkRow(row) (row not null and CanModifyLinks) rather than an overload of CanModifyLinks, to keep the MVVM Toolkit generator unambiguous"
  - "After the edit dialog closes, EditLinkRowAsync replaces only if the LINK at row.Index still equals the row (stale-row guard); otherwise nothing changes"
  - "A Ctrl+Click on the row is handled (e.Handled) even when the command cannot run (read-only page, dialog open), so a later caption click handler never treats it as a plain click"
  - "LinkList.From refuses a null entry (ArgumentException)"

patterns-established:
  - "Every later LINK gesture (open, reorder, drop, remove, new document, email) is a page Edit over Draft.Links by position, named with ShortCaption"

requirements-completed: [ITEM-11, ITEM-15, ITEM-19]

coverage:
  - id: D1
    description: "Add LINK by hand: dialog Link/Set link, append at end, duplicates kept, step Add LINK '<caption>' (39+ellipsis beyond 40), Undo, Save and reopen, blank fields keep the dialog open, Cancel adds nothing, read-only disables"
    requirement: "ITEM-11"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageLinksTests.cs; tests/Todo2026.Tests/LinkListTests.cs"
        status: pass
      - kind: wpf
        ref: "tests/Todo2026.Tests/ItemPageLinksTests.cs#TheLinksControl_ClosesTheColumn_AndShowsTheCaptionOfEachRow"
        status: pass
  - id: D2
    description: "Edit LINK by pencil or Ctrl+Click: prefilled Edit link, same position, step Edit LINK '<new caption>', equal values no step and no mark, managed relative target accepted unchanged, Cancel no change"
    requirement: "ITEM-15"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageLinksTests.cs"
        status: pass
      - kind: wpf
        ref: "tests/Todo2026.Tests/ItemPageLinksTests.cs#EachRow_HasASmallPencil_ThatEditsItsRow"
        status: pass
  - id: D3
    description: "Save writes Links in its one transaction; blank caption or target refused before writing; duplicates and empty list accepted; target stored verbatim"
    requirement: "ITEM-19"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs; tests/Todo2026.Tests/ItemDraftTests.cs"
        status: pass

duration: ~40min
completed: 2026-11-25
---

# Phase 5 Plan 03: Links control with manual Add LINK and Edit LINK Summary

**The ITEM PAGE now ends with a Links control: "Add link" and the row pencil (or Ctrl+Click) open the link dialog, each change is one page step ("Add LINK '<caption>'", "Edit LINK '<caption>'"), the LINKs live in `ItemDraft.Links`, and Save writes them after refusing any LINK with a blank caption or target.**

## Performance

- Duration: about 40 minutes
- Tasks: 2 of 2 (Task 1 tracer, Task 2 auto), both TDD
- Files: 14 (7 created, 7 modified)

## Accomplishments

- `LinkDraft` / `LinkList` in `Todo2026.Core.Links`: immutable, ordinal sequence equality, `Add` always appends (duplicates allowed), `Replace` keeps the position and returns the same list on an equal value, out-of-range index throws `ArgumentOutOfRangeException`.
- `ItemDraft.Links` (D-14): `From` maps `item.Links` in order, `ApplyTo` writes them, so `HasChanges` and Save's no-op check include the LINKs.
- `ItemPageViewModel.Links.cs`: `LinkRows` (rebuilt only when they differ), `AddLinkCommand` and `EditLinkRowCommand` through the single `Edit` path (equal result is no step and no mark, Edit LINK 3c), both off while a dialog is open or when `IsReadOnly` is true (D-05; Phase 6 sets the mode).
- `LinksView` after `ContentsEditorView` in the column: caption rows (`ItemPage.Link.Caption`), a 28 DIP circular pencil per row (`ItemPage.Link.Edit`, named "Edit LINK '<caption>'", tooltip "Edit link"), and the secondary button "Add link" under the list. Tokens only, no `KeyBinding`.
- `ItemEditService.Save` checks `LinkRules.CaptionError ?? LinkRules.TargetError` for every LINK before the transaction; no uniqueness check, no target classification (D-02 verbatim storage, D-01 check at open time), no file deletion (D-26).

## Task Commits

1. Task 1 RED: `c5b1150` test(05-03): add failing LinkList, draft Links and Add LINK tracer tests
2. Task 1 GREEN: `53e20be` feat(05-03): Add LINK by hand end to end through the Links control (ITEM-11, D-05, D-08, D-14)
3. Task 2 RED: `c87e3d0` test(05-03): add failing Edit LINK, Ctrl+Click and Save LINK validation tests
4. Task 2 GREEN: `9ccef0e` feat(05-03): Edit LINK in place by pencil or Ctrl+Click; Save validates every LINK (ITEM-15, D-14)

## Verification

- Task 1 filter (LinkList, ItemDraft, ItemPageLinks, ItemEditService, ItemPageHistory): 62 passed, 0 failed. Tracer gate (interactive, end-of-phase, automated-only verify): re-run passed, then expanded.
- Task 2 filter (LinkList, ItemPageLinks, ItemEditService, ArchitectureTests, DesignToken): 70 passed, 0 failed.
- `scripts/verify.ps1`: 1361 passed, 2 ignored (pre-existing), 0 failed; `VERIFY PASSED`.

## TDD Gate Compliance

Each task has a `test(05-03)` RED commit (the build failed on the missing `LinkDraft`/`LinkList`, `EditLinkRowCommand`, `HandleRowPreviewMouseDown`, `EditAutomationName` and `LinkList.Replace`) followed by a `feat(05-03)` GREEN commit. No REFACTOR commit was needed.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] ItemPageViewTests.Column_IsFullWidth_WithPlaceholdersAndNoLabels failed on the new "Add link" caption**
- Found during: Task 2, full `verify.ps1`
- Issue: the test collects every TextBlock of the column outside text boxes to prove there are no labels; the string content of the "Add link" button produces a TextBlock without an automation id
- Fix: the collector also skips the inside of buttons (a button caption is not a label); the expected list is unchanged
- Files modified: tests/Todo2026.Tests/ItemPageViewTests.cs
- Commit: 9ccef0e

**2. [Rule 3 - Blocking] CA1861 (constant array arguments) in the new tests**
- Found during: Task 1 GREEN build (analyzers are errors)
- Fix: the expected arrays are `static readonly` fields
- Files modified: tests/Todo2026.Tests/ItemPageLinksTests.cs, tests/Todo2026.Tests/ItemEditServiceTests.cs
- Commits: 53e20be, c87e3d0

### Minor implementation choices (autonomous mode)

- Pencil style `Style.IconButton.CircularSmall` instead of `Style.TagBadge.RemoveButton` (see key-decisions); same 28 DIP size the plan requires.
- `CanEditLinkRow(row)` as the Edit command's CanExecute; a stale-row guard after the dialog; `LinkList.From` refuses null entries.
- The row container is a `Grid` with a transparent fill (`{x:Static Brushes.Transparent}`, the token-test-safe form already used in Card.xaml) so a Ctrl+Click anywhere on the row body is caught; with Ctrl the press is always marked handled.
- The pencil is a Tab stop (an interactive control, ui-ux-specs 1.10), like the "x" of a TAG badge; the list itself is not focusable and the Up/Down focus map is not extended.
- Save validates every LINK of the draft, unchanged ones included (same as the Tags). A tampered store holding a blank-caption LINK would make that ITEM unsaveable until the LINK is edited or removed (plan 05-08); this matches the plan's wording and the Tags behaviour, and is noted for the phase verifier.

## Conflicts between normative documents

- ui-ux-specs 2.1 (line "A step of the page history is named ...") says names "longer than 39 characters are shortened to 39 + '...'", while the code shared since Phase 4 (`ShortTagName`, now also used by `ShortCaption`) and this plan's D-08 truth keep a 40-character name whole and cut only beyond 40, with the single character "…". Impact: a 40-character caption or TAG name is shown whole in the step name, where the spec text would cut it. Not changed here (pre-existing, shared with the TAG steps). Proposal: when the D-08 step names are written back to 2.1, phrase the rule as "names longer than 40 characters are shortened to their first 39 characters followed by '…'", matching the code and tests, or decide the other way and change `ShortTagName` once for all steps.
- ui-ux-specs 1.11 still carries the old link-dialog hint "Enter a file path or a URL."; D-02 governs (already flagged by 05-02, unchanged here).

## Decisions needing spec write-back

Proposed for the USER's confirmation (none applied; `.specs/` untouched):

1. `ui-ux-specs.md` 1.11 "ITEM PAGE (editable)", new bullet after the Contents editor bullet (D-05, D-06; written once for the whole phase):
   ```diff
   + - **Links control.** The Links control closes the column. Each row shows a grip handle, an outline icon for the kind of
   +   target (globe-alt for a web address, envelope for a mail address or a saved email, document-text for a note, folder for a
   +   folder, document for any other file), the caption as an accent-coloured clickable text whose tooltip is the target, and the
   +   circular small pencil and "×" (28 DIP). Under the list are the secondary buttons "Add link" and "New document". The list
   +   scrolls when it is taller than 240 DIP.
   ```
   (This plan delivers the caption rows, the pencil and "Add link"; icons, tooltip and scrolling come with 05-15, the grip, "×" and "New document" with 05-06, 05-08 and 05-12.)
2. `ui-ux-specs.md` 2.1, page-history step names (D-08):
   ```diff
   - ... "Move tag '<name>'", "Set link" and "Edit link" (a link edit is its own page step, after the pending typing of the Contents visit).
   + ... "Move tag '<name>'", "Set link" and "Edit link" (a link edit is its own page step, after the pending typing of the Contents visit),
   + "Add LINK '<caption>'", "Edit LINK '<caption>'" (the caption after the edit), "Remove LINK '<caption>'" and "Move LINK '<caption>'"
   + (captions shortened like the names above).
   ```
   Combine with the shortening-rule wording proposed under "Conflicts" above.

## Known Stubs

None. The control's kind icons, target tooltip, scrolling height and its Action Registry rows are deliberately left to plan 05-15 (stated in the plan); the caption is not yet clickable (plan 05-04).

## Threat Flags

None. T-5-09 is mitigated as planned (`LinkRules` checks before the transaction, store snapshot and session history unchanged on refusal, covered by `ALinkWithABlankCaptionOrTarget_IsRejected_AndNothingIsWritten`); T-5-SC: no package and no icon added.

## Self-Check: PASSED

- Files: src/Todo2026.Core/Links/LinkList.cs, src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs, src/Todo2026.App/ViewModels/LinkRowViewModel.cs, src/Todo2026.App/Views/LinksView.xaml(.cs), tests/Todo2026.Tests/LinkListTests.cs, tests/Todo2026.Tests/ItemPageLinksTests.cs exist.
- Commits c5b1150, 53e20be, c87e3d0, 9ccef0e are ancestors of HEAD.
