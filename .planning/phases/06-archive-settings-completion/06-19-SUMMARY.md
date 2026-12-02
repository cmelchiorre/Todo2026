---
phase: 06-archive-settings-completion
plan: 19
subsystem: links-windows-integration
tags: [open-link, shortcut, lnk, final-path, junction, mimekit, msgreader, in-reply-to, references]

requires:
  - phase: 05-links-windows-integration
    provides: TargetOpener, ManagedFileStore, FinalPath, ExecutableTypes, MsgEmailConverter (the code under repair)
provides:
  - ExecutableTypes.ResolvedByShell (the shortcut type launched without an association query)
  - TargetOpener that checks the association before the confirmation and launches the verified final path
  - ManagedFileStore that deletes the verified final path
  - MsgEmailConverter.CopyThreadHeaders (In-Reply-To and References in the .eml built from a .msg)
affects: [open-link, delete-or-archive-item, export-archive, add-link-drag-and-drop]

actuals:
  tokens: 8200
  tasks: 3
  commits: 6
plan_head_before: d8faa57b40a2675d409b42f1a4571d7afbcbd38f
plan_head_after: 08cc3bfa299044edf2962536d942a678ef42d88e

tech-stack:
  added: []
  patterns:
    - "The path that passed a containment check is the path that is acted on (launch and delete)"
    - "Cheap, fail-closed query (association) before the question to the USER"

key-files:
  created: []
  modified:
    - src/Todo2026.Core/Links/ExecutableTypes.cs
    - src/Todo2026.App/Services/Links/TargetOpener.cs
    - src/Todo2026.App/Services/Links/ManagedFileStore.cs
    - src/Todo2026.App/Services/Email/EmailConverter.cs
    - tests/Todo2026.Tests/ExecutableTypesTests.cs
    - tests/Todo2026.Tests/TargetOpenerTests.cs
    - tests/Todo2026.Tests/ManagedFileStoreTests.cs
    - tests/Todo2026.Tests/EmailConverterTests.cs
    - tests/Todo2026.Tests/Fixtures/Email/README.md

key-decisions:
  - "The association is checked inside the worker step that inspects the file (one hop), so the confirmation is still the first thing that runs back on the UI thread"
  - "The type rules (RunsCode, ResolvedByShell, association) look at the final path of a managed target, so a link inside Files\\ cannot change type after the check"
  - "MimeKit holds a single In-Reply-To id: the first id is kept; References keeps all, in the stored order"

patterns-established:
  - "Found.LaunchPath: what is started, never the text path of a managed target"

requirements-completed: [ARCH-02, ARCH-07]

duration: 62min
completed: 2026-12-02
status: complete
---

# Phase 6 Plan 19: Open LINK, managed deletion and copied-email hardening Summary

**A shortcut LINK opens through the shell after the USER confirms it, no code-running file asks and then fails, launch and deletion act on the verified final path, and a `.msg` copy keeps In-Reply-To and References.**

## Performance

- **Duration:** about 62 min
- **Started:** 2026-12-02T11:37:00Z (approximate)
- **Completed:** 2026-12-02T12:45:00Z
- **Tasks:** 3 (a tracer and two TDD tasks)
- **Files modified:** 9

## Accomplishments

- IN-04 (D-30, USER decision): a `.lnk` LINK asks "Open this file?" (Cancel focused) and, once confirmed, goes to the shell without the association query; it no longer ends with "No application is associated with .lnk files." Cancel starts nothing. `ExecutableTypes.ResolvedByShell` is true only for `.lnk`; `RunsCode` stays true for it.
- IN-04 second half: for every other file the association is checked before the question, so `tool.hta` (no handler) shows "No application is associated with .hta files." without asking; `run.cmd` with a handler still asks first and starts after the confirmation.
- IN-01 (05-SECURITY R-1): `TargetOpener` launches `Found.LaunchPath` (the final path that passed the containment check for a managed target, the full path for a local one) and `ManagedFileStore.DeleteFile` runs `File.Delete(real)`. A junction inside `Files\` leading to another folder inside `Files\` starts and deletes at the real location; a junction leading outside is still refused.
- Phase 5 COVERAGE `msg:message-ids`: `MsgEmailConverter.CopyThreadHeaders` copies In-Reply-To and References from `Storage.Message.Headers`; the real fixture `outlook-nested.msg` carries both and is asserted; messages without them get neither header.

## Task Commits

1. **Task 1: tracer, a shortcut LINK opens through the shell** - `9ddf517` (test, RED), `a6cc710` (feat, GREEN)
2. **Task 2: association before the question, final-path launch and delete** - `8c781e2` (test, RED), `e75aa18` (feat, GREEN)
3. **Task 3: In-Reply-To and References in the .eml copy** - `be22489` (test, RED), `08cc3bf` (feat, GREEN)

**Plan metadata:** the commit that adds this SUMMARY (docs: complete plan).

## TDD notes

- RED evidence per task is the failing run on the planned assertions: Task 1 failed 4 rows (3 `ResolvedByShell` true rows against a stub returning false, 1 opener row `NoApplication` instead of `Launched`); Task 2 failed 4 rows (final-path launch, two association-order rows, `.hta` row); Task 3 failed 3 rows (`InReplyTo` null against a no-op stub). Stubs in the RED commits exist only so the test project compiles; each was replaced in the GREEN commit.
- Task 2 deletion row (`DeleteFiles_AFileReachedThroughAJunctionInsideFiles_IsDeletedAtItsRealLocation`) is a characterisation test: the OS already follows the junction, so it passes before and after. The swap-after-check window the change closes cannot be reproduced deterministically in a test; the behavior is the `File.Delete(real)` line, checked by the plan's grep criteria.

## Decisions Made

- The association check lives in the worker step `Inspect` (after existence and containment, skipped for folders and for `ResolvedByShell` files), not in a second `Task.Run` before the confirmation. One worker hop, so the "dialog opened between the worker checks and the question" guard (`ADialogOpenedDuringTheChecks_IsNotStackedOn_AndNothingStarts`) keeps its meaning.
- RunsCode / ResolvedByShell / the association are evaluated on the final path of a managed target. A symbolic link inside `Files\` named `a.txt` that points at `evil.exe` inside `Files\` therefore asks like `evil.exe`. For local targets nothing changes.
- `CopyThreadHeaders` keeps the first In-Reply-To id (MimeKit's `InReplyTo` is a single id), keeps every References id, drops an id that is not a plain ASCII message id instead of failing the conversion, and ignores a malformed In-Reply-To (`ArgumentException` from MimeKit).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Existing `AFileThatRunsCode_*` rows asserted the old order**
- **Found during:** Task 2 (RED)
- **Issue:** `AFileThatRunsCode_AsksFirst_*` and `_Cancelled_*` asserted zero association queries before and after the question, and `ADialogOpenedDuringTheChecks_*` asserted zero queries. The plan truth (association before the question) makes those assertions wrong; the plan's "stay green" refers to their behavior rows, not to the order assertion.
- **Fix:** the first two now assert exactly one `.EXE` query before the question; the third drops the query-count assertion (stacking is what it tests).
- **Files modified:** tests/Todo2026.Tests/TargetOpenerTests.cs
- **Committed in:** `8c781e2`

**2. [Rule 3 - Blocking] `CopyThreadHeaders` is `public static`, not `internal static`**
- **Found during:** Task 3 (RED)
- **Issue:** the App assembly has no `InternalsVisibleTo`, so the test project cannot reach an internal seam; adding one is a project-wide visibility change outside this plan.
- **Fix:** the seam is `public static` on the already public `MsgEmailConverter`, with a comment saying why.
- **Files modified:** src/Todo2026.App/Services/Email/EmailConverter.cs
- **Committed in:** `be22489`, `08cc3bf`

**Total deviations:** 2 auto-fixed (1 Rule 1, 1 Rule 3). **Impact:** no scope creep.

## MsgReader 6.2.1 members used (Task 3 step 1)

`Storage.Message.Headers` (null when the message never crossed a mail server) returning `MsgReader.Mime.Header.MessageHeader`, whose `InReplyTo` and `References` are string collections of ids already without angle brackets. The [ASSUMED] API in the plan was correct; the raw `TransportMessageHeaders` text was not needed. No real-file gap: `outlook-nested.msg` (already in the fixtures, no new file, no new provenance row) carries both headers, recorded in `tests/Todo2026.Tests/Fixtures/Email/README.md`.

## Issues Encountered

- `scripts/verify.ps1` printed `VERIFY FAILED: test` in this worktree: 2254 passed, 14 failed (first run) and 19 failed (second run), all WPF focus, popup and keyboard tests (`ItemPageTagBarViewTests`, `ItemPageFocusTests`, `ItemPageViewingTests`, `BacklogCardViewTests`, `BacklogFilterViewTests`, `DateSelectorViewTests`, `TabStopTests`) failing on `entry.IsKeyboardFocused` or a missing popup item. The failing set changed on every run (14, 19, 7, 4, 6 failures across five runs, including reruns of those classes alone), which is the known flake class while two other plans run tests on the same desktop. None of those classes touches Links, Email or Core code changed here. Every non-WPF test passed, as did all filters named in the three tasks (139 rows for Task 2, 90 for Task 3, 76 for Task 1). The orchestrator should rerun `scripts/verify.ps1` on the merged result when the desktop is quiet. Captured output: scratchpad `run2.txt`.

## Known Stubs

None.

## Threat Flags

None. T-06-45 (shortcut keeps the confirmation, Cancel focused), T-06-46 (final-path launch and delete) and T-06-47 (ids validated, MimeKit writes them) are mitigated as planned; T-06-SC: no package or fixture added.

## Human check (end of phase, from the plan)

Create a LINK to a desktop shortcut (`.lnk`) on the Debug build and click it: "Open this file?" appears with Cancel focused; Open starts the shortcut's program. Not run here (no test starts a process).

## Decisions needing spec write-back

Not applied (`.specs/` is never edited by the executor); to be presented to the USER as diffs:

- system-use-cases *Open LINK* 3a: "A shortcut (`.lnk`) is handed to the operating system, which resolves it; no association is queried for it. For every other file the association is checked before the confirmation of 3d." (D-30, IN-04).
- system-use-cases *Open LINK* Additional Information: "A managed Target is launched and deleted at the real location that was checked, not through its text path." (D-30, IN-01).
- architectural-decisions 1.5 (`.eml` built from a `.msg`): Message-Id, In-Reply-To and References are kept (was: Message-Id only); In-Reply-To keeps the first id (D-30).
- Optional, from this execution: the type rules (code-running, shortcut, association) apply to the final path of a managed target.

## Next Phase Readiness

Plans 06-19 and 06-20 are independent as declared. Nothing blocks the wave merge; the verify gate needs a rerun on a quiet desktop.

## Self-Check: PASSED

- Files: ExecutableTypes.cs, TargetOpener.cs, ManagedFileStore.cs, EmailConverter.cs, the four test files and the fixtures README exist and are committed.
- Commits `9ddf517`, `a6cc710`, `8c781e2`, `e75aa18`, `be22489`, `08cc3bf` are ancestors of HEAD.
- Acceptance greps: `ResolvedByShell` definition 1, use in TargetOpener 1, `File.Delete(full)` 0, `File.Delete(real)` 1, `LaunchPath` 5, `InReplyTo` 2, `References` 2.
- `scripts/verify.ps1`: not green because of the WPF focus flake documented above (not a self-check pass for that gate).

---
*Phase: 06-archive-settings-completion*
*Completed: 2026-12-02*
