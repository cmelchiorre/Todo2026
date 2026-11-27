---
phase: 05-links-windows-integration
fixed_at: 2026-11-27T12:30:00Z
review_path: .planning/phases/05-links-windows-integration/05-REVIEW.md
iteration: 1
findings_in_scope: 8
fixed: 8
skipped: 0
status: all_fixed
---

# Phase 5: Code Review Fix Report

**Fixed at:** 2026-11-27
**Source review:** .planning/phases/05-links-windows-integration/05-REVIEW.md
**Iteration:** 1
**Scope:** CR-01, CR-02, WR-01 to WR-06, as the coordinator chose. WR-07 (a spec gap for the USER) and every IN-* finding were out of scope and were not touched.
**Where the work ran:** the main checkout, on branch `main`, with no worktree. Nothing under `.specs/` was edited.

**Summary:**
- Findings in scope: 8
- Fixed: 8
- Skipped: 0
- Not started: none. The USER's stop request arrived after the last finding (WR-06) was already committed.

## Verification

- After each fix: the build passed with 0 warnings, and the test classes it touched passed.
- One full `scripts/verify.ps1` ran after all 8 commits. The build passed. Tests: **1788 passed, 1 failed, 2 skipped** (1791 in total). The one failure was `ItemPageRemoveLinkTests.TheThreeChoiceDialog_FocusesRemoveLinkOnly_AndEscCancels` ("Esc completed the dialog": a real-keyboard-focus test). No fix touched the Remove-link dialog or its view. I started the allowed single rerun, then stopped it when the USER's stop request arrived ("do NOT run verify.ps1"), so it has no result. **The final verify result is therefore still open:** whether this was a flake is not confirmed. Run `scripts/verify.ps1` again on an idle desktop.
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

## New user-visible text

- WR-06: **"The target is too long (at most 2048 characters)."** (link dialog validation message).
- WR-04, not a UI text but visible in the .eml copy: a recipient without an internet address appears as `"<Display Name>": ;`.

## Out of scope (untouched)

WR-07 (a spec gap that needs a decision by the USER), and IN-01 to IN-08.

---

_Fixed: 2026-11-27_
_Fixer: Claude (gsd-code-fixer)_
_Iteration: 1_
