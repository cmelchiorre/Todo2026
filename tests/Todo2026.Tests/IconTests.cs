using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Xml.Linq;
using Todo2026.Tests.Support;
using WpfPath = System.Windows.Shapes.Path;

namespace Todo2026.Tests;

[TestClass]
public sealed class IconTests
{
    private static readonly XName XKey = XName.Get("Key", XamlScan.XamlNamespace);

    // The documented icons are the rows of the README table that start with "| Icon.": a later plan adds a geometry
    // and one README row, and no test needs editing (research Pitfall 5).
    private static string[] DocumentedIcons() =>
        File.ReadAllLines(Path.Combine(XamlScan.ResourcesRoot(), "Icons.README.md"))
            .Where(line => line.StartsWith("| Icon.", StringComparison.Ordinal))
            .Select(line => line.Split('|', StringSplitOptions.TrimEntries)[1])
            .ToArray();

    [TestMethod, TestCategory("Unit")]
    public void Icons_AreExactlyTheDocumentedGeometries()
    {
        var geometries = XamlScan.Load(IconsPath()).Root!.Elements()
            .Where(e => e.Name.LocalName == "StreamGeometry")
            .ToDictionary(e => (string)e.Attribute(XKey)!, e => e.Value.Trim(), StringComparer.Ordinal);

        Assert.IsTrue(DocumentedIcons().Length > 0, "the README table lists no icon");
        CollectionAssert.AreEquivalent(DocumentedIcons(), geometries.Keys.ToArray());
        foreach (var (key, data) in geometries)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(data), $"{key} is empty");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void IconsReadme_RecordsSourceAndMitNotice()
    {
        var readme = File.ReadAllText(Path.Combine(XamlScan.ResourcesRoot(), "Icons.README.md"));

        foreach (var key in DocumentedIcons())
        {
            StringAssert.Contains(readme, key);
        }

        StringAssert.Contains(readme, "v2.2.0");
        StringAssert.Contains(readme, "MIT License");
        StringAssert.Contains(readme, "Tailwind Labs");
    }

    // Parses each geometry string directly with the WPF path grammar, so no pack URI is needed (A16).
    [TestMethod, TestCategory("Wpf")]
    public void Icons_ParseWithBoundsInside24Box()
    {
        var geometries = XamlScan.Load(IconsPath()).Root!.Elements()
            .Where(e => e.Name.LocalName == "StreamGeometry")
            .ToDictionary(e => (string)e.Attribute(XKey)!, e => e.Value.Trim(), StringComparer.Ordinal);

        foreach (var key in DocumentedIcons())
        {
            var geometry = Geometry.Parse(geometries[key]);
            var bounds = geometry.Bounds;

            Assert.IsFalse(bounds.IsEmpty, $"{key} has empty bounds");
            Assert.IsTrue(bounds.Left >= -0.5 && bounds.Top >= -0.5 && bounds.Right <= 24.5 && bounds.Bottom <= 24.5,
                $"{key} bounds {bounds} exceed the 24x24 box");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void IconStyle_IsOutlineOnly()
    {
        var styles = XamlScan.Load(Path.Combine(XamlScan.ResourcesRoot(), "Styles", "Icon.xaml"));
        var style = styles.Descendants().Single(e => (string?)e.Attribute(XKey) == "Style.Icon");
        var setters = style.Elements().Where(e => e.Name.LocalName == "Setter").ToList();

        Assert.IsFalse(setters.Any(s => (string?)s.Attribute("Property") == "Fill"), "an outline icon must not set Fill");
        var stroke = setters.Single(s => (string?)s.Attribute("Property") == "StrokeThickness");
        Assert.AreEqual("{StaticResource Stroke.IconGeometry}", (string?)stroke.Attribute("Value"));
    }

    [Ignore("A16: pack URIs are unavailable in the test host, so Style.Icon cannot load; A5 is unverified until the App runs")]
    [STATestMethod, TestCategory("Wpf")]
    public void IconStroke_FollowsInheritedForeground()
    {
        var window = new Window();
        window.Resources.MergedDictionaries.Add(WpfResources.Load("Resources/Theme.xaml"));

        var path = new WpfPath
        {
            Style = (Style)window.Resources["Style.Icon"],
            Data = (Geometry)window.Resources["Icon.Backlog"],
        };
        var border = new Border { Child = path };
        border.SetValue(TextElement.ForegroundProperty, window.Resources["Brush.Accent"]);
        window.Content = border;
        window.UpdateLayout();

        var stroke = path.Stroke as SolidColorBrush;
        Assert.IsNotNull(stroke, "the icon stroke is not a solid brush");
        Assert.AreEqual(Color.FromRgb(0x3F, 0x4F, 0xA0), stroke.Color);
    }

    private static string IconsPath() => Path.Combine(XamlScan.ResourcesRoot(), "Tokens", "Icons.xaml");
}
