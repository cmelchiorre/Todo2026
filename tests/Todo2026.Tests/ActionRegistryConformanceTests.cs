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
        "EditItem.Close",
        "EditItem.Save",
        "EditItem.EditTitle",
        "Undo",
        "Redo",
    ];

    private static readonly string[] CardActionIds = ["Backlog.ToggleStatus", "Backlog.OpenEditItem"];

    private static readonly string[] ArchiveDialogButtonIds = ["Backlog.ArchiveOrDelete:Archive", "Backlog.ArchiveOrDelete:Delete"];

    private static readonly string[] CtrlTOnly = ["Ctrl+T"];

    private static readonly string[] CtrlSOnly = ["Ctrl+S"];

    private static readonly string[] CtrlZOnly = ["Ctrl+Z"];

    private static readonly string[] CtrlYAndCtrlShiftZ = ["Ctrl+Y", "Ctrl+Shift+Z"];

    private static Dictionary<string, HashSet<string>> SpecShortcuts()
    {
        var text = File.ReadAllText(Path.Combine(RepoRoot.Find(), ".specs", "ui-ux-specs.md"));
        var result = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (Match row in RowPattern.Matches(text))
        {
            var id = row.Groups["id"].Value;
            var shortcuts = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match token in BacktickedPattern.Matches(row.Groups["shortcut"].Value))
            {
                shortcuts.Add(token.Groups[1].Value);
            }

            result[id] = shortcuts;
        }

        return result;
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
    public void CaptureDialogActions_UseTheirOwnSurface()
    {
        var confirm = ActionRegistry.All.Single(a => a.Id == "Backlog.CreateItem:Confirm");
        var cancel = ActionRegistry.All.Single(a => a.Id == "Backlog.CreateItem:Cancel");

        Assert.AreEqual("Backlog.CaptureDialog", confirm.Surface);
        Assert.AreEqual("Backlog.CaptureDialog", cancel.Surface);
        CollectionAssert.AreEqual(EnterOnly, confirm.Shortcuts.ToArray());
        CollectionAssert.AreEqual(EscOnly, cancel.Shortcuts.ToArray());
        CollectionAssert.DoesNotContain(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), confirm.Id);
        CollectionAssert.DoesNotContain(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), cancel.Id);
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
    public void CardActions_AreRegisteredWithoutShortcuts_AndAreNotWindowLevel()
    {
        foreach (var id in CardActionIds)
        {
            var action = ActionRegistry.All.Single(a => a.Id == id);

            Assert.AreEqual("Backlog", action.Surface, id);
            Assert.AreEqual(0, action.Shortcuts.Count, id);
            CollectionAssert.DoesNotContain(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), id);
        }

        Assert.AreEqual("Edit", ActionRegistry.All.Single(a => a.Id == "Backlog.OpenEditItem").Label);
        Assert.AreEqual("Status icon (OPEN / SCHEDULED)", ActionRegistry.All.Single(a => a.Id == "Backlog.ToggleStatus").Label);
    }

    // D-26: Esc is bound by the capture dialog and by the Archive/Delete dialog; each is its own Surface, never "Backlog".
    [TestMethod, TestCategory("Unit")]
    public void DialogScopedEsc_UsesADistinctSurfacePerDialog()
    {
        var capture = ActionRegistry.All.Single(a => a.Id == "Backlog.CreateItem:Cancel");
        var archive = ActionRegistry.All.Single(a => a.Id == "Backlog.ArchiveOrDelete:Cancel");

        CollectionAssert.AreEqual(EscOnly, capture.Shortcuts.ToArray());
        CollectionAssert.AreEqual(EscOnly, archive.Shortcuts.ToArray());
        Assert.AreEqual("Backlog.CaptureDialog", capture.Surface);
        Assert.AreEqual("Backlog.ArchiveDialog", archive.Surface);
        Assert.AreNotEqual(capture.Surface, archive.Surface);
        Assert.AreNotEqual("Backlog", capture.Surface);
        Assert.AreNotEqual("Backlog", archive.Surface);
        foreach (var id in ArchiveDialogButtonIds)
        {
            Assert.AreEqual("Backlog.ArchiveDialog", ActionRegistry.All.Single(a => a.Id == id).Surface, id);
        }
    }

    // STORE-05: no shortcut and no window-level binding can reach the irreversible choice.
    [TestMethod, TestCategory("Unit")]
    public void DeleteChoice_HasNoShortcut_AndIsNotWindowLevel()
    {
        var delete = ActionRegistry.All.Single(a => a.Id == "Backlog.ArchiveOrDelete:Delete");

        Assert.AreEqual(0, delete.Shortcuts.Count);
        CollectionAssert.DoesNotContain(ActionRegistry.WindowLevel.Select(a => a.Id).ToArray(), delete.Id);
        Assert.AreEqual(0, ActionRegistry.All.Single(a => a.Id == "Backlog.ArchiveOrDelete").Shortcuts.Count);
        Assert.AreEqual(0, ActionRegistry.All.Single(a => a.Id == "Backlog.ArchiveOrDelete:Archive").Shortcuts.Count);
    }

    // D-14: manual ordering is a mouse drag on the grip only; no shortcut and no window-level binding.
    [TestMethod, TestCategory("Unit")]
    public void MoveItem_HasNoShortcut()
    {
        var move = ActionRegistry.All.Single(a => a.Id == "Backlog.MoveItem");

        Assert.AreEqual("Backlog", move.Surface);
        Assert.AreEqual("Grip handle (drag)", move.Label);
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
        foreach (var id in ids.Where(id => id is not ("EditItem.EditTitle" or "EditItem.Save")))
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
