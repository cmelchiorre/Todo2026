---
phase: "06"
slug: "archive-settings-completion"
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
threats_total: 59
threats_closed: 59
asvs_level: 1
block_on: high
created: "2026-12-03"
---

# Phase 6 - Security

> Per-phase security contract: threat register, accepted risks, and audit trail.
> Verified at HEAD b42ddbc (ASVS level 1, block_on high) by gsd-security-auditor (opus). Register authored at plan time: 26 plans, 59 distinct threats (T-06-01..T-06-58 and the supply-chain row T-06-SC). Code was read and named tests confirmed to exist; the audit ran no tests, smoke script or app. Full mitigation text is in the PLAN `<threat_model>` blocks.

## Trust Boundaries

| Boundary | Data Crossing |
|----------|---------------|
| Replaceable store to the ARCHIVE view, UI Automation names and the exporters (06-01, 02, 04, 22) | Titles, Descriptions, TAG names, Contents XAML, LINK targets |
| Export files to third-party viewers (06-02, 04, 11) | All fields of the range, links |
| USER input on a read-only ITEM PAGE to draft and store (06-03, 05) | Keys, mouse, paste, drop |
| ARCHIVE page and session history to the store (06-06, 13) | Reopen, Undo/Redo snapshots, deletion of exported ITEMs |
| Data Path text to the file system and `settings.yaml` (06-07, 10, 14) | Folder text, folder creation |
| Data folders on disk to the move (06-10, 14) | Store, log sidecar, Files tree |
| Save As target to the file system (06-11, 12) | Export file written or replaced |
| Stored targets to the managed Files folder and the shell (06-13, 19) | Deletions, launches |
| Foreign drag source to the page and the stored `.eml` (06-19, 20) | Data objects, HGLOBAL blocks, paths, mail headers |
| Keyboard and typed text to cards, palette, filter and TAG set (06-08, 09, 17, 21) | Keys, filter text, TAG names |
| Store and serializer failures to notices (06-16, 18) | Exceptions |
| OS window manager to first window placement (06-15) | Monitor and DPI data |
| Spec files to conformance tests, read only (06-23) | Markdown tables |
| nuget.org and icon sources to the build (06-02, 04) | Packages, SVG |
| Smoke script to the USER's desktop, settings and data (06-24, 25, 26) | Injected input, sandbox files |

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation / evidence | Status |
|-----------|----------|-----------|----------|-------------|-----------------------|--------|
| T-06-01 | Tampering | Archive card text | low | accept | Plain TextBlock binding (AR-1) | closed |
| T-06-02 | DoS | Large ARCHIVE | low | mitigate | Recycling virtualization, one GetArchive per refresh | closed |
| T-06-03 | Tampering | ContentsWalker, hostile document | high | mitigate | Allowlist validation first; DTD prohibited, no resolver; refused documents walked as text | closed |
| T-06-04 | Tampering | HTML fragment | medium | mitigate | Escaping of text, href and style; colors normalized (R-2) | closed |
| T-06-05 | Tampering | Verbatim `javascript:` href in export | low | accept | AR-2 | closed |
| T-06-06 | Tampering | Save/Close of a viewed ITEM | high | mitigate | IsReadOnly gates in HasChanges, CanSave, CloseAsync, ConfirmLeaveAsync | closed |
| T-06-07 | Tampering | Ctrl+S/Z/Y on a viewed page | medium | mitigate | Shortcuts return early; history unavailable | closed |
| T-06-08 | DoS | Control characters in DOCX | medium | mitigate | DocxArchiveWriter.Sanitize on every text node | closed |
| T-06-09 | Info disclosure | `file:` links in DOCX | medium | mitigate | Only http, https, mailto become hyperlinks | closed |
| T-06-10 | Tampering | Malformed hyperlink targets | low | mitigate | Uri.TryCreate plus scheme allowlist | closed |
| T-06-11 | Tampering | Field controls of a viewed ITEM | medium | mitigate | IsReadOnly backstop and gated modify commands | closed |
| T-06-12 | Tampering | Partial Reopen | high | mitigate | One transaction; step pushed after commit | closed |
| T-06-13 | Tampering | Undo removing a changed TAG | medium | mitigate | RequireTag matches name and color, else rollback | closed |
| T-06-14 | DoS | Legacy TAG names block Reopen | low | mitigate | Re-created with Tag.Create | closed |
| T-06-15 | Tampering | Half-written settings.yaml | high | mitigate | Temp file then atomic move; callers stop on failure | closed |
| T-06-16 | Tampering | Device path as Data Path | medium | mitigate | IsDevicePath before and after GetFullPath | closed |
| T-06-17 | Tampering | Old services used after reload | medium | mitigate | Provider and database disposed first; tested | closed |
| T-06-18 | Info disclosure | Exception text in Data Path notices | low | accept | AR-3 | closed |
| T-06-19 | DoS | Long filter text | low | accept | AR-4 | closed |
| T-06-20 | Tampering | Filtering writes data | low | mitigate | ArchiveFilter is pure, works on clones | closed |
| T-06-21 | Tampering | Enter on card or card button | low | mitigate | OriginalSource check; modal overlay (R-1) | closed |
| T-06-22 | Tampering | Copy while LiteDB holds writes | high | mitigate | Store released before copy; log sidecar copied; read-only verify | closed |
| T-06-23 | Tampering | Old data deleted before copy proven | high | mitigate | Copy, verify, settings, reload, then delete; else rollback | closed |
| T-06-24 | Tampering | Nested or populated target | medium | mitigate | DataPathChange.CheckTarget before any move | closed |
| T-06-25 | DoS | Close or command during move | medium | mitigate | Busy dialog cannot cancel; close refused | closed |
| T-06-26 | Info disclosure | Export holds every field | low | accept | AR-5 | closed |
| T-06-27 | Tampering | Overwrite of an existing file | medium | mitigate | OverwritePrompt; temp then move | closed |
| T-06-28 | Tampering | LiteDB read on background task | medium | mitigate | Items cloned on the UI thread | closed |
| T-06-29 | Tampering | Failed write damages target | medium | mitigate | CreateNew temp, flush, move; temp deleted on error | closed |
| T-06-30 | DoS | Close or command during export | low | mitigate | Busy dialog swallows Esc/Enter; close refused | closed |
| T-06-31 | Tampering | Deletion without deliberate choice | high | mitigate | Safe button focused; nothing deleted if the write fails | closed |
| T-06-32 | Tampering | Deleting a referenced file | high | mitigate | ReferencedByItemsOutside; folders excluded (R-5) | closed |
| T-06-33 | Tampering | Partial export deletion | medium | mitigate | One transaction; files after commit | closed |
| T-06-34 | Tampering | Rollback deletes existing files | high | mitigate | Only recorded created files and empty folders | closed |
| T-06-35 | Tampering | Old-data deletion, parent target | high | mitigate | Explicit file names; old folder never deleted | closed |
| T-06-36 | Info disclosure | Paths in leftovers notice | low | accept | AR-6 | closed |
| T-06-37 | DoS | First window off-screen | medium | mitigate | WindowPlacement.Fit | closed |
| T-06-38 | Repudiation | Desktop-dependent tests | low | mitigate | Foreground helper and independence tests | closed |
| T-06-39 | Info disclosure | Raw navigation exceptions | low | mitigate | Guarded paths report via StoreFailure.Describe | closed |
| T-06-40 | Repudiation | Committed change reported unchanged | medium | mitigate | Subscribers isolated; refresh-failed notice | closed |
| T-06-41 | Spoofing | Look-alike TAG names | low | mitigate | Format characters and lone surrogates refused | closed |
| T-06-42 | DoS | Legacy names blocked | medium | mitigate | Stored-name paths keep the old rule (R-7) | closed |
| T-06-43 | DoS | Contents serializer failure | medium | mitigate | Caught, one notice, draft kept (R-6) | closed |
| T-06-44 | Repudiation | Empty filter field, filter applied | low | mitigate | ClearFilter restores the text | closed |
| T-06-45 | EoP | `.lnk` starts a program | medium | mitigate | "Open this file?" with Cancel focused | closed |
| T-06-46 | Tampering | Junction swap between check and act | low | mitigate | Launch and delete use the verified path (R-3) | closed |
| T-06-47 | Tampering | Hostile In-Reply-To/References | low | accept | AR-7; ids also filtered | closed |
| T-06-48 | Repudiation | Drop failure lost in a task | low | mitigate | ObserveDropAsync reports it | closed |
| T-06-49 | Tampering | Junk bytes on stored `.eml` | low | mitigate | Cut to declared size; 100 MB cap | closed |
| T-06-50 | DoS | Disk probe on dead share at drop | low | mitigate | Folder probe removed (R-4) | closed |
| T-06-51 | Tampering | Palette keys change draft | low | mitigate | HandlePaletteKey consumes keys | closed |
| T-06-52 | Info disclosure | Names exposed to UI Automation | low | accept | AR-8 | closed |
| T-06-53 | Repudiation | Vacuous conformance test | low | mitigate | Minimum row count, non-empty and duplicate checks | closed |
| T-06-54 | Tampering | Smoke keys reach another window | medium | mitigate | Assert-Foreground; Save As by ValuePattern | closed |
| T-06-55 | Tampering | Export outside sandbox | low | mitigate | Complete-SaveAs refuses it | closed |
| T-06-56 | Tampering | Smoke touches real settings | high | mitigate | Sandbox APPDATA and folders | closed |
| T-06-57 | EoP | Audit Enter launches a program | medium | mitigate | Only a checked-missing target is opened | closed |
| T-06-58 | Tampering | Real input of 23 scenarios | medium | mitigate | As T-06-54 and T-06-56 | closed |
| T-06-SC | Tampering | NuGet package and icons | high | mitigate | Open XML SDK 3.5.1 pinned and approved (D-16), audit on, licence shipped, icon hashes recorded | closed |

## Accepted Risks Log

All low; each is the `accept` disposition authored in the plan's threat model.

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| AR-1 | T-06-01 | Plain text binding, no new parsing path | Plan register | 2026-12-03 |
| AR-2 | T-06-05 | Targets exported verbatim (architectural-decisions 1.4); the app never renders the file | Plan register | 2026-12-03 |
| AR-3 | T-06-18 | Causes are plain sentences; the settings-file text is the Phase 1 AR-4 class | Plan register | 2026-12-03 |
| AR-4 | T-06-19 | Linear scorer, virtualized list, filter runs only on Enter or the button | Plan register | 2026-12-03 |
| AR-5 | T-06-26 | The USER chooses range and location; no `file:` hyperlinks in DOCX | Plan register | 2026-12-03 |
| AR-6 | T-06-36 | The USER's own folder paths, shown only to the USER | Plan register | 2026-12-03 |
| AR-7 | T-06-47 | MimeKit encodes the ids; the app never parses the `.eml` | Plan register | 2026-12-03 |
| AR-8 | T-06-52 | Same texts as on screen, same-session channel | Plan register | 2026-12-03 |

*Accepted risks do not resurface in future audit runs.*

## Residuals (informational, non-blocking)

| Id | Relates to | Residual | Severity |
|----|-----------|----------|----------|
| R-1 | T-06-21 | `ArchiveCardViewModel.OpenCommand` has no CanExecute and `ArchivePageViewModel.OpenItem` does not check `_dialogs.IsOpen`; only the modal overlay protects it. Hardening: add the check. | low |
| R-2 | T-06-04 | The HTML escaper does not escape `'`; safe while every attribute is double-quoted | low |
| R-3 | T-06-46 | Window between final-path check and action remains (needs write access to the Data Path) | low |
| R-4 | T-06-50 | The temporary-mail check of a dropped mail file still resolves its final path on the UI thread | low |
| R-5 | T-06-32 | Absolute or `file:///` links into `Files\` do not count as references (Phase 5 R-4) | low |
| R-6 | T-06-43 | The "Contents could not be saved" notice includes the exception message (Phase 1 AR-4 class) | low |
| R-7 | T-06-42 | A legacy TAG name that breaks the new rule cannot be added to another ITEM by typing it | low |

Phase 5 carry-over: 05-SECURITY R-1, R-2 and R-3 are closed by T-06-46, T-06-48 and T-06-50 (with the residual windows above).

## Security Audit 2026-12-03
| Metric | Count |
|--------|-------|
| Threats found | 59 |
| Closed | 59 |
| Open | 0 |

Unregistered flags: none (the one summary flag, the `IsHeldOpen` probe of 06-12, maps to T-06-29).

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [x] `status: verified` set in frontmatter

**Approval:** verified 2026-12-03
