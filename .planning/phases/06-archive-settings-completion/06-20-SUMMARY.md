---
phase: 06-archive-settings-completion
plan: 20
subsystem: links-drop
tags: [wpf, ole-drag-drop, undo, hardening, d-30]

requires:
  - phase: 06-archive-settings-completion
    provides: "06-15 foreground helper for focus tests; 06-03 ARCHIVE opens ITEM PAGEs"
provides:
  - "LinksView.ObserveDropAsync and ItemPageViewModel.ReportDropFailure: a drop that fails after its first await is reported"
  - "Byte-exact memory-block email copy (FD_FILESIZE cut, trailing NULs of an .eml removed, .msg never trimmed)"
  - "DropResult.LocalItem(FullPath) without IsFolder; no Directory.Exists in the drop"
  - "Pending email copies tracked once (TrackPendingOperation); PendingEmailCopies removed"
  - "Closed-page guard in the New document flow"
  - "Focus moves to the dragged row's caption button when a LINK grip drag starts in a text field"
affects: [06-19 email converter input, phase 6 verification, ui-ux-specs 1.10 and 1.11]

actuals:
  tokens: 12000
  tasks: 3
  commits: 7
plan_head_before: d8faa57b40a2675d409b42f1a4571d7afbcbd38f
plan_head_after: 58b141824cdbf918eaffe27c6b43d0ab9befef26

tech-stack:
  added: []
  patterns:
    - "Observe every discarded async task of a view handler and report its failure through the page's notification center"
    - "Cut foreign memory blocks to the size the source declares; never trust GlobalSize"

key-files:
  created: []
  modified:
    - src/Todo2026.App/Views/LinksView.xaml.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.NewDocument.cs
    - src/Todo2026.App/Services/Drops/OleInterop.cs
    - src/Todo2026.App/Services/Drops/DropReader.cs
    - src/Todo2026.App/Services/Drops/DropResult.cs
    - src/Todo2026.App/Views/Reorder/LinkReorderController.cs
    - tests/Todo2026.Tests/ItemPageDropTests.cs
    - tests/Todo2026.Tests/DropReaderTests.cs
    - tests/Todo2026.Tests/DropReaderEmailTests.cs
    - tests/Todo2026.Tests/ItemPageEmailDropTests.cs
    - tests/Todo2026.Tests/ItemPageNewDocumentTests.cs
    - tests/Todo2026.Tests/LinkReorderControllerTests.cs
    - tests/Todo2026.Tests/Support/FakeDataObject.cs

key-decisions:
  - "ObserveDropAsync and ReportDropFailure are public, not private/internal: the test assembly has no InternalsVisibleTo and the view already exposes its test seams as public statics"
  - "A declared FD_FILESIZE of 0 is treated as 'no size declared' (a source that does not know the length), never as an empty message"
  - "The closed-page guard of the New document flow runs twice (after the write, before the launch; and after the launch) so a page closed in between never opens a file for nothing"
  - "The focus move at a grip drag applies only to a TextBoxBase inside the ItemPageView that hosts the list"

patterns-established:
  - "Focus off a text field at drag start so the field's typing commits as its own page step before the move step"

requirements-completed: [UI-07]

coverage:
  - id: D1
    description: "A drop that fails after its first await shows one 'The link could not be added' notice with the cause and 'Your data is unchanged.'; nothing is lost in an unobserved task"
    requirement: UI-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageDropTests.cs#ADropThatFailsAfterItsFirstAwait_ShowsOneNotice_AndChangesNothing"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageDropTests.cs#ADropThatFails_IsReportedByTheLinksControl"
        status: pass
    human_judgment: false
  - id: D2
    description: "A dropped RFC 822 memory block is stored with exactly the message bytes (descriptor size, else trailing NULs of an .eml removed; a .msg is never trimmed; the 100 MB cap stays)"
    requirement: UI-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DropReaderEmailTests.cs#AMemoryBlock_WithJunkAfterTheMessage_IsCutToTheDescriptorSize"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DropReaderEmailTests.cs#AnEmlMemoryBlock_WithoutADeclaredSize_LosesItsTrailingNuls"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DropReaderEmailTests.cs#AMsgMemoryBlock_WithoutADeclaredSize_IsNeverTrimmed"
        status: pass
    human_judgment: false
  - id: D3
    description: "The drop never asks the disk whether a path is a folder; the folder LINK kind still comes from the text"
    requirement: UI-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DropReaderTests.cs#OneFolder_IsALocalItem_WithItsPath_AndNoDiskProbe"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageDropTests.cs#OneFolderDropped_HasItsNameAsTheCaption"
        status: pass
    human_judgment: false
  - id: D4
    description: "Pending email copies are tracked once, in the pending operations; a leave still waits for a running copy"
    requirement: UI-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageEmailDropTests.cs#ACopyInFlight_IsPending_UntilTheLinkIsAppended"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageEmailDropTests.cs#ACloseRequestedWhileTheCopyIsInFlight_WaitsForIt_ThenDiscardRemovesTheCopy"
        status: pass
    human_judgment: false
  - id: D5
    description: "A page closed while New document runs removes the new file again, adds no LINK and names any file left on disk"
    requirement: UI-07
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageNewDocumentTests.cs#APageClosedWhileTheNoteIsCreated_RemovesTheNewFile_AndAddsNoLink"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageNewDocumentTests.cs#APageClosedWhileTheNoteIsCreated_NamesTheFileThatCannotBeRemoved"
        status: pass
    human_judgment: false
  - id: D6
    description: "Ctrl+Z after a LINK grip drag started in a text field undoes the move, the next Ctrl+Z the typing"
    requirement: UI-07
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/LinkReorderControllerTests.cs#ADragStartedInATextField_MovesTheFocusToTheRowCaption_SoUndoUndoesTheMove"
        status: pass
    human_judgment: true
    rationale: "The tests script the Thumb events; a real mouse press on a grip with a real caret in a field is the end-of-phase human check named in the plan. The focus tests also depend on the OS foreground and flake while other suites run."

duration: 75min
completed: 2026-12-02
status: complete
---

# Phase 6 Plan 20: Drop and LINK-list hardening (D-30) Summary

**A failed drop is always reported, a dropped email is stored byte-exact, the drop never probes the disk for folders, and Ctrl+Z after a LINK grip drag undoes the move because the focus leaves the text field when the drag starts.**

## Performance

- **Duration:** about 75 min
- **Tasks:** 3 (tracer, two auto) - 7 commits (3 RED, 3 GREEN, 1 refactor)
- **Files modified:** 14 (13 planned plus `tests/Todo2026.Tests/Support/FakeDataObject.cs` for the sized descriptor)

## Accomplishments

- IN-08 (tracer): `LinksView.ObserveDropAsync` awaits the started drop; any failure except `OutOfMemoryException` reaches `ItemPageViewModel.ReportDropFailure`, which posts "The link could not be added" with the `StoreFailure` cause and "Your data is unchanged." The observer never faults, so no exception can reach `TaskScheduler.UnobservedTaskException`. `DropData` still reads the data object synchronously under the wait cursor and returns before the dialog completes.
- IN-02: `OleInterop.HGlobalToBytes(hGlobal, maxBytes, exactSize, trimTrailingNuls)` copies `min(GlobalSize, exactSize)` bytes when the descriptor declares a size (`FD_FILESIZE` 0x40, high at offset 64, low at 68); otherwise it copies the block and, for an `.eml` only, drops trailing `0x00` bytes in place before the copy. A `.msg` is never trimmed (06-19 feeds those bytes to `EmailConverter`). The 100 MB cap is checked on the size to copy, before the copy.
- IN-03: `DropResult.LocalItem(string FullPath)`; `Directory.Exists` is gone from `DropReader`. The folder LINK kind is still decided by `LinkKinds` from the text.
- IN-06: the second list `_emailCopies` and the test-only `PendingEmailCopies` are removed; `DropEmailAsync` awaits `TrackPendingOperation(CopyEmailAsync(...))`.
- IN-07: the `_disposed` branch of `CopyEmailAsync` is kept and documented; `CreateAndLinkAsync` gets the same guard (twice: after the file is written and after the launch) with the existing New document failure title and the leftover naming.
- UAT observation: `LinkReorderController.MoveFocusOffTextField` moves the keyboard focus to the dragged row's `ItemPage.Link.Open` button when a `TextBoxBase` inside the `ItemPageView` has it, before the drag state is applied. The field's visit ends and its typing is committed as "Edit description" first; after the drop, `Ctrl+Z` undoes "Move LINK 'B'" and the next one the typing.

## Task Commits

1. **Task 1 (tracer): observed drop** - RED `7dea7f4` (test), GREEN `8684c35` (feat)
2. **Task 2: byte-exact email, no folder probe** - RED `46bff07` (test), GREEN `8e3d63a` (feat)
3. **Task 3: closed-page guard, grip-drag focus, single tracking** - RED `842fc70` (test), GREEN `7f6d875` (feat), `58b1418` (refactor, IN-06)

**Plan metadata:** the commit of this SUMMARY (docs).

## TDD Notes (RED evidence)

The project's runner is MSTest (`dotnet test`); its console report is not one of the formats `gsd_run check tdd-red-evidence` parses, so RED was judged semantically from the real run output, committed before GREEN:

- Task 1 RED: `ADropThatFailsAfterItsFirstAwait...` and `ADropThatFails_IsReportedByTheLinksControl` failed on `Assert.AreEqual(1, Notifications.Items.Count)` (expected 1, actual 0). The test needed two no-op stubs (`ReportDropFailure`, `ObserveDropAsync`) to compile; the failure is on the planned assertion, not on a build error. The success-path test passed (guards the existing behavior).
- Task 2 RED: `AMemoryBlock_WithJunkAfterTheMessage...` (expected 246, actual 262), `AnEmlMemoryBlock_WithoutADeclaredSize...` (element count differs), `OneFolder_IsALocalItem_WithItsPath_AndNoDiskProbe` (`IsFolder` property exists). The `.msg`-never-trimmed and cap rows passed before the change by design (regression guards).
- Task 3 RED: both New document tests (expected 0 LINKs, actual 1) and the text-field focus test (focus stayed in the TextBox). The "no text field has the focus" row passed before (guard).
- IN-06 changed no behavior (the copy was already tracked); the test was rewritten to `HasPendingOperations`, so it is a refactor commit with no RED.

## Decisions Made

See `key-decisions` above. Each is small and local; none changes a spec statement beyond the two write-backs below.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] `ObserveDropAsync` and `ReportDropFailure` are public**
- **Found during:** Task 1
- **Issue:** the plan asks for a `private static` observer and an `internal` report method; the test assembly has no `InternalsVisibleTo`, so neither could be driven by a test.
- **Fix:** both are `public`, as the other test seams of `LinksView` already are (`EffectFor`, `HandleRowPreviewMouseDown`).
- **Files modified:** `src/Todo2026.App/Views/LinksView.xaml.cs`, `src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs`
- **Committed in:** `8684c35`

**2. [Rule 2 - Missing critical] A declared size of zero is "not declared"**
- **Found during:** Task 2
- **Issue:** a source that sets `FD_FILESIZE` with 0 would have cut a real message to nothing.
- **Fix:** `DeclaredSize` returns null for 0.
- **Files modified:** `src/Todo2026.App/Services/Drops/DropReader.cs`
- **Committed in:** `8e3d63a`

**3. [Rule 2 - Missing critical] Second closed-page guard after the launch**
- **Found during:** Task 3
- **Issue:** the plan asked for one guard after the await; a page closed during the (worker) launch would still receive the LINK.
- **Fix:** the guard runs after the write (before the launch) and again after the launch.
- **Files modified:** `src/Todo2026.App/ViewModels/ItemPageViewModel.NewDocument.cs`
- **Committed in:** `7f6d875`

**4. [Rule 3 - Blocking] Test support: sized virtual-file descriptor**
- **Issue:** `FakeDataObject` could not declare `FD_FILESIZE`.
- **Fix:** `WithSizedGroup(name, size)` added (a file outside the plan's list).
- **Files modified:** `tests/Todo2026.Tests/Support/FakeDataObject.cs`
- **Committed in:** `46bff07`

---

**Total deviations:** 4 auto-fixed (2 Rule 2, 2 Rule 3). **Impact on plan:** none on scope; all needed for testability or correctness.

## Issues Encountered

- The environment's foreground is unreliable while other suites run (two other plans were running): `GetForegroundWindow` was zero for stretches, so the two new focus tests and unrelated focus tests failed intermittently. Output of the failed runs was kept. The two new tests passed in isolation (twice) and in the full run. Four runs of `scripts/verify.ps1` were needed: run 1 failed on 6 unrelated focus/popup tests (BacklogFilterView, ContentsEditor text colour popup, Previous/Next chevrons), run 2 on `TagReorderControllerTests.TheBarUnloading_DuringADrag_CleansUp`, run 3 on a BacklogFilter `Esc_WithTheListOpen...`; each of those passes on rerun and none touches this plan's code. Run 4: `VERIFY PASSED` (2252 passed, 2 skipped, 0 failed).
- The Phase 5 UAT human check (type in the Description, drag a LINK by its grip, `Ctrl+Z`) is left to the end-of-phase human verification; a real mouse capture cannot be produced in the test host.

## Decisions needing spec write-back (specs are not edited here)

- ui-ux-specs 1.10, the LINK drag bullet: "When the drag starts while a text field has the focus, the focus moves to the LINK's caption, so Undo after the drop undoes the move." (D-30)
- ui-ux-specs 1.11 notices: "The link could not be added", the cause, "Your data is unchanged." for a drop that fails after the dialog (D-30, IN-08).
- Candidate (new, implementation-chosen wording): the New document failure cause "The ITEM PAGE was closed before the document was linked." (the email counterpart already reads "...before the copy was saved.").

## Known Stubs

None.

## Threat Flags

None. No new endpoint, auth path or schema; the threat register items T-06-48, T-06-49 and T-06-50 are mitigated as planned (observed drop, size-exact copy, folder probe removed). Residual as recorded in the plan: the temporary-mail check of a dropped mail file still resolves its final path at the drop.

## User Setup Required

None - no external service configuration required.

## Next Phase Readiness

- 06-19 sees the same converter input in either order (the NUL trim applies to an `.eml` only).
- Human check at the end of the phase: type in the Description, drag a LINK by its grip to a new place, press `Ctrl+Z` (the LINK goes back, the typing stays), press it again (the typing is undone).

## Self-Check: PASSED

- Files: all 14 modified files exist; SUMMARY present.
- Commits `7dea7f4`, `8684c35`, `46bff07`, `8e3d63a`, `842fc70`, `7f6d875`, `58b1418` are ancestors of HEAD; `commits: 7` measured from `plan_head_before`.
- Acceptance criteria: `_ = page.DropAsync` 0; `ObserveDropAsync` 3 lines; "The link could not be added" 1; `IsFolder` in DropResult 0; `Directory.Exists(full)` 0; `exactSize` 4; `_emailCopies` 0; `_disposed` in NewDocument 2; `TextBoxBase` 1.
- Plan verification: filtered runs passed; `scripts/verify.ps1` printed `VERIFY PASSED` (run 4).
- `.specs/`, STATE.md and ROADMAP.md untouched.

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-12-02*
