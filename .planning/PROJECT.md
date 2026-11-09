# Todo26 (Todo2026)

## What This Is

Todo26 (executable `Todo2026`) is a personal to-do manager for a single user on Windows. It helps the USER keep track of what has to be done, decide what to work on today, and keep a trace of what has been completed. It is quick to use every day and stays out of the way. It is a native WPF desktop application that runs entirely on the USER's machine: no server, no cloud, no account.

## Core Value

An ITEM is only useful if it connects to the rest of the USER's work: files, folders, web pages and emails (Outlook) can be attached as links by drag and drop, and opened with one click. (`requirements.md` §1.5)

## Requirements

### Validated

(None yet — ship to validate)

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
- Greenfield: no application code exists yet.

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
| Native WPF desktop, not web/cross-platform | Windows integration (Explorer/Outlook drag and drop) is a critical requirement (`requirements.md` §1.5) | — Pending |
| LiteDB embedded single-file store | Offline, no server, data folder movable as a whole (`architectural-decisions.md` §1.4) | — Pending |
| ITEM Contents stored as XAML of the FlowDocument | Built-in `RichTextBox`, no third-party editor (§1.4) | — Pending |
| In-house token-based fuzzy scorer | No library needed; contract fixed in §1.4a | — Pending |
| Vertical MVP roadmap with a thin foundation phase | Use cases are end-to-end flows; a working app early validates specs against reality | — Pending |
| Domain research skipped at initialization | Stack and behavior already fixed by consolidated specs | — Pending |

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
*Last updated: 2026-11-09 after initialization*
