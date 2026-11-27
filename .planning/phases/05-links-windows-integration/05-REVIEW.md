---
phase: 05-links-windows-integration
reviewed: 2026-11-27T10:47:26Z
depth: standard
files_reviewed: 57
files_reviewed_list:
  - Directory.Packages.props
  - scripts/drop-format-logger.ps1
  - scripts/publish.ps1
  - src/Todo2026.App/CompositionRoot.cs
  - src/Todo2026.App/Resources/Icons.README.md
  - src/Todo2026.App/Resources/Styles/Buttons.xaml
  - src/Todo2026.App/Resources/Tokens/Icons.xaml
  - src/Todo2026.App/Resources/Tokens/Tokens.xaml
  - src/Todo2026.App/Services/ContentsLinks.cs
  - src/Todo2026.App/Services/Drops/DropReader.cs
  - src/Todo2026.App/Services/Drops/DropResult.cs
  - src/Todo2026.App/Services/Drops/OleInterop.cs
  - src/Todo2026.App/Services/Email/EmailConverter.cs
  - src/Todo2026.App/Services/Links/DocxWriter.cs
  - src/Todo2026.App/Services/Links/FileAssociation.cs
  - src/Todo2026.App/Services/Links/FinalPath.cs
  - src/Todo2026.App/Services/Links/ManagedFileStore.cs
  - src/Todo2026.App/Services/Links/TargetLauncher.cs
  - src/Todo2026.App/Services/Links/TargetOpener.cs
  - src/Todo2026.App/Todo2026.App.csproj
  - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/ConfirmationDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/DeleteItemFilesDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/RemoveLinkDialogViewModel.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.NewDocument.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
  - src/Todo2026.App/ViewModels/LinkRowViewModel.cs
  - src/Todo2026.App/Views/ContentsEditorView.xaml.cs
  - src/Todo2026.App/Views/DialogOverlay.xaml
  - src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml.cs
  - src/Todo2026.App/Views/Dialogs/DeleteItemFilesDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/DeleteItemFilesDialogView.xaml.cs
  - src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/RemoveLinkDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/RemoveLinkDialogView.xaml.cs
  - src/Todo2026.App/Views/ItemPageView.xaml
  - src/Todo2026.App/Views/LinksView.xaml
  - src/Todo2026.App/Views/LinksView.xaml.cs
  - src/Todo2026.App/Views/MainWindow.xaml.cs
  - src/Todo2026.App/Views/Reorder/LinkReorderController.cs
  - src/Todo2026.Core/Actions/ActionRegistry.cs
  - src/Todo2026.Core/Backlog/BacklogService.cs
  - src/Todo2026.Core/Backlog/ItemDraft.cs
  - src/Todo2026.Core/Backlog/ItemEditService.cs
  - src/Todo2026.Core/Contents/ContentsXaml.cs
  - src/Todo2026.Core/Links/ExecutableTypes.cs
  - src/Todo2026.Core/Links/LinkKinds.cs
  - src/Todo2026.Core/Links/LinkList.cs
  - src/Todo2026.Core/Links/LinkRules.cs
  - src/Todo2026.Core/Links/ManagedPath.cs
  - src/Todo2026.Core/Links/StagedDeletions.cs
  - src/Todo2026.Core/Links/TargetClassifier.cs
findings:
  critical: 2
  warning: 7
  info: 8
  total: 17
  necessity: 1
status: issues_found
---

# Phase 5: Code Review Report

**Reviewed:** 2026-11-27T10:47:26Z
**Depth:** standard
**Files Reviewed:** 57
**Status:** issues_found

## Summary

I reviewed the Phase 5 LINK surface: target classification and the safe opener, managed-file storage (create, stage, delete, discard), OLE drop reading, .msg to .eml conversion, the Links control and its dialogs, and the page-close and pending-operation logic. Test code, `scripts/smoke-phase1.ps1` and the generated `THIRD-PARTY-LICENSES.txt` were excluded as instructed.

The core containment logic holds up. `ManagedPath.TryResolve`, the final-path re-checks and the atomic `.tmp`-then-move creation are careful, and the page-close wait for in-flight operations is correct for every disposal path that exists today. Some of the defects below were confirmed with small .NET 10 probes on this machine, not just inferred from the code:

- **The mailto check gives a false negative.** `AssocQueryString(ASSOCSTR_EXECUTABLE, "mailto")` returns `0x80070483` (no association) here, even though the user's mailto handler is the packaged new Outlook (`UrlAssociations\mailto\UserChoice` = `AppX...`, and `ASSOCSTR_FRIENDLYAPPNAME` returns "Outlook"). So every mailto LINK fails to open on this machine.
- **The device-path check can be bypassed.** With mixed separators (`\/?\C:\...`), `IsPathFullyQualified` is true and `GetFullPath` returns a `\\?\` path, but the text never matches `DevicePrefixes`.
- **MimeKit refuses non-SMTP addresses.** `new MailboxAddress(name, "/O=EXCHANGELABS/...")` throws `ParseException`, and the converter does not guard against it.
- **`.rdp` and `.py` have handlers but no prompt.** Both have registered handlers here (`mstsc.exe`, and an editor for `.py`), and neither is in `ExecutableTypes`.

The most serious data-integrity issue: if the USER changes the target of a LINK to a file created on the page, the next Save permanently deletes that file without asking. This includes a Word note the USER has already written in.

There is one spec gap that needs a decision before it can be fixed (WR-07). The specs define an ITEM's managed files only by its own LINKs. They say nothing about the same file being referenced from the Contents or from another ITEM. Per CLAUDE.md, this should be raised as a decision request with a spec diff, not settled in code.

## Narrative Findings (AI reviewer)

## Critical Issues

### CR-01: Opening a mailto LINK fails when the default mail handler is a packaged app (new Outlook, Mail)

**File:** `src/Todo2026.App/Services/Links/FileAssociation.cs:22-46`, `src/Todo2026.App/Services/Links/TargetOpener.cs:94-102`
**Issue:** `OpenAddress` asks `HasHandler("mailto")`. That calls `AssocQueryString(ASSOCF_NOTRUNCATE | ASSOCF_INIT_IGNOREUNKNOWN, ASSOCSTR_EXECUTABLE, "mailto")`. A protocol whose UserChoice ProgId is a packaged app (`AppX...`) has no classic `shell\open\command` executable, so the query returns `HRESULT_FROM_WIN32(ERROR_NO_ASSOCIATION)` even though the shell would launch the handler.

I verified this on the development machine. `HKCU\...\UrlAssociations\mailto\UserChoice` ProgId is `AppXbx2ce4vcxjdhff3d1ms66qqzk12zn827`. `ASSOCSTR_EXECUTABLE` returns `0x80070483` both with and without `ASSOCF_IS_PROTOCOL`, while `ASSOCSTR_FRIENDLYAPPNAME` returns `Outlook`.

As a result, every mailto LINK, and every mailto embedded link, shows "No application is set up for mailto addresses." The spec requires mailto addresses to open (Open LINK; D-01). The new Outlook is the Windows 11 default, so this is the common case, not an edge case. The same query is used for file extensions, so file types whose default is a packaged app that uses `DelegateExecute` can be refused in the same way.
**Fix:** Do not use "has a classic executable" as the test for "has a handler". Ask for the effective default instead, and fall back to the friendly name or AppId for packaged handlers:
```csharp
// Protocols: IApplicationAssociationRegistration.QueryCurrentDefault(scheme, AT_URLPROTOCOL, AL_EFFECTIVE)
// or, minimally, accept either string:
var ok = Query(AssocStrExecutable) || Query(AssocStrAppId /* 20 */) || Query(AssocStrFriendlyAppName /* 4 */);
// with ASSOCF_IS_PROTOCOL (0x1000) when the argument has no leading '.'
```
Keep `ASSOCF_INIT_IGNOREUNKNOWN` so that an unknown type still reports no association. Add a test with a fake `IFileAssociation`, and add a manual UAT step that opens a mailto LINK on a machine whose default mail app is the new Outlook.

### CR-02: Editing the target of a LINK to a newly created file silently and permanently deletes that file at Save

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.cs:154-163`, `src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs:94-100`, `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs:46-65`
**Issue:** `TrySave` deletes every file in `_createdFiles` that no saved LINK references and that is not in `_keptCreatedFiles`. This rule is meant for a created file whose "Add LINK" was undone. It also catches an Edit LINK that changes the target of a created note or email copy: the file stops being referenced, `EditLinkRowAsync` never adds it to `_keptCreatedFiles`, and the next Save (or the Save choice of the close dialog) runs `File.Delete` on it.

The USER is never told. A notice appears only if the deletion fails. Consider "New document": Word opens the file, the USER writes in it and saves it, then edits the LINK target (for example to point at a copy they moved), then saves the ITEM. Their document is gone, with no Recycle Bin. This is user-authored data deleted without any confirmation. The spec allows managed-file deletion only through an explicit choice: "Delete file and remove link", "Delete ITEM and files", or Discard.
**Fix:** In `EditLinkRowAsync`, when the old target is a created file and the new target no longer names it, keep the file. That matches what "Remove link only" already does:
```csharp
var oldKey = ManagedPath.Normalize(row.Target);
Edit($"Edit LINK '...'", draft => draft with { Links = draft.Links.Replace(row.Index, new LinkDraft(result.Caption, result.Target)) });
if (oldKey is not null && ManagedPath.Normalize(result.Target) is var newKey
    && !ManagedPath.KeyComparer.Equals(oldKey, newKey ?? ""))
{
    _keptCreatedFiles.Add(oldKey);
}
```
A stronger option is to limit automatic deletion to files whose only unlinking step was an undone "Add LINK". In both cases, record the rule in the specs (Create FILE and add LINK, Edit LINK).

## Warnings

### WR-01: The device-path refusal can be bypassed with mixed separators

**File:** `src/Todo2026.Core/Links/TargetClassifier.cs:32, 42-56, 106-107`
**Issue:** `HasDevicePrefix` compares against the literal strings `\\?\`, `\\.\`, `//?/`, `//./` and `\??\`. .NET treats any mix of `/` and `\` as device syntax. I probed this on .NET 10: `\/?\C:\Windows\notepad.exe` gives `IsPathFullyQualified = true` and `GetFullPath` returns `\\?\C:\Windows\notepad.exe`. The same happens for `/\.\C:\...`.

These texts are therefore classified as `LocalPath` and launched as extended or device paths, which skip normalisation. That is the exact case the STATE W1 hardening note says is refused. The executable prompt and the association check still catch the known bypasses (`.exe.`, `.exe ` and `::$DATA` fail the association query), so this is defence in depth, not a direct exploit. Still, the classifier's stated contract is false, and `LinkKinds` and the drop reader rely on it.
**Fix:** Test the shape, not the literal text, both before and after normalisation:
```csharp
private static bool IsSep(char c) => c is '\\' or '/';
private static bool HasDevicePrefix(string t) =>
    t.Length >= 4 && IsSep(t[0]) && IsSep(t[1]) && t[2] is '?' or '.' && IsSep(t[3])
    || t.Length >= 4 && IsSep(t[0]) && t[1] == '?' && t[2] == '?' && IsSep(t[3]);
```
Also refuse when `Path.GetFullPath(text)` starts with `\\?\` or `\\.\`. Add `\/?\`, `/\.\` and `\/./` cases to the classifier tests.

### WR-02: `ExecutableTypes` misses high-risk types that the comment says it covers

**File:** `src/Todo2026.Core/Links/ExecutableTypes.cs:7-23`
**Issue:** The comment says the list extends the Outlook blocked-attachment set, but several Level-1 types from that set are missing. These include `.py .pyc .pyo .pyw .pyz .pyzw .pl`, `.cer .crt .der` (certificate install), `.iso .vhd .vhdx` (mounting bypasses Mark-of-the-Web), `.mdb .mde .mda .mdt .mdw .mdz` (Access VBA), `.msu`, `.cab`, `.wsb`, `.appcontent-ms`, `.grp`, `.hpj`, `.htc`, `.mcf`, `.printerexport` and `.webpnp`. `.rdp` is missing too; it is a well-known phishing vector that maps the USER's drives to a remote host.

I checked this machine: `.rdp` maps to `mstsc.exe` and `.py` has a registered handler. On a machine with Python installed, `.py` runs `py.exe`. Any of these types therefore opens with no confirmation (Open LINK 3d, D-17).
**Fix:** Add the missing Outlook Level-1 extensions plus `.rdp`, `.img` and `.one`, and update the `[ASSUMED]` note. The list is "a prompt, never a block", so a false positive costs one click.

### WR-03: The dragged `.msg` is fully copied into process memory before the 100 MB cap is checked

**File:** `src/Todo2026.App/Services/Drops/OleInterop.cs:95-125`, `src/Todo2026.App/Services/Drops/DropReader.cs:53-54`
**Issue:** `StorageToBytes` runs `source.CopyTo(...)` into an HGLOBAL-backed docfile and only then reads `stat.cbSize`. The whole compound file is therefore already allocated in this process before `> maxBytes` returns null.

A message with very large attachments, or a hostile drag source, can make the app allocate an unbounded amount of native memory on the UI thread inside `Drop`, which can end in an out-of-memory crash. The `DropReader` comment ("refused ... before it is copied out of the drag source (T-5-35)") and the `OleInterop` header ("Every helper takes a byte cap") are not true for the storage path.
**Fix:** Estimate the size before copying. Either walk the source storage with `EnumElements`/`Stat` and sum the stream sizes, refusing above the cap, or use the `FILEDESCRIPTORW.nFileSizeHigh/Low` (`FD_FILESIZE`) of the group descriptor as a pre-check. Keep the post-copy check as a backstop.

### WR-04: One non-SMTP sender or recipient address makes the whole .msg conversion fail

**File:** `src/Todo2026.App/Services/Email/EmailConverter.cs:210-224`
**Issue:** `new MailboxAddress(name, address)` parses `address` as an addr-spec. I probed MimeKitLite 4.18.1: an Exchange legacy DN (`/O=EXCHANGELABS/OU=.../CN=...`) and an unresolved draft recipient (`john doe`) both throw `ParseException: Invalid addr-spec token`. `Guarded` turns that into "The message format cannot be converted.", so the drop fails.

MsgReader's `Sender.Email` and `Recipient.Email` fall back to `PR_*EMAIL_ADDRESS` when no SMTP property is stored, and for EX-type addresses that value is the DN. The code comment on line 208 explicitly intends to keep such messages ("the copy then has no From rather than a made-up one"). It only handles an empty address, not a non-SMTP one.
**Fix:** Build each address defensively:
```csharp
static InternetAddress? Mailbox(string? name, string? email) =>
    MailboxAddress.TryParse(email ?? "", out var parsed) && parsed is MailboxAddress mb
        ? new MailboxAddress(name ?? "", mb.Address)
        : (string.IsNullOrWhiteSpace(name) ? null : new MailboxAddress(name, ""));
```
Skip null results. Use the same helper for the sender.

### WR-05: Detecting temporary mail files depends on the exact spelling of `%TEMP%`

**File:** `src/Todo2026.App/Services/Drops/DropReader.cs:310-319`
**Issue:** `IsTemporaryMail` does an ordinal prefix compare between `Path.GetFullPath(Path.GetTempPath())` and the dropped path. `GetFullPath` never expands 8.3 names. On accounts where `TEMP` holds the short form (`C:\Users\FIRSTN~1\AppData\Local\Temp\`, which is common for long or spaced profile names), the dragged file's long path never matches. The same happens if the drag source writes into its own virtualised temp folder (`%LOCALAPPDATA%\Packages\<pfn>\...`).

In that case the mail is linked in place, as a plain file LINK into a folder the mail client cleans up, and the LINK soon points at nothing. That is the outcome D-21 was written to prevent.
**Fix:** Compare final or long paths. Resolve both sides with `FinalPath.TryGet` (or `GetLongPathName`) before comparing. Consider also matching known mail-client temp roots, and record the rule in the spec note for D-21.

### WR-06: The link dialog accepts embedded-link targets that Save will then refuse

**File:** `src/Todo2026.Core/Links/LinkRules.cs:21-34`, `src/Todo2026.Core/Contents/ContentsXaml.cs:59, 110`, `src/Todo2026.Core/Backlog/ItemEditService.cs:268-273`
**Issue:** `LinkRules.DialogMessage` places no length limit on the target. `TargetClassifier` accepts any fully qualified path, and URLs up to about 65 000 characters. The new `ContentsXaml` allowlist refuses any `NavigateUri` longer than 2048 characters, and `ItemEditService.Save` re-validates changed Contents.

So the USER can insert an embedded link with a 2100-character URL (tracking or SharePoint links reach this length). From then on every Save fails with "The ITEM could not be saved: The Contents cannot be saved: The value of 'NavigateUri' on 'Hyperlink' is not allowed." The USER gets no hint about which link is the problem.
**Fix:** Use one limit in both places. Expose `ContentsXaml.MaxNavigateUriLength` (or a shared `LinkRules.MaxTargetLength`) and make `DialogMessage` return a clear message ("The target is longer than 2048 characters.") so the dialog cannot be confirmed. Apply the same limit to Links-list targets.

### WR-07: Deleting managed files ignores references from the Contents and from other ITEMs (spec gap)

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs:84-97, 133-136`, `src/Todo2026.App/ViewModels/ItemPageViewModel.cs:170-179`, `src/Todo2026.App/ViewModels/BacklogPageViewModel.cs` (DeleteAsync), `src/Todo2026.Core/Links/ManagedPath.cs:93-112`
**Issue:** A relative `Files\...` target is accepted for any LINK and any embedded link (`TargetClassifier` returns `ManagedFile`), and the Edit dialog shows the target, so copying it elsewhere is trivial. However:
- the "still in use" test (`IsUsedByAnotherLink`, `stillReferenced`) looks only at this ITEM's LINK list;
- "Delete ITEM and files" lists and deletes every managed file of the ITEM without checking any other ITEM.

As a result, an embedded Contents link in the same ITEM, or a LINK in another ITEM, can be left pointing at a file that was permanently deleted (`File.Delete`, no Recycle Bin). The specs (system-use-cases "Delete or Archive ITEM", "Managed LINK files" in §3, "Remove LINK from ITEM" 2a) define managed files only by the ITEM's LINKs and do not cover shared references.
**Fix:** Raise this as a decision request with a spec diff (CLAUDE.md). Options:
- (a) Also count embedded links in `draft.Contents` (`ContentsXaml` can list the `NavigateUri` values) and the LINKs of every other ITEM (`ItemRepository` query) as "in use", and fall back to the two-choice dialog, or keep the file.
- (b) State in the specs that a managed file belongs to exactly one LINK, and refuse to accept a typed `Files\...` target that already exists.

## Info

### IN-01: Launch and delete use the text path, not the final path that was checked (race window)

**File:** `src/Todo2026.App/Services/Links/TargetOpener.cs:116-134`, `src/Todo2026.App/Services/Links/ManagedFileStore.cs:182-187`
**Issue:** The junction check (`IsInsideManagedFiles`) resolves the final path, but `Launch(full)` and `File.Delete(full)` then act on the original text path. If a folder on the way is swapped for a junction between the check and the action, the launch or deletion happens outside `Files\`. Exploiting this needs local write access to the Data Path, so the risk is low.
**Fix:** Return the verified final path from `IsInsideManagedFiles`, and launch or delete that path.

### IN-02: A memory-block email may be stored with trailing junk bytes

**File:** `src/Todo2026.App/Services/Drops/OleInterop.cs:193-202`
**Issue:** `HGlobalToBytes` copies `GlobalSize(h)` bytes. `GlobalSize` can be larger than the size the source requested, and the extra bytes are not guaranteed to be zero. For `EmailFormat.Eml`, `ToEml` returns those bytes unchanged, so the stored `.eml` gets the extra bytes appended.
**Fix:** Truncate to `FILEDESCRIPTORW.nFileSize` when `FD_FILESIZE` is set, or trim trailing NULs.

### IN-03: `DropResult.LocalItem.IsFolder` costs a disk access on the UI thread, but production code never reads it

**File:** `src/Todo2026.App/Services/Drops/DropReader.cs:303`, `src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs:164-167`
**Issue:** `Directory.Exists(full)` runs inside OLE `Drop` on the UI thread and can hang on a dead UNC share. The result is only asserted by tests. `DropAsync` ignores it, and `LinkKinds` deliberately decides the kind by the shape of the text.
**Fix:** Either use it (for example, append a separator to a dropped folder so its icon is right) or drop the field and the disk access.

### IN-04: `.lnk` (and `.hta` on this machine) asks for confirmation, then always fails

**File:** `src/Todo2026.Core/Links/ExecutableTypes.cs:18`, `src/Todo2026.App/Services/Links/TargetOpener.cs:129-134, 209-223`
**Issue:** `ASSOCSTR_EXECUTABLE` returns no association for `.lnk` (probed: `0x80070483`). The USER confirms "Open this file?" and then gets "No application is associated with .lnk files." A shortcut LINK can therefore never be opened. Failing closed is safe, but asking first and then failing is confusing.
**Fix:** Run the association check before the prompt. Or decide in the spec that shortcuts are not openable and refuse them in the classifier.

### IN-05: A managed *folder* target is reported as deleted when it was not

**File:** `src/Todo2026.App/Services/Links/ManagedFileStore.cs:174-177`, `src/Todo2026.Core/Links/ManagedPath.cs:54-64`
**Issue:** `ManagedPath` accepts any path under `Files\`, including folders such as `Files\2026`. The Delete ITEM dialog lists such a folder as a file. `DeleteFile` then sees `File.Exists == false`, treats it as "already gone" and reports nothing, so the folder stays on disk without a word.
**Fix:** When `Directory.Exists(full)`, report a `FileLeftOnDisk` with a plain cause, or leave folders out of `ManagedFilesOf`.

### IN-06: Email copies are tracked twice; `PendingEmailCopies` is used only by tests

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs:135-140, 231-240`
**Issue:** `_emailCopies` duplicates `_pendingOperations` (`TrackPendingOperation`). Production waits only on the latter (`ConfirmLeaveAsync`). Two collections that must stay in step is a maintenance hazard.
**Fix:** Derive `PendingEmailCopies` from `_pendingOperations`, or remove it and let the tests await `HasPendingOperations`.

### IN-07: Impossible-state guard: `_disposed` check in `CopyEmailAsync`

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs:266-272`
**Category:** necessity
**Issue:** The page is disposed only by `DashboardViewModel.CloseItemPage` and `ShowItemPage` (`DashboardViewModel.cs:207-243`).
- `CloseItemPage` is reached only from `ItemPageViewModel.CloseAsync` (`Close.cs:37`), and only after `ConfirmLeaveAsync` has awaited every tracked operation, this copy included.
- `ShowItemPage` is reached only from BACKLOG cards (`BacklogPageViewModel.cs:170, 354`), which cannot run while the ITEM PAGE is active.

So `_disposed` can never be true here today. The same guard is also missing from `CreateAndLinkAsync` (`NewDocument.cs:76-92`), which suggests it is not a deliberate invariant.
**Fix:** Either remove the branch, or keep it as a documented guard for a future navigation path and add the same check to `CreateAndLinkAsync`.

### IN-08: Exceptions from the fire-and-forget drop task are never observed

**File:** `src/Todo2026.App/Views/LinksView.xaml.cs:130`
**Issue:** `_ = page.DropAsync(data);` discards the task. Any exception after its first await (for example from `Edit` or a dialog-host `InvalidOperationException`) goes to `TaskScheduler.UnobservedTaskException` and is lost. The USER sees no notice.
**Fix:** Wrap the call in a small helper that awaits it and reports failures through `NotificationCenter`, or catch and log inside `DropAsync`.

---

_Reviewed: 2026-11-27T10:47:26Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
