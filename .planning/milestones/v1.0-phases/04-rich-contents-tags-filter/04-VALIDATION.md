---
phase: "4"
slug: "rich-contents-tags-filter"
# status lifecycle: draft (seeded by plan-phase) -> validated (set by validate-phase §6)
# audit-milestone §5.5 distinguishes NOT-VALIDATED (draft) from PARTIAL (validated + nyquist_compliant: false) (#2117)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-11-18"
---

# Phase 4 - Validation Strategy

> Per-phase validation contract for feedback sampling during execution. Seeded from the "Validation Architecture" section of `04-RESEARCH.md` and reconciled with the test classes the fourteen plans actually create (plan revision 1); `validate-phase` audits it after execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | MSTest 4.5.2 on `net10.0-windows`; categories `Unit` (no WPF) and `Wpf` (through `WpfTestHost.Run`, single STA dispatcher); store tests on a real LiteDB through `BacklogFixture` |
| **Config file** | `tests/Todo2026.Tests/Todo2026.Tests.csproj`, `MSTestSettings.cs` |
| **Quick run command** | `TEST(<classes>)` below, with the classes of the touched area |
| **Full suite command** | `VERIFY` below (build with warnings as errors, then every test; baseline 653 passed, 2 skipped) |
| **UI smoke** | `SMOKE(<build>, <scenario>)` below; real keyboard and mouse in a %TEMP% sandbox; the authoritative `All` run is the USER's (plan 04-11 Task 3) |
| **Estimated runtime** | quick 10-30 s, full about 60 s, one smoke scenario 1-3 min, smoke `All` about 8 min |

Command shorthand used in the map (every command runs from the repo root in Git Bash):

- `TEST(A, B, ...)` = `export PATH="/c/Program Files/dotnet:$PATH" && dotnet test tests/Todo2026.Tests/Todo2026.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName~A|FullyQualifiedName~B|..."` (exactly the class list of the task's `<automated>` element, in the same order)
- `VERIFY` = `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` (expects `VERIFY PASSED`)
- `PUBLISH` = `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/publish.ps1` (expects `PUBLISH PASSED`)
- `SMOKE(debug, S)` = `export PATH="/c/Program Files/dotnet:$PATH" && dotnet build Todo2026.slnx -c Debug --nologo && powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/smoke-phase1.ps1 -ExeDir src/Todo2026.App/bin/Debug/net10.0-windows -Scenario S` (expects `PASS S`)
- `SMOKE(publish, All)` = `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/smoke-phase1.ps1 -ExeDir artifacts/publish/win-x64 -Scenario All` (expects `SMOKE PASSED`)

---

## Sampling Rate

- **After every task commit:** the task's `TEST(...)` command (its `<automated>` element).
- **After every plan wave:** `VERIFY`. Every plan's last task already ends with `VERIFY`, except the smoke plans 04-10 and 04-11, whose last tasks end with `SMOKE(publish, All)`.
- **Before `/gsd-verify-work`:** `VERIFY` green, `PUBLISH` green, the USER-run `SMOKE(publish, All)` with the four new scenarios `SettingsTags`, `Filter`, `Tags`, `Contents`.
- **Max feedback latency:** 60 seconds for every `TEST`/`VERIFY` task. The smoke tasks (04-10, 04-11) take minutes by nature; they are phase-gate tasks, run alone in their waves (8 and 9), as in Phase 3 (03-09). Known risk: desktop-dependent WPF tests flake on an in-use desktop (STATE.md); re-run a failing one once alone before treating it as a regression.

---

## Per-Task Verification Map

Wave order. `File exists`: "exists" = the class is in the repository at HEAD; "new (RED)" = the task creates the class itself, tests first, before the implementation (`tdd="true"` or tracer), so no separate Wave 0 plan is needed; "after 04-NN" = created by an earlier plan.

| Task ID | Plan | Wave | Requirement | Threat Ref | Secure Behavior | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|------------|-----------------|-----------|-------------------|-------------|--------|
| 04-01-01 | 01 | 1 | ITEM-06, STORE-04 | T-4-01, T-4-02 | Load runs the whitelist before every XamlReader.Parse; XamlWriter output stored | Wpf + store | `TEST(ItemPageContentsTests, ItemDraftTests, ItemEditServiceTests, DesignTokenTests)` | ItemPageContentsTests new (RED); others exist | pending |
| 04-01-02 | 01 | 1 | ITEM-06 | T-4-05 | serialization on demand (dirty flag + 300 ms debounce) | Wpf + VM | `TEST(ItemPageContentsTests, ItemPageHistoryTests, ItemPageCloseTests, ItemPageViewTests)`; `VERIFY` | exists after 04-01-01 | pending |
| 04-02-01 | 02 | 1 | BKLG-11, INTEG-04 | T-4-06, T-4-07 | regex match timeout; bounded edit distance | Unit + store | `TEST(BacklogFilterTests)` | new (RED) | pending |
| 04-02-02 | 02 | 1 | BKLG-11, INTEG-04 | T-4-06 | `#` grammar falls back to free text on timeout | Unit | `TEST(FuzzyScorerTests, FilterQueryTests, BacklogFilterTests)` | FuzzyScorerTests, FilterQueryTests new (RED) | pending |
| 04-02-03 | 02 | 1 | BKLG-12 | - | N/A | Unit | `TEST(TagSuggestionsTests, FilterQueryTests)`; `VERIFY` | TagSuggestionsTests new (RED) | pending |
| 04-03-01 | 03 | 1 | SETT-05 | T-4-08, T-4-11 | name and color rules in Core before any write; UndoRemoves metadata | Unit + store | `TEST(TagServiceTests, TagRulesTests, CompositionRootTests, BacklogServiceTests, ArchitectureTests, TransactionTests)` | TagServiceTests, TagRulesTests new (RED); others exist | pending |
| 04-03-02 | 03 | 1 | SETT-06 | T-4-09, T-4-10 | one transaction; RequireMatch preconditions | store | `TEST(TagServiceTests)` | exists after 04-03-01 | pending |
| 04-03-03 | 03 | 1 | SETT-07 | T-4-09, T-4-10, T-4-11 | collision on Undo rolls back and keeps the history | store | `TEST(TagServiceTests, ArchitectureTests)`; `VERIFY` | exists | pending |
| 04-04-01 | 04 | 1 | UI-05 | T-4-12 | malformed stored color renders neutral, never throws | Unit + Wpf | `TEST(TagContrastTests, TagBadgeRenderingTests, DesignTokenTests)` | TagContrastTests, TagBadgeRenderingTests new (RED) | pending |
| 04-04-02 | 04 | 1 | UI-05, ITEM-03 | - | N/A | Unit | `TEST(TagColorsTests, TagContrastTests)` | TagColorsTests new (RED) | pending |
| 04-04-03 | 04 | 1 | prerequisite of SETT-05, BKLG-11, ITEM-03, ITEM-06 (rows, icons) | T-4-13, T-4-SC | rows on their own surfaces; icons from a pinned tag with SHA-256 | Unit | `TEST(Phase4ActionRowsTests, ActionRegistryConformanceTests, ActionKeyBindingsTests, IconTests)`; `VERIFY` | Phase4ActionRowsTests new (RED); others exist | pending |
| 04-05-01 | 05 | 2 | SETT-01, UI-05 | - | N/A | VM + Wpf | `TEST(SettingsTagListTests, DashboardViewModelTests, CompositionRootTests, TabStopTests, DesignTokenTests)` | SettingsTagListTests new (RED); others exist | pending |
| 04-05-02 | 05 | 2 | SETT-05, SETT-06 | T-4-14, T-4-16 | service called only after the dialog completed; Core re-validates | Unit + VM + Wpf | `TEST(TagEditorDialogViewModelTests, SettingsTagListTests, SettingsTagViewTests, DashboardViewModelTests, DialogOverlayTests, DesignTokenTests)` | TagEditorDialogViewModelTests, SettingsTagViewTests new (RED) | pending |
| 04-05-03 | 05 | 2 | SETT-07, SETT-05, SETT-06 | T-4-14 | explicit confirmation before deleting a carried TAG | VM + Wpf | `TEST(SettingsTagListTests, SettingsTagViewTests, SessionHistoryCommandsTests, UndoRedoFlowTests)`; `VERIFY` | exists | pending |
| 04-12-01 | 12 | 2 | STORE-04, ITEM-06 | T-4-04, T-4-30 | hostile stored XAML never instantiated; raw string kept until edited | Wpf + store | `TEST(ItemPageContentsTests, ItemEditServiceTests)` | exists after 04-01 | pending |
| 04-12-02 | 12 | 2 | STORE-04, ITEM-06 | T-4-01, T-4-29, T-4-30 | reject corpus; DTD prohibited; malformed gives "" | Unit + Wpf | `TEST(ContentsXamlTests, ContentsCodecTests, ItemDraftTests, ItemPageContentsTests)` | ContentsXamlTests, ContentsCodecTests, Support/ContentsCorpus new (RED) | pending |
| 04-12-03 | 12 | 2 | ITEM-06 | T-4-03 | paste and drop keep text only; no clipboard in tests | Wpf | `TEST(ContentsPasteTests, ItemPageContentsTests, ContentsCodecTests, ArchitectureTests)`; `VERIFY` | ContentsPasteTests new (RED) | pending |
| 04-06-01 | 06 | 3 | BKLG-11, BKLG-14, STORE-04 | T-4-17, T-4-19 | filter reads Contents only through ToPlainText; nothing persisted | VM + Wpf | `TEST(BacklogFilterViewModelTests, BacklogFilterViewTests, BacklogPageViewModelTests, BacklogPageViewTests)` | BacklogFilterViewModelTests, BacklogFilterViewTests new (RED) | pending |
| 04-06-02 | 06 | 3 | BKLG-11, BKLG-13, UI-05 | T-4-18 | ordering never written while filtered | VM + Wpf | `TEST(BacklogFilterViewModelTests, BacklogFilterViewTests, BacklogCardViewModelTests, BacklogCardViewTests, CardReorderControllerTests, DesignTokenTests)`; `VERIFY` | exists | pending |
| 04-08-01 | 08 | 3 | ITEM-06 | T-4-22 | link targets stored verbatim, never opened | Wpf + store | `TEST(ContentsLinkTests, ItemPageContentsTests, ContentsCodecTests, DialogOverlayTests)` | ContentsLinkTests new (RED) | pending |
| 04-08-02 | 08 | 3 | ITEM-06 | T-4-22 | caption and target mandatory; target a path or URL | Unit + Wpf | `TEST(LinkDialogViewModelTests, ContentsLinkTests)` | LinkDialogViewModelTests new (RED) | pending |
| 04-08-03 | 08 | 3 | ITEM-06 | T-4-23 | formatting passes the whitelist after Save and reopen | Unit + Wpf + store | `TEST(ContentsToolbarTests, ContentsLinkTests, ItemPageContentsTests, DesignTokenTests, TabStopTests, FocusVisualTests)`; `VERIFY` | ContentsToolbarTests new (RED) | pending |
| 04-14-01 | 14 | 4 | BKLG-12 | T-4-32, T-4-33 | completion never filters or writes | Unit + Wpf | `TEST(TagSuggestionsViewModelTests, BacklogFilterViewTests, BacklogFilterViewModelTests)` | TagSuggestionsViewModelTests new (RED); others after 04-06 | pending |
| 04-14-02 | 14 | 4 | BKLG-13, BKLG-15 | T-4-32 | N/A | VM + Wpf | `TEST(TagSuggestionsViewModelTests, BacklogFilterViewModelTests, BacklogFilterViewTests, UndoRedoFlowTests, TabStopTests)`; `VERIFY` | exists | pending |
| 04-07-01 | 07 | 5 | ITEM-03, UI-05 | T-4-20, T-4-21 | TagRules before implicit creation; failed creation leaves the draft | VM + Wpf + store | `TEST(ItemPageTagBarTests, ItemDraftTests, ItemPageViewModelTests, ItemPageViewTests, CompositionRootTests, ArchitectureTests)` | ItemPageTagBarTests new (RED); others exist | pending |
| 04-07-02 | 07 | 5 | ITEM-03 | T-4-20 | invalid names never added | VM + Wpf | `TEST(ItemPageTagBarTests, ItemPageTagBarViewTests, ItemPageHistoryTests, ItemPageFlowTests, KeyboardFlowTests, ItemPageContentsTests, ContentsLinkTests)`; `VERIFY` | ItemPageTagBarViewTests new (RED) | pending |
| 04-13-01 | 13 | 6 | ITEM-04 | - | N/A | VM + Wpf | `TEST(ItemPageTagBarTests, ItemPageTagBarViewTests, ItemPageHistoryTests, TabStopTests)` | exists after 04-07 | pending |
| 04-13-02 | 13 | 6 | ITEM-03, ITEM-04 | T-4-31 | Save rejects duplicate or invalid TAGs before any write | Unit + store | `TEST(TagListTests, TagServiceTests, ItemEditServiceTests, ItemPageTagBarTests, ItemPageCloseTests)`; `VERIFY` | TagListTests new (RED); others exist | pending |
| 04-09-01 | 09 | 7 | ITEM-05 | T-4-24 | a drag changes only the draft | Unit + Wpf | `TEST(TagSlotTests, TagReorderControllerTests, ItemPageTagBarTests, CardReorderControllerTests)` | TagSlotTests, TagReorderControllerTests new (RED) | pending |
| 04-09-02 | 09 | 7 | ITEM-05 | T-4-24 | every exit of a drag ends with no change and no leftover feedback | Wpf | `TEST(TagReorderControllerTests, ItemPageTagBarViewTests, ItemPageFlowTests)` | exists after 04-09-01 | pending |
| 04-09-03 | 09 | 7 | ITEM-23 | - | N/A | Wpf | `TEST(ItemPageFocusTests, ItemPageViewTests, KeyboardFlowTests, ItemPageTagBarViewTests, ContentsLinkTests)`; `VERIFY` | ItemPageFocusTests new (RED) | pending |
| 04-10-01 | 10 | 8 | SETT-01, SETT-05, SETT-06, SETT-07, UI-05 | T-4-25, T-4-26 | input only to the app window; sandboxed settings and data | smoke (real input) | `SMOKE(debug, SettingsTags)` | script exists; scenario new | pending |
| 04-10-02 | 10 | 8 | BKLG-11, BKLG-12, BKLG-13, BKLG-14, BKLG-15 | T-4-25, T-4-26 | same | smoke (real input) | `SMOKE(debug, Filter)`; `PUBLISH`; `SMOKE(publish, All)` | script exists; scenario new | pending |
| 04-11-01 | 11 | 9 | ITEM-03, ITEM-04, ITEM-05, ITEM-23 | T-4-27, T-4-28 | same | smoke (real input) | `SMOKE(debug, Tags)` | script exists; scenario new | pending |
| 04-11-02 | 11 | 9 | ITEM-06, ITEM-23, STORE-04 | T-4-27, T-4-28 | same; `.specs/` untouched | smoke (real input) | `SMOKE(debug, Contents)`; `PUBLISH`; `SMOKE(publish, All)` | script exists; scenario new | pending |
| 04-11-03 | 11 | 9 | all phase requirements | T-4-27 | the USER runs the input-injecting smoke on an idle desktop | manual (checkpoint:human-action) | USER runs `VERIFY`, `PUBLISH`, `SMOKE(publish, All)` | n/a | pending |

*Status: pending · green · red · flaky*

Sampling continuity: every implementation task of every wave has an automated command (the only task without one is the blocking USER checkpoint 04-11-03), so no window of three consecutive tasks lacks automated verification.

---

## Requirement -> Test Map (reconciled with the plans)

The research map named two classes that no plan creates; both are corrected here, so every class below is created or extended by the plan and task named.

| Req ID | Behavior | Test classes (plan / task) |
|--------|----------|----------------------------|
| ITEM-03 | `#name` + terminator or suggestion adds; unknown name creates the TAG with an unused color; duplicates ignored; Save refuses duplicates | `ItemPageTagBarTests` (04-07 T1-T2, 04-13 T2), `ItemPageTagBarViewTests` (04-07 T2), `TagColorsTests` (04-04 T2), `TagServiceTests` EnsureForItem (04-13 T2), `ItemEditServiceTests` (04-13 T2), smoke `Tags` (04-11 T1) |
| ITEM-04 | "x" removes from the draft only; set unchanged; no confirmation; undoable | `ItemPageTagBarTests` (04-13 T1-T2), `TagListTests` (04-13 T2), smoke `Tags` |
| ITEM-05 | slot maths; drop at the same position = no step; Esc / outside / dialog / Undo abort | `TagSlotTests`, `TagReorderControllerTests` (04-09 T1-T2), smoke `Tags` |
| ITEM-06 | B/I/U, colors, background, links survive Save and a store reopen; empty -> ""; whitelist rejects hostile XAML; paste is text only | **Correction:** the research's `ContentsPersistenceTests` is not created. Persistence after Save and a store reopen is proven by `ItemPageContentsTests` (bold, 04-01 T1), `ContentsLinkTests` (links, 04-08 T1) and `ContentsToolbarTests` (italic, underline, colors, 04-08 T3), each reopening the store from its folder; round trip and rejection by `ContentsCodecTests` and `ContentsXamlTests` (04-12 T2); paste by `ContentsPasteTests` (04-12 T3); smoke `Contents` (04-11 T2) across a restart |
| ITEM-23 | Up/Down map; first/last visual line; caret to start on keyboard entry; Ctrl+T inside Contents | `ItemPageFocusTests` (04-09 T3), smoke `Tags`, `Contents` |
| SETT-01 | alphabetical badges, empty state, section hidden when the store is unavailable | **Correction:** the research's `SettingsPageViewModelTests` is not created. The plans use `SettingsTagListTests` (view-model cases plus one Wpf case, 04-05 T1) and `SettingsTagViewTests` (04-05 T2); smoke `SettingsTags` (04-10 T1) |
| SETT-05 | create; no spaces; case-insensitive unique; existing name recolors; undo/redo with confirmation | `TagServiceTests`, `TagRulesTests` (04-03 T1), `TagEditorDialogViewModelTests`, `SettingsTagListTests`, `SettingsTagViewTests` (04-05 T2-T3), smoke `SettingsTags` |
| SETT-06 | rename updates OPEN/SCHEDULED only, same position in Tags, LastModifiedDate and ordering unchanged; collision and no-change disabled | `TagServiceTests` (04-03 T2), `TagEditorDialogViewModelTests` (04-05 T2), smoke `SettingsTags` |
| SETT-07 | confirm only when carried; archived untouched; Undo restores positions; collision fails gracefully | `TagServiceTests` (04-03 T3), `SettingsTagListTests`, `SettingsTagViewTests` (04-05 T3), smoke `SettingsTags` |
| BKLG-11 | typo, partial, word order; Title > Description >= Contents; link text not searched; `#tag` AND; ties keep order | `FuzzyScorerTests`, `FilterQueryTests`, `BacklogFilterTests` (04-02 T1-T2), `BacklogFilterViewModelTests` (04-06 T1-T2), smoke `Filter` |
| BKLG-12 | `#` and prefix suggestions, completion without filtering | `TagSuggestionsTests` (04-02 T3), `TagSuggestionsViewModelTests`, `BacklogFilterViewTests` (04-14 T1), smoke `Filter` |
| BKLG-13 | Clear/Esc (list first); move and default order disabled; re-evaluated after Undo/Redo | `BacklogFilterViewModelTests` (04-06 T1-T2, 04-14 T2), `BacklogFilterViewTests` (04-14 T2), smoke `Filter` |
| BKLG-14 | no-match message distinct from the empty BACKLOG | `BacklogFilterViewModelTests`, `BacklogFilterViewTests` (04-06 T1), smoke `Filter` |
| BKLG-15 | a new BACKLOG page after open/close of the ITEM PAGE or SETTINGS has an empty filter | `BacklogFilterViewModelTests` through the real composition (04-14 T2), smoke `Filter` |
| STORE-04 | Contents stored as XamlWriter FlowDocument XAML; `ToPlainText` skips Hyperlink, decodes entities | `ItemPageContentsTests` (04-01 T1, 04-12 T1), `ContentsXamlTests`, `ContentsCodecTests` (04-12 T2), smoke `Contents` (filter by Contents, not by link caption) |
| INTEG-04 | one scorer service; constants block; Title > Description >= Contents | `FuzzyScorerTests.WeightsKeepTheSpecOrdering` (04-02 T2) |
| UI-05 | contrast pick for sample colors; neutral badge; palette band | `TagContrastTests`, `TagBadgeRenderingTests` (04-04 T1), `TagColorsTests` (04-04 T2), smoke `SettingsTags` (badge ItemStatus) |

Existing classes extended or kept green on purpose: `ActionRegistryConformanceTests`, `ActionKeyBindingsTests`, `IconTests` (04-04 T3), `DashboardViewModelTests`, `CompositionRootTests` (04-03 T1, 04-05 T1-T2, 04-07 T1), `TabStopTests` (04-05, 04-08, 04-13, 04-14), `DesignTokenTests`, `ArchitectureTests`, `FocusVisualTests`, `DialogOverlayTests`.

---

## Wave 0 Requirements

No separate Wave 0 plan: every new test class is written by the task that needs it, before the implementation (RED, then GREEN; the tracer tasks start with their failing end-to-end test), and each class exists before any later task's command references it.

- [ ] Test classes created by their owning tasks: see the "File Exists" column above (29 new classes across plans 04-01 to 04-09 and 04-12 to 04-14).
- [ ] `tests/Todo2026.Tests/Support/BacklogFixture.cs`: `Tags`, `TagService`, `SeedTag`, TAGs in `StoreSnapshot()` (04-03 T1); `NewPage` passes `TagService` (04-06 T1); `NewItemPage` passes `TagService` (04-07 T1).
- [ ] `tests/Todo2026.Tests/Support/ContentsCorpus.cs`: the shared rich-document corpus (bold, italic, underline, colors, links with spaces / relative / UNC targets, entities, empty), created by 04-12 T2 in wave 2, before its consumers 04-06 and 04-08 (wave 3).
- [ ] `scripts/smoke-phase1.ps1`: scenarios `SettingsTags`, `Filter` (04-10) and `Tags`, `Contents` (04-11).
- [ ] Framework install: none.

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Contents editor look: prompt, focus border, font and color of saved text | ITEM-06 | visual judgement | `<human-check>` of 04-01 Task 2 |
| Paste from Word or a web page arrives as plain text; a dropped file inserts nothing | ITEM-06 | needs the real clipboard and other applications (tests never touch the clipboard) | `<human-check>` of 04-12 Task 3 |
| SETTINGS TAG list, TAG dialog, delete confirmation look | SETT-01, SETT-05 to SETT-07, UI-05 | visual judgement | `<human-check>` of 04-05 Task 3 |
| Filter field, gating and card badge look | BKLG-11, BKLG-13, BKLG-14, UI-05 | visual judgement | `<human-check>` of 04-06 Task 2 |
| Suggestion popup look and the Esc order | BKLG-12, BKLG-13 | popup is a separate window; feel of typing | `<human-check>` of 04-14 Task 2 |
| Tag bar look and the suggestion popup under the entry | ITEM-03, UI-05 | visual judgement | `<human-check>` of 04-07 Task 2 |
| Badge "x" look, Tab order and focus after removal | ITEM-04 | visual judgement | `<human-check>` of 04-13 Task 2 |
| Contents toolbar, color popups and link dialog look | ITEM-06 | visual judgement | `<human-check>` of 04-08 Task 3 |
| Real-mouse badge drag (including a second row) and Up/Down feel | ITEM-05, ITEM-23 | mouse capture and drag feedback need a real pointer | `<human-check>` of 04-09 Task 3 |
| Authoritative smoke `All` on the published exe | all | injects real input; needs an idle desktop | 04-11 Task 3 (USER) |
| Confirmation of the phase spec write-back list | all | CLAUDE.md: spec changes only after the USER confirms | 04-11 SUMMARY |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 60s (smoke tasks excepted, see Sampling Rate)
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
