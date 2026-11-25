---
phase: 05-links-windows-integration
plan: 05
subsystem: contents-editor-links
status: complete
tags: [links, open-link, contents, richtextbox, wpf, cursor, tooltip, integ-01, scan-test]

requires:
  - phase: 05-links-windows-integration
    provides: "05-04 TargetOpener and ItemPageViewModel.OpenLinkCommand (CanExecute: no dialog open; available when read-only); 05-01 D-15 stored-Contents allowlist"
provides:
  - "ContentsLinks.LinkAt(RichTextBox, Point): GetPositionFromPoint(point, snapToText: false) + FindLink parent walk"
  - "ContentsEditorView.TryOpenLinkAt(Point, ModifierKeys): Ctrl+Click while editable, plain click while read-only, never behind a dialog; hands ContentsLinks.TargetOf(link) to page.OpenLinkCommand"
  - "Editor.PreviewMouseLeftButtonDown handled only for the open gesture (caret, selection and focus stay)"
  - "ContentsEditorView.RefreshLinkPointer(Point, ModifierKeys): hand exactly when a click would open, else Cursors.IBeam, Mouse.UpdateCursor"
  - "ContentsEditorView.RefreshLinkTip(Point) / RunLinkTipTick() / IsLinkTipOpen / LinkTipText: the view-owned manual ToolTip 'Ctrl+Click to open'"
  - "Window PreviewKeyDown/PreviewKeyUp (Ctrl) and Deactivated hooked while the view is loaded; MouseLeave, LostKeyboardFocus, Unloaded and Release reset the pointer"
  - "IntegrationScanTests.Source_NamesNoApplicationToLaunch (INTEG-01) with a whole-name matcher and its own helper rows"
affects: [05-14 smoke / UAT, phase-6 read-only ITEM PAGE (Editor.IsReadOnly wiring)]

actuals:
  tokens: 9500   # chars/4 over the realized diff of the 4 changed files (37997 chars)
  tasks: 2
  commits: 4
plan_head_before: f355fb655b608d9b8f3697edc347f44b05f35e51
plan_head_after: d1280985dffe666c02ca064f4a5c477b2be8a20b

tech-stack:
  added: []
  patterns:
    - "Pointer gestures on document content are decided in the view from GetPositionFromPoint(snapToText: false); the open itself is the page's command"
    - "One predicate (LinkToOpenAt) decides both the click and the cursor: the hand shows exactly where a click would open"
    - "A tooltip over inline document content is a view-owned ToolTip opened by a DispatcherTimer after ToolTipService.GetInitialShowDelay; nothing is written into the FlowDocument"
    - "Timers that matter to behaviour get a public tick method for the tests (RunSyncTick, RunLinkTipTick)"

key-files:
  created:
    - tests/Todo2026.Tests/ContentsEditorLinkTests.cs
    - tests/Todo2026.Tests/IntegrationScanTests.cs
  modified:
    - src/Todo2026.App/Services/ContentsLinks.cs
    - src/Todo2026.App/Views/ContentsEditorView.xaml.cs

key-decisions:
  - "Tooltip variant shipped: MANUAL ToolTip (PlacementTarget = Editor, Placement = Mouse, opened by a DispatcherTimer after ToolTipService.GetInitialShowDelay(Editor) ms of rest over a link). The framework tooltip was probed with a real pointer and never opened"
  - "With the editor read-only the pointer over a link is the hand without Ctrl (a plain click opens there), and no 'Ctrl+Click to open' tip is shown (it would be false)"
  - "A Ctrl+Click on a link while an earlier open is still running (OpenLinkCommand busy) is still consumed: the caret does not move, and nothing more is launched"
  - "The second click of a double click on a link is consumed but opens nothing (one launch per gesture)"
  - "Any key press closes the tip, Ctrl included (pressing Ctrl over a link swaps the tip for the hand cursor)"
  - "INTEG-01 scan matches whole names only (no letter, digit or underscore around them): the plan's plain substring check false-positives on SettingsWriteResult ('swriter')"

patterns-established:
  - "Embedded links never carry view state: Cursor and ToolTip stay on the editor and the view (T-5-17), and a test pins that every Hyperlink has no local ToolTip or Cursor"

requirements-completed: [ITEM-18, INTEG-01]

coverage:
  - id: D1
    description: "Tracer: Ctrl+Click on an embedded link in the editable Contents starts its stored target (path with a space and '#') through OpenLinkCommand and TargetOpener; caret offset and empty selection unchanged; the page has no changes"
    requirement: "ITEM-18"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ContentsEditorLinkTests.cs#CtrlClickOnAnEmbeddedLink_OpensItsStoredTarget_AndKeepsTheCaret"
        status: pass
    human_judgment: false
  - id: D2
    description: "A plain click in the editable Contents opens nothing; a Ctrl+Click right of a line that ends with a link opens nothing (snapToText false); nothing opens behind an open dialog; LinkAt finds the link under a point and nothing on plain text"
    requirement: "ITEM-18"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ContentsEditorLinkTests.cs (PlainClickOnAnEmbeddedLink_WhileEditable_OpensNothing, CtrlClickRightOfTheEndOfALine_OpensNothing, CtrlClickOnAnEmbeddedLink_WhileADialogIsOpen_OpensNothing, LinkAt_FindsTheLinkUnderAPoint)"
        status: pass
    human_judgment: false
  - id: D3
    description: "With Editor.IsReadOnly true a plain click on an embedded link opens it"
    requirement: "ITEM-18"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ContentsEditorLinkTests.cs#PlainClickOnAnEmbeddedLink_WhileReadOnly_OpensIt"
        status: pass
    human_judgment: false
  - id: D4
    description: "Hand cursor only with Ctrl over a link; I-beam over plain text, right of a line, after Ctrl is released; MouseLeave, window Deactivated and LostKeyboardFocus restore the I-beam"
    requirement: "ITEM-18"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ContentsEditorLinkTests.cs (CtrlOverALink_ShowsTheHandCursor_OtherwiseTheIBeam, TheHandCursor_IsResetByMouseLeave_LostFocus_AndWindowDeactivation)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Tip 'Ctrl+Click to open' opens after a rest on a link in the editable Contents and closes off the link, on a key, on a mouse button, on MouseLeave and on focus loss; no tip while read-only; no Hyperlink gets a ToolTip or Cursor and the serialized Contents are unchanged"
    requirement: "ITEM-18"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ContentsEditorLinkTests.cs (RestingOnALink_ShowsTheCtrlClickTip_AndEveryExitClosesIt, NoTip_WhileReadOnly, HandAndTip_WriteNothingIntoTheDocument)"
        status: pass
    human_judgment: false
  - id: D6
    description: "INTEG-01: no .cs or .xaml under src names a shell or Office executable, comments included"
    requirement: "INTEG-01"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/IntegrationScanTests.cs (Source_NamesNoApplicationToLaunch, ApplicationNamesIn_FindsWholeNamesOnly)"
        status: pass
    human_judgment: false
  - id: D7
    description: "Real pointer in the Debug build: holding Ctrl over an embedded link shows the hand; resting on a link shows 'Ctrl+Click to open' near the pointer in the app's tooltip style; Ctrl+Click opens; a plain click puts the caret into the caption"
    requirement: "ITEM-18"
    verification: []
    human_judgment: true
    rationale: "Tests drive the view with constructed points and modifiers (never the real mouse); the cursor shape on screen, Ctrl pressed while the pointer rests, and the tooltip look are the plan's end-of-phase UAT human-check"

duration: ~25min
completed: 2026-11-25
---

# Phase 5 Plan 05: Ctrl+Click on embedded links in the Contents Summary

**Embedded links in the Contents now open. While the Contents are editable, a Ctrl+Click on a link opens it. While the editor is read-only, a plain click opens it. The link's stored target (`NavigateUri.OriginalString`) goes to the page's `OpenLinkCommand`, so the shared `TargetOpener` decides and launches. The click is consumed in `PreviewMouseLeftButtonDown`, so the caret and the selection stay where they were. While Ctrl is held over a link the pointer is the hand. Resting on a link shows a "Ctrl+Click to open" tip, which is a view-owned ToolTip: the framework tooltip never opened. A source scan now keeps any application name out of `src` (INTEG-01).**

## Performance

- **Duration:** about 25 min, including reading the context. The first commit was at 15:40Z and the last at 15:49Z.
- **Tasks:** 2 of 2 (Task 1 tracer, Task 2 auto), both TDD.
- **Files:** 4 (2 created, 2 modified).

## Accomplishments

- **`ContentsLinks.LinkAt`** finds the link under a point with `GetPositionFromPoint(point, snapToText: false)` plus the existing `FindLink` parent walk. With snapping on, a point right of a line that ends with a link would find that link. The header comment no longer says that opening "is Phase 5". It now says that nothing in the class opens a link, and that the view hands `TargetOf(link)` to `OpenLinkCommand`.
- **`ContentsEditorView.TryOpenLinkAt`.** A single private predicate, `LinkToOpenAt`, decides whether a click opens:
  - there must be a page and no open dialog;
  - while editable, Ctrl must be held; while read-only, a plain click is enough;
  - there must be a link under the point.

  If an open is still running, the click is consumed but starts nothing. `OnEditorPreviewMouseLeftButtonDown` sets `e.Handled` from that decision, so a plain click on a link still reaches the editor and places the caret.
- **`RefreshLinkPointer`** uses the same predicate, so the cursor is the hand exactly where a click would open. Everywhere else it assigns `Cursors.IBeam` explicitly (A7). `Mouse.UpdateCursor()` is called only when the cursor actually changes. It is called from:
  - the editor's `PreviewMouseMove`;
  - the window's `PreviewKeyDown`/`PreviewKeyUp` for Ctrl, at the resting pointer. A KeyUp checks whether the other Ctrl key is still down.
- **Resets (Pitfall 7):** `MouseLeave`, `LostKeyboardFocus`, window `Deactivated` and `Unloaded` restore the I-beam and close the tip. The window is hooked on `Loaded` and unhooked on `Unloaded`. `Release` closes the tip.
- **The tip** is a `ToolTip` owned by the view: content "Ctrl+Click to open", `PlacementTarget = Editor`, `Placement = Mouse`. It opens when a `DispatcherTimer` with interval `ToolTipService.GetInitialShowDelay(Editor)` ticks after a rest over a link (every move restarts the delay). It closes:
  - when the pointer leaves the link;
  - on any key (window PreviewKeyDown);
  - on any mouse button (editor PreviewMouseDown);
  - on MouseLeave, focus loss or window deactivation.

  It never shows while read-only or behind a dialog. `RunLinkTipTick()` lets the tests run the tick without waiting for the timer.
- **`IntegrationScanTests.Source_NamesNoApplicationToLaunch`** scans every `.cs` and `.xaml` under `src` (obj and bin excluded) for the nine names, ignoring case and including comments. Data rows test the matcher itself on planted names and on identifiers that only contain the letters.

## Task Commits

1. Task 1 RED: `9910ca6` test(05-05): add failing Ctrl+Click tests for embedded links in the Contents (D-03)
2. Task 1 GREEN: `3d2840e` feat(05-05): Ctrl+Click on an embedded link in the Contents opens it through the page's OpenLinkCommand (D-03, ITEM-18)
3. Task 2 RED: `1c9f2b5` test(05-05): add failing hand-cursor and Ctrl+Click tip tests; INTEG-01 source scan (D-25, Pitfall 7)
4. Task 2 GREEN: `d128098` feat(05-05): hand cursor and Ctrl+Click tip over embedded links, with every reset path (D-25, Pitfall 7)

## Tooltip variant (D-25)

The **manual ToolTip** shipped. Before choosing, I ran a one-off probe as a scratch test. It was never committed and was deleted after the run. The probe moved the real pointer with `SetCursorPos` over a link in a hosted ITEM PAGE window that was topmost and activated. The probe assigned `ToolTipService.SetToolTip(Editor, tip)` from `PreviewMouseMove` once the pointer was over the link, then let the pointer rest for 2.5 s. The log:

- `dynamic on link: tip set=True opened=0 isOpen=False mouseOver=True`: the framework tooltip assigned to the editor never opened.
- `static on window: opened=1 isOpen=True`: a static tooltip on the window did open in the same run, so the harness itself can show tooltips.

The likely cause is that a link is not a hit-test element of its own (`IsDocumentEnabled` is False), so the tooltip service never sees the pointer enter something new. This matches research Pattern 6.

## Verification

- **Task 1 filter** (ContentsEditorLink, ContentsLink, ContentsToolbar, ItemPageContents): 53 passed, 0 failed.
- **Tracer gate:** the run was interactive, in end-of-phase mode, and the verify step was automated only. The verify command was re-run and passed, so the plan went on to Task 2.
- **Task 2 filter** (ContentsEditorLink, IntegrationScan, SafetyScan, ContentsToolbar): 35 passed, 0 failed.
- **`scripts/verify.ps1`:**
  - The first run failed on `BacklogFilterViewTests.DownThenEnter_CompletesTheToken_WithoutFiltering_AndTheNextEnterFilters`. That test is unrelated to this plan's files and belongs to the known focus-dependent flake class. It passed alone, and the full gate passed on rerun.
  - Second run: 1453 passed, 2 ignored (both pre-existing), 0 failed. **`VERIFY PASSED`**.
- **Acceptance greps:**
  - `GetPositionFromPoint` in ContentsLinks.cs: 1;
  - `OpenLinkCommand` in ContentsEditorView.xaml.cs: 3;
  - "that is Phase 5" in ContentsLinks.cs: 0;
  - "Ctrl+Click to open" in ContentsEditorView.xaml.cs: 1;
  - `Cursors.Hand` in ContentsEditorView.xaml.cs: 1;
  - `Source_NamesNoApplicationToLaunch` in IntegrationScanTests.cs: 1.

## TDD Gate Compliance

Each task has a `test(05-05)` RED commit followed by a `feat(05-05)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED:** the RED commit carried compile-only skeletons (`LinkAt` returned null, `TryOpenLinkAt` returned false). Three target tests failed on their planned assertions:
  - `CtrlClickOnAnEmbeddedLink_OpensItsStoredTarget_AndKeepsTheCaret` (`Assert.IsTrue(opened)`);
  - `LinkAt_FindsTheLinkUnderAPoint` (expected the Hyperlink, got null);
  - `PlainClickOnAnEmbeddedLink_WhileReadOnly_OpensIt` (`Assert.IsTrue(opened)`).

  The three "opens nothing" tests passed already, as expected for negative behaviour against a do-nothing skeleton.
- **Task 2 RED:** four target tests failed on their assertions. The two cursor tests failed on `Assert.AreSame(Cursors.Hand, ...)`, and the tip test and the no-write test failed on `Assert.IsTrue(IsLinkTipOpen)`. `NoTip_WhileReadOnly` is negative and passed. `IntegrationScanTests` passed in RED by design: it guards a tree that is already clean, and its helper rows prove it catches planted names.
- **RED-evidence classifier:** not run. MSTest console output is not a supported format, and a JUnit logger would mean a NuGet install, which is excluded (same as 05-04). I checked by hand that each target test ran and failed on the planned assertion, as listed above.

## Decisions Made

See key-decisions in the frontmatter. The tooltip variant is an implementation note, not a spec change, as the plan says. The behaviour I added on top of the plan's wording is listed under spec write-back below.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] INTEG-01 scan: substring match gives a false positive**
- **Found during:** Task 2, before writing the test.
- **Issue:** a plain case-insensitive `Contains` of "swriter" matches `SettingsWriteResult` in `src/Todo2026.Core/Settings/SettingsFile.cs`. The scan the plan specified would therefore fail on a correct tree.
- **Fix:** the scan uses a regex that matches whole names only: no ASCII letter, digit or underscore immediately before or after. A data row pins `SettingsWriteResult` as allowed, and other rows pin planted names in code and comments as found.
- **Files modified:** tests/Todo2026.Tests/IntegrationScanTests.cs
- **Commit:** 1c9f2b5

**2. [Minor] Window hooked on Loaded/Unloaded instead of Attach/Release**
- **Issue:** the plan says to hook the window's Ctrl keys and `Deactivated` in `Attach`. `Attach` can run from `DataContextChanged` before the view is in a window, and it returns early when the page is the same.
- **Fix:** a separate `HookWindow(Window.GetWindow(this))` runs on `Loaded`, and `HookWindow(null)` plus a pointer reset run on `Unloaded`. `Release` still closes the tip.
- **Commit:** d128098

**3. [Minor] Analyzer CA1822 on the RED skeleton**
- **Issue:** analyzers are errors, and the first skeleton of `TryOpenLinkAt` was flagged as "could be static".
- **Fix:** the skeleton reads instance state. It was replaced in GREEN.
- **Commit:** 9910ca6

**Total deviations:** 3 (1 bug in the planned test, 2 minor). **Impact:** none on scope. Only the four planned files were changed, and no shared file outside the plan's list was touched.

## Issues Encountered

- `BacklogFilterViewTests.DownThenEnter_...` flaked once in the full run (focus class, unrelated) and passed on rerun.
- Working-copy line endings: the edited files are LF in this worktree (git normalizes them to LF in the repository, with `autocrlf=true`). The committed content is unaffected.

## Conflicts between normative documents

None new. The known ones are not re-reported: ui-ux-specs 1.11 still has the old link hint (versus D-02), and ui-ux-specs 2.1 shortens step names at 39 characters while the code shortens at 40.

## Decisions needing spec write-back

This is a proposal for the USER's confirmation. Nothing has been applied, and `.specs/` is untouched.

1. **`ui-ux-specs.md` 2.4, row `EditItem.OpenLink`.** The row describes the cursor and the tip only for the editable Contents. The implementation chose this for read-only mode and for the tip's lifetime:
   ```diff
   - ... On an embedded link in the Contents: Ctrl+Click while the Contents are editable (a plain click places the caret; the pointer is a hand while Ctrl is held over the link, and the tooltip reads "Ctrl+Click to open"); a plain click in read-only mode.
   + ... On an embedded link in the Contents: Ctrl+Click while the Contents are editable (a plain click places the caret; the pointer is a hand while Ctrl is held over the link, and resting on the link shows the tooltip "Ctrl+Click to open", which any key or mouse button dismisses); a plain click in read-only mode (the pointer is a hand over the link and no tooltip is shown).
   ```

## Known Stubs

None. The RED skeletons were replaced in the GREEN commits of the same tasks.

## Threat Flags

None beyond the plan's threat model:
- **T-5-16:** only Ctrl+Click opens in editable mode. Tests cover the plain click, the point right of a line and the open dialog, and every open goes through `OpenLinkCommand` and `TargetOpener`.
- **T-5-17:** nothing is written on any Hyperlink. A test asserts that no Hyperlink has a local ToolTip or Cursor value and that the serialized Contents are unchanged.
- **T-5-SC:** no package was added.

## User Setup Required

None.

## Next Phase Readiness

- Phase 6 only has to set `Editor.IsReadOnly` for a page opened for viewing. A plain click then opens, the hand shows on hover, and no tip appears.
- End-of-phase UAT (D7) checks four things in the Debug build:
  - the hand with Ctrl over a link;
  - pressing Ctrl while the pointer rests on a link;
  - the tip's look and position;
  - a plain click placing the caret in a caption.
- REQUIREMENTS.md, STATE.md and ROADMAP.md were not touched: the orchestrator owns them.

## Self-Check: PASSED

- Files: `src/Todo2026.App/Services/ContentsLinks.cs`, `src/Todo2026.App/Views/ContentsEditorView.xaml.cs`, `tests/Todo2026.Tests/ContentsEditorLinkTests.cs` and `tests/Todo2026.Tests/IntegrationScanTests.cs` exist.
- Commits 9910ca6, 3d2840e, 1c9f2b5 and d128098 are on HEAD (4 commits since plan_head_before f355fb6).
