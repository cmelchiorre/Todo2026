using System.Text.RegularExpressions;

namespace Todo2026.Core.Links;

public enum TargetKind
{
    WebAddress,
    LocalPath,
    ManagedFile,
    Refused,
}

// One classified target. Path is what the opener uses: the trimmed text for an address, a drive or UNC path and a managed
// relative path, the decoded local path for a file: URI. Scheme is the lower-case scheme of a WebAddress only. RefusalReason is
// set for Refused only.
public sealed record TargetClass(TargetKind Kind, string Path, string? Scheme, string? RefusalReason);

// What a LINK or embedded link target is (D-01, D-02, D-17; Open LINK 3, 3c): http and https addresses with a host and mailto
// addresses, complete local paths (drive, UNC, file: URI), and relative paths inside the managed files folder. Everything else
// is refused with a plain reason. Pure string work: no disk, no network.
//
// The decision is by the shape of the text, never by Uri.Scheme: Uri.TryCreate parses "C:\x" as the file scheme, so a drive
// letter would look like a URL. A URL needs two or more characters before its colon; one letter is a drive (research Pattern 5).
public static partial class TargetClassifier
{
    public const string Empty = "The link has no target.";
    public const string SchemeNotAllowed = "Only http, https and mailto addresses can be opened.";
    public const string NotAFullPath = "The path is not a complete file or folder path.";
    public const string OutsideManagedFiles = "The path points outside the managed files folder.";

    public static TargetClass Classify(string target)
    {
        var text = (target ?? "").Trim();
        if (text.Length == 0)
        {
            return Refused(text, Empty);
        }

        if (HasDevicePrefix(text))
        {
            return Refused(text, NotAFullPath);
        }

        if (UrlShape().IsMatch(text))
        {
            return ClassifyUrl(text);
        }

        if (Path.IsPathFullyQualified(text))
        {
            // The verbatim text: C:\x y\a.txt, c:/x/a.txt, \\server\share\a.txt, //server/share/a.txt.
            return new TargetClass(TargetKind.LocalPath, text, null, null);
        }

        // Drive-relative (C:Windows\x, a:b) and rooted without a drive (\Windows\x) resolve against the current drive or folder.
        if (Path.IsPathRooted(text) || text.Contains(':'))
        {
            return Refused(text, NotAFullPath);
        }

        return ManagedPath.IsManaged(text)
            ? new TargetClass(TargetKind.ManagedFile, text, null, null)
            : Refused(text, OutsideManagedFiles);
    }

    public static bool IsAcceptable(string target) => Classify(target).Kind != TargetKind.Refused;

    private static TargetClass ClassifyUrl(string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri))
        {
            return Refused(text, SchemeNotAllowed);
        }

        switch (uri.Scheme)
        {
            case "file":
                // file:///C:/x%20y/a.txt opens C:\x y\a.txt; the stored text stays as typed, only the opener sees the decoded form.
                var local = uri.LocalPath;
                return Path.IsPathFullyQualified(local) && !HasDevicePrefix(local)
                    ? new TargetClass(TargetKind.LocalPath, local, null, null)
                    : Refused(text, NotAFullPath);

            case "http" or "https" when uri.Host.Length > 0:
                return new TargetClass(TargetKind.WebAddress, text, uri.Scheme, null);

            case "mailto" when HasMailAddress(text):
                return new TargetClass(TargetKind.WebAddress, text, uri.Scheme, null);

            default:
                return Refused(text, SchemeNotAllowed);
        }
    }

    // "mailto:" and "mailto:?subject=x" name no recipient.
    private static bool HasMailAddress(string text)
    {
        var address = text["mailto:".Length..];
        var query = address.IndexOf('?');
        return (query < 0 ? address : address[..query]).Trim().Length > 0;
    }

    // Device and NT object paths bypass path normalisation (STATE hardening note W1) although IsPathFullyQualified is true. The
    // test is by shape, with the two separators in any mix, as .NET reads them (code review WR-01): \\?\ and \\.\ (also \/?\,
    // //?/, /\.\ ...) and \??\ (also /??/ ...). A text whose normalised form is a device path is refused as well (defence in depth).
    private static bool HasDevicePrefix(string text) =>
        IsDeviceShape(text) || (NormalisedPath(text) is { } full && IsDeviceShape(full));

    private static bool IsDeviceShape(string text) =>
        text.Length >= 4
        && IsSeparator(text[0])
        && IsSeparator(text[3])
        && ((IsSeparator(text[1]) && text[2] is '?' or '.') || (text[1] == '?' && text[2] == '?'));

    private static bool IsSeparator(char c) => c is '\\' or '/';

    // Path.GetFullPath is string work (no disk); null for text it cannot normalise (the other rules then decide).
    private static string? NormalisedPath(string text)
    {
        try
        {
            return Path.IsPathFullyQualified(text) ? Path.GetFullPath(text) : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    private static TargetClass Refused(string text, string reason) => new(TargetKind.Refused, text, null, reason);

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9+.\-]+:", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex UrlShape();
}
