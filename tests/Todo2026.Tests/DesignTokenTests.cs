using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class DesignTokenTests
{
    private static readonly XName XKey = XName.Get("Key", XamlScan.XamlNamespace);
    private static readonly XNamespace Presentation = XamlScan.PresentationNamespace;
    private static readonly XNamespace PresentationOptions = "http://schemas.microsoft.com/winfx/2006/xaml/presentation/options";

    private static readonly string[] StyleValueProperties =
    [
        "Foreground", "Background", "BorderBrush", "BorderThickness", "Fill", "Stroke",
        "Color", "CornerRadius", "FontSize", "FontFamily", "Margin", "Padding",
    ];

    private static readonly Dictionary<string, string> ExpectedColors = new(StringComparer.Ordinal)
    {
        ["Color.PageBackground"] = "#EEF2FC",
        ["Color.Surface"] = "#F9FAFE",
        ["Color.SurfaceRaised"] = "#FFFFFF",
        ["Color.Accent"] = "#3F4FA0",
        ["Color.TextPrimary"] = "#1F2A44",
        ["Color.TextSecondary"] = "#6B7694",
        ["Color.Separator"] = "#E3E8F5",
        ["Color.Pastel.Blue"] = "#E3EBFB",
        ["Color.Pastel.Lavender"] = "#E9E6F8",
        ["Color.Pastel.Yellow"] = "#FFF4D6",
        ["Color.Pastel.Green"] = "#E1F3E6",
        ["Color.Pastel.Peach"] = "#FDE8DC",
        ["Color.Expiry.Deadline"] = "#8B1E1E",
        ["Color.Expiry.Reminder"] = "#1E5E34",
        ["Color.Priority.High"] = "#8B1E1E",
        ["Color.Priority.Low"] = "#1E5E34",
        ["Color.Close"] = "#9B2F45",
        ["Color.CloseHover"] = "#7F2438",
        ["Color.Shadow"] = "#3C4B82",
    };

    [TestMethod, TestCategory("Unit")]
    public void Colors_MatchTheSpecPaletteExactly()
    {
        var colors = Tokens().Root!.Elements(Presentation + "Color")
            .ToDictionary(Key, element => element.Value.Trim(), StringComparer.Ordinal);

        Assert.AreEqual(ExpectedColors.Count, colors.Count);
        foreach (var (key, value) in ExpectedColors)
        {
            Assert.AreEqual(value, colors[key], $"color token {key}");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Brushes_ReferenceTheirColorTokens_AndAreFrozen()
    {
        var brushes = Tokens().Root!.Elements(Presentation + "SolidColorBrush").ToList();

        Assert.AreEqual(ExpectedColors.Count - 1, brushes.Count, "one brush per color except Shadow");
        foreach (var brush in brushes)
        {
            var key = Key(brush);
            var colorKey = "Color." + key["Brush.".Length..];
            Assert.IsTrue(ExpectedColors.ContainsKey(colorKey), $"{key} has no matching color");
            Assert.AreEqual("{StaticResource " + colorKey + "}", (string?)brush.Attribute("Color"), key);
            Assert.AreEqual("True", (string?)brush.Attribute(PresentationOptions + "Freeze"), key + " must be frozen");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void TypeScale_Is_18_15_14_12_AndNoOtherFontSize()
    {
        var sizes = Tokens().Root!.Elements()
            .Where(element => Key(element).StartsWith("FontSize.", StringComparison.Ordinal))
            .ToDictionary(Key, element => double.Parse(element.Value, CultureInfo.InvariantCulture));

        CollectionAssert.AreEquivalent(
            new Dictionary<string, double>
            {
                ["FontSize.Title"] = 18,
                ["FontSize.Subtitle"] = 15,
                ["FontSize.Body"] = 14,
                ["FontSize.Secondary"] = 12,
            },
            sizes);
    }

    [TestMethod, TestCategory("Unit")]
    public void Radii_StayInSpecRanges()
    {
        var container = ParseDouble(Token("Radius.Container").Value);
        var card = ParseDouble(Token("Radius.Card").Value);

        Assert.IsTrue(container is >= 6 and <= 8, $"Radius.Container {container}");
        Assert.IsTrue(card is >= 4 and <= 6, $"Radius.Card {card}");
    }

    [TestMethod, TestCategory("Unit")]
    public void Spacing_IsOnTheFourDipGrid()
    {
        foreach (var element in Tokens().Root!.Elements().Where(e => Key(e).StartsWith("Space.", StringComparison.Ordinal)))
        {
            Assert.IsTrue(IsSpacingValue(ParseDouble(element.Value)), $"{Key(element)} = {element.Value}");
        }

        foreach (var element in Tokens().Root!.Elements()
                     .Where(e => Key(e).StartsWith("Inset.", StringComparison.Ordinal)
                              || Key(e).StartsWith("Margin.", StringComparison.Ordinal)))
        {
            foreach (var part in element.Value.Split(','))
            {
                Assert.IsTrue(IsSpacingValue(ParseDouble(part)), $"{Key(element)} component {part}");
            }
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void ButtonHeight_IsAtLeast32()
    {
        Assert.IsTrue(ParseDouble(Token("Size.ButtonHeight").Value) >= 32);
    }

    [TestMethod, TestCategory("Unit")]
    public void IconStroke_IsBetween1_5And2()
    {
        var stroke = ParseDouble(Token("Stroke.Icon").Value);

        Assert.IsTrue(stroke is >= 1.5 and <= 2, $"Stroke.Icon {stroke}");
    }

    [TestMethod, TestCategory("Unit")]
    public void Elevation_MatchesSpecShadow()
    {
        var effect = Token("Effect.Elevation");

        Assert.AreEqual(XName.Get("DropShadowEffect", Presentation.NamespaceName), effect.Name);
        Assert.AreEqual("{StaticResource Color.Shadow}", (string?)effect.Attribute("Color"));
        Assert.AreEqual(0.07, ParseDouble((string)effect.Attribute("Opacity")!), 0.0001);
        Assert.AreEqual(16, ParseDouble((string)effect.Attribute("BlurRadius")!));
        Assert.AreEqual(4, ParseDouble((string)effect.Attribute("ShadowDepth")!));
        Assert.AreEqual(270, ParseDouble((string)effect.Attribute("Direction")!));
        Assert.AreEqual("True", (string?)effect.Attribute(PresentationOptions + "Freeze"));
    }

    [TestMethod, TestCategory("Unit")]
    public void Durations_AreBetween150And200Ms()
    {
        foreach (var key in new[] { "Duration.Fast", "Duration.Normal" })
        {
            var milliseconds = TimeSpan.Parse(Token(key).Value, CultureInfo.InvariantCulture).TotalMilliseconds;

            Assert.IsTrue(milliseconds is >= 150 and <= 200, $"{key} = {milliseconds} ms");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void NoPureBlack_Anywhere()
    {
        var pureBlack = new Regex(@"#(?:FF)?0{3}(?:0{3})?(?![0-9A-Fa-f])|^Black$", RegexOptions.IgnoreCase);
        foreach (var file in XamlScan.AppXamlFiles())
        {
            foreach (var attribute in XamlScan.Load(file).Descendants().Attributes())
            {
                Assert.IsFalse(pureBlack.IsMatch(attribute.Value.Trim()), $"{file}: {attribute.Name}=\"{attribute.Value}\"");
            }
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Views_AndStyles_HardcodeNoStyleValues()
    {
        var tokensFolder = Path.Combine(XamlScan.ResourcesRoot(), "Tokens") + Path.DirectorySeparatorChar;
        var hex = new Regex(@"^#[0-9A-Fa-f]{3,8}$");
        foreach (var file in XamlScan.AppXamlFiles().Where(f => !f.StartsWith(tokensFolder, StringComparison.OrdinalIgnoreCase)))
        {
            var document = XamlScan.Load(file);
            foreach (var attribute in document.Descendants().Attributes())
            {
                Assert.IsFalse(hex.IsMatch(attribute.Value.Trim()), $"{file}: bare color {attribute.Value}");
                if (StyleValueProperties.Contains(attribute.Name.LocalName) && attribute.Parent is { Name.LocalName: not "Setter" })
                {
                    AssertTokenValue(file, attribute.Name.LocalName, attribute.Value);
                }
            }

            foreach (var setter in document.Descendants().Where(e => e.Name.LocalName == "Setter"))
            {
                var property = (string?)setter.Attribute("Property");
                if (property is not null && StyleValueProperties.Contains(property) && setter.Attribute("Value") is { } value)
                {
                    AssertTokenValue(file, property, value.Value);
                }
            }
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void NoKeyIsDefinedTwice_InResources()
    {
        var seen = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(XamlScan.ResourcesRoot(), "*.xaml", SearchOption.AllDirectories))
        {
            foreach (var key in XamlScan.DefinedKeys(XamlScan.Load(file)))
            {
                Assert.IsFalse(seen.TryGetValue(key, out var first), $"x:Key '{key}' defined in {first} and {file}");
                seen[key] = file;
            }
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void EveryResourceReference_Resolves()
    {
        var defined = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in XamlScan.AppXamlFiles())
        {
            foreach (var key in XamlScan.DefinedKeys(XamlScan.Load(file)))
            {
                defined.Add(key);
            }
        }

        foreach (var file in XamlScan.AppXamlFiles())
        {
            foreach (var key in XamlScan.ReferencedKeys(XamlScan.Load(file)))
            {
                Assert.IsTrue(defined.Contains(key), $"{file} references undefined key '{key}'");
            }
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void StyleDictionaries_DefineOrMergeWhatTheyUse()
    {
        foreach (var file in Directory.EnumerateFiles(Path.Combine(XamlScan.ResourcesRoot(), "Styles"), "*.xaml"))
        {
            var available = KeysAvailableTo(file, new HashSet<string>(StringComparer.Ordinal));
            foreach (var key in XamlScan.ReferencedKeys(XamlScan.Load(file)))
            {
                Assert.IsTrue(available.Contains(key), $"{file} uses '{key}' which is neither defined there nor merged");
            }
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Theme_MergesTokensBeforeStyles()
    {
        var sources = XamlScan.MergedSources(XamlScan.Load(Path.Combine(XamlScan.ResourcesRoot(), "Theme.xaml"))).ToList();

        var tokens = sources.FindIndex(s => s.EndsWith("Tokens/Tokens.xaml", StringComparison.Ordinal));
        var icons = sources.FindIndex(s => s.EndsWith("Tokens/Icons.xaml", StringComparison.Ordinal));
        var firstStyle = sources.FindIndex(s => s.Contains("/Styles/", StringComparison.Ordinal));

        Assert.IsTrue(tokens >= 0 && tokens < firstStyle, "Tokens.xaml must precede every style dictionary");
        Assert.IsTrue(icons > tokens && icons < firstStyle, "Icons.xaml must follow Tokens.xaml and precede the styles");
    }

    // Keys defined in a dictionary or in any dictionary it merges, transitively. Cycles are cut by the visited set.
    private static HashSet<string> KeysAvailableTo(string file, HashSet<string> visited)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        if (!visited.Add(file))
        {
            return keys;
        }

        var document = XamlScan.Load(file);
        keys.UnionWith(XamlScan.DefinedKeys(document));
        foreach (var source in XamlScan.MergedSources(document))
        {
            keys.UnionWith(KeysAvailableTo(XamlScan.ToLocalPath(source), visited));
        }

        return keys;
    }

    private static void AssertTokenValue(string file, string property, string value)
    {
        var trimmed = value.Trim();
        Assert.IsTrue(trimmed.StartsWith('{') || trimmed == "0", $"{file}: {property}=\"{value}\" is a literal, use a token");
    }

    private static bool IsSpacingValue(double value) =>
        Math.Abs(value) == 2 || value % 4 == 0;

    private static double ParseDouble(string text) =>
        double.Parse(text.Trim(), CultureInfo.InvariantCulture);

    private static string Key(XElement element) => (string?)element.Attribute(XKey) ?? string.Empty;

    private static XDocument Tokens() =>
        XamlScan.Load(Path.Combine(XamlScan.ResourcesRoot(), "Tokens", "Tokens.xaml"));

    private static XElement Token(string key) =>
        Tokens().Root!.Elements().Single(element => Key(element) == key);
}
