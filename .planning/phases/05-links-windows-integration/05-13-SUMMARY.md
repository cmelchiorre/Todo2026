---
phase: 05-links-windows-integration
plan: 13
subsystem: drops-email
tags: [wpf, ole, com-interop, istorage, ilockbytes, filegroupdescriptorw, filecontents, outlook, msg, eml, drag-and-drop, powershell]

requires:
  - phase: 05-links-windows-integration
    provides: "05-07: DropReader (Read, Inspect, VirtualFileNames), DropResult, the Drop partial and LinksView drag handlers"
  - phase: 05-links-windows-integration
    provides: "05-10: IEmailConverter, MsgEmailConverter (ReadSubject, ToEml, MaxEmailBytes), EmailNotConvertibleException, the three real Outlook .msg fixtures"
  - phase: 05-links-windows-integration
    provides: "05-12: ManagedFileStore.CreateUnique, ManagedFileKind.Email naming, ItemEditService.LocalNow, the page's _createdFiles / CreatedFiles"
  - phase: 05-links-windows-integration
    provides: "05-11: BacklogFixture shape after the managed-files delete work"
provides:
  - "Todo2026.App.Services.Drops.OleInterop (internal): IStorage, ILockBytes, ole32/kernel32/user32 P/Invokes, StorageToBytes, StreamToBytes, HGlobalToBytes, ClipboardFormatId, Release"
  - "DropResult.Email(string Name, byte[] Bytes, EmailFormat Format); DropRejection.EmailUnreadable, DropRejection.TooLarge"
  - "DropReader rule (1) virtual .msg/.eml email (FileContents via the COM IDataObject, IStorage then IStream then HGLOBAL), the D-21 temp-folder rule, the Chromium-only 5a refusal; DropReader.FileContentsFormat, ChromiumCustomFormat, MaxEmailBytes"
  - "ItemPageViewModel ctor parameter IEmailConverter? emailConverter = null (CompositionRoot passes the registered MsgEmailConverter)"
  - "ItemPageViewModel.PendingEmailCopies: a Task that completes when every confirmed .eml copy is written and linked (or failed with its notice); never faults"
  - "LinksView.DropData shows the wait cursor during the synchronous read"
  - "tests/Todo2026.Tests/Support/FakeDataObject.cs (classic-Outlook-like data object, WPF + COM views, request recording, oversized media); BacklogFixture.EmailConverter"
  - "scripts/drop-format-logger.ps1 (-LogPath, -SelfTest), not published"
affects: [05-18 Discard and in-flight page operations, phase verification / UAT, architectural-decisions 1.5 write-back, system-use-cases Add LINK (Drag and Drop) write-back, ui-ux-specs 1.11 failure notices]

actuals:
  tokens: 27900
  tasks: 3
  commits: 6
plan_head_before: 6f778afa521408e36217895de6a620891ae3c02e
plan_head_after: 6be1b4db476f89699c415c62e44b14f536b3ac68

tech-stack:
  added: []
  patterns:
    - "Virtual-file mail drop read through the COM IDataObject (WPF's GetData has no lindex): QueryGetData then GetData per TYMED, the medium always released with ReleaseStgMedium in finally"
    - "IStorage to bytes in memory: CopyTo into a docfile on ILockBytes over an HGLOBAL, size checked from ILockBytes.Stat before copying out; no temp file"
    - "Drag feedback never reads content: Inspect only asks QueryGetData; several mails are refused before any FileContents request"
    - "Page operation in flight after a confirmed dialog is exposed as a Task (PendingEmailCopies) so leaving the page can await it; a disposed page removes the file it just wrote and says so"
    - "Test data objects implement both System.Windows.IDataObject and ComTypes.IDataObject and build real COM media in memory (StgOpenStorageOnILockBytes, CreateStreamOnHGlobal, GlobalAlloc)"

key-files:
  created:
    - src/Todo2026.App/Services/Drops/OleInterop.cs
    - tests/Todo2026.Tests/Support/FakeDataObject.cs
    - tests/Todo2026.Tests/ItemPageEmailDropTests.cs
    - tests/Todo2026.Tests/DropReaderEmailTests.cs
    - scripts/drop-format-logger.ps1
  modified:
    - src/Todo2026.App/Services/Drops/DropReader.cs
    - src/Todo2026.App/Services/Drops/DropResult.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/Views/LinksView.xaml.cs
    - src/Todo2026.App/CompositionRoot.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/DropReaderTests.cs

key-decisions:
  - "The new Outlook's 'Chromium Web Custom MIME Data Format' alone is refused as flow 5a ('The email could not be added', 'The message format cannot be converted.'), not with the D-09 notice: the plan's must_haves truth and the USER's D-11(3) answer say 5a; the Task 2 behaviour row said D-09 (plan inconsistency, resolved toward the truth and the USER's words)"
  - "A lone virtual .msg/.eml entry that offers no readable FileContents is flow 5a (EmailUnreadable); 05-07 had refused it with the D-09 notice"
  - "A multi-entry virtual group is 'several items' (NotSingle) only when one entry is a mail; other multi-entry groups keep falling through to the URL rules"
  - "The IEmailConverter ctor parameter is optional (default: a new MsgEmailConverter) so the eight direct page constructions in tests, and any the parallel 05-18 adds, keep compiling"
  - "Conversion and write run in one Task.Run; registration in CreatedFiles and the LINK append are one UI-thread step after the file exists"
  - "PendingEmailCopies exposes in-flight copies for 05-18; a page disposed during a copy deletes the new file and shows 'The ITEM PAGE was closed before the copy was saved.' (plus any leftover)"
  - "The subject becomes one line in the Caption (CR, LF, tab to spaces, trimmed)"

patterns-established:
  - "OLE interop lives in one internal static class with a nested NativeMethods; COM interfaces declare the full vtable, unused members with IntPtr parameters"
  - "FakeDataObject is the seam for every drag test that needs FileContents; tests never use the clipboard, a real OLE drag or Outlook"

requirements-completed: [ITEM-13, ITEM-12]

coverage:
  - id: D1
    description: "Tracer: a classic-Outlook-style drag (virtual 'Quarterly report.msg', FileContents lindex 0 as IStorage over a real Outlook .msg) is Acceptable without being read, is read in memory at the drop, opens the link dialog with the subject and the read-only Target 'Email (saved as an .eml copy)'; Confirm writes Files\\2026\\11\\email-20261126-120000-rtfsampleemail.eml whose subject is the fixture's, appends the LINK with that relative path as 'Add LINK ...', and adds it to CreatedFiles; Cancel leaves nothing"
    requirement: ITEM-13
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageEmailDropTests.cs#Tracer_AClassicOutlookDrag_IsReadInMemoryAsAnOutlookMessage"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageEmailDropTests.cs#Tracer_AMailDrop_BecomesAnEmlCopyInManagedStorage_AndALink"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageEmailDropTests.cs#CancellingTheMailDialog_LeavesNoFile_AndTheDraftUnchanged"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageEmailDropTests.cs#TheCompositionRoot_RegistersOneEmailConverter"
        status: pass
    human_judgment: false
  - id: D2
    description: "Reader edges (D-09 order, D-18, D-21): a .url virtual file is a URL and its contents are never requested; several mails are NotSingle before any FileContents query; virtual .eml as IStream (positioned at its end) and HGLOBAL read byte for byte; case-insensitive extension; size cap on HGLOBAL, IStream and temp files; a source that cannot render and a group without FileContents are unreadable; the Chromium format alone is an unreadable mail; .eml/.msg in the temp folder are emails, a .msg elsewhere is a plain file"
    requirement: ITEM-12
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DropReaderEmailTests.cs (12 methods, all rows)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DropReaderTests.cs#AnEmptyDrag_IsNothing_AndAVirtualFileAlone_IsRejectable"
        status: pass
    human_judgment: false
  - id: D3
    description: "Page edges (ITEM-13, 5a, 4a, D-22, D-24): notice at the drop (subject unreadable, Chromium only, too large) with no dialog; notice at Confirm (conversion fails, folder cannot be created) with no LINK and no file; several mails keep the D-09 notice; an empty subject cannot be confirmed until typed and the slug follows the caption ('untitled' for non-ASCII); same-second drops give -2 and two LINKs; virtual .eml stored byte for byte; temp .eml copied, never linked in place; .msg elsewhere linked in place; a copy in flight is pending until linked; a page disposed mid-copy removes the file and says so"
    requirement: ITEM-13
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageEmailDropTests.cs (Task 2 rows)"
        status: pass
    human_judgment: false
  - id: D4
    description: "LinksView: one mail is Copy with the highlight, several mails Copy without it; the wait cursor is shown while the mail is read during Drop and the previous cursor is back when Drop returns"
    requirement: ITEM-12
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageEmailDropTests.cs#TheLinksControl_ShowsTheWaitCursor_WhileTheMailIsRead"
        status: pass
    human_judgment: false
  - id: D5
    description: "scripts/drop-format-logger.ps1 logs formats, COM TYMED/lindex and the first bytes of each value; its self-test passes"
    verification:
      - kind: other
        ref: "powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/drop-format-logger.ps1 -SelfTest"
        status: pass
    human_judgment: false
  - id: D6
    description: "A mail dragged from REAL classic Outlook becomes an .eml copy and a LINK"
    requirement: ITEM-13
    verification: []
    human_judgment: true
    rationale: "D-11(1): there is no Outlook licence on the development machine. The drag is proven only against FakeDataObject and real Outlook-authored .msg files; the real classic-Outlook drag is UNVERIFIED."
  - id: D7
    description: "Optional UAT (D-21): what the new Outlook drags (format log), and whether its mail becomes a LINK or shows 'The email could not be added'"
    verification: []
    human_judgment: true
    rationale: "Needs the USER's new Outlook signed in to a free account and a real mouse drag; cannot be automated here."

duration: 15min
completed: 2026-11-26
status: complete
---

# Phase 5 Plan 13: Outlook email drop (virtual .msg/.eml read in memory, .eml copy at Confirm) Summary

**A classic-Outlook-style mail drag (FileGroupDescriptorW + FileContents as IStorage, IStream or HGLOBAL) is read in memory through the COM data object, its subject opens the link dialog with the read-only Target "Email (saved as an .eml copy)", and Confirm converts on a worker, writes `email-<stamp>-<slug>.eml` into `Files\<YYYY>\<MM>\` and appends the LINK; every unreadable mail ends in one "The email could not be added" notice, and a logger script lets the USER see what the new Outlook drags.**

**The real classic-Outlook drag is UNVERIFIED on this machine (D-11(1), no Outlook licence).** It is proven only against `FakeDataObject` and real Outlook-authored `.msg` fixtures. What the new Outlook drags is unknown; such a drop fails safe to flow 5a (D-21). Running the logger is an optional UAT item.

## Performance

- **Duration:** about 15 min
- **Started:** 2026-11-26T13:20:06Z
- **Completed:** 2026-11-26T13:35Z
- **Tasks:** 3 (tracer + edges, both TDD; logger)
- **Files modified:** 13 (5 created, 8 modified)

## Accomplishments

- **`OleInterop` (internal).** It declares `IStorage` and `ILockBytes` with their full vtables, plus the P/Invokes `CreateILockBytesOnHGlobal`, `StgCreateDocfileOnILockBytes`, `GetHGlobalFromILockBytes`, `ReleaseStgMedium`, `GlobalLock/Unlock/Size` and `RegisterClipboardFormatW`.
  - `StorageToBytes` copies the dragged storage into a docfile on an HGLOBAL. It checks the size from `ILockBytes.Stat`, then copies the bytes out. No temporary file is written (T-5-36).
  - `StreamToBytes` seeks to the start and stops past the cap. `HGlobalToBytes` uses `GlobalSize`.
  - Every COM object is released in `finally`, and the medium is released by the caller (T-5-38).
- **DropReader (D-09 order).**
  1. Rule (1): a single virtual `.msg`/`.eml` entry. `FileContents` is read for lindex 0 through `ComTypes.IDataObject`, with the format id as a `short` (Pitfall 4). The media are tried as IStorage, then IStream, then HGLOBAL, with `QueryGetData` before each `GetData`. A medium that fails to render moves on to the next one, and none at all is `EmailUnreadable`. Above 100 MiB is `TooLarge`. Several entries with a mail are `NotSingle` before any `FileContents` query. A `.url` entry falls through to the URL rules (Pitfall 3).
  2. Rule (2) gains D-21: a single FileDrop `.eml`/`.msg` inside `Path.GetTempPath()` is read from disk (with the same cap) and returned as `Email`. Every other `.eml`/`.msg` path stays a `LocalItem`.
  3. Rule (4): the Chromium format alone, or a lone mail entry with nothing readable, is `EmailUnreadable`.
  4. `Inspect` never reads content; it only calls `QueryGetData`.
- **Page (D-22).** `ReadSubject` runs at the drop. A refused message shows the 5a notice and opens no dialog. The dialog has the read-only Target "Email (saved as an .eml copy)".
  - On Confirm, `ToEml` and `CreateUnique(ManagedFileKind.Email, caption, LocalNow, ...)` run in one `Task.Run`. Then, in one UI-thread step, the file is added to `_createdFiles` and the LINK is appended with "Add LINK '<caption>'".
  - The 5a causes are: "The message format cannot be converted.", "The email is larger than 100 MB.", the converter's own causes (05-10) and the store's causes (05-12). Each is followed by " Your data is unchanged.".
  - `PendingEmailCopies` exposes the copies in flight.
- **LinksView.** `DropData` sets `Mouse.OverrideCursor = Cursors.Wait` around the synchronous part of `DropAsync` and puts the previous cursor back right after.
- **Wiring.** `CompositionRoot` registers `IEmailConverter` as a `MsgEmailConverter` singleton and passes it to the item page factory. `BacklogFixture.EmailConverter` is settable, so a test can swap in a fake.
- **`FakeDataObject`.** It implements both the WPF and the COM `IDataObject`. It builds real COM media in memory: a storage through `StgOpenStorageOnILockBytes`, a stream left positioned at its end, and an HGLOBAL. It supports oversized media for the cap tests, records each `FileContents` query and request, and offers a render-failure switch and a hook that runs during the read.
- **`scripts/drop-format-logger.ps1`** (Windows PowerShell 5.1, not part of publish). It opens a drop window and logs, for each drop:
  - every format name;
  - the COM view of each format (id, TYMED, lindex);
  - per value: a string's first 200 characters; each path of a string array, with existence and size; a MemoryStream's length and first 64 bytes in hex, and the entry names of a group descriptor; or the error.

  `-SelfTest` prints `LOGGER SELFTEST PASSED`.

## Task Commits

1. **Task 1 (tracer): classic-Outlook mail drop end to end.** RED `45342d1` (test), GREEN `e0c68eb` (feat), REFACTOR `52e2cbe` (the Target text named once, so the acceptance count is 1).
   - Tracer feedback gate: the run was interactive, `human_verify_mode` is end-of-phase, and `<verify>` is automated only. The verify filter passed 82/82, so I went on to Task 2.
2. **Task 2: every email-drop edge.** RED `81b3137` (test), GREEN `f293bc3` (feat).
3. **Task 3: drop-format logger.** `6be1b4d` (feat).

**Plan metadata:** this SUMMARY commit (docs).

## Files Created/Modified

- `src/Todo2026.App/Services/Drops/OleInterop.cs` (new): the OLE interop and the three medium-to-bytes helpers.
- `src/Todo2026.App/Services/Drops/DropReader.cs`: rule (1), D-21, the Chromium and lone-mail refusal, and the comments with each rule's reason.
- `src/Todo2026.App/Services/Drops/DropResult.cs`: `Email`, `EmailUnreadable`, `TooLarge`.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs`: the email flow, the 5a notices, `PendingEmailCopies` and the disposed-page safety net.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.cs`: the optional `IEmailConverter` ctor parameter; `Dispose` sets `_disposed`.
- `src/Todo2026.App/Views/LinksView.xaml.cs`: the wait cursor.
- `src/Todo2026.App/CompositionRoot.cs`: the `IEmailConverter` registration and factory argument.
- `scripts/drop-format-logger.ps1` (new).
- Tests:
  - `FakeDataObject` (new);
  - `DropReaderEmailTests` (new, 12 methods);
  - `ItemPageEmailDropTests` (new, 17 methods);
  - `BacklogFixture.EmailConverter`;
  - `DropReaderTests` (one assertion updated).

## Logger instructions (optional UAT, D-21)

1. Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts\drop-format-logger.ps1`. A window "Todo2026 drop-format logger - drop a mail here" opens.
2. Start the new Outlook and sign in with any free account (outlook.com or Gmail).
3. Drag one mail onto the logger window. The window shows where the log was written (default `%TEMP%\Todo2026.DropFormats.log`).
4. Drag the same mail onto the Links control of an ITEM in the Debug build (`.\run`). Note whether it becomes a LINK or shows "The email could not be added".
5. Send the log. It holds format names, sizes and at most the first 200 characters of text or 64 bytes of each value: the subject or the sender may appear in it.

## Decisions Made

1. **The Chromium format alone gets the 5a notice, not D-09 (plan inconsistency).** The Task 2 behaviour row said "rejected with the D-09 notice". The plan's must_haves truth for D-11(3)/D-21/5a lists "the new Outlook's Chromium formats only" under "The email could not be added". That matches the USER's D-11(3) answer ("flow 5a ... with a clear notice"), so I followed it. The drag is `Rejectable`, so Drop fires and the notice is shown; with `Nothing`, OLE would never call Drop.
2. **A lone virtual mail without readable `FileContents` is 5a.** 05-07 refused it with the D-09 notice. I updated the existing `DropReaderTests` assertion; the plan's Task 2 action requires `EmailUnreadable`.
3. **Several entries are `NotSingle` only when one of them is a mail.** A multi-entry group of other virtual files still falls through to the URL rules, then to the D-09 refusal. The notice text is the same either way.
4. **The ctor parameter is optional.** I used `IEmailConverter? emailConverter = null`, which defaults to `new MsgEmailConverter()` (stateless, in memory). The plan asked for a plain parameter. A required parameter would break eight direct `new ItemPageViewModel(...)` calls in tests, and any that the parallel 05-18 adds, at merge time. The composition root and `BacklogFixture` pass it explicitly.
5. **Conversion and write in one worker step.** The plan awaits `ToEml` in `Task.Run` and then calls `CreateUnique`. I also run the write on the worker, as 05-12 does: a slow or network Data Path must not freeze the page. The draft still changes only afterwards, on the UI thread, in one step with the created-files registration (the orchestrator's 05-12 concern).
6. **In-flight copies and a closed page.** `PendingEmailCopies` lets 05-18 wait for a copy the same way it waits for New document. As a safety net, if the page is disposed before the copy finishes, the new file is deleted again (`ManagedFileStore.DeleteFiles`). The notice then reads "The email could not be added" / "The ITEM PAGE was closed before the copy was saved. [The new file was left on disk: <name>: <cause>] Your data is unchanged.". No unlinked, unregistered file is ever left without a notice.
7. **The subject is one line in the Caption.** CR, LF and tab become spaces, then the text is trimmed. A folded or careless subject would otherwise put line breaks into a single-line field.
8. **FakeDataObject opens the storage from bytes** (`StgOpenStorageOnILockBytes` over an HGLOBAL), not from the fixture file (`StgOpenStorage`). The medium is the same, but nothing locks a fixture file while tests run in parallel.
9. **No size trimming of HGLOBAL content.** The reader takes `GlobalSize` as the size. The byte-for-byte HGLOBAL test passes. A source that pads its block would add trailing bytes to an `.eml`, which mail readers ignore.

## Decisions needing spec write-back

These need your confirmation and a version bump. I did not edit `.specs/`.

1. **system-use-cases, *Add LINK to ITEM (Drag and Drop)*, Additional Information** (D-21; from the plan):
   ```diff
   + An .eml or .msg file whose path is inside the USER's temporary folder (where mail clients put dragged messages) is handled
   + as an email: it is copied into the managed storage, never linked in place.
   ```
2. **Same use case, step 3 and 5a** (D-22; from the plan):
   ```diff
   + For an email the dialog shows the Target as "Email (saved as an .eml copy)"; the message is read when it is dropped, so a
   + message that cannot be read is reported at once (5a) and no dialog opens.
   ```
3. **architectural-decisions 1.5** (D-21, research Pattern 1; from the plan):
   ```diff
   + Classic Outlook is supported through its virtual .msg files; the new Outlook's drag data is undocumented and is reported as
   + 5a until a format log shows otherwise. The real classic-Outlook drag was not verified on the development machine (no
   + Outlook licence).
   ```
4. **ui-ux-specs 1.11, Failure notices** (decisions 1 and 6 above):
   ```diff
   + Adding a dropped email fails: the title "The email could not be added", the cause, then "Your data is unchanged.". Causes:
   + "The message format cannot be converted." (a drag that carries no readable mail, including the new Outlook's description
   + of a mail), "The email is larger than 100 MB.", the converter's causes (not an email, encrypted or signed, too deeply
   + nested), the managed-files causes of Create FILE and add LINK, and "The ITEM PAGE was closed before the copy was saved."
   ```
5. **ui-ux-specs 1.11, Links control drop feedback** (research "Threading and slow sources"):
   ```diff
   + While a dropped email is read from the application it was dragged from, the pointer shows the wait cursor.
   ```

Each accepted change bumps the `version` of its document: system-use-cases, architectural-decisions and ui-ux-specs, a minor bump each.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] A pre-05-13 assertion encoded the old refusal of a lone virtual mail**
- **Found during:** Task 1 (GREEN)
- **Issue:** `DropReaderTests.AnEmptyDrag_IsNothing_AndAVirtualFileAlone_IsRejectable` expected `Rejected(Unsupported)` for a virtual `Invoice.msg` without `FileContents`. The plan now makes that `EmailUnreadable` (flow 5a). `DropReaderTests.cs` is not in the plan's file list.
- **Fix:** changed the assertion and its comment.
- **Files modified:** `tests/Todo2026.Tests/DropReaderTests.cs`
- **Verification:** Task 1 filter 82/82.
- **Committed in:** `e0c68eb`

**2. [Rule 2 - Missing Critical] A page closed while its copy is written would leave an unlinked file**
- **Found during:** Task 1 (design, the orchestrator's 05-12 concern)
- **Issue:** the copy runs on a worker after the dialog closes. If the page is closed in that window, the file would be written but never linked or registered.
- **Fix:** `PendingEmailCopies` (the seam for 05-18), and the disposed-page safety net that deletes the file and reports it.
- **Files modified:** `ItemPageViewModel.Drop.cs`, `ItemPageViewModel.cs` (`_disposed`)
- **Verification:** `ACopyInFlight_IsPending_UntilTheLinkIsAppended`, `APageClosedWhileTheCopyIsInFlight_RemovesTheNewFile_AndSaysSo`
- **Committed in:** `e0c68eb` (code), `81b3137` (tests)

**3. [Plan inconsistency] Chromium-only drop: 5a notice instead of D-09.** See Decisions Made 1. Tests: `TheNewOutlooksChromiumFormatAlone_IsAnUnreadableMail`, `TheNewOutlooksChromiumFormatAlone_ShowsTheEmailNotice`.

**4. [Rule 3 - Blocking] Acceptance count of the Target text.** My first GREEN had "Email (saved as an .eml copy)" in a comment and in the constant, which gives a count of 2 where the criterion requires 1. The comment now names the constant (`52e2cbe`).

**5. [Minor] Tests outside the file list.** The CompositionRoot registration test is in `ItemPageEmailDropTests` (the plan's file list), not in `CompositionRootTests`. `CompositionRootTests` still runs in the Task 1 filter and builds the item page through the factory.

---

**Total deviations:** 2 auto-fixed (1 blocking test assertion, 1 missing critical) plus 3 minor or plan-inconsistency notes.
**Impact on plan:** none on scope. Every acceptance criterion holds.

## Issues Encountered

- **Analyzers on the test fake.** CA2201 rejected `throw new COMException(...)`. The fake now fails through `Marshal.ThrowExceptionForHR`, which is what a real COM call does. CA2020 required a `checked((nuint)size)` cast, and CA1861 required `static readonly` arrays.
- **A test bug in my first RED run.** Ordinal sorting puts `...-2.eml` before `....eml`. I fixed the expected order; the code was right.
- **The worktree guard blocks some multi-command Bash lines** (heredocs, `git -C`). I split them into plain commands. The plan start time and ledger base are recorded in this SUMMARY instead of the git dir.
- **No flaky WPF tests.** `verify.ps1` passed on the first run: 1734 passed, 2 ignored, VERIFY PASSED. A parallel executor (05-18) shared the machine.

## TDD Gate Compliance

- **Task 1 RED (`45342d1`).** It contains the tests, `FakeDataObject` and a compile skeleton (OleInterop, the DropResult types, the ctor parameter and the wiring). `DropReader.cs` was held back at its HEAD version for the run. The 3 target tests failed on the planned behaviour:
  - "expected Acceptable, actual Rejectable" (the reader);
  - "The link dialog is not open." twice (the page).

  The CompositionRoot registration row passed in RED because the registration is part of the wiring skeleton.
- **Task 1 GREEN (`e0c68eb`):** 82/82 on the Task 1 filter. REFACTOR `52e2cbe` changes a comment only.
- **Task 2 RED (`81b3137`).** The Task 1 action already built most edges (rule order, NotSingle, the caps, D-21, 5a), so 34 of 35 rows passed on Task 1 code. Those are characterisation tests.
  - I checked them with two reader mutants together: no NotSingle, and no temp-folder rule. They were caught by 6 targeted failures (two several-mails rows, three temp-file reader rows, the temp `.eml` page row). I then restored the committed file.
  - The genuine RED row was `TheLinksControl_ShowsTheWaitCursor_WhileTheMailIsRead`. It failed on "expected Cursors.Wait, actual null".
- **Task 2 GREEN (`f293bc3`):** 96/96 on the Task 2 filter, then `verify.ps1` VERIFY PASSED.
- **RED-evidence classifier:** not run. MSTest console output (Italian locale) is not a supported format, and a JUnit logger would need a NuGet install, which is excluded. As in 05-09, 05-12 and 05-16, I checked by hand that each target test ran and failed on its planned assertion.

## Known Stubs

None.

## Threat Flags

No new surface beyond the plan's threat model:
- **T-5-35:** the cap is checked from `Stat` or `GlobalSize` before copying out; several mails are refused before any read; the wait cursor is shown; the conversion runs on a worker.
- **T-5-36:** the copy is made in memory; the bytes are held only until Confirm; Cancel writes nothing; the write is atomic.
- **T-5-37:** only `.msg`/`.eml` names count as mail, and the D-21 rule applies.
- **T-5-38:** media and COM objects are released in `finally`, and the format id is compared as a `short`.
- **T-5-SC:** no package was added.

One thing to note: the D-21 check compares against `Path.GetTempPath()` as text. A temp path written in 8.3 short form (`C:\Users\LONGNA~1\...`) by the drag source, while `GetTempPath` returns the long form (or the other way round), would not match. The file would then become a plain file LINK, which was the behaviour before D-21. This is not a security issue.

## User Setup Required

None. The logger run is an optional UAT item (see "Logger instructions").

## Next Phase Readiness

- ROADMAP Phase 5 success criterion 2 is met in code for emails, proven on fixtures: a dropped Outlook email is saved as an `.eml` copy under `Files\<YYYY>\<MM>\` with a path relative to the Data Path, and cancelling leaves no copy. The real classic-Outlook drag is UNVERIFIED (D-11(1)).
- **Plan 05-18 (same wave):**
  - Created `.eml` copies join `_createdFiles`, so Discard deletes them.
  - The email Confirm is asynchronous: `ItemPageViewModel.PendingEmailCopies` is a `Task` that completes when every confirmed copy has been written and linked, or has failed with its notice, and it never faults. The close path should await it before evaluating `HasChanges`, the same way it waits for New document.
  - Without that wait, the disposed-page safety net still removes the file and tells the USER.
- **Open concern (D-24, for verification).** If the USER undoes an email "Add LINK" and then saves, the `.eml` stays on disk, unlinked. `TrySave` empties `CreatedFiles` without deleting unreferenced files. D-24 accepts this ("an undone Add leaves an orphan until then"), but after a Save the orphan is permanent. A Save-time cleanup of created files the saved draft no longer references would close it. That choice belongs with 05-18 or a follow-up.
- Open for the USER: the five write-back items above.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-26*

## Self-Check: PASSED

- Created files exist: `OleInterop.cs`, `FakeDataObject.cs`, `ItemPageEmailDropTests.cs`, `DropReaderEmailTests.cs`, `drop-format-logger.ps1`.
- Commits `45342d1`, `e0c68eb`, `52e2cbe`, `81b3137`, `f293bc3` and `6be1b4d` are on HEAD (`git rev-list --count 6f778af..HEAD` = 6 before this SUMMARY).
- Task 1 acceptance: both files exist; the Target text in the Drop partial: 1; `ManagedFileKind.Email`: 1; `IEmailConverter` in CompositionRoot.cs: 2; filter 82/82.
- Task 2 acceptance: `GetTempPath` in DropReader.cs: 1; `.url` in DropReaderEmailTests.cs: 2; the Chromium format name: 1; filter 96/96; `verify.ps1` VERIFY PASSED (1734 passed, 2 ignored).
- Task 3 acceptance: the script exists; `LOGGER SELFTEST PASSED` in it: 1; `-SelfTest` printed LOGGER SELFTEST PASSED (exit 0); this SUMMARY states that the real classic-Outlook drag is UNVERIFIED on this machine.
