# Phase 2: Backlog Core - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-11-11
**Phase:** 2-Backlog Core
**Areas discussed:** Card look, Dialogs & ITEM PAGE host, Drag-to-reorder feel, Undo/Redo controls

---

## Gray area selection

| Option | Description | Selected |
|--------|-------------|----------|
| Card look | OPEN vs SCHEDULED background, text overflow, empty TAG and Deadline/Reminder areas | ✓ |
| Dialogs & ITEM PAGE host | Overlay vs separate window, blank-Title rejection, minimal ITEM PAGE content and Close | ✓ |
| Drag-to-reorder feel | Drop indicator, Esc to cancel, scrolling, keyboard alternative | ✓ |
| Undo/Redo controls | Button placement, icons and tooltips, feedback after Undo/Redo/Archive | ✓ |

**User's choice:** all four areas, and asked Claude to act as expert designer and senior developer, choose the best option for each point, report briefly, and ask for confirmation.
**Notes:** Because of that instruction the per-question loop was replaced by one proposal covering the four areas. The user replied `confirm` without changes.

---

## Card look

| Option | Description | Selected |
|--------|-------------|----------|
| White OPEN, pastel-yellow SCHEDULED | Warm tint is distinct from the lavender-blue page background | ✓ |
| Pastel blue or lavender for SCHEDULED | Consistent with the palette but nearly the same as the page background (`#EEF2FC`) | |
| Accent-coloured SCHEDULED | Too heavy; conflicts with the calm style (§1.4: no strong fills) | |

**User's choice:** the proposed set (white vs pastel yellow; Status icon repeats the state; Title one line, Description up to 2 lines; empty TAG and date areas collapse; expired dates as a peach pill; 16 DIP gaps).
**Notes:** none.

## Dialogs & ITEM PAGE host

| Option | Description | Selected |
|--------|-------------|----------|
| In-window overlay dialogs | Scrim plus centred rounded panel, one reusable host | ✓ |
| Separate modal WPF windows | Simpler to build but shows OS chrome and breaks the soft-modern style | |

**User's choice:** overlay dialogs; Create disabled while the Title is blank; Archive primary with default focus, Delete neutral, Cancel secondary; minimal ITEM PAGE with a circular × Close (Esc), read-only Title and Description, no Undo/Redo.
**Notes:** none.

## Drag-to-reorder feel

| Option | Description | Selected |
|--------|-------------|----------|
| Insertion line plus ghost copy, source dimmed | Clear drop slot, auto-scroll near the edges, Esc cancels | ✓ |
| Live reflow of cards while dragging | Livelier but harder to cancel and to test | |
| Keyboard alternative in Phase 2 | Not in the Action Registry; would need a spec change | (deferred) |

**User's choice:** insertion line plus ghost; grip always visible at low contrast; same-position drop is a no-op.
**Notes:** the keyboard alternative is a deferred idea.

## Undo/Redo controls

| Option | Description | Selected |
|--------|-------------|----------|
| Circular buttons in the header, tooltips name the step, no toast, brief highlight of the affected card | Calm UI; uses the existing `HistoryStep.Description` | ✓ |
| Toast with an Undo link after each action | More feedback but noisier and beyond the spec | |

**User's choice:** the proposed set; Ctrl+Z, Ctrl+Y, Ctrl+Shift+Z only when no dialog is open; depth stays at 50.
**Notes:** none.

---

## Claude's Discretion

Icon choices from Heroicons v2.2.0 and the custom grip geometry; the drag technique; the history-step representation; tooltip wording; animation durations within 150-200 ms; how the list becomes observable.

## Deferred Ideas

- Keyboard alternative for manual ordering (spec change needed).
