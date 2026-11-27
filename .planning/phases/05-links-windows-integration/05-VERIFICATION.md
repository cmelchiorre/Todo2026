---
phase: 05-links-windows-integration
verified: 2026-11-27T13:41:36Z
status: human_needed
score: "5/5 ROADMAP success criteria verified; 13/13 requirement IDs satisfied in code; plan must-haves 41/41 artifacts, 40/40 key links; 1 plan backstop truth abstained (insufficient_spec: the 05-14 smoke run on the current HEAD)"
covered_files: [".planning/phases/05-links-windows-integration/05-01-PLAN.md",".planning/phases/05-links-windows-integration/05-01-SUMMARY.md",".planning/phases/05-links-windows-integration/05-02-PLAN.md",".planning/phases/05-links-windows-integration/05-02-SUMMARY.md",".planning/phases/05-links-windows-integration/05-03-PLAN.md",".planning/phases/05-links-windows-integration/05-03-SUMMARY.md",".planning/phases/05-links-windows-integration/05-04-PLAN.md",".planning/phases/05-links-windows-integration/05-04-SUMMARY.md",".planning/phases/05-links-windows-integration/05-05-PLAN.md",".planning/phases/05-links-windows-integration/05-05-SUMMARY.md",".planning/phases/05-links-windows-integration/05-06-PLAN.md",".planning/phases/05-links-windows-integration/05-06-SUMMARY.md",".planning/phases/05-links-windows-integration/05-07-PLAN.md",".planning/phases/05-links-windows-integration/05-07-SUMMARY.md",".planning/phases/05-links-windows-integration/05-08-PLAN.md",".planning/phases/05-links-windows-integration/05-08-SUMMARY.md",".planning/phases/05-links-windows-integration/05-09-PLAN.md",".planning/phases/05-links-windows-integration/05-09-SUMMARY.md",".planning/phases/05-links-windows-integration/05-10-PLAN.md",".planning/phases/05-links-windows-integration/05-10-SUMMARY.md",".planning/phases/05-links-windows-integration/05-11-PLAN.md",".planning/phases/05-links-windows-integration/05-11-SUMMARY.md",".planning/phases/05-links-windows-integration/05-12-PLAN.md",".planning/phases/05-links-windows-integration/05-12-SUMMARY.md",".planning/phases/05-links-windows-integration/05-13-PLAN.md",".planning/phases/05-links-windows-integration/05-13-SUMMARY.md",".planning/phases/05-links-windows-integration/05-14-PLAN.md",".planning/phases/05-links-windows-integration/05-14-SUMMARY.md",".planning/phases/05-links-windows-integration/05-15-PLAN.md",".planning/phases/05-links-windows-integration/05-15-SUMMARY.md",".planning/phases/05-links-windows-integration/05-16-PLAN.md",".planning/phases/05-links-windows-integration/05-16-SUMMARY.md",".planning/phases/05-links-windows-integration/05-17-PLAN.md",".planning/phases/05-links-windows-integration/05-17-SUMMARY.md",".planning/phases/05-links-windows-integration/05-18-PLAN.md",".planning/phases/05-links-windows-integration/05-18-SUMMARY.md","Directory.Packages.props","scripts/drop-format-logger.ps1","scripts/publish.ps1","scripts/smoke-phase1.ps1","src/Todo2026.App/CompositionRoot.cs","src/Todo2026.App/Resources/Icons.README.md","src/Todo2026.App/Resources/Styles/Buttons.xaml","src/Todo2026.App/Resources/THIRD-PARTY-LICENSES.txt","src/Todo2026.App/Resources/Tokens/Icons.xaml","src/Todo2026.App/Resources/Tokens/Tokens.xaml","src/Todo2026.App/Services/ContentsLinks.cs","src/Todo2026.App/Services/Drops/DropReader.cs","src/Todo2026.App/Services/Drops/DropResult.cs","src/Todo2026.App/Services/Drops/OleInterop.cs","src/Todo2026.App/Services/Email/EmailConverter.cs","src/Todo2026.App/Services/Links/DocxWriter.cs","src/Todo2026.App/Services/Links/FileAssociation.cs","src/Todo2026.App/Services/Links/FinalPath.cs","src/Todo2026.App/Services/Links/ManagedFileStore.cs","src/Todo2026.App/Services/Links/TargetLauncher.cs","src/Todo2026.App/Services/Links/TargetOpener.cs","src/Todo2026.App/Todo2026.App.csproj","src/Todo2026.App/ViewModels/BacklogPageViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/ConfirmationDialogViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/DeleteItemFilesDialogViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs","src/Todo2026.App/ViewModels/Dialogs/RemoveLinkDialogViewModel.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.NewDocument.cs","src/Todo2026.App/ViewModels/ItemPageViewModel.cs","src/Todo2026.App/ViewModels/LinkRowViewModel.cs","src/Todo2026.App/Views/ContentsEditorView.xaml.cs","src/Todo2026.App/Views/DialogOverlay.xaml","src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml","src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml.cs","src/Todo2026.App/Views/Dialogs/DeleteItemFilesDialogView.xaml","src/Todo2026.App/Views/Dialogs/DeleteItemFilesDialogView.xaml.cs","src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml","src/Todo2026.App/Views/Dialogs/RemoveLinkDialogView.xaml","src/Todo2026.App/Views/Dialogs/RemoveLinkDialogView.xaml.cs","src/Todo2026.App/Views/ItemPageView.xaml","src/Todo2026.App/Views/LinksView.xaml","src/Todo2026.App/Views/LinksView.xaml.cs","src/Todo2026.App/Views/MainWindow.xaml.cs","src/Todo2026.App/Views/Reorder/LinkReorderController.cs","src/Todo2026.Core/Actions/ActionRegistry.cs","src/Todo2026.Core/Backlog/BacklogService.cs","src/Todo2026.Core/Backlog/ItemDraft.cs","src/Todo2026.Core/Backlog/ItemEditService.cs","src/Todo2026.Core/Contents/ContentsXaml.cs","src/Todo2026.Core/Links/ExecutableTypes.cs","src/Todo2026.Core/Links/LinkKinds.cs","src/Todo2026.Core/Links/LinkList.cs","src/Todo2026.Core/Links/LinkRules.cs","src/Todo2026.Core/Links/ManagedFileReferences.cs","src/Todo2026.Core/Links/ManagedPath.cs","src/Todo2026.Core/Links/StagedDeletions.cs","src/Todo2026.Core/Links/TargetClassifier.cs","tests/Todo2026.Tests/ArchiveDeleteFlowTests.cs","tests/Todo2026.Tests/BacklogDeleteFilesTests.cs","tests/Todo2026.Tests/BacklogPageViewModelTests.cs","tests/Todo2026.Tests/CompositionRootTests.cs","tests/Todo2026.Tests/ContentsCodecTests.cs","tests/Todo2026.Tests/ContentsEditorLinkTests.cs","tests/Todo2026.Tests/ContentsXamlTests.cs","tests/Todo2026.Tests/DocxWriterTests.cs","tests/Todo2026.Tests/DropReaderEmailTests.cs","tests/Todo2026.Tests/DropReaderTests.cs","tests/Todo2026.Tests/EmailConverterTests.cs","tests/Todo2026.Tests/ExecutableTypesTests.cs","tests/Todo2026.Tests/Fixtures/Email/README.md","tests/Todo2026.Tests/Fixtures/Email/outlook-attachment.msg","tests/Todo2026.Tests/Fixtures/Email/outlook-nested.msg","tests/Todo2026.Tests/Fixtures/Email/outlook-rtf.msg","tests/Todo2026.Tests/IntegrationScanTests.cs","tests/Todo2026.Tests/ItemDialogsViewTests.cs","tests/Todo2026.Tests/ItemDraftTests.cs","tests/Todo2026.Tests/ItemEditServiceTests.cs","tests/Todo2026.Tests/ItemPageCloseTests.cs","tests/Todo2026.Tests/ItemPageContentsTests.cs","tests/Todo2026.Tests/ItemPageDropTests.cs","tests/Todo2026.Tests/ItemPageEmailDropTests.cs","tests/Todo2026.Tests/ItemPageLinksTests.cs","tests/Todo2026.Tests/ItemPageNewDocumentTests.cs","tests/Todo2026.Tests/ItemPageOpenLinkTests.cs","tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs","tests/Todo2026.Tests/ItemPageSaveFilesTests.cs","tests/Todo2026.Tests/ItemPageViewTests.cs","tests/Todo2026.Tests/LinkDialogViewModelTests.cs","tests/Todo2026.Tests/LinkKindsTests.cs","tests/Todo2026.Tests/LinkListTests.cs","tests/Todo2026.Tests/LinkReorderControllerTests.cs","tests/Todo2026.Tests/LinkRulesTests.cs","tests/Todo2026.Tests/ManagedFileReferencesTests.cs","tests/Todo2026.Tests/ManagedFileSharedReferenceTests.cs","tests/Todo2026.Tests/ManagedFileStoreTests.cs","tests/Todo2026.Tests/ManagedPathTests.cs","tests/Todo2026.Tests/Phase5ActionRowsTests.cs","tests/Todo2026.Tests/ProjectSettingsTests.cs","tests/Todo2026.Tests/ShellFileAssociationTests.cs","tests/Todo2026.Tests/Support/BacklogFixture.cs","tests/Todo2026.Tests/Support/ContentsCorpus.cs","tests/Todo2026.Tests/Support/FakeDataObject.cs","tests/Todo2026.Tests/Support/FakeShell.cs","tests/Todo2026.Tests/Support/Junction.cs","tests/Todo2026.Tests/TabStopTests.cs","tests/Todo2026.Tests/TargetClassifierTests.cs","tests/Todo2026.Tests/TargetOpenerTests.cs","tests/Todo2026.Tests/Todo2026.Tests.csproj"]
covered_digest: "v4:sha256:695cc04704f36b65173f3383872af95b546a9caff4622f17ce333676e4729622"
behavior_unverified: 0
overrides_applied: 0
insufficient_spec_items:
  - truth: "05-14 (backstop): the USER ran scripts/verify.ps1, scripts/publish.ps1 and smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All on an idle desktop, and the output ends with the nineteen scenario names and SMOKE PASSED"
    reason: insufficient_spec
    evidence_seen: "Only the 05-14-SUMMARY record of a run on 28e837a. Ten source fix commits (d8eecff..447cba5: CR-01, CR-02, WR-01..WR-07, IN-05) landed after that run, so it does not cover HEAD. The verifier re-ran verify.ps1 on HEAD (1820 passed, 0 failed, 2 skipped) but cannot run the real-input smoke: it drives the mouse and keyboard."
    flag: "unverified: held-out test recommended (re-run smoke All on the HEAD build)"
unverified_items:
  - item: "Real classic-Outlook drag of an email onto the Links control (ITEM-13 real-world path; D-11(1); code review WR-03, the storage walk over real Outlook sub-storages)"
    reason: "No Outlook licence on the development machine. The path is proven only against FakeDataObject (FileGroupDescriptorW + FileContents as TYMED_ISTORAGE) over real Outlook-authored .msg fixtures (MsgReader repository, SHA-256 recorded in tests/Todo2026.Tests/Fixtures/Email/README.md)."
    disposition: "UNVERIFIED by constraint, not a gap. Test it if a machine with classic Outlook becomes available; otherwise accept as a known limit (proposed spec text A5 already says so)."
prohibitions:
  - statement: "MUST NOT make any network request for a LINK (05-07)"
    verdict: "holds (LLM judge, non-authoritative): no HttpClient, WebRequest, WebClient, Dns or Socket use in src; the only System.Net.Http hit is the SDK's generated global using in obj/"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT delete, move or alter any file other than a managed LINK file the USER chose to delete or that the draft created and the USER discarded (05-09)"
    verdict: "holds with one documented extension (LLM judge, non-authoritative): every File.Delete goes through ManagedFileStore (containment + final-path check); callers are Save (staged + unlinked created files, none still referenced), Discard, a leave without changes (unlinked created files), the own-file cleanup of a failed New document or a closed page, and Delete ITEM and files. The 'unlinked created file' case (an undone Add LINK) is the S18 write-back item."
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT clear a read-only attribute, change permissions or take ownership (05-09)"
    verdict: "holds (LLM judge): ManagedFileStore.IsReadOnly only reads FileAttributes; no SetAttributes or ACL calls in src"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT resolve external-reference attachments or write this machine's host or user name into a .eml (05-10)"
    verdict: "holds (LLM judge) and backed by the passing test ToEml_MessageWithoutMessageId_GetsAnIdThatNamesNoMachineAndNoUser"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT delete any file on 'Delete ITEM only', Cancel, or a record that could not be deleted (05-11)"
    verdict: "holds (LLM judge): BacklogPageViewModel.cs:333 deletes files only when the record was deleted and the choice is ItemAndFiles; BacklogDeleteFilesTests cover all three"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT write the content of a dropped email anywhere but Files\\<YYYY>\\<MM>\\; no copy when the dialog is cancelled (05-13)"
    verdict: "holds (LLM judge): the bytes are held in memory (ILockBytes on HGLOBAL), CreateUnique writes its .tmp inside the target folder; CancellingTheMailDialog_LeavesNoFile_AndTheDraftUnchanged passes"
    flag: "unverified-prohibition: human review recommended"
  - statement: "Smoke: no input to other windows, no external launch, no access to the USER's real settings or data, no .specs edit, no weakened assertion (05-14)"
    verdict: "holds as far as the code shows (LLM judge): every input helper calls Assert-Foreground/Assert-PointInWindow; the only opened target is a missing file; the only .specs commit in the phase (c81626b, 2026-11-23) predates execution and records USER-confirmed decisions"
    flag: "unverified-prohibition: human review recommended"
  - statement: "MUST NOT delete on Discard any file other than the managed files this page created since the last save (05-18)"
    verdict: "holds (LLM judge): DiscardCreatedFiles deletes only _createdFiles, which a successful Save empties"
    flag: "unverified-prohibition: human review recommended"
human_verification:
  - test: "Real drops (05-07, ITEM-12, INTEG-02). In the Debug build (.\\run), drag one file and one folder from Explorer and one link from Edge or Chrome onto the Links control; then drag two files at once."
    expected: "Each single item shows the accent border and pale blue fill, opens the link dialog with a read-only Target (full path or URL) and the Caption pre-filled, and becomes a LINK on Set link. Two files show the copy cursor without highlight and, on drop, the notice 'That item cannot be added as a LINK'."
    why_human: "The OLE drag from Explorer and from a browser cannot be simulated with fidelity in tests; only WPF DataObject fakes are used."
  - test: "Real launches (05-04, ITEM-18, INTEG-01). Click LINK captions whose targets are an https URL, a folder, a .txt or .pdf file, and a file with an unhandled extension (x.zzz9)."
    expected: "The URL opens in the default browser, the folder in Explorer, the file in its application; x.zzz9 shows 'The link could not be opened' / 'No application is associated with .zzz9 files.' and no 'Open with' window appears. The page shows no unsaved change afterwards."
    why_human: "Tests use a fake launcher; the real shell behaviour is external."
  - test: "mailto with a packaged default mail app (code review CR-01). On a machine whose default mail app is the new Outlook or Mail, click a LINK with target mailto:someone@example.com."
    expected: "The new message window opens; no 'No application is set up for mailto addresses.' notice."
    why_human: "Depends on the machine's packaged-app registration; ShellFileAssociationTests reports Inconclusive where the default is not packaged."
  - test: "Files that run code (05-16, D-17). Click a LINK to an existing .cmd file."
    expected: "'Open this file?' names the file, Cancel has the focus; Enter or Esc on the fresh dialog starts nothing; Open runs it."
    why_human: "Real keyboard focus on a modal overlay and the real launch."
  - test: "Ctrl+Click on embedded links (05-05, D-03, D-25). In the Contents, rest the pointer on an embedded link, hold Ctrl over it, Ctrl+Click it, then plain-click it."
    expected: "Resting shows the tooltip 'Ctrl+Click to open'; with Ctrl held the pointer is a hand; Ctrl+Click opens the target; a plain click places the caret in the caption and opens nothing; releasing Ctrl restores the I-beam."
    why_human: "Cursor and tooltip appearance; real launch."
  - test: "Grip drag look (05-06). Drag a LINK by its grip with the real mouse; press Esc in the middle of a second drag."
    expected: "Dimmed source row, translucent copy, 2 DIP accent line between rows; Esc cancels without closing the page."
    why_human: "Visual appearance (the behaviour is proven by tests and the Links smoke)."
  - test: "New document (05-12, ITEM-14). Click 'New document', keep 'Note', click Create."
    expected: "The note opens in Word (or the associated word processor) with no 'Compatibility Mode' in the title bar; a LINK 'Note' appears with the document-text icon; Undo has nothing to undo."
    why_human: "Real Word launch and its title bar."
  - test: "Discard and Save with files held open (05-18 ITEM-20, 05-09 ITEM-19). (a) New document, then close the ITEM and choose Discard. (b) Repeat with the document still open in Word. (c) On a saved ITEM, remove a managed LINK with 'Delete file and remove link' while Word holds the file, then Ctrl+S."
    expected: "(a) The .docx disappears from <DataPath>\\Files\\<YYYY>\\<MM>\\. (b) The page closes and the notice 'A file was left on disk' names the file and ends 'Your changes were discarded.' (c) The ITEM is saved and 'A file was left on disk' names the file, ending 'The ITEM was saved.'"
    why_human: "Real Word file locks and real file system state."
  - test: "Links control look (05-03, 05-15, D-05, D-06). Open an ITEM with a URL, a folder and a file LINK, then add LINKs until the list exceeds its height."
    expected: "The list sits under the Contents; each row shows grip, the right kind icon, the underlined accent caption with the target as tooltip, the pencil and the 'x'; 'Add link' and 'New document' sit under the list; the list scrolls beyond 240 DIP."
    why_human: "Visual layout."
  - test: "Managed-files dialog (05-11, BKLG-08). On the BACKLOG, Delete an ITEM that has a saved email copy or new document."
    expected: "After Delete, 'Delete ITEM and its files?' lists '<file name> - <caption>' with 'Delete ITEM only' focused; 'Delete ITEM and files' removes the card and the file; layout matches the Archive/Delete dialog."
    why_human: "Visual layout and focus on the real overlay."
  - test: "Re-run the real-input smoke on the current HEAD (05-14 backstop truth). scripts\\publish.ps1, then scripts\\smoke-phase1.ps1 -ExeDir artifacts\\publish\\win-x64 -Scenario All on an idle desktop."
    expected: "The output ends with the nineteen scenario names (Launch ... Links) and SMOKE PASSED, with no FAIL line."
    why_human: "The recorded run (28e837a) predates the ten code-review source fixes; the smoke drives the real mouse and keyboard, so only the USER can run it."
  - test: "Confirm the Phase 5 spec write-back and have it applied (CLAUDE.md). Review the 05-14-SUMMARY 'Phase spec write-back list' (A1-A5, S1-S24, U1-U25, questions Q1-Q7) together with the spec follow-ups of 05-REVIEW-FIX.md (CR-02 Edit LINK kept-file rule, WR-05 temporary mail folders, WR-06 2048-character target limit, WR-07 shared-reference rule: Remove LINK 2a.0, Save ITEM 3, Delete or Archive ITEM Additional Information, section 3)."
    expected: "The USER confirms or amends each item; the orchestrator applies them and bumps architectural-decisions 1.15->1.16, system-use-cases 1.57->1.58, ui-ux-specs 1.22->1.23. Points to settle while doing so: (1) the three normative conflicts U1 (link-dialog hint), U3 (39 vs 40 characters), U12 (Cancel-first focus) are resolved; (2) WR-07 reverses the Q1 recommendation, so Q1's optional line must NOT be added; (3) S12 must name the three temporary folders of WR-05, not only the USER's temp folder; (4) optionally state that a folder inside Files\\ is not a managed LINK file (IN-05 behaviour; see Anti-Patterns/Info)."
    why_human: "CLAUDE.md: decisions made during implementation enter the specs only after the USER confirms them."
  - test: "Judgment-tier prohibitions (8 items, listed under prohibitions above). Read the LLM-judge verdicts."
    expected: "The USER accepts each verdict or asks for a check."
    why_human: "Judgment-tier prohibitions are never silently passed; the verifier's verdicts are non-authoritative."
  - test: "OPTIONAL, new Outlook (05-13, D-21). With the new Outlook signed in, run powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts\\drop-format-logger.ps1, drag one mail onto its window and keep %TEMP%\\Todo2026.DropFormats.log; also drag the same mail onto the Links control."
    expected: "The log records the drag formats; on the Links control the mail either becomes a LINK or shows 'The email could not be added' (never a crash, never a partial .eml)."
    why_human: "Needs the new Outlook and a mail account; optional evidence for a later spec decision."
---

# Phase 5: LINKs & Windows Integration Verification Report

**Phase Goal:** As the USER, I want to attach files, folders, web pages and Outlook emails to an ITEM by drag and drop (or create a new Word note) and open any of them with one click, so that every ITEM connects to the rest of my work. (MVP mode)
**Verified:** 2026-11-27T13:41:36Z, on HEAD ea6dbff
**Status:** human_needed
**Re-verification:** No. Initial verification (no earlier 05-VERIFICATION.md).

Note on the MVP format guard: `user-story.validate` rejects the goal because it starts "As the USER," rather than "As a ...". The goal is a user story in substance, and Phases 1-4 were verified with the same wording, so verification went ahead. This is informational only.

## User Flow Coverage

User story: "As the USER, I want to attach files, folders, web pages and Outlook emails to an ITEM by drag and drop (or create a new Word note) and open any of them with one click, so that every ITEM connects to the rest of my work."

| Step | Expected | Evidence in the codebase | Status |
|------|----------|--------------------------|--------|
| Open an ITEM | The ITEM PAGE ends with a Links control | `ItemPageView.xaml:222` `<views:LinksView>` after the Contents; `LinksView.xaml` (id `ItemPage.Links`) | VERIFIED |
| Drop a file or folder | One Explorer item becomes a LINK with its absolute path | `LinksView.xaml` `AllowDrop` + `OnDrop` -> `ItemPageViewModel.Drop.cs:55` `DropAsync` -> `DropReader.ReadFileDrop` (`DataFormats.FileDrop`, exactly one path) -> `LinkDialogViewModel.ForDrop` -> `Edit("Add LINK ...")` | VERIFIED (real Explorer drag: human item 1) |
| Drop a web page | One URL becomes a LINK, title only if the source gives it | `DropReader` URL formats; `Drop.cs:73-76` caption `url.Title ?? url.Address`; no network code in `src` | VERIFIED (real browser drag: human item 1) |
| Drop an Outlook email | An `.eml` copy in `Files\<YYYY>\<MM>\`, relative target, nothing on Cancel | `Drop.cs:111-182`: subject read at drop, `ToEml` + `ManagedFileStore.CreateUnique(ManagedFileKind.Email, ...)` only after Confirm; `ManagedPath.cs:122` `Files\yyyy\MM`; test `CancellingTheMailDialog_LeavesNoFile_AndTheDraftUnchanged` | VERIFIED in code and tests; real classic-Outlook drag UNVERIFIED (no licence) |
| Create a new Word note | `.docx` in managed storage, opened, linked, history emptied | `ItemPageViewModel.NewDocument.cs`: association check, `CreateUnique(Note, ..., DocxWriter.WriteEmpty)`, `StartCreatedAsync`, `_pageHistory.Clear()`, LINK appended | VERIFIED (real Word: human item 7) |
| Open any LINK with one click | URL in browser, folder in Explorer, file in its app, via the OS | `LinksView.xaml:98-105` caption button -> `OpenLinkCommand` -> `TargetOpener.OpenAsync` -> `ShellTargetLauncher` (`UseShellExecute = true`); embedded links via `ContentsEditorView` Ctrl+Click -> same command | VERIFIED (real launches: human items 2-5) |
| Outcome: "every ITEM connects to the rest of my work" | The LINKs persist with the ITEM and keep working | `ItemDraft.ApplyTo` writes Links, `ItemEditService.Save` writes them in one transaction; relative managed targets resolve against the Data Path at open time; the Links smoke reopened a saved LINK after a restart (recorded run) | VERIFIED |

## Goal Achievement: ROADMAP Success Criteria

| # | Success criterion | Status | Evidence |
|---|-------------------|--------|----------|
| 1 | Add a LINK manually (both fields required, duplicates allowed), edit Caption and Target keeping the position, remove it (managed file: delete on Save or keep), reorder by the grip with Esc cancelling; each LINK a clickable caption | VERIFIED | `ItemPageViewModel.Links.cs`: `AddLinkAsync` (`Links.Add`, at the end), `EditLinkRowAsync` (`Links.Replace(row.Index, ...)`), `RemoveLinkAsync` (three-choice `RemoveLinkDialogViewModel` for a managed file, `StagedDeletions.Add`; two-choice otherwise), `MoveLink` (`Links.Move`); `LinkReorderController` (Esc consumed). `LinkRules.CaptionError/TargetError` in the dialog and in `ItemEditService.Save:63-65`. Tests pass: `ANewLink_GoesToTheEnd_AndAnIdenticalLinkIsASecondRow`, `EditingTheSecondRow_PrefillsTheDialog_ReplacesOnlyThatRow_AndNamesTheNewCaption`, `UndoOfADeleteFileRemoval_BringsTheLinkBackAndUnstagesTheFile_AndRedoStagesItAgain`, `Esc_DuringADrag_CancelsIt_IsConsumed_AndChangesNothing`, `Tracer_DraggingTheThirdLinkAboveTheFirst_MovesItToTheTop_AsOneStep_AndSaveKeepsTheOrder`. Refinement: a managed file still referenced elsewhere gets the two-choice dialog (WR-07), pending spec write-back |
| 2 | Drop one file, folder, URL or Outlook email and a LINK appears; several or unsupported drops rejected with a message; email saved as `.eml` under `Files\<YYYY>\<MM>\`, relative path, Cancel leaves no copy | VERIFIED (code + tests); real-source drags are human items; classic Outlook UNVERIFIED | `DropReader.Inspect/Read`, `Drop.cs` (D-09 notice "That item cannot be added as a LINK"); `OleInterop.cs` in-memory IStorage copy with the 100 MB cap before copy (WR-03); `EmailConverter.cs` (MsgReader 6.2.1 + MimeKitLite 4.18.1, pinned in `Directory.Packages.props`). Tests pass: `OneFileDropped_OpensTheReadOnlyTargetDialog_AndConfirmAppendsTheLink`, `TwoMails_ShowTheMultipleDropNotice`, `Tracer_AMailDrop_BecomesAnEmlCopyInManagedStorage_AndALink`, `CancellingTheMailDialog_LeavesNoFile_AndTheDraftUnchanged`, `AConversionThatFailsAtConfirm_ShowsTheNotice_AndLeavesNothing` |
| 3 | "New document": `.docx` stored as a managed file, opened in the associated application, added as a LINK; creating it empties the page history | VERIFIED | `NewDocument.cs:54-93`; `DocxWriter.cs` (System.IO.Packaging, `compatibilityMode` 15); tests `Tracer_NewDocument_CreatesTheNote_OpensIt_AndLinksIt`, `NewDocument_EmptiesThePageHistory_AndRecordsNoStep`, `NoApplicationForDocx_CreatesNothing_AndShowsTheNotice`, `ALaunchFailure_DeletesTheNewFile_AddsNothing_AndShowsTheCause` |
| 4 | One click on a LINK caption or an embedded link opens it through the OS (managed files against the Data Path, no hardcoded app); missing target, missing association or launch failure shows an error and leaves the ITEM and draft unchanged | VERIFIED (logic); real launches are human items | `TargetOpener.cs`: classify -> resolve (`ManagedPath.TryResolve`) -> exists (2a) -> final path inside `Files\` (3c) -> code-running confirmation (3d) -> `IFileAssociation` (3a, fail closed) -> `ShellTargetLauncher` (3b). `IntegrationScanTests.Source_NamesNoApplicationToLaunch` passes. Opening never calls `Edit`, so the draft and history are untouched (05-16 truth, tests in `ItemPageOpenLinkTests`, `TargetOpenerTests`) |
| 5 | Discard deletes the managed files created since the last save; Save deletes the staged files, reporting failures; Delete ITEM with managed files offers three choices and reports leftovers | VERIFIED | `ItemPageViewModel.Close.cs:87-93` (`DiscardCreatedFiles`), `ItemPageViewModel.cs:123-190` (`TrySave` commits first, then `DeleteStagedFiles` with the "A file was left on disk" notice), `BacklogPageViewModel.cs:290-355` (`DeleteItemFilesDialogViewModel`, record deleted before files, leftovers reported). Tests pass: `Tracer_NewDocumentThenDiscard_DeletesTheCreatedFile_ClosesAndWritesNothing`, `Discard_ACreatedFileHeldOpen_IsLeftOnDisk_ThePageCloses_AndTheNoticeNamesIt`, `Tracer_SaveWritesTheItemThenDeletesTheStagedFile`, `AFailedSave_DeletesNoStagedFile_AndKeepsTheStaging`, `Tracer_DeleteItemAndFiles_DeletesTheRecordThenTheFile`, `AFileHeldOpen_IsLeftOnDisk_TheItemIsDeleted_AndOneNoticeNamesIt` |

**Score:** 5/5 ROADMAP success criteria verified (0 present-but-behavior-unverified). Every behavior-dependent criterion (staging and unstaging, Discard cleanup, record-before-files ordering, Esc cancel) has a named passing test in the suite run below.

### Plan must-have truths

All 18 plans' frontmatter truths were checked against the code paths above. Each behavior-dependent truth maps to a named test in the passing suite (see the edge-coverage ledger of 05-14-SUMMARY, 41 rows, spot-checked against the test sources). Two `verification: backstop` truths:

| Plan | Backstop truth | Status | Evidence |
|------|----------------|--------|----------|
| 05-11 | BKLG-08 precision: the dialog and the notice report exact file names and an exact count | VERIFIED | `BacklogDeleteFilesTests.AFileHeldOpen_IsLeftOnDisk_TheItemIsDeleted_AndOneNoticeNamesIt` asserts the exact detail `"email-x.eml: The file is open in another program. The ITEM was deleted."`; `TwoFilesLeftOnDisk_AreNamedInOneNotice_InTheOrderOfTheirLinks` asserts the exact two-file text and the plural title |
| 05-14 | The USER ran verify, publish and smoke `-Scenario All`; nineteen names and SMOKE PASSED | ABSTAINED (insufficient_spec) | Only the SUMMARY record exists, and it is for 28e837a, before the ten code-review source fixes. `scripts/smoke-phase1.ps1` does hold 19 `$Scenarios[...]` entries including `Links` (line 2446), with its assertions ("Undo: Move LINK 'Site'", "Remove link?", "The link could not be opened"). Human item: re-run on HEAD |

The three "assumption" rows of the ledger (ITEM-15 in 05-03, ITEM-17 in 05-06, INTEG-01 in 05-04) were treated as assumptions, not evidence. Each is independently backed. ITEM-15: `ConfirmingTheSameValues_RecordsNoStep_AndLeavesTheDraftUnchanged` and the `Replace(row.Index, ...)` code. ITEM-17: `DropOnTheOwnSlot_ChangesNothing_AndSaveStaysDisabled` and the other cancel-path tests. INTEG-01: `IntegrationScanTests` and `UseShellExecute = true`.

### Required Artifacts

`verify.artifacts` on all 18 plans: **41/41 passed** (exists, substantive, contains the pattern). Level 3 wiring checked by hand for the central ones:

| Artifact | Status | Wiring |
|----------|--------|--------|
| `src/Todo2026.App/Views/LinksView.xaml` (+ `.xaml.cs`) | VERIFIED | Placed in `ItemPageView.xaml:222`; routes drags to `CheckDrop`/`DropAsync`, builds `LinkReorderController` |
| `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs` | VERIFIED | Commands bound in `LinksView.xaml` (`OpenLinkCommand`, `EditLinkRowCommand`, `RemoveLinkCommand`, `AddLinkCommand`) |
| `src/Todo2026.App/Services/Links/TargetOpener.cs` | VERIFIED | Singleton in `CompositionRoot.cs:43`, passed to the ITEM PAGE factory (`:96`) |
| `src/Todo2026.App/Services/Links/ManagedFileStore.cs` | VERIFIED | `CompositionRoot.cs:51`; used by Save, Close, NewDocument, Drop, BACKLOG delete; the only file deletion path |
| `src/Todo2026.App/Services/Email/EmailConverter.cs` | VERIFIED | `CompositionRoot.cs:54` `IEmailConverter` -> `MsgEmailConverter`; `ReadSubject` and `ToEml` called in `Drop.cs` |
| `src/Todo2026.App/Services/Drops/DropReader.cs`, `OleInterop.cs` | VERIFIED | Called from `ItemPageViewModel.Drop.cs` |
| `src/Todo2026.App/Services/Links/DocxWriter.cs` | VERIFIED | `NewDocument.cs:68` |
| `src/Todo2026.Core/Links/*` (TargetClassifier, ManagedPath, LinkRules, ExecutableTypes, LinkList, StagedDeletions, LinkKinds, ManagedFileReferences) | VERIFIED | Used by the App view models, `TargetOpener`, `ItemEditService`, `BacklogService` |
| `scripts/smoke-phase1.ps1` `Links` scenario | VERIFIED (exists, substantive) | Uses automation ids `ItemPage.Link.Grip`, `Banner.Detail` (key links verified) |

### Key Link Verification

`verify.key-links` on all 18 plans: **40/40 verified**. Manually confirmed in addition: `MainWindow.xaml.cs:35,48` sends the window close through `HasChanges || HasPendingOperations || HasUnlinkedCreatedFiles` and `ConfirmLeaveAsync` (05-18 concurrency truth); `ItemEditService.Save:78` ignores `StagedDeletions` in the no-op comparison (Pitfall 10).

### Data-Flow Trace (Level 4)

| Artifact | Data | Source | Produces real data | Status |
|----------|------|--------|--------------------|--------|
| `LinksView` rows | `LinkRows` | `RefreshLinkRows()` from `Draft.Links`, which `ItemDraft.From(item)` fills from the stored `Item.Links` | Yes | FLOWING |
| Saved Links | `Item.Links` | `ItemDraft.ApplyTo` inside `DataStore.InTransaction` | Yes | FLOWING |
| Email copy | `.eml` bytes | `DropReader` (in-memory IStorage/HGLOBAL) -> `MsgEmailConverter.ToEml` -> `ManagedFileStore.CreateUnique` | Yes | FLOWING |
| Delete ITEM file list | managed files | `BacklogService.ManagedFilesToDeleteWith(id)` (store read) minus folders | Yes | FLOWING |

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
|----------|---------|--------|--------|
| Build and the whole test suite on HEAD (run once) | `powershell -File scripts/verify.ps1` | Build 0 warnings, 0 errors; tests **1820 passed, 0 failed, 2 skipped** (1822); `VERIFY PASSED` | PASS (independently reproduced) |
| The two skipped tests are not Phase 5 | read from the run output | `Theme_LoadsAndInterResolves`, `IconStroke_FollowsInheritedForeground` (Phase 1, A16 pack URIs) | PASS |
| Smoke scenario Links exists with its assertions | `grep -c "^\$Scenarios\['" scripts/smoke-phase1.ps1` | 19; `Links` at line 2446 | PASS |
| Real-input smoke `-Scenario All` on HEAD | not run | It drives the real mouse and keyboard; recorded run predates the review fixes | SKIP -> human item |

### Probe Execution

No `scripts/*/tests/probe-*.sh` exist and no plan declares a probe. Step 7c: not applicable.

### Requirements Coverage

Every requirement ID declared in the plans' frontmatter is one of the 13 phase IDs, and all 13 are claimed by at least one plan. REQUIREMENTS.md maps no other ID to Phase 5, so none is orphaned.

| Requirement | Source plans | Description | Status | Evidence |
|-------------|--------------|-------------|--------|----------|
| ITEM-11 | 05-02, 05-03, 05-14, 05-15 | Add LINK manually, Caption and Target required, duplicates allowed | SATISFIED | `AddLinkAsync`, `LinkRules`; `ItemPageLinksTests`; smoke Links |
| ITEM-12 | 05-07, 05-13 | Drop one file, folder, URL or email; multiple or unsupported rejected with a message | SATISFIED (real drags: human) | `DropReader`, `Drop.cs`; `ItemPageDropTests`, `DropReaderTests`, `ItemPageEmailDropTests` |
| ITEM-13 | 05-10, 05-13 | Email saved as `.eml` under `Files\<YYYY>\<MM>\`, relative path; Cancel leaves no copy | SATISFIED (real classic Outlook UNVERIFIED) | `EmailConverter`, `OleInterop`, `CreateUnique(Email)`; `EmailConverterTests`, `ItemPageEmailDropTests`. The copy keeps Message-Id but not In-Reply-To/References (05-14 Q3): the requirement asks for the copy, its place and the Cancel rule, not header fidelity, so this does not block ITEM-13; A3 records the limit |
| ITEM-14 | 05-12 | New `.docx` note stored managed, opened, linked | SATISFIED | `NewDocument.cs`, `DocxWriter`; `ItemPageNewDocumentTests`, `DocxWriterTests` |
| ITEM-15 | 05-02, 05-03, 05-14 | Edit Caption and Target keeping position | SATISFIED | `EditLinkRowAsync` `Replace(row.Index, ...)`; smoke Links |
| ITEM-16 | 05-08, 05-14, 05-17 | Remove LINK; managed file: delete (staged until Save) or keep | SATISFIED | `RemoveLinkAsync`, `RemoveLinkDialogViewModel`, `StagedDeletions`; `ItemPageRemoveLinkTests`, `ManagedFileSharedReferenceTests` |
| ITEM-17 | 05-06, 05-14 | Reorder by the grip; Esc cancels | SATISFIED | `LinkReorderController`; `LinkReorderControllerTests`; smoke real drag + Esc |
| ITEM-18 | 05-01, 05-02, 05-04, 05-05, 05-14, 05-16 | Open LINK or embedded link with one click; failures show an error | SATISFIED (real launches: human) | `TargetOpener`, `ContentsEditorView` Ctrl+Click; `TargetOpenerTests`, `ItemPageOpenLinkTests`, `ContentsEditorLinkTests`; smoke Open LINK 2a |
| ITEM-19 | 05-01, 05-03, 05-09, 05-14 | Save writes all fields, deletes staged files, sets LastModifiedDate; a failed save keeps the draft | SATISFIED | `ItemEditService.Save`, `TrySave`/`DeleteStagedFiles`; `ItemPageSaveFilesTests` |
| ITEM-20 | 05-18 | Close with Save/Discard/Cancel; Discard deletes created managed files | SATISFIED | `ItemPageViewModel.Close.cs`; `ItemPageCloseTests` |
| BKLG-08 | 05-11 | Delete ITEM with managed files: three choices; undeletable files reported | SATISFIED | `BacklogPageViewModel` delete flow, `DeleteItemFilesDialogViewModel`; `BacklogDeleteFilesTests` |
| INTEG-01 | 05-02, 05-04, 05-05 | Targets open through the OS, no hardcoded application | SATISFIED (real launches: human) | `ShellTargetLauncher` `UseShellExecute = true`; `IntegrationScanTests.Source_NamesNoApplicationToLaunch` |
| INTEG-02 | 05-07 | Explorer drag and drop uses the standard Windows file drop | SATISFIED (real drag: human) | `DropReader.ReadFileDrop` on `DataFormats.FileDrop`, read synchronously inside Drop |

### Decision Coverage

All trackable CONTEXT.md decisions are honored by shipped artifacts: **28/28** (`check.decision-coverage-verify`, non-blocking).

### Test Quality Audit

| Test file | Linked req | Skipped | Circular | Assertion level | Verdict |
|-----------|-----------|---------|----------|-----------------|---------|
| ItemPageLinksTests, LinkListTests, LinkRulesTests, LinkDialogViewModelTests | ITEM-11, ITEM-15 | 0 | no | Value + behavioral | OK |
| ItemPageDropTests, DropReaderTests | ITEM-12, INTEG-02 | 0 | no | Behavioral | OK |
| ItemPageEmailDropTests, DropReaderEmailTests, EmailConverterTests | ITEM-12, ITEM-13 | 0 (two conditional `Inconclusive` when the test binaries sit inside %TEMP% or there are no 8.3 names) | no: real Outlook-authored .msg fixtures with recorded SHA-256 | Value | OK |
| ItemPageNewDocumentTests, DocxWriterTests | ITEM-14 | 0 | no | Behavioral | OK |
| ItemPageRemoveLinkTests, ManagedFileSharedReferenceTests, ManagedFileReferencesTests | ITEM-16 | 0 | no | Behavioral | OK |
| LinkReorderControllerTests | ITEM-17 | 0 | no | Behavioral (scripted pointer) | OK |
| TargetOpenerTests, ItemPageOpenLinkTests, ContentsEditorLinkTests, ShellFileAssociationTests, IntegrationScanTests | ITEM-18, INTEG-01 | 0 (conditional `Inconclusive` for junction creation and for a non-packaged mailto default) | no | Value + behavioral | OK |
| ItemPageSaveFilesTests, ManagedFileStoreTests | ITEM-19 | 0 (conditional junction `Inconclusive`) | no | Behavioral | OK |
| ItemPageCloseTests | ITEM-20 | 0 | no | Behavioral | OK |
| BacklogDeleteFilesTests | BKLG-08 | 0 | no | Exact value | OK |

**Disabled tests on requirements:** 0. **Circular patterns:** 0. **Insufficient assertions:** 0.

### Anti-Patterns Found

The scan covered the 111 implementation files changed in the phase (src, scripts, tests, Directory.Packages.props). No TBD, FIXME or XXX markers. No TODO, HACK or placeholder text in src or scripts. No stub returns on a rendered path.

| File | Line | Pattern | Severity | Impact |
|------|------|---------|----------|--------|
| `ItemPageViewModel.Links.cs` | 102 | A folder inside `Files\` gets the two-choice Remove dialog, and Delete ITEM leaves it out (IN-05) | Info | Consistent with entity-model ("Managed LINK file: a file created by the SYSTEM"). system-use-cases *Remove LINK* 2a defines a managed target as "a relative path in managed storage", which literally includes a folder. Not on the write-back list; one sentence is recommended (human item 12, point 4) |
| Deferred review items IN-01..IN-04, IN-06..IN-08 | n/a | Final-path race window, trailing bytes in a memory-block .eml, unused disk access, `.lnk` asks then fails, duplicate copy tracking, an impossible-state guard, an unobserved fire-and-forget task | Info | Recorded in 05-REVIEW-DISPOSITION.md for Phase 6 hardening; none affects data integrity or the phase goal |
| LINK rows, UI Automation | n/a | Stale child peers after a row rebuild; the row may be announced with its record text (05-14 findings) | Info | A Phase 6 keyboard and access audit item (UI-07, ROADMAP Phase 6 criterion 5) |

### Spec conformance (CLAUDE.md: specs are normative)

Code that departs from a current normative section, each covered by the pending write-back (no gap):

| Spec section (current) | Code | Covered by |
|------------------------|------|------------|
| ui-ux-specs 1.11 link-dialog hint "Enter a file path or a URL." | "Enter a file path or an http, https or mailto address." | U1 (flagged conflict with system-use-cases D-02) |
| ui-ux-specs 2.1 shortening "longer than 39 -> 39 + ..." | A 40-character caption is kept whole | U3 (flagged) |
| ui-ux-specs 2.1 primary button has the initial focus | "Open this file?" focuses Cancel | U12 (flagged) |
| system-use-cases *Add LINK (D&D)*: ".eml/.msg from Explorer is a file"; "URLs not validated" | Temp-folder `.eml`/`.msg` copied as an email (three folders after WR-05); URL scheme limited to http, https, mailto | S12 + the WR-05 follow-up; S9 |
| system-use-cases *Remove LINK* 2a: managed -> three choices | Two choices when the file is referenced elsewhere | S14 + WR-07 2a.0 |
| system-use-cases *Save ITEM* 3: delete the staged files | Also deletes unlinked created files; keeps any still referenced | S16, S18 + WR-07 Save ITEM 3 |
| system-use-cases *Delete or Archive ITEM* 3a.1/3a.3 | Files shared with other ITEMs are neither listed nor deleted | WR-07 follow-up (Additional Information) |
| system-use-cases *Edit LINK* (silent on files) | A created file whose LINK target is edited away is kept | CR-02 follow-up |
| Link targets have no length limit in the use cases | 2048-character limit in the link dialog | WR-06 follow-up |

No contradiction outside that list was found. One coherence point for the write-back: WR-07 reverses Q1, so Q1's optional sentence ("a managed file is deleted with its ITEM even when another ITEM links to it") would now contradict the code and must not be applied.

### Human Verification Required

Fourteen items, listed in full in the frontmatter `human_verification`:

1. **Real drops** (Explorer file and folder, browser link, two files rejected)
2. **Real launches** (URL, folder, file; x.zzz9 shows a notice and no "Open with")
3. **mailto with a packaged default mail app** (CR-01)
4. **"Open this file?"** on a .cmd file, Cancel focused
5. **Ctrl+Click on embedded links** (hand cursor, tooltip, open, plain click places the caret)
6. **Grip drag look**
7. **New document in Word** (no Compatibility Mode)
8. **Discard and Save with files held open by Word**
9. **Links control look**
10. **Managed-files dialog of Delete ITEM**
11. **Re-run smoke `-Scenario All` on HEAD** (the backstop truth; the recorded run predates the review fixes)
12. **Confirm and apply the spec write-back** (05-14 list + 05-REVIEW-FIX follow-ups; settle U1, U3, U12; drop Q1; widen S12; optionally the folder sentence)
13. **Review the 8 judgment-tier prohibition verdicts**
14. **OPTIONAL: new Outlook drop-format log**

UNVERIFIED by constraint (not a human item, not a gap): the real classic-Outlook drag (ITEM-13 real-world path, WR-03 walk over real sub-storages). There is no Outlook licence on this machine. The path is proven only against a simulated data object over real Outlook-authored .msg files.

WR-07 (shared-reference rule) is covered by 27 passing tests (`ManagedFileReferencesTests`, `ManagedFileSharedReferenceTests`). It needs no separate manual run; its human part is confirming the rule in item 12.

### Gaps Summary

No gaps. All five ROADMAP success criteria and all 13 requirement IDs are implemented, wired and covered by passing behavioral tests. Plan artifacts are 41/41 and key links 40/40. The suite was independently re-run on HEAD: 1820 passed, 0 failed. Status is `human_needed` because:

- the phase is a Windows-integration phase whose real OS interactions can only be checked by the USER;
- the authoritative real-input smoke must be repeated on the post-review HEAD;
- CLAUDE.md requires the USER to confirm the spec write-back before the specs are updated.

---

_Verified: 2026-11-27T13:41:36Z_
_Verifier: Claude (gsd-verifier)_
