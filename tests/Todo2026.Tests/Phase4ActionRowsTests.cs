using System.IO;
using System.Text.RegularExpressions;
using Todo2026.Core.Actions;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// P4-01: the Action Registry rows of Phase 4 (ui-ux-specs 2.3, 2.4, 2.6) exist once, with the spec label and shortcuts,
// each on the surface of the element that binds it, and none of them window-level. ActionRegistryConformanceTests
// separately pins every row against the spec tables; this class pins what the spec cannot say: the surface.
[TestClass]
public sealed class Phase4ActionRowsTests
{
    private static readonly string[] None = [];

    private static readonly string[] EscOnly = ["Esc"];

    private static readonly (string Id, string Surface, string Label, string[] Shortcuts)[] Rows =
    [
        ("Backlog.Filter", "Backlog.FilterField", "Filter by text or #tag", ["Enter"]),
        ("Backlog.Filter:Clear", "Backlog.FilterField", "Clear filter", ["Esc"]),
        ("EditItem.AddTag", "EditItem.TagBar", "#tag", None),
        ("EditItem.AddTag:SelectExisting", "EditItem.TagBar", "Tag suggestion", ["Enter"]),
        ("EditItem.AddTag:Cancel", "EditItem.TagBar", "Cancel", ["Esc"]),
        ("EditItem.RemoveTag", "EditItem.TagBar", "Remove tag", None),
        ("EditItem.ReorderTags", "EditItem.TagBar", "Tag (drag)", None),
        ("EditItem.EditContent", "EditItem", "Add content…", None),
        ("EditItem.EditContent:EditLink", "EditItem.Contents", "Link", ["Ctrl+K"]),
        ("EditItem.EditContent:BulletedList", "EditItem.Contents", "Bulleted list", ["Ctrl+Shift+L", "Ctrl+-"]),
        ("EditItem.EditContent:NumberedList", "EditItem.Contents", "Numbered list", ["Ctrl+Shift+N"]),
        ("EditItem.EditContent:IndentListItem", "EditItem.Contents", "Nest list line", ["Tab"]),
        ("EditItem.EditContent:OutdentListItem", "EditItem.Contents", "Un-nest list line", ["Shift+Tab"]),
        ("Settings.CreateNewTag", "Settings", "New TAG", ["Ctrl+N"]),
        ("Settings.EditTag", "Settings", "Edit TAG", None),
        ("Settings.DeleteTag", "Settings", "Delete TAG", None),
    ];

    [TestMethod, TestCategory("Unit")]
    public void EveryPhase4Row_IsRegistered_WithTheSpecLabelShortcutsAndItsSurface()
    {
        foreach (var (id, surface, label, shortcuts) in Rows)
        {
            var action = ActionRegistry.All.SingleOrDefault(a => a.Id == id);

            Assert.IsNotNull(action, $"{id} is not registered");
            Assert.AreEqual(surface, action.Surface, $"{id} surface");
            Assert.AreEqual(label, action.Label, $"{id} label");
            CollectionAssert.AreEqual(shortcuts, action.Shortcuts.ToArray(), $"{id} shortcuts");
            Assert.IsFalse(string.IsNullOrWhiteSpace(action.Trigger), $"{id} has no trigger text");
        }
    }

    // Keys written "in the field", "in the tag bar" or "in the editor" are bound on that element only, so Esc in the tag bar
    // never clashes with EditItem.Close, and a Settings page Ctrl+N is routed from the one window binding of Ctrl+N.
    [TestMethod, TestCategory("Unit")]
    public void NoPhase4Row_IsWindowLevel()
    {
        var windowLevel = ActionRegistry.WindowLevel.Select(a => a.Id).ToArray();

        foreach (var (id, _, _, _) in Rows)
        {
            CollectionAssert.DoesNotContain(windowLevel, id);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Phase4Rows_AreEachRegisteredExactlyOnce()
    {
        foreach (var (id, _, _, _) in Rows)
        {
            Assert.AreEqual(1, ActionRegistry.All.Count(a => a.Id == id), id);
        }
    }

    // The toolbar and field icons of the phase: Icon key -> Heroicons name. Plans 04-06 to 04-14 bind them and edit neither
    // Icons.xaml nor the README, so each must be defined here, documented, and traceable to a pinned source.
    private static readonly (string Key, string Heroicon)[] Phase4Icons =
    [
        ("Icon.Pencil", "pencil"),
        ("Icon.Search", "magnifying-glass"),
        ("Icon.Link", "link"),
        ("Icon.Bold", "bold"),
        ("Icon.Italic", "italic"),
        ("Icon.Underline", "underline"),
        ("Icon.TextColor", "swatch"),
        ("Icon.Highlight", "paint-brush"),
        ("Icon.ListBullet", "list-bullet"),
        ("Icon.NumberedList", "numbered-list"),
    ];

    [TestMethod, TestCategory("Unit")]
    public void Phase4Icons_AreDefined_AndDocumentedWithTheirReleaseTagAndSourceHash()
    {
        var resources = XamlScan.ResourcesRoot();
        var defined = XamlScan.DefinedKeys(XamlScan.Load(Path.Combine(resources, "Tokens", "Icons.xaml"))).ToHashSet(StringComparer.Ordinal);
        var readme = File.ReadAllLines(Path.Combine(resources, "Icons.README.md"));

        foreach (var (key, heroicon) in Phase4Icons)
        {
            CollectionAssert.Contains(defined.ToList(), key);
            var row = readme.SingleOrDefault(line => line.StartsWith($"| {key} |", StringComparison.Ordinal));
            Assert.IsNotNull(row, $"{key} has no README row");
            StringAssert.Matches(row, new Regex($@"^\| {Regex.Escape(key)} \| {Regex.Escape(heroicon)} \| v2\.2\.0 \| [0-9a-f]{{64}} \|\s*$"), key);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void FieldScopedEsc_NeverSharesASurfaceWithThePageLevelClose()
    {
        var close = ActionRegistry.All.Single(a => a.Id == "EditItem.Close");

        foreach (var id in new[] { "EditItem.AddTag:Cancel", "Backlog.Filter:Clear" })
        {
            var escape = ActionRegistry.All.Single(a => a.Id == id);

            CollectionAssert.AreEqual(EscOnly, escape.Shortcuts.ToArray(), id);
            Assert.AreNotEqual(close.Surface, escape.Surface, id);
        }
    }
}
