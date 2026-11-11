---
phase: "01"
slug: "walking-skeleton"
status: verified
# threats_open = count of OPEN threats at or above workflow.security_block_on severity (the blocking gate)
threats_open: 0
asvs_level: 1
block_on: high
created: "2026-11-11"
---

# Phase 1 — Security

> Per-phase security contract: threat register, accepted risks, and audit trail.
> Audited at HEAD a05a43c by gsd-security-auditor (ASVS level 1, block_on high). Register authored at plan time (7 plans, 39 threats).

---

## Trust Boundaries

| Boundary | Description | Data Crossing |
|----------|-------------|---------------|
| NuGet feed to build | Third-party packages and their MSBuild targets/analyzers enter the build | Package binaries, build targets |
| winget/Microsoft installer to machine | System-wide SDK install with elevation | SDK installer |
| Build output to Windows (Smart App Control) | Unsigned local binaries are evaluated by code integrity | Unsigned executables |
| Publish folder to runtime | Self-contained runtime DLLs are loaded from the exe folder | DLLs |
| settings.yaml to SettingsFile | USER-editable (or foreign-locked) file parsed at every start | YAML text, Data Path string |
| Data Path string to file system and LiteDB | Path from settings.yaml selects where data is read and created | Path text |
| Todo2026.db to LiteDB engine | Existing data file may be corrupt, foreign or from a newer version | USER data (items, order, history) |
| GitHub release/raw content to repository | Third-party font binaries and icon path data enter the source tree | Font files, SVG path data |
| Resource dictionaries to running app | A broken key or parse error crashes view loading at runtime | XAML resources |
| Todo2026.db documents to BsonMapper | Stored documents are deserialized into domain types | Stored documents |
| Multi-record writes to LiteDB | A failure between writes must not leave partial state | USER data |
| Keyboard input to commands | Global KeyBindings on the main window trigger navigation | Key presses |
| StartupResult to UI | The Data Path (USER-controlled text) is displayed | Local path text |
| Exceptions to UI text | Internal failure details become visible messages | Exception messages |
| Data Path on disk to StoreFile | Folder state (missing, file, locked, read-only, foreign or newer data) decides whether data is opened | File-system state |
| App to file system ACLs | The app must not alter permissions to make a path usable | Permissions |

---

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation | Status |
|-----------|----------|-----------|----------|-------------|------------|--------|
| T-1-01 | Elevation of Privilege | Self-contained publish folder (DLL planting) | low | accept | Folder output only, no single-file self-extract; README tells the USER to use a USER-owned folder; signing out of Phase 1 scope | closed |
| T-1-02 | Tampering | Package versions in Directory.Packages.props | medium | mitigate | Central pins with transitive pinning, NuGetAudit all, NU1901-NU1904 as errors; `PackageVersions_ArePinnedExactly` | closed |
| T-1-03 | Tampering | Smart App Control / code integrity | high | mitigate | Executor never changes SAC/Defender/WDAC/UAC; blocking-human checkpoint; USER decision recorded in 01-01-SUMMARY | closed |
| T-1-04 | Elevation of Privilege | app.manifest | medium | mitigate | `asInvoker` pinned by `AppManifest_RunsAsInvoker_PerMonitorV2` | closed |
| T-1-SC (01-01) | Tampering | NuGet installs and winget SDK package | high | mitigate | Legitimacy audit in 01-RESEARCH.md; exact pins; winget id `Microsoft.DotNet.SDK.10` | closed |
| T-1-05 | Tampering | SettingsFile.Load (crafted YAML) | medium | mitigate | Concrete DTO, unknown keys invalid, 64 KB cap before read; SettingsFileTests | closed |
| T-1-06 | Tampering | StoreFile.Open (connection-string injection) | high | mitigate | `ConnectionString` object with `Filename`, no concatenation; `a;upgrade=true` test; architecture test limits `new LiteDatabase` to StoreFile | closed |
| T-1-07 | Tampering | DataPathValidator / DataPathResolver | medium | mitigate | GetFullPath with explicit base; rejects `\\.\`, `\\?\`, reserved names, rooted-not-qualified (see auditor note W1) | closed |
| T-1-08 | Tampering | StoreFile.OpenOrCreate (vanished configured folder) | high | mitigate | Folder created only for first-run / unusable-settings sessions; `MissingConfiguredFolder` tests assert nothing created (see auditor note W2) | closed |
| T-1-09 | Tampering | SettingsFile.CreateNew (torn or racing writes) | medium | mitigate | Temp file plus `File.Move(..., overwrite: false)`; coordinator re-reads | closed |
| T-1-10 | Tampering | Opening a newer or foreign data file | medium | mitigate | UserVersion check refuses newer and foreign files without writing; bytes-unchanged tests | closed |
| T-1-SC (01-02) | Tampering | NuGet installs | high | mitigate | No new packages in this plan | closed |
| T-1-11 | Tampering | Inter 4.1 zip download | medium | mitigate | SHA-256 verified, per-file hashes in Fonts/README.md (auditor recomputed all four) | closed |
| T-1-12 | Tampering | Heroicons SVG path data | low | mitigate | Pinned tag v2.2.0; only `d` data as geometry; bounds test | closed |
| T-1-13 | Denial of Service | XAML resource keys | medium | mitigate | `EveryResourceReference_Resolves`, `StyleDictionaries_DefineOrMergeWhatTheyUse`; Launch smoke | closed |
| T-1-14 | Repudiation | Shipped third-party assets (licences) | low | mitigate | LICENSE-Inter.txt asserted in publish output; MIT notice in Icons.README.md | closed |
| T-1-SC (01-03) | Tampering | NuGet installs | high | mitigate | No new packages in this plan | closed |
| T-1-15 | Tampering | DataStore.InTransaction (partial write) | high | mitigate | Begin/commit/rollback; TransactionTests compare snapshots | closed |
| T-1-16 | Tampering | StoreMapper defaults | medium | mitigate | `TrimWhitespace=false`, `EmptyStringToNull=false`; round-trip test | closed |
| T-1-17 | Elevation of Privilege | Deserializing a hostile store | medium | mitigate | Sealed concrete domain classes, no object/interface members, LiteDB guard on | closed |
| T-1-18 | Denial of Service | ChangeHistory unbounded growth | low | mitigate | Capacity enforced (min 20, default 50) | closed |
| T-1-19 | Tampering | Start reordering or healing data | medium | mitigate | `GetOrderedBacklog` never writes; tests assert document unchanged | closed |
| T-1-SC (01-04) | Tampering | NuGet installs | high | mitigate | No new packages in this plan | closed |
| T-1-20 | Elevation of Privilege | Ctrl+1/Ctrl+2 while Data Path unavailable | medium | mitigate | CanExecute = IsEnabled; no page factory for disabled entries; tests | closed |
| T-1-21 | Information Disclosure | Data Path shown on SETTINGS PAGE | low | accept | USER's own path on own machine; read-only display, never logged or transmitted | closed |
| T-1-22 | Tampering | Registry drifting from the Action Registry | low | mitigate | `ActionRegistryConformanceTests` against ui-ux-specs.md | closed |
| T-1-23 | Denial of Service | Service-locator page creation | low | mitigate | Factories only in CompositionRoot; ValidateOnBuild; architecture test | closed |
| T-1-SC (01-05) | Tampering | NuGet installs | high | mitigate | No new packages in this plan | closed |
| T-1-24 | Tampering | Overwriting an invalid settings.yaml | high | mitigate | No write path for an existing file; bytes-unchanged tests | closed |
| T-1-25 | Denial of Service | Oversized or deeply nested YAML | medium | mitigate | 64 KB cap before parse; strict DTO; YamlDotNet 18.1.0 limits | closed |
| T-1-26 | Information Disclosure | Raw exception text in notices | low | mitigate | Problems mapped to plain sentences and tested, EXCEPT the unhandled-UI-exception notice, which still passes `e.Exception.Message` as detail (`App.xaml.cs` OnDispatcherUnhandledException; same as review WR-02). Residual risk accepted by the USER on 2026-11-11 (AR-4) | closed — risk accepted |
| T-1-27 | Repudiation | Unhandled UI exceptions disappearing silently | low | mitigate | Handler writes to Debug and raises a notice; pre-window failures are left unhandled or degrade with a notice (see auditor note W4) | closed |
| T-1-SC (01-06) | Tampering | NuGet installs | high | mitigate | No new packages in this plan | closed |
| T-1-28 | Tampering | OpenOrCreate on an unavailable path | high | mitigate | Existence checks before any open; nine matrix tests assert an unchanged directory snapshot; the a05a43c degrade path writes nothing | closed |
| T-1-29 | Tampering | Damaged or foreign file "repaired" on open | high | mitigate | No upgrade/rebuild options; LiteException mapped to Damaged, nothing written; A9 test | closed |
| T-1-30 | Denial of Service | Data file locked by another instance | medium | mitigate | Exclusive direct mode; IOException 32/33 mapped to InUse; no retry loop | closed |
| T-1-31 | Elevation of Privilege | Working around permission errors | high | mitigate | `SafetyScanTests` ban permission/attribute APIs and elevation in the manifest | closed |
| T-1-32 | Elevation of Privilege | Unsigned published exe under Smart App Control | low | accept | Outcome decided by the USER in plan 01-01; signing outside Phase 1 | closed |
| T-1-SC (01-07) | Tampering | NuGet installs | high | mitigate | No new packages in this plan | closed |

*Status: open · closed · open — below high threshold (non-blocking)*
*Severity: critical > high > medium > low — only open threats at or above workflow.security_block_on count toward threats_open*
*Disposition: mitigate (implementation required) · accept (documented risk) · transfer (third-party)*

---

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
|---------|------------|-----------|-------------|------|
| AR-1 | T-1-01 | Publish is a folder, not single-file; the USER places the app in a USER-owned folder (README); signing is a later-phase item (01-RESEARCH.md Security Domain) | Plan 01-01 disposition | 2026-11-11 (recorded) |
| AR-2 | T-1-21 | The Data Path is the USER's own path on the USER's own machine; shown read-only, never logged or transmitted | Plan 01-05 disposition | 2026-11-11 (recorded) |
| AR-3 | T-1-32 | Unsigned exe under Smart App Control; the USER chose to turn Smart App Control off (01-01-SUMMARY); signing outside Phase 1 | USER (decision in plan 01-01) | 2026-11-11 (recorded) |
| AR-4 | T-1-26 | The unhandled-UI-exception notice (`App.xaml.cs`, OnDispatcherUnhandledException) shows the raw `Exception.Message`. Low severity: no stack trace, the message is not transmitted or logged, and all other notice sources are mapped to plain sentences and tested. The auditor's suggested fix (a fixed plain sentence, message kept for Debug only) is not made now. Same as review warning WR-02 | USER | 2026-11-11 |

---

## Auditor Notes (closed threats, hardening candidates)

Not part of the register; none changes a status. Candidates for later phases:

- **W1 (T-1-07):** the device-path check tests only the backslash forms `\\.\` and `\\?\`. `//./`, `\\./`, `//?/` and `\??\` also pass `IsPathFullyQualified`. Normalise `/` to `\` before the prefix test and also reject `\??\`. Worst case: opening a store via the device namespace; at ASVS L2 this would be open.
- **W2 (T-1-08 / T-1-28):** `mayCreateFolder = isFirstRun || !settingsAreValid` does not also require the stored path to equal the default `Data`. A non-default path written by another program in the millisecond race window of first-run settings creation could cause a folder to be created. Untested. Add the equality check.
- **W3:** the `App.OnStartup` catch reports every first-window failure (DI, XAML, window) as "data file damaged". Nothing is written, but the message can mislead and hide a non-store defect. No automated test covers the catch itself (verified by running-app reproduction).
- **W4:** `Debug.WriteLine` is compiled out of Release builds, so the published app keeps no diagnostic trace; one narrow double failure (first `ShowMain` throws after `Show()`, second `Build` also throws) shows no notice yet sets `Handled = true`.
- **W5:** raw OS messages ("The system reported: ...") reach notices from `SettingsFile` and `StoreFailure`; allowed by plans 01-02 and 01-07, no stack traces, not wording-tested.
- **W6:** package pins are NuGet minimum-version form and there is no `packages.lock.json`.
- **W7:** `SafetyScanTests` does not scan `FileInfo.IsReadOnly =`, `FileInfo.Attributes =` or `Process.Start` with `runas` (none exist in `src/` today).

---

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
|------------|---------------|--------|------|--------|
| 2026-11-11 | 39 | 38 | 1 (non-blocking, low) | gsd-security-auditor (opus), orchestrated by /gsd-secure-phase 1 |
| 2026-11-11 | 39 | 39 | 0 | T-1-26 accepted by the USER (AR-4); no code change |

---

## Sign-Off

- [x] All threats have a disposition (mitigate / accept / transfer)
- [x] Accepted risks documented in Accepted Risks Log
- [x] `threats_open: 0` confirmed (no open threat at or above `high`)
- [x] `status: verified` set in frontmatter

**Approval:** verified 2026-11-11 by the audit above; all 39 threats closed (3 plan-time accepts plus T-1-26 accepted by the USER on 2026-11-11).
