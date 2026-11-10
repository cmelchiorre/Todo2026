using System.IO;
using System.Collections;
using System.Linq;
using System.Resources;
using System.Windows;
using System.Windows.Media;
using System.Xml.Linq;

using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class FontTests
{
    private static readonly string[] EmbeddedFonts =
    [
        "resources/fonts/inter-regular.ttf",
        "resources/fonts/inter-semibold.ttf",
        "resources/fonts/inter-bold.ttf",
    ];

    [TestMethod, TestCategory("Unit")]
    public void FontFiles_AreEmbeddedAsWpfResources()
    {
        var assembly = typeof(Todo2026.App.App).Assembly;
        var manifest = assembly.GetManifestResourceNames().Single(name => name.EndsWith(".g.resources", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(manifest);
        Assert.IsNotNull(stream);

        using var reader = new ResourceReader(stream);
        var names = reader.Cast<DictionaryEntry>().Select(entry => (string)entry.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var font in EmbeddedFonts)
        {
            Assert.IsTrue(names.Contains(font), $"{font} is not embedded");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void FontFamilyBase_UsesEmbeddedInterThenSegoeFallbacks()
    {
        var tokens = XamlScan.Load(Path.Combine(XamlScan.ResourcesRoot(), "Tokens", "Tokens.xaml"));
        var family = tokens.Root!.Elements().Single(e => (string?)e.Attribute(XName.Get("Key", XamlScan.XamlNamespace)) == "FontFamily.Base");

        Assert.AreEqual("/Todo2026;component/Resources/Fonts/#Inter, Segoe UI Variable, Segoe UI", family.Value);
    }

    [Ignore("A16: pack URIs are unavailable in the test host; Theme.xaml loading is verified by the Launch smoke scenario")]
    [STATestMethod, TestCategory("Wpf")]
    public void Theme_LoadsAndInterResolves()
    {
        var theme = WpfResources.Load("Resources/Theme.xaml");
        var family = (FontFamily)theme["FontFamily.Base"];

        Assert.IsTrue(new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal).TryGetGlyphTypeface(out var glyph));
        Assert.IsTrue(glyph.FamilyNames.Values.Any(name => name == "Inter"), "Inter did not resolve for FontFamily.Base");
    }

    // Reads the embedded file itself (the same bytes as the Resource), so it needs no pack URI (A16).
    [TestMethod, TestCategory("Wpf")]
    public void TitleWeight_ResolvesToAnInterFaceOfThatWeight()
    {
        var fontFile = Path.Combine(XamlScan.AppRoot(), "Resources", "Fonts", "Inter-SemiBold.ttf");
        var glyph = new GlyphTypeface(new Uri(fontFile, UriKind.Absolute));

        Assert.IsTrue(glyph.FamilyNames.Values.Any(name => name == "Inter"), "Inter-SemiBold.ttf is not the Inter family");
        Assert.AreEqual(FontWeights.SemiBold, glyph.Weight, "the title weight token is SemiBold");
    }
}
