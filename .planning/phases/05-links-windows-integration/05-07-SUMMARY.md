---
phase: 05-links-windows-integration
plan: 07
subsystem: ui
tags: [wpf, drag-and-drop, ole, dataobject, links, filedrop, url-formats]

requires:
  - phase: 05-links-windows-integration
    provides: "Links control, AddLinkAsync, ShortCaption, CanModifyLinks (05-03 to 05-06); LinkRules.DialogMessage with targetReadOnly (05-02); TargetClassifier (05-01)"
provides:
  - "Todo2026.App.Services.Drops: DropReader.Read/Inspect/VirtualFileNames, DropResult (LocalItem, Url, Rejected), DropRejection, DropCheck"
  - "ItemPageViewModel.CheckDrop and DropAsync (new partial ItemPageViewModel.Drop.cs)"
  - "LinkDialogViewModel.ForDrop and IsTargetReadOnly; read-only Target box in LinkDialogView"
  - "LinksView as the only LINK drop target: IsDropHighlightedProperty, EffectFor, EnterDrag/OverDrag/LeaveDrag/DropData"
  - "USER answer to the D-20 package checkpoint: approved (plan 05-10 runs as written)"
affects: [05-10, 05-13, 05-14, phase-06-ui-07]

actuals:
  tokens: 14400
  tasks: 3
  commits: 4

tech-stack:
  added: []
  patterns:
    - "Drop data is read synchronously inside Drop, before the first await; the OLE data object is never kept"
    - "View drag handlers delegate to public instance/static helpers (EnterDrag, OverDrag, LeaveDrag, DropData, EffectFor) so tests need no DragEventArgs"
    - "Recognisable-but-refused drags get Copy without highlight so Drop fires and the D-09 notice is shown (D-18)"

key-files:
  created:
    - src/Todo2026.App/Services/Drops/DropReader.cs
    - src/Todo2026.App/Services/Drops/DropResult.cs
    - src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs
    - tests/Todo2026.Tests/DropReaderTests.cs
    - tests/Todo2026.Tests/ItemPageDropTests.cs
  modified:
    - src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs
    - src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml
    - src/Todo2026.App/Views/LinksView.xaml
    - src/Todo2026.App/Views/LinksView.xaml.cs
    - tests/Todo2026.Tests/LinkDialogViewModelTests.cs

key-decisions:
  - "A dropped FileDrop path must be fully qualified and classify as a TargetClassifier LocalPath; relative and device paths from a foreign source are refused with the D-09 notice"
  - "Plain text is a URL only if the trimmed text has no whitespace, is an http or https address and has at most 2048 characters"
  - "The x-moz-url title is used even when UniformResourceLocatorW gave the address; otherwise the name of a single .url virtual file"
  - "The system ANSI code page comes from GetACP (kernel32) through CodePagesEncodingProvider, with a Latin-1 fallback; URL format and descriptor streams over 64 KB are refused"
  - "The LinksView root became a Border with a permanently reserved 2 DIP (Border.Focus) border; the highlight only changes its brushes"
  - "DragLeave always clears the highlight; DragEnter checks again (WPF raises the old element's leave and the new element's enter in one pass, so moving between children does not flicker)"
  - "The read-only Target box of the drop dialog stays a Tab stop so the USER can select and copy the path"
  - "D-20 packages: the USER answered approved on 2026-11-26; plan 05-10 proceeds as written"

patterns-established:
  - "DropReader is the single entry for drop classification; plan 05-13 adds the email rule in front of the virtual-file refusal and reuses VirtualFileNames"

requirements-completed: [ITEM-12, INTEG-02]

coverage:
  - id: D1
    description: "One file dropped on the Links control opens the link dialog with a read-only Target (absolute path) and the file name as the Caption; Confirm adds the LINK as \"Add LINK '<caption>'\"; Cancel adds nothing"
    requirement: ITEM-12
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageDropTests.cs#OneFileDropped_OpensTheReadOnlyTargetDialog_AndConfirmAppendsTheLink"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageDropTests.cs#CancellingTheDropDialog_AddsNothing"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/DropReaderTests.cs#OneFile_IsALocalItem_WithTheNormalisedFullPath"
        status: pass
    human_judgment: false
  - id: D2
    description: "Folder, drive root and URL drops (UTF-16, ANSI, x-moz-url title, .url virtual file title, http(s) text) give the right Caption and Target"
    requirement: ITEM-12
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/DropReaderTests.cs (URL, folder, text and descriptor rows)"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageDropTests.cs#AUrlDropped_HasTheTitleOrTheAddressAsTheCaption"
        status: pass
    human_judgment: false
  - id: D3
    description: "Several items, unsupported items and refused schemes are rejected with the D-09 notice; nothing is added"
    requirement: ITEM-12
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/ItemPageDropTests.cs#ASeveralOrUnsupportedDrop_ShowsTheNotice_AndAddsNothing"
        status: pass
    human_judgment: false
  - id: D4
    description: "Drag feedback (D-10, D-18): accent border and pale blue fill only for an acceptable drag, Copy without highlight for a refusable one, None for unknown data"
    requirement: ITEM-12
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageDropTests.cs#TheDropHighlight_FollowsAnAcceptableDrag_Only"
        status: pass
    human_judgment: true
    rationale: "Real cross-process drops from Explorer and a browser, the cursor shape and the look of the highlight need the end-of-phase UAT (human-check of Task 2)"
  - id: D5
    description: "USER confirmation of the e-mail conversion packages (D-11, D-20) recorded; no package installed by this plan"
    verification:
      - kind: other
        ref: "git diff --name-only 646f0f1 HEAD -- Directory.Packages.props src/Todo2026.App/Todo2026.App.csproj (empty)"
        status: pass
    human_judgment: false

plan_head_before: 646f0f12428123d91215de5a54d6684fd3645ef5
plan_head_after: 7456c9a14c5d59473cd88178bc276628d3c9ef32

duration: 10min
completed: 2026-11-26
status: complete
---

# Phase 5 Plan 07: Drag and drop of files, folders and web addresses onto the Links control Summary

**You can now drop one file, folder or web address on the Links control. It becomes a LINK after a dialog with a read-only Target and an editable Caption. The Caption defaults to the file or folder name, or to the page title when the browser supplies one; the app makes no network request. Drags of several items or of unsupported items show the D-09 notice. An acceptable drag shows a reserved accent border and a pale blue fill.**

## Performance

- **Duration:** about 10 min
- **Started:** 2026-11-26T09:47:43Z
- **Completed:** 2026-11-26T09:57:05Z
- **Tasks:** 3 (2 executed with TDD, 1 checkpoint answered before dispatch)
- **Files modified:** 10

## Accomplishments

- `DropReader` reads the standard Windows file drop (`FileDrop`), the browser URL formats (`UniformResourceLocatorW`, `text/x-moz-url`, `UniformResourceLocator` in the system ANSI code page) and single http(s) text.
  - The title comes only from the drag data: the second line of `text/x-moz-url`, else the name of a single `.url` virtual file.
  - It never throws, and it refuses oversized or malformed data.
  - `VirtualFileNames` parses `FileGroupDescriptorW` for plan 05-13.
- `ItemPageViewModel.DropAsync` reads the drop synchronously before its first await. It opens `LinkDialogViewModel.ForDrop`, and Confirm adds the LINK at the end as "Add LINK '<caption>'". Cancel, a page opened for viewing, and a drop while a dialog is open change nothing. A refused drop shows "That item cannot be added as a LINK" / "Drop one file, folder, web address or email at a time. Your data is unchanged."
- `LinksView` is the only LINK drop target, through `AllowDrop` on its root Border.
  - The 2 DIP `Border.Focus` thickness is always reserved. During an acceptable drag it turns `Brush.Accent` and the fill turns `Brush.Pastel.Blue`.
  - A refusable drag gets Copy without highlight, so Drop fires and the notice appears. Unknown data gets None.
- Task 3 (D-20 package checkpoint): the USER had already answered "approved". Nothing was installed.

## Task Commits

1. **Task 1: Tracer, drop one file** - RED `810bd6a` (test), GREEN `9c69aee` (feat)
2. **Task 2: Folders, URLs, titles, rejections, effects and highlight** - RED `5175343` (test), GREEN `7456c9a` (feat)
3. **Task 3: USER confirms the e-mail conversion packages** - no code commit (answer recorded below)

**Plan metadata:** this SUMMARY commit (docs)

## Files Created/Modified

- `src/Todo2026.App/Services/Drops/DropResult.cs`: `DropResult` (LocalItem, Url, Rejected), `DropRejection`, `DropCheck`.
- `src/Todo2026.App/Services/Drops/DropReader.cs`: `Read`, `Inspect`, `VirtualFileNames`; the ANSI code page via `GetACP`.
- `src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs`: `CheckDrop`, `DropAsync`, the D-09 notice, the local Caption rule (a drive root keeps its path).
- `src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs`: `ForDrop`, `IsTargetReadOnly`. `Message` passes the read-only flag to `LinkRules.DialogMessage`.
- `src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml`: `IsReadOnly` binding on `TargetBox`.
- `src/Todo2026.App/Views/LinksView.xaml` / `.xaml.cs`: the drop-target Border with the D-10 style trigger, the drag handlers, `IsDropHighlightedProperty`, `EffectFor`, and the testable `EnterDrag`/`OverDrag`/`LeaveDrag`/`DropData`.
- `tests/Todo2026.Tests/DropReaderTests.cs`, `tests/Todo2026.Tests/ItemPageDropTests.cs`, `tests/Todo2026.Tests/LinkDialogViewModelTests.cs` (new read-only rows).

## Package confirmation (D-20)

- **Question:** the plan's Task 3 checkpoint, put to the USER by the orchestrator on 2026-11-26 before this dispatch. It named:
  - MsgReader 6.2.1 and MimeKitLite 4.18.1 (MIT).
  - The transitive OpenMcdf 3.4.0 (MPL-2.0), UTF.Unknown 2.8.0 (MPL-1.1) and RtfPipe 2.0.7677.4303 (MIT only on GitHub, no licence in the package metadata).
  - It said these three are outside the USER's listed MIT/Apache/BSD examples and would ship unmodified with a THIRD-PARTY-LICENSES file, and it offered the D-20(4) alternative.
- **USER answer:** **"Approved (Recommended)"**, i.e. **approved**, given 2026-11-26 through the orchestrator's question (recorded in STATE.md, commit `646f0f1`). The USER's launch instruction for this run confirms it: "The USER pre-answered 05-07 Task 3 (D-20 package/licence checkpoint) with \"approved\" on 2026-11-26 (recorded in STATE.md); treat that checkpoint as already answered, quote it in 05-07-SUMMARY under \"Package confirmation (D-20)\", and let 05-10 run as written."
- **Consequence:** plan 05-10 proceeds as written. It pins the seven packages, ships THIRD-PARTY-LICENSES, and records the MPL and RtfPipe findings for the architectural-decisions 1.2/1.5 write-back.
- **This plan installed nothing:** `git diff --name-only 646f0f1 HEAD -- Directory.Packages.props src/Todo2026.App/Todo2026.App.csproj` prints nothing.

## Decisions Made

- **Dropped paths must be complete local paths.** A `FileDrop` path must pass `Path.IsPathFullyQualified` and classify as a `TargetClassifier` LocalPath. A foreign drag source could otherwise hand over a relative path (resolved against the working folder) or a device path that the opener would later refuse.
- **Text drops are a single address.** Plain text counts as a URL only when it has no whitespace, is http or https, and is at most 2048 characters. "https://example.com and more" is refused.
- **Title sources.** The `text/x-moz-url` title is used even when `UniformResourceLocatorW` supplied the address (Firefox carries both). Otherwise the title is the name of a single `.url` virtual file, without the extension (Chromium).
- **ANSI decoding.** `UniformResourceLocator` is decoded with `GetACP` and `CodePagesEncodingProvider`, falling back to Latin-1. `Encoding.Default` is not used. Format streams over 64 KB are refused, and a descriptor whose count does not fit its stream gives no names (T-5-21).
- **The drop target is a new root Border.** The root of `LinksView` was a StackPanel, so I wrapped it in a Border. The 2 DIP border is always reserved and transparent, so the Links content sits 2 DIP further in than after 05-06, and the highlight moves nothing. The transparent fill keeps empty space hit-testable for a drop.
- **Clearing the highlight.** DragLeave always clears it and DragEnter checks again; no bounds check is used. A bounds check could leave the highlight stuck after a drag leaves the window, because OLE's DragLeave carries no point.
- **Starting the drop.** `OnDrop` starts `page.DropAsync` fire-and-forget (`_ =`, the MainWindow pattern). Drop then returns at once and the drag source is released while the dialog is open.
- **The read-only Target box stays a Tab stop**, so the USER can select and copy the path.

## Decisions needing spec write-back

These are for the USER's confirmation. `.specs/` is untouched.

1. **system-use-cases *Add LINK to ITEM (Drag and Drop)* 1a/1b (D-18)** (from the plan): "While a recognisable item is dragged over the Links control the copy cursor is shown, with the accent highlight only when the drop would be accepted; an unacceptable drop is refused at the drop with the message, never silently."
2. **Same use case, Additional Information (D-09, D-10, D-18)** (from the plan): "A dropped URL must use the scheme http, https or mailto (entity-model 2.3); the page title is taken only from what the drag source supplies, never fetched." This also resolves the tension between "the SYSTEM does not validate" and the entity-model scheme rule.
3. **ui-ux-specs 1.10, new bullet (D-10)** (from the plan): "Dragging one file, folder, URL or email over the Links control shows a 2 DIP accent border and a pale blue fill; an unacceptable drag shows the copy cursor without highlight."
4. **ui-ux-specs 1.11 Failure notices** (from the plan): the D-09 text "That item cannot be added as a LINK" / "Drop one file, folder, web address or email at a time." / "Your data is unchanged."
5. **New, same use case, Additional Information:** "A dropped file or folder must have a complete local path; plain text is accepted only when the whole text is one http or https address (no spaces, at most 2048 characters). The page title comes from the browser's link data (text/x-moz-url) or, failing that, from the name of the internet-shortcut file the browser offers."
6. **New, ui-ux-specs 1.11 link dialog:** "In the dialog of a drop the Target field is read-only but can still be focused and selected, so the path can be copied; only the Caption is editable and takes the first focus."
7. **New, ui-ux-specs 1.10 or 1.11 (layout note):** "The Links control reserves the 2 DIP highlight border at all times (transparent when not highlighted)."

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 2 - Missing Critical] Validate the dropped FileDrop path**
- **Found during:** Task 2
- **Issue:** The plan used `Path.GetFullPath(entry)` directly. A foreign drag source could hand over a relative path (resolved against the app's working folder) or a `\\?\` device path, which would be stored as a LINK the opener then refuses.
- **Fix:** The path must be fully qualified and classify as `TargetKind.LocalPath`. Otherwise it is `Rejected(Unsupported)` and the D-09 notice is shown.
- **Files modified:** `src/Todo2026.App/Services/Drops/DropReader.cs`
- **Verification:** the drop tests pass. Real Explorer paths are always fully qualified.
- **Committed in:** `7456c9a`

**2. [Rule 3 - Blocking] Wrap the Links control in a root Border**
- **Found during:** Task 1
- **Issue:** The plan said "AllowDrop on the control's root Border", but the root of `LinksView` was a StackPanel.
- **Fix:** Added a named Border `DropTarget` (AutomationId `ItemPage.LinkDropTarget`) around the StackPanel. It carries `AllowDrop`, the drag handlers and (in Task 2) the reserved border style.
- **Files modified:** `src/Todo2026.App/Views/LinksView.xaml`
- **Verification:** `TabStopTests` and the existing Links view tests pass. The Border is not focusable.
- **Committed in:** `9c69aee`, `7456c9a`

---

**Total deviations:** 2 auto-fixed (1 missing critical, 1 blocking)
**Impact on plan:** Both were needed for correctness. No scope creep and no new packages.

## TDD Gate Compliance

Each code task has a `test(05-07)` RED commit followed by a `feat(05-07)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED (`810bd6a`):** compile-only skeletons. `Read` returned Rejected, `Inspect` gave Nothing, `DropAsync` did nothing, `ForDrop` ignored the read-only rule, `EffectFor` returned None and there was no `AllowDrop`. 10 target tests failed on their planned assertions: the LocalItem equality, "The link dialog is not open." (twice), Acceptable, Copy for Acceptable and Rejectable, `AllowDrop`, `IsTargetReadOnly` (twice) and `FocusTargetFirst`.
- **Task 2 RED (`5175343`):** 23 target tests failed on their planned assertions: the Url results, the Rejectable checks, `VirtualFileNames`, the notice count, the URL dialog and the reserved border thickness. Some edge pins already passed on the Task 1 code by design: folder, several paths, drive root, duplicates, open dialog, read-only page, FileDrop priority and the overlong text.
- **GREEN:** `9c69aee` (58/58 in the filter), `7456c9a` (112/112 in the filter including DesignToken, TabStop and ItemPageLinks).
- **RED-evidence classifier:** not run. MSTest console output (Italian locale) is not a supported format, and a JUnit logger would need a NuGet install, which is excluded. I checked by hand that each target test ran and failed on its planned assertion, as listed above (same practice as 05-06).

## Issues Encountered

- The first `scripts/verify.ps1` run had 3 failures in `BacklogFilterViewTests` (focus-dependent, the known flake class in STATE.md; unrelated code). The rerun printed **VERIFY PASSED** (1543 passed, 2 ignored (both pre-existing), 0 failed).

## Verification

- Task 1 filter (`DropReader|ItemPageDrop|LinkDialog|ItemPageLinks`): 58 passed, 0 failed.
- Task 2 filter (`DropReader|ItemPageDrop|LinkDialog|DesignToken|TabStop|ItemPageLinks`): 112 passed, 0 failed.
- `scripts/verify.ps1`: **VERIFY PASSED**.
- Acceptance greps:
  - `IsTargetReadOnly` in LinkDialogViewModel: 3
  - `AllowDrop` in LinksView.xaml: 1 (the only `AllowDrop` in `src/`)
  - `UniformResourceLocatorW` in DropReader: 3
  - `text/x-moz-url` in DropReader: 4
  - the D-09 title in ItemPageViewModel.Drop.cs: 1
  - `IsDropHighlighted` in LinksView.xaml.cs: 7
  - package diff: empty.
- No network code: `DropReader` and `ItemPageViewModel.Drop.cs` contain no `Http`, `WebClient`, `Socket` or URL fetch (prohibition and T-5-20).
- **Human check (end of phase, UAT):**
  - Drag one file and one folder from Explorer, and one link from Edge or Chrome, onto the Links control. Each should show the accent border and pale blue fill, open the dialog with a read-only target, and become a LINK.
  - Drag two files. You should see the Copy cursor without highlight and, on drop, the notice "That item cannot be added as a LINK".

## User Setup Required

None. No external service configuration is required.

## Next Phase Readiness

- Plan 05-10 can install the e-mail packages as written (the USER approved D-20).
- Plan 05-13 adds the email rule in `DropReader.Examine` before the virtual-file refusal. It reuses `VirtualFileNames`, `DropResult` (add an `Email` case) and `LinkDialogViewModel.ForDrop` (read-only target).
- The shared files `LinksView.xaml` and `.xaml.cs` changed structurally: the root is now the `DropTarget` Border. Merge carefully with any parallel edits.

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-26*

## Self-Check: PASSED
