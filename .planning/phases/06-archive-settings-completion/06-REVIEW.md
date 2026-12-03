---
phase: 06-archive-settings-completion
reviewed: 2026-12-03T14:05:00Z
depth: standard
files_reviewed: 97
files_reviewed_list:
  - Directory.Packages.props
  - scripts/publish.ps1
  - scripts/smoke-phase1.ps1
  - src/Todo2026.App/App.xaml.cs
  - src/Todo2026.App/AppReloader.cs
  - src/Todo2026.App/CompositionRoot.cs
  - src/Todo2026.App/Resources/Icons.README.md
  - src/Todo2026.App/Resources/Styles/Buttons.xaml
  - src/Todo2026.App/Resources/Styles/Card.xaml
  - src/Todo2026.App/Resources/THIRD-PARTY-LICENSES.txt
  - src/Todo2026.App/Resources/Tokens/Icons.xaml
  - src/Todo2026.App/Services/DataPathMover.cs
  - src/Todo2026.App/Services/Drops/DropReader.cs
  - src/Todo2026.App/Services/Drops/DropResult.cs
  - src/Todo2026.App/Services/Drops/OleInterop.cs
  - src/Todo2026.App/Services/Email/EmailConverter.cs
  - src/Todo2026.App/Services/Export/ArchiveExporter.cs
  - src/Todo2026.App/Services/Export/DocxArchiveWriter.cs
  - src/Todo2026.App/Services/FileDialogs.cs
  - src/Todo2026.App/Services/Links/ManagedFileStore.cs
  - src/Todo2026.App/Services/Links/TargetOpener.cs
  - src/Todo2026.App/Services/NotificationCenter.cs
  - src/Todo2026.App/Services/PageNavigator.cs
  - src/Todo2026.App/Services/SessionHistoryCommands.cs
  - src/Todo2026.App/Todo2026.App.csproj
  - src/Todo2026.App/ViewModels/ArchiveCardViewModel.cs
  - src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs
  - src/Todo2026.App/ViewModels/ArchivePageViewModel.Filter.cs
  - src/Todo2026.App/ViewModels/ArchivePageViewModel.cs
  - src/Todo2026.App/ViewModels/BacklogPageViewModel.Filter.cs
  - src/Todo2026.App/ViewModels/BacklogPageViewModel.cs
  - src/Todo2026.App/ViewModels/DashboardViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/BusyDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/ConfirmationDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/DeleteItemFilesDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/ExportDialogViewModel.cs
  - src/Todo2026.App/ViewModels/Dialogs/TagEditorDialogViewModel.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Close.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Contents.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Drop.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.History.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.NewDocument.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Properties.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs
  - src/Todo2026.App/ViewModels/ItemPageViewModel.cs
  - src/Todo2026.App/ViewModels/SettingsPageViewModel.cs
  - src/Todo2026.App/Views/ArchiveCardView.xaml
  - src/Todo2026.App/Views/ArchiveCardView.xaml.cs
  - src/Todo2026.App/Views/ArchivePageView.xaml
  - src/Todo2026.App/Views/ArchivePageView.xaml.cs
  - src/Todo2026.App/Views/AutomationRefresh.cs
  - src/Todo2026.App/Views/BacklogCardView.xaml
  - src/Todo2026.App/Views/BacklogCardView.xaml.cs
  - src/Todo2026.App/Views/BacklogPageView.xaml
  - src/Todo2026.App/Views/ContentsEditorView.xaml
  - src/Todo2026.App/Views/ContentsEditorView.xaml.cs
  - src/Todo2026.App/Views/DashboardView.xaml
  - src/Todo2026.App/Views/DialogOverlay.xaml
  - src/Todo2026.App/Views/Dialogs/BusyDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/BusyDialogView.xaml.cs
  - src/Todo2026.App/Views/Dialogs/ConfirmationDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/DeleteItemFilesDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml
  - src/Todo2026.App/Views/Dialogs/ExportDialogView.xaml.cs
  - src/Todo2026.App/Views/Dialogs/TagEditorDialogView.xaml.cs
  - src/Todo2026.App/Views/ItemPageView.xaml
  - src/Todo2026.App/Views/ItemPageView.xaml.cs
  - src/Todo2026.App/Views/LinksView.xaml
  - src/Todo2026.App/Views/LinksView.xaml.cs
  - src/Todo2026.App/Views/MainWindow.xaml.cs
  - src/Todo2026.App/Views/Reorder/LinkReorderController.cs
  - src/Todo2026.App/Views/SettingsPageView.xaml
  - src/Todo2026.App/Views/SettingsPageView.xaml.cs
  - src/Todo2026.App/Views/TagBarView.xaml
  - src/Todo2026.App/Views/TagBarView.xaml.cs
  - src/Todo2026.App/Views/WindowPlacement.cs
  - src/Todo2026.Core/Actions/ActionRegistry.cs
  - src/Todo2026.Core/Archive/ArchiveFilter.cs
  - src/Todo2026.Core/Archive/ArchiveOrdering.cs
  - src/Todo2026.Core/Archive/ArchiveService.cs
  - src/Todo2026.Core/Archive/ArchiveSnapshot.cs
  - src/Todo2026.Core/Contents/ContentsWalker.cs
  - src/Todo2026.Core/Export/ArchiveExportItem.cs
  - src/Todo2026.Core/Export/HtmlFragment.cs
  - src/Todo2026.Core/Export/JsonArchiveWriter.cs
  - src/Todo2026.Core/History/ChangeHistory.cs
  - src/Todo2026.Core/History/HistoryStep.cs
  - src/Todo2026.Core/Links/ExecutableTypes.cs
  - src/Todo2026.Core/Links/ManagedFileReferences.cs
  - src/Todo2026.Core/Search/BacklogFilter.cs
  - src/Todo2026.Core/Search/FilterMatch.cs
  - src/Todo2026.Core/Search/FuzzyScorer.cs
  - src/Todo2026.Core/Settings/DataPathChange.cs
  - src/Todo2026.Core/Settings/SettingsFile.cs
  - src/Todo2026.Core/Storage/StoreFile.cs
  - src/Todo2026.Core/Tags/TagRules.cs
  - src/Todo2026.Core/Tags/TagService.cs
findings:
  critical: 2
  warning: 5
  info: 5
  total: 12
  necessity: 0
status: issues_found
---

# Phase 06: Code Review Report

**Reviewed:** 2026-12-03T14:05:00Z
**Depth:** standard
**Files Reviewed:** 97
**Status:** issues_found

## Summary

The review covered the changes `018861a..HEAD` (HEAD `81e2e25`) for the ARCHIVE, Export, Change Data Path, read-only ITEM PAGE and keyboard work, with priority on data loss, partial writes, deletion of user files and contradictions with `.specs/`.

The most serious defect is in the Data Path move. It follows junctions and directory symlinks under `<DataPath>\Files` and deletes files that lie outside the Data Path. This was reproduced by compiling the real `DataPathMover.cs` with small stubs. It should block shipping. The second blocker is older than this phase: `scripts/publish.ps1` removes the publish folder, which is also where the published application keeps its data by default.

The other findings are narrower: the deletion step of the move, stale TAG colors after Reopen, an unguarded export target, and a smoke check that cannot fail. No significant defect was found in the transactional Reopen and export-delete code, in the order "write the file, then delete", in the shared-file rule for managed files, in `ManagedFileStore`, or in the DOCX and JSON writers.

Scope notes:
- The application and `scripts/smoke-phase1.ps1` were not run. Apart from CR-01, all findings come from reading the code.
- For large unchanged files, the review concentrated on the diff since `018861a`.
- `scripts/publish.ps1` was checked against the CI/CD patterns as the closest equivalent of a deploy script.
- No structural findings and no external reviewer evidence were provided.
- The export deletion confirmation with managed files puts the initial focus on "Delete ITEMs only", so one `Enter` deletes the ITEMs permanently. The variant without files focuses Cancel for that reason. The code follows `ui-ux-specs.md` (Export deletion confirmation), so this is not counted as a finding. You may want to revisit that spec decision.

## Narrative Findings (AI reviewer)

## Critical Issues

### CR-01: The Data Path move follows junctions under Files and deletes user files outside the Data Path

**File:** `src/Todo2026.App/Services/DataPathMover.cs:226-228` (enumeration), `:48-58` (copy), `:134-145` (delete), `:195-205` (folder removal); `src/Todo2026.Core/Settings/DataPathChange.cs:68-70` (`HoldsData`)

**Issue:** `Directory.EnumerateFiles(filesRoot, "*", SearchOption.AllDirectories)` recurses into junctions and directory symlinks. `Copy` therefore copies the content of the link target into the new Data Path. `DeleteOld` then calls `File.Delete` on paths that go through the link, which deletes the originals in the target folder. `RemoveEmptyFilesFolders` also removes subfolders of the target once they are empty.

Reproduction: a junction `old\Files\link` pointed to a folder `UserDocuments`, followed by `Copy`, `Verify` and `DeleteOld`. The copy succeeded and nothing was reported as left. `UserDocuments\thesis.docx`, `UserDocuments\sub\photo.jpg` and the folder `UserDocuments\sub` were gone.

The same happens in flow 3a: a junction that holds only empty folders makes `HoldsData` return false, and `RemoveEmptyStore` then deletes empty folders inside the target. If `Files` is itself a junction, the whole target counts as application data.

This contradicts *Change Data Path*: the move covers the files the application created, and "Apart from the removal of its own data in step 6 and 3a", the application deletes nothing. `ManagedFileStore.IsInsideManagedFiles` already guards single-file deletion against exactly this case (T-5-24). The move path has no guard.

**Fix:** Never traverse or delete through a link. The safest behavior is to refuse the move before anything is copied when a link is found, including `Files` itself.

```csharp
// Test LinkTarget, not FileAttributes.ReparsePoint alone: OneDrive cloud folders carry that attribute too.
private static IEnumerable<string> FilesWithoutLinks(string folder)
{
    if (new DirectoryInfo(folder).LinkTarget is not null)
    {
        throw new IOException($"{folder} is a link to another folder; Todo2026 does not move or delete through links");
    }

    foreach (var file in Directory.EnumerateFiles(folder))
    {
        yield return file;
    }

    foreach (var child in Directory.EnumerateDirectories(folder))
    {
        foreach (var file in FilesWithoutLinks(child))
        {
            yield return file;
        }
    }
}
```

Use the same link-aware walk in `RemoveEmptyFilesFolders` (skip links, never descend into them) and in `HoldsData`. `DeleteOld` currently catches the enumeration `IOException` and goes on, so make sure a link refusal cannot be swallowed there. Add tests with a junction under `Files` for both the move and 3a. The refusal is a behavior the specs do not describe, so per `CLAUDE.md` it needs a decision request and a spec change.

### CR-02: publish.ps1 deletes the publish folder, including a Data folder created by running the published app

**File:** `scripts/publish.ps1:42-45`

**Issue:** The script runs `Remove-Item -LiteralPath $outDir -Recurse -Force` on `artifacts\publish\win-x64` without any check. The default Data Path is `Data` relative to the executable folder (`DataPathResolver.DefaultStoredDataPath`, architectural decision "Default Data Path"). A user who starts `artifacts\publish\win-x64\Todo2026.exe` with the default setting keeps all ITEMs, TAGs and managed files in `artifacts\publish\win-x64\Data`. The next publish deletes them permanently, without a question or a backup. The folder is also ignored by git, so nothing can be recovered from there.

This line predates Phase 06 (commit `a6a36f9`). It needs the published copy to have been used in place; no `Data` folder exists there at the time of review. `smoke-phase1.ps1` (`New-Sandbox`) already assumes a build output folder can hold the user's own data.

**Fix:** Stop when the folder holds data, and leave the decision to the user.

```powershell
$dataDir = Join-Path $outDir 'Data'
if (Test-Path -LiteralPath $dataDir) {
    Fail "$dataDir exists and may hold your Todo2026 data. Move it elsewhere, then publish again."
}
if (Test-Path -LiteralPath $outDir) {
    Remove-Item -LiteralPath $outDir -Recurse -Force
}
```

## Warnings

### WR-01: DeleteOld deletes whatever it finds at delete time, not what was copied and verified

**File:** `src/Todo2026.App/Services/DataPathMover.cs:128-159`; `src/Todo2026.App/AppReloader.cs:169-173`

**Issue:** `DeleteOld` enumerates the old `Files` tree again, after the settings write and the reload. A file that appears there after `Verify` (a sync client, another program saving into the folder) is deleted although it was never copied. The window is short, but the loss is permanent.

A second problem is in lines 136-139: when the enumeration throws, only the two store files are deleted. The `Files` tree stays and nothing is listed, while flow 6a requires "the full path of each file left in the old folder".

**Fix:** Pass the verified set to the deletion, and report everything else as left.

```csharp
public static IReadOnlyList<string> DeleteOld(string oldDataPath, string newDataPath, MoveCopy copy)
{
    var files = copy.CreatedFiles
        .Select(target => Path.Combine(oldDataPath, Path.GetRelativePath(newDataPath, target)))
        .ToList();
    // delete exactly these; then add every file still found under <old>\Files to `left`;
    // if that enumeration fails, add the Files folder itself to `left`.
}
```

### WR-02: Old data is deleted without checking that the application now runs on the new Data Path

**File:** `src/Todo2026.App/AppReloader.cs:169-173`; `src/Todo2026.Core/Storage/StoreFile.cs:36-73`; `src/Todo2026.App/Services/DataPathMover.cs:71-92`

**Issue:** `Reload` does not throw when the new store cannot be used: `Compose` degrades to the unavailable state, and startup can fall back to another path when `settings.yaml` cannot be read at that moment. `DeleteOld` runs anyway and removes the only other copy.

The verification behind it is shallow. `Verify` compares file sizes, not content. `IsReadableCopy` calls `Count()`, which does not deserialize any ITEM, although its comment says the ITEMs "can be read".

**Fix:** Delete only after the reload has proved the new location, otherwise keep the old data and say so.

```csharp
Reload(ActionRegistry.DashboardShowSetting.Id, []);
if (Startup!.Status != StoreStatus.Ready
    || !string.Equals(Startup.DataPath, newDataPath, StringComparison.OrdinalIgnoreCase))
{
    Services!.GetRequiredService<NotificationCenter>().ShowError(
        "The old data was kept", $"The new folder could not be opened. Your data is still in {oldDataPath}.");
    return;
}
```

In `IsReadableCopy`, read the documents (for example `FindAll().ToList()` on ITEMs and TAGs). Consider comparing file hashes in `Verify`.

### WR-03: After Reopen, other archived cards keep a neutral badge for a TAG that was just re-created

**File:** `src/Todo2026.App/ViewModels/ArchivePageViewModel.cs:137-156`; `src/Todo2026.App/ViewModels/ArchivePageViewModel.Filter.cs:61,208`

**Issue:** Reopen re-creates missing TAGs, but `ReopenAsync` only removes the card. It refreshes neither `_colors` nor `_suggestionNames`. Other archived ITEMs carrying the same TAG name stay neutral, and a later sort change reuses the stale `_colors`. This contradicts *Edit TAG*: the badge color of an archived ITEM "is that of the TAG with that name in the global set".

**Fix:** After a successful Reopen, update the colors of the remaining cards in place, without re-sorting.

```csharp
if (missing.Count > 0)
{
    try
    {
        _colors = _tags.GetAllSorted().ToDictionary(tag => Tag.KeyOf(tag.Name), tag => tag.Color);
        foreach (var match in _matches)
        {
            Items.FirstOrDefault(c => c.Id == match.Item.Id)?.Update(match.Item, _colors);
        }
    }
    catch (Exception ex) when (ex is not OutOfMemoryException)
    {
        _notifications.ShowRefreshFailed(ex);
    }
}
```

Place it after `ForgetMatch(id)`.

### WR-04: The export can overwrite a managed file of an exported ITEM and then delete the export

**File:** `src/Todo2026.App/ViewModels/ArchivePageViewModel.Export.cs:88-95,146-149`

**Issue:** The Save As result is not checked against the Data Path. If the user picks an existing managed file of an exported ITEM (a note `.docx` under `Files\`) and accepts the overwrite prompt, the export replaces that file. With "Delete ITEMs and files", the same path is in `filesToDelete`, so the export is deleted together with the ITEMs. The notice still says the ITEMs were exported to that path. The case is unlikely, but nothing is left when it happens. Without the delete option, the managed file's content is still replaced.

**Fix:** Refuse any target inside the Data Path before writing, comparing final paths so that links are covered.

```csharp
if (IsInside(path, dataPath))
{
    ShowExportFailed("Choose a folder outside the Todo2026 data folder.");
    return;
}
```

This rule is new behavior, so record it in *Export ARCHIVE* after confirmation.

### WR-05: The keyboard audit only prints a note when Enter on a TAG swatch picks the wrong color

**File:** `scripts/smoke-phase1.ps1:3512-3515`

**Issue:** `ui-ux-specs.md` (TAG dialog) says that on a swatch `Enter` first chooses the focused color. Commit `abf5e54` fixed that behavior, but the check still calls `Write-Host "NOTE ..."` on a mismatch and passes. A regression would go unnoticed.

**Fix:**

```powershell
if ($color -ne $nextSwatch) {
    throw "Enter on the focused swatch $nextSwatch created the TAG with $color"
}
```

## Info

### IN-01: A list item that starts with a nested list is exported after its children

**File:** `src/Todo2026.Core/Contents/ContentsWalker.cs:309-318,407-417`

**Issue:** When a `ListItem` has no paragraph before its nested `List`, the parent's marker block is added only at `EndElement`, after the nested items. The DOCX and HTML output then show the parent below its children.

**Fix:** When a `List` starts inside an item that has not been emitted, emit the parent's empty marker block first and set `Emitted`.

### IN-02: Link targets reach the HTML export without a scheme check

**File:** `src/Todo2026.Core/Export/HtmlFragment.cs:124-127`

**Issue:** The `href` is escaped but not restricted, so a `javascript:` target from store data written by another program would be active if the `html` field is rendered. The code follows `architectural-decisions.md` ("link targets verbatim"), while the DOCX export makes only http, https and mailto clickable.

**Fix:** Raise a decision request: emit `<a>` only for allowed schemes and local paths, otherwise plain text.

### IN-03: settings.yaml is not flushed to disk before the old data is deleted

**File:** `src/Todo2026.Core/Settings/SettingsFile.cs:141-149`

**Issue:** `File.WriteAllText` followed by `File.Move` does not force the content to disk, while the data copy does (`Flush(flushToDisk: true)`). A power loss right after a move can leave an unreadable `settings.yaml` after the old data is gone. The data survives in the new folder and can be selected again.

**Fix:** Write the temp file through a `FileStream` and call `Flush(flushToDisk: true)` before the move.

### IN-04: Folders created for a new Data Path can remain after a refused or abandoned change

**File:** `src/Todo2026.Core/Settings/DataPathChange.cs:134-142`

**Issue:** If `Directory.CreateDirectory` fails partway through a nested path, the parents already created are not removed (flow 2a says they are). Closing the window while the "Move data?" confirmation is open also appears to leave the created folder.

**Fix:** In the `catch`, call `RemoveCreatedFolder` with `CreatedRoot` set, walking up from the deepest folder that exists. Remove the prepared folder on shutdown as well.

### IN-05: A stored TAG that breaks the newer name rules cannot be added to an ITEM from the suggestions

**File:** `src/Todo2026.App/ViewModels/ItemPageViewModel.Tags.cs:171`; `src/Todo2026.Core/Tags/TagService.cs:102-107`

**Issue:** `AddTag` and `EnsureForItem` apply `NewNameError` before looking up an existing TAG. A legacy TAG with an invisible character is still offered as a suggestion but is refused when chosen. `TagService.Edit` deliberately exempts unchanged stored names.

**Fix:** Look up the existing TAG first, and apply `NewNameError` only when a TAG would be created.

---

_Reviewed: 2026-12-03T14:05:00Z_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_
