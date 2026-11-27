---
phase: 05-links-windows-integration
fixed_at: 2026-11-27T13:36:30Z
review_path: .planning/phases/05-links-windows-integration/05-REVIEW.md
iteration: 2
findings_in_scope: 10
fixed: 10
skipped: 0
status: all_fixed
---

# Phase 5: Code Review Fix Report

**Fixed at:** 2026-11-27 (iteration 1), 2026-11-27 (iteration 2)
**Source review:** .planning/phases/05-links-windows-integration/05-REVIEW.md
**Iteration:** 2
**Scope:** Iteration 1: CR-01, CR-02, WR-01 to WR-06, as the coordinator chose. Iteration 2: WR-07 (with the architect's decision, taken under the USER's standing autonomy mandate; the spec text is still to be confirmed by the USER) and IN-05.
**Where the work ran:** the main checkout, on branch `main`, with no worktree, in both iterations. Nothing under `.specs/` was edited.

**Summary:**
- Findings in scope: 10 (8 in iteration 1, 2 in iteration 2)
- Fixed: 10
- Skipped: 0
- Not started: none.

## Verification

- **Iteration 2 (final):** after each fix the build passed with 0 warnings and the touched test classes passed. Then one full `scripts/verify.ps1` in the main checkout: the build passed (0 warnings, 0 errors), tests **1820 passed, 0 failed, 2 skipped** (1822 in total), `VERIFY PASSED`. This also settles the open question of iteration 1: the Remove-link focus test passed this time, so its failure then was a flake.
- Iteration 2 test-first: the WR-07 page and BACKLOG tests failed against the old code (5 failed and the Delete ITEM test hung on the managed-files dialog, which the old code opened; the test now asserts before it awaits). The WR-07 Core tests did not compile against the old code (the API did not exist). The three IN-05 behaviour tests failed with only `ManagedFileStore.IsFolder` added and not yet used; the `IsFolder` test itself was written with the method, so it was not seen failing.
- Iteration 1: after each fix, the build passed with 0 warnings, and the test classes it touched passed.
- Iteration 1: one full `scripts/verify.ps1` ran after all 8 commits. The build passed. Tests: **1788 passed, 1 failed, 2 skipped** (1791 in total). The one failure was `ItemPageRemoveLinkTests.TheThreeChoiceDialog_FocusesRemoveLinkOnly_AndEscCancels` ("Esc completed the dialog": a real-keyboard-focus test). No fix touched the Remove-link dialog or its view. I started the allowed single rerun, then stopped it when the USER's stop request arrived ("do NOT run verify.ps1"), so it has no result. **The final verify result is therefore still open:** whether this was a flake is not confirmed. Run `scripts/verify.ps1` again on an idle desktop.
- Test-first: CR-01 (the real-machine test), CR-02, WR-01, WR-02, WR-03, WR-04 (the converter test) and WR-06 (the dialog test) were each seen to fail against the old code before the fix. Exceptions are noted under each finding below.

## Fixed Issues

### CR-01: A mailto LINK did not open when the default mail app is a packaged app

**Status:** fixed. **Commit:** d8eecff
**Files modified:** `src/Todo2026.App/Services/Links/FileAssociation.cs`, `tests/Todo2026.Tests/ShellFileAssociationTests.cs` (new file)
**Applied fix:** A handler now counts if Windows reports either a classic executable (`ASSOCSTR_EXECUTABLE`) or an app name (`ASSOCSTR_FRIENDLYAPPNAME`). Every query keeps `ASSOCF_INIT_IGNOREUNKNOWN`, and a scheme (text without a leading dot) is asked with `ASSOCF_IS_PROTOCOL`. A query seam (a public constructor that takes a delegate) makes the rule testable. DI still builds the parameterless constructor.
**Probe on this machine:** for mailto, `EXECUTABLE` = 0x80070483 and `FRIENDLYAPPNAME` = "Outlook". An unknown extension or scheme gets 0x80070483 for both, so it still means "no application".
**Deviation:** `ASSOCSTR_APPID` is deliberately not used. It returns a ProgId even for `.lnk` ("lnkfile"), which would change the IN-04 behaviour, and IN-04 is out of scope.
**Tests added:** 6. Four use the seam: packaged app name accepted, executable accepted, no answer or a throwing query means no handler, the flags. Two ask the real Windows query: an unknown type or scheme has no handler, and a packaged mailto default (UserChoice "AppX...") has one. The last test reports Inconclusive on machines without a packaged default.
**Manual UAT suggested:** open a mailto LINK on a machine whose default mail app is the new Outlook.

### CR-02: Editing the target of a LINK to a newly created file deleted that file at Save

**Status:** fixed. **Commit:** 8f0a144
**Files modified:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs`, `ItemPageViewModel.Close.cs` and `ItemPageViewModel.cs` (comments only in the last two), `tests/Todo2026.Tests/ItemPageNewDocumentTests.cs`, `tests/Todo2026.Tests/ItemPageEmailDropTests.cs`
**Applied fix (the architect's decision):** If Edit LINK gives a LINK a new target that no longer names the managed file of its old target, that file goes into `_keptCreatedFiles`, exactly as "Remove link only" does. Neither Save nor a leave without changes deletes it. Discard still deletes the page's created files along with the draft. An edit that still names the same file (another caption, or another spelling of the same path) changes nothing.
**Tests added:** 4. A New document whose target is edited is kept at Save. It is also kept on a leave without changes. Editing only the caption leaves it a created file, which Discard removes. An email copy whose target is edited is kept at Save and on leave.
**Spec follow-up (for later, with the USER):** record the rule under Create FILE and add LINK and Edit LINK.

### WR-01: The device-path check could be bypassed with mixed separators

**Status:** fixed. **Commit:** 2f4371d
**Files modified:** `src/Todo2026.Core/Links/TargetClassifier.cs`, `tests/Todo2026.Tests/TargetClassifierTests.cs`
**Applied fix:** The literal prefix list was replaced by a check on the shape of the text. Positions 0 and 3 must be separators, and positions 1 and 2 must be either `sep` + `?`/`.` or `??`. Either separator counts, in any mix. A text whose `Path.GetFullPath` result is a device path is refused too.
**Tests added:** 10 new rows, all refused with `NotAFullPath`: `\/?\`, `/\?\`, `//?\`, `\\?/`, `\/.\`, `/\.\`, `//.\`, `\??/`, `/??\`, `/??/`. All 10 failed before the fix. .NET also treats `\??/` and `/??/` as device paths.
**Note:** while probing I found that `file:////?/C:/x` is classified as LocalPath `//`, because Uri mangles it. That happened before this fix too, and it is not a device-path bypass. I did not change it.

### WR-02: The list of file types that run code missed high-risk types

**Status:** fixed. **Commit:** daa0de2
**Files modified:** `src/Todo2026.Core/Links/ExecutableTypes.cs`, `tests/Todo2026.Tests/ExecutableTypesTests.cs`
**Applied fix:** Added every type the review names: .py .pyc .pyo .pyw .pyz .pyzw .pl .cer .crt .der .iso .vhd .vhdx .img .mdb .mde .mda .mdt .mdw .mdz .msu .cab .wsb .appcontent-ms .grp .hpj .htc .mcf .printerexport .webpnp .rdp .one. I also added the remaining Outlook Level-1 types: .asp .aspx .asx .bgi .cnt .mad .maf .mag .mam .maq .mar .mas .mat .mau .mav .maw .osd .pcd .psdm1 .pssc .udl. `.tmp` and `.pst` are left out on purpose, because they are data files and a prompt on them would teach the USER to click through. The `[ASSUMED]` note is updated.
**Tests added:** 1 (`TheWr02Types_RunCode`).
**Spec:** system-use-cases Open LINK 3d gives only examples ("for example ..."), so the spec needs no change.

### WR-03: A dragged .msg was copied into memory before the 100 MB cap was checked

**Status:** fixed. **Commit:** a1124a3
**Files modified:** `src/Todo2026.App/Services/Drops/OleInterop.cs`, `tests/Todo2026.Tests/DropReaderEmailTests.cs`, `tests/Todo2026.Tests/Support/FakeDataObject.cs`
**Applied fix:** `StorageToBytes` first adds up the declared sizes of every stream in the storage tree (`EnumElements`, child storages opened read-only and share-exclusive). This reads only the directory, never stream data. A storage above the cap returns null (TooLarge) before `CopyTo`. Bounds: depth 64 (deeper means unreadable) and 100,000 elements (more means too large). The size check after the copy is kept as a backstop. `IStorage.OpenStorage` and `EnumElements` are now typed, and `IEnumSTATSTG` is declared.
**Tests added:** 4. An oversized IStorage is refused while less than 4 MB of its backing store is read; before the fix it read 105,689,089 bytes. Three rows check that the rtf, attachment and nested fixtures still copy as the same message. The fake gains an oversized-storage medium over a counting `ILockBytes`.
**Manual UAT suggested:** drag a real mail from classic Outlook. The walk opens Outlook's sub-storages, which the fake cannot fully imitate.

### WR-04: One non-SMTP sender or recipient address failed the whole .msg conversion

**Status:** fixed. **Commit:** ad67511
**Files modified:** `src/Todo2026.App/Services/Email/EmailConverter.cs`, `tests/Todo2026.Tests/EmailConverterTests.cs`
**Applied fix:** Two new helpers, `MsgEmailConverter.MailboxOf` and `RecipientOf`, are public like `BodyHtmlOf`. Only an address of the form local@domain is kept as an address.
- A recipient without one keeps its display name as an **empty RFC 5322 group** (`"Wilson, Chris": ;`). With no display name it is left out.
- A sender without one leaves the copy without a From, which was already the rule.
- The DN is never written.
**Deviation from the review's suggestion (`new MailboxAddress(name, "")`):** MimeKit writes that as `"Name" <>`, which does not parse back, so the name would be lost. I probed this. The empty group is the valid standard form of "a name without an address", and it does parse back. I also found that MimeKit accepts a DN without spaces as a domain-less address, so the local@domain check is needed.
**Tests added:** 10 test cases. The fixture with its SMTP-address streams removed using OpenMcdf in memory: it failed with "The message format cannot be converted." before the fix and converts after it. Plus rows for `MailboxOf` and `RecipientOf`.

### WR-05: Detecting temporary mail files depended on how %TEMP% was spelled

**Status:** fixed. **Commit:** 52cdb65
**Files modified:** `src/Todo2026.App/Services/Drops/DropReader.cs`, `tests/Todo2026.Tests/DropReaderEmailTests.cs`
**Applied fix:** Three folders now count as temporary:
- the USER's temp folder;
- `%LOCALAPPDATA%\Packages\` (the virtualised temp folders of packaged mail clients such as the new Outlook);
- `%LOCALAPPDATA%\Microsoft\Windows\INetCache\Content.Outlook\` (classic Outlook's secure temp folder).

At the drop, both the text paths and the real paths (`FinalPath`: junctions and subst drives followed) are compared. The drag feedback stays text-only, so there is no disk access on DragOver. A file from these folders is named after its real file. New public method `DropReader.IsTemporaryMailLocation`, kept public for the tests.
**Finding partly not reproduced:** the 8.3 short-name case does not happen on .NET 10, because `Path.GetFullPath` expands the short names of existing paths. I checked this: the new short-path test also passes against the old code. It is kept as a regression guard, and the code comment says so. The new folder rule failed before the fix, because the method did not exist and the behaviour was missing.
**Behaviour change:** any .eml or .msg dropped from `%LOCALAPPDATA%\Packages\...` is now copied, not linked where it is.
**Tests added:** 2.
**Spec follow-up (for later, with the USER):** the review asks for the temp-folder rule (D-21) to be recorded in the spec. The specs do not mention it today.

### WR-06: The link dialog accepted targets that Save then refused

**Status:** fixed. **Commit:** d48d951
**Files modified:** `src/Todo2026.Core/Links/LinkRules.cs`, `src/Todo2026.Core/Contents/ContentsXaml.cs`, `tests/Todo2026.Tests/LinkRulesTests.cs`, `tests/Todo2026.Tests/LinkDialogViewModelTests.cs`
**Applied fix (the architect's decision):** New `LinkRules.MaxTargetLength = 2048` and `LinkRules.TargetTooLong`. `DialogMessage` refuses a trimmed target longer than 2048 characters. This check runs after the required-field check and before the D-02 hint. The text appears in the dialog's usual `LinkDialog.Message` line, and Confirm is disabled. `ContentsXaml` now takes its NavigateUri limit from the same constant. The rule covers the Links list (Add and Edit LINK) and the Contents link dialog. A read-only target (a drop) is not validated, as before.
**Tests added:** 2. One tests the rule with 2048 accepted and 2049 refused; the other tests the dialog message and the disabled Confirm.

### WR-07: Deleting managed files ignored references from the Contents and from other ITEMs

**Status:** fixed: requires human verification (a logic rule, and its spec text still needs the USER's confirmation). **Commit:** 2546b20
**Files modified:** `src/Todo2026.Core/Links/ManagedFileReferences.cs` (new file), `src/Todo2026.Core/Contents/ContentsXaml.cs`, `src/Todo2026.Core/Backlog/ItemEditService.cs`, `src/Todo2026.Core/Backlog/BacklogService.cs`, `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs`, `ItemPageViewModel.cs`, `ItemPageViewModel.Close.cs`, `BacklogPageViewModel.cs`, `tests/Todo2026.Tests/ManagedFileReferencesTests.cs` (new file), `tests/Todo2026.Tests/ManagedFileSharedReferenceTests.cs` (new file)
**The rule (architect's decision):** a managed LINK file is never deleted from disk while something still references it. These count as references, compared on the managed-file key (`ManagedPath.Normalize` / `KeyComparer`, so every spelling of the same file counts):
- a LINK of any other stored ITEM, whether it is in the BACKLOG or the ARCHIVE;
- an embedded link (Hyperlink NavigateUri) in the stored Contents of any other ITEM;
- for the ITEM on the ITEM PAGE: another LINK of its draft, or an embedded link in its draft Contents.

When Delete ITEM deletes an ITEM, that ITEM's own LINKs and Contents do not count.
**Applied fix:**
- **The query, in one place:** `Core.Links.ManagedFileReferences`, a pure class with no store or disk access.
  - `ReferencedIn(linkTargets, contents, keys)` checks one ITEM. `ReferencedByOtherItems(items, excludedId, keys)` checks every ITEM except one.
  - The embedded links come from the new `ContentsXaml.LinkTargets`. It is an XmlReader walk like `ToPlainText`: it collects every NavigateUri, whatever the whitelist would say, and returns null when the Contents cannot be read.
  - **Fail-safe:** Contents that cannot be read are searched for the file name instead (ignoring case, as typed or XML-escaped), so a file is never deleted on uncertainty.
- **Store access** goes through the existing services, so no DI change was needed:
  - `ItemEditService.ManagedFilesReferencedByOtherItems(id, keys)` for the ITEM PAGE.
  - `BacklogService.ManagedFilesToDeleteWith(id)` for Delete ITEM.
  - Both read `ItemRepository.GetAll()`, and only when a managed file is about to be offered for deletion or deleted.
- **Remove LINK:** `IsUsedByAnotherLink` is replaced by two checks:
  - `IsManagedFileReferencedElsewhere`: the draft's other LINKs, the draft Contents, and the other ITEMs.
  - `IsReferencedByDraft`: the re-check inside the edit step.

  A referenced file gets the existing two-choice "Remove link?" dialog, and nothing is staged. The typed Contents are synced into the draft before the check (`SyncContents`, then `FlushTextEdit`, the same order as Save).
- **Save ITEM:** a staged file, or an unlinked created file, is deleted only when none of these references it: the saved LINKs, the saved Contents, the other ITEMs. The candidate list is de-duplicated by key.
- **Leave without changes and window close:** `UnlinkedCreatedFiles` / `HasUnlinkedCreatedFiles` now count the draft Contents too. The store is not read there, because no other ITEM can reference a file created during this page session.
- **Discard:** unchanged.
- **Delete ITEM:** the managed-files dialog lists, and "Delete ITEM and files" deletes, only the files that no other ITEM references. An ITEM left with none is deleted through the plain flow (3a.1), with no second dialog. The list is not re-checked at the moment of deletion, because nothing can change while the dialog is open.
- **When the store cannot be read** on the ITEM PAGE, every candidate counts as referenced: no three-choice dialog is offered and nothing is deleted at Save. This is silent. Delete ITEM keeps its existing handling: a read failure shows "The ITEM could not be deleted", and nothing changes.

**Tests added:** 27 test cases in two new classes.
- `ManagedFileReferencesTests` (18): `LinkTargets` lists NavigateUri values, is empty without a link, and is null for unreadable Contents. `ReferencedIn` matches any spelling in a LINK or in the Contents, ignores mere text mentions in readable Contents, and falls back to the file name in unreadable Contents. `ReferencedByOtherItems` counts archived ITEMs and skips the excluded ITEM.
- `ManagedFileSharedReferenceTests` (9):
  - Remove LINK gets the two-choice dialog when the file is referenced by the draft Contents, by a LINK of an archived ITEM, or by another ITEM's Contents.
  - Save keeps a staged file that the saved Contents or another ITEM references, and still deletes one that nothing references.
  - Delete ITEM opens no files dialog when the only file is shared, and lists and deletes only the unshared file.

**Deviation / open points:**
- An absolute path (for example `C:\Data\Files\2026\11\a.eml`, or a `file:///` URI) that points into the managed folder is not counted as a reference. It is not a managed-file key, as the decision scopes it, and `TargetClassifier` treats it as the USER's own local path. If the USER wants such paths counted too, the check would have to resolve them against the Data Path.
- A plain-text mention of the file name in readable Contents is not a reference. Only embedded links count.

**Spec follow-up (proposals only, for the USER to confirm; nothing under `.specs/` was edited):**
- *Remove LINK from ITEM*, new alternate flow **2a.0**: "2a.0. The LINK references a managed LINK file that is still referenced elsewhere: by another LINK or an embedded link in the Contents of the ITEM PAGE's draft, or by a LINK or an embedded link in the Contents of any other ITEM (BACKLOG or ARCHIVE). The SYSTEM presents the two-choice confirmation of step 3 (*Remove link*, *Cancel*), and no file is marked for deletion."
- *Save ITEM*, step **3** reworded: "3. The SYSTEM deletes from disk the managed LINK files staged for deletion (see *Remove LINK from ITEM*), except any file that is still referenced, after the save, by a LINK or an embedded link in the Contents of this ITEM or of any other ITEM; such a file stays on disk and is no longer staged."
- *Delete or Archive ITEM*, **Additional Information**, a new bullet after "The managed files of an ITEM are those referenced by its LINKs…": "A managed file that is also referenced by a LINK or an embedded link in the Contents of any other ITEM (BACKLOG or ARCHIVE) is not one of the ITEM's managed files for this use case: it is neither listed nor deleted. If no managed file remains, the ITEM is deleted as in 3a.1, with no further dialog."
- Possibly also §3 "Managed LINK files": "A managed LINK file is never deleted from disk while a LINK, or an embedded link in the Contents of an ITEM, still references it."

### IN-05: A managed folder target was reported as deleted when it was not

**Status:** fixed. **Commit:** 447cba5
**Files modified:** `src/Todo2026.App/Services/Links/ManagedFileStore.cs`, `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs`, `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs`, `tests/Todo2026.Tests/ManagedFileStoreTests.cs`, `tests/Todo2026.Tests/BacklogDeleteFilesTests.cs`, `tests/Todo2026.Tests/ItemPageRemoveLinkTests.cs`
**Option chosen:** leave folders out of the deletion lists. This was the simpler option, and it needs no new text. `ManagedPath.ManagedFilesOf` stays pure and has no disk access. Instead, the new `ManagedFileStore.IsFolder(relativeTarget)` checks the disk: the target must resolve inside `Files\` and `Directory.Exists`.
**Applied fix:**
- Delete ITEM filters folders out of the listed managed files. An ITEM whose only managed target is a folder is deleted through the plain flow, and the folder stays.
- Remove LINK on a folder target shows the ordinary two-choice confirmation and stages nothing.

As a result, no Save and no "Delete ITEM and files" ever silently "deletes" a folder. `DeleteFiles` is unchanged: a folder can no longer reach it, except in a race where a file is replaced by a folder, and it still skips that without a report.
**Behaviour note:** a target that names a folder which does not exist (yet) is still treated as a file. Deleting it is a no-op ("already gone"), as before.
**Tests added:** 4. `IsFolder` is true only for an existing folder inside `Files\`. Delete ITEM with only a folder target opens no second dialog. Delete ITEM lists only the file next to a folder target. Remove LINK of a folder target shows the two-choice dialog.

## New user-visible text

- WR-06: **"The target is too long (at most 2048 characters)."** (link dialog validation message).
- WR-04, not a UI text but visible in the .eml copy: a recipient without an internet address appears as `"<Display Name>": ;`.
- Iteration 2 (WR-07, IN-05): no new text. Both reuse the existing two-choice "Remove link?" confirmation and the existing Delete ITEM dialogs.

## Out of scope (untouched)

IN-01 to IN-04, and IN-06 to IN-08.

---

_Fixed: 2026-11-27_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 2_
