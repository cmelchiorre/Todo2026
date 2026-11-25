---
phase: 05-links-windows-integration
plan: 02
subsystem: links-policy
status: complete
tags: [links, path-policy, security, wpf-dialog, core]

requires: []
provides:
  - "Todo2026.Core.Links.TargetClassifier (Classify, IsAcceptable; TargetKind, TargetClass; reason constants)"
  - "Todo2026.Core.Links.ManagedPath (FilesFolder, TryResolve, IsManaged, Folder, Slug, FileName, RelativeTarget; ManagedFileKind)"
  - "Todo2026.Core.Links.LinkRules (BothRequired, CaptionRequired, TargetRequired, TargetHint, CaptionError, TargetError, DialogMessage)"
  - "Todo2026.Core.Links.ExecutableTypes (RunsCode, All)"
  - "Ctrl+K link dialog validates targets with the D-02 rule"
affects: [05-04 opener, 05-09 file store, 05-12 new document, 05-13 email, 05-17 staged removal, link dialogs]

actuals:
  tokens: 11000
  tasks: 2
  commits: 4
plan_head_before: bd5cf31f2ef229f9f3bfdb5c37d78b570a3dc8f4
plan_head_after: 68c251fdebb395504828c1f6d37105a8cb37317e

tech-stack:
  added: []
  patterns:
    - "Shape-first target classification: device prefixes, URL regex (2+ chars before ':'), IsPathFullyQualified, then managed containment"
    - "Containment via Path.GetFullPath(relative, base) + OrdinalIgnoreCase prefix + 'not the root', never Path.Combine on untrusted text"
    - "Rule classes in Core as the single source of dialog texts (like TagRules)"

key-files:
  created:
    - src/Todo2026.Core/Links/TargetClassifier.cs
    - src/Todo2026.Core/Links/ManagedPath.cs
    - src/Todo2026.Core/Links/LinkRules.cs
    - src/Todo2026.Core/Links/ExecutableTypes.cs
    - tests/Todo2026.Tests/TargetClassifierTests.cs
    - tests/Todo2026.Tests/LinkRulesTests.cs
    - tests/Todo2026.Tests/ExecutableTypesTests.cs
    - tests/Todo2026.Tests/ManagedPathTests.cs
  modified:
    - src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs
    - tests/Todo2026.Tests/LinkDialogViewModelTests.cs

key-decisions:
  - "A file: URI whose local path is not fully qualified (or has a device prefix) is refused with NotAFullPath, not SchemeNotAllowed (more accurate reason)"
  - "ManagedFile and address targets keep the trimmed verbatim text as Path; only file: URIs are decoded (uri.LocalPath)"
  - "ManagedPath.IsManaged resolves against a synthetic root C:\\Todo2026-Data; TryResolve throws ArgumentException for a data path that is not fully qualified and returns false for text GetFullPath cannot normalise (embedded NUL)"
  - "mailto needs a non-blank recipient before '?' (mailto: and mailto:?subject=x are refused)"
  - "ExecutableTypes holds the full research Pattern 5 list (superset of D-01), [ASSUMED], no macro-enabled Office types"

patterns-established:
  - "Every later LINK feature asks TargetClassifier/ManagedPath/ExecutableTypes instead of re-deriving the policy"

requirements-completed: [ITEM-11, ITEM-15, ITEM-18, INTEG-01]

coverage:
  - id: D1
    description: "Shape-based target classification with accept and reject corpus (51 DataRows)"
    requirement: "ITEM-18"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetClassifierTests.cs"
        status: pass
  - id: D2
    description: "Ctrl+K link dialog refuses non http/https/mailto schemes, drive-relative paths and non-managed relative paths with the D-02 hint"
    requirement: "ITEM-11"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/LinkDialogViewModelTests.cs; tests/Todo2026.Tests/LinkRulesTests.cs"
        status: pass
  - id: D3
    description: "Managed file containment, folder, file name and slug"
    requirement: "ITEM-15"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ManagedPathTests.cs"
        status: pass
  - id: D4
    description: "One list of code-running extensions (D-01 subset test)"
    requirement: "INTEG-01"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ExecutableTypesTests.cs"
        status: pass

duration: ~25min
completed: 2026-11-25
---

# Phase 5 Plan 02: Link target policy (TargetClassifier, ManagedPath, LinkRules, ExecutableTypes) Summary

**Shape-based target classification (http/https/mailto, complete local paths, managed relative paths inside Files\), containment and D-12 naming of managed files, one code-running extension list, and the Ctrl+K link dialog now enforcing the D-02 rule and hint.**

## Performance

- Duration: about 25 minutes
- Tasks: 2 of 2 (Task 1 tracer, Task 2 auto), both TDD
- Files: 10 (4 Core sources created, 1 App view model modified, 4 test classes created, 1 test class modified)

## Accomplishments

- `TargetClassifier.Classify` decides by text shape: empty, then device prefixes (`\\?\`, `\\.\`, `//?/`, `//./`, `\??\`), then the URL shape regex followed by `Uri.TryCreate` (file: URI to its decoded local path; http/https with a host and mailto with a recipient as WebAddress, lower-case scheme; any other scheme refused), then `Path.IsPathFullyQualified`, then rooted or ':' text refused, then `ManagedPath.IsManaged`.
- `ManagedPath.TryResolve` refuses empty, ':' (ADS, drive-relative), rooted text, traversal out of `Files\`, `Files` and `Files\` themselves, and text the framework cannot normalise; it never uses `Path.Combine` on untrusted text. The junction check stays with the opener (plan 05-04), as commented.
- `ManagedPath.Folder/Slug/FileName/RelativeTarget`: `Files\yyyy\MM\note-yyyyMMdd-HHmmss-<slug>[-n].docx` / `email-...eml`; slug folded to ASCII, max 40, `untitled` fallback, never ends with '-', '.' or space.
- `ExecutableTypes`: one OrdinalIgnoreCase set, `RunsCode` on the last extension.
- `LinkRules` is the single source of the dialog texts; `LinkDialogViewModel.Message` is `LinkRules.DialogMessage(Caption, Target, targetReadOnly: false)`. The framework-parser rule and the two private text constants are gone; `TargetPrompt` stays "File path or URL".
- Phase 4 stored targets (`C:\My Docs\a b.docx`, `\\server\share\x y.txt`, `Files\2026\11\note-1.docx`) all stay acceptable; ContentsLink and ItemPageContents tests pass unchanged.

## Task Commits

1. Task 1 RED: `1367a39` test(05-02): add failing target classification, link rules and D-02 dialog tests
2. Task 1 GREEN: `2cde8d9` feat(05-02): link dialog validates targets through TargetClassifier, ManagedPath and LinkRules (D-02, D-17, D-23)
3. Task 2 RED: `4617a94` test(05-02): add failing executable-types and managed file naming tests
4. Task 2 GREEN: `68c251f` feat(05-02): ExecutableTypes list and managed file naming (D-01, D-12, D-17)

## Verification

- Task 1 filter (TargetClassifier, LinkRules, LinkDialog, ContentsLink, ItemPageContents): 136 passed, 0 failed. Tracer gate re-run (interactive mode, end-of-phase, automated-only verify): passed, then expanded.
- Task 2 filter (ExecutableTypes, ManagedPath, TargetClassifier, ProjectSettings): 117 passed, 0 failed (Core still references only LiteDB and YamlDotNet).
- `scripts/verify.ps1`: 1267 passed, 2 ignored (pre-existing), 0 failed; `VERIFY PASSED`.

## TDD Gate Compliance

Each task has a `test(05-02)` RED commit (build failed on the missing `Todo2026.Core.Links` types) followed by a `feat(05-02)` GREEN commit. No REFACTOR commit was needed.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] ManagedPathTests used `Path` without a System.IO import**
- Found during: Task 2 GREEN build
- Issue: the test project has no implicit `System.IO` using, so `Path.Combine` in the round-trip test did not compile
- Fix: the expected full path is built by string concatenation (`Data + "\\" + target`)
- Files modified: tests/Todo2026.Tests/ManagedPathTests.cs
- Commit: 68c251f

### Minor implementation choices (autonomous mode)

- A malformed `file:` URI is refused with `NotAFullPath` rather than `SchemeNotAllowed` (the plan's "anything else" wording is ambiguous for this case; the path reason is the accurate one).
- `TryResolve` throws `ArgumentException` for a data path that is not fully qualified (a programming error), and returns false when `GetFullPath` throws on the relative text (embedded NUL, too long).
- `FileName` throws for `attempt < 1`. `ManagedPath.MaxSlugLength` (40) is public.

## Known Stubs

None.

## Threat Flags

None. No new endpoint, file access or trust boundary beyond the plan's threat model (T-5-05..T-5-08 mitigated as planned; junction handling deferred to 05-04 as the plan states).

## Decisions needing spec write-back

These go to the USER for confirmation; no spec file was edited.

1. **Spec text out of date (FLAG, conflict).** `.specs/ui-ux-specs.md` 1.11 "Link dialog" still says the hint "Enter a file path or a URL." and that Set link is disabled when "the target is neither a path nor a URL", while D-02 (confirmed by the USER on 2026-11-23, recorded in `.specs/system-use-cases.md` *Add LINK (Manual)* and *Edit LINK*) sets the rule "a local path or an http, https or mailto URL" and the hint "Enter a file path or an http, https or mailto address.". Impact: the code follows D-02; the ui-ux sentence contradicts it until updated. Proposed diff (ui-ux-specs 1.11):
   ```diff
   - ... while either field is empty, or the target is neither a path nor a URL, "Set link" is disabled and a hint says "Enter a caption and a target." or "Enter a file path or a URL."
   + ... while either field is empty, or the target is neither a complete local path, a path inside the managed files folder, nor an http, https or mailto URL, "Set link" is disabled and a hint says "Enter a caption and a target." or "Enter a file path or an http, https or mailto address."
   ```
2. **Code-running list** (`.specs/system-use-cases.md` *Open LINK* Additional Information, or `.specs/architectural-decisions.md` 1.5), add:
   ```diff
   + The list of file types that run code is kept in one place in the code; it extends the examples of 3d with the widely published high-risk types; macro-enabled Office files are not in it.
   ```
3. **Managed file slug** (`.specs/system-use-cases.md` §3 "Managed LINK files"), add:
   ```diff
   + The slug is the lower-case ASCII form of the Caption or subject (accents removed, other characters as single hyphens, at most 40 characters, "untitled" when empty); a name collision adds -2, -3.
   ```
4. **Refused path shapes** (`.specs/system-use-cases.md` *Open LINK* 3c, precision), add:
   ```diff
   + Device paths (\\?\, \\.\), drive-relative paths (C:x) and rooted paths without a drive (\x) are refused like other targets that are not complete paths; a relative Target is accepted by the link dialog only inside the managed files folder.
   ```
5. **mailto recipient (refinement, minor).** A `mailto:` target needs a recipient before any `?`; `mailto:` and `mailto:?subject=x` are refused. Proposed addition to *Open LINK* 3c: "A mailto address without a recipient is refused."

## Next Phase Readiness

Plans 05-04 (opener), 05-09 (file store), 05-12 (new document), 05-13 (email) and 05-17 (staged removal) can call `TargetClassifier.Classify`, `ManagedPath.TryResolve`, `ManagedPath.RelativeTarget` and `ExecutableTypes.RunsCode` directly. 05-04 still owns the junction (final path) check and the folder-before-extension rule.

## Self-Check: PASSED

- All 8 created files and 2 modified files exist in the worktree.
- Commits 1367a39, 2cde8d9, 4617a94, 68c251f are ancestors of HEAD.
