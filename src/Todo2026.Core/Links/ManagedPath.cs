using System.Globalization;
using System.Text;

namespace Todo2026.Core.Links;

// The two kinds of file the application creates under Files\ (D-12): an .eml copy of a dropped email, a new Word note.
public enum ManagedFileKind
{
    Email,
    Note,
}

// One managed file of an ITEM as the Delete dialog lists it: the canonical relative target (the ManagedPath.Normalize key), the
// file name the USER recognises and the caption of the first LINK that references it.
public sealed record ManagedLinkFile(string RelativeTarget, string FileName, string Caption);

// Where the managed LINK files live (system-use-cases §3 "Managed LINK files"; D-12, D-17, D-23): a managed target is a
// relative path that resolves inside <DataPath>\Files\ and is not that folder itself. Pure string work, no disk access.
public static class ManagedPath
{
    public const string FilesFolder = "Files";

    // A synthetic, fully qualified data folder: the link dialog has no Data Path, and containment of a relative text does not
    // depend on which folder it is resolved against (only rooted text could escape a base, and rooted text is refused first).
    private const string SyntheticDataPath = @"C:\Todo2026-Data";

    // The full path of a relative managed target inside <dataPath>\Files\, or false. Refused: empty text, any ':' (alternate data
    // streams such as a.eml::$DATA, drive-relative C:x), rooted text (Path.Combine would discard the base, research Pattern 5),
    // traversal out of Files\ and the Files folder itself. GetFullPath(relative, base) only normalises strings ('/', '.', '..',
    // trailing dots and spaces); case is compared ordinal-ignore-case like the file system does.
    // Not here: a junction inside Files\ that points elsewhere passes this test. Detecting it needs the real file (final path of
    // an open handle), so the opener checks it at open time (plan 05-04).
    public static bool TryResolve(string dataPath, string relativeTarget, out string fullPath)
    {
        fullPath = "";
        if (string.IsNullOrEmpty(dataPath) || !Path.IsPathFullyQualified(dataPath))
        {
            throw new ArgumentException("The data path must be a fully qualified path.", nameof(dataPath));
        }

        if (string.IsNullOrEmpty(relativeTarget) || relativeTarget.Contains(':') || Path.IsPathRooted(relativeTarget))
        {
            return false;
        }

        string candidate;
        string filesRoot;
        try
        {
            candidate = Path.GetFullPath(relativeTarget, dataPath);
            filesRoot = Path.GetFullPath(FilesFolder, dataPath).TrimEnd('\\') + "\\";
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false; // an embedded NUL or a path the framework cannot normalise is not a managed file
        }

        if (!candidate.StartsWith(filesRoot, StringComparison.OrdinalIgnoreCase) || candidate.Length <= filesRoot.Length)
        {
            return false;
        }

        fullPath = candidate;
        return true;
    }

    // True when the relative text would be a managed file under any Data Path (the dialog's question, D-23).
    public static bool IsManaged(string target) => TryResolve(SyntheticDataPath, target, out _);

    // The one key of a managed file (D-24: the staged deletions of a draft, the file-still-in-use rule of Remove LINK): the
    // canonical relative form Files\2026\11\a.eml with backslashes, dot segments resolved and the casing as written, or null when
    // the text is not a managed file. The text is trimmed first, like TargetClassifier and the opener see it. Two keys name the
    // same file when they are equal ignoring case (KeyComparer), as the file system compares names.
    public static string? Normalize(string relativeTarget)
    {
        var text = (relativeTarget ?? "").Trim();
        if (!TryResolve(SyntheticDataPath, text, out var full))
        {
            return null;
        }

        var dataRoot = SyntheticDataPath.TrimEnd('\\') + "\\";
        return full[dataRoot.Length..];
    }

    // How two keys of Normalize are compared: ordinal, ignoring case.
    public static StringComparer KeyComparer => StringComparer.OrdinalIgnoreCase;

    // The managed files of an ITEM (Delete or Archive ITEM 3a.2, Additional Information; D-13): the LINKs whose target
    // TargetClassifier calls a managed file, each file once (several LINKs that name it, however spelled, share one Normalize
    // key), in the order of their first LINK and with that LINK's caption. Every other target (addresses, the USER's own files
    // and folders, refused text) is never listed, so it can never be deleted with the ITEM (T-5-30).
    public static IReadOnlyList<ManagedLinkFile> ManagedFilesOf(IEnumerable<Domain.Link> links)
    {
        ArgumentNullException.ThrowIfNull(links);
        var seen = new HashSet<string>(KeyComparer);
        var files = new List<ManagedLinkFile>();
        foreach (var link in links)
        {
            if (TargetClassifier.Classify(link.Target).Kind != TargetKind.ManagedFile || Normalize(link.Target) is not { } key)
            {
                continue;
            }

            if (seen.Add(key))
            {
                files.Add(new ManagedLinkFile(key, key[(key.LastIndexOf('\\') + 1)..], link.Caption));
            }
        }

        return files;
    }

    // ----- names (D-12): Files\<YYYY>\<MM>\<kind>-<yyyyMMdd-HHmmss>-<slug>[-<attempt>].<ext> -----
    // The caller passes the local time of its injected TimeProvider (architectural-decisions 1.3); there is no clock here.

    public const int MaxSlugLength = 40;
    private const string EmptySlug = "untitled";

    // Files\2026\11 for any moment of November 2026.
    public static string Folder(DateTime localNow) =>
        FilesFolder + "\\" + localNow.ToString(@"yyyy\\MM", CultureInfo.InvariantCulture);

    // The lower-case ASCII form of a caption or subject: accents folded (FormD, non-spacing marks dropped), [a-z0-9] kept, every
    // run of other characters one hyphen, no hyphen at either end, at most 40 characters, "untitled" when nothing is left. The
    // result never ends with a dot or a space (Win32 strips them, so "note." and "note" would collide; research Pattern 8).
    public static string Slug(string text)
    {
        var folded = (text ?? "").Normalize(NormalizationForm.FormD);
        var slug = new StringBuilder(folded.Length);
        var pendingHyphen = false;
        foreach (var c in folded)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lower = char.ToLowerInvariant(c);
            if (lower is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
            {
                if (pendingHyphen && slug.Length > 0)
                {
                    slug.Append('-');
                }

                pendingHyphen = false;
                slug.Append(lower);
            }
            else
            {
                pendingHyphen = true;
            }
        }

        var result = slug.Length > MaxSlugLength ? slug.ToString(0, MaxSlugLength).TrimEnd('-') : slug.ToString();
        return result.Length == 0 ? EmptySlug : result;
    }

    // note-20261123-141500-my-note.docx; attempt 2 and later add -2, -3 before the extension (a collision in the same second).
    // The fixed kind prefix means a name never is, or starts with, a reserved device name (CON, NUL, LPT9).
    public static string FileName(ManagedFileKind kind, DateTime localNow, string text, int attempt)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(attempt, 1);
        var (prefix, extension) = kind switch
        {
            ManagedFileKind.Email => ("email-", ".eml"),
            ManagedFileKind.Note => ("note-", ".docx"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        var suffix = attempt >= 2 ? "-" + attempt.ToString(CultureInfo.InvariantCulture) : "";
        return prefix + localNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Slug(text) + suffix + extension;
    }

    // The stored LINK target of a managed file: Files\2026\11\note-20261123-141500-my-note.docx.
    public static string RelativeTarget(ManagedFileKind kind, DateTime localNow, string text, int attempt) =>
        Folder(localNow) + "\\" + FileName(kind, localNow, text, attempt);
}
