using System.IO;
using System.Text.RegularExpressions;
using Todo2026.Core.Actions;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Compares the registry with the normative Action Registry tables in .specs/ui-ux-specs.md (§2).
[TestClass]
public sealed class ActionRegistryConformanceTests
{
    // Row shape: | `<Action:ID>` | trigger | shortcut cell | label |
    private static readonly Regex RowPattern = new(
        @"^\|\s*`<Action:(?<id>[^>]+)>`\s*\|(?<trigger>[^|]*)\|(?<shortcut>[^|]*)\|(?<label>[^|]*)\|\s*$",
        RegexOptions.Multiline);

    private static readonly Regex BacktickedPattern = new(@"`([^`]+)`");

    private static readonly string[] ExpectedDashboardIds =
    [
        "Dashboard.ShowBacklog",
        "Dashboard.ShowArchive",
        "Dashboard.ShowSetting",
    ];

    private static readonly string[] EnterOnly = ["Enter"];

    private static readonly string[] EscOnly = ["Esc"];

    private static readonly string[] ExpectedWindowLevelIds =
    [
        "Dashboard.ShowBacklog",
        "Dashboard.ShowArchive",
        "Dashboard.ShowSetting",
        "Backlog.CreateItem",
        "Backlog.ApplyDefaultOrder",
        "Backlog.UnscheduleAll",
        "Backlog.Filter:Focus",
        "EditItem.Close",
        "EditItem.Save",
        "EditItem.SaveAndClose",
        "EditItem.ToggleStatus",
        "EditItem.PriorityUp",
        "EditItem.PriorityDown",
        "EditItem.CopyItem",
        "EditItem.EditTitle",
        "Undo",
        "Redo",
        "ShowHelp",
    ];

    private static readonly string[] CardActionIds = ["Backlog.ToggleStatus", "Backlog.OpenEditItem"];

    private static readonly string[] ArchiveDialogButtonIds = ["Backlog.ArchiveOrDelete:Archive", "Backlog.ArchiveOrDelete:Delete"];

    private static readonly string[] CtrlTOnly = ["Ctrl+T"];
    private static readonly string[] CtrlDOnly = ["Ctrl+D"];
    private static readonly string[] CtrlGOnly = ["Ctrl+G"];

    private static readonly string[] CtrlSOnly = ["Ctrl+S"];

    private static readonly string[] CtrlZOnly = ["Ctrl+Z"];

    private static readonly string[] CtrlDeleteOnly = ["Ctrl+Delete"];

    private static readonly string[] CtrlPOnly = ["Ctrl+P"];

    private static readonly string[] CtrlYAndCtrlShiftZ = ["Ctrl+Y", "Ctrl+Shift+Z"];

    // D-29: the use-case ids are the <Action:ID> tags of system-use-cases.md (distinct, compared whole and ordinal).
    private static readonly Regex UseCaseActionPattern = new(@"<Action:(?<id>[^>]+)>");

    // D-29 label rule: the spec's Label cell is compared with the registry label as follows.
    //  - a non-empty cell is compared up to its first ";" (Backlog.ToggleStatus: "Status icon (OPEN / SCHEDULED); tooltip ...");
    //  - a cell that starts with "Tooltip `X: ...`" describes the control rather than names it and expects the label X
    //    (Undo, Redo);
    //  - an empty cell (the three Dashboard rows) expects the registry label to be the menu entry named in the trigger
    //    ("Click on the Backlog item in the DASHBOARD main menu" gives "Backlog").
    // Only the cell is trimmed: the spec's characters stay as written (the ellipsis U+2026 of "Add a description…").
    private static readonly Regex TooltipLabelPattern = new(@"^Tooltip `(?<label>[^:`]+):");

    private static readonly Regex MenuEntryPattern = new(@"Click on the (?<entry>\S+) item");

    private const int MinimumSpecRows = 59;

    private sealed record SpecRow(string Id, string Trigger, HashSet<string> Shortcuts, string Label);

    private static string SpecText(string file) => File.ReadAllText(Path.Combine(RepoRoot.Find(), ".specs", file));

    // Every section 2 row in file order; an id that occurs in two rows is kept twice so the duplicate check can see it.
    private static List<SpecRow> SpecRows()
    {
        var rows = new List<SpecRow>();
        foreach (Match row in RowPattern.Matches(SpecText("ui-ux-specs.md")))
        {
            var shortcuts = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match token in BacktickedPattern.Matches(row.Groups["shortcut"].Value))
            {
                shortcuts.Add(token.Groups[1].Value);
            }

            rows.Add(new SpecRow(row.Groups["id"].Value, row.Groups["trigger"].Value, shortcuts, row.Groups["label"].Value.Trim()));
        }

        return rows;
    }

    private static Dictionary<string, HashSet<string>> SpecShortcuts()
    {
        var result = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var row in SpecRows())
        {
            result[row.Id] = row.Shortcuts;
        }

        return result;
    }

    private static string[] UseCaseActionIds() =>
        UseCaseActionPattern.Matches(SpecText("system-use-cases.md"))
            .Select(m => m.Groups["id"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

    private static string ExpectedLabel(SpecRow row)
    {
        if (row.Label.Length == 0)
        {
            var entry = MenuEntryPattern.Match(row.Trigger);
            Assert.IsTrue(entry.Success, $"{row.Id}: empty label cell and no menu entry in the trigger \"{row.Trigger.Trim()}\"");
            return entry.Groups["entry"].Value;
        }

        var tooltip = TooltipLabelPattern.Match(row.Label);
        if (tooltip.Success)
        {
            return tooltip.Groups["label"].Value;
        }

        var semicolon = row.Label.IndexOf(';');
        return (semicolon < 0 ? row.Label : row.Label[..semicolon]).Trim();
    }

    // T-06-53: a spec format change must never make the three-way check pass vacuously.
    [TestMethod, TestCategory("Unit")]
    public void TheSpecTables_AreParsed_WithoutDuplicates()
    {
        var rows = SpecRows();
        var useCaseIds = UseCaseActionIds();

        Assert.IsTrue(rows.Count >= MinimumSpecRows, $"only {rows.Count} Action Registry rows were parsed from ui-ux-specs.md section 2 (expected at least {MinimumSpecRows}); did the table format change?");
        Assert.IsTrue(useCaseIds.Length > 0, "no <Action:...> id was found in system-use-cases.md; did the tag format change?");

        var duplicates = rows.GroupBy(r => r.Id, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
        Assert.AreEqual(0, duplicates.Length, "ids in two rows of section 2: " + string.Join(", ", duplicates));
    }

    [TestMethod, TestCategory("Unit")]
    public void EveryUseCaseAction_HasASpecRow()
    {
        var rowIds = new HashSet<string>(SpecRows().Select(r => r.Id), StringComparer.Ordinal);
        var useCaseIds = UseCaseActionIds();

        Assert.IsTrue(useCaseIds.Length > 0, "no <Action:...> id was found in system-use-cases.md");
        var missing = useCaseIds.Where(id => !rowIds.Contains(id)).ToArray();
        Assert.AreEqual(0, missing.Length, "use-case actions without a ui-ux-specs section 2 row: " + string.Join(", ", missing));
    }

    // Ids are compared whole and ordinal: Archive.Filter and Archive.Filter:Clear are two actions, never merged by prefix.
    [TestMethod, TestCategory("Unit")]
    public void EverySpecRow_HasARegistryDefinition()
    {
        var rows = SpecRows();
        Assert.IsTrue(rows.Count >= MinimumSpecRows, $"only {rows.Count} section 2 rows were parsed");

        var registryIds = new HashSet<string>(ActionRegistry.All.Select(a => a.Id), StringComparer.Ordinal);
        var missing = rows.Select(r => r.Id).Where(id => !registryIds.Contains(id)).ToArray();
        Assert.AreEqual(0, missing.Length, "section 2 rows without an ActionRegistry definition: " + string.Join(", ", missing));

        var specIds = new HashSet<string>(rows.Select(r => r.Id), StringComparer.Ordinal);
        var extra = registryIds.Where(id => !specIds.Contains(id)).ToArray();
        Assert.AreEqual(0, extra.Length, "ActionRegistry definitions without a section 2 row: " + string.Join(", ", extra));
        Assert.AreEqual(ActionRegistry.All.Count, registryIds.Count, "an id is defined twice in ActionRegistry.All");
    }

    [TestMethod, TestCategory("Unit")]
    public void EveryRegisteredLabel_MatchesTheSpecLabel()
    {
        var rows = SpecRows();
        Assert.IsTrue(rows.Count >= MinimumSpecRows, $"only {rows.Count} section 2 rows were parsed");

        var byId = rows.ToDictionary(r => r.Id, StringComparer.Ordinal);
        foreach (var action in ActionRegistry.All)
        {
            Assert.IsTrue(byId.TryGetValue(action.Id, out var row), $"{action.Id} has no row in ui-ux-specs.md");
            Assert.AreEqual(ExpectedLabel(row), action.Label.Trim(), $"{action.Id}: label differs from the spec");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void EveryRegisteredAction_ExistsInSpec_WithIdenticalShortcuts()
    {
        var spec = SpecShortcuts();

        foreach (var action in ActionRegistry.All)
        {
            Assert.IsTrue(spec.ContainsKey(action.Id), $"{action.Id} has no row in ui-ux-specs.md");
            CollectionAssert.AreEquivalent(spec[action.Id].ToArray(), action.Shortcuts.ToArray(), action.Id);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void DashboardActions_AreTheDashboardSubset()
    {
        var dashboardIds = ActionRegistry.Dashboard.Select(a => a.Id).ToArray();
        var allIds = ActionRegistry.All.Select(a => a.Id).ToArray();

        CollectionAssert.AreEquivalent(ExpectedDashboardIds, dashboardIds);
        foreach (var id in ExpectedDashboardIds)
        {
            CollectionAssert.Contains(allIds, id);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void WindowLevelActions_AreRegisteredAndHaveShortcuts()
    {
        var windowIds = ActionRegistry.WindowLevel.Select(a => a.Id).ToArray();
        var allIds = ActionRegistry.All.Select(a => a.Id).ToArray();

        CollectionAssert.AreEquivalent(ExpectedWindowLevelIds, windowIds);
        foreach (var action in ActionRegistry.WindowLevel)
        {
            CollectionAssert.Contains(allIds, action.Id);
            Assert.IsTrue(action.Shortcuts.Count > 0, action.Id);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void UndoAndRedo_AreApplicationActionsWithTheSpecShortcuts()
    {
        var undo = ActionRegistry.All.Single(a => a.Id == "Undo");
        var redo = ActionRegistry.All.Single(a => a.Id == "Redo");

        Assert.AreEqual("Application", undo.Surface);
        Assert.AreEqual("Application", redo.Surface);
        CollectionAssert.AreEquivalent(CtrlZOnly, undo.Shortcuts.ToArray());
        CollectionAssert.AreEquivalent(CtrlYAndCtrlShiftZ, redo.Shortcuts.ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void CardActions_AreRegisteredOnTheBacklog_AndAreNotWindowLevel()
    {
        foreach (var id in CardActionIds)
        {
            var action = ActionRegistry.All.Single(a => a.Id == id);

            Assert.AreEqual("Backlog", action.Surface, id);
            CollectionAssert.DoesNotContain(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), id);
        }

        CollectionAssert.AreEqual(CtrlPOnly, ActionRegistry.BacklogToggleStatus.Shortcuts.ToArray());
        Assert.AreEqual("Edit", ActionRegistry.All.Single(a => a.Id == "Backlog.OpenEditItem").Label);
        Assert.AreEqual("Status icon (OPEN / SCHEDULED)", ActionRegistry.All.Single(a => a.Id == "Backlog.ToggleStatus").Label);
    }

    // D-26: Esc is bound by the Unschedule confirmation and by the Archive/Delete dialog; each is its own Surface, never "Backlog".
    [TestMethod, TestCategory("Unit")]
    public void DialogScopedEsc_UsesADistinctSurfacePerDialog()
    {
        var capture = ActionRegistry.All.Single(a => a.Id == "Backlog.UnscheduleAll:Cancel");
        var archive = ActionRegistry.All.Single(a => a.Id == "Backlog.ArchiveOrDelete:Cancel");

        CollectionAssert.AreEqual(EscOnly, capture.Shortcuts.ToArray());
        CollectionAssert.AreEqual(EscOnly, archive.Shortcuts.ToArray());
        Assert.AreEqual("Backlog.ArchiveDialog", archive.Surface);
        Assert.AreNotEqual(capture.Surface, archive.Surface);
        Assert.AreNotEqual("Backlog", capture.Surface);
        Assert.AreNotEqual("Backlog", archive.Surface);
        foreach (var id in ArchiveDialogButtonIds)
        {
            Assert.AreEqual("Backlog.ArchiveDialog", ActionRegistry.All.Single(a => a.Id == id).Surface, id);
        }
    }

    // STORE-05: no shortcut and no window-level binding can reach the irreversible choice. Ctrl+Delete only opens the dialog.
    [TestMethod, TestCategory("Unit")]
    public void DeleteChoice_HasNoShortcut_AndIsNotWindowLevel()
    {
        var delete = ActionRegistry.All.Single(a => a.Id == "Backlog.ArchiveOrDelete:Delete");

        Assert.AreEqual(0, delete.Shortcuts.Count);
        CollectionAssert.DoesNotContain(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), delete.Id);
        CollectionAssert.AreEqual(CtrlDeleteOnly, ActionRegistry.All.Single(a => a.Id == "Backlog.ArchiveOrDelete").Shortcuts.ToArray());
        Assert.AreEqual(0, ActionRegistry.All.Single(a => a.Id == "Backlog.ArchiveOrDelete:Archive").Shortcuts.Count);
    }

    // D-14: manual ordering is a mouse drag only; no shortcut and no window-level binding.
    [TestMethod, TestCategory("Unit")]
    public void MoveItem_HasNoShortcut()
    {
        var move = ActionRegistry.All.Single(a => a.Id == "Backlog.MoveItem");

        Assert.AreEqual("Backlog", move.Surface);
        Assert.AreEqual("Card or grip handle (drag)", move.Label);
        Assert.AreEqual(0, move.Shortcuts.Count);
        CollectionAssert.DoesNotContain(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), move.Id);
    }

    // Phase 3: the ITEM PAGE rows of ui-ux-specs 2.4 realized so far. Only EditTitle and Save have a shortcut, and only
    // those two are window-level (Ctrl+T and Ctrl+S work whatever has focus); the other rows are not.
    [TestMethod, TestCategory("Unit")]
    public void EditItemPageRows_AreOnTheEditItemSurface()
    {
        string[] ids =
        [
            "EditItem.EditTitle",
            "EditItem.EditDescription",
            "EditItem.EditPriority",
            "EditItem.SetDeadline",
            "EditItem.SetDeadline:ClearDeadline",
            "EditItem.ClearDeadline",
            "EditItem.SetReminder",
            "EditItem.ClearReminder",
            "EditItem.RefreshReminder",
            "EditItem.Save",
        ];

        foreach (var id in ids)
        {
            var action = ActionRegistry.All.SingleOrDefault(a => a.Id == id);
            Assert.IsNotNull(action, $"{id} is not registered");
            Assert.AreEqual("EditItem", action.Surface, id);
            if (id is "EditItem.EditTitle" or "EditItem.Save")
            {
                CollectionAssert.Contains(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), id);
            }
            else
            {
                CollectionAssert.DoesNotContain(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), id);
            }
        }

        CollectionAssert.AreEqual(CtrlTOnly, ActionRegistry.All.Single(a => a.Id == "EditItem.EditTitle").Shortcuts.ToArray());
        CollectionAssert.AreEqual(CtrlSOnly, ActionRegistry.All.Single(a => a.Id == "EditItem.Save").Shortcuts.ToArray());
        // EditDescription (Ctrl+D) and EditTags (Ctrl+G) have a shortcut but are bound on the page view, never window-level
        // (Ctrl+D is the window key of Backlog.ApplyDefaultOrder).
        CollectionAssert.AreEqual(CtrlDOnly, ActionRegistry.All.Single(a => a.Id == "EditItem.EditDescription").Shortcuts.ToArray());
        CollectionAssert.AreEqual(CtrlGOnly, ActionRegistry.All.Single(a => a.Id == "EditItem.EditTags").Shortcuts.ToArray());
        CollectionAssert.DoesNotContain(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), "EditItem.EditTags");
        foreach (var id in ids.Where(id => id is not ("EditItem.EditTitle" or "EditItem.Save" or "EditItem.EditDescription")))
        {
            Assert.AreEqual(0, ActionRegistry.All.Single(a => a.Id == id).Shortcuts.Count, id);
        }

        Assert.AreEqual("Add a description…", ActionRegistry.All.Single(a => a.Id == "EditItem.EditDescription").Label);
    }

    // Each dialog is its own surface (ui-ux-specs 2 Rules): Esc in the unsaved-changes dialog never collides with the
    // page-level EditItem.Close.
    [TestMethod, TestCategory("Unit")]
    public void EditItemCloseDialogRows_UseTheirOwnSurface()
    {
        string[] dialogIds = ["EditItem.Close:Save", "EditItem.Close:Discard", "EditItem.Close:Cancel"];
        foreach (var id in dialogIds)
        {
            var action = ActionRegistry.All.SingleOrDefault(a => a.Id == id);
            Assert.IsNotNull(action, $"{id} is not registered");
            Assert.AreEqual("EditItem.CloseDialog", action.Surface, id);
            CollectionAssert.DoesNotContain(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), id);
        }

        CollectionAssert.AreEqual(EscOnly, ActionRegistry.All.Single(a => a.Id == "EditItem.Close:Cancel").Shortcuts.ToArray());
        Assert.AreEqual(0, ActionRegistry.All.Single(a => a.Id == "EditItem.Close:Save").Shortcuts.Count);
        Assert.AreEqual(0, ActionRegistry.All.Single(a => a.Id == "EditItem.Close:Discard").Shortcuts.Count);

        var reminderClear = ActionRegistry.All.SingleOrDefault(a => a.Id == "EditItem.SetReminder.ReminderEditor:ClearReminder");
        Assert.IsNotNull(reminderClear);
        Assert.AreEqual("EditItem.ReminderDialog", reminderClear.Surface);
        Assert.AreEqual(0, reminderClear.Shortcuts.Count);
        Assert.AreEqual("EditItem", ActionRegistry.EditItemClose.Surface);
    }

    [TestMethod, TestCategory("Unit")]
    public void EveryRegisteredAction_HasALabel()
    {
        foreach (var action in ActionRegistry.All)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(action.Label), action.Id);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Shortcuts_AreUniqueWithinASurface()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var action in ActionRegistry.All)
        {
            foreach (var shortcut in action.Shortcuts)
            {
                Assert.IsTrue(seen.Add(action.Surface + "|" + shortcut), $"{shortcut} is bound twice on {action.Surface}");
            }
        }
    }
}
