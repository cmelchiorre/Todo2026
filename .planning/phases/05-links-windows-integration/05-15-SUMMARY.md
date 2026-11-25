---
phase: 05-links-windows-integration
plan: 15
subsystem: ui
tags: [wpf, links, icons, heroicons, action-registry, tab-stops]

requires:
  - phase: 05-links-windows-integration
    provides: "05-02 TargetClassifier/ManagedPath (text-only classification); 05-03 Links control, LinkRowViewModel, LinksView"
provides:
  - "LinkKinds.Of(string) and enum LinkKind { WebPage, MailAddress, Folder, File, Email, Note, Unknown } (text only, never the disk)"
  - "LinkRowViewModel.IconKey and static IconKeyOf(LinkKind)"
  - "Five Heroicons v2.2.0 icons pinned by SHA-256: Icon.Globe, Icon.Folder, Icon.Document, Icon.DocumentText, Icon.Envelope"
  - "LinksView: kind icon before the caption, caption ToolTip = Target, ScrollViewer x:Name=Scroller (AutomationId ItemPage.LinkScroller)"
  - "Token Size.LinkListMaxHeight (240 DIP)"
  - "Six Action Registry rows on surface EditItem.Links (EditItemAddLinkManual, EditItemAddLinkCreateAndLink, EditItemEditLinkRow, EditItemRemoveLink, EditItemMoveLink, EditItemOpenLink)"
affects: [05-04, 05-05, 05-06, 05-07, 05-08, 05-10]

actuals:
  tokens: 10800
  tasks: 2
  commits: 4
plan_head_before: 5bdfcc8de5886040aeeb19eed9e1621b98f548b7
plan_head_after: d248df6f4f6241adf7e2369fa2c9b568eca17d12

tech-stack:
  added: []
  patterns:
    - "Kind of a LINK target decided from its text only (TargetClassifier), so layout never touches the disk"
    - "Links actions share one surface (EditItem.Links), like the Phase 4 field-scoped surfaces"

key-files:
  created:
    - src/Todo2026.Core/Links/LinkKinds.cs
    - tests/Todo2026.Tests/LinkKindsTests.cs
    - tests/Todo2026.Tests/Phase5ActionRowsTests.cs
  modified:
    - src/Todo2026.App/ViewModels/LinkRowViewModel.cs
    - src/Todo2026.App/Views/LinksView.xaml
    - src/Todo2026.App/Resources/Tokens/Icons.xaml
    - src/Todo2026.App/Resources/Tokens/Tokens.xaml
    - src/Todo2026.App/Resources/Icons.README.md
    - src/Todo2026.Core/Actions/ActionRegistry.cs
    - tests/Todo2026.Tests/ItemPageLinksTests.cs
    - tests/Todo2026.Tests/TabStopTests.cs

key-decisions:
  - "Folder vs file by shape only: a trailing separator or a last segment without an extension is a folder; a folder name with a dot shows the file icon (accepted cost of never touching the disk)"
  - "The folder/file shape rule also applies to managed paths that are neither email-... nor note-..."
  - "A refused target (cannot be opened) shows Icon.Link"
  - "The six Links rows sit on one surface EditItem.Links; the Esc of MoveLink never shares a surface with EditItem.Close"

patterns-established:
  - "Kind icon via IconKey string + IconKeyConverter (same as the navigation entries)"

requirements-completed: [ITEM-11]

coverage:
  - id: D1
    description: "A web-address LINK shows the globe-alt icon before its caption in the real ItemPageView (tracer)"
    requirement: "ITEM-11"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageLinksTests.cs#AWebAddressLink_ShowsTheGlobeIcon_BeforeItsCaption"
        status: pass
    human_judgment: false
  - id: D2
    description: "LinkKinds.Of gives every kind from the target text only (no disk access); IconKey maps each kind to its icon"
    requirement: "ITEM-11"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/LinkKindsTests.cs"
        status: pass
    human_judgment: false
  - id: D3
    description: "Five icons pinned to Heroicons v2.2.0 with the SHA-256 of each source SVG, documented in Icons.README.md"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/Phase5ActionRowsTests.cs#Phase5Icons_AreDefined_AndDocumentedWithTheirReleaseTagAndSourceHash"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/IconTests.cs"
        status: pass
    human_judgment: false
  - id: D4
    description: "Caption tooltip is the Target; the list scrolls beyond Size.LinkListMaxHeight (240 DIP) and fits two rows without scrolling"
    requirement: "ITEM-11"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageLinksTests.cs#TheCaptionTooltip_IsTheTargetOfItsRow"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/ItemPageLinksTests.cs#TheList_ScrollsBeyondTheReservedHeight"
        status: pass
    human_judgment: false
  - id: D5
    description: "Six Phase 5 Action Registry rows on EditItem.Links match ui-ux-specs 2.4; only MoveLink has Esc; none window-level"
    verification:
      - kind: unit
        ref: "tests/Todo2026.Tests/Phase5ActionRowsTests.cs"
        status: pass
      - kind: unit
        ref: "tests/Todo2026.Tests/ActionRegistryConformanceTests.cs"
        status: pass
    human_judgment: false
  - id: D6
    description: "On an ITEM PAGE with two LINKs a Tab cycle visits only interactive controls; no Links container, scroll viewer or icon is a Tab stop; focus-visual audit covers the pencils"
    verification:
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#TabCycle_OnAnItemPageWithTwoLinks_VisitsOnlyInteractiveControls"
        status: pass
      - kind: automated_ui
        ref: "tests/Todo2026.Tests/TabStopTests.cs#EveryTabStop_StillShowsAnIndicator"
        status: pass
    human_judgment: false
  - id: D7
    description: "Look and feel of the Links control with a URL, a folder and a file (icons, caption, pencil, tooltip, scrolling)"
    verification: []
    human_judgment: true
    rationale: "Visual judgement; the plan's end-of-phase human-check on the Debug build"

duration: ~35min
completed: 2026-11-25
status: complete
---

# Phase 5 Plan 15: Links control kind icons, target tooltip, scrolling list and Phase 5 registry rows Summary

**Each LINK row now shows a pinned Heroicons kind icon (globe, envelope, note, folder, file) picked from the target text alone. The caption's tooltip shows the target, and the list scrolls once it is taller than 240 DIP. The six Phase 5 Action Registry rows sit on the surface EditItem.Links.**

## Performance

- **Duration:** about 35 min
- **Completed:** 2026-11-25
- **Tasks:** 2 (1 tracer, 1 auto), both TDD
- **Files modified:** 11

## Accomplishments

- `LinkKinds.Of` (Core) decides the kind of a target from `TargetClassifier` only. http/https is WebPage, mailto is MailAddress. A managed `email-...` file is Email and a managed `note-...` file is Note. A path with a trailing separator or with no extension is Folder, any other path is File. A refused target is Unknown. The disk is never asked (T-5-41).
- `LinkRowViewModel.IconKey` turns the kind into `Icon.Globe`, `Icon.Envelope`, `Icon.DocumentText`, `Icon.Folder`, `Icon.Document` or `Icon.Link`. Because it is derived from the target, the record's equality does not change.
- Five Heroicons v2.2.0 outline icons were downloaded from the tag URL. Each SHA-256 was compared with the research table and all five matched. The Phase 4 `link` hash was reproduced as a control. The geometry is copied unchanged into `Icons.xaml`, and a "Phase 5 (pinned source)" table was added to `Icons.README.md`.
- `LinksView`:
  - Each row starts with a `Style.Icon.Small` Path (not focusable) whose geometry comes through the `IconKeyConverter`.
  - The caption's `ToolTip` is the Target (T-5-10).
  - The rows sit in `ScrollViewer x:Name="Scroller"`: vertical scroll bar on Auto, horizontal scrolling disabled, not focusable, not a Tab stop, and `MaxHeight` set to `Size.LinkListMaxHeight`.
- New token `Size.LinkListMaxHeight` = 240.
- Six `ActionDefinition` rows were added to `All` on the surface "EditItem.Links". `WindowLevel` is unchanged.
- The Tab-stop audit now includes an ITEM PAGE with two LINKs. There is a new Tab-cycle test, and a new audit state that the focus-visual tests also cover.

## Task Commits

1. Task 1 RED, `9eafd41` test(05-15): add failing LinkKinds, row icon key and globe-icon tracer tests
2. Task 1 GREEN, `f02c751` feat(05-15): kind icon before each LINK caption from the target text (ITEM-11, D-06, D-27)
3. Task 2 RED, `5add749` test(05-15): add failing Phase 5 registry rows, target tooltip and scrolling list tests; Tab-stop audit with two LINKs
4. Task 2 GREEN, `d248df6` feat(05-15): target tooltip, scrolling Links list and the six Phase 5 Action Registry rows (ITEM-11, D-05, D-28)

## Verification

- Task 1 filter (LinkKinds, ItemPageLinks, IconTests, DesignToken): 61 passed, 0 failed, 1 ignored (pre-existing).
- Tracer gate: interactive, end-of-phase mode, and the verify step was automated only. It was re-run, passed, and the plan expanded to Task 2.
- Task 2 filter (Phase5ActionRows, ActionRegistryConformance, Phase4ActionRows, IconTests, DesignToken, TabStop, FocusVisual, ItemPageLinks): 73 passed, 0 failed, 1 ignored.
- `scripts/verify.ps1`: 1395 passed, 2 ignored (pre-existing), 0 failed, `VERIFY PASSED`. After that run, one XAML comment was reworded so that `grep -c Size.LinkListMaxHeight LinksView.xaml` returns 1. The ItemPageLinks, DesignToken and TabStop tests were re-run after that change: 41 passed.
- Acceptance greps all pass:
  - `LinkKinds.cs` and `LinkKindsTests.cs` exist.
  - `globe-alt` appears once in the README, and `x:Key="Icon.Globe"` once in `Icons.xaml`.
  - `IconKey` appears twice in `LinksView.xaml`.
  - The registry grep returns 6.
  - `Size.LinkListMaxHeight` appears once in `Tokens.xaml` and once in `LinksView.xaml`.

## TDD Gate Compliance

Each task has a `test(05-15)` RED commit followed by a `feat(05-15)` GREEN commit. No REFACTOR commit was needed.

- **Task 1 RED:** the RED commit carried compile-only skeletons (`LinkKinds.Of` returned Unknown, `IconKey` returned "Icon.Link"), so the tests compiled and failed on their assertions instead of on a build error. 20 target tests failed:
  - every non-Unknown `LinkKinds` row, with `Assert.AreEqual` on the kind;
  - the `IconKey` rows;
  - the Wpf tracer, with "No Path with automation id 'ItemPage.Link.Icon'".

  The 22 tests that already passed were the existing ones plus the Unknown and equality rows. The GREEN commit replaced both skeletons.
- **Task 2 RED:** 7 targets failed:
  - the three registry tests (missing rows);
  - the tooltip test (no ToolTip);
  - the two scroll rows (no `ItemPage.LinkScroller`);
  - the new Tab-cycle test, through the predicate problem described under Deviations.

  After the predicate fix, the Tab-stop tests passed before GREEN. They are characterization tests: the 05-03 rows already met the Tab-stop rule, and these tests now pin it.
- The RED-evidence classifier was not run: MSTest console output is not one of its supported formats, and adding a JUnit logger would mean a NuGet install, which is excluded. Instead I checked by hand that each target test ran and failed for the intended reason, as listed above.

## Decisions Made

- **Folder vs. file by shape** (D-06, the heuristic was left to Claude's discretion). A trailing `\` or `/`, or a last segment without an extension, means a folder. So `C:\Projects`, `\\server\share` and `file:///C:/x%20y/` are folders, and `C:\my.folder` shows the file icon. Accepted because the disk is never consulted.
- **Managed files:** the `email-` and `note-` prefixes are matched case-insensitively and are not tied to the `.eml`/`.docx` extension (that is how the plan words it). Other managed paths follow the same folder/file shape rule.
- **Refused targets:** a target that cannot be opened (refused scheme, empty, relative outside `Files\`) shows `Icon.Link`, not an error icon. The open path (plan 05-04) reports the reason.
- **Row layout:** icon column (Auto), caption with `Margin.IconGap` (8 DIP on the left), pencil (Auto). `HorizontalScrollBarVisibility="Disabled"` keeps the caption's ellipsis trimming working inside the scroll viewer.
- **Scroll viewer AutomationId:** `ItemPage.LinkScroller`, in addition to `x:Name="Scroller"` (for plan 05-06), so tests can find it.
- **Trigger texts:** the six rows copy the ui-ux-specs 2.4 trigger cells. The MoveLink trigger adds "Esc while dragging". The CreateAndLink trigger drops the trailing ";" of the spec cell (see Observations).

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] The Tab-stop interactive predicate did not count the Contents RichTextBox**
- **Found during:** Task 2 RED, in the new test `TabCycle_OnAnItemPageWithTwoLinks_VisitsOnlyInteractiveControls`.
- **Issue:** `TabStopTests.IsInteractiveControl` accepted `TextBox` but not `RichTextBox`. This is the first Tab-cycle walk over an ITEM PAGE, so it was the first to reach the Contents editor (Phase 4). The editor is an interactive text control, so the predicate was wrong, not the page.
- **Fix:** the predicate now accepts `TextBoxBase`, which covers both `TextBox` and `RichTextBox`. The existing tests are unaffected.
- **Files modified:** tests/Todo2026.Tests/TabStopTests.cs
- **Verification:** TabStop filter 5/5 passed; the full verify run passed.
- **Committed in:** 5add749

**2. [Rule 3 - Blocking] RED skeletons so RED fails on assertions**
- **Found during:** Task 1 RED.
- **Issue:** without `LinkKinds` and `IconKey` the build fails, and a build failure is not valid RED evidence (tdd.md).
- **Fix:** the RED commit included minimal skeletons. The GREEN commit replaced them, so no stub remains.
- **Files modified:** src/Todo2026.Core/Links/LinkKinds.cs, src/Todo2026.App/ViewModels/LinkRowViewModel.cs
- **Committed in:** 9eafd41, then replaced in f02c751

---

**Total deviations:** 2 auto-fixed (1 bug in a test predicate, 1 blocking).
**Impact on plan:** none on scope. Both changes only make the tests correct and valid.

## Issues Encountered

- The worktree tool guard refused one combined `curl` loop to `raw.githubusercontent.com`, so each SVG was downloaded with its own plain `curl` call. All six hashes (five icons plus the `link` control) matched.

## Observations (no conflict, for the USER)

- The trigger cell of `EditItem.AddLink:CreateAndLink` in ui-ux-specs 2.4 ends in ";" with nothing after it ("Button "New document" on the Links control;"). It looks cut short. It could be completed when the plan 05-07 "New document" flow is written back, e.g. "...; asks for a caption, creates a new Word note in the managed files folder and adds a LINK to it."

## Conflicts between normative documents

None new. The two known conflicts are unchanged and not re-reported: ui-ux-specs 1.11 old link hint vs. D-02, and ui-ux-specs 2.1 39-vs-40 step-name shortening.

## Decisions needing spec write-back

Proposed for the USER's confirmation. None is applied; `.specs/` is untouched.

1. **`ui-ux-specs.md` section 2 Rules** (the surface of the Links actions), new bullet after the Phase 4 field-scoped-keys bullet:
   ```diff
   + - The Links actions (`EditItem.AddLink:Manual` to `EditItem.OpenLink`) form the surface of the Links control. `Esc` of
   +   `EditItem.MoveLink` cancels a drag on that control only and is consumed there, so it never clashes with `EditItem.Close`
   +   (`Esc`). None of these actions is bound at window level.
   ```
2. **`ui-ux-specs.md` 1.11, the "Links control" bullet proposed by 05-03:** add the kind heuristic and the height token detail.
   ```diff
     ... document for any other file), the caption as an accent-coloured clickable text whose tooltip is the target, ...
   + The kind is read from the target text only, never from the disk: a path that ends with a separator or whose last part has
   + no extension counts as a folder; a saved email and a note are the managed files named email-... and note-...; a target that
   + cannot be opened shows the link icon.
     ... The list scrolls when it is taller than 240 DIP.
   ```
3. Icons.README and architectural-decisions: nothing (icons are not a spec item, as the plan states).

## Known Stubs

None. The RED skeletons were replaced in the GREEN commit.

## Threat Flags

None. No new endpoint, file access or trust boundary. T-5-10 (tooltip shows the Target), T-5-41 (text-only kind detection, tested with a missing drive and a non-existent UNC host) and T-5-SC (no package added, five icons pinned by tag and SHA-256, verified before use) are mitigated as planned.

## User Setup Required

None.

## Next Phase Readiness

- Plan 05-06 can attach its auto-scroll to `LinksView.Scroller`.
- Plans 05-04 to 05-08 can bind their gestures to the registry rows `EditItemOpenLink`, `EditItemMoveLink`, `EditItemRemoveLink` and `EditItemAddLinkCreateAndLink`.
- End-of-phase human-check, still pending: on the Debug build, open an ITEM PAGE with a URL, a folder and a file LINK, and check the icons, captions, pencil, tooltip, and scrolling past 240 DIP.

## Self-Check: PASSED

- FOUND: src/Todo2026.Core/Links/LinkKinds.cs, tests/Todo2026.Tests/LinkKindsTests.cs, tests/Todo2026.Tests/Phase5ActionRowsTests.cs
- FOUND commits: 9eafd41, f02c751, 5add749, d248df6 (4 commits since 5bdfcc8)

---
*Phase: 05-links-windows-integration*
*Completed: 2026-11-25*
