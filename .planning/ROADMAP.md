# Roadmap: Todo26 (Todo2026)

## Overview

Todo2026 is built as six vertical slices. Phase 1 is a thin walking skeleton: a self-contained WPF executable that resolves its Data Path, opens its LiteDB store and shows a styled DASHBOARD with three navigable pages, including the first-run and failure paths. Phases 2 and 3 deliver the daily loop (capture ITEMs on the BACKLOG, order them, archive or delete them, then edit them on the ITEM PAGE with a save/discard draft model). Phase 4 adds rich Contents, colored TAGs and the fuzzy filter. Phase 5 delivers the core value of the product: LINKs to files, folders, web pages and Outlook emails, added by drag and drop and opened with one click. Phase 6 completes the ARCHIVE PAGE (view, reopen, filter, export) and the SETTINGS PAGE (Change Data Path), and closes with an end-to-end check of the Action Registry and keyboard access.

The specs in `.specs/` are normative; the use cases are the acceptance criteria. Every phase below cites the use cases it realizes.

## Phases

**Phase Numbering:**
- Integer phases (1, 2, 3): Planned milestone work
- Decimal phases (2.1, 2.2): Urgent insertions (marked with INSERTED)

Decimal phases appear between their surrounding integers in numeric order.

- [x] **Phase 1: Walking Skeleton** - Self-contained app that starts, resolves its Data Path, opens LiteDB and shows the styled DASHBOARD with navigation, including first-run and failure paths (completed 2026-11-11)
- [x] **Phase 2: Backlog Core** - Create, show, toggle, archive/delete and order ITEMs on the BACKLOG, with session-level undo/redo (completed 2026-11-15)
- [x] **Phase 3: ITEM Page Core** - Edit Title, Description, Priority, Deadline and Reminder in an unsaved draft with Save, Close and page-level undo/redo
- [x] **Phase 4: Rich Contents, TAGs & Filter** - Rich-text Contents with embedded links, colored TAGs (ITEM PAGE and SETTINGS PAGE) and the fuzzy text/#tag BACKLOG filter (completed 2026-11-23)
- [x] **Phase 5: LINKs & Windows Integration** - Manual and drag-and-drop LINKs (Explorer, Outlook), managed `.eml`/`.docx` files and one-click opening of every target (completed 2026-11-27)
- [x] **Phase 6: Archive & Settings Completion** - ARCHIVE PAGE (view, reopen, filter, export JSON/DOCX), Change Data Path, and final Action Registry/keyboard conformance (completed 2026-12-04)

## Phase Details

### Phase 1: Walking Skeleton
**Goal:** As the USER, I want to launch Todo2026 and land on a styled DASHBOARD from which I can reach the BACKLOG, ARCHIVE and SETTINGS pages, so that I have a working, persistent application, with its first-run and failure paths, on which every later feature is built.
**Mode:** mvp
**Depends on**: Nothing (first phase)
**Use cases**: Start APPLICATION (main flow, 2a, 2b, 3a, 3b); Show BACKLOG PAGE (3a, empty state); Show SETTINGS PAGE (Data Path display only); `ui-ux-specs.md` §1 (style guidelines) and §2.2 (Dashboard)
**Requirements**: APP-01, APP-02, APP-03, APP-04, DASH-01, DASH-02, DASH-04, BKLG-02, STORE-01, STORE-02, STORE-03, UI-01, UI-02, UI-03, UI-04, INTEG-03
**Success Criteria** (what must be TRUE):
  1. The USER launches the self-contained `Todo2026` executable and, on first run, `settings.yaml` is created in `%APPDATA%\Todo2026\` and an empty LiteDB store is created at the default Data Path (resolved from the executable folder); the DASHBOARD opens on the BACKLOG PAGE with its empty-state message, and on the next launch the same Data Path and store are reused without being modified.
  2. The USER moves between the Backlog, Archive and Settings pages from a vertical menu (outline icons, text labels, accent-highlighted active entry) and with `Ctrl+1`, `Ctrl+2`, `Ctrl+3`; the SETTINGS PAGE shows the current Data Path.
  3. If `settings.yaml` is unreadable or invalid, the USER sees an error notification and the app runs on the default Data Path without overwriting the file.
  4. If the Data Path is unavailable, the USER sees an error naming the path and the cause and lands on the SETTINGS PAGE; the Backlog and Archive entries are disabled and muted, Settings stays active, and no data is created, modified or deleted; a store operation that fails midway leaves the data exactly as before (no partial state).
  5. Every screen looks like the soft-modern style: Inter renders (Segoe UI Variable / Segoe UI as fallback) on the 20/16/14/12 type scale, icons are embedded outline vectors that take the text or accent color, and all colors, radii, spacing and font sizes come from named design tokens in `ResourceDictionary` (no hardcoded values in views).
**Plans**: 7/7 plans complete

Plans:
- [x] 01-01-PLAN.md — Toolchain (.NET 10 SDK, Smart App Control probe) and runnable self-contained shell: scaffold, build policy, publish and smoke scripts (wave 1)
- [x] 01-02-PLAN.md — First launch creates settings.yaml and the empty LiteDB store at the default Data Path and shows the empty BACKLOG; relaunch reuses both (wave 2)
- [x] 01-03-PLAN.md — Design system: tokens, embedded Inter, Heroicons outline icons, text styles, token-enforcement tests (wave 2)
- [x] 01-04-PLAN.md — Persisted ITEM/TAG/ordering shapes shown in stored order, transactional writes, session-history infrastructure (wave 3)
- [x] 01-05-PLAN.md — DASHBOARD: Action Registry, menu and Ctrl+1/2/3 navigation, SETTINGS PAGE with the Data Path, styled shell (wave 3)
- [x] 01-06-PLAN.md — Invalid settings.yaml: dismissible error banner, default Data Path, file untouched (wave 4)
- [x] 01-07-PLAN.md — Unavailable Data Path: error with path and cause, SETTINGS active, Backlog/Archive disabled, nothing touched; phase gate on the published build (wave 5)
**UI hint**: yes

Foundation laid here without owning a requirement (consumed by later phases): the DI composition root (`Microsoft.Extensions.DependencyInjection`, single `LiteDatabase` singleton), the Action Registry binding mechanism (label, shortcut, trigger per action), and the session-history infrastructure (bounded, depth at least 20) that Phase 2 turns into user-visible Undo/Redo.

### Phase 2: Backlog Core
**Goal:** As the USER, I want to capture ITEMs on the BACKLOG, see them as cards, switch them between OPEN and SCHEDULED, archive or delete them and order them by rule or by hand, so that I can keep my list of things to do, decide what to work on today, and undo my mistakes.
**Mode:** mvp
**Depends on**: Phase 1
**Use cases**: Show BACKLOG PAGE; Create New ITEM; Toggle ITEM Status; Delete or Archive ITEM (Archive; Delete without managed files, 3a.1); Order BACKLOG, Default Ordering; Order BACKLOG, Manual Ordering; Open ITEM for Editing; Undo Last Change; Redo Last Undone Change; Start APPLICATION (steps 3-4, persisted data); `ui-ux-specs.md` §2.1, §2.3
**Requirements**: BKLG-01, BKLG-03, BKLG-04, BKLG-05, BKLG-06, BKLG-07, BKLG-09, BKLG-10, BKLG-16, BKLG-17, DASH-03, APP-05, APP-06, APP-07, APP-08, STORE-05
**Success Criteria** (what must be TRUE):
  1. The USER creates an ITEM with `Ctrl+N` or the "New item" button: a capture dialog takes a required Title and optional Description (`Enter` confirms, `Esc` cancels, a blank Title is rejected, cancelling creates nothing); the ITEM appears first on the BACKLOG as OPEN with Medium priority and a minimal ITEM PAGE host opens on it with the DASHBOARD menu and its shortcuts hidden and a Close control that returns to the BACKLOG; the ITEM stays on the BACKLOG even if the page is closed without further edits. (This host is only a navigation target; editing arrives in Phase 3.)
  2. The USER sees every OPEN or SCHEDULED ITEM as a card (Title, Description, Status as background, Archive/Delete control, area for TAGs and Deadline/Reminder expiration) in the persisted current ordering; after closing and relaunching the app the same cards appear in the same order; double-clicking a card body opens the ITEM, while clicks on the card's own controls do not; toggling Status switches OPEN and SCHEDULED without moving the card.
  3. The USER clicks the Archive/Delete control and gets a three-choice dialog (Archive, Delete, Cancel): Archive removes the ITEM from the BACKLOG with ArchivedDate set and without re-sorting the others; Delete permanently removes an ITEM that has no managed files with no further confirmation; Cancel changes nothing; nothing is ever deleted without that explicit choice.
  4. The USER presses "Default order" to reorder (SCHEDULED first, then expired Deadline, expired Reminder, higher Priority, ties keep their current order) and drags a card by its grip handle to a new position; both results survive an app restart.
  5. The USER undoes and redoes create, status toggle, archive, default ordering and each manual move with `Ctrl+Z`, `Ctrl+Y` / `Ctrl+Shift+Z` or the circular buttons (disabled when there is nothing to undo or redo); at least 20 steps are kept, a Delete empties the history, the history is gone after closing the app, and a failed persist during Undo or Redo shows an error and leaves data and history as before.
**Plans**: 15/15 plans complete (02-01..02-07 original, 02-08..02-15 gap-closure plans from UAT, code review and the end-of-phase visual check; all done)
- [x] 02-01-PLAN.md
- [x] 02-02-PLAN.md
- [x] 02-03-PLAN.md
- [x] 02-04-PLAN.md
- [x] 02-05-PLAN.md
- [x] 02-06-PLAN.md
- [x] 02-07-PLAN.md
- [x] 02-08-PLAN.md — Gap: dialog Tab cycle and focus return after Esc (UAT gaps 1-2) (wave 1)
- [x] 02-09-PLAN.md — Gap: menu highlight padding and keyboard-only focus ring; constant input focus border (UAT gap 3, IN-03) (wave 1)
- [x] 02-10-PLAN.md — Gap: honest refresh-failure notices, guarded post-write refresh and ITEM PAGE opening, subscription order (WR-01, WR-02, WR-05, IN-01) (wave 1)
- [x] 02-11-PLAN.md — Gap: drag ends safely on list change, dialog or failure; no write behind a dialog (WR-03, WR-04) (wave 2)
- [x] 02-12-PLAN.md — Gap: Undo/Redo confirmation before removing an ITEM or TAG, reusable confirmation dialog, buttons and shortcuts (approved change, flow 1b(b)) (wave 2)
- [x] 02-13-PLAN.md — Gap: Undo/Redo confirmation for steps made on another page; only the confirmed step runs; nothing on the ITEM PAGE or behind a dialog (approved change, flow 1b(a)) (wave 3)
- [x] 02-14-PLAN.md — Gap: Phase 2 smoke scenarios on the published exe with real input; USER-run `-Scenario All` (UAT test 9, IN-04) (wave 4)
- [x] 02-15-PLAN.md — Gap: no container Tab stops and no default dotted focus rectangle (ItemsControls non-focusable, circular icon buttons without the default focus visual); USER visual check 2026-11-15 (wave 1)
**UI hint**: yes

### Phase 3: ITEM Page Core
**Goal:** As the USER, I want to open an ITEM and edit its Title, Description, Priority, Deadline and Reminder in an unsaved draft that I can save, undo or discard, so that I can refine ITEMs without ever losing or half-saving my work.
**Mode:** mvp
**Depends on**: Phase 2
**Use cases**: Edit ITEM Title; Edit ITEM Description; Edit ITEM Priority; Set ITEM Deadline; Set ITEM Reminder; Save ITEM; Close ITEM PAGE; Undo Last Change and Redo Last Undone Change (page history); `ui-ux-specs.md` §1.11, §2.1, §2.4
**Requirements**: ITEM-01, ITEM-02, ITEM-07, ITEM-08, ITEM-09, ITEM-10, ITEM-21, ITEM-22
**Success Criteria** (what must be TRUE):
  1. The ITEM PAGE shows a compact top bar (close, Priority, Deadline, Reminder, Undo, Redo, Save) above a single full-width column that starts with Title and Description, with placeholder text instead of field labels (Tags, Contents and Links join the column in later phases); the USER edits the Title (a blank Title is accepted in the draft but disables Save and signals that the Title is required) and the single-line Description (may be empty).
  2. The USER changes Priority among Highest, High, Medium and Low; sets or clears the Deadline with the date selector or the "×" on the control; sets, edits or clears a Reminder (date plus optional recurring interval in whole days; an invalid interval or a missing date is rejected); and refreshes an expired recurring Reminder to the first `date + k × interval` strictly after today; Deadline and Reminder never affect each other.
  3. `Ctrl+S` saves all fields at once, sets LastModifiedDate, and leaves the ITEM's Status and BACKLOG position unchanged (saving never reorders; "Default order" afterwards applies the new Priority, Deadline and Reminder); Save is disabled when nothing changed; a failed save shows an error and keeps the draft; a successful save empties both histories.
  4. Closing the page (circular "×" or `Esc`) with unsaved changes offers Save, Discard or Cancel (Save disabled with a Title-required message when the Title is blank; Discard leaves the persisted ITEM and its LastModifiedDate untouched); with no changes it closes silently; either way the USER returns to the BACKLOG, whose card shows the updated data.
  5. Undo and Redo (circular buttons, `Ctrl+Z`, `Ctrl+Y` / `Ctrl+Shift+Z`) step through the draft edits of the page history when no text field has focus, and always when the buttons are clicked; a focused text field uses its native undo.
**Plans**: 9/9 plans executed

Plans:
- [x] 03-01-PLAN.md — Core: ItemDraft, ReminderRules, transactional ItemEditService.Save (empties the session history), ITEM PAGE registry rows, fixture seam (wave 1)
- [x] 03-02-PLAN.md — Spike: restyled Calendar date selector in a popup with Esc containment, shared DateText formatter; dialog-host fallback recorded (wave 1)
- [x] 03-03-PLAN.md — Tracer: editable Title and Description in a draft, Save and Ctrl+S, Ctrl+T, Title-required signal, migrated tests (wave 2)
- [x] 03-04-PLAN.md — Dialogs: unsaved-changes (Save/Discard/Cancel) and Reminder editor on the dialog host, Tab-stop audit (wave 2)
- [x] 03-05-PLAN.md — Close flow: Esc and "×" ask Save/Discard/Cancel; application window close guarded (D-08) (wave 3)
- [x] 03-06-PLAN.md — Page history: Undo/Redo of draft edits, one step per text focus visit, native undo scoped, shortcut router, Save empties both histories (wave 3)
- [x] 03-07-PLAN.md — Priority and Deadline in the top bar (popups, "×", in-selector Clear) (wave 4)
- [x] 03-08-PLAN.md — Reminder in the top bar (editor, "×", refresh of an expired recurring Reminder) and the final top-bar layout (wave 5)
- [x] 03-09-PLAN.md — Smoke scenario ItemEdit on the published build, USER-run smoke All, phase spec write-back list (wave 6)
**UI hint**: yes

### Phase 4: Rich Contents, TAGs & Filter
**Goal:** As the USER, I want to describe an ITEM with formatted Contents and colored TAGs, manage the global TAG set, and find ITEMs on the BACKLOG by fuzzy text and `#tag`, so that ITEMs carry the detail I need and I can find any of them quickly.
**Mode:** mvp
**Depends on**: Phase 3
**Use cases**: Add TAG to ITEM; Remove TAG from ITEM; Order TAGs, Manual Ordering; Edit ITEM Contents; Filter BACKLOG; Show SETTINGS PAGE (TAG list); Create new TAG; Edit TAG; Delete TAG; Open ITEM for Editing (filter reset); `architectural-decisions.md` §1.4 (Contents format) and §1.4a (fuzzy contract); `ui-ux-specs.md` §1.2, §2.3, §2.4, §2.6
**Requirements**: ITEM-03, ITEM-04, ITEM-05, ITEM-06, ITEM-23, SETT-01, SETT-05, SETT-06, SETT-07, BKLG-11, BKLG-12, BKLG-13, BKLG-14, BKLG-15, STORE-04, INTEG-04, UI-05
**Success Criteria** (what must be TRUE):
  1. In the tag bar the USER types `#name`, picks a suggestion or ends the name with space, Tab or Enter; an unknown name creates the TAG with an unused random color; the "×" on a badge removes it from the ITEM only; dragging a badge reorders the ITEM's TAGs; badge text is always readable against its color; the TAGs are saved with the ITEM and shown on its BACKLOG card.
  2. The USER edits Contents as rich text (bold, italic, underline, text color, background color), inserts or edits an embedded link with `Ctrl+K` (caption and target both required), and finds text, formatting and embedded links intact after Save and after relaunching the app; Up and Down move focus between Title, Description, Tags and Contents as specified.
  3. The SETTINGS PAGE shows the Data Path and the alphabetically sorted TAG set as colored badges (or an empty-state message); the USER creates a TAG (no spaces, unique case-insensitively; an existing name just recolors it), renames or recolors it (all OPEN and SCHEDULED ITEMs update without changing their LastModifiedDate or position), and deletes it (confirmation when active ITEMs carry it; archived ITEMs untouched); each of these is undoable with the session history.
  4. The USER filters the BACKLOG with free text (typos, partial words and any word order still match) and `#tag` tokens (all must match), results ranked by relevance with Title above Description and Contents and embedded link text not searched; typing `#` suggests TAGs; "Clear" or `Esc` restores the full BACKLOG; "Default order" and dragging are disabled while results are shown; an unmatched filter shows a "no matching items" message distinct from the empty-BACKLOG message; leaving the BACKLOG PAGE, including to the ITEM PAGE, resets the filter.
**Plans**: 14/14 plans complete

Plans:
- [x] 04-01-PLAN.md — Spike as production code: RichTextBox Contents editor, FlowDocument XAML storage behind a Core whitelist, one page step per visit (wave 1)
- [x] 04-02-PLAN.md — Core search: filter grammar, in-house fuzzy scorer with named constants, ranking, TAG prefix suggestions (wave 1)
- [x] 04-03-PLAN.md — Core TAG service: create/recolor, rename, delete in one transaction each, session steps with confirmation metadata (wave 1)
- [x] 04-04-PLAN.md — Readable TAG badges (WCAG contrast), TAG palette and unused random colors, the phase's registry rows and pinned icons (wave 1)
- [x] 04-05-PLAN.md — SETTINGS TAG list: badges, New TAG / Edit TAG dialog, Delete with confirmation, Ctrl+N router, undo/redo (wave 2)
- [x] 04-12-PLAN.md — Contents hardening: whitelist reject corpus, XmlReader plain text, unreadable stored Contents, plain-text paste (wave 2)
- [x] 04-06-PLAN.md — BACKLOG filter: fuzzy text and #tag, gating while filtered, no-match message, colored card badges (wave 3)
- [x] 04-08-PLAN.md — Contents toolbar and embedded links: Ctrl+K link dialog, bold/italic/underline, text and background colors (wave 3)
- [x] 04-14-PLAN.md — Filter #tag suggestions in the shared popup, Esc order, re-evaluation after Undo/Redo, reset on leaving the page (wave 4)
- [x] 04-07-PLAN.md — ITEM PAGE tag bar: #name entry, implicit TAG creation, suggestions, add page step (wave 5)
- [x] 04-13-PLAN.md — Remove TAG with the badge "×", implicit TAGs survive Discard, Save validation of Tags (wave 6)
- [x] 04-09-PLAN.md — TAG badge drag reorder and the Up/Down focus map with the Contents caret rules (wave 7)
- [x] 04-10-PLAN.md — Smoke scenarios SettingsTags and Filter on the published exe (wave 8)
- [x] 04-11-PLAN.md — Smoke scenarios Tags and Contents, USER-run smoke All, phase spec write-back list (wave 9)
**UI hint**: yes

### Phase 5: LINKs & Windows Integration
**Goal:** As the USER, I want to attach files, folders, web pages and Outlook emails to an ITEM by drag and drop (or create a new Word note) and open any of them with one click, so that every ITEM connects to the rest of my work.
**Mode:** mvp
**Depends on**: Phase 4
**Use cases**: Add LINK to ITEM (Manual); Add LINK to ITEM (Drag and Drop); Create FILE and add LINK; Edit LINK; Remove LINK from ITEM; Order LINKS, Manual Ordering; Open LINK; Delete or Archive ITEM (Delete with managed files, 3a.2-3a.5, 3a.3a); Save ITEM (3a); Close ITEM PAGE (2b.3, 2b.3a); `architectural-decisions.md` §1.5; `ui-ux-specs.md` §2.4
**Requirements**: ITEM-11, ITEM-12, ITEM-13, ITEM-14, ITEM-15, ITEM-16, ITEM-17, ITEM-18, ITEM-19, ITEM-20, BKLG-08, INTEG-01, INTEG-02
**Success Criteria** (what must be TRUE):
  1. The USER adds a LINK manually (Caption and Target both required, duplicates allowed), edits its Caption and Target without changing its position, removes it (for a managed file choosing between deleting the file on Save or keeping it), and reorders LINKs by dragging the grip handle with `Esc` cancelling the drag; each LINK shows as a clickable caption.
  2. The USER drops one file, folder, URL or Outlook email on the Links control and a LINK appears; multiple or unsupported drops are rejected with a message; a dropped Outlook email is saved as an `.eml` copy under `Files\<YYYY>\<MM>\` with a path relative to the Data Path, and cancelling the dialog leaves no copy.
  3. The USER clicks "New document" and a new `.docx` note is stored as a managed file, opened in the associated application and added as a LINK; creating it empties the page history.
  4. One click on a LINK caption or on an embedded link in Contents opens a URL in the default browser, a folder in Explorer and a file in its associated application through the operating system (managed files resolve against the Data Path, no application is hardcoded); a missing target, a missing association or a launch failure shows an error and leaves the ITEM and its draft unchanged.
  5. Discarding on close deletes the managed files created since the last save, and Save deletes the files staged for removal, reporting any it cannot delete; deleting an ITEM that has managed files offers "Delete ITEM and files", "Delete ITEM only" or "Cancel" and reports files left on disk.
**Plans**: 18/18 plans complete

Plans:
**Wave 1**
- [x] 05-01-PLAN.md — Stored Contents hardening: per-element attribute value allowlist, auditor probes, Save validates Contents (D-15, R-1, R-4) (wave 1)
- [x] 05-02-PLAN.md — Target policy in Core (TargetClassifier, ManagedPath, LinkRules, ExecutableTypes) and the D-02 rule in the Ctrl+K link dialog (wave 1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 05-03-PLAN.md — Links control: add and edit LINKs by hand, Save writes and validates Links (wave 2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 05-15-PLAN.md — Links control look: kind icons (pinned Heroicons), target tooltip, scrolling list, the six registry rows, Tab stops (wave 3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 05-04-PLAN.md — Open a LINK with one click: TargetOpener, association pre-check, final-path check (wave 4)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 05-05-PLAN.md — Ctrl+Click on embedded links, hand cursor and tooltip; INTEG-01 source scan (wave 5)
- [x] 05-06-PLAN.md — Reorder LINKs by the grip handle, every cancel path (wave 5)
- [x] 05-16-PLAN.md — "Open this file?" for code-running files, Cancel focused; no open outcome touches the draft (wave 5)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 05-07-PLAN.md — Drop one file, folder or URL on the Links control; USER confirms the e-mail packages (checkpoint) (wave 6)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 05-08-PLAN.md — Remove LINK: the "x" and the two-choice confirmation, every removal edge (wave 7)
- [x] 05-10-PLAN.md — MSG to EML converter: MsgReader + MimeKitLite pinned, fixtures, THIRD-PARTY-LICENSES, publish (wave 7)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 05-17-PLAN.md — Remove a managed LINK: three choices, staged deletion in the draft, Undo unstages, Save no-op ignores the staging (wave 8)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 05-09-PLAN.md — Save deletes staged managed files after the record; ManagedFileStore (wave 9)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 05-11-PLAN.md — Delete ITEM with managed files: three-choice dialog, record first, leftovers reported (BKLG-08) (wave 10)
- [x] 05-12-PLAN.md — New document (.docx) in managed storage, opened and linked; Save empties the created-files set (wave 10)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 05-13-PLAN.md — Drop an Outlook email: virtual .msg/.eml read in memory, .eml at Confirm, 5a, temp-folder rule, drop-format logger (wave 11)
- [x] 05-18-PLAN.md — Discard deletes the managed files created since the last save, leftovers reported (ITEM-20) (wave 11)

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 05-14-PLAN.md — Smoke scenario Links, USER-run smoke All, phase spec write-back list and human checks (wave 12)
**UI hint**: yes

### Phase 6: Archive & Settings Completion
**Goal:** As the USER, I want to browse, search, reopen and export my completed ITEMs and to move my data folder safely, so that I keep a trace of what I have done and can relocate my data without losing anything.
**Mode:** mvp
**Depends on**: Phase 5
**Use cases**: Show ARCHIVE PAGE; Open ITEM for Viewing; Reopen ITEM; Filter ARCHIVE; Export ARCHIVE; Change Data Path (including 3b/7a); Edit TAG (archived ITEMs, neutral color); Close ITEM PAGE (read-only origin); Start APPLICATION (3b recovery); `ui-ux-specs.md` §2 (full Action Registry), §2.5, §2.6
**Requirements**: ARCH-01, ARCH-02, ARCH-03, ARCH-04, ARCH-05, ARCH-06, ARCH-07, ARCH-08, SETT-02, SETT-03, SETT-04, UI-06, UI-07
**Success Criteria** (what must be TRUE):
  1. The ARCHIVE PAGE lists every ARCHIVED ITEM as a card with its ArchivedDate, most recent first (or an empty-state message); double-clicking a card opens the ITEM read-only, with all modifying actions disabled and Open LINK still working, and Close returns to the ARCHIVE PAGE; an archived ITEM keeps its TAG names and a TAG that no longer exists shows in a neutral color.
  2. The USER reopens an archived ITEM after a confirmation: it returns OPEN at the first BACKLOG position with any missing TAGs re-created, and the reopen is undoable; the USER filters the ARCHIVE with the same fuzzy text and `#tag` rules and sorts by Archive date or Relevance, and both reset on leaving the page.
  3. The USER exports the archived ITEMs of an inclusive date range to one JSON or DOCX file chosen in Save As (suggested name `Todo2026-archive-<From>_<To>.<ext>`): JSON holds all data fields with Contents as `text` and `html`, DOCX has one section per ITEM preserving formatting and links; the USER may delete the exported ITEMs afterwards with an extra confirmation, a DOCX data-loss warning and the managed-files choice; the export itself leaves the histories untouched.
  4. The USER changes the Data Path on the SETTINGS PAGE and, after a Move/Cancel confirmation, all data and managed files move all-or-nothing and `settings.yaml` is updated (the move empties the session history); an invalid, nested, same or already-populated target is rejected with an error and nothing changes; when the current Data Path is unavailable the USER can switch to a folder, even one with existing data, without moving anything, and the app reloads and Backlog and Archive become usable again.
  5. Every action in the Action Registry exists with its specified trigger, shortcut and label, and every operation of the app is reachable from the keyboard where practical (checked across all pages as the last step of the project).
**Plans**: 26/26 plans complete

Plans:
**Wave 1**
- [x] 06-01-PLAN.md — ARCHIVE PAGE list from a Core service (ordering, virtualized cards, empty state, neutral badge) and the ARCHIVE / Change Data Path registry rows (wave 1)
- [x] 06-02-PLAN.md — Core Contents walker, html fragment and JSON export writer; three pinned icons (wave 1)

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 06-03-PLAN.md — Open ITEM for Viewing: ITEM PAGE mode, read-only pill, Close back to a fresh ARCHIVE without asking (wave 2)
- [x] 06-04-PLAN.md — DOCX export with the pinned Open XML SDK, schema-validated (wave 2)

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 06-05-PLAN.md — Read-only ITEM PAGE: every modifying field control disabled, links still open, Tab cycle (wave 3)
- [x] 06-06-PLAN.md — Reopen ITEM: confirmation, one transaction, TAGs re-created, undoable step, focus (wave 3)
- [x] 06-07-PLAN.md — App reloader and the switch from an unavailable Data Path (3b/7a), 2a checks, Browse (wave 3)

**Wave 4** *(blocked on Wave 3 completion)*
- [x] 06-08-PLAN.md — Filter ARCHIVE: shared TAG rule, fuzzy text, sort toggle, suggestions, reset on re-entry (wave 4)
- [x] 06-09-PLAN.md — Keyboard path to open a card (ARCHIVE and BACKLOG), C-2 Tab-stop rule (wave 4)
- [x] 06-10-PLAN.md — Move the Data Path all-or-nothing: 2b/2c refusals, Move confirmation, busy dialog, copy/verify rollback (wave 4)

**Wave 5** *(blocked on Wave 4 completion)*
- [x] 06-11-PLAN.md — Export ARCHIVE end to end: dialog, Save As, JSON/DOCX write, informational notice (wave 5)
- [x] 06-14-PLAN.md — Change Data Path 3a (no data), settings-write rollback, old-data leftovers, parent target (wave 5)

**Wave 6** *(blocked on Wave 5 completion)*
- [x] 06-12-PLAN.md — Export busy state, failure matrix 6a, session folder memory (wave 6)

**Wave 7** *(blocked on Wave 6 completion)*
- [x] 06-13-PLAN.md — Delete the exported ITEMs: DOCX warning, confirmations, managed files, second deletion path (wave 7)

**Wave 8** *(blocked on Wave 7 completion)*
- [x] 06-15-PLAN.md — Hardening: first window fits its monitor; WPF tests independent of the foreground (wave 8)
- [x] 06-16-PLAN.md — Hardening: Phase 2 WR-06, IN-06, IN-07 (navigation guards, isolated history subscribers) (wave 8)
- [x] 06-17-PLAN.md — Hardening: Phase 4 IN-01, IN-02, IN-04 (invisible characters in TAG names, badge color, Tab in the tag bar) (wave 8)

**Wave 9** *(blocked on Wave 8 completion)*
- [x] 06-18-PLAN.md — Hardening: Phase 4 WR-03, WR-04, IN-05; SC-10 closed (wave 9)
- [x] 06-19-PLAN.md — Hardening: Phase 5 IN-01, IN-04 (.lnk), In-Reply-To/References (wave 9)
- [x] 06-20-PLAN.md — Hardening: Phase 5 IN-02, IN-03, IN-06, IN-07, IN-08; focus off a text field at a LINK grip drag (wave 9)

**Wave 10** *(blocked on Wave 9 completion)*
- [x] 06-21-PLAN.md — Audit fix: keyboard access of the Contents color palettes (wave 10)
- [x] 06-22-PLAN.md — Audit fix: accessible names and fresh UI Automation children of every dynamic list (wave 10)

**Wave 11** *(blocked on Wave 10 completion)*
- [x] 06-23-PLAN.md — Action Registry conformance (use cases, spec, registry) and the in-process keyboard audit per page and dialog (wave 11)

**Wave 12** *(blocked on Wave 11 completion)*
- [x] 06-24-PLAN.md — Smoke scenarios Archive and Export with real input (wave 12)

**Wave 13** *(blocked on Wave 12 completion)*
- [x] 06-25-PLAN.md — Smoke scenarios DataPath and KeyboardAudit with real input (wave 13)

**Wave 14** *(blocked on Wave 13 completion)*
- [x] 06-26-PLAN.md — Published-build run of all 23 scenarios, USER hands-off smoke (checkpoint), phase spec write-back list (wave 14)
**UI hint**: yes

## Cross-Cutting Conventions

These apply to every phase and are not repeated in each one. Requirements are mapped to exactly one phase (the first that can deliver them); the clauses below say where later phases extend them.

- **Action Registry (UI-06, UI-07):** every `<Action:...>` a phase introduces ships with the trigger, shortcut and label of `ui-ux-specs.md` §2 and is keyboard reachable where practical. Phase 1 supplies the mechanism; Phase 6 audits the whole registry.
- **Design tokens (UI-01):** views never hardcode colors, radii, spacing or font sizes; they use the tokens established in Phase 1.
- **Session history (APP-05 to APP-08):** owned by Phase 2. Each phase that adds a session-history step (Create/Edit/Delete TAG in Phase 4, Reopen in Phase 6) or a not-undoable change that must empty a history (Save in Phase 3, Create FILE in Phase 5, Change Data Path in Phase 6; Export changes nothing) implements that clause as part of its own acceptance. Such steps also carry the Undo/Redo confirmation metadata of plans 02-12/02-13 (the page they are made on; the ITEM or TAG an Undo or Redo removes), so Undo of Create TAG and Redo of Delete TAG ask first (flows 1b; Phase 2 proves the TAG branch only with synthetic steps).
- **Atomicity (STORE-02, STORE-05):** every phase that writes data does so transactionally; deleting an ITEM, TAG or file is always an explicit USER choice.
- **Use cases as acceptance criteria:** every plan cites the use case(s) it realizes (`architectural-decisions.md` §1.7).
- **Spec write-back:** decisions the specs leave open (DOCX generation library in Phase 6, Outlook email conversion in Phase 5, component-level design choices) are raised as one-point-at-a-time decision requests with a spec diff, and recorded in `.specs/` with a `version` bump after the USER confirms (root `CLAUDE.md`).

## Progress

**Execution Order:**
Phases execute in numeric order: 1 → 2 → 3 → 4 → 5 → 6

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Walking Skeleton | 7/7 | Complete    | 2026-11-11 |
| 2. Backlog Core | 15/15 | Complete    | 2026-11-15 |
| 3. ITEM Page Core | 9/9 | Complete | 2026-11-18 |
| 4. Rich Contents, TAGs & Filter | 14/14 | Complete    | 2026-11-23 |
| 5. LINKs & Windows Integration | 18/18 | Complete    | 2026-11-27 |
| 6. Archive & Settings Completion | 26/26 | Complete    | 2026-12-04 |
