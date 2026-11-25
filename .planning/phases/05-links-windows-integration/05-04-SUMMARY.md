---
phase: 05-links-windows-integration
plan: 04
subsystem: links-opener
status: complete
tags: [links, open-link, shell, p-invoke, assocquerystring, junction, security, wpf]

requires:
  - phase: 05-links-windows-integration
    provides: "05-02 TargetClassifier / ManagedPath / ExecutableTypes; 05-03 Links control and page commands; 05-15 kind icons, caption tooltip, scrolling list"
provides:
  - "Todo2026.App.Services.Links: ITargetLauncher / ShellTargetLauncher (UseShellExecute = true), IFileAssociation / ShellFileAssociation (AssocQueryStringW, fail closed), FinalPath.TryGet (internal, GetFinalPathNameByHandleW)"
  - "TargetOpener.OpenAsync(string) -> OpenOutcome { Launched, Refused, Missing, NoApplication, Cancelled, Failed }; TargetOpener.NoticeTitle"
  - "ItemPageViewModel ctor parameter TargetOpener opener (after TagService); OpenLinkCommand (CanOpenLink = no dialog open; available when IsReadOnly)"
  - "LinkRowViewModel.OpenAutomationName (\"Open LINK '<caption>'\")"
  - "Style.Button.LinkCaption; caption button AutomationId ItemPage.Link.Open (inner TextBlock keeps ItemPage.Link.Caption); tooltip = Target"
  - "CompositionRoot (ready block): ITargetLauncher, IFileAssociation, TargetOpener singletons with startup.DataPath"
  - "Tests: Support/FakeShell.cs (FakeTargetLauncher, FakeFileAssociation), Support/Junction.cs, BacklogFixture.DataPath/Launcher/Associations/Opener"
affects: [05-05 Ctrl+Click on embedded links, 05-16 code-running confirmation, 05-12 new document association check, 05-14 smoke, phase-6 read-only page]

actuals:
  tokens: 17600   # chars/4 over the realized diff of the 18 changed files (70508 chars)
  tasks: 2
  commits: 4
plan_head_before: a89b01da93f76b689bf625ca61c47068fcde3525
plan_head_after: 172dafb11241e608bc2cec7b2ece616fe4d06329

tech-stack:
  added: []
  patterns:
    - "Open policy in one App service behind two seams (launcher, association): classify -> resolve/contain -> exists -> folder first -> final-path containment -> [05-16 code prompt] -> association -> launch"
    - "Disk, association and launch work on Task.Run; notices after the await on the caller's thread"
    - "P/Invoke as DllImport + CharSet.Unicode + char[] buffers + DefaultDllImportSearchPaths(System32), private/internal, no AllowUnsafeBlocks"
    - "Tests create directory junctions with FSCTL_SET_REPARSE_POINT, never by starting a process"

key-files:
  created:
    - src/Todo2026.App/Services/Links/TargetLauncher.cs
    - src/Todo2026.App/Services/Links/FileAssociation.cs
    - src/Todo2026.App/Services/Links/FinalPath.cs
    - src/Todo2026.App/Services/Links/TargetOpener.cs
    - tests/Todo2026.Tests/Support/FakeShell.cs
    - tests/Todo2026.Tests/Support/Junction.cs
    - tests/Todo2026.Tests/TargetOpenerTests.cs
    - tests/Todo2026.Tests/ItemPageOpenLinkTests.cs
  modified:
    - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Links.cs
    - src/Todo2026.App/ViewModels/LinkRowViewModel.cs
    - src/Todo2026.App/Views/LinksView.xaml
    - src/Todo2026.App/Resources/Styles/Buttons.xaml
    - src/Todo2026.App/CompositionRoot.cs
    - tests/Todo2026.Tests/Support/BacklogFixture.cs
    - tests/Todo2026.Tests/ItemPageLinksTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs
    - tests/Todo2026.Tests/CompositionRootTests.cs

key-decisions:
  - "The final-path containment check also applies to an existing managed FOLDER (Files\\2026\\junc itself), not only to files: a junction must not open an outside folder in Explorer"
  - "A path that FinalPath cannot read (handle or name query fails) counts as outside Files: Refused with OutsideManagedFiles (fail closed)"
  - "Notice texts: Missing 'The file or folder does not exist: <full path>.' (the resolved full path, also for managed targets); NoApplication 'No application is associated with <ext> files.' / 'No application is associated with files without an extension.'; mailto 'No application is set up for mailto addresses.'"
  - "OpenAsync returns Cancelled without a notice when a dialog is already open (defensive; the page command is already off then)"
  - "A local path is normalised with Path.GetFullPath before the checks and the launch (c:/x/a.txt starts C:\\x\\a.txt; a file: URI starts its decoded path)"
  - "The caption underline is set on the inner TextBlock in LinksView (TextDecorations does not inherit); the style carries colour, cursor, padding and the focus ring"
  - "The junction test builds the junction with FSCTL_SET_REPARSE_POINT instead of 'cmd /c mklink /J' (the plan's wording), so no test starts any process"

patterns-established:
  - "Every later open gesture (05-05 Ctrl+Click on embedded links) calls TargetOpener.OpenAsync with the stored text; nothing else launches"

requirements-completed: [ITEM-18, INTEG-01]

coverage:
  - id: D1
    description: "Tracer: a click on a LINK caption runs OpenLinkCommand and hands https://example.com to the (fake) shell; draft, changed mark and page history untouched"
    requirement: "ITEM-18"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageOpenLinkTests.cs#ClickingTheCaption_OpensTheTargetOfItsRow"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageOpenLinkTests.cs#OpeningAWebLink_StartsItsTarget_AndLeavesTheDraftAndHistoryAlone"
        status: pass
    human_judgment: false
  - id: D2
    description: "Refused schemes and paths (javascript:, ms-msdt:, search-ms:, vbscript:, unknown schemes, relative outside Files, device prefixes, empty) launch nothing and show the three-part notice with the classifier reason"
    requirement: "ITEM-18"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetOpenerTests.cs#ARefusedTarget_ShowsTheNoticeWithTheReason_AndLaunchesNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageOpenLinkTests.cs#ARefusedStoredTarget_ShowsTheNotice_AndLaunchesNothing"
        status: pass
    human_judgment: false
  - id: D3
    description: "Association pre-check (D-17): mailto and every file are asked first, http/https and folders are not; no handler or no extension is NoApplication (3a) and nothing is launched"
    requirement: "INTEG-01"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetOpenerTests.cs (AMailAddress_*, AWebAddress_*, AFileWithoutAHandler_*, AFileWithoutAnExtension_*, AnExistingFolder_*)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Local and managed files and folders: exists (2a), full path launched, managed target resolved against the Data Path, junction out of Files refused (3c), launch exceptions are the plain cause (3b)"
    requirement: "ITEM-18"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/TargetOpenerTests.cs (AnExistingLocalFile_*, OtherSpellingsOfALocalPath_*, AMissing*, AManagedTarget*, AManagedTargetThroughAJunctionOutsideFiles_IsRefused, A*LaunchThatThrows_*)"
        status: pass
    human_judgment: false
  - id: D5
    description: "Page command: available with IsReadOnly true, off while a dialog is open, never a history step, never changes the draft; container builds with the new registrations"
    requirement: "ITEM-18"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageOpenLinkTests.cs; tests/Todo2026.Tests/CompositionRootTests.cs#Ready_RegistersOneTargetOpener_OverTheShell"
        status: pass
    human_judgment: false
  - id: D6
    description: "Real launches: a URL in the default browser, a folder in Explorer, a .txt/.pdf in its application; an extension nobody handles (x.zzz9) shows the notice and no 'Open with' window"
    requirement: "INTEG-01"
    verification: []
    human_judgment: true
    rationale: "Tests never launch anything (fakes only); the real shell behaviour is the plan's end-of-phase UAT human-check on the Debug build"
  - id: D7
    description: "Look of the caption as an accent-coloured underlined link button with focus ring"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageOpenLinkTests.cs#ClickingTheCaption_OpensTheTargetOfItsRow; tests/Todo2026.Tests/TabStopTests.cs"
        status: pass
    human_judgment: true
    rationale: "Visual judgement of the link styling is for the end-of-phase UAT"

duration: ~12min
completed: 2026-11-25
---

# Phase 5 Plan 04: Open LINK from the Links list (TargetOpener) Summary

**One click on a LINK caption now opens it through the Windows shell, behind one policy class. The policy runs in this order: classify, resolve and contain, check that the target exists, folder first, final path of a managed target inside Files\ (junctions caught), the AssocQueryString pre-check, then the launch. Every refusal or failure shows the notice "The link could not be opened", the plain cause, "Your data is unchanged.", and nothing is launched.**

## Performance

- **Duration:** about 12 min (first edit 2026-11-25T15:24:17Z, last code commit 15:33Z), plus reading the context
- **Tasks:** 2 of 2 (Task 1 tracer, Task 2 auto), both TDD
- **Files:** 18 (8 created, 10 modified)

## Accomplishments

- `ShellTargetLauncher` is the only place that starts anything: `Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose()`. No application is named anywhere (INTEG-01). A comment explains why the pre-check must come first (research F1: without an association the shell opens "Open with" and still reports success).
- `ShellFileAssociation.HasHandler` calls shlwapi `AssocQueryStringW` with `ASSOCF_NOTRUNCATE | ASSOCF_INIT_IGNOREUNKNOWN` and `ASSOCSTR_EXECUTABLE`, writing into a `char[1024]`. It returns true only for `S_OK` with a non-empty answer. Every other HRESULT and every exception returns false, so the open fails closed (D-17).
- `FinalPath.TryGet` opens the path with `CreateFileW`: access 0, share read/write/delete, `OPEN_EXISTING`, `FILE_FLAG_BACKUP_SEMANTICS`. It then reads `GetFinalPathNameByHandleW` (growing the buffer once if needed) and strips `\\?\` (and turns `\\?\UNC\` back into `\\`).
- `TargetOpener.OpenAsync` works by target kind:
  - **Refused** (classifier): the notice with the classifier's reason, and nothing is queried or launched.
  - **http/https:** launched as stored.
  - **mailto:** the "mailto" association is checked first.
  - **Local or managed paths:** resolved, then checked on a worker: exists (2a); a folder is launched without a query (a folder named `x.exe` too); a managed target's final path must lie inside the final path of `<DataPath>\Files\` (3c); a file needs an associated application for its extension (3a, an extension-less file has none); then the launch, where any exception becomes `StoreFailure.Describe(ex)` (3b).
  - The slot for the 05-16 code prompt is marked between the checks and the association query.
- On the page, `OpenLinkCommand` (CanExecute: no dialog open) passes only the row's Target to the opener. It is available on read-only pages, never adds a history step and never touches the draft.
- In `LinksView` the caption is now a `Style.Button.LinkCaption` button: transparent, `Brush.Accent` text, `Inset.Pill` padding, hand cursor, accent focus ring, muted when disabled. Its AutomationId is `ItemPage.Link.Open`, its accessible name is "Open LINK '<caption>'", its tooltip is the Target, and its CommandParameter is the Target. The underlined inner TextBlock keeps `ItemPage.Link.Caption`. The button is a Tab stop, so Space and Enter open the LINK. A Ctrl+Click on it is still taken by the row as Edit, because the row's preview handler sees the click before the button does.
- `CompositionRoot` registers `ITargetLauncher`, `IFileAssociation` and a `TargetOpener` singleton built with `startup.DataPath` (ready block only), and the ITEM PAGE factory passes the opener to each page.

## Task Commits

1. Task 1 RED: `c6b8414` test(05-04): add failing open-link tracer tests (web address, mailto pre-check, refused schemes, page command)
2. Task 1 GREEN: `46867ea` feat(05-04): one click on a LINK caption opens a web address through the shell; refused targets show the notice
3. Task 2 RED: `876101f` test(05-04): add failing local and managed file/folder open tests (2a, 3a, 3b, 3c junction)
4. Task 2 GREEN: `172dafb` feat(05-04): open local and managed files and folders behind exists, final-path containment and the association pre-check

## Verification

- **Task 1 filter** (TargetOpener, ItemPageOpenLink, ItemPageLinks, CompositionRoot, ItemPageViewModel): 93 passed, 0 failed.
- **Tracer gate:** the run was interactive, in end-of-phase mode, and the verify step was automated only. The verify command was re-run and passed, so the plan went on to Task 2.
- **Extra audits after Task 1:** TabStop, FocusVisual, DesignToken and ItemPageView passed (135 tests together with the Task 1 filter).
- **Task 2 filter** (TargetOpener, ItemPageOpenLink, SafetyScan, ProjectSettings, TabStop, FocusVisual): 56 passed, 0 failed, 0 inconclusive. The junction test really created a junction and ran.
- **`scripts/verify.ps1`:** 1432 passed, 2 ignored (both pre-existing), 0 failed. `VERIFY PASSED`.
- **Acceptance greps:**
  - the four new files exist;
  - `UseShellExecute = true` appears 1 time;
  - `OpenLinkCommand` in LinksView.xaml: 1;
  - `TargetOpener` in CompositionRoot: 2;
  - `GetFinalPathNameByHandleW` in FinalPath.cs: 3;
  - `HasHandler` in TargetOpener.cs: 4;
  - junction mentions in TargetOpenerTests: 8.
  - No `Process.Start` and no application names in `src` outside `TargetLauncher.cs`.

## TDD Gate Compliance

Each task has a `test(05-04)` RED commit followed by a `feat(05-04)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED:** the RED commit carried compile-only skeletons. `TargetOpener.OpenAsync` returned `Cancelled` and did nothing, and the seams, page command and fixture were wired so the tests compiled. 19 target tests failed on their assertions:
  - every web, mailto, refused-scheme and launch-failure row ("expected 19 characters, got 0" for the started target, or the outcome mismatch);
  - the page tests;
  - the Wpf tracer ("one caption button per row").

  The CanExecute tests passed already, because the command glue was in the skeleton.
- **Task 2 RED:** all 14 new rows failed on their outcome or notice assertions against the temporary "not available yet" branch. In the junction rows the assertion "the junction leads to the outside file" passed before the outcome assertion failed, which proves the junction helper works.
- **RED-evidence classifier:** not run. MSTest console output is not a supported format, and adding a JUnit logger would mean a NuGet install, which is excluded. I checked by hand that each target test ran and failed on the planned assertion, as listed above.

## Decisions Made

- See key-decisions above. The two with a security effect are both fail-closed choices:
  - the junction check also covers managed folders;
  - an unreadable final path is treated as outside.
- `NoApplication` for mailto: the spec lists 3a for files only, and research suggested a "3b-style" notice for URLs. I used the outcome `NoApplication` with its own sentence ("No application is set up for mailto addresses."). What the USER sees is the same either way: a notice, and nothing is launched.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Existing tests constructed ItemPageViewModel directly**
- **Found during:** Task 1 RED build.
- **Issue:** `ItemPageLinksTests` has two read-only page constructions that no longer compiled after the new ctor parameter.
- **Fix:** they now pass `fixture.Opener`.
- **Files modified:** tests/Todo2026.Tests/ItemPageLinksTests.cs
- **Commit:** c6b8414

**2. [Rule 1 - Bug] Tests pinned the old caption layout**
- **Found during:** Task 1 GREEN.
- **Issue:**
  - `TheCaptionTooltip_IsTheTargetOfItsRow` looked for the tooltip on the caption TextBlock. The tooltip has moved to the button, as the plan says.
  - `TabCycle_OnAnItemPageWithTwoLinks` expected only the pencils and "Add link" as Tab stops.
- **Fix:**
  - the tooltip test now reads the `ItemPage.Link.Open` button;
  - the Tab-stop expectations include one caption button per row;
  - the focus-visual audit asserts that the caption buttons are among the audited stops.
- **Files modified:** tests/Todo2026.Tests/ItemPageLinksTests.cs, tests/Todo2026.Tests/TabStopTests.cs
- **Commit:** 46867ea

**3. [Rule 3 - Blocking] Analyzer errors in the first build**
- **Found during:** Task 1 RED build (analyzers are errors).
- **Issue and fix:**
  - CA1859 on `OpenLinkAsync`: it is now `async`/`await`.
  - CA1861 on array-literal assertions: they now compare `string.Join("|", ...)`.
- **Commit:** c6b8414

**4. [Rule 2 - Security] Final-path containment for managed folders as well**
- **Found during:** Task 2.
- **Issue:** the plan's wording checks the final path for managed files only.
- **Fix:** an existing managed target that is a folder (for example the junction itself) gets the same check, so a junction cannot open an outside folder. A test row covers it.
- **Files modified:** TargetOpener.cs
- **Commit:** 172dafb

**5. [Project rule] Junction created without a process**
- **Found during:** Task 2.
- **Issue:** the plan says to create the junction with `cmd.exe /c mklink /J`, but the orchestrator's security rule says tests must never launch a real process.
- **Fix:** `Support/Junction.cs` sets the mount-point reparse data with `FSCTL_SET_REPARSE_POINT`. The test is still Inconclusive (with its reason) if the junction cannot be created; it was not Inconclusive in this run.
- **Commit:** 876101f

**6. [Minor] Files touched outside the plan's list**
- **Issue:** a few files outside `files_modified` had to change:
  - `LinkRowViewModel.cs` (the `OpenAutomationName` property);
  - `TabStopTests.cs`, `ItemPageLinksTests.cs`, `CompositionRootTests.cs` (one new test, `Ready_RegistersOneTargetOpener_OverTheShell`);
  - `Support/Junction.cs`.
- **Fix:** all were edited as part of the commits above.

**Total deviations:** 6 (2 blocking, 1 bug, 1 security, 1 project-rule compliance, 1 minor). **Impact:** all are needed for correctness, security or the build. No scope creep: the code-running confirmation is left to 05-16 as planned.

## Issues Encountered

None. No flaky WPF test showed up in the full run.

## Conflicts between normative documents

None new. The known ones are not re-reported: ui-ux-specs 1.11 still has the old link hint (versus D-02), and ui-ux-specs 2.1 shortens step names at 39 characters while the code shortens at 40.

## Decisions needing spec write-back

These are proposals for the USER's confirmation. None has been applied, and `.specs/` is untouched.

1. **`system-use-cases.md` *Open LINK*, alternate flow 3a and Additional Information** (D-17, research F1):
   ```diff
   - * 3a. The Target is a file and no application is associated with its file extension on the operating system: the SYSTEM displays an error notification and aborts the operation.
   + * 3a. The Target is a file, or a mailto address, and no application is associated with its file extension (or with mailto) on the
   +   operating system, or the file has no extension: the SYSTEM displays an error notification and aborts the operation. The SYSTEM
   +   checks the association before launching any file or non-web address; it never relies on the launch to report a missing
   +   application. Folders, http and https addresses are launched without this check.
   ```
   ```diff
   - * A relative Target is resolved against the Data Path and must stay inside its `Files` folder. The Target is checked when it is opened, whatever was stored.
   + * A relative Target is resolved against the Data Path and must stay inside its `Files` folder, also after following junctions and
   +   links on the way (its real location is checked, not only its text). The Target is checked when it is opened, whatever was stored.
   ```
2. **`ui-ux-specs.md` 1.11, failure notices.** Add the example texts for *Open LINK* (Claude's discretion on wording). The title is "The link could not be opened", and the detail is one of:
   - "Only http, https and mailto addresses can be opened."
   - "The path is not a complete file or folder path."
   - "The path points outside the managed files folder."
   - "The link has no target."
   - "The file or folder does not exist: <full path>."
   - "No application is associated with <ext> files."
   - "No application is associated with files without an extension."
   - "No application is set up for mailto addresses."
   - for a launch failure, the system's message.

   Each detail is followed by "Your data is unchanged.".
3. **`ui-ux-specs.md` 2.4 `EditItem.OpenLink`** (D-05), add to the trigger cell or a note: "The caption of a LINK is an accent-coloured, underlined button. It is a Tab stop, Space and Enter open it, and its tooltip shows the target. A Ctrl+Click on the row (the caption included) edits the LINK instead."

## Known Stubs

None. The temporary "Opening files and folders is not available yet" branch of the Task 1 GREEN commit was replaced in Task 2.

## Threat Flags

None beyond the plan's threat model:
- **T-5-11:** refused schemes launch nothing.
- **T-5-12:** final-path containment, tested on a real junction.
- **T-5-13:** fail-closed AssocQueryString pre-check before every file and mailto launch.
- **T-5-15:** checks and launch run on a worker.
- **T-5-SC:** no package was added.

The new P/Invoke surface consists of the shlwapi `AssocQueryStringW` and kernel32 `CreateFileW` / `GetFinalPathNameByHandleW` calls. They are private or internal, limited to System32 by `DefaultDllImportSearchPaths`, and take only paths the classifier has already accepted.

## User Setup Required

None.

## Next Phase Readiness

- Plan 05-16 can insert the "Open this file?" confirmation at the marked slot in `TargetOpener.OpenPathAsync`. That slot runs on the UI thread after the existence and containment checks; return `OpenOutcome.Cancelled` when the USER cancels.
- Plan 05-05 can call `TargetOpener.OpenAsync(hyperlink.NavigateUri.OriginalString)` for Ctrl+Click on embedded links.
- REQUIREMENTS.md was not touched: ITEM-18 and INTEG-01 are also declared by later Phase 5 plans, and the orchestrator owns the tracking files.
## Self-Check: PASSED

- Files: the four `Services/Links` sources, `Support/FakeShell.cs`, `Support/Junction.cs`, `TargetOpenerTests.cs` and `ItemPageOpenLinkTests.cs` exist.
- Commits c6b8414, 46867ea, 876101f, 172dafb are on HEAD (4 commits since plan_head_before a89b01d).
