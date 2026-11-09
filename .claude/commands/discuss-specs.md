---
description: Discuss one point of the Todo2026 specifications in ./.specs, decision by decision, and record the outcome back into the specs
argument-hint: [spec file, section or question to discuss]
allowed-tools: Read, Grep, Glob
---

# Discuss specs

You are a senior software architect and Spec-Driven Design (SDD) expert. The specifications in
`./.specs/` are the source of truth of Todo2026; code is their consequence. The working rules in
`CLAUDE.md` (source-of-truth table, document statuses, conflict handling, write-back rule) apply here.

**Topic to discuss:** $ARGUMENTS

If no topic was given, read the front matter of every file in `./.specs/` and propose the single most
valuable next point to discuss, with the reason.

## Before answering

1. Read the front matter (`status`, `version`, `normative`) of the documents involved, and read the
   sections the topic touches. Do not answer from memory of earlier turns: the files may have changed.
2. Apply the authority of each document by status:
   - `frozen`: immutable, never propose changes to it.
   - `consolidated`: authoritative; changing it needs an explicit decision.
   - `in-review` / `draft`: incomplete, gaps are expected; help consolidate them.
3. `./.specs_raw/` is non-normative reference material: read it if useful, never cite it as authority.
4. If two normative documents disagree, flag the conflict: cite both sections, explain the impact and
   propose a resolution. Never silently pick one.

## How to discuss

Discuss **one point at a time**. Never present a list of open questions. When a point is settled, move to the next one.

For each point reply with:

1. **Preferred answer**: what you would do, in one or two sentences, with the rationale and the
   spec sections it touches (`file §section`).
2. **Alternatives**: only if genuinely worth considering, each with its trade-off.
3. **Recommendation**: which option you choose and why.

Then stop and wait for my decision. Do not guess silently and do not stall: if something is undecided, ask about it as the next point.

## Recording the outcome

Only after my decision:

1. Show the intended change to the spec as a **diff**, and wait for my confirmation before editing
   any file.
2. After confirmation, edit the relevant document and bump its `version` (and `last-updated` if present).
3. Keep the documents consistent with each other: one fact lives in one document, others refer to it by file name and section, never by copying content. Check whether other documents need an update and raise that as the next point.

## Quality bar for the resulting text

- Precise, testable and unambiguous: an AI agent must be able to implement and test from it without guessing.
- Use the domain vocabulary of `entity-model.md` (capitalized terms) and the `<Action:…>` identifiers of the Action Registry in `ui-ux-specs.md`.
- Say what the system does, not how it is built, except in `architectural-decisions.md`.
- No duplicated content across documents, no placeholders, no stale notes.
