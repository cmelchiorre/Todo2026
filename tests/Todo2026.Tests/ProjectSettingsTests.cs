using System.IO;
using System.Xml.Linq;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class ProjectSettingsTests
{
    private static readonly string[] PublishOnlyProperties =
    [
        "SelfContained",
        "RuntimeIdentifier",
        "RuntimeIdentifiers",
        "PublishSingleFile",
        "PublishTrimmed",
        "PublishReadyToRun",
    ];

    private static readonly string[] CoreAllowedPackages = ["LiteDB", "YamlDotNet"];

    [TestMethod, TestCategory("Unit")]
    public void AppProject_IsWinExe_OnNet10Windows_WithWpf()
    {
        var csproj = Load("src", "Todo2026.App", "Todo2026.App.csproj");

        Assert.AreEqual("WinExe", PropertyValue(csproj, "OutputType"));
        Assert.AreEqual("net10.0-windows", PropertyValue(csproj, "TargetFramework"));
        Assert.AreEqual("true", PropertyValue(csproj, "UseWPF"));
        Assert.AreEqual("Todo2026", PropertyValue(csproj, "AssemblyName"));
    }

    [TestMethod, TestCategory("Unit")]
    public void CoreProject_TargetsPlainNet10_WithoutWpf()
    {
        var csproj = Load("src", "Todo2026.Core", "Todo2026.Core.csproj");

        Assert.AreEqual("net10.0", PropertyValue(csproj, "TargetFramework"));
        Assert.IsNull(PropertyValue(csproj, "UseWPF"));
    }

    [TestMethod, TestCategory("Unit")]
    public void CoreProject_ReferencesOnlyLiteDbAndYamlDotNet()
    {
        var csproj = Load("src", "Todo2026.Core", "Todo2026.Core.csproj");

        var packages = csproj.Descendants("PackageReference")
            .Select(e => (string?)e.Attribute("Include"))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        CollectionAssert.AreEqual(CoreAllowedPackages, packages);
        Assert.AreEqual(0, csproj.Descendants("ProjectReference").Count());
    }

    [TestMethod, TestCategory("Unit")]
    public void BuildProps_PinCSharp14_NullableAndWarningsAsErrors()
    {
        var props = Load("Directory.Build.props");

        Assert.AreEqual("14.0", PropertyValue(props, "LangVersion"));
        Assert.AreEqual("enable", PropertyValue(props, "Nullable"));
        Assert.AreEqual("true", PropertyValue(props, "TreatWarningsAsErrors"));
    }

    [TestMethod, TestCategory("Unit")]
    public void AppProject_ChoosesSelfContainedOnlyAtPublish()
    {
        var csproj = Load("src", "Todo2026.App", "Todo2026.App.csproj");

        foreach (var name in PublishOnlyProperties)
        {
            Assert.IsFalse(csproj.Descendants(name).Any(), $"App csproj must not set {name}; self-contained is a publish-time flag only (DC-15).");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void AppManifest_RunsAsInvoker_PerMonitorV2()
    {
        var manifest = Load("src", "Todo2026.App", "app.manifest");

        var level = manifest.Descendants().Single(e => e.Name.LocalName == "requestedExecutionLevel");
        Assert.AreEqual("asInvoker", (string?)level.Attribute("level"));

        var dpi = manifest.Descendants().Single(e => e.Name.LocalName == "dpiAwareness");
        Assert.AreEqual("PerMonitorV2", dpi.Value.Trim());
    }

    [TestMethod, TestCategory("Unit")]
    public void PackageVersions_ArePinnedExactly()
    {
        var packages = Load("Directory.Packages.props");

        var pins = packages.Descendants("PackageVersion")
            .ToDictionary(
                e => (string)e.Attribute("Include")!,
                e => (string)e.Attribute("Version")!,
                StringComparer.Ordinal);

        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["CommunityToolkit.Mvvm"] = "8.4.2",
            ["Microsoft.Extensions.DependencyInjection"] = "10.0.14",
            ["LiteDB"] = "5.0.21",
            ["YamlDotNet"] = "18.1.0",
            ["MSTest"] = "4.5.2",
            // Outlook email conversion (D-20) and the transitive packages of MsgReader, pinned so they cannot float.
            ["MsgReader"] = "6.2.1",
            ["MimeKitLite"] = "4.18.1",
            ["OpenMcdf"] = "3.4.0",
            ["UTF.Unknown"] = "2.8.0",
            ["RtfPipe"] = "2.0.7677.4303",
            ["Microsoft.IO.RecyclableMemoryStream"] = "4.0.1",
            ["Microsoft.Maui.Graphics"] = "10.0.120",
            // DOCX export (D-16), App project only, and its transitive framework package.
            ["DocumentFormat.OpenXml"] = "3.5.1",
            ["DocumentFormat.OpenXml.Framework"] = "3.5.1",
        };

        Assert.AreEqual(expected.Count, pins.Count);
        foreach (var (name, version) in expected)
        {
            Assert.AreEqual(version, pins[name], $"Pinned version drift for {name}.");
        }
    }

    private static XDocument Load(params string[] relativeParts) =>
        XDocument.Load(Path.Combine([RepoRoot.Find(), .. relativeParts]));

    private static string? PropertyValue(XDocument doc, string name) =>
        doc.Descendants(name).FirstOrDefault()?.Value.Trim();
}
