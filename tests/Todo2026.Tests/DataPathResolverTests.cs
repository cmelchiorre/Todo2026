using System.IO;
using Todo2026.Core.Settings;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class DataPathResolverTests
{
    [TestMethod, TestCategory("Unit")]
    public void Resolve_Relative_UsesBaseDirectory_NotCurrentDirectory()
    {
        using var baseDirectory = new TempFolder();
        using var unrelated = new TempFolder();
        var original = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = unrelated.Path;

            var resolved = DataPathResolver.Resolve("Data", baseDirectory.Path);

            Assert.AreEqual(Path.GetFullPath(Path.Combine(baseDirectory.Path, "Data")), resolved);
        }
        finally
        {
            Environment.CurrentDirectory = original;
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Resolve_FullyQualified_ReturnsNormalizedPath()
    {
        using var baseDirectory = new TempFolder();
        var absolute = Path.Combine(Path.GetTempPath(), "Todo2026.Tests", "..", "Todo2026.Tests", "x");

        Assert.AreEqual(Path.GetFullPath(absolute), DataPathResolver.Resolve(absolute, baseDirectory.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void ToStored_InsideBase_IsRelative()
    {
        using var baseDirectory = new TempFolder();

        Assert.AreEqual("Data", DataPathResolver.ToStored(Path.Combine(baseDirectory.Path, "Data"), baseDirectory.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void ToStored_OutsideBase_IsAbsolute()
    {
        using var baseDirectory = new TempFolder();
        var outside = Path.Combine(Path.GetTempPath(), "Todo2026.Tests", "elsewhere-" + Guid.NewGuid().ToString("N"));

        var stored = DataPathResolver.ToStored(outside, baseDirectory.Path);

        Assert.IsTrue(Path.IsPathFullyQualified(stored));
        Assert.AreEqual(Path.GetFullPath(outside), stored);
    }

    [TestMethod, TestCategory("Unit")]
    public void ToStored_FolderNamedDotDotData_StaysRelative()
    {
        using var baseDirectory = new TempFolder();

        Assert.AreEqual("..data", DataPathResolver.ToStored(Path.Combine(baseDirectory.Path, "..data"), baseDirectory.Path));
    }
}
