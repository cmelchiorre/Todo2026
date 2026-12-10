---
id: entity-model
title: Todo26 Entity Model
status: consolidated            # draft | in-review | consolidated | frozen
version: 1.11
owners: [Christian Melchiorre]
contributors: [Christian Melchiorre]
language: en
normative: true          # this document is the source of truth for terminology and business entities
last-updated: 2026-12-05
---

# 0. Document Scope

## 0.1 Purpose

This document establishes the **shared language (ubiquitous language) of the business domain**: the agreed terms, and the main business entities with their attributes, relationships, and rules. Its goal is to make sure that stakeholders, analysts, developers, and AI agents mean the same thing when they use the same word.

The entity model describes the domain **as the business understands it**, not how it will be implemented, and provides the single normative vocabulary for all project communication, human and automated.

# 1. Glossary

| Term | Definition |
| --- | --- |
| USER / SYSTEM | The only human actor / the application. |
| ITEM | The main entity: one task or note (see §2.1). |
| TAG | A named, colored label from the global set of available TAGs (see §2.2). |
| LINK | A Caption–Target pair in the Links field of an ITEM (see §2.3). |
| Embedded link | A caption–target pair inside the rich-text Contents; distinct from a LINK. |
| BACKLOG | The ITEMs with Status OPEN or SCHEDULED, in the *current ordering*. |
| ARCHIVE | The ITEMs with Status ARCHIVED. |
| Current ordering | The single persisted sequence of the BACKLOG. Not an ITEM field. |
| Draft | The unsaved copy of an ITEM edited on the editable ITEM PAGE. For a new ITEM it exists before the ITEM does. |
| Expired | Said of a Deadline or Reminder whose date is today or earlier, "today" being the local calendar date at the moment the test is made. |
| Data Path | The root folder holding all application data. |
| Managed LINK file | A file created by the SYSTEM for a LINK (`.eml`, `.docx`), stored under the Data Path. |

# 2. Entity Model

## 2.1 ITEM

An ITEM represents the main entity handled by the application.

| Field | Type | Required | Default at creation | Rules |
| --- | --- | --- | --- | --- |
| Id | unique identifier | yes | generated | Immutable. |
| Title | single-line text | yes | entered by the USER | Not blank. A blank draft Title cannot be saved. |
| Description | single-line text | no | entered by the USER, or empty | Short subtitle or summary. |
| Contents | rich text, multiline | no | empty | Formatting supports at minimum: bold, italic, underline, text color, text background color. Can include embedded links. |
| Tags | ordered list of TAG names | no | empty | No duplicates. Order is user-defined. Stored **by name** (see §2.2). May be codified as a single text string like "#tag1, #tag2". |
| Priority | Highest / High / Medium / Low | yes | Medium | Never unset. |
| Status | OPEN / SCHEDULED / ARCHIVED | yes | OPEN | See §3.1. |
| CreatedDate | date | yes | creation date | Immutable. The creation date is that of the first save. |
| LastModifiedDate | date | yes | creation date | Date of the last edit of the ITEM's own data. Set at creation, by *Save ITEM* and by *Reopen ITEM* (see `system-use-cases.md`). Not changed by Status toggle, archiving, TAG rename/delete or reordering. |
| ArchivedDate | date | no | not set | Set when the ITEM is archived, cleared when it is reopened. |
| Deadline | date | no | not set | Expired if the date is today or earlier. |
| Reminder | Reminder | no | not set | See below. |
| Links | ordered list of LINK | no | empty | Duplicates allowed. Order is user-defined. |

Dates have no time component. Deadline and Reminder are completely independent: setting, changing, clearing or refreshing one never changes the other.

### Reminder

A Reminder is a date plus an optional recurring interval (a whole number of days, ≥ 1).

* **One-time reminder** (no interval): expired if its date is today or earlier. It stays expired until the USER changes or clears it; the SYSTEM never dismisses it.
* **Recurring reminder** (with interval): expired by the same test. While expired, the USER can leave it as it is (*keep active*: it remains at the same date and still shows as expired every following day) or *Refresh* it. Refresh moves the date to the smallest `date + k × interval`, with `k ≥ 1`, that is strictly after today; the interval is unchanged.

## 2.2 TAG

| Field | Rules |
| --- | --- |
| Name | Unique in the global set, case-insensitive and ignoring surrounding whitespace. Never contains spaces. At most 100 characters; control characters are not allowed. Invisible (format) characters and unpaired surrogates are not allowed in a new or renamed TAG name; names already stored stay valid. Keeps the capitalization it was created with. |
| Color | A color chosen by the USER from the TAG palette (or entered as #RRGGBB), or assigned at implicit creation. Not necessarily unique. Assignment rules: `system-use-cases.md` (*Add TAG to ITEM*, *Create new TAG*). Badge rendering: `ui-ux-specs.md` §1.2. |

* The global set of available TAGs exists independently of ITEMs: a TAG that no ITEM carries stays in the set.
* An ITEM references a TAG **by name**. Renaming or deleting a TAG updates only OPEN and SCHEDULED ITEMs.
* An ARCHIVED ITEM keeps the TAG name it carries. If no TAG with that name exists any more, the TAG is shown with a neutral color. Reopening the ITEM re-creates the missing TAG.

## 2.3 LINK

| Field | Rules |
| --- | --- |
| Caption | Required, not blank. The clickable text. |
| Target | Required, not blank. A URL (scheme http, https or mailto), a local file path or a local folder path. At most 2048 characters (the same limit applies to an embedded link in the Contents). |

* A Target that points to a managed LINK file is stored relative to the Data Path. Any other local path is stored absolute, and a URL as entered.
* The SYSTEM never verifies that a Target exists or is reachable.
* LINKs are distinct from embedded links, which live inside the Contents.

## 2.4 BACKLOG ordering

The current ordering is one persisted sequence over the BACKLOG. A new or reopened ITEM is inserted first. Archiving or deleting an ITEM removes it and leaves the others in their relative order. Only *Order BACKLOG, Default Ordering* and *Order BACKLOG, Manual Ordering* reorder it. Filtering, editing and saving never do.

# 3. Rules

## 3.1 Status lifecycle

* OPEN ⇄ SCHEDULED: toggled on the BACKLOG PAGE (immediately), or in the draft of the ITEM PAGE (persisted by saving).
* OPEN or SCHEDULED → ARCHIVED: archive; sets ArchivedDate.
* ARCHIVED → OPEN: reopen, whatever the Status was before archiving; clears ArchivedDate.
* An ITEM can be deleted permanently, from the BACKLOG, from the ARCHIVE PAGE, or through an ARCHIVE export that deletes the exported ITEMs.

## 3.2 Draft

Edits made on the editable ITEM PAGE change only the draft. The draft is written to the ITEM only by saving. A new ITEM is created by the first save of its draft.

# 4. Containers and Views

## DASHBOARD

The DASHBOARD is the main container of the application. It is not a view in itself: it holds a navigation menu, with a button for each of the views BACKLOG PAGE, ARCHIVE PAGE and SETTINGS PAGE, and shows the selected view. The navigation menu is always available, except while the ITEM PAGE is the active view (see ITEM PAGE). While the Data Path is unavailable, the BACKLOG PAGE and the ARCHIVE PAGE are not usable.

## BACKLOG PAGE

The principal page for managing the BACKLOG. It lists every ITEM with Status OPEN or SCHEDULED. It is the only page from which ITEMs are created, ordered, archived or deleted.

## ITEM PAGE

The ITEM PAGE shows a single ITEM in full and is where that ITEM is changed. It is opened in **editable** mode from the BACKLOG PAGE and in **read-only** mode from the ARCHIVE PAGE; in read-only mode the ITEM is displayed but its data cannot be changed. While the ITEM PAGE is the active view, the navigation menu of the DASHBOARD is hidden: the USER returns to the BACKLOG PAGE or the ARCHIVE PAGE only through the closing use cases.

## ARCHIVE PAGE

Lists every ARCHIVED ITEM, sorted by ArchivedDate (most recent first), or by relevance when filtering. It has no manual ordering. From here an ITEM can be viewed (read-only), reopened, or exported.

## SETTINGS PAGE

Shows the Data Path and the global set of available TAGs. It is the only place where TAGs are created, edited or deleted explicitly.

# 5. Open Points

None at present.
