using System.IO;
using System.Text.RegularExpressions;
using Todo2026.Core.Actions;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The Action Registry rows of Phase 5 (ui-ux-specs 2.4, EditItem.AddLink:Manual to EditItem.OpenLink) exist once, with the spec
// label and shortcuts, on the surface of the Links control, and none of them window-level. ActionRegistryConformanceTests
// separately pins every row against the spec table; this class pins what the spec cannot say: the surface.
[TestClass]
public sealed class Phase5ActionRowsTests
{
    private const string LinksSurface = "EditItem.Links";

    private static readonly string[] None = [];

    private static readonly string[] EscOnly = ["Esc"];

    private static readonly string[] MoveLinkOnly = ["EditItem.MoveLink"];

    private static readonly (string Id, string Label, string[] Shortcuts)[] Rows =
    [
        ("EditItem.AddLink:Manual", "Add link", None),
        ("EditItem.AddLink:CreateAndLink", "New document", None),
        ("EditItem.EditLink", "Edit link", None),
        ("EditItem.RemoveLink", "Remove link", None),
        ("EditItem.MoveLink", "Row or grip handle (drag)", EscOnly),
        ("EditItem.OpenLink", "Open link", None),
    ];

    [TestMethod, TestCategory("Unit")]
    public void EveryPhase5Row_IsRegisteredOnce_OnTheLinksSurface_WithTheSpecLabelAndShortcuts()
    {
        foreach (var (id, label, shortcuts) in Rows)
        {
            Assert.AreEqual(1, ActionRegistry.All.Count(a => a.Id == id), $"{id} is registered exactly once");
            var action = ActionRegistry.All.Single(a => a.Id == id);

            Assert.AreEqual(LinksSurface, action.Surface, $"{id} surface");
            Assert.AreEqual(label, action.Label, $"{id} label");
            CollectionAssert.AreEqual(shortcuts, action.Shortcuts.ToArray(), $"{id} shortcuts");
            Assert.IsFalse(string.IsNullOrWhiteSpace(action.Trigger), $"{id} has no trigger text");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void OnlyMoveLink_HasAShortcut()
    {
        var withShortcut = ActionRegistry.All
            .Where(a => a.Surface == LinksSurface && a.Shortcuts.Count > 0)
            .Select(a => a.Id)
            .ToArray();

        CollectionAssert.AreEqual(MoveLinkOnly, withShortcut);
    }

    [TestMethod, TestCategory("Unit")]
    public void NoPhase5Row_IsWindowLevel()
    {
        var windowLevel = ActionRegistry.WindowLevel.Select(a => a.Id).ToArray();

        foreach (var (id, _, _) in Rows)
        {
            CollectionAssert.DoesNotContain(windowLevel, id);
        }
    }

    // Esc of MoveLink cancels a drag on the Links control only (consumed there), so it never clashes with the page-level
    // EditItem.Close (Esc).
    [TestMethod, TestCategory("Unit")]
    public void TheEscOfMoveLink_NeverSharesASurfaceWithThePageLevelClose()
    {
        var close = ActionRegistry.All.Single(a => a.Id == "EditItem.Close");
        var move = ActionRegistry.All.Single(a => a.Id == "EditItem.MoveLink");

        CollectionAssert.AreEqual(EscOnly, move.Shortcuts.ToArray());
        Assert.AreNotEqual(close.Surface, move.Surface);
    }

    // The kind icons of the Links rows (D-06, D-27): Icon key -> Heroicons name, each defined, documented and traceable to a
    // pinned source.
    private static readonly (string Key, string Heroicon)[] Phase5Icons =
    [
        ("Icon.Globe", "globe-alt"),
        ("Icon.Folder", "folder"),
        ("Icon.Document", "document"),
        ("Icon.DocumentText", "document-text"),
        ("Icon.Envelope", "envelope"),
    ];

    [TestMethod, TestCategory("Unit")]
    public void Phase5Icons_AreDefined_AndDocumentedWithTheirReleaseTagAndSourceHash()
    {
        var resources = XamlScan.ResourcesRoot();
        var defined = XamlScan.DefinedKeys(XamlScan.Load(Path.Combine(resources, "Tokens", "Icons.xaml"))).ToHashSet(StringComparer.Ordinal);
        var readme = File.ReadAllLines(Path.Combine(resources, "Icons.README.md"));

        foreach (var (key, heroicon) in Phase5Icons)
        {
            CollectionAssert.Contains(defined.ToList(), key);
            var row = readme.SingleOrDefault(line => line.StartsWith($"| {key} |", StringComparison.Ordinal));
            Assert.IsNotNull(row, $"{key} has no README row");
            StringAssert.Matches(row, new Regex($@"^\| {Regex.Escape(key)} \| {Regex.Escape(heroicon)} \| v2\.2\.0 \| [0-9a-f]{{64}} \|\s*$"), key);
        }
    }
}
