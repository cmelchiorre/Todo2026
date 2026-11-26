---
phase: 05-links-windows-integration
plan: 11
subsystem: ui
tags: [wpf, mvvm, backlog, delete, links, managed-files, dialog]

requires:
  - phase: 05-links-windows-integration
    provides: "ManagedFileStore.DeleteFiles and FileLeftOnDisk (05-09); ManagedPath.Normalize/KeyComparer (05-17); TargetClassifier (05-02)"
provides:
  - "ManagedPath.ManagedFilesOf(IEnumerable<Link>) -> IReadOnlyList<ManagedLinkFile>; record ManagedLinkFile(RelativeTarget, FileName, Caption)"
  - "BacklogService.LinksOf(Guid): copies of the stored LINKs, empty for a gone ITEM, read only"
  - "DeleteItemFilesDialogViewModel + enum DeleteItemFilesChoice { Cancel, ItemOnly, ItemAndFiles }; DeleteItemFilesDialogView (automation ids DeleteFilesDialog.*)"
  - "BacklogPageViewModel ctor parameter ManagedFileStore files; Delete branch: record first, then the files only for 'Delete ITEM and files'; one files-left-on-disk notice"
affects: [05-14, 05-10, archive-export-delete]

actuals:
  tokens: 12000
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Both delete answers reach the one permanent-deletion call; the file side effect follows only after it succeeded (D-13, D-26)"
    - "Best-effort leftovers reported in one notice whose last sentence states what did happen ('The ITEM was deleted.')"

key-files:
  created:
    - src/Todo2026.App/ViewModels/Dialogs/DeleteItemFilesDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/DeleteItemFilesDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/DeleteItemFilesDialogView.xaml.cs
    - tests/Todo2026.Tests/BacklogDeleteFilesTests.cs
  modified:
    - src/Todo2026.Core/Links/ManagedPath.cs
    - src/Todo2026.Core/Backlog/BacklogService.cs
    - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/ManagedPathTests.cs
    - tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs
    - tests/Todo2026.Tests/BacklogPageViewModelTests.cs

key-decisions:
  - "Button row Cancel, 'Delete ITEM and files' (neutral), 'Delete ITEM only' (primary, rightmost, initial focus): the order of every other three-choice dialog"
  - "ManagedLinkFile.RelativeTarget is the canonical Normalize key, not the LINK's raw text"
  - "The LINKs are read in the Delete branch, after the Archive/Delete dialog and before the managed-files dialog; a read failure shows 'The ITEM could not be deleted' and changes nothing"
  - "File rows read '<file name> - <caption>' in a non-focusable list that scrolls beyond Size.LinkListMaxHeight (240 DIP)"
  - "Leftover notice: 'A file was left on disk' / 'Files were left on disk', '<name>: <cause>' per file in LINK order, then 'The ITEM was deleted.'"

patterns-established:
  - "Delete-after-record: capture the managed files before the dialogs, delete the record through the single call, then ManagedFileStore.DeleteFiles"

requirements-completed: [BKLG-08]

coverage:
  - id: D1
    description: "Tracer: Delete on an ITEM with a managed file opens the managed-files dialog listing file and caption; 'Delete ITEM and files' deletes the record (session history emptied, card gone) and then the file"
    requirement: BKLG-08
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogDeleteFilesTests.cs#Tracer_DeleteItemAndFiles_DeletesTheRecordThenTheFile"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs#DeleteWithManagedFiles_ShowsTheFilesDialog_AndDeleteItemAndFilesDeletesBoth"
        status: pass
    human_judgment: false
  - id: D2
    description: "'Delete ITEM only' deletes the record and leaves the file; Cancel and Esc change nothing (Status, position, history, file)"
    requirement: BKLG-08
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogDeleteFilesTests.cs (DeleteItemOnly_DeletesTheRecord_AndLeavesTheFileOnDisk, Cancel_ChangesNothing_AndTouchesNoFile)"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs#EscInTheFilesDialog_ChangesNothing"
        status: pass
    human_judgment: false
  - id: D3
    description: "3a.3a: files held open are left on disk, the ITEM is deleted, one notice names each file in LINK order and ends 'The ITEM was deleted.'; an already-gone file is ignored with no notice"
    requirement: BKLG-08
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogDeleteFilesTests.cs (AFileHeldOpen_IsLeftOnDisk_TheItemIsDeleted_AndOneNoticeNamesIt, TwoFilesLeftOnDisk_AreNamedInOneNotice_InTheOrderOfTheirLinks, AFileAlreadyGone_IsIgnored_WithNoNotice)"
        status: pass
    human_judgment: false
  - id: D4
    description: "3c: the ITEM gone at the moment of the choice shows 'The ITEM could not be deleted' and deletes no file"
    requirement: BKLG-08
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogDeleteFilesTests.cs#TheItemGoneAtTheMomentOfTheChoice_ShowsTheNotice_AndDeletesNoFile"
        status: pass
    human_judgment: false
  - id: D5
    description: "Boundary, empty and adjacency edges: no managed file or no LINK means no second dialog; several LINKs to one file list it once with the first caption; the USER's own file is never listed or deleted; Archive never opens the dialog"
    requirement: BKLG-08
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/BacklogDeleteFilesTests.cs (AnItemWithoutManagedFiles_IsDeletedWithNoSecondDialog, AnItemWithNoLinks_IsDeletedWithNoSecondDialog, SeveralLinksToOneFile_ListItOnce_AndDeleteItOnce, ALinkToTheUsersOwnFile_IsNeverListedOrDeleted, Archive_NeverOpensTheFilesDialog_AndTouchesNoFile)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ManagedPathTests.cs (ManagedFilesOf_*)"
        status: pass
    human_judgment: false
  - id: D6
    description: "One permanent-deletion call site in the page view model; the dialog files never contain it"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchitectureTests.cs#ItemDeletion_HasExactlyOneUserPath"
        status: pass
    human_judgment: false
  - id: D7
    description: "The look of the managed-files dialog in the Debug build (layout matching the Archive/Delete dialog, 'Delete ITEM only' focused)"
    verification: []
    human_judgment: true
    rationale: "Visual likeness and the focus ring on a real desktop are the plan's end-of-phase human-check; the tests assert texts, styles, order and logical focus only"

duration: 10min
completed: 2026-11-26
status: complete
plan_head_before: a7b7232bb084c0136a28635de58495fce65124e8
plan_head_after: 1c60b4a73a11fc4b8f85c59bdda815ed0f6f0ede
---

# Phase 5 Plan 11: Delete ITEM and its managed files Summary

**Deleting an ITEM that has LINKs to managed files now shows a second dialog after Delete. It lists each file once, with the caption of its first LINK, and offers Cancel, "Delete ITEM and files" and "Delete ITEM only". The record is always deleted first, through the one existing permanent-deletion call. The files follow only for "Delete ITEM and files", best effort, through `ManagedFileStore`. One notice names any file left on disk and says "The ITEM was deleted."**

## Performance

- **Duration:** about 10 min
- **Started:** 2026-11-26T11:43:40Z
- **Completed:** 2026-11-26T11:53:48Z
- **Tasks:** 2 (tracer + edges, both TDD: RED, then GREEN)
- **Files modified:** 12 (4 created, 8 modified)

## Accomplishments

- `ManagedPath.ManagedFilesOf(links)`:
  - lists only the LINKs that `TargetClassifier` calls `ManagedFile`;
  - keeps one entry per `Normalize` key (ignoring case), in the order of the first LINK, with that LINK's caption;
  - returns `ManagedLinkFile(RelativeTarget = key, FileName, Caption)`.
- `BacklogService.LinksOf(id)` returns copies of the stored LINKs, or an empty list when the ITEM is gone. It does not write.
- `DeleteItemFilesDialogViewModel`:
  - `DeleteItemFilesChoice { Cancel, ItemOnly, ItemAndFiles }`, with Cancel first;
  - the heading "Delete ITEM and its files?" and the message "'<title>' has files the app manages:";
  - `Files`.
- `DeleteItemFilesDialogView`:
  - the heading, the message and the file rows "<file name> - <caption>". The rows are not focusable and scroll beyond 240 DIP.
  - Buttons: Cancel (secondary), "Delete ITEM and files" (neutral), "Delete ITEM only" (primary, rightmost, initial focus through an input-priority dispatch).
  - Esc is a dialog-local Cancel. The view is mapped in `DialogOverlay`.
- `BacklogPageViewModel`:
  - the Delete branch is now `DeleteAsync`, which reads the managed files before the files dialog;
  - with no managed file it deletes with no second question (3a.1);
  - on Cancel it stops;
  - otherwise the one `_service` permanent-deletion call runs, then `_files.DeleteFiles` runs only when that succeeded and the choice was ItemAndFiles;
  - leftovers raise one notice (3a.3a).

## Task Commits

1. **Task 1 (tracer): the managed-files dialog, record first, then the file.** RED `e05fac3` (test), GREEN `03b866b` (feat).
   - Tracer gate: interactive run, `human_verify_mode` end-of-phase, and the `<verify>` is automated only. The verify passed (172/172) on the committed code, so I went on to Task 2.
2. **Task 2: the view and every other branch.** RED `fe62edf` (test), GREEN `1c60b4a` (feat).

**Plan metadata:** this SUMMARY commit (docs)

## Files Created/Modified

- `src/Todo2026.Core/Links/ManagedPath.cs`: `ManagedLinkFile` record and `ManagedFilesOf`.
- `src/Todo2026.Core/Backlog/BacklogService.cs`: `LinksOf`. The header comment of the permanent deletion now says it deletes the record only and that files follow in the page.
- `src/Todo2026.App/ViewModels/Dialogs/DeleteItemFilesDialogViewModel.cs` (new).
- `src/Todo2026.App/Views/Dialogs/DeleteItemFilesDialogView.xaml(.cs)` (new).
- `src/Todo2026.App/Views/DialogOverlay.xaml`: the DataTemplate.
- `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs`: the ctor parameter, `DeleteAsync` and `ReportFilesLeftOnDisk`.
- `tests/Todo2026.Tests/BacklogDeleteFilesTests.cs` (new): 15 tests (LinksOf, the tracer, every answer and edge).
- `tests/Todo2026.Tests/ManagedPathTests.cs`: 3 `ManagedFilesOf` tests.
- `tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs`: 2 real-window tests, plus a `Run` overload that passes the Data Path.
- `tests/Todo2026.Tests/Support/BacklogFixture.cs`: `NewPage` passes `FileStore`.
- `tests/Todo2026.Tests/BacklogPageViewModelTests.cs`: the one direct page construction passes `fixture.FileStore`.

## Decisions Made

- **Button order.** The plan lists the buttons as Cancel, "Delete ITEM only", "Delete ITEM and files". I used the order of every other three-choice dialog instead (ui-ux-specs 1.11: Archive/Delete, Remove LINK, unsaved changes): Cancel, then the neutral "Delete ITEM and files", then the primary "Delete ITEM only" rightmost. The choice that keeps the files is the primary and has the initial focus, so a reflex Enter never deletes a file.
- **Where the LINKs are read.** They are read in the Delete branch, after the Archive/Delete dialog returned Delete and before the managed-files dialog. Nothing is read or written while that dialog is open. Reading before the first dialog would make Archive depend on a read it does not need, and the list would describe the store as it was before the USER's first choice.
  - A read failure shows "The ITEM could not be deleted" with the cause and "Your data is unchanged.", and nothing changes.
  - An ITEM that is already gone gives an empty list, so the deletion call runs and the existing 3c notice appears.
- **`RelativeTarget` is the canonical key** (`Files\2026\11\a.eml`), not the LINK's raw text. `DeleteFiles` accepts either, and the key is trimmed and unique.
- **What "managed" means.** A LINK whose Target is a complete path is the USER's own file, even when the path points into `<DataPath>\Files\`. It is never listed and never deleted (T-5-30, tested). Only relative targets that `TargetClassifier` calls ManagedFile count.
- **The file list:**
  - each row reads "<file name> - <caption>", with the file name only and no `Files\yyyy\MM` folder, matching 05-17 and 05-09;
  - a long list scrolls inside `Size.LinkListMaxHeight` (240 DIP, the ITEM PAGE link list token);
  - the list is never a Tab stop.
- **The notice** reuses the 05-09 wording and causes, and ends with "The ITEM was deleted.":
  - one file: "A file was left on disk";
  - more files: "Files were left on disk";
  - the detail lists "<name>: <cause>" for each file, in LINK order, then "The ITEM was deleted."

## Decisions needing spec write-back

These need your confirmation and a version bump. I did not edit `.specs/`.

1. **ui-ux-specs 1.11, Dialogs (the managed-files dialog):**
   ```diff
   + The managed-files dialog of Delete ITEM has the heading "Delete ITEM and its files?", the line "'<ITEM title>' has files the
   + app manages:", and one row per file, "<file name> - <LINK caption>", each file once, in the order of its first LINK. The list
   + is not a Tab stop and scrolls beyond 240 DIP. The buttons read Cancel, "Delete ITEM and files" (neutral), "Delete ITEM only"
   + (primary, rightmost, initial focus), the order of the other three-choice dialogs. Esc is Cancel.
   ```
2. **ui-ux-specs 1.11, Failure notices (an example, because "Your data is unchanged." would be false here):**
   ```diff
   + A file left on disk after Delete ITEM: the title "A file was left on disk" ("Files were left on disk" for more than one), the
   + text "<file name>: <cause>" for each file in the order of its LINK, then "The ITEM was deleted." The causes are those of a
   + file left on disk after a Save.
   ```
3. **system-use-cases, *Delete or Archive ITEM* 3a.3 and 3a.3a (order and wording):**
   ```diff
   - 3. *Delete ITEM and files*: the SYSTEM permanently deletes the ITEM, all its data and the listed files from disk.
   + 3. *Delete ITEM and files*: the SYSTEM permanently deletes the ITEM and all its data, then the listed files from disk. When
   +    the ITEM cannot be deleted (3c), no file is deleted.
   - * 3a.3a. A listed file cannot be deleted from disk (or no longer exists): the ITEM is deleted anyway; the SYSTEM shows an error naming the files left on disk. A file that no longer exists is ignored.
   + * 3a.3a. A listed file cannot be deleted from disk: the ITEM is deleted anyway; the SYSTEM shows one notice naming each file
   +   left on disk with its cause and saying that the ITEM was deleted. A file that no longer exists is ignored.
   ```
4. **system-use-cases, *Delete or Archive ITEM*, Additional Information (precision):**
   ```diff
   + A LINK whose Target is a complete path is the USER's own file, even when it points into the managed files folder: it is never
   + listed and never deleted with the ITEM.
   ```
5. **Open question (spec silent): a managed file that another ITEM also references.** A relative managed target can be typed into the LINK dialog of another ITEM, so two ITEMs can reference the same file. As built, "Delete ITEM and files" deletes the listed file anyway, which follows the spec literally, and the other ITEM's LINK then points to a missing file. The options are:
   - keep it as built;
   - leave files that another ITEM references out of the list, and say so in the dialog. This needs a store-wide read of LINKs.

   I recommend keeping it as built for v1. Managed files are created per ITEM, and sharing one needs a deliberate typed path. If you agree, add a line to the Additional Information.

Each accepted change bumps the `version` of its document (minor bump for ui-ux-specs and system-use-cases).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] A second direct construction of the BACKLOG page**
- **Found during:** Task 1 (RED build)
- **Issue:** `BacklogPageViewModelTests.PageWithFailingReads` builds the page directly. It is not in the plan's file list, and it failed to compile after the new ctor parameter.
- **Fix:** it now passes `fixture.FileStore`. This is a one-line change.
- **Files modified:** `tests/Todo2026.Tests/BacklogPageViewModelTests.cs`
- **Committed in:** `e05fac3`

**2. [Plan text] Button order and read point**
- The plan lists the button order and the read point ("before any dialog") differently from what I built. See Decisions Made for the reasons. Neither changes the behaviour the plan's truths require.

---

**Total deviations:** 1 auto-fixed (blocking), plus 2 documented plan-text refinements.
**Impact on plan:** none on scope. Every acceptance criterion holds.

## Issues Encountered

- Inline Python edits with Windows paths hit escape problems twice. I redid them with the Edit tool and a script file, so the committed content was not affected.
- The new files were written with LF endings. Git normalises them to CRLF on commit (the warnings).
- No flaky WPF tests. `verify.ps1` passed on the first attempt: 1671 passed, 2 ignored.

## TDD Gate Compliance

Each task has a `test(05-11)` RED commit followed by a `feat(05-11)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED (`e05fac3`).** Compile-only skeletons:
  - `ManagedFilesOf` and `LinksOf` returned empty lists;
  - the page took `ManagedFileStore` but never showed the second dialog.

  4 target tests failed on their planned assertions:
  - ManagedFilesOf dedupe: expected 1, got 0;
  - ManagedFilesOf order: element count differs;
  - LinksOf: element count differs;
  - the tracer: "The managed-files dialog is not open.".

  The no-managed-file rows passed by design (3a.1 is unchanged).
- **Task 2 RED (`fe62edf`).** 4 target tests failed:
  - the real-window dialog: no `DeleteFilesDialog.Heading`, because the view did not exist;
  - real-window Esc: no focused element in the missing view;
  - held-open file and two leftovers: `Single()` on an empty notice list, because no notice existed.

  The other rows (ItemOnly, Cancel, already gone, 3c, duplicates, the USER's own file, Archive) passed on the Task 1 code by design.
- **GREEN.**
  - `03b866b`: 172/172 in the Task 1 filter.
  - `1c60b4a`: 64/64 in the Task 2 filter. Then `verify.ps1`: VERIFY PASSED.
- **RED-evidence classifier:** not run. MSTest console output (Italian locale) is not a supported format, and a JUnit logger would need a NuGet install, which is excluded. I checked by hand that each target test ran and failed on its planned assertion, as listed above. 05-06 to 05-09 and 05-17 did the same.

## Threat Flags

None. There is no new surface beyond the plan's threat model:
- T-5-30 is mitigated: only `TargetClassifier` ManagedFile targets are listed, and `ManagedFileStore.DeleteFiles` re-checks containment and the final path. There is a test with a complete path into `Files\`.
- T-5-31 is mitigated: files are deleted only for ItemAndFiles and only after a successful record deletion. The 3c, Cancel and ItemOnly tests cover this.
- T-5-SC: no package was added.

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- ROADMAP Phase 5 success criterion 5, second half, is met: deleting an ITEM with managed files offers the three choices and reports any file left on disk.
- `ManagedPath.ManagedFilesOf` and the dialog can be reused for "Delete the exported ITEMs" in *Export ARCHIVE* 3b/6b, which lists files the same way.
- End-of-phase human check: on the BACKLOG of the Debug build, Delete an ITEM that has a saved email or a new document, then check the dialog's layout and that "Delete ITEM only" has the focus.

## Self-Check: PASSED

- Created files exist: `DeleteItemFilesDialogViewModel.cs`, `DeleteItemFilesDialogView.xaml(.cs)` and `BacklogDeleteFilesTests.cs`.
- Commits `e05fac3`, `03b866b`, `fe62edf` and `1c60b4a` are on HEAD (`git rev-list --count a7b7232..HEAD` = 4).
- Acceptance greps:
  - `ManagedFilesOf` in ManagedPath.cs: 1
  - `DeleteFiles` in BacklogPageViewModel.cs: 1
  - `DeletePermanently(` in BacklogPageViewModel.cs: 1, and 0 in the 3 dialog files
  - `DeleteItemFilesDialogViewModel` in DialogOverlay.xaml: 1
  - `The ITEM was deleted.` in BacklogPageViewModel.cs: 1
- `ArchitectureTests.ItemDeletion_HasExactlyOneUserPath` passes.
- `verify.ps1` printed VERIFY PASSED.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-26*
