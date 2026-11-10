using System.IO;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Prohibitions: the app never escalates privileges and never rewrites permissions or attributes to get around a problem.
[TestClass]
public sealed class SafetyScanTests
{
    private static readonly string[] ForbiddenApis =
    [
        "SetAccessControl",
        "File.SetAttributes",
        "FileSystemAclExtensions",
        "DirectorySecurity",
        "FileSecurity",
    ];

    [TestMethod, TestCategory("Unit")]
    public void Source_NeverChangesPermissionsOrAttributes()
    {
        var sourceRoot = Path.Combine(RepoRoot.Find(), "src");
        var sources = Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                        && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));

        foreach (var file in sources)
        {
            var text = File.ReadAllText(file);
            foreach (var api in ForbiddenApis)
            {
                Assert.IsFalse(text.Contains(api, StringComparison.Ordinal), $"{file} uses {api}");
            }
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Manifest_NeverRequestsElevation()
    {
        var manifest = File.ReadAllText(Path.Combine(RepoRoot.Find(), "src", "Todo2026.App", "app.manifest"));

        Assert.IsTrue(manifest.Contains("level=\"asInvoker\"", StringComparison.Ordinal));
        Assert.IsFalse(manifest.Contains("requireAdministrator", StringComparison.Ordinal));
        Assert.IsFalse(manifest.Contains("highestAvailable", StringComparison.Ordinal));
    }
}
