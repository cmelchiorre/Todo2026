---
phase: 04-rich-contents-tags-filter
reviewed: 2026-11-23T00:00:00Z
depth: standard
files_reviewed: 67
files_reviewed_list:
  - src/Todo2026.App/CompositionRoot.cs
  - src/Todo2026.App/Resources/Icons.README.md
  - src/Todo2026.App/Resources/Styles/Buttons.xaml
  - src/Todo2026.App/Resources/Styles/Card.xaml
  - src/Todo2026.App/Resources/Styles/Inputs.xaml
  - src/Todo2026.App/Resources/Styles/TagBadge.xaml
  - src/Todo2026.App/Resources/Theme.xaml
  - src/Todo2026.App/Resources/Tokens/Icons.xaml
  - src/Todo2026.App/Resources/Tokens/Tokens.xaml
  - src/Todo2026.App/Services/ContentsCodec.cs
  - src/Todo2026.App/Services/ContentsLinks.cs
  - src/Todo2026.App/Services/ContentsPalette.cs
  - src/Todo2026.App/ViewModels/BacklogCardViewModel.cs
  - src/Todo2026.App/ViewModels/BacklogPageViewModel.Filter.cs
  - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
  - src/Todo2026.App/ViewModels/DashboardViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/TagEditorDialogViewModel.cs
  - src/Todo2026.App/ViewModels/IContentsEditor.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
  - src/Todo2026.App/ViewModels/SettingsPageViewModel.cs
  - src/Todo2026.App/ViewModels/SettingsTagItem.cs
  - src/Todo2026.App/ViewModels/TagBadgeViewModel.cs
  - src/Todo2026.App/ViewModels/TagSuggestionsViewModel.cs
  - src/Todo2026.App/Views/BacklogCardView.xaml
  - src/Todo2026.App/Views/BacklogCardView.xaml.cs
  - src/Todo2026.App/Views/BacklogPageView.xaml
  - src/Todo2026.App/Views/BacklogPageView.xaml.cs
  - src/Todo2026.App/Views/ContentsEditorView.xaml
  - src/Todo2026.App/Views/ContentsEditorView.xaml.cs
  - src/Todo2026.App/Views/DialogOverlay.xaml
  - src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/LinkDialogView.xaml.cs
  - src/Todo2026.App/Views/Dialogs/TagEditorDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/TagEditorDialogView.xaml.cs
  - src/Todo2026.App/Views/ItemPageView.xaml
  - src/Todo2026.App/Views/ItemPageView.xaml.cs
  - src/Todo2026.App/Views/Reorder/TagReorderController.cs
  - src/Todo2026.App/Views/Reorder/TagSlot.cs
  - src/Todo2026.App/Views/SettingsPageView.xaml
  - src/Todo2026.App/Views/TagBarView.xaml
  - src/Todo2026.App/Views/TagBarView.xaml.cs
  - src/Todo2026.App/Views/TagBrushConverters.cs
  - src/Todo2026.App/Views/TagSuggestionPopup.xaml
  - src/Todo2026.App/Views/TagSuggestionPopup.xaml.cs
  - src/Todo2026.Core/Actions/ActionRegistry.cs
  - src/Todo2026.Core/Backlog/BacklogService.cs
  - src/Todo2026.Core/Backlog/ItemDraft.cs
  - src/Todo2026.Core/Backlog/ItemEditService.cs
  - src/Todo2026.Core/Backlog/TagList.cs
  - src/Todo2026.Core/Contents/ContentsXaml.cs
  - src/Todo2026.Core/Domain/Tag.cs
  - src/Todo2026.Core/History/StepNames.cs
  - src/Todo2026.Core/Search/BacklogFilter.cs
  - src/Todo2026.Core/Search/FilterQuery.cs
  - src/Todo2026.Core/Search/FuzzyScorer.cs
  - src/Todo2026.Core/Search/SearchableItem.cs
  - src/Todo2026.Core/Storage/TagRepository.cs
  - src/Todo2026.Core/Tags/TagColors.cs
  - src/Todo2026.Core/Tags/TagContrast.cs
  - src/Todo2026.Core/Tags/TagRules.cs
  - src/Todo2026.Core/Tags/TagService.cs
  - src/Todo2026.Core/Tags/TagSuggestions.cs
findings:
  critical: 0
  warning: 4
  info: 5
  total: 9
  necessity: 0
status: issues_found
---

# Phase 4: Code Review Report

**Reviewed:** 2026-11-23
**Depth:** standard
**Files Reviewed:** 67
**Status:** issues_found

## Summary

Scope: the 67 production files under `src/` (WPF app and Core library) that the phase touched. The 39 test files and `scripts/smoke-phase1.ps1` are out of scope by the orchestrator's decision (suite 1118 passed / 0 failed / 2 skipped; 18 real-input smoke scenarios passed on the published exe). `BacklogService.cs` is in the required list; it was not opened in detail because the phase changes it only through the tag-aware filter path, which is covered through `BacklogPageViewModel`. Its content was not re-reviewed. `BacklogService.cs`, `Icons.README.md`, `Tokens.xaml`, and `Icons.xaml` received no detailed line-level pass beyond skimming; no findings come from them.

The untrusted-XAML path is, for the cases that matter most, sound. I probed it with a scratch WPF project that compiled `ContentsXaml.cs` unchanged:

- markup extensions are refused, and a leading space, newline, or zero-width character before `{` makes WPF treat the value as literal, so the `StartsWith('{')` rule has no bypass;
- DTDs are prohibited and `XmlResolver` is null;
- `x:`-prefixed attributes, foreign namespaces, and non-allowlisted elements are refused;
- all twelve built-in `EditingCommands` I exercised (bullets, numbering, indent, alignment, super/subscript, font size, bold, italic, underline) produce output that the allowlist accepts;
- `XamlWriter` escapes a stored `{` as `{}`, so a link target or caption starting with a brace round-trips.

No critical defects were found. The findings below are hardening gaps in value validation, link validation, and error handling, plus a few state and consistency issues.

Known and accepted items were not re-reported: raw `Exception.Message` in notices (AR-4), UIA lazy exposure, and the Phase 6 hardening list.

## Warnings

### WR-01: ContentsXaml allowlists elements but not attributes or attribute values

**File:** `src/Todo2026.Core/Contents/ContentsXaml.cs:275-314`
**Issue:** The header (lines 11-13) says the whitelist admits "only the text elements below, with plain attributes". `CheckAttribute` only enforces three things: the namespace of the attribute, a 13-name event denylist, and the leading-brace rule. Every other attribute on every allowed element is accepted with any value, and the value reaches WPF type converters during `XamlReader.Parse`. I confirmed that `<Run FontFamily="file:///C:/Windows/Fonts/#Arial">` passes `TryValidate`. A `FontFamily` that is a `file:` URI (including a UNC path) or an `http(s)` URI makes WPF resolve a font location when the text is rendered. I did not run the render end to end, so the network fetch is unverified. If it holds, a stored document that another program or a user with write access to the shared Data Path planted would cause an outbound SMB or HTTP request when the ITEM is opened (NTLM hash exposure on UNC). `Hyperlink` also takes `Command` and `CommandParameter`. The comment on `EventAttributes` calls the denylist harmless, but a denylist cannot match the stated threat model (T-4-01: the stored string is attacker-controlled).
**Fix:** Replace the denylist with a per-element attribute allowlist built from what `XamlWriter` actually emits, and validate values for the few typed ones. For example:

```csharp
private static readonly HashSet<string> AllowedAttributes = new(StringComparer.Ordinal)
{
    "FontWeight", "FontStyle", "FontSize", "Foreground", "Background", "TextDecorations", "TextAlignment",
    "BaselineAlignment", "NavigateUri", "MarkerStyle", "StartIndex", "Margin", "TextIndent", "PagePadding",
    "AllowDrop", "FlowDirection", "NumberSubstitution.CultureSource", "Location",
};
// FontFamily is never written by the editor (the style supplies it): refuse it.
// Foreground/Background: accept only #RGB/#AARRGGBB hex or a named color.
// xml:space / xml:lang: allow.
```

Derive the exact list by serializing every editor command and the toolbar colors, as the existing allowlist did for `Run.TextDecorations`.

### WR-02: Link target validation is effectively absent, so any string is stored as a link target

**File:** `src/Todo2026.App/ViewModels/Dialogs/LinkDialogViewModel.cs:54-65` (also `src/Todo2026.App/Services/ContentsLinks.cs:99,117`)
**Issue:** The dialog is documented as "the only validation point" and promises that the target is "a file path or a URL". It checks `Uri.TryCreate(Target.Trim(), UriKind.RelativeOrAbsolute, ...)`, and a relative URI is anything. I ran it: `hello world`, `cmd /c calc`, `javascript:alert(1)`, `\\evil\share\x.exe`, `<>|`, and `%00` are all accepted. Only a malformed absolute form such as `http://` fails. `ContentsLinks.Insert` and `Replace` then trust the result and persist it verbatim as `NavigateUri.OriginalString`. The user-visible message "Enter a file path or a URL." therefore almost never appears. Phase 5 will open these targets (ITEM-18). If the opener trusts the stored string, as `ContentsLinks`' own comment implies, `javascript:`, `cmd`, or UNC targets become an execution or credential-leak vector.
**Fix:** Validate by kind in the dialog and again in `ContentsLinks`, and record the accepted set in the specs.

```csharp
private static bool IsAcceptedTarget(string t) =>
    Uri.TryCreate(t, UriKind.Absolute, out var u)
        ? u.Scheme is "http" or "https" or "mailto" or "file"
        : Path.IsPathFullyQualified(t);   // drive-rooted or UNC
```

Reject everything else, including relative paths unless the specs allow them. Make the Phase 5 opener allowlist schemes independently.

### WR-03: ClearFilter leaves an empty field with an active filter when the refresh fails

**File:** `src/Todo2026.App/ViewModels/BacklogPageViewModel.Filter.cs:114-144`
**Issue:** `ClearFilter` sets `FilterText = ""` and `_appliedFilter = null` before it calls `RefreshFiltered(previous)`. If `Refresh()` throws, `RefreshFiltered` restores `_appliedFilter = previous` (line 135) but nothing restores the text. The BACKLOG is then still filtered (`IsFiltered` true, grips hidden, "Default order" disabled) while the field and the "x" button show nothing. The notice says the refresh failed, but the screen shows no active filter and reorder is silently unavailable. The comment at line 125 claims the previous query is kept, but the text and the query now disagree.
**Fix:** Keep the text until the refresh succeeds, or restore it on failure:

```csharp
private void ClearFilter()
{
    var previous = _appliedFilter;
    var previousText = FilterText;
    FilterText = "";
    _appliedFilter = null;
    if (previous is not null)
    {
        RefreshFiltered(previous);
        if (ReferenceEquals(_appliedFilter, previous))
        {
            FilterText = previousText;   // the refresh failed, the filter is still on
        }
    }
}
```

### WR-04: Contents serialization and link application run outside any error handling

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs:51-70, 97-114`
**Issue:** `SyncContents()` calls `_contentsEditor.Serialize()` (`XamlWriter.Save`) with no try/catch. It is called before the guarded block in `TrySave` (`ItemPageViewModel.cs:106`), from `ConfirmLeaveAsync`, from the debounce tick, from Undo/Redo flush, and from the editor's `Release`. `EditLinkAsync` likewise calls `editor.ApplyLink(...)` and `editor.Serialize()` inside an async command. An exception then escapes `Save`, `Close`, or the link command and reaches the global handler as a raw message. The rest of this phase guards each such boundary (`TrySave`, `AddTag`, `TryRefresh`). Likelihood is low: the paste filter keeps unserializable content out, and every command I tried serialized. `XamlWriter.Save` is still a reflection-based serializer with documented failure modes for content it cannot represent, and nothing in the page can recover once it throws: Save, Close, and Undo all call `SyncContents` first and would all fail while the editor holds that document.
**Fix:** Wrap `Serialize()` in `SyncContents` and the link path in the same `catch (Exception ex) when (ex is not OutOfMemoryException)` pattern. On failure, show one notice ("The Contents could not be saved", with "Your data is unchanged."), leave `ContentsDirty` true, and let `TrySave` return false.

## Info

### IN-01: LoadTagColors swallows a read failure, which can leave a new TAG's badge neutral

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs:197-215`
**Issue:** The empty catch is justified in a comment ("decoration"). But `AddTag` calls `LoadTagColors()` right after `EnsureForItem` has created the TAG. If that read fails, `_tagColors` is stale and the new badge renders neutral, which per P4-08 means "no TAG with this name". The USER is told nothing, and the suggestion list also misses the new name. This is a minor correctness and feedback gap, not data loss.
**Fix:** When `LoadTagColors` fails, patch the cache from the TAG that `EnsureForItem` already returned (`_tagColors[Tag.KeyOf(tag.Name)] = tag.Color`) so the badge is right whatever the re-read does.

### IN-02: TagRules accepts invisible and bidirectional format characters

**File:** `src/Todo2026.Core/Tags/TagRules.cs:21-39`
**Issue:** `NameError` rejects `char.IsWhiteSpace` and `char.IsControl` (category Cc). Format characters (Cf) pass: U+200B zero-width space, U+200E/F, U+202E right-to-left override, U+FEFF. `a<U+200B>b` and `ab` become two distinct TAGs (the unique `NameKey` is a plain lowercase) that look identical in every badge, filter, and suggestion list, and U+202E can visually reorder a badge. The tag bar's `TagNameOf` and the filter regex's `\S` also treat these as part of the name.
**Fix:** Also reject `UnicodeCategory.Format` (and optionally `Surrogate` halves that are not part of a valid pair) in `NameError`, with a message such as "Invisible characters are not allowed."

### IN-03: ItemEditService.Save validates Tags in Core but not Contents

**File:** `src/Todo2026.Core/Backlog/ItemEditService.cs:18-48`
**Issue:** The service's comments establish Core as the guard ("so a view bug cannot persist an invalid Reminder", "Tags... T-4-31"). Contents, the highest-risk field in this phase, is persisted with no check. The load path (`ContentsCodec.Load`) validates before parsing, so this is defense in depth, not an exploitable gap. A view-model bug or a future second writer (Phase 5 import) could still store a string the editor will then refuse and flatten to plain text on the next edit.
**Fix:** In `Save`, when `draft.Contents` is non-empty and differs from the stored Contents, call `ContentsXaml.EnsureAllowed(draft.Contents)` before the transaction. Skipping the check when the value is unchanged keeps the "unreadable stored Contents are written back raw" behavior intact.

### IN-04: Tab with unusable entry text is swallowed, so the tag entry traps the keyboard

**File:** `src/Todo2026.App/Views/TagBarView.xaml.cs:174-178`
**Issue:** With any text in the entry, Tab calls `CommitTagEntry()` and sets `e.Handled = true`. If the text yields no addable name (a lone `#`, a name over 100 characters, a rule violation), nothing is added and focus stays. A keyboard-only user can leave only with Shift+Tab, Esc, or by fixing the text. Spec 4a covers a terminator after a bare `#`. It does not say Tab must hold focus.
**Fix:** Let Tab move focus when the commit adds nothing:

```csharp
var before = page.TagBadges.Count;
page.CommitTagEntry();
e.Handled = page.TagBadges.Count != before;   // not handled: Tab moves the focus as usual
```

### IN-05: FuzzyScorer.Tokenize is UTF-16 code-unit based, so supplementary-plane letters are separators

**File:** `src/Todo2026.Core/Search/FuzzyScorer.cs:49-65`
**Issue:** The loop works on `char`. `char.IsLetterOrDigit` and `GetUnicodeCategory(char)` return false and `Surrogate` for each half of a surrogate pair. Letters outside the BMP (CJK Extension B and later, Mathematical Alphanumeric symbols, Adlam, and similar) are dropped and split tokens. Such Titles, Descriptions, or Contents cannot be found by the filter.
**Fix:** Iterate by code point (`foreach (var rune in decomposed.EnumerateRunes())`) and use `Rune.IsLetterOrDigit` and `Rune.GetUnicodeCategory`, appending with `rune.ToString()`.

---

_Reviewed: 2026-11-23_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
