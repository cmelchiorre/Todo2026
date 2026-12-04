# Requirements: Todo26 (Todo2026)

**Defined:** 2026-11-09
**Core Value:** ITEMs connect to the USER's files, folders, web pages and emails, and open them with one click.

Source of truth: `.specs/` (all `consolidated`). Each requirement cites the use case (UC) that serves as its acceptance criteria; domain terms follow `entity-model.md`. Use cases are in `system-use-cases.md` unless stated.

## v1 Requirements

### Application (APP)

- [x] **APP-01**: User launches the app and sees the BACKLOG PAGE with the persisted data, unchanged and in its stored order (UC *Start APPLICATION*)
- [x] **APP-02**: On first run the app creates `settings.yaml` and an empty data store at the default Data Path (resolved from the executable folder) (UC *Start APPLICATION* 2a, 3a)
- [x] **APP-03**: If `settings.yaml` is unreadable or invalid, user sees an error and the app runs on the default Data Path without overwriting the file (UC *Start APPLICATION* 2b)
- [x] **APP-04**: If the Data Path is unavailable, user sees an error naming the path and cause, lands on the SETTINGS PAGE, and no data is touched (UC *Start APPLICATION* 3b)
- [x] **APP-05**: User can undo the last change on the BACKLOG, ARCHIVE and SETTINGS pages (session history, depth at least 20, lost at app close) (UC *Undo Last Change*)
- [x] **APP-06**: User can redo the last undone change in the same history (UC *Redo Last Undone Change*)
- [x] **APP-07**: Not-undoable changes (Save ITEM, Delete, Change Data Path, Export, Create FILE) empty the history they would contradict (UC *Undo Last Change*, Additional Information)
- [x] **APP-08**: A failed Undo or Redo persist leaves data and history as before and shows an error (UC *Undo Last Change* 3a, *Redo* 3a)

### Dashboard (DASH)

- [x] **DASH-01**: User navigates between BACKLOG, ARCHIVE and SETTINGS pages from a vertical menu with outline icons and an accent-highlighted active entry (`ui-ux-specs.md` §2.2)
- [x] **DASH-02**: User switches pages with `Ctrl+1`, `Ctrl+2`, `Ctrl+3` (`ui-ux-specs.md` §2.2)
- [x] **DASH-03**: The menu and its shortcuts are hidden while the ITEM PAGE is open (`entity-model.md` §4)
- [x] **DASH-04**: While the Data Path is unavailable the Backlog and Archive entries are disabled and muted; Settings stays active (`ui-ux-specs.md` §2.2)

### Backlog (BKLG)

- [x] **BKLG-01**: User sees every OPEN or SCHEDULED ITEM as a card (Title, Description, Tags, Deadline/Reminder expiration, Status as background, Archive/Delete control) in the persisted current ordering (UC *Show BACKLOG PAGE*)
- [x] **BKLG-02**: User sees an empty-state message when the BACKLOG has no ITEMs (UC *Show BACKLOG PAGE* 3a)
- [x] **BKLG-03**: User can create an ITEM from a capture dialog (Title required, Description optional); it is inserted first with defaults (OPEN, Medium) and opens on the ITEM PAGE (UC *Create New ITEM*)
- [x] **BKLG-04**: User can cancel creation, and a blank Title is rejected (UC *Create New ITEM* 3a, 3b)
- [x] **BKLG-05**: User can toggle an ITEM between OPEN and SCHEDULED without changing its position (UC *Toggle ITEM Status*)
- [x] **BKLG-06**: User can archive an ITEM from a three-choice dialog (Archive, Delete, Cancel); it leaves the BACKLOG and appears on the ARCHIVE PAGE (UC *Delete or Archive ITEM*)
- [x] **BKLG-07**: User can permanently delete an ITEM with no further confirmation when it has no managed files (UC *Delete or Archive ITEM* 3a.1)
- [x] **BKLG-08**: When deleting an ITEM with managed files, user chooses between deleting ITEM and files, ITEM only, or cancel; undeletable files are reported (UC *Delete or Archive ITEM* 3a.2-3a.5, 3a.3a)
- [x] **BKLG-09**: User can reset the order with *Default order* (SCHEDULED, expired Deadline, expired Reminder, Priority, then current order) (UC *Order BACKLOG, Default Ordering*)
- [x] **BKLG-10**: User can drag a card by its grip handle to a new position, persisted as the current ordering (UC *Order BACKLOG, Manual Ordering*)
- [x] **BKLG-11**: User can filter the BACKLOG with free text (fuzzy: typos, partial words, any word order) and `#tag` tokens (all must match), ranked by relevance with Title above Description/Contents (UC *Filter BACKLOG*; `architectural-decisions.md` §1.4a)
- [x] **BKLG-12**: User gets TAG suggestions while typing `#` in the filter field (UC *Filter BACKLOG* 1a)
- [x] **BKLG-13**: User can clear the filter; move and default-order actions are disabled while filtered results are shown (UC *Filter BACKLOG* 5, 5a)
- [x] **BKLG-14**: User sees a "no matching items" message distinct from the empty-BACKLOG message (UC *Filter BACKLOG* 4a)
- [x] **BKLG-15**: Leaving the BACKLOG PAGE (including to the ITEM PAGE) resets the filter to empty with the full BACKLOG shown on return (UC BACKLOG PAGE shared behavior)
- [x] **BKLG-16**: User opens an ITEM for editing by double-clicking the card body; clicks on the card's own controls do not open it (UC *Open ITEM for Editing*)
- [x] **BKLG-17**: User triggers New item with `Ctrl+N`, Create with `Enter`, and Cancel with `Esc` in the capture dialog (`ui-ux-specs.md` §2.3)

### ITEM page (ITEM)

- [x] **ITEM-01**: User edits the Title; a blank Title is accepted in the draft but disables Save (UC *Edit ITEM Title*)
- [x] **ITEM-02**: User edits the single-line Description, which may be empty (UC *Edit ITEM Description*)
- [x] **ITEM-03**: User adds a TAG by typing `#name` in the tag bar, selecting a suggestion or ending with space/Tab/Enter; an unknown name creates the TAG with an unused random color (UC *Add TAG to ITEM*)
- [x] **ITEM-04**: User removes a TAG from the ITEM with the "×" on its badge, without deleting it from the global set (UC *Remove TAG from ITEM*)
- [x] **ITEM-05**: User reorders an ITEM's TAGs by dragging badges in the tag bar (UC *Order TAGs, Manual Ordering*, added in `system-use-cases.md` v1.51)
- [x] **ITEM-06**: User edits Contents as rich text (bold, italic, underline, text color, background color) with embedded links via `Ctrl+K` (UC *Edit ITEM Contents*)
- [x] **ITEM-07**: User changes Priority among Highest, High, Medium, Low (UC *Edit ITEM Priority*)
- [x] **ITEM-08**: User sets or clears a Deadline with a date selector or the "×" on the control (UC *Set ITEM Deadline*)
- [x] **ITEM-09**: User sets, clears or edits a Reminder (date plus optional recurring interval in whole days), independently of the Deadline (UC *Set ITEM Reminder*)
- [x] **ITEM-10**: User refreshes an expired recurring Reminder to the first `date + k × interval` strictly after today (UC *Set ITEM Reminder* 2c)
- [x] **ITEM-11**: User adds a LINK manually with required Caption and Target; duplicates are allowed (UC *Add LINK to ITEM (Manual)*)
- [x] **ITEM-12**: User adds a LINK by dropping one file, folder, URL or Outlook email on the Links control; multiple or unsupported drops are rejected with a message (UC *Add LINK to ITEM (Drag and Drop)*)
- [x] **ITEM-13**: A dropped Outlook email is saved as an `.eml` copy under `Files\<YYYY>\<MM>\` with a path relative to the Data Path; cancelling the dialog leaves no copy (UC *Add LINK to ITEM (Drag and Drop)*)
- [x] **ITEM-14**: User creates a new `.docx` note from the Links control; it is stored as a managed file, opened in the associated app and linked (UC *Create FILE and add LINK*)
- [x] **ITEM-15**: User edits an existing LINK's Caption and Target, keeping its position (UC *Edit LINK*)
- [x] **ITEM-16**: User removes a LINK; for managed files they choose to also delete the file (staged until Save) or keep it (UC *Remove LINK from ITEM*)
- [x] **ITEM-17**: User reorders LINKs by dragging the grip handle; `Esc` cancels (UC *Order LINKS, Manual Ordering*)
- [x] **ITEM-18**: User opens a LINK or embedded link with one click: URL in the default browser, folder in Explorer, file in its associated app; failures show an error (UC *Open LINK*)
- [x] **ITEM-19**: User saves the draft with `Ctrl+S`; it writes all fields, deletes staged files and sets LastModifiedDate; a failed save keeps the draft (UC *Save ITEM*)
- [x] **ITEM-20**: User closes the ITEM PAGE and, with unsaved changes, chooses Save, Discard or Cancel; Discard deletes managed files created since the last save (UC *Close ITEM PAGE*)
- [x] **ITEM-21**: User can undo and redo draft edits through the page history; a focused text field uses its native undo (UC *Undo Last Change*; `ui-ux-specs.md` §2.1)
- [x] **ITEM-22**: The ITEM PAGE shows a compact top bar (close, Priority, Deadline, Reminder, Undo, Redo, Save) above a single full-width column of Title, Description, Tags, Contents, Links with no field labels (`ui-ux-specs.md` §1.11)
- [x] **ITEM-23**: Up and Down move focus between Title, Description, Tags and Contents as specified (`ui-ux-specs.md` §2.4 rules)

### Archive (ARCH)

- [x] **ARCH-01**: User sees every ARCHIVED ITEM as a card with ArchivedDate, sorted most recent first, with an empty-state message when none (UC *Show ARCHIVE PAGE*)
- [x] **ARCH-02**: User opens an archived ITEM read-only; modifying actions are disabled and Open LINK remains available (UC *Open ITEM for Viewing*)
- [x] **ARCH-03**: User reopens an ITEM after confirmation; it returns OPEN at the first BACKLOG position, with missing TAGs re-created (UC *Reopen ITEM*)
- [x] **ARCH-04**: User filters the ARCHIVE with the same fuzzy text and `#tag` rules and sorts by Archive date or Relevance; filter and sort reset on leaving the page (UC *Filter ARCHIVE*)
- [x] **ARCH-05**: User exports archived ITEMs in an inclusive date range to one JSON or DOCX file chosen in Save As, with a suggested name `Todo2026-archive-<From>_<To>.<ext>` (UC *Export ARCHIVE*)
- [x] **ARCH-06**: JSON export contains all data fields, with Contents as `text` and `html`; DOCX export has a section per ITEM preserving formatting and links (UC *Export ARCHIVE*; `architectural-decisions.md` §1.4)
- [x] **ARCH-07**: User can optionally delete the exported ITEMs after a successful write, with an extra confirmation, a DOCX data-loss warning and the managed-files choice (UC *Export ARCHIVE* 2b, 3b, 6b)
- [x] **ARCH-08**: Archived ITEMs keep their TAG names; a TAG that no longer exists is shown in a neutral color (UC *Edit TAG*; `entity-model.md` §2.2)

### Settings (SETT)

- [x] **SETT-01**: User sees the current Data Path and the alphabetically sorted global TAG set as colored badges, with an empty-state message when none (UC *Show SETTINGS PAGE*)
- [x] **SETT-02**: User changes the Data Path; all data and managed files are moved all-or-nothing after a Move/Cancel confirmation, and `settings.yaml` is updated (UC *Change Data Path*)
- [x] **SETT-03**: Invalid, nested, same or already-populated target folders are rejected with an error and nothing changes (UC *Change Data Path* 2a-2c)
- [x] **SETT-04**: When the current Data Path is unavailable the user can switch to a folder (even one with existing data) without moving anything, and the app reloads (UC *Change Data Path* 3b, 7a)
- [x] **SETT-05**: User creates a TAG with a name (no spaces, unique case-insensitively) and a color; an existing name just recolors it (UC *Create new TAG*)
- [x] **SETT-06**: User renames or recolors a TAG; the rename updates all OPEN and SCHEDULED ITEMs without changing their LastModifiedDate or position (UC *Edit TAG*)
- [x] **SETT-07**: User deletes a TAG, confirming first when active ITEMs carry it; it is removed from those ITEMs and archived ITEMs are untouched (UC *Delete TAG*)

### Storage and reliability (STORE)

- [x] **STORE-01**: All ITEMs, TAGs with colors and the current ordering persist in one LiteDB file under the Data Path through a single DI-registered database instance (`architectural-decisions.md` §1.4)
- [x] **STORE-02**: A failed operation leaves data exactly as before; multi-record changes are transactional (`architectural-decisions.md` §1.1, §1.4)
- [x] **STORE-03**: The Data Path can be moved as a whole: managed LINK files use paths relative to it and the default path is relative to the executable folder (`architectural-decisions.md` §1.4)
- [x] **STORE-04**: ITEM Contents are stored as XAML of the FlowDocument, with plain text derived for the filter by skipping `Hyperlink` inlines (`architectural-decisions.md` §1.4)
- [x] **STORE-05**: Deleting an ITEM, TAG or file is always an explicit choice; the app never silently loses or corrupts data (`requirements.md` §1.4)

### User interface (UI)

- [x] **UI-01**: All colors, radii, spacing and font sizes are named design tokens in `ResourceDictionary`; views hardcode none (`ui-ux-specs.md` §1.1)
- [x] **UI-02**: The interface follows the soft-modern look: pastel semantic colors, spacing in multiples of 8 DIPs, soft elevation, no heavy borders, 150-200 ms transitions (`ui-ux-specs.md` §1.2-1.4, §1.10)
- [x] **UI-03**: Inter is embedded as a resource with Segoe UI Variable / Segoe UI fallback; the type scale is 20/16/14/12 (`ui-ux-specs.md` §1.5)
- [x] **UI-04**: Icons are embedded outline vector geometry (Lucide, Phosphor or Heroicons) that takes the text or accent color (`ui-ux-specs.md` §1.6)
- [x] **UI-05**: TAG badge text uses whichever of `TextPrimary` / `SurfaceRaised` has the higher contrast against the TAG color (`ui-ux-specs.md` §1.2)
- [x] **UI-06**: Every `<Action:…>` has the trigger, shortcut and label defined in the Action Registry (`ui-ux-specs.md` §2)
- [x] **UI-07**: Every operation is reachable from the keyboard where practical (`requirements.md` §1.4)

### Windows integration and packaging (INTEG)

- [x] **INTEG-01**: Targets open through the OS (default browser, Explorer, associated app) with no hardcoded application (`architectural-decisions.md` §1.5)
- [x] **INTEG-02**: Explorer file/folder drag and drop uses the standard Windows file-drop mechanism (`architectural-decisions.md` §1.5)
- [x] **INTEG-03**: The app builds as a self-contained `WinExe` on `net10.0-windows` (WPF, C# 14) (`architectural-decisions.md` §1.2)
- [x] **INTEG-04**: The fuzzy scorer is a single in-house service with named threshold and weight constants (Title > Description >= Contents) (`architectural-decisions.md` §1.4a)

## v2 Requirements

None. The specs define no deferred features; ideas the specs mention for future versions are listed under Out of Scope.

## Out of Scope

| Feature | Reason |
|---------|--------|
| Multi-user, collaboration, synchronization | Single-user tool by definition (`requirements.md` §1.6) |
| Mobile or web version | Native Windows desktop chosen for system integration |
| Authentication, encryption, app-level PIN lock | Data at rest relies on Windows file permissions; at most a marked stub (`architectural-decisions.md` §1.6) |
| Import of exported JSON/DOCX | The app has no import; may be considered in a future version (UC *Export ARCHIVE*) |
| Tracking or cleaning orphaned managed files | The USER is responsible; a "clean up orphaned files" action is a possible future extension |
| Merging TAGs | Renaming to an existing name is not allowed (UC *Edit TAG*) |
| Cloud service or external database server | Offline by constraint (`architectural-decisions.md` §1.2) |

## Traceability

Which phases cover which requirements. Each requirement maps to exactly one phase (the first that can deliver it); see ROADMAP.md "Cross-Cutting Conventions" for where later phases extend a requirement.

| Requirement | Phase | Status |
|-------------|-------|--------|
| APP-01 | Phase 1 | Complete |
| APP-02 | Phase 1 | Complete |
| APP-03 | Phase 1 | Complete |
| APP-04 | Phase 1 | Complete |
| APP-05 | Phase 2 | Complete |
| APP-06 | Phase 2 | Complete |
| APP-07 | Phase 2 | Complete |
| APP-08 | Phase 2 | Complete |
| DASH-01 | Phase 1 | Complete |
| DASH-02 | Phase 1 | Complete |
| DASH-03 | Phase 2 | Complete |
| DASH-04 | Phase 1 | Complete |
| BKLG-01 | Phase 2 | Complete |
| BKLG-02 | Phase 1 | Complete |
| BKLG-03 | Phase 2 | Complete |
| BKLG-04 | Phase 2 | Complete |
| BKLG-05 | Phase 2 | Complete |
| BKLG-06 | Phase 2 | Complete |
| BKLG-07 | Phase 2 | Complete |
| BKLG-08 | Phase 5 | Complete |
| BKLG-09 | Phase 2 | Complete |
| BKLG-10 | Phase 2 | Complete |
| BKLG-11 | Phase 4 | Complete |
| BKLG-12 | Phase 4 | Complete |
| BKLG-13 | Phase 4 | Complete |
| BKLG-14 | Phase 4 | Complete |
| BKLG-15 | Phase 4 | Complete |
| BKLG-16 | Phase 2 | Complete |
| BKLG-17 | Phase 2 | Complete |
| ITEM-01 | Phase 3 | Complete |
| ITEM-02 | Phase 3 | Complete |
| ITEM-03 | Phase 4 | Complete |
| ITEM-04 | Phase 4 | Complete |
| ITEM-05 | Phase 4 | Complete |
| ITEM-06 | Phase 4 | Complete |
| ITEM-07 | Phase 3 | Complete |
| ITEM-08 | Phase 3 | Complete |
| ITEM-09 | Phase 3 | Complete |
| ITEM-10 | Phase 3 | Complete |
| ITEM-11 | Phase 5 | Complete |
| ITEM-12 | Phase 5 | Complete |
| ITEM-13 | Phase 5 | Complete |
| ITEM-14 | Phase 5 | Complete |
| ITEM-15 | Phase 5 | Complete |
| ITEM-16 | Phase 5 | Complete |
| ITEM-17 | Phase 5 | Complete |
| ITEM-18 | Phase 5 | Complete |
| ITEM-19 | Phase 5 | Complete |
| ITEM-20 | Phase 5 | Complete |
| ITEM-21 | Phase 3 | Complete |
| ITEM-22 | Phase 3 | Complete |
| ITEM-23 | Phase 4 | Complete |
| ARCH-01 | Phase 6 | Complete |
| ARCH-02 | Phase 6 | Complete |
| ARCH-03 | Phase 6 | Complete |
| ARCH-04 | Phase 6 | Complete |
| ARCH-05 | Phase 6 | Complete |
| ARCH-06 | Phase 6 | Complete |
| ARCH-07 | Phase 6 | Complete |
| ARCH-08 | Phase 6 | Complete |
| SETT-01 | Phase 4 | Complete |
| SETT-02 | Phase 6 | Complete |
| SETT-03 | Phase 6 | Complete |
| SETT-04 | Phase 6 | Complete |
| SETT-05 | Phase 4 | Complete |
| SETT-06 | Phase 4 | Complete |
| SETT-07 | Phase 4 | Complete |
| STORE-01 | Phase 1 | Complete |
| STORE-02 | Phase 1 | Complete |
| STORE-03 | Phase 1 | Complete |
| STORE-04 | Phase 4 | Complete |
| STORE-05 | Phase 2 | Complete |
| UI-01 | Phase 1 | Complete |
| UI-02 | Phase 1 | Complete |
| UI-03 | Phase 1 | Complete |
| UI-04 | Phase 1 | Complete |
| UI-05 | Phase 4 | Complete |
| UI-06 | Phase 6 | Complete |
| UI-07 | Phase 6 | Complete |
| INTEG-01 | Phase 5 | Complete |
| INTEG-02 | Phase 5 | Complete |
| INTEG-03 | Phase 1 | Complete |
| INTEG-04 | Phase 4 | Complete |

**Coverage:**
- v1 requirements: 83 total
- Mapped to phases: 83
- Unmapped: 0

**By phase:** Phase 1: 16, Phase 2: 16, Phase 3: 10, Phase 4: 17, Phase 5: 11, Phase 6: 13.

---
*Requirements defined: 2026-11-09*
*Last updated: 2026-11-09 after roadmap creation (traceability filled)*
