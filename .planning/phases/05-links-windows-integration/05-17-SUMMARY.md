---
phase: 05-links-windows-integration
plan: 17
subsystem: ui
tags: [wpf, mvvm, links, managed-files, page-history, staged-deletions]

requires:
  - phase: 05-links-windows-integration
    provides: "RemoveLinkCommand and ConfirmOrdinaryRemovalAsync (05-08), ManagedPath.TryResolve/IsManaged (05-02), TargetClassifier ManagedFile kind, ItemDraft.Links (05-03)"
provides:
  - "ManagedPath.Normalize(relativeTarget): the canonical relative key of a managed file (Files\\yyyy\\MM\\name), or null; ManagedPath.KeyComparer (ordinal, ignoring case)"
  - "StagedDeletions (Core/Links): immutable set of Normalize keys with Empty, Keys, Add, Contains; equality by key sequence ignoring case"
  - "ItemDraft.StagedDeletions: part of the draft value (HasChanges, Undo snapshots), empty in From, never written by ApplyTo"
  - "ItemEditService.Save no-op test ignores StagedDeletions (Pitfall 10)"
  - "RemoveLinkDialogViewModel + enum RemoveLinkChoice { Cancel, RemoveOnly, DeleteFile } + RemoveLinkDialogView (automation ids RemoveLinkDialog.Heading/.Message/.Cancel/.DeleteFile/.RemoveOnly)"
  - "The managed branch of RemoveLinkCommand, with the file-still-in-use rule"
affects: [05-09, 05-14]

actuals:
  tokens: 11000
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "A side effect that must follow Undo/Redo/Discard lives inside the draft value, not beside it (staged deletions travel in the snapshot)"
    - "A draft field that is not a record field is masked out of Save's no-op comparison (`normalized with { StagedDeletions = StagedDeletions.Empty }`)"

key-files:
  created:
    - src/Todo2026.Core/Links/StagedDeletions.cs
    - src/Todo2026.App/ViewModels/Dialogs/RemoveLinkDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/RemoveLinkDialogView.xaml
    - src/Todo2026.App/Views/Dialogs/RemoveLinkDialogView.xaml.cs
  modified:
    - src/Todo2026.Core/Links/ManagedPath.cs
    - src/Todo2026.Core/Backlog/ItemDraft.cs
    - src/Todo2026.Core/Backlog/ItemEditService.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs
    - src/Todo2026.App/Views/DialogOverlay.xaml
    - tests/Todo2026.Tests/ManagedPathTests.cs
    - tests/Todo2026.Tests/ItemDraftTests.cs
    - tests/Todo2026.Tests/ItemEditServiceTests.cs
    - tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs

key-decisions:
  - "Button order of the three-choice dialog: Cancel, \"Delete file and remove link\" (neutral), \"Remove link only\" (primary, rightmost, initial focus), the order of the other three-choice dialogs in ui-ux-specs 1.11"
  - "ManagedPath.Normalize trims the text first, like TargetClassifier and the opener, so the key names the file the opener would open"
  - "The file-still-in-use rule is checked before the dialog and again inside the Edit lambda, so a staging can never be applied while another LINK of the draft references the file"
  - "The dialog names the file by its file name only (a.eml), not the Files\\yyyy\\MM path"

patterns-established:
  - "StagedDeletions is the draft-side contract plan 05-09 consumes: capture Draft.StagedDeletions before Save, delete after the commit the keys no LINK of the saved ITEM still references"

requirements-completed: [ITEM-16]

coverage:
  - id: D1
    description: "The x on a managed-file LINK opens \"Remove link?\" naming the caption and the file (Cancel, \"Delete file and remove link\", \"Remove link only\"); \"Delete file and remove link\" removes the LINK and stages the file in one step \"Remove LINK '<caption>'\"; the file stays on disk"
    requirement: ITEM-16
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs#Tracer_DeleteFileAndRemoveLink_RemovesTheLinkAndStagesTheFileInOneStep_AndTheFileStays"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs#TheThreeChoiceDialog_InTheRealWindow_ShowsItsTextsAndButtons_AndDeleteFileCompletes"
        status: pass
    human_judgment: false
  - id: D2
    description: "\"Remove link only\" removes without staging; Cancel/Esc changes nothing; the dialog focuses \"Remove link only\" and Esc cancels in the real window"
    requirement: ITEM-16
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs (RemoveLinkOnly_RemovesTheLink_AndStagesNothing, CancellingTheThreeChoiceDialog_ChangesNothing_AndRecordsNothing)"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs#TheThreeChoiceDialog_FocusesRemoveLinkOnly_AndEscCancels"
        status: pass
    human_judgment: false
  - id: D3
    description: "Staged deletions travel in the draft: Undo of the removal brings the LINK back and unstages the file, Redo stages again; HasChanges is true for a draft that differs only by a staging; Discard leaves the file on disk"
    requirement: ITEM-16
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs (UndoOfADeleteFileRemoval_BringsTheLinkBackAndUnstagesTheFile_AndRedoStagesItAgain, ADraftThatDiffersOnlyByAStagedDeletion_HasChanges_AndSaveWritesNoRecord, DiscardAfterDeleteFile_LeavesTheFileOnDisk_AndWritesNothing)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemDraftTests.cs#StagedDeletions_SeparateTwoDrafts_StartEmptyInFrom_AndAreNotWrittenByApplyTo"
        status: pass
    human_judgment: false
  - id: D4
    description: "Save's no-op test ignores StagedDeletions (no record written, LastModifiedDate and session history kept); ItemEditService deletes no file"
    requirement: ITEM-16
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemEditServiceTests.cs#SavingADraftThatDiffersOnlyByStagedDeletions_WritesNothing_AndKeepsTheHistory"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ArchitectureTests.cs#ItemDeletion_HasExactlyOneUserPath"
        status: pass
    human_judgment: false
  - id: D5
    description: "Keys and edges: ManagedPath.Normalize (one key per spelling, null for non-managed text), StagedDeletions (idempotent, only managed files, equality ignoring case), the file-still-in-use rule for any spelling, staging twice keeps one key"
    requirement: ITEM-16
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ManagedPathTests.cs (Normalize_*)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemDraftTests.cs (StagedDeletions_*)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs (AManagedFileThatAnotherLinkStillUses_GetsTheTwoChoiceConfirmation_AndNothingIsStaged, AnotherManagedFile_DoesNotCountAsInUse, StagingTheSameFileTwice_KeepsOneKey)"
        status: pass
    human_judgment: false
  - id: D6
    description: "The look of the three-choice dialog in the running app (wording, button widths with the long \"Delete file and remove link\" label inside the 480 DIP panel)"
    verification: []
    human_judgment: true
    rationale: "Visual fit of three buttons, one with a long label, in the 480 DIP panel is a visual judgment no test asserts; belongs to the Links smoke scenario (05-14) and the end-of-phase UAT"

duration: 10min
completed: 2026-11-26
status: complete
plan_head_before: c9d6c90bbc990ef10c56962dbda01235810a43c1
plan_head_after: 4760cbf8d41f9758e013a0a3f7a15ecab7d997d0
---

# Phase 5 Plan 17: Remove a managed LINK and stage its file Summary

**The "x" on a LINK to a managed file (a saved email, a new note) now asks "Remove link?" with three choices. "Delete file and remove link" removes the LINK and stages its file in the draft as one page step, so Undo, Redo, Discard and Save treat the staging like any other change. A file that another LINK still uses is never staged, and Save writes no record when only the staging differs.**

## Performance

- **Duration:** about 10 min
- **Started:** 2026-11-26T11:14:05Z
- **Completed:** 2026-11-26T11:23:41Z
- **Tasks:** 2 (both TDD: RED, then GREEN)
- **Files modified:** 13 (4 created, 9 modified)

## Accomplishments

- `ManagedPath.Normalize` turns a managed target into its key, for example `Files\2026\11\a.eml`:
  - backslashes, with dot segments resolved, and the casing kept as written;
  - the text is trimmed first, as `TargetClassifier` does;
  - it returns `null` for anything that is not inside `Files\`.
  - `ManagedPath.KeyComparer` compares keys ordinally, ignoring case.
- `StagedDeletions` (Core/Links) is an immutable set of those keys:
  - `Add` ignores text that is not managed (T-5-22) and a file already staged under any spelling, and returns the same instance in both cases;
  - equality is by key sequence, ignoring case.
  - A header comment explains why the set lives in the draft snapshot.
- `ItemDraft.StagedDeletions` is part of the draft value. It is empty in `From`, and `ApplyTo` never writes it.
  - Because it is in the value, `HasChanges` counts it, and the page-history snapshots carry it.
- `RemoveLinkDialogViewModel` and `RemoveLinkDialogView`:
  - Heading "Remove link?" and message "'<caption>' points to a file the app manages: <file name>.";
  - buttons Cancel, "Delete file and remove link" (neutral) and "Remove link only" (primary, initial focus);
  - Esc is bound in the dialog itself and means Cancel;
  - the dialog is registered in `DialogOverlay.xaml`.
- `RemoveLinkCommand`, for a `ManagedFile` target:
  - It shows the three-choice dialog.
  - `DeleteFile` runs one `Edit("Remove LINK '<c>'", draft => draft with { Links = RemoveAt, StagedDeletions = Add })`.
  - `RemoveOnly` removes the LINK and stages nothing.
  - Cancel records nothing.
  - If another LINK of the draft has the same key, the file is in use. The two-choice confirmation from 05-08 is shown instead, and nothing is staged. The check runs again inside the edit.
- `ItemEditService.Save` compares the record with `normalized with { StagedDeletions = StagedDeletions.Empty }` (Pitfall 10). A draft that differs only by staged files writes nothing, and `LastModifiedDate` and the session history are kept. The service still deletes no file (D-26).

## Task Commits

1. **Task 1 (tracer): three-choice dialog, staging in one step, Undo unstages.** RED `fe390e5` (test), GREEN `08845f1` (feat).
   - Tracer gate: interactive run, `human_verify_mode` end-of-phase, and the `<verify>` is automated only. I re-ran it and it passed (130/130), so I went on to Task 2.
2. **Task 2: the edge cases, the Save no-op, Discard, dialog focus and Esc.** RED `0c44cfd` (test), GREEN `4760cbf` (feat).

**Plan metadata:** this SUMMARY commit (docs)

## Files Created/Modified

- `src/Todo2026.Core/Links/StagedDeletions.cs` (new): the staged managed files of a draft.
- `src/Todo2026.Core/Links/ManagedPath.cs`: adds `Normalize` and `KeyComparer`.
- `src/Todo2026.Core/Backlog/ItemDraft.cs`: adds `StagedDeletions`.
- `src/Todo2026.Core/Backlog/ItemEditService.cs`: the no-op comparison ignores the staging.
- `src/Todo2026.App/ViewModels/Dialogs/RemoveLinkDialogViewModel.cs` (new): `RemoveLinkChoice` and the dialog view model.
- `src/Todo2026.App/Views/Dialogs/RemoveLinkDialogView.xaml(.cs)` (new): the dialog view, its initial focus and its Esc binding.
- `src/Todo2026.App/Views/DialogOverlay.xaml`: the DataTemplate for the new dialog.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs`: adds the managed branch, `IsUsedByAnotherLink` and `ManagedFileName`.
- `tests/Todo2026.Tests/ManagedPathTests.cs`: Normalize rows.
- `tests/Todo2026.Tests/ItemDraftTests.cs`: StagedDeletions rows and draft-value rows.
- `tests/Todo2026.Tests/ItemEditServiceTests.cs`: the Save no-op with staged deletions.
- `tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs`:
  - 05-08's managed-file test is replaced by the three-choice tests;
  - adds the in-use, idempotency, HasChanges, Save, Discard and Undo/Redo tests;
  - adds two real-window tests.

## Decisions Made

- **Button order.** The plan lists "Cancel, Remove link only (primary), Delete file (neutral)". I used Cancel, "Delete file and remove link" (neutral), "Remove link only" (primary, rightmost, initial focus). This is the order of every other three-choice dialog in ui-ux-specs 1.11 (Archive/Delete, unsaved changes): primary rightmost, neutral in the middle. The roles and the initial focus are as planned.
- **Normalize trims.** `TargetClassifier.Classify` and the opener trim the target. Normalize trims too, so the staged key names the file that would be opened.
- **Defensive re-check.** The in-use rule runs before the dialog, and again inside the `Edit` lambda against the draft the edit is applied to. The command is off behind dialogs, so the draft cannot change in between, but a staging still can never apply while another LINK uses the file.
- **The file name in the message.** The message shows only the file name (`a.eml`), taken from the normalised key, not the `Files\yyyy\MM` folder. The USER recognises the name, and the folder layout is an internal detail (D-12).
- **The DeleteFile staging and a LINK added back.** If a LINK to a staged file is added back before Save, the staging stays. Plan 05-09 already does not delete a staged file that a saved LINK still references (its adjacency edge), so no unstaging on Add was needed here.

## Decisions needing spec write-back

These need your confirmation and a version bump. I did not edit `.specs/`.

1. **system-use-cases, *Remove LINK from ITEM* 2a.** A new precision (the duplicate-reference edge; STORE-05 "never silently lose data"):
   ```diff
   + * 2a.0. When another LINK of the same ITEM references the same managed LINK file (the same file, however its relative
   +   path is spelled), the file is still in use: the two-choice confirmation of step 2 is shown and nothing is marked for deletion.
   ```
2. **ui-ux-specs 1.11 Dialogs.** Add the managed-file dialog to the dialog list (sentence in the same style as the Archive/Delete one):
   ```diff
   + The remove-link dialog of a LINK to a managed file has the heading "Remove link?", the text "'<caption>' points to a file the
   + app manages: <file name>." and the buttons Cancel, "Delete file and remove link" (neutral) and "Remove link only" (primary,
   + rightmost, initial focus); `Esc` cancels.
   ```
   Note: the plan's own write-back text lists the buttons in the order "Cancel, Remove link only, Delete file". The diff above uses the order I built (primary rightmost, see Decisions Made). Please confirm which one you want.
3. **ui-ux-specs 2.1 page-history step names.** The single step `Remove LINK '<caption>'` (D-08, added by 05-08) also covers staging the file of a managed LINK (D-24):
   ```diff
   - | Remove LINK | Remove LINK '<caption>' |
   + | Remove LINK | Remove LINK '<caption>' (one step for the removal and, for a managed file, the staging of its deletion) |
   ```
4. **system-use-cases, *Save ITEM* (precision, for information).** A draft whose only change is a staged file deletion writes no ITEM record and keeps LastModifiedDate. The staged file is still deleted at Save (plan 05-09). Proposed wording in *Save ITEM* 3: "Staged file deletions do not count as a change to the ITEM's own data."

Each accepted change bumps the `version` of its document (system-use-cases and ui-ux-specs, minor bump each).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The 05-08 test for a managed LINK expected the two-choice confirmation**
- **Found during:** Task 1 (RED)
- **Issue:** `RemovingAManagedFileLink_UsesTheSameConfirmation_AndLeavesTheFileOnDisk` covered the interim behaviour of 05-08, which this plan replaces on purpose.
- **Fix:** removed it. Its guarantees ("Remove LINK '<c>'" step, file left on disk) are now covered by the tracer and by `RemoveLinkOnly_RemovesTheLink_AndStagesNothing`.
- **Files modified:** `tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs`
- **Committed in:** `fe390e5`

**2. [Rule 2 - Missing Critical] The in-use check is repeated inside the edit (T-5-23)**
- **Found during:** Task 2
- **Issue:** the plan checks the in-use rule before the dialog only.
- **Fix:** the `Edit` lambda checks it again against the draft the step is applied to.
- **Files modified:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs`
- **Committed in:** `4760cbf`

**3. Button order** (see Decisions Made): it follows the existing three-choice convention instead of the order in which the plan lists the buttons. Roles, styles and initial focus are as planned.

---

**Total deviations:** 2 auto-fixed (1 bug in a superseded test, 1 missing critical) plus 1 documented layout choice.
**Impact on plan:** none on scope. Every acceptance criterion holds.

## Issues Encountered

- The RED skeletons first failed the build on analyzer rule CA1822 ("can be static"), and the tests on CA1861 (constant array arguments). I adjusted the skeleton bodies and moved the arrays to static fields. No production impact.
- No flaky WPF tests in this run. The full `verify.ps1` passed on the first attempt.

## TDD Gate Compliance

Each task has a `test(05-17)` RED commit followed by a `feat(05-17)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED (`fe390e5`).** Compile-only skeletons:
  - `Normalize` returned null;
  - `StagedDeletions.Add` returned `this`, with reference equality;
  - the dialog view model had empty texts and commands completing Cancel;
  - the page still used the two-choice confirmation.

  14 target tests failed on their planned assertions:
  - 6 Normalize rows ("values expected equal" / "expected not null");
  - 3 StagedDeletions/ItemDraft rows (count and equality);
  - 4 page tests ("The three-choice dialog is not open.");
  - the real-window test ("No TextBlock with automation id 'RemoveLinkDialog.Heading'").

  The guard rows for non-managed text passed by design.
- **Task 2 RED (`0c44cfd`).** 7 target tests failed on their planned assertions:
  - the service no-op: the store snapshot differed;
  - 4 in-use rows: "The confirmation is not open.";
  - the page no-op: the snapshot differed;
  - the real-window focus: focus was not on "Remove link only".

  Staging twice, Discard and AnotherManagedFile already passed on the Task 1 code, by design.
- **GREEN.**
  - `08845f1`: 130/130 in the Task 1 filter.
  - `4760cbf`: 182/182 in the Task 2 filter (ManagedPath, ItemDraft, ItemEditService, ItemPageRemoveLink, ItemPageHistory, ItemPageClose, ArchitectureTests, DialogOverlay), then `verify.ps1`: 1627 passed, 2 ignored, VERIFY PASSED.
- **RED-evidence classifier:** not run. MSTest console output (Italian locale) is not a supported format, and a JUnit logger would need a NuGet install, which is excluded. I checked by hand that each target test ran and failed on its planned assertion, as listed above. 05-06, 05-07 and 05-08 did the same.

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- Plan 05-09 can consume `Draft.StagedDeletions`:
  - capture it before `_editService.Save`;
  - after the commit, delete the keys that no saved LINK references (compare with `ManagedPath.Normalize` + `KeyComparer`);
  - re-check the final path with `ManagedPath.TryResolve(dataPath, key, ...)`.
- `TrySave` already resets the draft to `ItemDraft.From(saved)`, which empties the staging after a successful Save.

## Self-Check: PASSED

- Created files exist: `StagedDeletions.cs`, `RemoveLinkDialogViewModel.cs`, `RemoveLinkDialogView.xaml`, `RemoveLinkDialogView.xaml.cs`.
- Commits `fe390e5`, `08845f1`, `0c44cfd` and `4760cbf` are on HEAD.
- Acceptance greps:
  - `StagedDeletions StagedDeletions` in ItemDraft.cs: 1
  - `RemoveLinkDialogViewModel` in DialogOverlay.xaml: 1
  - `StagedDeletions.Add` in Links.cs: 1
  - `StagedDeletions.Empty` in ItemEditService.cs: 1
  - `RemoveOnlyButton` in the view code-behind: 1
  - `.Delete(` in ItemEditService.cs: 0
- `verify.ps1` printed VERIFY PASSED.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-26*
