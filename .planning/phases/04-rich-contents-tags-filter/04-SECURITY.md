---
phase: "04"
slug: "rich-contents-tags-filter"
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
threats_total: 33
threats_closed: 33
asvs_level: 1
block_on: high
created: "2026-11-23"
---

# Phase 4 - Security

> Per-phase security contract: threat register, accepted risks, and audit trail.
> Verified at HEAD c346530 (ASVS level 1, block_on high) by gsd-security-auditor. Register authored at plan time (14 plans, 33 threats T-4-01..T-4-33 plus one supply-chain row T-4-SC per plan). Only 04-08 reports a Threat Flag (the stored-Contents allowlist now admits the `TextDecorations` property element); it is covered by 9 reject rows and T-4-01, T-4-22 and T-4-23 hold.

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| `Todo2026.db` to XamlReader / ToPlainText | The stored Contents string comes from a file a USER or another program can replace | Stored XAML |
| Clipboard / drag source to Contents editor | Other applications supply HTML, RTF, images and files | Clipboard / drop data |
| Link dialog to stored Contents | Arbitrary link targets typed by the USER (`javascript:`, UNC, relative paths) | Link targets |
| Filter field and tag bar to scorer / TagService | Arbitrary USER text on every Enter or keystroke | Free text, TAG names |
| TAG dialog and Session history to store | Names, colors and replayed snapshots reach LiteDB | TAG records |
| Smoke script to the USER's desktop and files | Injected input and a sandboxed copy of the app | Keystrokes, mouse events |

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation (evidence) | Status |
|-----------|----------|-----------|----------|-------------|-----------------------|--------|
| T-4-01 | Elevation of privilege | ContentsCodec.Load / XamlReader.Parse | high | mitigate | `ContentsXaml.EnsureAllowed` before every parse: element allowlist, presentation namespace, no event attributes or markup extensions, no PIs (ContentsCodec.cs:30, ContentsXaml.cs; reject corpus ContentsXamlTests) | closed |
| T-4-02 | Denial of service | ContentsXaml XmlReader | medium | mitigate | DtdProcessing.Prohibit, XmlResolver null (ContentsXaml.cs:148) | closed |
| T-4-03 | Tampering | Paste and drop into the editor | medium | mitigate | Pasting handler keeps UnicodeText only (ContentsEditorView.xaml.cs; ContentsPasteTests) | closed |
| T-4-04 | Tampering (data loss) | Unreadable stored Contents | medium | mitigate | Plain-text fallback, one notice, raw string kept (ContentsCodec.cs:42; ItemPageContentsTests) | closed |
| T-4-05 | Denial of service | XamlWriter.Save per keystroke | low | mitigate | Dirty flag, debounce (now 1000 ms, was 300 ms) and forced flush at Save, Close, Undo, Redo and blur | closed |
| T-4-06 | Denial of service | FilterQuery regex | medium | mitigate | Linear pattern, 100 ms match timeout, falls back to free text (FilterQuery.cs:42) | closed |
| T-4-07 | Denial of service | FuzzyScorer distance | low | mitigate | Edit allowance <= 2, length prune, early exit (FuzzyScorer.cs) | closed |
| T-4-08 | Tampering | TagRules / TagService validation | medium | mitigate | Name and color rules in Core before any write (TagRules.cs; TagService.cs) | closed |
| T-4-09 | Tampering (integrity) | Edit / Delete propagation | high | mitigate | TAG and carrier ITEMs in one `DataStore.InTransaction`; archived ITEMs untouched (TagService.cs:140,196; TagServiceTests) | closed |
| T-4-10 | Tampering (integrity) | Restore of a stale step | medium | mitigate | `RequireMatch` preconditions, unique NameKey index, history kept on failure | closed |
| T-4-11 | Repudiation | Removal by Undo / Redo without asking | medium | mitigate | `UndoRemoves` / `RedoRemoves` with `OriginPage = Settings`, confirmation dialog first | closed |
| T-4-12 | Denial of service | TagBackgroundConverter / TagForegroundConverter | low | mitigate | Malformed or null colors render the neutral badge, never throw (TagBrushConverters.cs) | closed |
| T-4-13 | Tampering | ActionRegistry rows | low | mitigate | Spec-parity and per-surface uniqueness tests (ActionRegistryConformanceTests, Phase4ActionRowsTests) | closed |
| T-4-14 | Tampering | SettingsPageViewModel commands | medium | mitigate | Service calls only after the dialog completed; commands disabled behind a dialog; Delete of a carried TAG asks | closed |
| T-4-15 | Information disclosure | Failure notices | low | accept | Raw-message notices via `StoreFailure.Describe`: the class already accepted in Phase 1 (AR-4); see AR-1 below | closed (accepted) |
| T-4-16 | Tampering | Hex and name fields | low | mitigate | TagRules in the dialog and again in TagService before any write | closed |
| T-4-17 | Denial of service | Filter evaluation | low | mitigate | Enter only; regex timeout and bounded distance; plain text by XmlReader | closed |
| T-4-18 | Tampering (integrity) | Default order / manual move while filtered | medium | mitigate | Commands disabled, bodies refuse, grips hidden; store snapshot test | closed |
| T-4-19 | Elevation of privilege | Contents of every ITEM read by the filter | medium | mitigate | Only `ContentsXaml.ToPlainText` reads Contents for the filter; no FlowDocument parse | closed |
| T-4-20 | Tampering | EnsureForItem | medium | mitigate | TagRules before any insert (ItemPageViewModel.Tags.cs:153; TagService.cs:100) | closed |
| T-4-21 | Tampering (integrity) | Implicit creation failure | low | mitigate | One notice, draft unchanged, unique index (the failure path itself has no test, code present) | closed |
| T-4-22 | Spoofing | Embedded link targets | medium | mitigate | Targets stored verbatim, never opened in this phase (`IsDocumentEnabled=False`, no process start; grep gate re-run clean). Residual: R-2 | closed |
| T-4-23 | Elevation of privilege | Hyperlink attributes in stored XAML | low | mitigate | Event attributes and markup extensions rejected (ContentsXaml.cs:299,306). Residual: R-1 | closed |
| T-4-24 | Tampering (integrity) | TagReorderController | low | mitigate | One `EndDrag` for every exit; a drag changes the draft only | closed |
| T-4-25 | Tampering | Smoke input helpers | medium | mitigate | `Assert-Foreground` and `Assert-PointReachable` before every input; no clipboard | closed |
| T-4-26 | Information disclosure | New-Sandbox, Start-Todo2026 | medium | mitigate | Fresh %TEMP% sandbox with its own APPDATA, exe copy without Data folder | closed |
| T-4-27 | Tampering | Input helpers, real drags | medium | mitigate | As T-4-25; the button release is the only unguarded input | closed |
| T-4-28 | Information disclosure | New-Sandbox, Restart-Todo2026 | medium | mitigate | Every launch takes the sandbox | closed |
| T-4-29 | Denial of service | ContentsXaml.ToPlainText | medium | mitigate | DTD prohibited, null resolver, malformed input returns "" (ContentsXaml.cs:67,98) | closed |
| T-4-30 | Elevation of privilege | ContentsCodec.TryLoad fallback | high | mitigate | TryLoad goes through Load (whitelist first), catches only Format / XamlParse / Xml exceptions | closed |
| T-4-31 | Tampering | ItemEditService.Save (Tags) | medium | mitigate | Duplicates and invalid names rejected before the transaction (ItemEditService.cs:32) | closed |
| T-4-32 | Tampering (integrity) | Enter with a highlighted suggestion | low | mitigate | Completion only edits the field text; store snapshot unchanged (test) | closed |
| T-4-33 | Denial of service | Suggestion update per keystroke | low | mitigate | TAG names read once per refresh, matched in memory | closed |
| T-4-SC (x14) | Tampering | NuGet installs, icon sources | high | mitigate | No package added (project, props, targets, global.json and NuGet config diff empty); the 8 icon SVGs re-downloaded from the pinned v2.2.0 tag match the recorded SHA-256 | closed |

*Status: open, closed, open - below high threshold (non-blocking)*

## Residual risks found by the audit (not in the register, tracked, non-blocking at block_on high)

| ID | Review ref | Severity | Finding | Plan |
|----|------------|----------|---------|------|
| R-1 | WR-01 | medium | The stored-Contents allowlist checks elements and attribute kinds, not attribute VALUES. The auditor confirmed with a probe that a stored `Run Foreground="ContextColor http://HOST/p.icc ..."` (also `Background`) passes `TryValidate`, then `XamlReader.Parse` sends an outbound HTTP request at parse time and can block the UI thread for 45 s or more when the ITEM PAGE opens. `FontFamily="http://..."` did not fetch; a UNC `FontFamily` or `ContextColor` was not tested (expected SMB access, unverified). It needs a hostile document in the Data Path file (shared or synced folder, a future import). Impact: outbound request, possible credential exposure, UI hang; no code execution. | Per-element attribute allowlist (`Foreground` / `Background` limited to `#RGB`, `#AARRGGBB` or a named color; `FontFamily` and `Command` refused); do it in Phase 6 hardening and in any case BEFORE any Phase 5 import or link activation. The header comment of ContentsXaml.cs (lines 11-13, "plain attributes") overstates what is enforced today. |
| R-2 | WR-02 | low (Phase 4), high gate for Phase 5 | Link targets are barely validated (`Uri.TryCreate(..., RelativeOrAbsolute)` accepts almost any string). Nothing opens a target in Phase 4, so there is no exploit path today. | Phase 5 opener must allowlist scheme and path itself (INTEG-01); a decision for the USER when Phase 5 is planned. |
| R-3 | IN-02 | low | TAG names accept Unicode format characters (U+200B, U+202E, U+FEFF): lookalike TAGs and bidi reordering of a badge. | Phase 6 hardening. |
| R-4 | IN-03 | low | `ItemEditService.Save` does not validate Contents (defence in depth; `Load` re-validates). Relevant to R-1 if a second writer (import) is added. | With R-1. |
| R-5 | n/a | low | The "could not be shown" notice carries the raw XmlException / XamlParseException message, which may echo stored attribute text. Same class as AR-4. | Covered by AR-1 below; revisit with R-1. |

## Accepted Risks Log

| ID | Threat | Rationale |
|----|--------|-----------|
| AR-1 | T-4-15 (and R-5) | Raw exception messages in failure notices are the class the USER accepted in Phase 1 (01-SECURITY AR-4, carried in 02-SECURITY N1); single-user local app (architecture 1.6) |

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2026-11-23 | 33 (+14 supply-chain rows) | 33 | 0 | gsd-security-auditor (orchestrated by Claude), HEAD c346530 |

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed
- [ ] R-1 attribute-value allowlist scheduled and done before Phase 5 import or link activation (tracked in 04-REVIEW-DISPOSITION.md)
