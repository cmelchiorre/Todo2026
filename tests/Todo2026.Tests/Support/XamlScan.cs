using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Todo2026.Tests.Support;

// XML-only helpers for the design-system scans. No WPF is loaded.
internal static class XamlScan
{
    public const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    public const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly XName XKey = XName.Get("Key", XamlNamespace);

    public static string AppRoot() => Path.Combine(RepoRoot.Find(), "src", "Todo2026.App");

    public static string ResourcesRoot() => Path.Combine(AppRoot(), "Resources");

    public static IEnumerable<string> AppXamlFiles() =>
        Directory.EnumerateFiles(AppRoot(), "*.xaml", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                        && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));

    public static string ReadAllText(string path) => File.ReadAllText(path);

    public static XDocument Load(string path) => XDocument.Load(path);

    // x:Key values defined directly in a document.
    public static IEnumerable<string> DefinedKeys(XDocument document) =>
        document.Descendants()
            .Select(element => (string?)element.Attribute(XKey))
            .Where(key => key is not null)
            .Select(key => key!);

    // Keys named by {StaticResource K} or {DynamicResource K} in attribute values.
    public static IEnumerable<string> ReferencedKeys(XDocument document)
    {
        foreach (var attribute in document.Descendants().Attributes())
        {
            foreach (Match match in Regex.Matches(attribute.Value, @"\{(?:Static|Dynamic)Resource\s+([^}\s]+)\}"))
            {
                yield return match.Groups[1].Value;
            }
        }
    }

    // Maps a pack source such as /Todo2026;component/Resources/Tokens/Tokens.xaml to its file on disk.
    public static string ToLocalPath(string componentSource)
    {
        const string prefix = "/Todo2026;component/";
        if (!componentSource.StartsWith(prefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("unexpected merged source: " + componentSource);
        }

        return Path.Combine(AppRoot(), componentSource[prefix.Length..].Replace('/', Path.DirectorySeparatorChar));
    }

    // Sources of ResourceDictionary elements in a document, in document order.
    public static IEnumerable<string> MergedSources(XDocument document) =>
        document.Descendants()
            .Where(element => element.Name.LocalName == "ResourceDictionary" && element.Attribute("Source") is not null)
            .Select(element => (string)element.Attribute("Source")!);
}
