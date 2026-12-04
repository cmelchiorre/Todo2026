---
phase: 05-links-windows-integration
plan: 12
subsystem: ui
tags: [wpf, mvvm, links, managed-files, docx, system-io-packaging, create-file, tdd]

requires:
  - phase: 05-links-windows-integration (05-09)
    provides: "ManagedFileStore (Resolve, DeleteFiles with FileLeftOnDisk causes); ItemPageViewModel ctor parameter ManagedFileStore; TrySave delete-after-commit"
  - phase: 05-links-windows-integration (05-16)
    provides: "TargetOpener open policy with the code-file confirmation (left unchanged), its fail-closed HasHandler and Launch helpers"
  - phase: 05-links-windows-integration (05-02)
    provides: "ManagedPath.Folder / FileName / Slug, ManagedFileKind.Note"
provides:
  - "DocxWriter.WriteEmpty(Stream): five-part empty .docx through System.IO.Packaging (WindowsBase), compatibilityMode 15"
  - "ManagedFileStore.CreateUnique(ManagedFileKind, string, DateTime, Action<Stream>) -> relative target; .tmp + CreateNew + File.Move(overwrite: false), -2..-99 on a taken name, IOException with a plain cause"
  - "ManagedFileStore cause constants NoPermissionToCreate, NoFreeName"
  - "ItemEditService.LocalNow() (injected TimeProvider)"
  - "TargetOpener.HasApplicationFor(string extension), TargetOpener.StartCreatedAsync(string fullPath) -> null or the plain cause"
  - "ItemPageViewModel.NewDocumentCommand and CreatedFiles (partial ItemPageViewModel.NewDocument.cs); TrySave empties CreatedFiles"
  - "LinkDialogViewModel.ForNewDocument(defaultCaption), LinkDialogViewModel.ShowsTarget; LinkDialogView collapses the target"
  - "LinksView button 'New document' (AutomationId ItemPage.NewDocument) next to 'Add link'"
affects: [05-18, 05-13, 05-14, phase-5-verification, phase-6-docx-export]

actuals:
  tokens: 15500
  tasks: 2
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Unique atomic managed-file creation: write <name>.tmp with FileMode.CreateNew, close, File.Move(tmp, final, overwrite: false); ERROR_FILE_EXISTS / ERROR_ALREADY_EXISTS means 'try the next suffix', anything else removes our .tmp and becomes an IOException with a plain cause"
    - "A non-undoable draft change (Create FILE) rebases the open text visit, clears the page history and sets the draft, recording no step"
    - "Page state that is not part of the draft snapshot (CreatedFiles) is cleared by a successful Save, never by Undo"

key-files:
  created:
    - src/Todo2026.App/Services/Links/DocxWriter.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.NewDocument.cs
    - tests/Todo2026.Tests/DocxWriterTests.cs
    - tests/Todo2026.Tests/ItemPageNewDocumentTests.cs
  modified:
    - src/Todo2026.App/Services/Links/ManagedFileStore.cs
    - src/Todo2026.App/Services/Links/TargetOpener.cs
    - src/Todo2026.Core/Backlog/ItemEditService.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml
    - src/Todo2026.App/Views/LinksView.xaml
    - tests/Todo2026.Tests/ManagedFileStoreTests.cs
    - tests/Todo2026.Tests/LinkDialogViewModelTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs

key-decisions:
  - "The New document dialog is the link dialog in a caption-only mode (ForNewDocument: heading 'New document', button 'Create', ShowsTarget false, caption pre-filled 'Note' and selected)"
  - "5a cause texts: a blocked or uncreatable folder is StoreFailure.CannotCreate ('The folder could not be created.'); no permission is 'Todo2026 has no permission to create a file in the managed files folder.'; 99 taken names is 'Every name for this file is already taken in the managed files folder.'; a writer failure keeps 'The system reported: ...'"
  - "6a: if the new file cannot be removed after a failed launch, the one notice adds ' The new file was left on disk: <name>: <cause>' (never orphaned silently)"
  - "The file creation also runs on a worker (Task.Run), like the launch, so a slow Data Path never freezes the page; the draft changes only after the awaited launch, on the UI thread"
  - "A .tmp of the same name that is not ours (FileMode.CreateNew fails with 'exists') is never deleted; the next suffix is used"
  - "'New document' sits on the same line as 'Add link', to its right (Margin.IconGap), both Style.Button.Secondary"

patterns-established:
  - "Create-then-launch with cleanup: association pre-check -> create (worker) -> launch (worker) -> on failure DeleteFiles([relative]) and one notice -> on success append the LINK and clear the page history"

requirements-completed: []  # ITEM-14 is also declared by 05-14 (no SUMMARY yet); the shared-ID gate keeps it Pending until 05-14 completes.

coverage:
  - id: D1
    description: "Tracer: 'New document' opens the dialog New document / Caption 'Note' / Create; Create writes Files\\2026\\11\\note-<yyyyMMdd-HHmmss>-meeting-notes.docx under the Data Path, checks the .docx association, hands the full path to the shell once and appends LINK('Meeting notes', relative path); HasChanges true, page Undo and Redo empty"
    requirement: ITEM-14
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageNewDocumentTests.cs#Tracer_NewDocument_CreatesTheNote_OpensIt_AndLinksIt"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageNewDocumentTests.cs#NewDocument_EmptiesThePageHistory_AndRecordsNoStep"
        status: pass
    human_judgment: false
  - id: D2
    description: "D-13/D-24: the created file joins CreatedFiles; a successful Save stores the LINK and empties the set; the command is off on a read-only page and behind a dialog"
    requirement: ITEM-14
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageNewDocumentTests.cs#ASuccessfulSave_StoresTheLink_AndEmptiesTheCreatedFiles"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageNewDocumentTests.cs#NewDocument_IsOffOnAReadOnlyPage_AndBehindAnOpenDialog"
        status: pass
    human_judgment: false
  - id: D3
    description: "D-12/D-19: the .docx has [Content_Types].xml, _rels/.rels, word/document.xml (empty body: one w:p and an A4 w:sectPr), word/settings.xml (compatibilityMode 15), word/_rels/document.xml.rels; Package.Open reads it back, also from a closed file on disk"
    requirement: ITEM-14
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DocxWriterTests.cs (6 tests)"
        status: pass
    human_judgment: false
  - id: D4
    description: "D-12/T-5-32/T-5-33: CreateUnique names the file of the moment, gives -2/-3 in the same second, never overwrites, leaves a foreign .tmp alone, and a throwing writer or blocked Files folder leaves nothing behind and throws a plain cause"
    requirement: ITEM-14
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ManagedFileStoreTests.cs (CreateUnique_* 5 tests)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageNewDocumentTests.cs#TwoNewDocumentsInTheSameSecond_CreateTwoFiles_AndTwoLinks"
        status: pass
    human_judgment: false
  - id: D5
    description: "Every failure (3a blank caption, 3b Cancel, 4a no .docx application, 5a file cannot be written, 6a launch failure, 6a file held open) leaves the draft, page history and created set unchanged and shows exactly one notice 'The document could not be created' ... 'Your data is unchanged.'; the file is closed before the launch and the LINK is added after it"
    requirement: ITEM-14
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageNewDocumentTests.cs (Cancel_CreatesNothing, ABlankCaption_KeepsTheDialogOpen, NoApplicationForDocx_*, AFileThatCannotBeWritten_*, ALaunchFailure_*, TheFileIsClosedBeforeTheLaunch_*)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/LinkDialogViewModelTests.cs (TheNewDocumentDialog_* 4 tests)"
        status: pass
    human_judgment: false
  - id: D6
    description: "The view: 'New document' button next to 'Add link' (Tab stop), the New document dialog shows only the Caption with heading and 'Create'"
    requirement: ITEM-14
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageNewDocumentTests.cs#TheButton_IsNextToAddLink_AndTheDialogShowsOnlyTheCaption"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnAnItemPageWithTwoLinks_VisitsOnlyInteractiveControls"
        status: pass
    human_judgment: false
  - id: D7
    description: "In the Debug build, 'New document' opens the new note in the associated word processor (Word or LibreOffice) with no 'Compatibility Mode' in Word's title bar, and the LINK appears"
    requirement: ITEM-14
    verification: []
    human_judgment: true
    rationale: "Plan human-check (end-of-phase UAT): tests never launch Word; only a real Word shows whether the title bar says Compatibility Mode and whether the caption text is selected on open"

duration: 13min
completed: 2026-11-26
status: complete
plan_head_before: a7b7232bb084c0136a28635de58495fce65124e8
plan_head_after: 674600a7e0c9032fa3a9e9ea2565eff5ba34a657
---

# Phase 5 Plan 12: New document (Create FILE and add LINK) Summary

**"New document" on the Links control now asks for a caption (pre-filled "Note"), checks that an application handles `.docx`, writes an empty Word document with `System.IO.Packaging` (no NuGet package, compatibility mode 15) into `<DataPath>\Files\<YYYY>\<MM>\note-<yyyyMMdd-HHmmss>-<slug>.docx` under a unique, atomically reserved name, opens it through the shell and appends the LINK with the relative path. This empties the page history and records the file in the page's created-files set, which a successful Save empties. Every failure leaves nothing behind and shows one notice.**

## Performance

- **Duration:** about 13 min
- **Started:** 2026-11-26T11:44:19Z
- **Completed:** 2026-11-26T11:57Z
- **Tasks:** 2 (tracer + edges, both TDD: RED, then GREEN)
- **Files modified:** 14 (4 created, 10 modified)

## Accomplishments

- `DocxWriter.WriteEmpty(Stream)` (App) writes the five parts of research Pattern 7: an empty body with one paragraph and an A4 section, plus `word/settings.xml` with `compatibilityMode` 15. The header comments say why the settings part exists (Pitfall 8) and why no NuGet package is used (D-12).
- `ManagedFileStore.CreateUnique`:
  - creates `Files\<YYYY>\<MM>`;
  - writes `<name>.tmp` with `FileMode.CreateNew`, closes it, then calls `File.Move(tmp, final, overwrite: false)`;
  - retries a taken name with `-2` up to `-99`;
  - leaves alone a `.tmp` that is not ours;
  - on any other failure removes its own `.tmp` and throws an `IOException` with a plain cause.
- `ItemEditService.LocalNow()` reads the injected `TimeProvider`. `TargetOpener.HasApplicationFor` is the same fail-closed association query, and `TargetOpener.StartCreatedAsync` launches on a worker and returns the cause. The open policy of 05-04/05-16 is unchanged.
- `ItemPageViewModel.NewDocument.cs` runs the steps in this order:
  1. the caption dialog;
  2. the association pre-check (4a);
  3. create on a worker (5a);
  4. launch on a worker (6a, which removes the file again; a file that cannot be removed is named in the notice);
  5. on success, add the path to `CreatedFiles`, append the LINK, rebase the open text visit and clear the page history, with no step recorded.

  `TrySave` empties `CreatedFiles` after a successful Save. `OnDialogsChanged` updates the command's enabled state.
- `LinkDialogViewModel.ForNewDocument` and `ShowsTarget`. `LinkDialogView` collapses the target box. The caption is already focused and selected on open, because `FocusTargetFirst` is false.
- `LinksView` has the button "New document" (`ItemPage.NewDocument`) to the right of "Add link".

## Task Commits

1. **Task 1 (tracer): New document end to end.** RED `251f247` (test), GREEN `90a5928` (feat).
   - Tracer feedback gate: interactive run, `human_verify_mode` end-of-phase, `<verify>` automated only. The verify filter passed 114/114 on the committed code, so I went on to Task 2.
2. **Task 2: .docx structure, unique names and every failure.** RED `69073a9` (test), GREEN `674600a` (feat).

**Plan metadata:** this SUMMARY commit (docs).

## Files Created/Modified

- `src/Todo2026.App/Services/Links/DocxWriter.cs` (new): the minimal empty `.docx`.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.NewDocument.cs` (new): `NewDocumentCommand`, `CreatedFiles` and the failure notices.
- `src/Todo2026.App/Services/Links/ManagedFileStore.cs`: `CreateUnique`, its helpers and two cause constants.
- `src/Todo2026.App/Services/Links/TargetOpener.cs`: `HasApplicationFor`, `StartCreatedAsync`.
- `src/Todo2026.Core/Backlog/ItemEditService.cs`: `LocalNow()`.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.cs`: `_createdFiles.Clear()` in `TrySave`; the NewDocument command is notified when a dialog opens or closes.
- `src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs`: `ForNewDocument`, `ShowsTarget`, and a heading/label/target-visibility private constructor.
- `src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml`: the target box is collapsed when `ShowsTarget` is false.
- `src/Todo2026.App/Views/LinksView.xaml`: "Add link" and "New document" share one horizontal row.
- Tests:
  - `DocxWriterTests` (new, 6);
  - `ItemPageNewDocumentTests` (new, 13);
  - `ManagedFileStoreTests` (+5 CreateUnique);
  - `LinkDialogViewModelTests` (+4);
  - `TabStopTests` (the new Tab stop).

## Decisions Made

- **Dialog reuse.** The New document dialog is the link dialog in a caption-only mode. This follows the plan, and it is Claude's discretion as the plan notes.
- **Plain causes for 5a.** The plan says "the plain cause" but gives no texts. I chose:
  - a file or uncreatable folder in the way: `StoreFailure.CannotCreate`, "The folder could not be created.";
  - an access denial: "Todo2026 has no permission to create a file in the managed files folder.";
  - all 99 names taken: "Every name for this file is already taken in the managed files folder.";
  - a writer exception: `StoreFailure.Describe`, "The system reported: ...".
- **6a leftover.** A file the launch failed on that cannot be deleted (held open) is reported in the same single notice: "<cause> The new file was left on disk: <name>: <cause> Your data is unchanged.". Without this it would become an orphan nobody knows about (T-5-33). It reuses the 05-09 leftover causes.
- **Creation on a worker.** The plan only requires the launch on a worker. I also run the file write in `Task.Run`, because a slow or network Data Path must not freeze the page (same reasoning as T-5-15). The draft still changes only on the UI thread after the awaited launch.
- **Foreign `.tmp`.** A `.tmp` of the same name that `CreateNew` cannot create belongs to someone else. It is never deleted, and the next suffix is used.
- **No re-entrancy guard beyond the toolkit.** `AsyncRelayCommand` disables the command while a run is in flight, and `CanModifyLinks` disables it behind any dialog, so a double click creates one note.

## Decisions needing spec write-back

These need your confirmation and a version bump. I did not edit `.specs/`.

1. **system-use-cases, *Create FILE and add LINK* step 5** (research F3, D-12):
   ```diff
   + The empty document carries the settings that make Word open it in its current mode, not in Compatibility Mode.
   ```
2. **ui-ux-specs 1.11 Dialogs** (Claude's discretion: reuse of the link dialog):
   ```diff
   + The New document dialog is the link dialog with only the Caption field (pre-filled "Note", selected), the heading
   + "New document" and the buttons Cancel and "Create".
   ```
3. **ui-ux-specs 1.11 Failure notices** (examples; the Discard leftover notice is listed by plan 05-18):
   ```diff
   + Creating a document fails: the title "The document could not be created", the cause, then "Your data is unchanged.".
   + Causes: "No application is associated with .docx files." (4a); "The folder could not be created.", "Todo2026 has no
   + permission to create a file in the managed files folder.", "Every name for this file is already taken in the managed
   + files folder." (5a); the system's message for a failed launch (6a). When the new file cannot be removed after a failed
   + launch, the notice adds "The new file was left on disk: <file name>: <cause>".
   ```
4. **system-use-cases, *Create FILE and add LINK* 6a** (precision):
   ```diff
   - <current 6a text: the launch fails, the new file is deleted, nothing is added>
   + 6a. The launch fails: the SYSTEM deletes the new file, adds no LINK and shows the cause. If the file cannot be deleted
   +     (another program holds it), the notice names it as left on disk.
   ```
5. **ui-ux-specs 1.11 Links control** (layout):
   ```diff
   + Under the list, the buttons "Add link" and "New document" sit on one line, in that order (secondary style).
   ```

Each accepted change bumps the `version` of its document (system-use-cases and ui-ux-specs, minor bump each). Please also confirm the three 5a cause texts.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] TabStopTests listed the exact Tab stops of the Links control**
- **Found during:** Task 1 (GREEN)
- **Issue:** `TabCycle_OnAnItemPageWithTwoLinks_VisitsOnlyInteractiveControls` compares the Links control's Tab stops with a fixed list. The new button (a required Tab stop under ui-ux-specs 1.10) would have failed it.
- **Fix:** added `"ItemPage.NewDocument"` to `LinksStopsWithTwoRows` and its comment. `TabStopTests.cs` is not in the plan's file list.
- **Files modified:** `tests/Todo2026.Tests/TabStopTests.cs`
- **Verification:** TabStop, ItemPageLinks, ItemDialogsView and Phase5ActionRows: 44/44 passed; `verify.ps1` passed.
- **Committed in:** `90a5928`

**2. [Rule 2 - Missing Critical] A launch-failure file that cannot be removed was orphaned silently**
- **Found during:** Task 2
- **Issue:** after 6a, `DeleteFiles` can leave the file on disk (for example, something holds it open). The file is then neither linked nor in `CreatedFiles`, so Discard (05-18) would never remove it, and the USER would not know.
- **Fix:** the leftovers go into the one notice.
- **Files modified:** `src/Todo2026.App/ViewModels/ItemPageViewModel.NewDocument.cs`
- **Verification:** `ALaunchFailure_WhoseFileCannotBeRemoved_NamesTheFileLeftOnDisk_InTheOneNotice` (RED then GREEN).
- **Committed in:** `674600a`

---

**Total deviations:** 2 auto-fixed (1 blocking test list, 1 missing critical).
**Impact on plan:** none on scope. Every acceptance criterion holds.

## Issues Encountered

- **Corrupted test strings.** A Python heredoc processed the backslash escapes twice when I appended the CreateUnique rows. `Files\2026\11\note-...` became control characters and a newline. I repaired it with a script that replaces those strings with a `Month` constant, then checked there are no control characters left. The corruption never reached a commit.
- **CA1861.** The analyzer rejected three constant array arguments in the new tests; they are now `static readonly` fields.
- **No flaky WPF tests.** `verify.ps1` passed on the first run: 1680 passed, 2 ignored, VERIFY PASSED. A parallel executor (05-11) shared the machine.

## TDD Gate Compliance

Each task has a `test(05-12)` RED commit followed by a `feat(05-12)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED (`251f247`).** A compile-only skeleton: `NewDocumentCommand` did nothing, plus `CreatedFiles`, `ForNewDocument` and `ShowsTarget`. 3 target tests failed on the planned behaviour: "The New document dialog is not open." The CanExecute row passed by design; it guards the existing `CanModifyLinks`.
- **Task 1 GREEN (`90a5928`).** 114/114 on the plan filter, plus 44/44 on the affected WPF tests.
- **Task 2 RED (`69073a9`).** The plan's Task 1 action already called for the collision retry, `.tmp` cleanup and the 4a/5a/6a handling. So 88 of the 89 Task 2 rows passed on the Task 1 code; they are characterisation tests.
  - I checked them with two mutants (no `DeleteFiles` on 6a; "exists" never recognised). Each was caught: 4 targeted failures (6a, same-second pair, -2/-3, foreign .tmp). I then restored the committed code.
  - The genuine RED row was `ALaunchFailure_WhoseFileCannotBeRemoved_NamesTheFileLeftOnDisk_InTheOneNotice`. It failed on its `notice.Detail` assertion because the leftover was not reported.
- **Task 2 GREEN (`674600a`).** 89/89 on the plan filter; then `verify.ps1` passed (VERIFY PASSED).
- **RED-evidence classifier:** not run. MSTest console output (Italian locale) is not a supported format, and a JUnit logger would need a NuGet install, which is excluded. I checked by hand that each target test ran and failed on its planned assertion, as 05-09 and 05-16 did.

## Known Stubs

None. The created-files set is filled and emptied here. Plan 05-18 consumes it on Discard; that is planned work, not a stub.

## Threat Flags

None beyond the plan's threat model:
- T-5-32 is mitigated by the slug with the fixed `note-` prefix, `CreateNew` and `Move(overwrite: false)`.
- T-5-33 is mitigated by the `.tmp`-then-move, cleanup on failure, deletion after a failed launch, and a reported leftover.
- T-5-34 is mitigated by the fail-closed association pre-check before anything is created.
- T-5-SC: no package was added.

## User Setup Required

None.

## Next Phase Readiness

- ROADMAP Phase 5 success criterion 3 is met in code: a new `.docx` note is stored as a managed file, opened and linked, and creating it empties the page history. The Word check is a UAT item (D7).
- **Plan 05-18:** the Discard cleanup reads `CreatedFiles`.
- **Plan 05-13:** created `.eml` copies join the same `_createdFiles` list.
- **Open concern for 05-18 / verification.** If the ITEM PAGE is closed while a launch is still in flight (the launch runs on a worker and no dialog is open then), the note is created and opened but never linked, and it never joins `CreatedFiles`. Afterwards nothing references it. This is an edge case, and closing within the launch window is unlikely. Possible fixes: register the file in `CreatedFiles` before the launch, or disable Close while `NewDocumentCommand.IsRunning`. That choice belongs with the Discard design of 05-18.

## Self-Check: PASSED

- Created files exist: `DocxWriter.cs`, `ItemPageViewModel.NewDocument.cs`, `DocxWriterTests.cs`, `ItemPageNewDocumentTests.cs`.
- Commits `251f247`, `90a5928`, `69073a9` and `674600a` are on HEAD (`git rev-list --count a7b7232..HEAD` = 4).
- Task 1 acceptance:
  - both files exist;
  - `compatibilityMode` in DocxWriter.cs: 1;
  - `ItemPage.NewDocument` in LinksView.xaml: 1;
  - `PushStep` in NewDocument.cs: 0;
  - `_createdFiles.Clear` in ItemPageViewModel.cs: 1;
  - filtered run 114/114.
- Task 2 acceptance:
  - `compatibilityMode` in DocxWriterTests.cs: 3;
  - `-2.docx` in ManagedFileStoreTests.cs: 2;
  - `ThrowOnStart` in ItemPageNewDocumentTests.cs: 2;
  - filtered run 89/89;
  - `verify.ps1` VERIFY PASSED.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-26*
