using Todo2026.Core.Actions;

namespace Todo2026.Tests;

// The Action Registry rows of Phase 6 (ui-ux-specs 2.5, and the Change Data Path rows of 2.6) exist once, with the spec label and
// shortcuts, on their own surfaces, and none of them window-level. ActionRegistryConformanceTests separately pins every row
// against the spec table; this class pins what the spec cannot say: the surface.
[TestClass]
public sealed class Phase6ActionRowsTests
{
    private static readonly string[] None = [];

    private static readonly string[] EnterOnly = ["Enter"];

    private static readonly string[] EscOnly = ["Esc"];

    private static readonly (string Id, string Surface, string Label, string[] Shortcuts)[] Rows =
    [
        ("Archive.OpenItem", "Archive", "View", None),
        ("Archive.ReopenItem", "Archive", "Reopen", None),
        ("Archive.ReopenItem:Confirm", "Archive.ReopenDialog", "Reopen", EnterOnly),
        ("Archive.ReopenItem:Cancel", "Archive.ReopenDialog", "Cancel", EscOnly),
        ("Archive.Filter", "Archive.FilterField", "Filter by text or #tag", EnterOnly),
        ("Archive.Filter:Clear", "Archive.FilterField", "Clear filter", EscOnly),
        ("Archive.SortBy", "Archive", "Sort by", None),
        ("Archive.Export", "Archive", "Export", None),
        ("Settings.ChangeDataPath", "Settings.DataPathField", "Change", EnterOnly),
        ("Settings.ChangeDataPath:Move", "Settings.MoveDialog", "Move", None),
    ];

    [TestMethod, TestCategory("Unit")]
    public void EveryPhase6Row_IsRegisteredOnce_WithTheSpecLabelShortcutsAndItsSurface()
    {
        foreach (var (id, surface, label, shortcuts) in Rows)
        {
            Assert.AreEqual(1, ActionRegistry.All.Count(a => a.Id == id), $"{id} is registered exactly once");
            var action = ActionRegistry.All.Single(a => a.Id == id);

            Assert.AreEqual(surface, action.Surface, $"{id} surface");
            Assert.AreEqual(label, action.Label, $"{id} label");
            CollectionAssert.AreEqual(shortcuts, action.Shortcuts.ToArray(), $"{id} shortcuts");
            Assert.IsFalse(string.IsNullOrWhiteSpace(action.Trigger), $"{id} has no trigger text");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void NoPhase6Row_IsWindowLevel()
    {
        var windowLevel = ActionRegistry.WindowLevel.Select(a => a.Id).ToArray();

        foreach (var (id, _, _, _) in Rows)
        {
            CollectionAssert.DoesNotContain(windowLevel, id);
        }
    }

    // C-4, D-03: the Reopen button uses the Heroicons arrow-uturn-left icon (no archive-restore icon in the set).
    [TestMethod, TestCategory("Unit")]
    public void ReopenTrigger_NamesTheArrowUturnLeftIcon()
    {
        var reopen = ActionRegistry.All.Single(a => a.Id == "Archive.ReopenItem");

        StringAssert.Contains(reopen.Trigger, "arrow-uturn-left");
    }

    // D-02: the sort control is a two-segment toggle, Archive date | Relevance.
    [TestMethod, TestCategory("Unit")]
    public void SortByTrigger_IsTheTwoSegmentToggle()
    {
        var sortBy = ActionRegistry.All.Single(a => a.Id == "Archive.SortBy");

        StringAssert.Contains(sortBy.Trigger, "Two-segment toggle");
        StringAssert.Contains(sortBy.Trigger, "Archive date");
        StringAssert.Contains(sortBy.Trigger, "Relevance");
    }

    // The Enter and Esc of the ARCHIVE filter field never clash with the BACKLOG filter field or the dialogs: each is its own surface.
    [TestMethod, TestCategory("Unit")]
    public void FieldAndDialogKeys_UseSurfacesOfTheirOwn()
    {
        var backlogFilter = ActionRegistry.All.Single(a => a.Id == "Backlog.Filter");
        var archiveFilter = ActionRegistry.All.Single(a => a.Id == "Archive.Filter");
        var reopenCancel = ActionRegistry.All.Single(a => a.Id == "Archive.ReopenItem:Cancel");
        var archiveDeleteCancel = ActionRegistry.All.Single(a => a.Id == "Backlog.ArchiveOrDelete:Cancel");

        Assert.AreNotEqual(backlogFilter.Surface, archiveFilter.Surface);
        Assert.AreNotEqual(archiveDeleteCancel.Surface, reopenCancel.Surface);
    }
}
