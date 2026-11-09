---
id: requirements
title: Todo26 Requirements Documents
status: consolidated       # draft | in-review | consolidated | frozen
version: 1.2
owners: [Christian Melchiorre]
contributors: [Christian Melchiorre]
language: en
normative: true          # this document is the source of truth for what the system does
last-updated: 2026-11-09
---

# 0. Document Scope

## 0.1 Purpose

This document is the **catalog of what the system does and the conditions it satisfies**.

It answers the question *"what is required?"*, not *"how will it be built?"*.

## 0.2 Level of detail

This document states the intent and the boundaries of the system in broad strokes. It is the
entry point of the normative specifications: the vocabulary, the behavior, the interface and the
technical choices are specified in full by the other documents, and this one never repeats them.

# 1. Todo26 Requirements

## 1.1 Purpose of the application

Todo26 (the executable is called Todo2026) is a personal to-do manager for a single user on
Windows. It helps the USER keep track of what has to be done, decide what to work on today,
and keep a trace of what has been completed. It is meant to be quick to use every day, and to
stay out of the way.

## 1.2 What the application does

The application manages a personal list of ITEMs, each a task or a note that can carry rich
text, colored TAGs, a priority, an optional deadline and reminder, and links to web pages,
files, folders and emails. The ITEMs that are still open form the BACKLOG. The USER browses
and searches it with a fuzzy text filter and by TAG, orders it by hand or by a default rule,
and marks the ITEMs to work on today as scheduled. The USER can create, edit, archive and
delete ITEMs.

Completed work is not lost. Archiving moves an ITEM out of the BACKLOG into the ARCHIVE, where
it stays searchable and readable but cannot be changed. From there the USER can reopen it or
export a selection of archived ITEMs, optionally deleting the exported ones from the system.
TAGs are managed in a single global set, independent of the ITEMs that use them.

## 1.3 Organization of the application

The application presents a DASHBOARD with a navigation menu and three pages, matching the
phases of the USER's workflow: the BACKLOG PAGE, for the open ITEMs; the ARCHIVE PAGE, for the
completed ones; and the SETTINGS PAGE, for the Data Path and the TAGs. A single ITEM is
created, edited or viewed on the ITEM PAGE, which takes over the window until the USER closes
it. Edits are held in a draft and reach the ITEM only when the USER saves. Changes to the data
can be undone and redone within a session.

## 1.4 Conditions the system satisfies

Todo26 runs entirely on the USER's machine: no server, no cloud, no account. All its data
lives in a folder chosen by the USER, the Data Path, which can be moved as a whole. The
application never silently loses or corrupts data: a failed operation leaves the data as it
was before, and permanent deletion is always a deliberate choice. The interface is calm,
spacious and consistent, and every operation
is available without having to leave the keyboard where this is practical.

## 1.5 Integration with Windows

Integration with the Windows environment is one of the critical requirements of Todo26, and
a deliberate choice of the project: an ITEM is only useful if it connects to the rest of the
USER's work. The USER can drag files and folders from Windows Explorer, and emails from
Outlook, and attach them as links. The USER can also create a notes document from
an ITEM and have it linked there. A click on a link opens its target with the machine's 
default browser for web pages, Windows Explorer for folders, or the associated application 
for files and emails. This requirement is one of the reasons for the choice of a native Windows 
desktop application, as recorded in `architectural-decisions.md`.

## 1.6 Out of scope

Todo26 is not a multi-user, collaborative or synchronized tool, and it has no mobile or web
version. It has no authentication and no encryption of its own: data at rest is protected by
the file-system permissions of Windows. It does not track or clean up files it no longer
references. These may be considered for future versions, but nothing is built for them unless
explicitly requested.

# 2. The specification set

The documents below are the source of truth for the project: the code is their consequence,
and code that contradicts them is a defect. Each one answers a single question, and none
repeats what another already says.

| Document | Answers |
| --- | --- |
| `requirements.md` | This document. Summary of what the system does and the conditions it satisfies |
| `entity-model.md` | The shared vocabulary, the entities and their rules |
| `system-use-cases.md` | How the USER reaches goals through the system, flow by flow |
| `architectural-decisions.md` | How the system is built, with which stack, and why |
| `ui-ux-specs.md` | How the interface looks and feels, and which control triggers each action |

A newcomer should read this document first, then the entity model for the language, which is
used in capital letters throughout the others. The use cases follow, as the detailed and
executable description of behavior, and they serve as acceptance criteria. The UI/UX
specification and the architectural decisions complete the picture for whoever builds the
interface or the internals.

# 3. Conventions

Domain terms such as ITEM, BACKLOG, ARCHIVE or Data Path are written in capitals and carry
exactly the meaning given in the glossary of `entity-model.md`. User-facing operations are
referred to in the use cases as `<Action:Surface.Name>`, and the Action Registry of
`ui-ux-specs.md` binds each one to its control and keyboard shortcut. Documents refer to one
another by file name and section, never by copying content.

# 4. Lifecycle and authority

Every document declares in its front matter a `status`, a `version` and whether it is
`normative`. A draft is incomplete and gaps are expected; a consolidated document is
authoritative; a frozen document is immutable.

The documents are meant to agree. When two of them do not, the conflict is not resolved
silently in code: it is reported, with both sections cited and a proposed resolution, and the
outcome is recorded in the relevant document. The same holds for decisions taken during
implementation that the specifications leave open: they are written back into the
specifications, with a version bump, and are not left only in code.

# 5. Open Points

None at present.
