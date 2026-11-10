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
    public void DashboardActions_AreRegistered()
    {
        var ids = ActionRegistry.All.Select(a => a.Id).ToArray();

        CollectionAssert.AreEquivalent(ExpectedDashboardIds, ids);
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
