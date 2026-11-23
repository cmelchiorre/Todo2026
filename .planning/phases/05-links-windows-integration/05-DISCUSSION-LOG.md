# Phase 5: LINKs & Windows Integration - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md - this log preserves the alternatives considered.

**Date:** 2026-11-23
**Phase:** 5-LINKs & Windows Integration
**Areas discussed:** Opening safety policy, Embedded link click (SC-3), Outlook email conversion, .docx creation, Drop handling and feedback, Managed file lifecycle, Phase 4 security prerequisites, Smoke baseline

The USER delegated every decision (standing instruction of 2026-11-15, repeated 2026-11-23) and asked that the two product decisions (link-opening allowlist, SC-3) be recorded as recommended defaults pending confirmation. No question was put to the USER; each row shows the option chosen as the recommended default.

---

## Opening safety policy (WR-02, R-2)

| Option | Description | Selected |
|--------|-------------|----------|
| Allowlist + confirm for code-running files | http/https/mailto only; relative paths confined to `Files\`; executable-type files ask first | yes |
| Block code-running files outright | Same URL and path rules, executables never open | |
| Open anything the shell accepts | Matches the literal spec text, leaves custom protocols and tampered paths open | |

**Choice:** first option (recommended). **Notes:** pending USER confirmation, spec diffs P1, P2, P4, P5 proposed in CONTEXT.md.

## Embedded link click (SC-3)

| Option | Description | Selected |
|--------|-------------|----------|
| Ctrl+Click in editable mode, click in read-only | Word convention, caret placement stays natural, tooltip teaches it | yes |
| Plain click always opens | Literal spec text, but placing the caret in or editing link text becomes awkward | |
| A separate "open" affordance per link | More UI for a rare action | |

**Choice:** first option (recommended). **Notes:** pending USER confirmation, spec diff P3.

## Outlook email conversion

| Option | Description | Selected |
|--------|-------------|----------|
| Research first: MsgReader + MimeKit (MIT) vs no-package options, real-Outlook spike | The `.msg` virtual file is what Outlook drags; no EML export in Outlook's SaveAs | yes |
| Outlook COM automation | Needs Outlook installed and running, still no EML output | |
| Hand-written MSG parser | Large, risky | |

**Choice:** research, no package before the USER confirms and the spec records it. **Notes:** the USER's Outlook flavor (classic or new) is unknown.

## .docx creation

| Option | Description | Selected |
|--------|-------------|----------|
| `System.IO.Packaging`, no package | Minimal valid empty package in the base library | yes |
| Open XML SDK package | Heavier, belongs to Phase 6's export decision | |
| Ship an empty template file | Extra asset to maintain | |

## Drop handling and feedback

| Option | Description | Selected |
|--------|-------------|----------|
| Fixed detection order, drag source supplies titles, no network | Offline by constraint | yes |
| Fetch page titles over HTTP | Violates offline constraint, adds a failure mode | |

## Managed file lifecycle

Followed the use cases as written (stage on remove, delete on Save, delete created files on Discard, three-way Delete ITEM dialog); added the ordering rule that the record is written before any file is deleted and a failed file deletion never fails Save.

## Phase 4 security prerequisites

| Option | Description | Selected |
|--------|-------------|----------|
| First plan of Phase 5: attribute-value allowlist + Save validates Contents | Matches the audit's "before any link activation" | yes |
| Leave for Phase 6 | Leaves the reproduced request/hang open while links go live | |

## Smoke baseline

| Option | Description | Selected |
|--------|-------------|----------|
| One end-of-phase hands-off run (All) | Covers the old and new scenarios, asks the USER once | yes |
| Extra baseline run now | Asks the USER twice for the same information | |

## Claude's Discretion

Kind-icon heuristic, executable-type list contents, seam names, slug details, UI-thread versus worker for ShellExecute, view/view-model split of the Links control.

## Deferred Ideas

Network title/favicon fetch, orphan clean-up action, multi-item drops, existence indicator on rows (see CONTEXT.md).
