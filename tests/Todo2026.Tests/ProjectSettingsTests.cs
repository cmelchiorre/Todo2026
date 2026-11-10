using System.IO;
using System.Xml.Linq;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class ProjectSettingsTests
{
    [TestMethod, TestCategory("Unit")]
    public void AppProject_IsWinExe_OnNet10Windows_WithWpf()
    {
        var csproj = XDocument.Load(Path.Combine(RepoRoot.Find(), "src", "Todo2026.App", "Todo2026.App.csproj"));

        Assert.AreEqual("WinExe", PropertyValue(csproj, "OutputType"));
        Assert.AreEqual("net10.0-windows", PropertyValue(csproj, "TargetFramework"));
        Assert.AreEqual("true", PropertyValue(csproj, "UseWPF"));
        Assert.AreEqual("Todo2026", PropertyValue(csproj, "AssemblyName"));
    }

    private static string? PropertyValue(XDocument doc, string name) =>
        doc.Descendants(name).FirstOrDefault()?.Value.Trim();
}
