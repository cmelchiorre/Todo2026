---
id: system-use-cases
title: Todo26 System Use Cases
status: consolidated           # draft | in-review | consolidated | frozen
version: 1.69
owners: [Christian Melchiorre]
contributors: [Christian Melchiorre]
language: en
normative: true
last-updated: 2026-12-05
---

# 0. Document Scope

## 0.1 Purpose

This document describes **how actors achieve their goals through the system**. It identifies the actors, lists the use cases at **user-goal level**, and specifies for each one the observable interaction — from trigger to outcome — through a main flow plus alternative and exceptional flows.

Use cases describe the system as a **black box**: what the actor does and what the system observably does in response, not how the system works inside.

Each use case is written as an **executable specification**: precise enough that an AI agent can generate implementation and tests from it and a stakeholder can validate it, yet light enough to remain readable — one goal, observable steps, explicit outcomes.

This document describes one system:

- **System:** Todo26 (executable Todo2026), a single-user Windows desktop to-do manager.
- **Primary actors:** the USER, the only human actor, and the SYSTEM, the application (see `entity-model.md` §1).
- **Scope:** every goal of the USER on the application: start, Undo/Redo, BACKLOG PAGE, ITEM PAGE, ARCHIVE PAGE and SETTINGS PAGE.

# 1. Use Cases, APPLICATION

## Start APPLICATION

**Description:**
* The USER launches the application, which loads its data and shows the BACKLOG PAGE.

**Preconditions:**
* None.

**Main Flow:**
1. The USER launches the application.
2. The SYSTEM reads `settings.yaml` and resolves the Data Path (see *Change Data Path*).
3. The SYSTEM loads the ITEMs and the global set of available TAGs from the Data Path.
4. The SYSTEM shows the DASHBOARD with the BACKLOG PAGE as the active view, as in *Show BACKLOG PAGE*.

**Alternate Flows:**
* 2a. `settings.yaml` does not exist (first run): the SYSTEM uses the default Data Path and creates `settings.yaml` holding it.
* 2b. `settings.yaml` exists but cannot be read or is not valid: the SYSTEM displays an error notification, uses the default Data Path for this session and does not overwrite the file.
* 3a. The Data Path folder does not exist (first run): the SYSTEM creates it, with an empty set of ITEMs and TAGs, and continues at step 4; the BACKLOG PAGE shows its empty-state message.
* 3b. The Data Path is unavailable (e.g. folder missing after having been in use, drive disconnected, no read/write permission) or its data cannot be read: the SYSTEM displays an error notification stating the path and the cause, and makes the SETTINGS PAGE the active view (see *Show SETTINGS PAGE*), so that the USER can change the Data Path. No data is created, modified or deleted.

**Postconditions:**
* *Loaded*: the BACKLOG PAGE is the active view and shows the persisted data; nothing is changed.
* *First run*: `settings.yaml` and an empty data store exist.
* *Data unavailable*: the SETTINGS PAGE is the active view; no data was touched.

**Additional Information:**
* Starting the application never reorders the BACKLOG and never modifies ITEMs: the persisted current ordering is loaded as stored.
* While the Data Path is unavailable (3b), the BACKLOG PAGE and the ARCHIVE PAGE are not usable; the USER leaves this state by *Change Data Path* (alternate flow 3b, which switches the Data Path without moving data) or by restarting the application.
* Which page-level elements disable navigation in this state is specified in `ui-ux-specs.md`.

## Undo Last Change

**Description:**
* The USER reverts the most recent undoable change, one step at a time. There are two separate histories: the *session history*, which holds the changes made on the BACKLOG PAGE, the ARCHIVE PAGE and the SETTINGS PAGE, and the *page history*, which holds the unsaved edits of the ITEM PAGE.

**Preconditions:**
* Either the BACKLOG PAGE, the ARCHIVE PAGE or the SETTINGS PAGE is the active view and the session history contains at least one step;
* or the ITEM PAGE is the active view, in editable mode, and the page history contains at least one step.

**Main Flow:**
1. The USER triggers <Action:Undo>.
2. The SYSTEM restores the data to the state it had before the most recent step of the applicable history: the ITEMs, TAGs and current ordering for the session history, the draft of the ITEM for the page history.
3. The SYSTEM persists the restored data. For the page history there is nothing to persist: the draft stays unsaved (see *Save ITEM*).
4. The SYSTEM refreshes the active view to show the restored data.

**Alternate Flows:**
* 1a. The applicable history has no step to undo: <Action:Undo> is not available and nothing happens.
* 1b. The step belongs to the *session history* and (a) was made on a page other than the active one, or (b) its reversal removes an ITEM or a TAG (undoing *Create New ITEM* or *Create new TAG*): before step 2 the SYSTEM asks for confirmation, naming the step and, for (b), the entity that will be removed. If the USER cancels, nothing happens and the history is unchanged.
* 3a. The restored data cannot be persisted: the SYSTEM displays an error notification; the data and the history are as before the Undo. This includes a step that can no longer be applied, e.g. undoing *Delete TAG* after a TAG with the same name was created again; the history keeps the step. The Undo of a *Reopen ITEM* step also fails, and keeps the step, when a TAG it re-created was renamed, recolored or deleted since; its Redo fails when a TAG with that name exists again.

**Postconditions:**
* *Undone*: the data is as it was before the reverted step; the step becomes available to *Redo Last Undone Change*.
* *Failure*: the data and the history are unchanged.

**Additional Information:**
* A step of the *session history* is a completed *Toggle ITEM Status*, *Unschedule All ITEMs* (the whole batch is one step), *Delete or Archive ITEM* (Archive), *Create New ITEM*, *Order BACKLOG, Default Ordering*, *Order BACKLOG, Manual Ordering* (each move is one step), *Reopen ITEM*, *Create new TAG*, *Edit TAG*, or *Delete TAG*.
* A step of the *page history* is one edit of the unsaved draft made through the use cases of §3 (including the staging of a LINK removal), since the page was opened or since the last *Save ITEM*.
* Not undoable, because they need a deliberate commit or act outside the application data: *Save ITEM*, *Delete or Archive ITEM* (Delete), *Delete ARCHIVED ITEM*, *Change Data Path*, *Export ARCHIVE*, *Create FILE and add LINK*.
* A not undoable change that modifies the data empties the history it would otherwise contradict, so that an Undo can never overwrite later work: *Save ITEM* empties both histories (except the first save of a new ITEM, see *Create New ITEM*), *Delete or Archive ITEM* (Delete), *Delete ARCHIVED ITEM* and *Change Data Path* empty the session history, *Create FILE and add LINK* empties the page history. *Export ARCHIVE* changes no data and leaves the histories as they are.
* Closing the ITEM PAGE ends the page history (see *Close ITEM PAGE*); opening it starts an empty one. The session history is not affected by opening or closing the ITEM PAGE, but is not available while the ITEM PAGE is the active view.
* Both histories live in the current session only: they are empty at *Start APPLICATION* and lost when the application closes.
* Each history is bounded; its depth is an implementation choice, but not less than 20 steps (default: 50). When the limit is reached, the oldest step is dropped.
* The session history is shared by the BACKLOG, ARCHIVE and SETTINGS PAGES and is not reset when the USER changes page. Each step records the page on which it was made, which is what flow 1b(a) compares against.
* A step is named for the USER as "<verb> '<Title>'", with the Title shortened to 40 characters; the verbs are Create, Archive, Move, Default order, Schedule, Unschedule and Reopen. The step of *Unschedule All ITEMs* is named "Unschedule all", with no Title. A Reopen step records the ARCHIVE PAGE as its page. A step of a TAG change is named "Create TAG", "Edit TAG" or "Delete TAG", followed by the TAG name (the name after the edit for Edit TAG). The confirmation of flow 1b applies to the session history only, never to the page history of the ITEM PAGE.
* Undoing or redoing a step scrolls the affected ITEM into view and highlights it briefly.
* A confirmed Undo (Redo) runs only if the step named in the confirmation is still the next one; if the history changed or was emptied while the confirmation was open, confirming changes nothing and shows no message. Undo and Redo do nothing, and open no confirmation, while the ITEM PAGE is the active view or another dialog is open, however they are triggered.
* An active filter on the BACKLOG PAGE or the ARCHIVE PAGE remains in effect and is re-evaluated on the restored data.
* How the page history and the standard undo of a focused text field work together on the ITEM PAGE, which UI element and which keyboard shortcut realize the action, is specified in `ui-ux-specs.md`.

## Redo Last Undone Change

**Description:**
* The USER re-applies the step most recently reverted by *Undo Last Change*, in the same history.

**Preconditions:**
* The same page conditions as *Undo Last Change*, and the applicable history has at least one undone step.

**Main Flow:**
1. The USER triggers <Action:Redo>.
2. The SYSTEM restores the data to the state it had after the most recently undone step of the applicable history.
3. The SYSTEM persists the restored data (nothing to persist for the page history).
4. The SYSTEM refreshes the active view to show the restored data.

**Alternate Flows:**
* 1a. There is no step to redo: <Action:Redo> is not available and nothing happens.
* 1b. Same confirmation as *Undo Last Change* 1b: the step belongs to the *session history* and (a) was made on a page other than the active one, or (b) redoing it removes an ITEM or a TAG (redoing *Delete TAG*).
* 3a. The restored data cannot be persisted: the SYSTEM displays an error notification; the data and the history are as before the Redo. This includes a step that can no longer be applied (see *Undo Last Change* 3a); the history keeps the step.

**Postconditions:**
* *Redone*: the data is as it was after the re-applied step; the step is again available to *Undo Last Change*.
* *Failure*: the data and the history are unchanged.

**Additional Information:**
* Completing a new step in a history discards the undone steps of that history that could be redone.
* Scope, exclusions, reset rules, session lifetime and depth are those of *Undo Last Change*.


# 2. Use Cases, BACKLOG PAGE

**BACKLOG PAGE, shared behavior:**

The BACKLOG PAGE lists the ITEMs whose Status is OPEN or SCHEDULED as cards, see *Show BACKLOG PAGE*. It is the only page from which ITEMs are created, ordered, archived or deleted, and from which the ITEM PAGE is opened in editable mode.

**Current ordering:** the BACKLOG has one persisted sequence of ITEMs, the *current ordering*. It changes only through *Order BACKLOG, Default Ordering*, *Order BACKLOG, Manual Ordering*, and the actions that add or remove an ITEM (*Create New ITEM* inserts it first; *Delete or Archive ITEM* removes it, leaving the others in their relative order). All other actions — toggling Status, editing and saving an ITEM — never reorder the BACKLOG. Use cases that refer to the current ordering mean this sequence.

**Filtered state:** filtering (see *Filter BACKLOG*) only narrows what is displayed; it is not persisted and does not alter the current ordering. Every exit from the BACKLOG PAGE cancels it: on return, the full BACKLOG is shown with an empty filter field.

**Card interaction:** an interactive element of a card that has its own action (e.g. the Archive/Delete control, a TAG badge) performs that action instead of opening the ITEM, see *Open ITEM for Editing*.

## Show BACKLOG PAGE

**Description:**
* Activate the BACKLOG PAGE.

**Preconditions:**
* None.

**Main Flow:**
1. The USER selects <Action:Dashboard.ShowBacklog> in the DASHBOARD main menu.
2. The SYSTEM makes the BACKLOG PAGE the active view.
3. The SYSTEM shows the BACKLOG as a scrollable list of ITEMs: every ITEM whose Status is OPEN or SCHEDULED, in the persisted current ordering (see *Order BACKLOG, Default Ordering* and *Order BACKLOG, Manual Ordering*).
4. Each ITEM is presented as a card showing:
   - the ITEM's Title;
   - the ITEM's Description, below the Title;
   - the ITEM's Tags, one badge per TAG;
   - the expiration status of the ITEM's Deadline and Reminder;
   - a control for <Action:Backlog.ArchiveOrDelete>.
   - the ITEM's Status, shown as change in the card background

**Alternate Flows:**
* 3a. No ITEM has Status OPEN or SCHEDULED: the SYSTEM shows a short empty-state message in place of the list; the PAGE remains the active view and usable.


## Order BACKLOG, Default Ordering

**Description:**
* Reset the ordering of the BACKLOG to the default criteria.

**Preconditions:**
* The BACKLOG PAGE is the active view.

**Main Flow:**
1. The USER executes <Action:Backlog.ApplyDefaultOrder> on the BACKLOG PAGE.
2. The SYSTEM reorders the ITEMs of the BACKLOG using the following criteria, applied in this order:
   - **1st** — ITEMs with Status SCHEDULED come before ITEMs with Status OPEN.
   - **2nd** — ITEMs whose Deadline is expired come before ITEMs whose Deadline is not expired.
   - **3rd** — ITEMs whose Reminder is expired come before ITEMs whose Reminder is not expired.
   - **4th** — higher Priority comes before lower Priority (Highest, High, Medium, Low).
   - **5th** — ties keep their relative position in the current ordering.
3. The SYSTEM persists the resulting sequence as the current ordering.

**Alternate Flows:**
* 2a. The BACKLOG is empty or already in the order the criteria produce: nothing is written and no step is recorded in the session history.

**Postconditions:**
* The current ordering is the sequence produced by the criteria above.

**Additional Information:**
* "Expired" is evaluated against the local calendar date at the moment the action runs.



## Order BACKLOG, Manual Ordering

**Description:**
* The USER manually reorders the ITEMs of the BACKLOG.

**Preconditions:**
* The BACKLOG PAGE is the active view.

**Main Flow:**
1. The USER triggers <Action:Backlog.MoveItem>, specifying an ITEM and a target position.
2. The SYSTEM places the ITEM at the target position, shifting the ITEMs between its previous and new position by one.
3. The SYSTEM persists the resulting sequence as the current ordering.

**Alternate Flows:**
* 1a. The target position is outside the range `0 … N-1`, where N is the number of ITEMs in the BACKLOG: the SYSTEM rejects the command; the ordering is unchanged.
* 1b. The USER cancels the drag with `Esc`, or drops the ITEM at the position it already occupies: nothing is written and no step is recorded in the session history.
* 1c. The BACKLOG changes during the drag (Undo, Redo) or a dialog opens: the drag ends without moving the ITEM and no step is added.

**Postconditions:**
* The moved ITEM occupies the target position in the current ordering.

**Additional Information:**
* The target position is the zero-based index the ITEM occupies in the resulting list of BACKLOG ITEMs.


## Filter BACKLOG

**Description:**
* The USER narrows the BACKLOG to the ITEMs matching free text and/or TAGs entered in the filter field, ordered by relevance, and can return to the full BACKLOG.

**Preconditions:**
* The BACKLOG PAGE is the active view.

**Main Flow:**
1. The USER enters text in the filter field of the BACKLOG PAGE. The text may contain plain words or phrases and TAG tokens, interspersed in any order.
2. The USER triggers <Action:Backlog.Filter>.
3. The SYSTEM evaluates the entered criteria:
   - **TAG tokens** — each token is a `#` at the start of the text or after whitespace, followed by at least one non-whitespace character, ended by whitespace or the end of the text. A `#` inside a word (e.g. `C#`) or alone is free text. An ITEM passes only if it carries **all** the entered TAGs (AND). Each token is matched exactly (case-insensitive) against TAG names.
   - **Free text** — the text outside the TAG tokens is matched in a fuzzy way against the ITEM's Title, Description and Contents (plain text of the Contents; formatting, embedded link captions and targets, and the Links field are not searched). Small typos, partial words and a different word order still match. An ITEM below the similarity threshold is not a match.
4. The SYSTEM replaces the list with the matching ITEMs, as cards (see *Show BACKLOG PAGE*), ordered as follows:
   - free text entered: from most to least relevant; a match in the Title ranks higher than a match in the Description or Contents; ties keep their relative position in the current ordering;
   - only TAGs entered: the ITEMs keep their relative position in the current ordering.
5. The SYSTEM disables <Action:Backlog.MoveItem> and <Action:Backlog.ApplyDefaultOrder> while the filtered results are shown.

**Alternate Flows:**
* 1a. While typing, the USER enters `#`: the SYSTEM suggests the existing TAGs whose names start with the characters typed after `#` (case-insensitive); with no characters after `#`, all TAGs are suggested. Selecting a suggestion (Enter on the highlighted entry, or a click) replaces the `#` token by `#Name` followed by one space and places the caret after it; the USER can continue typing, and the filter is not applied until <Action:Backlog.Filter> is triggered again.
* 1b. The USER triggers <Action:Backlog.Filter:Focus>: the SYSTEM moves the focus to the filter field and selects its whole text. The text, the list and the filter state are unchanged. It does nothing while a dialog is open.
* 2a. The filter field is empty or contains only whitespace: <Action:Backlog.Filter> behaves like <Action:Backlog.Filter:Clear> for the list (see 5a); the field is unchanged.
* 3a. A TAG token matches no existing TAG: the filter does not create the TAG; no ITEM matches.
* 4a. No ITEM matches: the SYSTEM shows a short "no matching items" message in place of the list; the filter remains active and the USER can edit the text or trigger <Action:Backlog.Filter:Clear>. This message is distinct from the empty-BACKLOG message of *Show BACKLOG PAGE*.
* 5a. The USER triggers <Action:Backlog.Filter:Clear>: the SYSTEM empties the filter field, shows the full BACKLOG in the persisted current ordering, and re-enables <Action:Backlog.MoveItem> and <Action:Backlog.ApplyDefaultOrder>.
* 5b. While filtered results are shown, the USER edits the text and triggers <Action:Backlog.Filter> again: the SYSTEM re-evaluates from step 3 on the entered criteria, replacing the previous results.

**Postconditions:**
* The list shows only the ITEMs matching the criteria, in the order of step 4 (or, after Clear, the full BACKLOG in the current ordering).
* The persisted current ordering is unchanged, and so are all ITEM data.

**Additional Information:**
* The filter field and its two actions, <Action:Backlog.Filter> and <Action:Backlog.Filter:Clear>, are in the filtering area of the BACKLOG PAGE.
* <Action:Backlog.Filter:Focus> is available wherever the focus is on the BACKLOG PAGE, the navigation menu included.
* While filtered results are shown, <Action:Backlog.ToggleStatus> and <Action:Backlog.ArchiveOrDelete> remain available. After a status toggle the ITEM stays in the results at its position; after Archive or Delete the ITEM leaves the results. Neither action changes the persisted ordering beyond removing the ITEM when it leaves the BACKLOG.
* The filtered state is not persisted: leaving the BACKLOG PAGE and returning shows the full BACKLOG with an empty filter field (see *Show BACKLOG PAGE*).
* This applies to every way of leaving the BACKLOG PAGE, including the ITEM PAGE opened by *Create New ITEM* and *Open ITEM for Editing*.
* TAG names never contain spaces (see *Add TAG to ITEM*), hence a TAG token cannot be split.
* Free text with no letter or digit (`#` alone, `?!`) leaves the list unfiltered, as an empty query does.
* If the BACKLOG cannot be read when the filter is applied, the SYSTEM shows a notification and the previous list and the previous filter stay.


## Toggle ITEM Status

**Description:**
* Switch the Status of an ITEM in the BACKLOG between OPEN and SCHEDULED.

**Preconditions:**
* The BACKLOG PAGE is the active view.

**Main Flow:**
1. The USER triggers <Action:Backlog.ToggleStatus> on one ITEM in the BACKLOG.
2. The SYSTEM changes the ITEM's Status: OPEN becomes SCHEDULED, SCHEDULED becomes OPEN.
3. The SYSTEM persists the new Status.

**Postconditions:**
* The ITEM's Status is the opposite of its previous value.
* The ITEM's position in the current ordering is unchanged.


## Unschedule All ITEMs

**Description:**
* Set every SCHEDULED ITEM of the BACKLOG back to OPEN.

**Preconditions:**
* The BACKLOG PAGE is the active view.

**Main Flow:**
1. The USER triggers <Action:Backlog.UnscheduleAll>.
2. The SYSTEM asks for confirmation, stating how many ITEMs will be set to OPEN.
3. The USER confirms with <Action:Backlog.UnscheduleAll:Confirm>.
4. The SYSTEM changes the Status of every SCHEDULED ITEM of the BACKLOG to OPEN, including ITEMs hidden by an active filter.
5. The SYSTEM persists the new Statuses.

**Alternate Flows:**
* 1a. No ITEM is SCHEDULED, or a dialog is open: no confirmation is asked, nothing happens and no step is recorded.
* 3a. The USER triggers <Action:Backlog.UnscheduleAll:Cancel>: nothing changes and no step is recorded.
* 5a. The change cannot be persisted: the SYSTEM displays an error notification; no ITEM's Status changes and no step is recorded.

**Postconditions:**
* No ITEM has Status SCHEDULED.
* The current ordering is unchanged.

**Additional Information:**
* After confirming, one <Action:Undo> restores all the Statuses.
* An active filter stays, and the displayed ITEMs keep their positions. The selected card stays selected.


## Delete or Archive ITEM

**Description:**
* The USER removes an ITEM from the BACKLOG, choosing between Archiving it (it leaves the BACKLOG and is kept on the ARCHIVE PAGE) and Deleting it (it is removed from the system for good).

**Preconditions:**
* The BACKLOG PAGE is the active view.
* At least one ITEM is displayed in the BACKLOG.

**Main Flow:**
1. The USER triggers <Action:Backlog.ArchiveOrDelete> on an ITEM of the BACKLOG.
2. The SYSTEM presents a dialog naming the ITEM, explaining the difference in one line ("Archive keeps the ITEM on the ARCHIVE page. Delete removes it for good.") and offering exactly three choices — Archive, Delete, Cancel — of which Archive and Delete are the level-2 actions.
3. The USER selects <Action:Backlog.ArchiveOrDelete:Archive>.
4. The SYSTEM sets the ITEM's Status to ARCHIVED and its ArchivedDate to the current date.
5. The SYSTEM removes the ITEM from the BACKLOG PAGE list, without re-ordering or re-sorting the remaining ITEMs.
6. The SYSTEM makes the ITEM available on the ARCHIVE PAGE.

**Alternate Flows:**
* 3a. The USER selects <Action:Backlog.ArchiveOrDelete:Delete> instead:
  1. If the ITEM has no LINK to a managed LINK file: the SYSTEM permanently deletes the ITEM and all its data; the ITEM appears in neither the BACKLOG nor the ARCHIVE PAGE and cannot be recovered; no further confirmation is requested, the choice in step 2 is the deliberate act.
  2. Otherwise, the SYSTEM first presents a dialog stating that the ITEM has managed files, listing them (file name and LINK Caption), and offering three choices: *Delete ITEM and files*, *Delete ITEM only*, *Cancel*.
  3. *Delete ITEM and files*: the SYSTEM permanently deletes the ITEM and all its data, then the listed files from disk. When the ITEM cannot be deleted (3c), no file is deleted.
  4. *Delete ITEM only*: the SYSTEM permanently deletes the ITEM and all its data; the files stay on disk and are no longer referenced by any ITEM.
  5. *Cancel* or dismissal: as 3b; nothing is changed.
* 3a.3a. A listed file cannot be deleted from disk: the ITEM is deleted anyway; the SYSTEM shows one notice naming each file left on disk with its cause and saying that the ITEM was deleted. A file that no longer exists is ignored.
* 3b. The USER selects <Action:Backlog.ArchiveOrDelete:Cancel> or dismisses the dialog: the SYSTEM closes the dialog without changing anything; the ITEM keeps its Status and its position in the BACKLOG.
* 3c. At the moment of the choice the ITEM is already ARCHIVED (Archive) or no longer exists (Delete): the SYSTEM rejects the action with a calm notice ("The ITEM could not be archived." / "The ITEM could not be deleted.", the cause, "Your data is unchanged."); nothing is changed.

**Postconditions:**
* *Archive*: the ITEM is absent from the BACKLOG and present on the ARCHIVE PAGE, with Status ARCHIVED and ArchivedDate equal to the date of the action.
* *Delete*: the ITEM no longer exists in the system. Its managed files are deleted from disk only if the USER chose *Delete ITEM and files*; otherwise they remain on disk, unreferenced.
* *Cancel*: the ITEM is unchanged and still displayed in the BACKLOG at its previous position.
* In all cases the relative order of the remaining BACKLOG ITEMs is unchanged.

**Additional Information:**
* The dialog exists to make the difference between the two outcomes explicit: Archiving is reversible in principle (the ITEM remains on the ARCHIVE PAGE), Deleting is not.
* Archiving can be reverted by *Undo Last Change*; Deleting cannot, and empties the session history (see *Undo Last Change*).
* The BACKLOG never shows ARCHIVED ITEMs; the ARCHIVE PAGE is the page that lists them.
* The managed files of an ITEM are those referenced by its LINKs through a Target relative to the Data Path (see §3 shared behavior); each file is listed once, even when several LINKs reference it. Archiving never touches them.
* A managed file that a LINK or an embedded link in the Contents of another ITEM also references is neither listed nor deleted. If no managed file remains, the ITEM is deleted as in 3a.1, with no further dialog.
* A LINK whose Target is a complete path is the USER's own file, even when it points into the managed files folder: it is never listed and never deleted with the ITEM.
* A LINK whose managed Target is a folder (for example `Files\2026`) does not reference a managed LINK file: it is never listed and never deleted.
* The application does not track, move or clean up unreferenced files: keeping track of them is the USER's responsibility, outside the application (a "clean up orphaned files" action is a possible future extension).


## Open ITEM for Editing

**Description:**
* The USER opens the ITEM PAGE on a given ITEM of the BACKLOG, in order to see its data and change it.

**Preconditions:**
* The BACKLOG PAGE is the active view.
* At least one ITEM is displayed in the BACKLOG.

**Main Flow:**
1. The USER triggers <Action:Backlog.OpenEditItem> on an ITEM of the BACKLOG.
2. The SYSTEM makes the ITEM PAGE the active view, in editable mode, loading the selected ITEM.
3. The SYSTEM shows the ITEM's current persisted data, ready to be edited.
4. The USER makes the intended changes through the ITEM PAGE actions (see *Use Cases, ITEM PAGE*).

**Alternate Flows:**
* 1a. The USER triggers <Action:Backlog.OpenEditItem> on an interactive element of the card that has its own action — e.g. the Archive/Delete control or a TAG badge: that element's action is performed instead; the ITEM PAGE is not opened.

**Postconditions:**
* The ITEM PAGE is the active view, in editable mode, and displays the selected ITEM.
* Opening the ITEM for editing does not by itself alter the ITEM: its data, its Status, its ArchivedDate and its position in the current ordering are unchanged.
* The BACKLOG is no longer the active view.

**Additional Information:**
* Opening an ITEM for editing is a navigation, not a modification: no edit is implied until the USER performs one of the ITEM PAGE actions.
* While the ITEM PAGE is open for editing, the navigation menu of the DASHBOARD is hidden: the USER returns to the BACKLOG PAGE only through *Close ITEM PAGE*.
* The ITEM PAGE is opened in editable mode only through this use case and *Create New ITEM*; common ITEM PAGE presentation and mode rules are specified in §3.
* How the action is triggered in the user interface (e.g. double-click on the card) is not specified here; it is defined in the Action Registry.


## Create New ITEM

**Description:**
* The USER fills in a new ITEM on the ITEM PAGE; it is created in the BACKLOG when first saved.

**Preconditions:**
* The application is running.
* The BACKLOG PAGE is the active view.

**Main Flow:**
1. The USER triggers <Action:Backlog.CreateItem> on the BACKLOG PAGE.
2. The SYSTEM makes the ITEM PAGE the active view, in editable mode, on a new unsaved draft: Title, Description, Contents, Tags and Links empty; Priority Medium; Deadline and Reminder not set. The focus is in the Title field. Nothing is written.
3. The USER fills in the draft through the ITEM PAGE actions.
4. The USER saves with <Action:EditItem.Save>, <Action:EditItem.SaveAndClose> or <Action:EditItem.Close:Save>.
5. The SYSTEM creates the ITEM from the draft, with Status OPEN, CreatedDate and LastModifiedDate equal to the current date and ArchivedDate not set, inserts it at the first position of the BACKLOG, and persists the ITEM and the resulting ordering.

**Alternate Flows:**
* 4a. The draft Title is blank or whitespace-only: the ITEM cannot be saved, as in *Save ITEM*; no ITEM is created.
* 4b. The USER closes the ITEM PAGE without having changed the draft: it closes without a question; no ITEM is created.
* 4c. The USER closes the ITEM PAGE with a changed draft and chooses Discard (*Close ITEM PAGE* 2b.3): no ITEM is created.
* 5a. The ITEM cannot be persisted: as *Save ITEM* 2a; no ITEM is created and the page stays open with the draft.

**Postconditions:**
* *Saved*: the ITEM exists in the BACKLOG at the first position; the ITEM PAGE shows it as for any ITEM, or has closed.
* *Left unsaved*: no ITEM exists; the BACKLOG is unchanged.

**Additional Information:**
* Creation bypasses the criteria of *Order BACKLOG, Default Ordering*: the new ITEM is always placed first, no re-sorting is triggered, and the existing ITEMs keep their relative order, shifted down by one position.
* The first save is the *Create New ITEM* step of the session history: it can be undone and does not empty either history of earlier session steps (the page history is emptied). Every later save is a *Save ITEM* as for any ITEM.
* TAGs and managed files created from the page behave as for any ITEM: a new TAG stays in the global set, and Discard deletes the files created since the last save.
* The action can also be triggered while filtered results are shown (see *Filter BACKLOG*). The ITEM is inserted first in the persisted BACKLOG ordering regardless of the filter. Opening the ITEM PAGE cancels the filter, as described in the BACKLOG PAGE shared behavior (§2).


# 3. Use Cases, ITEM PAGE


**ITEM PAGE, shared behavior:**

The ITEM PAGE displays one selected ITEM in full. It is opened in **editable** mode from the BACKLOG PAGE, see *Open ITEM for Editing*, or in **read-only** mode from the ARCHIVE PAGE, see *Open ITEM for Viewing*.

The ITEM PAGE shows the ITEM's persisted data: Title, Description, Tags, Priority, Deadline, Reminder, Contents and Links. The field layout is specified in `ui-ux-specs.md` §1.11.

**New ITEM:** until the first save of a new ITEM (see *Create New ITEM*) there is no persisted ITEM. Wherever this section speaks of the persisted ITEM or its persisted data, the initial draft of *Create New ITEM* step 2 applies, and nothing of the ITEM is persisted.

**Page mode:** in read-only mode the ITEM's data is displayed but cannot be changed: the actions that modify the ITEM or its fields are shown disabled, while the actions that do not modify it — e.g. *Open LINK* — remain available. Every use case of this section that modifies the ITEM requires the page to be in editable mode.

**Page mode and origin:** the mode and the originating page always coincide. The ITEM PAGE is opened in editable mode only from the BACKLOG PAGE, through *Open ITEM for Editing* or *Create New ITEM*; it is opened in read-only mode only from the ARCHIVE PAGE, through *Open ITEM for Viewing*. *Close ITEM PAGE* returns to the BACKLOG PAGE from the editable mode and to the ARCHIVE PAGE from the read-only mode.

**Managed LINK files:** files created by the SYSTEM for a LINK — for example, `.eml` copies of emails and `.docx` documents created from the ITEM PAGE — are stored under the Data Path in `Files\<YYYY>\<MM>\`, where `<YYYY>` and `<MM>` are the creation year and month. Each file has a unique name with a kind prefix (`email-` or `note-`), a timestamp, and a short slug. The slug is the lower-case ASCII form of the Caption or subject (accents removed, other characters as single hyphens, at most 40 characters, "untitled" when empty); a name collision adds -2, -3. LINKs to these files store their path relative to the Data Path; all other local file LINKs store absolute paths, and URLs are stored as entered. The SYSTEM resolves relative LINK targets against the Data Path when opening them. Relative paths remain valid when the Data Path folder is moved as a whole. A managed LINK file is never deleted from disk while a LINK of any ITEM, or an embedded link in the Contents of any ITEM, still references it. A file counts as referenced however its relative path is spelled.

## Edit ITEM Title

**Description:**
* The USER changes the Title of the ITEM loaded on the ITEM PAGE. The change is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.EditTitle> on the ITEM PAGE.
2. The SYSTEM makes the Title field editable and displays the ITEM's persisted Title.
3. The USER enters a new Title.
4. The SYSTEM updates the Title in the ITEM PAGE's unsaved draft and displays the new value.

**Alternate Flows:**
* 3a. The USER leaves the Title blank or containing only whitespace: the SYSTEM accepts the value into the draft without showing an error; the page remains editable, and <Action:EditItem.Save> and <Action:EditItem.Close:Save> are disabled until the Title is valid (see *Save ITEM* and *Close ITEM PAGE*).

**Postconditions:**
* The ITEM PAGE's draft contains the new Title.
* The persisted ITEM is unchanged, including its Title, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed.

**Additional Information:**
* Title is a single line of text. Line breaks in pasted text become single spaces when the edit is committed (the field loses focus or another action runs) and again at *Save ITEM*, as in *Create New ITEM*.
* Editing the Title does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*.
* A blank or whitespace-only Title is allowed in the draft but is not valid for saving: while the draft Title is invalid, <Action:EditItem.Save> and <Action:EditItem.Close:Save> are disabled. How the UI signals that the Title is required is defined in the UI/UX specification.
* In read-only mode the Title is displayed but cannot be edited (see §3 shared behavior).


## Edit ITEM Description

**Description:**
* The USER changes the Description of the ITEM loaded on the ITEM PAGE. The change is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.EditDescription> on the ITEM PAGE.
2. The SYSTEM makes the Description field editable and displays the ITEM's persisted Description.
3. The USER enters a new Description, or clears the field.
4. The SYSTEM updates the Description in the ITEM PAGE's unsaved draft and displays the new value.

**Alternate Flows:**
* 3a. The USER clears the Description: the SYSTEM accepts the empty value into the draft; the Description is optional, so the empty value is valid for saving.

**Postconditions:**
* The ITEM PAGE's draft contains the new Description.
* The persisted ITEM is unchanged, including its Description, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed.

**Additional Information:**
* Description is a single line of text. Line breaks in pasted text become single spaces when the edit is committed and again at *Save ITEM*.
* Description is optional: an empty or whitespace-only Description is valid for saving.
* Editing the Description does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*.
* In read-only mode the Description is displayed but cannot be edited (see §3 shared behavior).


## Add TAG to ITEM

**Description:**
* The USER adds a TAG to the ITEM loaded on the ITEM PAGE, either by selecting an existing TAG or by creating a new one. The association between the ITEM and the TAG is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.AddTag> on the ITEM PAGE.
2. The USER types `#` followed by a TAG name in the tag bar.
3. The SYSTEM presents the existing TAGs that match the entered name.
4. The USER triggers <Action:EditItem.AddTag:SelectExisting> for one matching TAG, or types a terminator (space, tab or Enter) after the name; see Alternate Flow 4a.
5. The SYSTEM adds the selected TAG to the ITEM PAGE's unsaved draft and displays it as a colored badge at the end of the tag bar.
6. The SYSTEM resets the tag bar to its empty state, ready for another TAG.

**Alternate Flows:**
* 1a. The USER triggers <Action:EditItem.AddTag:Cancel>: no TAG is added; the tag bar is unchanged.
* 2a. The entered name does not match any existing TAG: The SYSTEM creates the TAG in the global set of available TAGs, assigning it a random color not already used in any of previous TAGs, adds the tag to the ITEM PAGE's unsaved draft, displays it as a colored badge in the tag bar.
* 3a. The selected TAG is already attached to the ITEM: the SYSTEM does not add it again; the tag bar is unchanged.
* 4a. The USER types a terminator (space, tab or Enter) after the name: the SYSTEM takes the characters typed after `#` and before the terminator as the TAG name, which ends the entry. If a TAG with that name exists, the flow continues at step 5 with that TAG; otherwise it continues as in 2a. The terminator is not part of the name. If the name is empty (the terminator follows the `#` directly), nothing is added and the bar stays open.

**Postconditions:**
* The ITEM PAGE's draft contains the added TAG.
* The persisted ITEM is unchanged, including its Tags, LastModifiedDate and position in the BACKLOG ordering.
* If a new TAG was created, it is present in the global set of available TAGs and can be selected on any ITEM.
* No other ITEM field is changed.

**Additional Information:**
* The tag bar is the ITEM PAGE control for entering TAGs. It displays the ITEM's TAGs as colored badges.
* TAG names are matched case-insensitively and ignoring leading and trailing whitespace: "Work", "work" and " Work " are the same TAG. A TAG keeps the capitalization it was created with. This matching rule applies wherever this document says a name "matches" or "already exists" (also in *Create new TAG*).
* A TAG name never contains spaces, because a space (or tab) ends the entry of the name. The `#` is part of the entry syntax in the tag bar, not of the name; the TAG is displayed as a badge showing its name.
* The USER can repeat <Action:EditItem.AddTag> to add more TAGs without leaving the ITEM PAGE.
* A name typed without `#` is taken as if `#` had been typed. After a terminator the tag bar is empty and keeps the focus; Tab on an empty tag bar moves the focus as usual. Whitespace in pasted text ends each name. A name already on the ITEM (3a) also empties the bar. A terminator right after `#` adds nothing and the bar stays as it is.
* Creating a TAG here is not a step of the session history; undoing the add (page history) or discarding the draft leaves the TAG in the global set.
* TAGs are displayed in the order they are added, after the TAGs already attached to the ITEM. Reordering TAGs is <Action:EditItem.ReorderTags>, see *Order TAGs, Manual Ordering*.
* The ITEM–TAG association is persisted only through *Save ITEM* or the Save choice of *Close ITEM PAGE*. A newly created TAG enters the global set of available TAGs when it is created, even if the ITEM draft is later discarded.
* Removing a TAG from the ITEM is specified in *Remove TAG from ITEM*.
* In read-only mode the tag bar is displayed but cannot be changed (see §3 shared behavior).


## Remove TAG from ITEM

**Description:**
* The USER removes a TAG from the ITEM loaded on the ITEM PAGE. The removal of the association between the ITEM and the TAG is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.
* At least one TAG badge is displayed in the tag bar.

**Main Flow:**
1. The USER triggers <Action:EditItem.RemoveTag> on a TAG badge in the tag bar.
2. The SYSTEM removes the TAG from the ITEM PAGE's unsaved draft and removes its badge from the tag bar.
3. The SYSTEM closes the gap left by the removed badge, keeping the remaining TAGs in their current order.

**Postconditions:**
* The ITEM PAGE's draft no longer contains the removed TAG.
* The persisted ITEM is unchanged, including its Tags, LastModifiedDate and position in the BACKLOG ordering.
* The TAG remains in the global set of available TAGs.
* No other ITEM field is changed.

**Additional Information:**
* Removal takes effect immediately in the draft; no confirmation dialog is shown.
* After a removal by click or key the keyboard focus goes to the tag entry.
* Only a TAG badge on the ITEM PAGE exposes <Action:EditItem.RemoveTag>. TAG badges shown elsewhere — e.g. on BACKLOG ITEM cards — do not remove TAGs.
* Removing a TAG from an ITEM never deletes the TAG from the global set of available TAGs: the TAG remains selectable for any ITEM. Deleting a TAG from the global set is a separate SETTINGS PAGE use case (see *Delete TAG*).
* Removing a TAG that was added earlier in the same unsaved draft only drops it from the draft: a TAG that already existed in the global set remains there. 
* The ITEM–TAG association is persisted only through *Save ITEM* or the Save choice of *Close ITEM PAGE*. If the changes are discarded (see *Close ITEM PAGE*), the TAG remains attached to the persisted ITEM.
* The USER can repeat <Action:EditItem.RemoveTag> until the tag bar is empty. Removing all TAGs is valid for saving.
* In read-only mode the tag bar is displayed but cannot be changed (see §3 shared behavior).


## Order TAGs, Manual Ordering

**Description:**
* The USER manually reorders the TAGs of the ITEM loaded on the ITEM PAGE. The new sequence is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.
* At least two TAG badges are displayed in the tag bar.

**Main Flow:**
1. The USER triggers <Action:EditItem.ReorderTags> on a TAG badge in the tag bar to move it to a target position.
2. The SYSTEM places the moved TAG at the target position in the ITEM PAGE's unsaved draft, shifting the intervening TAGs between its previous and new position by one.
3. The SYSTEM updates the tag bar to reflect the new sequence.

**Alternate Flows:**
* 1a. The USER drops the TAG at its current position: the SYSTEM leaves the draft unchanged; the action does not mark the draft as changed.
* 1b. The USER drops the TAG outside the tag bar or cancels the drag operation (e.g. by pressing Escape): the SYSTEM aborts the move; the order of the TAGs in the draft is unchanged.

**Postconditions:**
* The moved TAG occupies the target position in the ITEM PAGE's unsaved draft.
* The persisted ITEM is unchanged, including its Tags, LastModifiedDate and position in the BACKLOG ordering.
* The set of TAGs attached to the ITEM is unchanged; no TAG is created, removed or recolored.
* No other ITEM field is changed.
* *Cancel*: the draft is unchanged.

**Additional Information:**
* The target position is the zero-based index the TAG occupies in the resulting list of TAGs.
* Reordering the TAGs does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*. Discarding the changes (see *Close ITEM PAGE*) restores the persisted order.
* In read-only mode the tag bar is displayed but reordering is disabled (see §3 shared behavior).


## Edit ITEM Contents

**Description:**
* The USER edits the Contents of the ITEM loaded on the ITEM PAGE as rich multiline text, editing text, applying character formatting and embedding links. The change is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.EditContent> on the Contents editor.
2. The SYSTEM places the editing focus in the Contents editor. The editor already displays the ITEM's persisted Contents, with its text, formatting and embedded links, since the ITEM PAGE was opened.
3. The USER edits the Contents using the editor's standard text-editing operations — including selecting text, selecting all, replacing the selection and deleting the selection — and applies character formatting, at minimum bold, italic, underline, text color and text background color.
4. The SYSTEM updates the Contents in the ITEM PAGE's unsaved draft and displays the result.

**Alternate Flows:**
* 3a. The USER triggers <Action:EditItem.EditContent:EditLink> with no embedded link at the current selection or cursor: the SYSTEM presents a link dialog with the caption pre-filled with the current selected text, if any, and a target — a local file path or a URL; on confirmation the SYSTEM inserts the link into the Contents in the draft and displays it; on cancellation or dismissal the Contents are unchanged.
* 3b. The USER triggers <Action:EditItem.EditContent:EditLink> with an embedded link at the current selection or cursor: the SYSTEM presents the link dialog pre-filled with that link's current caption and target; on confirmation the SYSTEM replaces the link in the Contents in the draft and displays it; on cancellation or dismissal the Contents are unchanged.
* 3c. The USER triggers <Action:EditItem.EditContent:BulletedList> or <Action:EditItem.EditContent:NumberedList> on the current line or the selected lines: the SYSTEM turns them into list lines of that kind, switches them from the other kind, or removes their list status when they are already of that kind, leaves the other lines of the list as they were, and displays the result.
* 3d. The USER triggers <Action:EditItem.EditContent:IndentListItem> or <Action:EditItem.EditContent:OutdentListItem> on list lines: the SYSTEM moves them one level deeper or up, gives each level its marker, removes the list status of a first-level line moved up, and displays the result.

**Postconditions:**
* The ITEM PAGE's draft contains the new Contents, including its text, formatting and embedded links.
* The persisted ITEM is unchanged, including its Contents, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed.

**Additional Information:**
* Contents is a multiline rich-text field. Its formatting capabilities include, at minimum, bold, italic, underline, text color and text background color.
* Embedded links are inline elements of the Contents, each consisting of a caption and a target — a local file path or a URL. They are distinct from the ITEM's Links, which are listed separately in the Links field.
* In the link dialog, the caption and the target are both mandatory: the SYSTEM rejects confirmation while either is empty, or while the target is neither a local path nor a URL with the scheme http, https or mailto.
* The editor provides the ordinary text-editing operations of a rich-text editor, including text selection, select all, replacing the selection and deleting the selection. Character formatting commands are provided by the editor component and are not specified here; the list commands and their levels are specified in ui-ux-specs 2.4.
* Editing the Contents does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*. Discarding the changes (see *Close ITEM PAGE*) restores the persisted Contents.
* Contents may be cleared entirely; an empty Contents is valid for saving.
* Text pasted or dropped into the Contents is inserted as plain text; formatting, images and files from other applications are not kept (this also reduces a drag-move of formatted text inside the editor to plain text).
* If the stored Contents cannot be shown with their formatting, the ITEM PAGE shows their plain text and a notification; the stored Contents are kept unchanged until the USER edits them.
* In read-only mode the Contents are displayed with their formatting and embedded links but cannot be changed; embedded links remain available through <Action:EditItem.OpenLink> (see §3 shared behavior and *Open LINK*).


## Edit ITEM Priority

**Description:**
* The USER changes the Priority of the ITEM loaded on the ITEM PAGE. The change is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.EditPriority> on the ITEM PAGE.
2. The SYSTEM makes the Priority selector editable and displays the Priority of the ITEM PAGE's draft as the selected value.
3. The USER selects one of the four Priority values: Highest, High, Medium, Low.
4. The SYSTEM updates the Priority in the ITEM PAGE's unsaved draft and displays the selected value.

**Alternate Flows:**
* 3a. The USER selects the Priority value already in the draft: the SYSTEM leaves the draft unchanged; the value remains selected; the action does not mark the draft as changed.

**Postconditions:**
* The ITEM PAGE's draft contains the selected Priority.
* The persisted ITEM is unchanged, including its Priority, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed.

**Additional Information:**
* Priority is always one of the four values Highest, High, Medium, Low; there is no empty or unset Priority. New ITEMs start at Medium (see *Create New ITEM*).
* Priority is a single value: selecting a value replaces the ITEM's previous Priority in the draft.
* Editing the Priority does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*.
* Priority is a criterion of *Order BACKLOG, Default Ordering*, but saving a Priority change does not reorder the BACKLOG (see *Save ITEM*).
* In read-only mode the Priority is displayed but cannot be changed (see §3 shared behavior).


## Toggle ITEM Status on the ITEM PAGE

**Description:**
* The USER switches the Status of the ITEM loaded on the ITEM PAGE between OPEN and SCHEDULED. The change is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.ToggleStatus> on the ITEM PAGE.
2. The SYSTEM switches the Status of the ITEM PAGE's draft (OPEN becomes SCHEDULED, SCHEDULED becomes OPEN) and updates the Scheduled indicator.

**Postconditions:**
* The ITEM PAGE's draft contains the new Status.
* The persisted ITEM is unchanged, including its Status, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed.

**Additional Information:**
* The toggle is one step of the *page history*: Undo and Redo restore the previous Status.
* The Status is persisted only through *Save ITEM* or the Save choice of *Close ITEM PAGE*. A Save whose only change is the Status keeps the ITEM's LastModifiedDate, like *Toggle ITEM Status* on the BACKLOG.
* Not available in read-only mode (see §3 shared behavior).

## Set ITEM Deadline

**Description:**
* The USER changes or clears the Deadline of the ITEM loaded on the ITEM PAGE. The change is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.SetDeadline> on the Deadline control.
2. The SYSTEM opens a date selection control, showing the Deadline of the ITEM PAGE's draft as the current selection if one is set, or the not-set state otherwise.
3. The USER chooses a date.
4. The SYSTEM updates the Deadline in the ITEM PAGE's unsaved draft and displays the chosen date in the Deadline control.

**Alternate Flows:**
* 1a. A Deadline is set and the USER triggers <Action:EditItem.ClearDeadline>: the SYSTEM clears the Deadline from the ITEM PAGE's unsaved draft without opening the date selection control.
* 2a. The USER triggers <Action:EditItem.SetDeadline:ClearDeadline> from inside the open date selection control: the SYSTEM clears the Deadline from the ITEM PAGE's unsaved draft, closes the date selection control and shows the not-set state in the Deadline control.
* 3a. The USER chooses the date already in the draft: the SYSTEM leaves the draft unchanged; the date remains selected; the action does not mark the draft as changed.
* 3b. The USER dismisses the date selection control without choosing or clearing a date: the draft is unchanged and the Deadline control continues to show the previous value.

**Postconditions:**
* The ITEM PAGE's draft contains the chosen Deadline, or no Deadline if it was cleared.
* The persisted ITEM is unchanged, including its Deadline, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed; in particular, the Reminder is unchanged.

**Additional Information:**
* Deadline is an optional date with no time component. When set, it is considered expired if it is today or earlier; the use case does not prevent choosing a past date.
* The Deadline control displays the ITEM's current Deadline when set, or a not-set state otherwise. When a Deadline is set, the <Action:EditItem.ClearDeadline> is exposed by the UI.
* Selecting <Action:EditItem.SetDeadline> — the displayed date or the not-set state — opens the date selection control, which allows both choosing a date and clearing the current date. The <Action:EditItem.ClearDeadline> clears the Deadline immediately, without opening the date selection control.
* Editing the Deadline does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*.
* Deadline is a criterion of *Order BACKLOG, Default Ordering*, but saving a Deadline change does not reorder the BACKLOG (see *Save ITEM*).
* In read-only mode the Deadline is displayed, but <Action:EditItem.SetDeadline> and <Action:EditItem.ClearDeadline> are shown disabled (see §3 shared behavior).


## Set ITEM Reminder

**Description:**
* The USER changes, clears, or refreshes the Reminder of the ITEM loaded on the ITEM PAGE. The change is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.SetReminder> on the Reminder control.
2. The SYSTEM opens the Reminder editor dialog showing the Reminder date of the ITEM PAGE's draft, or the not-set state, and its recurring interval, or an empty interval.
3. The USER chooses a date and, optionally, enters or clears a recurring interval in whole days. Leaving the interval empty makes the Reminder one-time.
4. The USER confirms the Reminder editor dialog. 
5. The SYSTEM updates the Reminder in the ITEM PAGE's unsaved draft and displays the chosen date and recurrence state in the Reminder control — one-time when no interval is set, recurring with the interval otherwise.

**Alternate Flows:**
* 1a. A Reminder is set and the USER triggers <Action:EditItem.ClearReminder> on the Reminder control: the SYSTEM clears the Reminder — both date and recurring interval — from the ITEM PAGE's unsaved draft without opening the Reminder editor; the Reminder control shows the not-set state.
* 2a. The USER triggers <Action:EditItem.SetReminder.ReminderEditor:ClearReminder> in the open Reminder editor: the SYSTEM clears the Reminder — both date and recurring interval — from the ITEM PAGE's unsaved draft and closes the editor; the Reminder control shows the not-set state.
* 2b. The USER clears the recurring interval field in the open Reminder editor and confirms: the SYSTEM keeps the selected date and makes the Reminder one-time.
* 2c. The current draft Reminder is expired and recurring and the USER triggers <Action:EditItem.RefreshReminder> on the Reminder control: the SYSTEM advances the Reminder date in the draft to the first occurrence strictly after today — the smallest `Date + k × Interval`, with `k ≥ 1`; the recurring interval is unchanged; no editor or date picker opens; the Reminder control shows the new date.
* 3a. The USER enters a recurring interval that is not a whole number of days greater than or equal to 1: the SYSTEM rejects the confirmation and keeps the editor open; the draft is unchanged.
* 3b. The USER confirms with no date selected: the SYSTEM rejects the confirmation and keeps the editor open; the draft is unchanged; a Reminder requires a date.
* 3c. The USER confirms with the same date and recurring interval already in the draft: the SYSTEM leaves the draft unchanged; the action does not mark the draft as changed.
* 3d. The USER cancels or dismisses the Reminder editor: the draft is unchanged.

**Postconditions:**
* The ITEM PAGE's draft contains the chosen Reminder — a date with an optional recurring interval — or no Reminder if it was cleared.
* The persisted ITEM is unchanged, including its Reminder, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed; in particular, the Deadline is unchanged.
* *Refresh*: the draft's Reminder date is the first occurrence strictly after today; the recurring interval is unchanged.
* *Clear*: the draft contains no Reminder.
* *Cancel*: the draft is unchanged.

**Additional Information:**
* Reminder has no time component. It is expired if its date is today or earlier. The use case allows choosing a past date; the Reminder is then immediately expired.
* The Reminder control displays the current Reminder from the draft: the date and, when set, the recurring interval; otherwise the not-set state. A recurring Reminder is not presented as a separate kind of control.
* The Reminder editor is opened by <Action:EditItem.SetReminder>; it allows choosing a date, entering or changing the recurring interval, clearing the interval (making the Reminder one-time), and clearing the Reminder through <Action:EditItem.SetReminder.ReminderEditor:ClearReminder>.
* <Action:EditItem.ClearReminder> clears the whole Reminder immediately from the Reminder control, without opening the editor. It is exposed when a Reminder is set.
* <Action:EditItem.RefreshReminder> is a quick action exposed on the Reminder control only when the current draft Reminder is expired and recurring. It opens no editor or date picker. It advances the date to the first occurrence strictly after today and keeps the recurring interval unchanged. It is not exposed for a one-time Reminder, a non-expired Reminder, or an ITEM without a Reminder. When the next occurrence would fall after the last representable date, Refresh is not exposed.
* Expiration and Refresh availability are evaluated on the current draft Reminder, so a Reminder changed to an expired date in the draft can be refreshed before saving. They are evaluated when the draft changes and when an action runs; the ITEM PAGE does not re-evaluate them by itself when the date changes while it is open.
* An expired Reminder remains expired until the USER changes, clears, or refreshes it; the SYSTEM does not dismiss or advance it automatically. For a recurring Reminder, leaving it expired without refreshing corresponds to *keep active*.
* Editing the Reminder does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*. This includes <Action:EditItem.RefreshReminder>, which changes the draft only.
* Reminder is a criterion of *Order BACKLOG, Default Ordering*, but saving a Reminder change does not reorder the BACKLOG (see *Save ITEM*).
* Deadline and Reminder are independent: setting, changing, clearing or refreshing the Reminder never changes the Deadline, and vice versa.
* In read-only mode the Reminder is displayed, but <Action:EditItem.SetReminder>, <Action:EditItem.ClearReminder> and <Action:EditItem.RefreshReminder> are shown disabled (see §3 shared behavior).


## Add LINK to ITEM (Manual)

**Description:**
* The USER adds a LINK to the Links field of the ITEM loaded on the ITEM PAGE, by entering a caption and a target. The addition is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.AddLink:Manual> on the Links control.
2. The SYSTEM presents a link dialog with two empty fields: Caption (required) and Target (required; a local file path or a URL).
3. The USER enters a Caption and a Target, and confirms.
4. The SYSTEM adds the LINK to the ITEM PAGE's unsaved draft, at the end of the Links list, and displays it in the Links list as a clickable caption.
5. The SYSTEM closes the link dialog.

**Alternate Flows:**
* 3a. The Caption is blank or whitespace-only: the SYSTEM keeps the link dialog open and rejects the confirmation; no LINK is added.
* 3b. The Target is blank or whitespace-only: the SYSTEM keeps the link dialog open and rejects the confirmation; no LINK is added.
* 3c. The USER cancels or dismisses the dialog: the SYSTEM closes the dialog without adding anything; the draft is unchanged.

**Postconditions:**
* The ITEM PAGE's draft contains the new LINK at the end of the Links list.
* The persisted ITEM is unchanged, including its Links, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed.
* The link dialog is closed.
* *Cancel*: the draft is unchanged.

**Additional Information:**
* A LINK is a Caption–Target pair: the Caption is the clickable text shown in the Links list; the Target is a local file path or a URL.
* Links in the Links field are distinct from embedded links in the Contents: adding a LINK here does not modify the Contents, and adding an embedded link in the Contents does not add a LINK to the Links field.
* The link dialog follows the same pattern as the embedded-link dialog in *Edit ITEM Contents*: Caption and Target are both mandatory.
* A local file Target that is not a managed LINK file is stored as an absolute path; a URL is stored as entered. Managed LINK files store their Target relative to the Data Path (see §3 shared behavior). The SYSTEM does not verify that a local path exists or that a URL is reachable; the only rule applied to a URL is its scheme, which must be http, https or mailto. A Target that is neither a local path nor such a URL keeps the dialog open.
* The Links list is scrollable. Each LINK is displayed as a clickable caption; an icon may indicate the kind of target. The exact presentation is defined in the UI/UX specification.
* Duplicate LINKs are allowed: the same Target may be added more than once, with the same or different Captions.
* The USER can repeat <Action:EditItem.AddLink:Manual> to add more LINKs without leaving the ITEM PAGE.
* Adding a LINK does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*. Discarding the changes (see *Close ITEM PAGE*) leaves the persisted Links unchanged.
* In read-only mode the Links list is displayed, but <Action:EditItem.AddLink:Manual> is shown disabled (see §3 shared behavior).


## Add LINK to ITEM (Drag and Drop)

**Description:**
* The USER adds a LINK to the Links field of the ITEM loaded on the ITEM PAGE by dropping a single file, folder, URL, or email onto the Links control. The addition is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER drops a single item onto the Links control.
2. The SYSTEM determines the Target from the dropped item:
   - a file or folder: its absolute local path;
   - a URL: the URL as provided by the source;
   - an email: a new `.eml` copy stored in the managed LINK file storage (see §3 shared behavior), with a Target path relative to the Data Path.
3. The SYSTEM presents the link dialog with the Target shown read-only (for an email, as "Email (saved as an .eml copy)") and the Caption pre-filled:
   - the file name including its extension, or the folder name, for a file or folder;
   - the email subject for an email;
   - the page title when available, otherwise the URL, for a URL.
4. The USER accepts or changes the Caption and confirms.
5. The SYSTEM validates the Caption; for an email, it creates the `.eml` copy; then it adds the LINK to the ITEM PAGE's unsaved draft, at the end of the Links list, and displays it in the Links list as a clickable caption.
6. The SYSTEM closes the link dialog.

**Alternate Flows:**
* 1a. The dropped item is not a single file, folder, URL, or email: the SYSTEM rejects the drop and shows a message; no LINK is added and the draft is unchanged.
* 1b. The drop contains more than one item: the SYSTEM rejects the drop and shows a message; no LINK is added and the draft is unchanged.
  * In 1a and 1b: while a recognisable item is dragged over the Links control the copy cursor is shown, with the accent highlight only when the drop would be accepted; an unacceptable drop is refused at the drop with the message, never silently.
* 4a. The Caption is blank or whitespace-only: the SYSTEM keeps the link dialog open and rejects the confirmation; no LINK is added.
* 4b. The USER cancels or dismisses the dialog: the SYSTEM closes the dialog without adding anything; no `.eml` copy is created; the draft is unchanged.
* 5a. An email is dropped and the SYSTEM cannot create the `.eml` copy — e.g. the Data Path is unavailable, the copy cannot be written, or the message format cannot be converted: the SYSTEM shows an error; no LINK is added and the draft is unchanged. The message is read when it is dropped, so a message that cannot be read is reported at once and no dialog opens.

**Postconditions:**
* The ITEM PAGE's draft contains the new LINK at the end of the Links list.
* For an email drop, the `.eml` copy exists in the managed LINK file storage and is referenced by the new LINK.
* The persisted ITEM is unchanged, including its Links, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed.
* The link dialog is closed.
* *Cancel*: the draft is unchanged and no `.eml` copy remains for the cancelled drop.

**Additional Information:**
* The Links control is the only area of the ITEM PAGE that accepts LINK drops. Drops elsewhere on the ITEM PAGE are outside this use case.
* One LINK is created per drop. Drops containing multiple files, folders, URLs, or emails are rejected.
* Files and folders are linked in place: their absolute local paths are stored as the Target, and no copy is made. An email file dragged from Explorer — e.g. an `.eml` or `.msg` file — is handled as a file, not as an email item, except in the folders where mail clients place dragged messages (below).
* An `.eml` or `.msg` file located in a folder where mail clients place dragged messages is handled as an email: it is copied into the managed storage, never linked in place. These folders are the USER's temporary folder, the per-app folders of packaged applications (`%LOCALAPPDATA%\Packages\`) and classic Outlook's secure temporary folder (`%LOCALAPPDATA%\Microsoft\Windows\INetCache\Content.Outlook\`). The file's real location is checked, not only its text.
* A dropped file or folder must have a complete local path; plain text is accepted only when the whole text is one http or https address (no spaces, at most 2048 characters). The page title comes from the browser's link data (`text/x-moz-url`) or, failing that, from the name of the internet-shortcut file the browser offers.
* URLs are stored as provided by the source; the SYSTEM does not normalize them or check their reachability. A dropped URL must use the scheme http, https or mailto (`entity-model.md` §2.3); the page title is taken only from what the drag source supplies, never fetched.
* An email dropped from a mail client is saved as an `.eml` file in the managed LINK file storage (see §3 shared behavior). The Target is stored relative to the Data Path, so it remains valid when the Data Path moves as a whole.
* Only emails convert. Appointments, contacts, tasks and notes, and encrypted or digitally signed (S/MIME) emails, are refused with flow 5a, as is an email larger than 100 MB. An Outlook item attached to the email that is not itself an email is kept inside the copy as an Outlook (`.msg`) file.
* The `.eml` copy is created when the dialog is confirmed, after the Caption is validated. If the dialog is cancelled, no copy is created. If the USER discards the ITEM changes, the SYSTEM deletes the copies created for LINKs added in that draft.
* The link dialog is the same dialog used by *Add LINK to ITEM (Manual)*, with the Target shown read-only. Only the Caption is editable. To use a different Target, the USER adds or edits the LINK through *Add LINK to ITEM (Manual)* or *Edit LINK*.
* The Caption is pre-filled as described in the Main Flow, but remains editable. If no default is available — e.g. an email with an empty subject or a URL without a title — the Caption is empty and the USER must enter one.
* Duplicate LINKs are allowed: the same file, folder, URL, or email may be added more than once, with the same or different Captions.
* Other dropped item types may be supported as an extension to this use case; they are not required.
* Adding a LINK does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*. Discarding the changes (see *Close ITEM PAGE*) leaves the persisted Links unchanged and deletes the `.eml` copies created for LINKs added in that draft.
* In read-only mode the Links list is displayed, but drag-and-drop onto it is disabled (see §3 shared behavior).


## Create FILE and add LINK

**Description:**
* The USER creates a new `.docx` document in managed LINK file storage, opens it immediately with the operating system's associated application for editing, and adds a LINK to it in the Links field of the ITEM loaded on the ITEM PAGE. The addition is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.AddLink:CreateAndLink> on the Links control.
2. The SYSTEM presents a dialog with a single required field: Caption (pre-filled with a default value, e.g. "Note").
3. The USER accepts or edits the Caption and confirms.
4. The SYSTEM verifies that the operating system has an application associated with the `.docx` file extension.
5. The SYSTEM creates a new empty `.docx` file in managed LINK file storage (see §3 shared behavior), with a unique filename using a `note-` prefix, timestamp, and slug derived from the Caption. The empty document carries the settings that make Word open it in its current mode, not in Compatibility Mode.
6. The SYSTEM opens the created `.docx` file in the foreground using the operating system's associated application.
7. The SYSTEM adds the LINK (with the entered Caption and the Target path relative to the Data Path) to the ITEM PAGE's unsaved draft, at the end of the Links list, and displays it in the Links list as a clickable caption.
8. The SYSTEM closes the dialog.

**Alternate Flows:**
* 3a. The Caption is blank or whitespace-only: the SYSTEM keeps the dialog open and rejects confirmation; no file is created and no LINK is added.
* 3b. The USER cancels or dismisses the dialog: the SYSTEM closes the dialog without creating a file or adding a LINK; the draft is unchanged.
* 4a. No application is associated with `.docx` files on the machine: the SYSTEM displays an error message notifying the USER and aborts the operation; no file is created, no LINK is added, and the draft is unchanged.
* 5a. The SYSTEM cannot create the file (e.g. Data Path unavailable, insufficient disk space, or write permission denied): the SYSTEM displays an error message and aborts the operation; no LINK is added and the draft is unchanged.
* 6a. The launch of the external application fails: the SYSTEM deletes the new file, adds no LINK and shows the cause; the draft is unchanged. If the file cannot be deleted (another program holds it), the notice names it as left on disk.

**Postconditions:**
* *Confirmed and Launched*:
  - The new `.docx` file exists in managed LINK file storage.
  - The file is open in the external application associated with `.docx`.
  - The ITEM PAGE's draft contains the new LINK at the end of the Links list, with a Target relative to the Data Path.
  - The persisted ITEM is unchanged, including its Links, LastModifiedDate, and position in the BACKLOG ordering.
  - The dialog is closed.
* *Cancelled or Aborted*:
  - No file remains in managed LINK file storage.
  - The ITEM PAGE's draft is unchanged.
  - The dialog is closed.

**Additional Information:**
* The new document is created in `Files\<YYYY>\<MM>\` under the Data Path and referenced by a relative path, as specified in §3 shared behavior.
* The SYSTEM creates the empty `.docx` file at the target path before launching the external application so the associated editor opens directly on that file and edits are saved directly to the managed storage location.
* Opening the document relies on the operating system's file association for `.docx` (e.g. Microsoft Word, LibreOffice Writer, or another editor). If no application is associated, the operation aborts and displays an error message.
* Adding the LINK does not persist anything to the ITEM by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*.
* If the USER discards draft changes (see *Close ITEM PAGE*), the LINK is removed from the draft and the SYSTEM deletes the `.docx` file created for that LINK during the draft session. If *Edit LINK* changes the Target of that LINK so that it no longer names the new file, the file is kept on disk (see *Edit LINK*).
* In read-only mode the Links list is displayed, but <Action:EditItem.AddLink:CreateAndLink> is shown disabled (see §3 shared behavior).


## Edit LINK

**Description:**
* The USER edits the Caption and/or Target of an existing LINK in the Links field of the ITEM loaded on the ITEM PAGE. The change is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.
* At least one LINK is present in the Links list.

**Main Flow:**
1. The USER triggers <Action:EditItem.EditLink> on a LINK in the Links list.
2. The SYSTEM presents the link dialog pre-filled with the LINK's current Caption and Target.
3. The USER changes the Caption and/or the Target, and confirms.
4. The SYSTEM replaces the LINK in the ITEM PAGE's unsaved draft with the new Caption and Target, keeping its position in the Links list, and displays the new Caption in the Links list.
5. The SYSTEM closes the link dialog.

**Alternate Flows:**
* 3a. The Caption is blank or whitespace-only: the SYSTEM keeps the link dialog open and rejects the confirmation; the LINK in the draft is unchanged.
* 3b. The Target is blank or whitespace-only: the SYSTEM keeps the link dialog open and rejects the confirmation; the LINK in the draft is unchanged.
* 3c. The USER confirms with the same Caption and Target already in the draft: the SYSTEM leaves the draft unchanged; the action does not mark the draft as changed.
* 3d. The USER cancels or dismisses the dialog: the SYSTEM closes the dialog without changing anything; the draft is unchanged.

**Postconditions:**
* The ITEM PAGE's draft contains the LINK with the new Caption and Target, at its previous position in the Links list.
* The persisted ITEM is unchanged, including its Links, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed.
* The link dialog is closed.
* *Cancel*: the draft is unchanged.

**Additional Information:**
* The link dialog is the same dialog used by *Add LINK to ITEM (Manual)*, pre-filled with the LINK's current values; Caption and Target are both mandatory.
* Editing can change the Caption, the Target, or both. The LINK remains a single entry in the Links list; it is not replaced by a new entry and its position is preserved.
* A local file Target that is not a managed LINK file is stored as an absolute path; a URL is stored as entered. Managed LINK files store their Target relative to the Data Path (see §3 shared behavior). The SYSTEM does not verify that a local path exists or that a URL is reachable; the only rule applied to a URL is its scheme, which must be http, https or mailto. A Target that is neither a local path nor such a URL keeps the dialog open.
* Duplicate LINKs are allowed. Editing a LINK may make it identical to another LINK; no uniqueness check is performed.
* The dialog does not remove the LINK. Removing a LINK is specified in *Remove LINK from ITEM*.
* The action that opens the dialog is distinct from <Action:EditItem.OpenLink>; how the USER triggers each action on a LINK is defined in the Action Registry.
* Editing an embedded link in the Contents is part of *Edit ITEM Contents* and is not this use case.
* When an edit changes the Target of a LINK to a managed file created on the ITEM PAGE so that it no longer names that file, the file is kept on disk, as with *Remove link only*: neither Save nor a leave without changes deletes it. Discard still deletes the files created since the last save.
* The LINK being edited may be a LINK already persisted or one added earlier in the same unsaved draft.
* Editing a LINK does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*. Discarding the changes (see *Close ITEM PAGE*) restores the persisted Links.
* In read-only mode the Links list is displayed, but <Action:EditItem.EditLink> is shown disabled (see §3 shared behavior).


## Remove LINK from ITEM

**Description:**
* The USER removes an existing LINK from the Links list of the ITEM loaded on the ITEM PAGE. In case of LINKs pointing to managed files stored under the Data Path, the system offers the USER the option to delete the file from disk as well. The removal of the LINK (and any staged managed file deletion) is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.
* At least one LINK is present in the Links list.

**Main Flow:**
1. The USER triggers <Action:EditItem.RemoveLink> on a LINK in the Links list.
2. The SYSTEM finds that the LINK does not reference a managed LINK file (its Target is a URL or an external local path).
3. The SYSTEM presents a confirmation dialog offering two choices: *Remove link* and *Cancel*.
4. The USER selects *Remove link*.
5. The SYSTEM removes the LINK from the ITEM PAGE's unsaved draft.
6. The SYSTEM closes the confirmation dialog and updates the Links list display, closing the gap and keeping the remaining LINKs in their current order.

**Alternate Flows:**
* 4a. The USER selects *Cancel* or dismisses the dialog:
  1. The SYSTEM closes the dialog without changing anything; the LINK remains in the draft.
* 2a. The LINK references a managed LINK file (its Target is a relative path in managed storage under `Files\<YYYY>\<MM>\`):
  1. The confirmation dialog presented to the USER offers three choices instead of two: *Delete file and remove link*, *Remove link only*, and *Cancel*.
  2. The USER selects *Delete file and remove link*.
  3. The SYSTEM removes the LINK from the ITEM PAGE's unsaved draft and marks the referenced managed file for deletion upon save.
  4. The SYSTEM closes the confirmation dialog and updates the Links list display.
* 2a.0. The LINK references a managed LINK file that is still referenced elsewhere: by another LINK or an embedded link in the Contents of the ITEM PAGE's draft, or by a LINK or an embedded link in the Contents of any other ITEM (BACKLOG or ARCHIVE). The SYSTEM shows the two-choice confirmation of step 3 (*Remove link*, *Cancel*), and no file is marked for deletion.
* 2a.2a. The LINK references a managed LINK file and the USER selects *Remove link only*:
  1. The SYSTEM removes the LINK from the ITEM PAGE's unsaved draft without marking the file for deletion.
  2. The SYSTEM closes the confirmation dialog and updates the Links list display.
* 2a.2b. The LINK references a managed LINK file and the USER selects *Cancel* or dismisses the dialog:
  1. The SYSTEM closes the dialog without changing anything; the LINK remains in the draft and the file remains on disk.

**Postconditions:**
* *Confirmed (Regular LINK or Managed LINK with file kept)*:
  - The ITEM PAGE's draft no longer contains the removed LINK.
  - No file is marked for deletion.
  - The file (if any) on disk is untouched.
  - The persisted ITEM is unchanged, including its Links, LastModifiedDate and position in the BACKLOG ordering.
  - The confirmation dialog is closed.
* *Confirmed (Managed LINK with file deletion confirmed)*:
  - The ITEM PAGE's draft no longer contains the removed LINK.
  - The referenced managed file is marked in the draft for deletion when saving.
  - The file on disk is untouched at this point.
  - The persisted ITEM is unchanged until saved.
  - The confirmation dialog is closed.
* *Cancel*:
  - The confirmation dialog is closed.
  - The draft is unchanged.
  - The file on disk is untouched.
* In all cases, no other ITEM field is changed.

**Additional Information:**
* For non-managed LINKs (URLs and external files or folders), the confirmation dialog offers two choices: *Remove link* and *Cancel*.
* For managed LINK files (e.g. `.eml` files from email drops or `.docx` notes created via *Create FILE and add LINK*) not referenced elsewhere (see 2a.0), the confirmation dialog offers three choices: *Delete file and remove link*, *Remove link only*, and *Cancel*. Confirming file deletion stages the file for deletion: the physical file is deleted from disk only when the changes are committed through *Save ITEM* or the Save choice of *Close ITEM PAGE*.
* If the USER discards changes (see *Close ITEM PAGE*), the draft is abandoned: the persisted ITEM keeps the LINK, and any staged file deletion is discarded, leaving the file intact on disk.
* Removing a LINK does not persist anything to the ITEM by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*.
* A LINK whose managed Target is a folder (for example `Files\2026`) does not reference a managed LINK file: it is never listed and never deleted, and removing it shows the two-choice confirmation.
* Duplicate LINKs are allowed in the list; removing one LINK removes only that specific entry and leaves any identical duplicate entries intact.
* The USER can repeat removal until the Links list is empty. An empty Links list is valid for saving.
* In read-only mode the Links list is displayed, but <Action:EditItem.RemoveLink> is shown disabled (see §3 shared behavior).


## Order LINKS, Manual Ordering

**Description:**
* The USER manually reorders the LINKs in the Links field of the ITEM loaded on the ITEM PAGE. The new sequence is held in the page's unsaved draft until the USER saves or discards it.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.
* At least two LINKs are present in the Links list.

**Main Flow:**
1. The USER triggers <Action:EditItem.MoveLink> on a LINK in the Links list to move it to a target position.
2. The SYSTEM places the moved LINK at the target position in the ITEM PAGE's unsaved draft, shifting the intervening LINKs between its previous and new position by one.
3. The SYSTEM updates the Links list display to reflect the new sequence.

**Alternate Flows:**
* 1a. The USER drops the LINK at its current position: the SYSTEM leaves the draft unchanged; the action does not mark the draft as changed.
* 1b. The USER drops the LINK outside the Links list or cancels the drag operation (e.g. by pressing Escape): the SYSTEM aborts the move; the Links order in the draft is unchanged.

**Postconditions:**
* The moved LINK occupies the target position in the ITEM PAGE's unsaved draft.
* The persisted ITEM is unchanged, including its Links, LastModifiedDate and position in the BACKLOG ordering.
* No other ITEM field is changed.
* *Cancel*: the draft is unchanged.

**Additional Information:**
* The target position is the zero-based index the LINK occupies in the resulting list of LINKs.
* Reordering the LINKs does not persist anything by itself; the draft is written to the ITEM only through *Save ITEM* or the Save choice of *Close ITEM PAGE*. Discarding the changes (see *Close ITEM PAGE*) restores the persisted Links.
* In read-only mode the Links list is displayed, but reordering is disabled (see §3 shared behavior).

## Open LINK

**Description:**
* The USER opens the target of a LINK - either from the LINKs list or an embedded link within the Contents area - in the appropriate external application or system viewer.

**Preconditions:**
* The ITEM PAGE is the active view (in either editable or read-only mode).
* An ITEM is loaded on the ITEM PAGE.
* At least one LINK is present in the Links list, or an embedded link is present in the Contents.

**Main Flow:**
1. The USER triggers <Action:EditItem.OpenLink> on a LINK in the Links list or on an embedded link in the Contents.
2. If the Target is a relative path (managed LINK file), the SYSTEM resolves the target path against the configured Data Path.
3. The SYSTEM determines the Target kind and opens it via the operating system:
   - **URL**: opens the URL in the operating system's default web browser;
   - **Local folder**: opens the folder in the operating system's file manager (Windows Explorer);
   - **Local or managed file**: opens the file in the foreground using the operating system's default application associated with that file extension.

**Alternate Flows:**
* 2a. The Target is a local file or folder and does not exist at the target path (e.g. moved, renamed, or deleted externally): the SYSTEM displays an error notification and aborts the operation.
* 3a. The Target is a file other than a shortcut, or a mailto address, and no application is associated with its file extension (or with mailto) on the operating system, or the file has no extension: the SYSTEM displays an error notification and aborts the operation. The SYSTEM checks the association before launching any such file or non-web address, and before the confirmation of 3d; it never relies on the launch to report a missing application. A shortcut (`.lnk`) is handed to the operating system, which resolves it; no association is queried for it. Folders, http and https addresses are launched without this check.
* 3b. The operating system fails to launch the target (e.g. invalid URL or execution failure): the SYSTEM displays an error notification and aborts the operation.
* 3c. The Target is a URL whose scheme is not http, https or mailto, or a relative Target that resolves outside the `Files` folder of the Data Path: the SYSTEM displays an error notification and aborts the operation; nothing is launched. Device paths (`\\?\`, `\\.\`), drive-relative paths (`C:x`) and rooted paths without a drive (`\x`) are refused like other targets that are not complete paths; a relative Target is accepted by the link dialog only inside the managed files folder. A mailto address without a recipient is refused.
* 3d. The Target is a file of a type that can run code (for example .exe, .com, .bat, .cmd, .ps1, .vbs, .js, .msi, .scr, .lnk): the SYSTEM asks for confirmation, naming the file; if the USER cancels, nothing is launched. The confirmation reads "Open this file?" / "<file name> can run programs on this computer. Open it only if you trust it.", with the buttons Cancel and Open (initial focus: `ui-ux-specs.md` §1.11).

**Postconditions:**
* The Target is launched in the appropriate external application, browser, or file manager.
* The ITEM, its draft (if in editable mode), and the BACKLOG ordering are completely unchanged.
* *Aborted*: an error notification is displayed; the ITEM and its draft are unchanged.

**Additional Information:**
* <Action:EditItem.OpenLink> is available in both editable and read-only modes (see §3 shared behavior).
* Opening a link is a navigation/external launch operation: it does not alter any ITEM field, does not modify the unsaved draft, and does not mark the page as changed.
* Opening files relies on the operating system's file associations; no specific application is hardcoded.
* A relative Target is resolved against the Data Path and must stay inside its `Files` folder, also after following junctions and links on the way (its real location is checked, not only its text). The Target is checked when it is opened, whatever was stored.
* The list of file types that run code is kept in one place in the code; it extends the examples of 3d with the widely published high-risk types; macro-enabled Office files are not in it.
* Managed LINK files store their Target relative to the Data Path (see §3 shared behavior) and are resolved dynamically when opening.
* A managed Target is launched and deleted at the real location that was checked, not through its text path.
* The type rules (code-running, shortcut, association) apply to the final path of a managed Target.


## Save ITEM

**Description:**
* The USER writes the unsaved draft of the ITEM loaded on the ITEM PAGE to the persisted ITEM and stays on the ITEM PAGE to continue editing.

**Preconditions:**
* The ITEM PAGE is the active view.
* The ITEM PAGE is in editable mode.
* An ITEM is loaded on the ITEM PAGE.
* The draft Title is not blank or whitespace-only.
* The draft differs from the persisted ITEM.

**Main Flow:**
1. The USER triggers <Action:EditItem.Save> on the ITEM PAGE.
2. The SYSTEM writes the draft to the persisted ITEM: Title, Description, Contents, Tags, Priority, Deadline, Reminder, Links and Status (OPEN or SCHEDULED).
3. The SYSTEM deletes from disk the managed LINK files staged for deletion (see *Remove LINK from ITEM*), except any file that, after the save, is still referenced by a LINK or an embedded link in the Contents of this ITEM or of any other ITEM; such a file stays on disk. Staged file deletions do not count as a change to the ITEM's own data.
4. The SYSTEM sets the ITEM's LastModifiedDate to the current date (a draft whose only change is a staged file deletion writes no ITEM record and keeps its LastModifiedDate; the file is still deleted; a draft whose only change is the Status is written but keeps the LastModifiedDate).
5. The SYSTEM takes the saved state as the new baseline of the page: the draft no longer differs from the persisted ITEM, and no file deletion remains staged.
6. The ITEM PAGE remains the active view, in editable mode, on the same ITEM, with the saved data displayed.

**Alternate Flows:**
* 2a. The SYSTEM cannot persist the ITEM: the SYSTEM shows an error; the persisted ITEM is unchanged; no staged file is deleted; the draft is kept and the page remains open in editable mode.
* 3a. A staged file cannot be deleted (it is open in another program, read-only, or not inside the managed files folder): the Save is not failed or rolled back. One notice names each file left on disk with its cause and says the ITEM was saved. A staged file that no longer exists, or whose folder is gone, is ignored.

**Postconditions:**
* The persisted ITEM equals the draft; its LastModifiedDate is the date of the action.
* The ITEM's CreatedDate, ArchivedDate and position in the BACKLOG ordering are unchanged.
* The ITEM PAGE is still the active view, in editable mode.
* Managed LINK files created in the page session before the save are no longer deleted when the changes are discarded (see *Close ITEM PAGE*); only changes made after this save can be discarded.
* A file created on the ITEM PAGE (New document, an email copy) that no LINK references at Save, or at a leave without changes (for example its "Add LINK" was undone), is deleted after the commit, best effort, like a staged file. "Remove link only" of such a file is the USER's choice to keep it: it is then never deleted.
* *Failed*: the persisted ITEM and the draft are as before the action.

**Additional Information:**
* The first save of a new ITEM creates it (see *Create New ITEM* step 5) instead of steps 2 and 4.
* <Action:EditItem.Save> is disabled when the draft Title is invalid (see *Edit ITEM Title*) or when the draft has no changes since the last save or since the page was opened.
* Saving never reorders the BACKLOG: the persisted current ordering is untouched until the USER runs *Order BACKLOG, Default Ordering*.
* TAGs created through *Add TAG to ITEM* are already in the global set before the save; the save persists only the ITEM–TAG association.
* Not available in read-only mode (see §3 shared behavior).

## Close ITEM PAGE

**Description:**
* The USER closes the ITEM PAGE and returns to the page it was opened from. If the draft has unsaved changes, the USER chooses whether to save or discard them first.

**Preconditions:**
* The ITEM PAGE is the active view, in editable or read-only mode.
* An ITEM is loaded on the ITEM PAGE.

**Main Flow:**
1. The USER triggers <Action:EditItem.Close> on the ITEM PAGE.
2. The SYSTEM checks whether the draft has unsaved changes (including staged file deletions).
3. There are none: the SYSTEM closes the ITEM PAGE and makes the originating page the active view — the BACKLOG PAGE if the ITEM PAGE was opened in editable mode, the ARCHIVE PAGE if it was opened in read-only mode.

**Alternate Flows:**
* 1a. If the SYSTEM is still creating a file for the ITEM (New document: the file is being written or opened; a dropped email: its `.eml` copy is being written), it finishes that first. The file is then linked in the draft and counts as created since the last save; if creating it failed, nothing was added. The flow then continues with the check for unsaved changes.
* 1b. The USER triggers <Action:EditItem.SaveAndClose> on an ITEM PAGE in editable mode, with no dialog open: after 1a, if the draft has unsaved changes the SYSTEM performs steps 2–5 of *Save ITEM* without asking; then it closes the ITEM PAGE as in step 3. If the draft Title is blank or whitespace-only, or the save fails, the page stays open with the draft kept. With no unsaved changes the page just closes.
* 2a. The page is in read-only mode: no change is possible, so the check is skipped and the flow continues at step 3. Nothing is written; the ARCHIVE PAGE is shown fresh (empty filter, sort choice Archive date). Closing the application from such a page closes it at once.
* 2b. The draft has unsaved changes: the SYSTEM presents a dialog offering exactly three choices — Save, Discard, Cancel — which are the level-2 actions <Action:EditItem.Close:Save>, <Action:EditItem.Close:Discard> and <Action:EditItem.Close:Cancel>.
  * 2b.1 The draft Title is blank or whitespace-only: <Action:EditItem.Close:Save> is disabled and the dialog states that the Title is required; Discard and Cancel remain available.
  * 2b.2 The USER selects Save: the SYSTEM performs steps 2–5 of *Save ITEM*, then closes the ITEM PAGE and makes the originating page the active view. If the save fails (alternate flow 2a of *Save ITEM*), the page stays open in editable mode with the draft kept.
  * 2b.3 The USER selects Discard: the SYSTEM abandons the draft — the persisted ITEM is left unchanged (including LastModifiedDate) — and deletes the managed LINK files created on the ITEM PAGE since the last save (`.eml`, `.docx`; a file already gone is ignored), then closes the ITEM PAGE without saving and makes the originating page the active view. Files marked for deletion with *Delete file and remove link* are not deleted: the marking is discarded with the other changes.
  * 2b.4 The USER selects Cancel or dismisses the dialog: the SYSTEM closes the dialog; the ITEM PAGE stays open, the draft unchanged.
* 2b.3a. A created file cannot be deleted from disk on Discard: the page closes anyway and the SYSTEM shows an error naming the file left on disk. When the application is closing, a file that cannot be deleted is left on disk without a notice.

**Postconditions:**
* *No changes / Read-only*: the originating page is the active view; the ITEM is unchanged.
* *Save*: the persisted ITEM equals the draft, as in *Save ITEM*; the originating page is the active view.
* *Discard*: the persisted ITEM is as it was at the last save (or at page opening); the originating page is the active view.
* *Cancel*, or a failed save: the ITEM PAGE remains the active view; the draft is as before the action.
* In all cases the BACKLOG ordering is unchanged by the closing itself.
* A file created on the ITEM PAGE that no LINK references at Save or at a leave without changes is deleted after the commit, best effort, as in *Save ITEM* (Postconditions).

**Additional Information:**
* Closing a new ITEM that was never saved creates nothing (see *Create New ITEM*). Closing without saving never removes an ITEM that was saved: it remains with the data persisted so far.
* On return, the BACKLOG PAGE or the ARCHIVE PAGE shows its full list with an empty filter field (see the BACKLOG PAGE shared behavior (§2) and *Filter ARCHIVE*).
* While the ITEM PAGE is open, the DASHBOARD navigation menu is hidden: this UC is the only way out of the ITEM PAGE (see *Open ITEM for Editing*, *Open ITEM for Viewing*).
* Closing the application window while the ITEM PAGE has unsaved changes runs the same check and dialog (alternate flow 2b): Save or Discard then closes the application, Cancel (or a failed save) keeps it open with the draft. A dialog already open is cancelled first; while the unsaved-changes dialog is open, a further close request changes nothing. With no unsaved changes the application closes at once.
* A Windows logoff, shutdown or restart while there are unsaved changes is refused, and the application asks as for a close of its window.
* The "has unsaved changes" test is the same used to enable <Action:EditItem.Save> (see *Save ITEM*).


# 4. Use Cases, ARCHIVE PAGE

## Show ARCHIVE PAGE

**Description:**
* Activate the ARCHIVE PAGE.

**Preconditions:**
* None.

**Main Flow:**
1. The USER selects <Action:Dashboard.ShowArchive> in the DASHBOARD main menu.
2. The SYSTEM makes the ARCHIVE PAGE the active view.
3. The SYSTEM shows the ARCHIVE as a scrollable list of ITEMs: every ITEM whose Status is ARCHIVED, sorted by ArchivedDate, most recent first; ITEMs with the same ArchivedDate are ordered by CreatedDate, most recent first; ITEMs with both dates equal are listed in the order they were created, oldest first. The filter field is empty and the sort choice is Archive date (see *Filter ARCHIVE*).
4. Each ITEM is presented as a card showing:
   - the ITEM's Title;
   - the ITEM's Description, below the Title;
   - the ITEM's Tags, one badge per TAG;
   - the ITEM's ArchivedDate;
   - the action <Action:Archive.ReopenItem> (see *Reopen ITEM*).
   Triggering <Action:Archive.OpenItem> on a card opens the ITEM (see *Open ITEM for Viewing*).
5. The ARCHIVE PAGE as a whole offers, outside the list, the filtering area (see *Filter ARCHIVE*) and <Action:Archive.Export> (see *Export ARCHIVE*).

**Alternate Flows:**
* 3a. No ITEM has Status ARCHIVED: the SYSTEM shows a short empty-ARCHIVE message in place of the list; the page remains the active view and usable. <Action:Archive.Export> is disabled (see the preconditions of *Export ARCHIVE*).

**Postconditions:**
* The ARCHIVE PAGE is the active view and shows the full ARCHIVE; all ITEM data are unchanged.

**Additional Information:**
* Unlike the BACKLOG card, the archive card shows no expiration status of Deadline and Reminder, and no Status-dependent background: every ITEM on the page is ARCHIVED. It shows the ArchivedDate instead.
* The ARCHIVE has no manual ordering and no <Action:Backlog.ArchiveOrDelete> (see *Filter ARCHIVE*).
* Which UI element realizes each action (control, menu entry, etc.) is specified in `ui-ux-specs.md`.

## Open ITEM for Viewing

**Description:**
* The USER opens an ITEM of the ARCHIVE PAGE to consult its data.

**Preconditions:**
* The ARCHIVE PAGE is the active view.
* At least one ITEM is displayed on the ARCHIVE PAGE.

**Main Flow:**
1. The USER triggers <Action:Archive.OpenItem> on an ITEM of the ARCHIVE PAGE.
2. The SYSTEM makes the ITEM PAGE the active view, in read-only mode, loading the selected ITEM.
3. The SYSTEM shows the ITEM's persisted data and indicates that the page is read-only, with the actions that modify the ITEM or its fields shown disabled.

**Alternate Flows:**
* 1a. The USER triggers <Action:Archive.OpenItem> on an interactive element of the card that has its own action: that element's action is performed instead; the ITEM PAGE is not opened.

**Postconditions:**
* The ITEM PAGE is the active view, in read-only mode, and displays the selected ITEM.
* The ITEM is unchanged.

**Additional Information:**
* In read-only mode the actions that modify the ITEM or its fields are unavailable — editing Title, Description, Contents, Priority, Deadline and Reminder, adding or removing TAGs and LINKs — while <Action:EditItem.OpenLink> remains available.
* Opening an archived ITEM for viewing does not restore it: the ITEM keeps Status ARCHIVED and its ArchivedDate.
* While the ITEM PAGE is open for viewing, the navigation menu of the DASHBOARD is hidden: the USER returns to the ARCHIVE PAGE only through *Close ITEM PAGE*.


## Reopen ITEM

**Description:**
* The USER restores an ARCHIVED ITEM to the BACKLOG: the ITEM leaves the ARCHIVE PAGE and becomes an active ITEM again, with Status OPEN.

**Preconditions:**
* The ARCHIVE PAGE is the active view.
* At least one ITEM is displayed on the ARCHIVE PAGE.

**Main Flow:**
1. The USER triggers <Action:Archive.ReopenItem> on an ITEM of the ARCHIVE PAGE.
2. The SYSTEM presents a confirmation dialog offering exactly two choices — Confirm, Cancel.
3. The USER confirms.
4. The SYSTEM sets the ITEM's Status to OPEN, clears its ArchivedDate and sets its LastModifiedDate to the current date. The SYSTEM re-creates in the global set of available TAGs each TAG carried by the ITEM that no longer exists there, with a random color not already used (as in *Add TAG to ITEM*, 2a). A carried TAG name is matched ignoring case; names that differ only in case create one TAG, spelled as first carried; the ITEM keeps its own spelling. A blank name is not re-created.
5. The SYSTEM inserts the ITEM at the first position of the BACKLOG, before all existing ITEMs.
6. The SYSTEM removes the ITEM from the ARCHIVE PAGE list, without re-ordering the remaining ITEMs. The keyboard focus goes to the Reopen button of the next card, or of the previous card when the reopened card was the last one, or to the filter field when no card is left.
7. The SYSTEM persists the changes.

**Alternate Flows:**
* 3a. The USER cancels or dismisses the dialog: the SYSTEM closes the dialog without changing anything; the ITEM stays ARCHIVED on the ARCHIVE PAGE.

**Postconditions:**
* *Confirm*: the ITEM is absent from the ARCHIVE PAGE and present in the BACKLOG at the first position, with Status OPEN and no ArchivedDate; its LastModifiedDate is the date of the action.
* *Cancel*: the ITEM is unchanged and still displayed on the ARCHIVE PAGE.
* In all cases the relative order of the other ITEMs, in both the BACKLOG and the ARCHIVE PAGE, is unchanged.

**Additional Information:**
* The ITEM is always reopened as OPEN, regardless of the Status it had before being archived; the previous Status is not retained.
* Reopening bypasses the criteria of *Order BACKLOG, Default Ordering*: the ITEM is always placed first, no re-sorting is triggered, and the existing ITEMs keep their relative order, shifted down by one position (same rule as *Create New ITEM*).
* The action is available on the ARCHIVE PAGE only; it is not offered on the read-only ITEM PAGE (see *Open ITEM for Viewing*).
* All other ITEM data (Title, Description, Contents, Tags, Priority, Deadline, Reminder, Links, CreatedDate) is preserved.

## Delete ARCHIVED ITEM

**Description:**
* The USER deletes an ARCHIVED ITEM from the system for good.

**Preconditions:**
* The ARCHIVE PAGE is the active view and an ITEM is selected.

**Main Flow:**
1. The USER triggers <Action:Archive.DeleteItem> on the selected ITEM.
2. The SYSTEM presents a confirmation dialog naming the ITEM and stating that the deletion is permanent. If the ITEM has managed files (see *Delete or Archive ITEM*), the dialog lists them (file name and LINK Caption) and offers three choices: *Delete ITEM and files*, *Delete ITEM only*, *Cancel*; otherwise it offers Delete and Cancel.
3. The USER confirms the deletion.
4. The SYSTEM permanently deletes the ITEM and all its data and persists the change; for *Delete ITEM and files* it then deletes the listed files from disk.
5. The SYSTEM removes the ITEM from the ARCHIVE PAGE list, without re-ordering the remaining ITEMs, and selects the next ITEM, or the previous one when the deleted ITEM was the last.

**Alternate Flows:**
* 3a. The USER cancels or dismisses the dialog: nothing is changed and no file is touched.
* 4a. The ITEM no longer exists or is no longer ARCHIVED, or the store fails: nothing is deleted, no file is touched, and the SYSTEM shows the notice "The ITEM could not be deleted" with the cause.
* 4b. A listed file cannot be deleted from disk: as 3a.3a of *Delete or Archive ITEM*.

**Postconditions:**
* *Deleted*: the ITEM no longer exists in the system; its managed files are deleted from disk only for *Delete ITEM and files*.
* *Cancelled or failed*: the ITEM is unchanged.

**Additional Information:**
* The deletion cannot be undone and empties the session history (see *Undo Last Change*).
* Which files are listed follows the rules of *Delete or Archive ITEM*.

## Filter ARCHIVE

**Description:**
* The USER narrows the ARCHIVE PAGE to the ARCHIVED ITEMs matching free text and/or TAGs entered in the filter field, chooses whether to sort them by archive date or by relevance, and can return to the full ARCHIVE.

**Preconditions:**
* The ARCHIVE PAGE is the active view.

**Main Flow:**
1. The USER enters text in the filter field of the ARCHIVE PAGE. The text may contain plain words or phrases and TAG tokens, interspersed in any order.
2. The USER triggers <Action:Archive.Filter>.
3. The SYSTEM evaluates the entered criteria exactly as in step 3 of *Filter BACKLOG* (TAG tokens matched exactly, case-insensitive, with AND; free text matched in a fuzzy way against Title, Description and Contents).
4. The SYSTEM replaces the list with the matching ITEMs, as cards (see *Show ARCHIVE PAGE*), ordered according to the selected sort choice of <Action:Archive.SortBy>:
   - **Archive date** (default): from the most recent to the oldest ArchivedDate; ITEMs with the same ArchivedDate are ordered by CreatedDate, most recent first, or by relevance if free text is entered;
   - **Relevance** (selectable only if free text is entered): as in step 4 of *Filter BACKLOG*, a match in the Title ranks higher than a match in the Description or Contents; ties are ordered by ArchivedDate, most recent first.

**Alternate Flows:**
* 1a. While typing, the USER enters `#`: the SYSTEM suggests the existing TAGs and the TAG names carried by ARCHIVED ITEMs, as in alternate flow 1a of *Filter BACKLOG*.
* 1b. The USER triggers <Action:Archive.Filter:Focus>: the SYSTEM moves the focus to the filter field and selects its whole text. The text, the list and the filter state are unchanged. It does nothing while a dialog is open.
* 2a. The filter field is empty or contains only whitespace: <Action:Archive.Filter> behaves like <Action:Archive.Filter:Clear> for the list and the sort choice (see 5a); the field is unchanged.
* 3a. A TAG token matches no TAG name carried by the ARCHIVED ITEMs: the filter does not create the TAG; no ITEM matches.
* 4a. No ITEM matches: the SYSTEM shows a short "no matching items" message in place of the list; the filter remains active and the USER can edit the text or trigger <Action:Archive.Filter:Clear>. This message is distinct from the empty-ARCHIVE message of *Show ARCHIVE PAGE*.
* 4b. The USER triggers <Action:Archive.SortBy> and selects another sort choice: the SYSTEM reorders the displayed ITEMs accordingly, without re-evaluating the criteria. The choice Relevance is disabled when no free text is entered; in that case the sort choice is Archive date. Free text means text with at least one letter or digit.
* 5a. The USER triggers <Action:Archive.Filter:Clear>: the SYSTEM empties the filter field, sets the sort choice to Archive date, and shows the full ARCHIVE sorted by ArchivedDate, most recent first.
* 5b. While filtered results are shown, the USER edits the text and triggers <Action:Archive.Filter> again: the SYSTEM re-evaluates from step 3 on the entered criteria, replacing the previous results. If the new criteria contain no free text while Relevance is selected, the sort choice reverts to Archive date.

**Postconditions:**
* The list shows only the ARCHIVED ITEMs matching the criteria, in the order of step 4 (or, after Clear, the full ARCHIVE sorted by ArchivedDate, most recent first).
* All ITEM data are unchanged.

**Additional Information:**
* The filter field, <Action:Archive.Filter>, <Action:Archive.Filter:Clear> and <Action:Archive.SortBy> are in the filtering area of the ARCHIVE PAGE.
* <Action:Archive.Filter:Focus> is available wherever the focus is on the ARCHIVE PAGE, the navigation menu included.
* Unlike the BACKLOG, the ARCHIVE has no manual ordering: there are no move or default-ordering actions to disable, and the sort choice is the only ordering control. <Action:Archive.SortBy> is available also when no filter is active.
* While filtered results are shown, <Action:Archive.OpenItem> and <Action:Archive.ReopenItem> remain available. After a Reopen the ITEM leaves the results.
* The filtered state and the sort choice are not persisted: leaving the ARCHIVE PAGE, including to the ITEM PAGE opened by *Open ITEM for Viewing*, and returning shows the full ARCHIVE sorted by ArchivedDate, most recent first, with an empty filter field.
* TAG names never contain spaces (see *Add TAG to ITEM*), hence a TAG token cannot be split.


## Export ARCHIVE

**Description:**
* The USER exports the ARCHIVED ITEMs whose ArchivedDate lies in a chosen date range to a single file, in JSON or DOCX format, and may have the exported ITEMs permanently deleted from the system.

**Preconditions:**
* The ARCHIVE PAGE is the active view.
* At least one ITEM is ARCHIVED.

**Main Flow:**
1. The USER triggers <Action:Archive.Export>.
2. The SYSTEM presents the export dialog, with:
   - the following **inputs**, which the USER can set or change:
     - a **From** date and a **To** date, both required and inclusive, pre-filled with the oldest and the newest ArchivedDate of the ARCHIVE; From must not be later than To;
     - the file **format**, JSON or DOCX;
     - the option **"Delete the exported ITEMs from the system after export"**, off by default;
   - the following **information**, calculated by the SYSTEM and not editable by the USER:
     - the number of ARCHIVED ITEMs in the selected range, updated as the USER changes the dates.
3. The USER sets the inputs and confirms.
4. The SYSTEM presents the standard Save As dialog, filtered on the chosen format, with the suggested file name `Todo2026-archive-<From>_<To>.<ext>` (dates in ISO format, `<ext>` being `json` or `docx`).
5. The USER chooses the location and file name and confirms.
6. The SYSTEM writes one file containing all the ITEMs in the range, ordered by ArchivedDate, most recent first, as described in *Additional Information*.
7. The SYSTEM informs the USER of the number of ITEMs exported and the path of the file.

**Alternate Flows:**
* 2a. The range contains no ITEM: the SYSTEM shows "no items in this range" and disables the confirmation; the USER can change the dates or cancel.
* 2b. The option "Delete the exported ITEMs" is on and the format is DOCX: the dialog shows a warning that a DOCX file is a document for reading and does not hold the data of the ITEMs in structured form, unlike JSON, so that data would be lost once the ITEMs are deleted.
* 3a. The USER cancels the export dialog: the SYSTEM closes it without changing anything.
* 3b. The option "Delete the exported ITEMs" is on: after the USER confirms, the SYSTEM asks for an additional confirmation stating the number of ITEMs and that the deletion is permanent. If the exported ITEMs have managed files (see *Delete or Archive ITEM*), the confirmation also lists them (file name and LINK Caption) and offers three choices: *Delete ITEMs and files*, *Delete ITEMs only*, *Cancel*; otherwise it offers Confirm and Cancel. On Cancel, or if the USER declines or dismisses it, the SYSTEM returns to the export dialog without changing anything. The dates, the format and the option stay as the USER left them. The confirmation comes before the Save As dialog. The managed files are listed in the order of the exported ITEMs (as in the file) and of their LINKs, each file once; a file that a LINK or an embedded link of an ITEM outside the export still references is neither listed nor deleted (the store-wide rule of *Delete or Archive ITEM*).
* 5a. The USER cancels the Save As dialog: the action is aborted; nothing is written and nothing is deleted.
* 5b. The file already exists: the overwrite confirmation of the Save As dialog applies; if the USER declines, the USER chooses another file name or cancels (5a).
* 5c. The chosen file is data of the application in the Data Path (`Todo2026.db`, `Todo2026-log.db` or anything under `Files`, also when reached through a junction, a symbolic link or another spelling of the path): the SYSTEM shows an error; nothing is written or deleted, and all ITEMs are unchanged. Other locations, including others inside the Data Path, are accepted.
* 6a. Writing the file fails (no permission, disk full, file locked): the SYSTEM shows an error; nothing is deleted and all ITEMs are unchanged.
* 6b. The option "Delete the exported ITEMs" is on and the file was written successfully: before step 7 the SYSTEM permanently deletes the exported ITEMs and all their data, as in alternate flow 3a of *Delete or Archive ITEM*, persists the change and removes them from the ARCHIVE PAGE list. If the USER chose *Delete ITEMs and files* in 3b, the SYSTEM also deletes the managed files of those ITEMs from disk; a file that cannot be deleted is reported as in 3a.3a of *Delete or Archive ITEM*. The ITEMs deleted are exactly the ITEMs written to the file. They are deleted together in one step, or none is (for example when one was reopened meanwhile; the SYSTEM then reports the failure and the file stays). The deletion empties the session history, as *Delete or Archive ITEM* (Delete) does.

**Postconditions:**
* *Export completed*: the file exists at the chosen path and contains exactly the ITEMs in the range. The ITEMs are unchanged and still ARCHIVED, unless the delete option was on, in which case they are permanently removed.
* *Cancelled or failed*: no file is written (or the write is reported as failed) and no ITEM is changed or deleted.

**Additional Information:**
* The range applies to the whole ARCHIVE and ignores any filter active on the ARCHIVE PAGE (see *Filter ARCHIVE*).
* The deletion is performed only after the file has been written successfully.
* **JSON**: one file with all the data fields of each ITEM (Title, Description, Contents, Tags, Priority, Deadline, Reminder, Links, CreatedDate, ArchivedDate, LastModifiedDate). Contents is exported both as plain text (`text`) and as a rich-text representation (`html`, an HTML fragment) that preserves its formatting and embedded links.
* **DOCX**: one document starting with the title "Todo2026 archive" and the exported date range; then a section per ITEM (ArchivedDate, most recent first): the Title as heading; one line per set field in a muted style: Tags, Priority, Deadline, Reminder (with its recurrence wording), Created, Archived; then "Links" with one line per LINK (caption, then target); then Description and Contents. Unset fields are omitted (Priority always has a value). Dates use the USER's short date format. Contents preserves bold, italic, underline, text color, text background color and embedded links; lists become indented paragraphs with a "•" or "n." prefix. Only http, https and mailto targets are clickable; local, network and managed paths are plain text (a managed path as its full path under the Data Path), never file: links. No page breaks. DOCX is a document for reading, not a structured data format.
* The application has no import: an exported file, JSON included, cannot be loaded back into the application. JSON is the format that keeps the data in structured form for use outside the application (backup, processing). An import may be considered in a future version.
* The Save As dialog opens in the folder of the last successful export of the session (a failed export does not change it), otherwise in the USER's Documents folder. The folder is remembered for the session only, not persisted; it is forgotten when the application restarts or the Data Path changes.
* The library used to generate DOCX files is named in `architectural-decisions.md` §1.2.
* The exported file contains the LINKs (Caption and Target) but not the managed files they reference: deleting the managed files together with the ITEMs removes them from the system for good.
* The file is written to a temporary file in the target folder that replaces the target only when complete, so a failure leaves no partial file and an existing file unchanged.
* A Contents that the allowlist refuses is exported as its plain text (no formatting, no links, no list structure) in both `text` and `html`; a stored Contents that is not well-formed XML is exported as the stored string. JSON may escape supplementary-plane characters (e.g. emoji); other non-ASCII text is written literally.

# 5. Use Cases, SETTINGS PAGE

## Show SETTINGS PAGE

**Description:**
* Activate the SETTINGS PAGE.

**Preconditions:**
* None.

**Main Flow:**
1. The USER selects <Action:Dashboard.ShowSetting> in the DASHBOARD main menu.
2. The SYSTEM makes the SETTINGS PAGE the active view.
3. The SYSTEM shows the Data Path field with the current Data Path, together with its browse control and <Action:Settings.ChangeDataPath> (see *Change Data Path*).
4. The SYSTEM shows the TAG list: every TAG of the global set of available TAGs, each displayed as a colored badge showing the TAG name in its TAG color. The list offers <Action:Settings.CreateNewTag> (see *Create new TAG*); each badge offers <Action:Settings.EditTag> (see *Edit TAG*) and <Action:Settings.DeleteTag> (see *Delete TAG*).

**Alternate Flows:**
* 4a. No TAG exists: the SYSTEM shows a short empty-state message in place of the badges; the page remains the active view and usable, and <Action:Settings.CreateNewTag> remains available.

**Postconditions:**
* The SETTINGS PAGE is the active view and shows the current Data Path and the global set of available TAGs; nothing is changed.

**Additional Information:**
* The TAG list shows badges only; it does not show how many ITEMs use each TAG. A TAG stays in the list even when no ITEM carries it.
* The TAG list is the only place where TAGs are edited or deleted. TAG badges on BACKLOG cards and on the ITEM PAGE do not expose these actions (see *Remove TAG from ITEM*).
* Badges are ordered alphabetically by TAG name, ignoring case.
* Which UI element realizes each action is specified in `ui-ux-specs.md`.

## Change Data Path

**Description:**
* The USER changes the root folder in which the application stores its data. This is a maintenance action, not part of normal use.

**Preconditions:**
* The SETTINGS PAGE is the active view.

**Main Flow:**
1. The USER edits the Data Path field, typing a path or choosing a folder with the browse control, and triggers <Action:Settings.ChangeDataPath>.
2. The SYSTEM validates the new path (see Alternate Flows 2a–2d).
3. The SYSTEM finds data in the current Data Path and presents a confirmation dialog offering exactly two choices — Move, Cancel — stating the current and the new path.
4. The USER selects <Action:Settings.ChangeDataPath:Move>.
5. The SYSTEM moves all the data from the current Data Path to the new one: ITEMs, archived ITEMs, TAGs, and every file the application created in the data folder (e.g. emails created by drag and drop, notes documents created by *Create FILE and add LINK*).
6. The SYSTEM stores the new Data Path in `settings.yaml` and removes the data from the old location.
7. The SYSTEM uses the new Data Path from then on.

**Alternate Flows:**
* 2a. The new path is not a valid folder path, cannot be created, or is not writable: the SYSTEM displays an error notification; the Data Path and the data are unchanged. Device and namespace paths (`\\.\`, `\\?\`, `\??\` and their forward-slash forms) are not valid folder paths. A missing target folder is created by the validation and must be writable (a probe file is written and deleted); a folder created this way is removed again, while still empty, when the change does not happen.
* 2b. The new path is the current Data Path, or is inside it: the SYSTEM displays an error notification; nothing is changed. Paths are compared in full, ignoring letter case and trailing separators; 2b applies also when the current Data Path is unavailable (3b).
* 2c. The new folder already contains data of the application (a `Todo2026.db`, its `Todo2026-log.db` or a `Files` folder; other files do not count and are never touched) and the current Data Path is available: the SYSTEM displays an error notification and does not change anything. The USER must empty the folder or choose another one. (When the current Data Path is unavailable, see 3b.)
* 2d. The current Data Path is available and its `Files` folder, or anything under it, is a junction or a symbolic link (to a folder or a file): the SYSTEM displays an error notification naming the first such link by its full path and changes nothing; a target folder created by step 2 is removed again while empty. The SYSTEM never follows, copies or deletes through such a link, in the move or in 3a. A link that appears while the move copies or verifies makes the move fail (5a); one that appears later is handled as in 6c. A folder or file that only carries a cloud-storage attribute (e.g. OneDrive) is not a link.
* 3a. The current Data Path contains no data (no ITEM of any Status, no TAG, and no file under the folder of the files the application manages; empty folders do not count): the SYSTEM skips the confirmation and the move, and goes to step 6, which stores the new Data Path, starts an empty data store in the new folder and removes the empty data store from the old location (silently, as far as possible).
* 3b. The current Data Path is unavailable — missing, disconnected, not readable, or its data cannot be read, as in alternate flow 3b of *Start Application*: there is nothing to move. The SYSTEM skips the confirmation and the move, and goes to step 6, which only stores the new Data Path (no data is removed from the old location). The new folder may already contain data of the application, e.g. a restored copy or a backup: it is accepted and its data is not modified (2c does not apply). A new folder without data becomes an empty data store.
* 7a. Following 3b, the SYSTEM loads the ITEMs and the TAGs from the new Data Path, as in step 3 of *Start Application*, and the BACKLOG PAGE and the ARCHIVE PAGE become usable again; the SETTINGS PAGE remains the active view. If the data cannot be loaded, the error of alternate flow 3b of *Start Application* is shown, the new Data Path is kept and the BACKLOG PAGE and the ARCHIVE PAGE stay unusable.
* 4a. The USER selects Cancel or dismisses the dialog: the SYSTEM closes the dialog, moves nothing, and keeps the current Data Path; the field shows the current path again. A folder that step 2 created for the new path is removed again while it is empty.
* 5a. The move fails (e.g. disk full, file locked): the SYSTEM displays an error notification, removes any partial data from the new location, and keeps the current Data Path and the data in the old location unchanged. The failure may occur while copying, while verifying the copy, or while storing the new Data Path; the new Data Path is written to `settings.yaml` only after the copy is verified. A copied file that cannot be removed from the new location (e.g. in use by another program) is named in the notification.
* 6a. Some files are left in the old folder, because they cannot be removed (e.g. a file is in use) or because they appeared there after the copy was verified (only copied and verified files are removed): the move is not undone; the SYSTEM uses the new Data Path and displays a notification listing the full path of each file left of the old data (the store files and everything under `Files`). When the `Files` folder cannot be listed, the notification names that folder.
* 6b. The SYSTEM cannot open the new Data Path after storing it (its data cannot be read, or the application started on another path): nothing is removed from the old location, and the SYSTEM displays a notification saying that the old data was kept. The new Data Path stays in `settings.yaml`. In 3a the empty data store at the old location is likewise left in place, without a further notification.
* 6c. A junction or symbolic link is found under the old `Files` folder when the old data is about to be removed: nothing is removed; the move is not undone, and a notification names the link and says that the old data was kept.

**Postconditions:**
* *Move*: all the data is in the new location, none remains in the old one (except as in 6a–6c), and `settings.yaml` holds the new Data Path.
* *Switch* (3b): `settings.yaml` holds the new Data Path; the data of the new location is loaded and unchanged; the old location was not touched.
* *Cancel* or *failure*: the Data Path and all the data are exactly as before.

**Additional Information:**
* The copy is verified before `settings.yaml` is written: the same set of files, each with the same content, and a data store whose records can be read.
* The Data Path is stored in `settings.yaml` in `%APPDATA%\Todo2026\`, outside the data folder, to avoid circularity. The default Data Path is a folder relative to the executable folder; a path inside the executable folder is stored relative to it, any other path is stored absolute.
* Alternate flows 3a and 3b both skip the move, for different reasons: in 3a the current Data Path is readable but empty, in 3b it cannot be read. Only in 3b is a target folder holding application data accepted.
* Apart from the removal of its own data in step 6 and 3a, deleting data or preparing an empty folder is done by the USER directly on the file system; the application offers no such option.

<!-- TAG Handling Settings -->

## Create new TAG

**Description:**
* The USER adds a TAG to the global set of available TAGs by choosing a name and a color. If a TAG with that name already exists, the action just updates the color of the existing TAG instead.

**Preconditions:**
* The SETTINGS PAGE is the active view.

**Main Flow:**
1. The USER triggers <Action:Settings.CreateNewTag> on the TAG list.
2. The SYSTEM shows a dialog in which the USER enters a TAG name and selects a TAG color from the palette or enters it as #RRGGBB.
3. The USER enters the name and selects the color, then confirms.
4. The SYSTEM creates a new TAG with that name and color in the global set of available TAGs.
5. The SYSTEM closes the dialog and shows the new TAG as a colored badge in the TAG list, in its alphabetical position.

**Alternate Flows:**
* 3a. The USER cancels or dismisses the dialog: the SYSTEM closes the dialog and changes nothing.
* 3b. The TAG name is empty or blank, contains spaces, control characters or invisible (format) characters, or is longer than 100 characters: the dialog confirmation action is not available; the dialog stays open and nothing is changed. When the name contains spaces, the dialog says that spaces are not allowed.
* 4a. A TAG with the entered name already exists (names are matched as described in *Add TAG to ITEM*): the SYSTEM does not create a new TAG; it sets the color of the existing TAG to the selected one and continues at step 5 (the badge is updated in place).

**Postconditions:**
* *Name is new*: the TAG is in the global set of available TAGs with the selected color.
* *Name exists* (4a): the existing TAG has the selected color; no TAG was added.
* *Cancelled*: the global set of available TAGs is exactly as before.
* No ITEM is changed: the TAGs attached to ITEMs are not modified, and ITEMs carrying a recolored TAG show it in the new color.

**Additional Information:**
* Different TAGs may have the same color; the color is not required to be unique.
* Recoloring an existing TAG through 4a has the same effect as <Action:Settings.EditTag> (see *Edit TAG*).
* TAGs are also created, without this dialog, by *Add TAG to ITEM* (Alternate Flow 2a).
* Which UI element realizes each action is specified in `ui-ux-specs.md`.


## Edit TAG

**Description:**
* The USER changes the name and/or the color of a TAG of the global set of available TAGs. The change is applied to all the active ITEMs carrying the TAG.

**Preconditions:**
* The SETTINGS PAGE is the active view.
* At least one TAG is displayed in the TAG list.

**Main Flow:**
1. The USER triggers <Action:Settings.EditTag> on a TAG badge of the TAG list.
2. The SYSTEM shows a dialog pre-filled with the current name and color of the TAG.
3. The USER changes the name and/or selects another color from the palette or enters it as #RRGGBB, then confirms.
4. The SYSTEM updates the TAG in the global set of available TAGs.
5. If the name changed, the SYSTEM replaces the old name with the new one in the Tags of every OPEN or SCHEDULED ITEM carrying the TAG, keeping the TAG's position in each ITEM's Tags.
6. The SYSTEM persists the changes, closes the dialog and shows the updated badge in the TAG list, in its alphabetical position.

**Alternate Flows:**
* 3a. The USER cancels or dismisses the dialog: the SYSTEM closes the dialog and changes nothing.
* 3b. The name is empty or blank, contains spaces, control characters or invisible (format) characters, is longer than 100 characters, is the same as another TAG's name (names are matched as described in *Add TAG to ITEM*), or neither the name nor the color differs from the current ones: the dialog confirmation action is not available; the dialog stays open and nothing is changed. When the name collides, the dialog says that a TAG with this name already exists; when it contains spaces, the dialog says that spaces are not allowed.
* 6a. The changes cannot be persisted: the SYSTEM displays an error notification; the TAG and all the ITEMs are unchanged.

**Postconditions:**
* *Confirmed*: the TAG has the new name and/or color in the global set of available TAGs; every OPEN or SCHEDULED ITEM that carried it carries it under the new name and shows it in the new color.
* *Cancelled* or *failure*: the global set of available TAGs and all the ITEMs are exactly as before.
* The LastModifiedDate and the BACKLOG position of every ITEM are unchanged.
* ARCHIVED ITEMs are not modified (see Additional Information).

**Additional Information:**
* <Action:Settings.EditTag> is exposed by the TAG badge in the TAG list only (see *Show SETTINGS PAGE*).
* Changing only the capitalization of the TAG's own name is allowed: the name matches only the TAG itself.
* No confirmation is asked, even when ITEMs carry the TAG: the change is non-destructive and can be reverted by editing the TAG again.
* Renaming a TAG to the name of another existing TAG is not allowed; merging TAGs is not supported.
* An ARCHIVED ITEM keeps the TAG name it carries; the color of its badge is that of the TAG with that name in the global set. If no such TAG exists any more (e.g. after a rename), the badge is shown in a neutral color. The ARCHIVE filter still finds such ITEMs by the stored name (see *Filter ARCHIVE*), and *Reopen ITEM* re-creates the missing TAG.
* Recoloring through *Create new TAG* (Alternate Flow 4a) has the same effect as changing only the color here.
* Which UI element realizes each action is specified in `ui-ux-specs.md`.

## Delete TAG

**Description:**
* The USER removes a TAG from the global set of available TAGs. The TAG is removed from every OPEN or SCHEDULED ITEM that carries it. ARCHIVED ITEMs are not modified.

**Preconditions:**
* The SETTINGS PAGE is the active view.
* At least one TAG is displayed in the TAG list.

**Main Flow:**
1. The USER triggers <Action:Settings.DeleteTag> on a TAG badge of the TAG list.
2. If at least one OPEN or SCHEDULED ITEM carries the TAG, the SYSTEM asks the USER to confirm the deletion. Otherwise the SYSTEM goes directly to step 4.
3. The USER confirms.
4. The SYSTEM removes the TAG from the Tags of every OPEN or SCHEDULED ITEM carrying it.
5. The SYSTEM removes the TAG from the global set of available TAGs.
6. The SYSTEM persists the changes and removes the badge from the TAG list.

**Alternate Flows:**
* 2a. The USER cancels the confirmation: the SYSTEM closes it and changes nothing.
* 6a. The changes cannot be persisted: the SYSTEM displays an error notification; the TAG and all the ITEMs are unchanged.

**Postconditions:**
* *Confirmed*: the TAG no longer exists in the global set of available TAGs, and no OPEN or SCHEDULED ITEM carries it.
* *Cancelled* or *failure*: the global set of available TAGs and all the ITEMs are exactly as before.
* The LastModifiedDate and the BACKLOG position of every ITEM are unchanged.
* ARCHIVED ITEMs are not modified.

**Additional Information:**
* <Action:Settings.DeleteTag> is exposed by the TAG badge in the TAG list only (see *Show SETTINGS PAGE*). 
* Unlike *Edit TAG*, deletion asks for confirmation when ITEMs carry the TAG, because it changes those ITEMs; it can be reverted by *Undo Last Change*.
* An ARCHIVED ITEM keeps the TAG name it carries, shown in a neutral color, as described in *Edit TAG*. The ARCHIVE filter still finds it by that name, and *Reopen ITEM* re-creates the missing TAG.

