using System.IO;
using Todo2026.Core.Links;

namespace Todo2026.App.Services.ItemExport;

// The address a stored LINK target gets in an exported document (ui-ux-specs 2.4, Copy item): a web address as typed, a managed
// target resolved against the Data Path, and a local path, both as file:/// addresses. Null for a target that is refused or cannot
// be resolved: the writers then write its caption as plain text.
public static class ExportHref
{
    public static string? Of(string target, Func<string, string?> resolveManaged)
    {
        ArgumentNullException.ThrowIfNull(resolveManaged);
        var classified = TargetClassifier.Classify(target ?? "");
        switch (classified.Kind)
        {
            case TargetKind.WebAddress:
                return classified.Path;
            case TargetKind.ManagedFile:
                return FileAddress(resolveManaged(classified.Path));
            case TargetKind.LocalPath:
                return FileAddress(classified.Path);
            default:
                return null;
        }
    }

    private static string? FileAddress(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            return Path.IsPathFullyQualified(path) ? new Uri(path).AbsoluteUri : null;
        }
        catch (Exception ex) when (ex is UriFormatException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}
