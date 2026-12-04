---
phase: "05"
slug: "links-windows-integration"
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
threats_total: 46
threats_closed: 46
asvs_level: 1
block_on: high
created: "2026-11-27"
---

# Phase 5 - Security

> Per-phase security contract: threat register, accepted risks, and audit trail.
> Verified at HEAD c70ebd7 (ASVS level 1, block_on high) by gsd-security-auditor. Register authored at plan time: 18 plans, 45 threats T-5-01..T-5-45 plus the supply-chain row T-5-SC (shared by all plans, counted once). Mitigations checked in code and by running the security-relevant test classes (509 + 80 passed, 0 failed, 0 skipped: the junction and packaged-mailto tests really ran). Includes the code review fixes CR-01, CR-02, WR-01..WR-07, IN-05 (05-REVIEW-FIX.md).

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| Store (`Todo2026.db`) to the opener and the Windows shell | A replaced store can hold any LINK or embedded-link target; the shell runs whatever handler a scheme or extension names | Stored targets |
| Store to XamlReader and to Save | The stored Contents string and LINK texts come from a replaceable file; a future import could hand Save a hostile string | Stored XAML, captions, targets |
| Managed relative target to the file system (`File.Delete`, launch) | A crafted path or a junction can lead outside `<DataPath>\Files\`; deletion is the only place the app removes USER-visible files | Relative paths |
| Another process's OLE data object to the ITEM PAGE and the parsers | Any application can drop any formats, any size, any bytes as a "message" | Drop data, virtual files, .msg bytes |
| Dropped mail bytes to disk | Private mail content must land only in managed storage, nowhere else | Email content |
| USER input (dialogs, pointer, keyboard) to the draft and to launches | Typed captions become file names; a reflex Enter or a plain click must not launch; the "x" and a drag must act on the chosen row | Text, clicks, keys |
| Page state to the file system (Save, Discard, Delete ITEM) | Staged and created-file sets turn into deletions; only explicit choices may delete, never a file still referenced | File keys |
| NuGet feed and downloaded icons to the build | Third-party code and SVG data enter the executable | Packages, SVG |
| Smoke script to the USER's desktop, files and applications | Injected input goes to the foreground window; the USER's settings, data, clipboard and apps must stay out of reach | Synthetic input |

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation | Status |
|-----------|----------|-----------|----------|-------------|------------|--------|
| T-5-01 | Info disclosure / DoS | ContentsXaml colour values | high | mitigate | Per-attribute value allowlist (hex or one colour word); EnsureAllowed before XamlReader.Parse; ContentsXamlTests reject rows | closed |
| T-5-02 | EoP | ContentsXaml attributes | high | mitigate | Per-element AllowedAttributes table; any other attribute refused (FontFamily URI, Command, TargetName, ToolTip, Style...) | closed |
| T-5-03 | Tampering | ItemEditService.Save | medium | mitigate | Changed Contents validated against the allowlist inside the transaction | closed |
| T-5-04 | DoS | Over-strict allowlist | medium | mitigate | Corpus round-trip (bullets, numbering, indent) in ContentsCodecTests | closed |
| T-5-05 | EoP | TargetClassifier scheme rule | high | mitigate | Only http/https with a host and mailto with an address; every other scheme refused | closed |
| T-5-06 | Tampering | ManagedPath.TryResolve | high | mitigate | No ':' or rooted text, GetFullPath + prefix check; device shapes in any separator mix refused (WR-01) | closed |
| T-5-07 | Tampering | ManagedPath names | medium | mitigate | Slug [a-z0-9-], fixed email-/note- prefix | closed |
| T-5-08 | EoP | ExecutableTypes | medium | mitigate | Single list incl. WR-02 additions; tests | closed |
| T-5-09 | Tampering | Save with Links | medium | mitigate | Caption/Target rules checked before the transaction | closed |
| T-5-10 | Spoofing | Caption vs target | low | mitigate | Caption tooltip shows the target; open goes through TargetOpener | closed |
| T-5-11 | EoP | TargetOpener scheme gate | high | mitigate | Re-classified at open time; single launch path (TargetLauncher via TargetOpener) | closed |
| T-5-12 | Tampering | Managed target via junction | high | mitigate | Final-path containment check (GetFinalPathNameByHandleW), fails closed; junction tests. Residual R-1 | closed |
| T-5-13 | Spoofing | "Open with" / unexpected handler | medium | mitigate | Association checked before launch (executable or packaged app name, CR-01), ASSOCF_INIT_IGNOREUNKNOWN | closed |
| T-5-14 | EoP | One-click code-running file | high | mitigate | "Open this file?" with Cancel focused first | closed |
| T-5-15 | DoS | Dead UNC share (opener) | medium | mitigate | Opener disk work on Task.Run | closed |
| T-5-16 | EoP | Plain click while editing | medium | mitigate | Ctrl required while editable; IsDocumentEnabled false | closed |
| T-5-17 | Tampering | View writing Hyperlink properties | medium | mitigate | Cursor/tip on the editor, only NavigateUri written | closed |
| T-5-18 | Tampering | Stale drag index | low | mitigate | Drag cancelled on list change, restore or dialog; range check | closed |
| T-5-19 | EoP | Dropped URL with a dangerous scheme | high | mitigate | URL formats only as web addresses, text only http/https; re-checked at open | closed |
| T-5-20 | Info disclosure | Network title fetch | medium | mitigate | No network API in src; title only from drag data | closed |
| T-5-21 | DoS | Huge or malformed drop data | low | mitigate | Read never throws; 2048-char and 64 KB caps; descriptor count check | closed |
| T-5-22 | Tampering | Staging outside Files\ | high | mitigate | Only normalized managed keys staged; deletion re-checks the final path | closed |
| T-5-23 | Data loss | File still used elsewhere | medium | mitigate | Two-choice dialog, nothing staged; widened to Contents and other ITEMs by WR-07 | closed |
| T-5-24 | Tampering | Delete outside Files\ | high | mitigate | TryResolve + final-path containment before File.Delete. Residual R-1 | closed |
| T-5-25 | DoS / data loss | Delete failure fails Save | medium | mitigate | Delete after the commit, never throws, leftover notice | closed |
| T-5-26 | EoP | Forcing deletion via attributes/ACLs | medium | mitigate | Attributes only read; SafetyScanTests | closed |
| T-5-27 | DoS | Crafted or huge .msg | medium | mitigate | 100 MB cap, guarded conversion, nesting depth 8, worker thread | closed |
| T-5-28 | Info disclosure | External refs / host name in Message-Id | medium | mitigate | External references skipped; todo2026.invalid domain; test asserts no machine/user name | closed |
| T-5-29 | Info disclosure | Clear-text mail in %TEMP% | low | mitigate | MemoryStreams only | closed |
| T-5-30 | Tampering | Delete ITEM files from a tampered target | high | mitigate | Only ManagedFile targets listed; DeleteFiles re-check | closed |
| T-5-31 | Data loss | Deletion without choice or before the record | medium | mitigate | Record deleted first; files only on "Delete ITEM and files" | closed |
| T-5-32 | Tampering | Caption-derived names | medium | mitigate | Slug + prefix; CreateNew; Move(overwrite: false) | closed |
| T-5-33 | DoS / data loss | Half-written or orphan file | low | mitigate | .tmp then move; failed launch deletes the new file | closed |
| T-5-34 | Spoofing | "Open with" for .docx | low | mitigate | Association checked before the file is created | closed |
| T-5-35 | DoS | Huge or slow FileContents | medium | mitigate | Size measured before copy (WR-03), running caps, several mails refused before reading, wait cursor | closed |
| T-5-36 | Info disclosure | Temp copy / leftover after Cancel | medium | mitigate | In-memory docfile; Cancel before any write; atomic create | closed |
| T-5-37 | Spoofing | .url as mail / temp .eml linked in place | low | mitigate | Only .msg/.eml count; mail-client temp-folder rule (D-21, WR-05) | closed |
| T-5-38 | Tampering | COM / STGMEDIUM leaks | low | mitigate | Releases in finally; System32-only P/Invoke | closed |
| T-5-39 | Tampering | Smoke input helpers | medium | mitigate | Assert-Foreground and point checks on every input; no clipboard | closed |
| T-5-40 | EoP | Smoke launches a real app | medium | mitigate | Only a missing target is opened | closed |
| T-5-41 | DoS | Kind detection touching disk | low | mitigate | Kind from text only | closed |
| T-5-42 | Tampering | TOCTOU between confirmation and launch | low | accept | See AR-1 | closed |
| T-5-43 | Tampering | Wrong LINK removed | low | mitigate | Removal by index with current-row checks; disabled behind dialogs | closed |
| T-5-44 | Data loss | Discard deleting other files | high | mitigate | Only the page's created files; set cleared on Save; DeleteFiles re-check | closed |
| T-5-45 | DoS | Created file held open blocks close | low | mitigate | Discard always closes; leftover notice names the file | closed |
| T-5-SC | Tampering | NuGet packages and downloaded icons | high | mitigate | One package change (05-10) after the USER's D-20 approval; exact pinning, NuGetAudit all, licences shipped; icon SHA-256 re-verified | closed |

*Status: open · closed · open — below high threshold (non-blocking)*
*Severity: critical > high > medium > low — only open threats at or above workflow.security_block_on count toward threats_open*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| AR-1 | T-5-42 | The USER confirms a file on their own machine by name; the launch uses the confirmed full path and the shell resolves its association at that moment. An attacker who can replace local files already has the USER's rights. | Plan 05-16 register; confirmed by the assistant under the USER's delegation | 2026-11-27 |

*Accepted risks do not resurface in future audit runs.*

## Residuals (informational, non-blocking)

| Id | Relates to | Residual | Severity | Plan |
|----|-----------|----------|----------|------|
| R-1 | T-5-12, T-5-24 (T-5-30, T-5-44 through DeleteFiles) | IN-01: the junction check resolves the final path, but launch and File.Delete act on the text path; a folder swapped for a junction in between would act outside Files\. Needs local write access to the Data Path (same trust assumption as AR-1). | low | Phase 6 hardening: act on the verified final path |
| R-2 | T-5-21 | IN-08: `_ = page.DropAsync(data)` drops the task; failures after the first await are not shown (no crash). | low | Phase 6 hardening |
| R-3 | T-5-15 (scope) | IN-03: the drop does Directory.Exists / FinalPath on the UI thread; a dead UNC share could freeze the page at the drop. | low | Phase 6 hardening |
| R-4 | T-5-23 | WR-07 limits: an absolute or file:/// link into `<DataPath>\Files\` does not count as a reference; when the store cannot be read, nothing is deleted, without a notice (fail-safe). | low | Recorded in 05-REVIEW-DISPOSITION.md |

Phase 4 carry-over: 04-SECURITY R-1 (attribute values of the stored Contents) is now mitigated by T-5-01/T-5-02; R-2 by T-5-05/T-5-11/T-5-12; R-4 by T-5-03.

## Security Audit 2026-11-27
| Metric | Count |
|--------|-------|
| Threats found | 46 |
| Closed | 46 |
| Open | 0 |

Run by gsd-security-auditor (opus) at HEAD c70ebd7, ASVS L1, block_on high. Unregistered flags: none.

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2026-11-27
