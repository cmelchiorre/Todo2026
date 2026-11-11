# Todo26 (Todo2026)

## What This Is

Todo26 (executable `Todo2026`) is a personal to-do manager for a single user on Windows. It helps the USER keep track of what has to be done, decide what to work on today, and keep a trace of what has been completed. It is quick to use every day and stays out of the way. It is a native WPF desktop application that runs entirely on the USER's machine: no server, no cloud, no account.

## Core Value

An ITEM is only useful if it connects to the rest of the USER's work: files, folders, web pages and emails (Outlook) can be attached as links by drag and drop, and opened with one click. (`requirements.md` §1.5)

## Requirements

### Validated

- ✓ Launch to a styled DASHBOARD with navigation to BACKLOG, ARCHIVE and SETTINGS through the Action Registry (APP-01, DASH-01, DASH-02, DASH-04, UI-01..UI-04) — Phase 1
- ✓ Persistent store: `settings.yaml` Data Path, LiteDB single file, first-run creation, and the unavailable-Data-Path failure paths that never repair, upgrade or relocate data (APP-02..APP-04, STORE-01..STORE-03, BKLG-02, INTEG-03) — Phase 1

### Active

Requirements are specified normatively in `.specs/`; the catalog of REQ-IDs lives in `REQUIREMENTS.md`. In summary:

- [ ] Manage a personal list of ITEMs (task or note) with rich-text Contents, colored TAGs, Priority, optional Deadline and Reminder (one-time or recurring), and LINKs to web pages, files, folders and emails
- [ ] BACKLOG PAGE: fuzzy text + #tag filter, default and manual ordering, OPEN/SCHEDULED status toggle, create, archive or delete
- [ ] ITEM PAGE: draft-based editing, saved explicitly, with page-level undo/redo
- [ ] ARCHIVE PAGE: searchable read-only history, reopen, export (optionally deleting exported ITEMs)
- [ ] SETTINGS PAGE: Data Path (movable as a whole) and global TAG set management
- [ ] Session-level undo/redo of data changes
- [ ] Windows integration: Explorer and Outlook drag and drop, managed `.eml`/`.docx` files, open targets with the default application

### Out of Scope

- Multi-user, collaboration, synchronization — single-user tool by definition (`requirements.md` §1.6)
- Mobile or web version — native Windows desktop is a deliberate choice for system integration
- Authentication, encryption, app-level PIN lock — data at rest relies on Windows file-system permissions; at most a marked stub
- Tracking or cleaning up files no longer referenced — a possible future "clean up orphaned files" action, not built unless requested
- Any external database server or cloud service — offline by constraint (`architectural-decisions.md` §1.2)

## Context

- Spec-driven project: `.specs/` is the source of truth (`requirements.md`, `entity-model.md`, `system-use-cases.md`, `ui-ux-specs.md`, `architectural-decisions.md`). All five are `consolidated` with no open points. Code that contradicts them is a defect.
- The use cases are the acceptance criteria; every implementation task cites the use case(s) it realizes (`architectural-decisions.md` §1.7).
- Implementation decisions the specs leave open are written back into the specs after the USER's confirmation (diff shown first), with a `version` bump. They are not kept only in code or planning files (see root `CLAUDE.md`).
- Domain vocabulary (ITEM, BACKLOG, ARCHIVE, TAG, LINK, Data Path, …) is defined in `entity-model.md` and used for names in code.
- Phase 1 (Walking Skeleton) is complete and verified (7/7 plans, UAT 8/8, security audit with no blocking threats). The application launches, shows the DASHBOARD, and opens an empty BACKLOG; ITEM features start in Phase 2.

## Constraints

- **Platform**: Windows desktop, WPF, `net10.0-windows`, C# 14, `WinExe` self-contained publish — build output is a self-contained executable
- **Architecture**: MVVM with `CommunityToolkit.Mvvm`; business and storage logic in services, not Views/ViewModels; DI (`Microsoft.Extensions.DependencyInjection`) at the composition root only
- **Storage**: LiteDB single file under the Data Path; `settings.yaml` (YamlDotNet) in `%APPDATA%\Todo2026\` holds only the Data Path
- **Data integrity**: a failed operation never leaves partial state; multi-record changes are transactional; permanent deletion is always deliberate
- **UI**: design tokens in `ResourceDictionary`, no hardcoded colors/spacing; Inter font embedded; calm soft-modern style (`ui-ux-specs.md` §1); keyboard-accessible where practical
- **Libraries**: rich text via built-in `RichTextBox`; fuzzy filter in-house; DOCX generation and Outlook email conversion libraries to be chosen during implementation within the use-case constraints
- **Process**: no guessing — a conflict between normative documents, or an undecided item that blocks a task, becomes a decision request (one point at a time)

## Key Decisions

| Decision | Rationale | Outcome |
| --- | --- | --- |
| Native WPF desktop, not web/cross-platform | Windows integration (Explorer/Outlook drag and drop) is a critical requirement (`requirements.md` §1.5) | ✓ Good — Phase 1 app builds, publishes and runs at 100/150/200% scaling |
| LiteDB embedded single-file store | Offline, no server, data folder movable as a whole (`architectural-decisions.md` §1.4) | ✓ Good — Phase 1: exclusive lock, transactions, damaged/foreign/newer files refused unchanged |
| ITEM Contents stored as XAML of the FlowDocument | Built-in `RichTextBox`, no third-party editor (§1.4) | — Pending |
| In-house token-based fuzzy scorer | No library needed; contract fixed in §1.4a | — Pending |
| Vertical MVP roadmap with a thin foundation phase | Use cases are end-to-end flows; a working app early validates specs against reality | ✓ Good — Phase 1 skeleton shipped; its verification found a real startup-failure gap early |
| Domain research skipped at initialization | Stack and behavior already fixed by consolidated specs | — Pending |
| Startup never repairs, upgrades or relocates data; an unreadable store degrades to the Data Path unavailable flow (SETTINGS active, BACKLOG and ARCHIVE disabled) | Data-integrity constraint; use case Start Application 3b (Phase 1, commit a05a43c) | ✓ Good — reproduced on a running build, data file byte-identical |
| Smart App Control turned off on the development machine (USER decision, plan 01-01) | It blocked locally built, unsigned test binaries non-deterministically; no exclusion list exists | ⚠️ Revisit — signing is out of scope; the unsigned-executable constraint is recorded in `architectural-decisions.md` v1.12, §1.6 |
| `NU1900` excluded from warnings-as-errors, `NU1901`–`NU1904` stay errors | The vulnerability feed is unreachable offline | ✓ Good — build policy in `Directory.Build.props` |

## Evolution

This document evolves at phase transitions and milestone boundaries.

**After each phase transition** (via `/gsd-transition`):
1. Requirements invalidated? → Move to Out of Scope with reason
2. Requirements validated? → Move to Validated with phase reference
3. New requirements emerged? → Add to Active
4. Decisions to log? → Add to Key Decisions
5. "What This Is" still accurate? → Update if drifted

**After each milestone** (via `/gsd-complete-milestone`):
1. Full review of all sections
2. Core Value check — still the right priority?
3. Audit Out of Scope — reasons still valid?
4. Update Context with current state

---
*Last updated: 2026-11-11 after Phase 1*
